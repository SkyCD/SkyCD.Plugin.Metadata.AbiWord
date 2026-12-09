using System;
using System.Collections.Generic;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.AbiWord.Exceptions;
using SkyCD.Plugin.Metadata.AbiWord.Models;

namespace SkyCD.Plugin.Metadata.AbiWord.Parsing;

internal static class AbiWordSourceReader
{
    public static async Task<byte[]> ReadAsync(
        MetadataGatheringInput input,
        IDictionary<string, object> properties,
        AbiWordPluginOptions options,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var source = input.Stream;
        var length = source.CanSeek ? source.Length :
            properties.TryGetValue("Length", out var value) && value is long knownLength ? knownLength : (long?)null;
        var limit = options.MaxSourceBytes;
        if (length > limit)
            throw new AbiWordLimitExceededException("source bytes", limit);

        byte[] bytes;
        if (length is >= 0)
        {
            bytes = new byte[length.Value];
            try
            {
                for (var offset = 0; offset < bytes.Length;)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var count = Math.Min(64 * 1024, bytes.Length - offset);
                    await source.ReadExactlyAsync(bytes.AsMemory(offset, count), cancellationToken).ConfigureAwait(false);
                    offset += count;
                }
            }
            catch (EndOfStreamException exception)
            {
                throw new AbiWordDecodeException("the source ended before its reported length", exception);
            }
        }
        else
        {
            using var buffer = new MemoryStream();
            var chunk = new byte[(int)Math.Min(64 * 1024, limit + 1)];
            while (true)
            {
                var count = (int)Math.Min(chunk.Length, limit - buffer.Length + 1);
                var read = await source.ReadAsync(chunk.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                    break;
                if (read > limit - buffer.Length)
                    throw new AbiWordLimitExceededException("source bytes", limit);

                buffer.Write(chunk, 0, read);
            }

            bytes = buffer.ToArray();
        }

        if (bytes.Length == 0)
            throw new AbiWordDecodeException("the source is empty");

        if (bytes.Length < 2 || bytes[0] != 0x1f || bytes[1] != 0x8b)
        {
            if (bytes.Length > options.MaxDecompressedBytes)
            {
                throw new AbiWordLimitExceededException("decoded bytes", options.MaxDecompressedBytes);
            }

            return bytes;
        }

        try
        {
            using var compressed = new MemoryStream(bytes, writable: false);
            using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
            using var decoded = new MemoryStream();
            var buffer = new byte[64 * 1024];
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var count = (int)Math.Min(buffer.Length, (long)options.MaxDecompressedBytes - decoded.Length + 1);
                var read = await gzip.ReadAsync(buffer.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                if (decoded.Length + read > options.MaxDecompressedBytes)
                {
                    throw new AbiWordLimitExceededException("decoded bytes", options.MaxDecompressedBytes);
                }

                decoded.Write(buffer, 0, read);
            }

            // GZipStream accepts missing trailers; native AbiWord writes one member with a size footer.
            if (bytes.Length < 18 || BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(bytes.Length - 4)) != decoded.Length)
            {
                throw new AbiWordDecodeException("missing or inconsistent gzip size footer");
            }

            return decoded.ToArray();
        }
        catch (InvalidDataException exception)
        {
            throw new AbiWordDecodeException("invalid gzip bytes", exception);
        }
    }
}
