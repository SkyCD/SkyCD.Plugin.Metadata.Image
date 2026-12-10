using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkiaSharp;
using SkyCD.Plugin.Metadata.Image.Exceptions;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.SDK.Capabilities.Media;
namespace SkyCD.Plugin.Metadata.Image.Parsing;

internal static class ContainerReader
{
    internal const int MiB = 1024 * 1024;
    internal const int HeaderBytes = 4 * MiB;
    internal const int CandidateBytes = 8 * MiB;
    internal const int ScanBytes = 32 * MiB;
    internal const int ExtendedBytes = 64 * MiB;
    internal const int DecodeBytes = 128 * MiB;
    internal const int ThumbnailEdge = 512;

    public static async Task<MetadataGatheringResult> GatherAsync(
        string sourceId, MetadataGatheringInput input, IDictionary<string, object> properties,
        Func<Input, Task<ContainerValues?>> read, CancellationToken token)
    {
        ContainerValues? values = null;
        try
        {
            token.ThrowIfCancellationRequested();
            values = await read(new Input(input, properties, token)).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
        }

        token.ThrowIfCancellationRequested();
        input.Progress?.Report(new MediaProgress(1));
        if (values is null)
            return MetadataGatheringResult.Skip(sourceId);

        foreach (var (key, value) in values.Values)
            properties[key] = value;

        return MetadataGatheringResult.Success(sourceId);
    }

    public static async Task<MetadataGatheringResult> GatherPreviewAsync(
        string sourceId, MetadataGatheringInput input, IDictionary<string, object> properties,
        Func<Input, Task<MediaPreviewArtifact?>> read, CancellationToken token)
    {
        MediaPreviewArtifact? artifact = null;
        try
        {
            token.ThrowIfCancellationRequested();
            artifact = await read(new Input(input, properties, token)).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
        }

        token.ThrowIfCancellationRequested();
        input.Progress?.Report(new MediaProgress(1));
        if (artifact is null)
            return MetadataGatheringResult.Skip(sourceId);

        properties[KnownPropertyKeys.Thumbnail] = artifact;
        return MetadataGatheringResult.Success(sourceId);
    }

    private static bool IsUnreadable(Exception exception) => exception is
        IOException or InvalidDataException or ArgumentException or FormatException or OverflowException
        or InvalidOperationException or System.Xml.XmlException or ImageDecodeException
        or Microsoft.Data.Sqlite.SqliteException or ImageMagick.MagickException
        or DllNotFoundException or EntryPointNotFoundException or TypeInitializationException
        or BadImageFormatException or NotSupportedException
        or Docnet.Core.Exceptions.DocnetException or UglyToad.PdfPig.Core.PdfDocumentFormatException
        or UglyToad.PdfPig.Exceptions.PdfDocumentEncryptedException;

    internal sealed class Input(MetadataGatheringInput input, IDictionary<string, object> properties, CancellationToken token)
    {
        private byte[] prefix = [];
        private long Length => ImageSourceReader.GetLength(input.Stream, properties);

        public string Extension => input.FileExtension ?? string.Empty;
        public CancellationToken Token => token;

        public Stream OpenArchive()
        {
            token.ThrowIfCancellationRequested();
            if (!input.Stream.CanSeek)
                throw new NotSupportedException();

            return input.OpenFileStream(0, Length);
        }

        public async Task<byte[]> Prefix(int maxBytes)
        {
            var length = Length;
            var target = length > 0 ? (int)Math.Min(length, maxBytes) : maxBytes;
            if (target <= prefix.Length)
                return prefix[..target];

            var offset = prefix.Length;
            using var range = input.OpenFileStream(input.Stream.CanSeek ? offset : 0, target - offset);
            Array.Resize(ref prefix, target);
            while (offset < target)
            {
                var count = Math.Min(ImageSourceReader.ChunkBytes, target - offset);
                var read = await range.ReadAtLeastAsync(prefix.AsMemory(offset, count), count,
                    throwOnEndOfStream: false, token).ConfigureAwait(false);
                offset += read;
                if (read < count)
                {
                    Array.Resize(ref prefix, offset);
                    break;
                }
            }

            return prefix;
        }

        public async Task<byte[]?> Whole(int maxBytes)
        {
            var length = Length;
            if (length <= 0 || length > maxBytes)
                return null;

            var data = await Prefix(maxBytes).ConfigureAwait(false);
            return data.LongLength == length ? data : null;
        }
    }

    public static MediaPreviewArtifact? Thumbnail(byte[]? data, CancellationToken token, int orientation = 1)
    {
        if (data is null)
        {
            return null;
        }

        var probe = ImageDecoder.Probe(data);
        if (probe.StoredWidth > 8192 || probe.StoredHeight > 8192)
        {
            return null;
        }

        if (probe.Orientation == 1 && orientation is >= 2 and <= 8)
        {
            var rotation = ImageDecoder.RotationDegrees((SKEncodedOrigin)orientation);
            probe = probe with
            {
                Orientation = orientation,
                RotationDegrees = rotation,
                Width = rotation is 90 or 270 ? probe.StoredHeight : probe.StoredWidth,
                Height = rotation is 90 or 270 ? probe.StoredWidth : probe.StoredHeight
            };
        }

        var thumbnail = ImageDecoder.RenderThumbnail(data, probe, ThumbnailEdge, 85, token);
        return thumbnail.Data.Length <= 4 * MiB
            ? new MediaPreviewArtifact(thumbnail.ContentType, thumbnail.Data)
            : null;
    }

    public static MediaPreviewArtifact? Encode(SKBitmap bitmap)
    {
        var hasAlpha = false;
        foreach (var pixel in bitmap.Pixels)
        {
            if (pixel.Alpha != 255)
            {
                hasAlpha = true;
                break;
            }
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = hasAlpha
            ? image.Encode(SKEncodedImageFormat.Png, 100)
            : image.Encode(SKEncodedImageFormat.Jpeg, 85);
        var data = encoded?.ToArray();
        return data is { Length: <= 4 * MiB }
            ? new MediaPreviewArtifact(hasAlpha ? "image/png" : "image/jpeg", data)
            : null;
    }
}
