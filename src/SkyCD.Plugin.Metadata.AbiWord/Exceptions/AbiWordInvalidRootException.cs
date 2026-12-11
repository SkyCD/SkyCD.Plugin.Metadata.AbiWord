namespace SkyCD.Plugin.Metadata.AbiWord.Exceptions;

public sealed class AbiWordInvalidRootException()
    : AbiWordDecodeException("the root is not AbiWord XML");
