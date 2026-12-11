using System;

namespace SkyCD.Plugin.Metadata.AbiWord.Exceptions;

public sealed class AbiWordTruncatedSourceException(Exception innerException)
    : AbiWordDecodeException("the source ended before its reported length", innerException);
