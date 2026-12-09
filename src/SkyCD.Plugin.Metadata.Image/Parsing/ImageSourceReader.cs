using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Exceptions;

namespace SkyCD.Plugin.Metadata.Image.Parsing;

/// <summary>
/// Reads a bounded source into memory before any native decoder sees it.
/// </summary>
/// <remarks>
/// This is deliberate rather than convenient. Skia calls back into managed code to pull bytes from a
/// managed stream, and an exception thrown inside that callback cannot cross the native boundary — it
/// terminates the process instead of failing the provider. Reading first means the host's budget exception
/// is raised on this plugin's own stack, where it becomes an ordinary provider failure.
/// </remarks>
internal static class ImageSourceReader
{
    internal const int ChunkBytes = 256 * 1024;

    internal static long GetLength(Stream source, IDictionary<string, object> properties) =>
        source.CanSeek ? source.Length :
        properties.TryGetValue("Length", out var value) && value is long length ? length : 0;

    public static async Task<byte[]> ReadAllAsync(
        Stream source,
        IDictionary<string, object> properties,
        long maxSourceBytes,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        cancellationToken.ThrowIfCancellationRequested();

        var length = GetLength(source, properties);
        if (length <= 0)
        {
            throw new ImageDecodeException("the source is empty");
        }

        if (length > maxSourceBytes)
        {
            throw new ImageSourceTooLargeException(length, maxSourceBytes);
        }

        if (length > int.MaxValue)
        {
            throw new ImageSourceTooLargeException(length, maxSourceBytes);
        }

        var buffer = new byte[length];
        var offset = 0L;
        while (offset < length)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var count = (int)Math.Min(ChunkBytes, length - offset);
            var read = await source.ReadAtLeastAsync(buffer.AsMemory((int)offset, count), count,
                throwOnEndOfStream: false, cancellationToken).ConfigureAwait(false);
            if (read != count)
            {
                throw new ImageDecodeException($"the source returned {read} of {count} requested bytes");
            }

            offset += read;
        }

        return buffer;
    }
}
