using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.AbiWord.Export;
using SkyCD.Plugin.Metadata.AbiWord.Models;
using SkyCD.Plugin.Metadata.AbiWord.Parsing;

namespace SkyCD.Plugin.Metadata.AbiWord;

/// <summary>
/// Renders a page thumbnail from the leading text of an AbiWord document without altering it.
/// </summary>
/// <remarks>
/// The same bounded source reader and XML hardening the metadata pass uses are reused here, so gzip input
/// stays bounded and custom entities are never expanded. A document whose XML cannot be parsed reports an
/// empty preview instead of failing the pass, while an oversized or unreadable source keeps the reader's own
/// classification. Rendering itself is delegated to <see cref="IAbiWordThumbnailRenderer"/>.
/// </remarks>
public sealed class AbiWordPreviewPlugin : IMetadataGatherer
{

    public string SourceId => OutputSchemaId;
    public string DisplayName => "AbiWord Preview";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private readonly AbiWordPluginOptions options;
    private readonly IAbiWordThumbnailRenderer renderer;

    public AbiWordPreviewPlugin()
        : this(AbiWordPluginOptions.Default, new SkiaAbiWordThumbnailRenderer())
    {
    }

    public AbiWordPreviewPlugin(AbiWordPluginOptions options)
        : this(options, new SkiaAbiWordThumbnailRenderer())
    {
    }

    /// <summary>Hosts and tests may supply their own renderer.</summary>
    public AbiWordPreviewPlugin(AbiWordPluginOptions options, IAbiWordThumbnailRenderer renderer)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
    }

    public string OutputSchemaId => AbiWordSchema.PreviewSchemaId;
    public int OutputSchemaVersion => AbiWordSchema.PreviewSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => AbiWordSchema.PreviewPropertyKeys;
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

        if (!renderer.IsAvailable)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        var data = await AbiWordSourceReader
            .ReadAsync(input, properties, options, cancellationToken)
            .ConfigureAwait(false);

        var text = AbiWordBodyTextReader
            .Read(data, options.MaxRenderedCharacters, options.MaxRenderedParagraphs,
                options.MaxDecompressedBytes, cancellationToken)
            .Trim();
        if (text.Length == 0)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        input.Progress?.Report(new MediaProgress(0.5));
        var png = await renderer
            .RenderAsync(text, options.MaxThumbnailDimension, options.MaxRenderedCharacters, cancellationToken)
            .ConfigureAwait(false);
        input.Progress?.Report(new MediaProgress(1));

        if (png is null || png.Length == 0)
        {
            return MetadataGatheringResult.Skip(SourceId);
        }

        properties[KnownPropertyKeys.Thumbnail] = new MediaPreviewArtifact("image/png", png);
        return MetadataGatheringResult.Success(SourceId);
    }
}
