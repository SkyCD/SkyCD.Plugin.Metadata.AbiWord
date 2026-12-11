using System;

namespace SkyCD.Plugin.Metadata.AbiWord.Exceptions;

public sealed class AbiWordInvalidGzipContentException(Exception innerException)
    : AbiWordDecodeException("invalid gzip bytes", innerException);
