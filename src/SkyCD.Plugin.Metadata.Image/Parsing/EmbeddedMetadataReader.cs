using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Iptc;
using MetadataExtractor.Formats.Jpeg;
using MetadataExtractor.Formats.Png;
using MetadataExtractor.Formats.Xmp;
using SkyCD.SDK.Capabilities.Media;
using XmpCore;
using XmpCore.Options;
using MetadataDirectory = MetadataExtractor.Directory;
using MetadataPair = MetadataExtractor.KeyValuePair;
using IXmpPacketReader = SkyCD.Plugin.Metadata.Xmp.Parsing.IXmpPacketReader;

namespace SkyCD.Plugin.Metadata.Image.Parsing;

/// <summary>The catalog tags and capture date one container carries.</summary>
internal readonly record struct EmbeddedMetadata(IReadOnlyList<(string Key, object? Value)> Candidates, DateTimeOffset? CapturedAt)
{
    public static EmbeddedMetadata Empty { get; } = new([], null);

    public void WriteProperties(IDictionary<string, object> properties)
    {
        if (CapturedAt is { } capturedAt)
        {
            properties[KnownPropertyKeys.CapturedAt] = capturedAt;
        }

        foreach (var (key, value) in Candidates)
        {
            if (value is not null && (value is not string text || !string.IsNullOrWhiteSpace(text)))
            {
                properties[key] = value;
            }
        }
    }
}

/// <summary>
/// Reads the portable tag carriers of JPEG, PNG, WebP, GIF and TIFF containers through MetadataExtractor
/// and maps its directories onto the catalog's tag, comment, rating, descriptive XMP and capture-date values.
/// </summary>
/// <remarks>
/// Geometry is never taken from here; Skia already reported it. Readers are applied from the most explicit
/// carrier to the least — XMP, then IPTC-IIM, then the EXIF directory, then PNG text chunks, then a JPEG
/// comment — so ratings retain source priority. Comments prefer longer text and keywords from every carrier are merged. The container is recognized by magic bytes, because a
/// re-encoded image may keep its old extension. A damaged container yields no values instead of an
/// exception, and the library only ever reads the bounded buffer the plugin already holds.
/// </remarks>
internal static class EmbeddedMetadataReader
{
    /// <summary>EXIF stores the UTC offset companion next to the original timestamp under this id.</summary>
    private const int OffsetTimeOriginalTag = 0x9011;

    private const string ExifDateFormat = "yyyy:MM:dd HH:mm:ss";

    public static EmbeddedMetadata Read(byte[] data, IXmpPacketReader? xmpReader)
    {
        IReadOnlyList<MetadataDirectory> directories;
        try
        {
            using var stream = new MemoryStream(data, writable: false);
            directories = ImageMetadataReader.ReadMetadata(stream);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A container the library cannot fully parse contributes no values, as an unreadable directory
            // did before; the geometry Skia already extracted stands.
            return EmbeddedMetadata.Empty;
        }

        var tags = new List<(string Key, object? Value)>();
        var xmpCapturedAt = xmpReader is null ? null : ApplyXmp(directories, tags, xmpReader);
        ApplyIptc(directories, tags);
        ApplyExif(directories, tags);
        ApplyPngText(directories, tags);
        ApplyJpegComments(directories, tags);

        return new EmbeddedMetadata(tags, ReadCapturedAt(directories) ?? xmpCapturedAt);
    }

