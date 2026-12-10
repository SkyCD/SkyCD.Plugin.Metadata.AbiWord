using SkyCD.SDK.Capabilities.Properties;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.AbiWord.Models;

public static class AbiWordSchema
{
    public const string MetadataSchemaId = "skycd.abiword.metadata";
    public const int MetadataSchemaVersion = 1;
    public const string PreviewSchemaId = "skycd.abiword.preview";
    public const int PreviewSchemaVersion = 2;
    public const string Container = "Container";
    public const string Title = "Title";
    public const string Author = "Author";
    public const string Subject = "Subject";
    public const string Description = "Description";
    public const string Keywords = "Keywords";
    public const string Language = "Language";
    public const string Publisher = "Publisher";
    public const string Contributor = "Contributor";
    public const string Rights = "Rights";
    public const string Type = "Type";
    public const string Source = "Source";
    public const string Relation = "Relation";
    public const string Identifier = "Identifier";
    public const string Coverage = "Coverage";
    public const string Date = "Date";
    public const string LastChanged = "LastChanged";
    public const string Format = "Format";
    public const string Generator = "Generator";
    public const string FormatVersion = "FormatVersion";

    public static readonly IReadOnlyList<string> Extensions = [".abw", ".zabw"];
    public static readonly IReadOnlyList<string> ContentTypes = ["application/x-abiword"];

    public static MediaMetadataSchema Metadata { get; } = new(MetadataSchemaId, MetadataSchemaVersion,
    [
        new(Container),
        new(Title),
        new(Author),
        new(Subject),
        new(Description),
        new(Keywords),
        new(Language),
        new(Publisher),
        new(Contributor),
        new(Rights),
        new(Type),
        new(Source),
        new(Relation),
        new(Identifier),
        new(Coverage),
        new(Date),
        new(LastChanged),
        new(Format),
        new(Generator),
        new(FormatVersion)
    ]);

    /// <summary>Preview results carry the rendered page rather than values, so the schema is identity only.</summary>
    public static MediaMetadataSchema Preview { get; } = new(PreviewSchemaId, PreviewSchemaVersion, [new MediaMetadataField(KnownPropertyKeys.Thumbnail)]);
}
