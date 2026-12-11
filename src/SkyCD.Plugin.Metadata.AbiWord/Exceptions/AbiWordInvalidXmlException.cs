using System;

namespace SkyCD.Plugin.Metadata.AbiWord.Exceptions;

public sealed class AbiWordInvalidXmlException(Exception innerException)
    : AbiWordDecodeException("invalid or unsupported XML", innerException);