    private static DateTimeOffset? ApplyXmp(IReadOnlyList<MetadataDirectory> directories,
        List<(string Key, object? Value)> scan, IXmpPacketReader xmpReader)
    {
        DateTimeOffset? capturedAt = null;
        foreach (var directory in directories)
        {
            if (directory is not XmpDirectory { XmpMeta: { } packet })
            {
                continue;
            }

            byte[] data;
            try
            {
                // MetadataExtractor's XmpCore instance belongs to Image's load context.
                data = XmpMetaFactory.SerializeToBuffer(packet, new SerializeOptions { OmitPacketWrapper = true });
            }
            catch (XmpException)
            {
                continue;
            }

            if (xmpReader.ReadPacket(data) is not { } metadata)
            {
                continue;
            }

            capturedAt ??= metadata.CapturedAt;
            scan.Add((KnownPropertyKeys.Tags, string.Join("; ", metadata.Keywords)));

            if (metadata.Comment is not null)
            {
                scan.Add((KnownPropertyKeys.Comment, metadata.Comment));
            }

            scan.Add((KnownPropertyKeys.Rating, ToStars(metadata.Rating)));

            if (metadata.Title is not null)
            {
                scan.Add((KnownPropertyKeys.Title, metadata.Title));
            }

            if (metadata.Creators.Count > 0)
            {
                scan.Add((KnownPropertyKeys.Author, string.Join("; ", metadata.Creators)));
            }

            if (metadata.Rights is not null)
            {
                scan.Add((KnownPropertyKeys.Rights, metadata.Rights));
            }

            if (metadata.CreatedAt is { } createdAt)
            {
                scan.Add((KnownPropertyKeys.CreationTime, createdAt.ToString("O", CultureInfo.InvariantCulture)));
            }

            if (metadata.CreatorTool is not null)
            {
                scan.Add((KnownPropertyKeys.Software, metadata.CreatorTool));
            }
        }

        return capturedAt;
    }

    private static void ApplyIptc(IReadOnlyList<MetadataDirectory> directories, List<(string Key, object? Value)> scan)
    {
        foreach (var directory in directories)
        {
            if (directory is not IptcDirectory iptc)
            {
                continue;
            }

            scan.Add((KnownPropertyKeys.Tags, string.Join("; ", iptc.GetStringArray(IptcDirectory.TagKeywords) ?? [])));

            scan.Add((KnownPropertyKeys.Comment, iptc.GetString(IptcDirectory.TagCaption)));
        }
    }

    private static void ApplyExif(IReadOnlyList<MetadataDirectory> directories, List<(string Key, object? Value)> scan)
    {
        foreach (var directory in directories)
        {
            switch (directory)
            {
                case ExifIfd0Directory ifd0:
                    scan.Add((KnownPropertyKeys.Tags, ifd0.GetDescription(ExifDirectoryBase.TagWinKeywords)));
                    scan.Add((KnownPropertyKeys.Comment, ifd0.GetDescription(ExifDirectoryBase.TagWinComment)));
                    scan.Add((KnownPropertyKeys.Comment, ifd0.GetString(ExifDirectoryBase.TagImageDescription)));
                    scan.Add((KnownPropertyKeys.Comment, ifd0.GetDescription(ExifDirectoryBase.TagUserComment)));
                    scan.Add((KnownPropertyKeys.Rating, ToStars(ReadRating(ifd0))));
                    break;
                case ExifSubIfdDirectory subIfd:
                    scan.Add((KnownPropertyKeys.Comment, subIfd.GetDescription(ExifDirectoryBase.TagUserComment)));
                    break;
            }
        }
    }

    /// <summary>
    /// PNG stores keywords and captions as uncompressed or compressed text chunks. The library inflates a
    /// compressed chunk before this mapping sees it, so both reach the catalog with the same meaning.
    /// </summary>
    private static void ApplyPngText(IReadOnlyList<MetadataDirectory> directories, List<(string Key, object? Value)> scan)
    {
        foreach (var directory in directories)
        {
            if (directory is not PngDirectory png ||
                png.GetObject(PngDirectory.TagTextualData) is not IEnumerable<MetadataPair> pairs)
            {
                continue;
            }

            foreach (var pair in pairs)
            {
                ApplyPngTextValue(pair.Key, pair.Value.ToString(), scan);
            }
        }
    }

