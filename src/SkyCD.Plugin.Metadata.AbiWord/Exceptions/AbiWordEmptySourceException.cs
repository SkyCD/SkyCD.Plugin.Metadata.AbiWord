namespace SkyCD.Plugin.Metadata.AbiWord.Exceptions;

public sealed class AbiWordEmptySourceException()
    : AbiWordDecodeException("the source is empty");
