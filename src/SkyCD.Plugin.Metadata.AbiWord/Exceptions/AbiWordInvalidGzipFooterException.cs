namespace SkyCD.Plugin.Metadata.AbiWord.Exceptions;

public sealed class AbiWordInvalidGzipFooterException()
    : AbiWordDecodeException("missing or inconsistent gzip size footer");