    private static void ApplyPngTextValue(string keyword, string text, List<(string Key, object? Value)> scan)
    {
        if (keyword.Equals("Keywords", StringComparison.OrdinalIgnoreCase))
        {
            scan.Add((KnownPropertyKeys.Tags, text));
        }
        else if (keyword.Equals("Comment", StringComparison.OrdinalIgnoreCase) ||
                 keyword.Equals("Description", StringComparison.OrdinalIgnoreCase))
        {
            scan.Add((KnownPropertyKeys.Comment, text));
        }
    }

    private static void ApplyJpegComments(IReadOnlyList<MetadataDirectory> directories, List<(string Key, object? Value)> scan)
    {
        foreach (var directory in directories)
        {
            if (directory is JpegCommentDirectory comment)
            {
                scan.Add((KnownPropertyKeys.Comment, comment.GetString(JpegCommentDirectory.TagComment)));
            }
        }
    }

    internal static long? ToStars(int? value) => value switch
    {
        null or <= 0 => null,
        <= 5 => value.Value,
        <= 12 => 1,
        <= 37 => 2,
        <= 62 => 3,
        <= 87 => 4,
        _ => 5
    };

    private static int? ReadRating(ExifIfd0Directory ifd0) =>
        ifd0.TryGetInt32(ExifDirectoryBase.TagRating, out var rating) ? rating
        : ifd0.TryGetInt32(ExifDirectoryBase.TagRatingPercent, out var percent) ? percent
        : null;

    /// <summary>
    /// Prefers <c>DateTimeOriginal</c> with its offset companion over the IFD0 <c>DateTime</c> fallback. EXIF
    /// stores local wall-clock time, so the offset is applied when present and UTC is assumed otherwise; the
    /// offset travels with the value instead of the wall clock being silently shifted.
    /// </summary>
    private static DateTimeOffset? ReadCapturedAt(IReadOnlyList<MetadataDirectory> directories)
    {
        string? original = null;
        string? offsetText = null;
        string? fallback = null;

        foreach (var directory in directories)
        {
            switch (directory)
            {
                case ExifSubIfdDirectory subIfd:
                    original ??= subIfd.GetString(ExifDirectoryBase.TagDateTimeOriginal);
                    offsetText ??= subIfd.GetString(OffsetTimeOriginalTag);
                    break;
                case ExifIfd0Directory ifd0:
                    fallback ??= ifd0.GetString(ExifDirectoryBase.TagDateTime);
                    break;
            }
        }

        var captured = ParseExifDate(original) ?? ParseExifDate(fallback);
        if (captured is null)
        {
            return null;
        }

        var offset = TryParseOffset(offsetText);
        return new DateTimeOffset(
            DateTime.SpecifyKind(captured.Value, DateTimeKind.Unspecified),
            offset ?? TimeSpan.Zero);
    }

    private static DateTime? ParseExifDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return DateTime.TryParseExact(
            text.Trim(),
            ExifDateFormat,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsed)
            ? parsed
            : null;
    }

    /// <summary>Parses an EXIF offset such as <c>+02:00</c>, <c>-0500</c> or <c>Z</c>.</summary>
    private static TimeSpan? TryParseOffset(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        if (text is "Z" or "z")
        {
            return TimeSpan.Zero;
        }

        var sign = text[0] switch
        {
            '+' => 1,
            '-' => -1,
            _ => 0
        };

        var digits = (sign == 0 ? text : text[1..]).Replace(":", string.Empty, StringComparison.Ordinal);
        if (digits.Length is not (2 or 4) ||
            !int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
        {
            return null;
        }

        var hours = digits.Length == 4 ? parsed / 100 : parsed;
        var minutes = digits.Length == 4 ? parsed % 100 : 0;
        if (hours > 23 || minutes > 59)
        {
            return null;
        }

        var magnitude = new TimeSpan(hours, minutes, 0);
        return sign < 0 ? magnitude.Negate() : magnitude;
    }
}
