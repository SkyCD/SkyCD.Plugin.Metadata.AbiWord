namespace SkyCD.Plugin.Metadata.AbiWord.Exceptions;

public sealed class AbiWordNestedMetadataException()
    : AbiWordDecodeException("metadata contains nested markup");
