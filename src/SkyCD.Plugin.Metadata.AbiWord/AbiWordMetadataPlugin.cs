using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.AbiWord.Exceptions;
using SkyCD.Plugin.Metadata.AbiWord.Models;
using SkyCD.Plugin.Metadata.AbiWord.Parsing;

namespace SkyCD.Plugin.Metadata.AbiWord;

public sealed class AbiWordMetadataPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "Abi Word Metadata";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const string NamespaceUri = "http://www.abisource.com/awml.dtd";
    private const int MaxXmlDepth = 64;
    private readonly AbiWordPluginOptions options;

    private static readonly IReadOnlyDictionary<string, string> MetadataKeys = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["dc.title"] = AbiWordSchema.Title,
        ["dc.creator"] = AbiWordSchema.Author,
        ["dc.subject"] = AbiWordSchema.Subject,
        ["dc.description"] = AbiWordSchema.Description,
        ["abiword.keywords"] = AbiWordSchema.Keywords,
        ["dc.language"] = AbiWordSchema.Language,
        ["dc.publisher"] = AbiWordSchema.Publisher,
        ["dc.contributor"] = AbiWordSchema.Contributor,
        ["dc.rights"] = AbiWordSchema.Rights,
        ["dc.type"] = AbiWordSchema.Type,
        ["dc.source"] = AbiWordSchema.Source,
        ["dc.relation"] = AbiWordSchema.Relation,
        ["dc.identifier"] = AbiWordSchema.Identifier,
        ["dc.coverage"] = AbiWordSchema.Coverage,
        ["dc.date"] = AbiWordSchema.Date,
        ["abiword.date_last_changed"] = AbiWordSchema.LastChanged,
        ["dc.format"] = AbiWordSchema.Format,
        ["abiword.generator"] = AbiWordSchema.Generator
    };

    public AbiWordMetadataPlugin() : this(AbiWordPluginOptions.Default)
    {
    }

    public AbiWordMetadataPlugin(AbiWordPluginOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public string OutputSchemaId => AbiWordSchema.MetadataSchemaId;
    public int OutputSchemaVersion => AbiWordSchema.MetadataSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => AbiWordSchema.MetadataPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => AbiWordSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => AbiWordSchema.ContentTypes;
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(target, input, properties))
            return MetadataGatheringResult.Skip(SourceId);

        var bytes = await AbiWordSourceReader.ReadAsync(input, properties, options, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        input.Progress?.Report(new MediaProgress(0.5));
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                // AbiWord writes a DOCTYPE; ignore it rather than resolving or expanding its entities.
                DtdProcessing = DtdProcessing.Ignore,
                XmlResolver = null,
                MaxCharactersInDocument = options.MaxDecompressedBytes,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true
            });
            if (reader.MoveToContent() != XmlNodeType.Element || reader.LocalName != "abiword" ||
                (reader.NamespaceURI.Length != 0 && reader.NamespaceURI != NamespaceUri))
            {
                throw new AbiWordInvalidRootException();
            }

            var documentNamespace = reader.NamespaceURI;
            var values = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [AbiWordSchema.Container] = "abw"
            };
            AddText(values, AbiWordSchema.FormatVersion, reader.GetAttribute("version"));
            var inMetadata = false;
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (reader.Depth > MaxXmlDepth)
                {
                    throw new AbiWordLimitExceededException("XML depth", MaxXmlDepth);
                }

                if (reader.Depth == 1)
                {
                    inMetadata = reader.NodeType == XmlNodeType.Element && reader.LocalName == "metadata" &&
                                 reader.NamespaceURI == documentNamespace && !reader.IsEmptyElement;
                }

                if (!inMetadata || reader.Depth != 2 || reader.NodeType != XmlNodeType.Element ||
                    reader.LocalName != "m" || reader.NamespaceURI != documentNamespace)
                {
                    continue;
                }

                var key = reader.GetAttribute("key");
                if (key is not null && MetadataKeys.TryGetValue(key, out var field))
                {
                    AddText(values, field, ReadMetadataText(reader, cancellationToken));
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            input.Progress?.Report(new MediaProgress(1));
            foreach (var (key, value) in values)
                properties[key] = value;

            return MetadataGatheringResult.Success(SourceId);
        }
        catch (XmlException exception)
        {
            throw new AbiWordInvalidXmlException(exception);
        }
    }

    private string ReadMetadataText(XmlReader reader, CancellationToken cancellationToken)
    {
        using var element = reader.ReadSubtree();
        var text = new StringBuilder();
        var buffer = new char[1024];
        while (element.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (element.NodeType == XmlNodeType.Element && element.Depth > 0)
            {
                throw new AbiWordNestedMetadataException();
            }

            if (element.NodeType is not (XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace))
            {
                continue;
            }

            int read;
            while ((read = element.ReadValueChunk(buffer, 0, buffer.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if ((long)text.Length + read > options.MaxMetadataCharacters)
                {
                    throw new AbiWordLimitExceededException("metadata field characters", options.MaxMetadataCharacters);
                }

                text.Append(buffer, 0, read);
            }
        }

        return text.ToString();
    }

    private void AddText(Dictionary<string, string> values, string key, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (text.Length > options.MaxMetadataCharacters)
        {
            throw new AbiWordLimitExceededException("metadata field characters", options.MaxMetadataCharacters);
        }

        values[key] = text.Trim();
    }
}
