using System.Linq;
using SkyCD.SDK.Properties;
using System;
using System.Text;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.SDK.Capabilities.Media;
using Xunit;
using XmpPacketMetadata = SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata;

namespace SkyCD.Plugin.Metadata.Image.Tests;

/// <summary>
/// Exercises the MetadataExtractor mapping directly against hand-built containers: which carrier wins when
/// several carry the same field, and how EXIF text encodings reach the catalog.
/// </summary>
public sealed class EmbeddedMetadataReaderTests
{
    [Fact]
    public void OriginalDate_WithOffsetCompanion_KeepsTheOffset()
    {
        var data = MetadataFixtures.TiffWithSubIfd(littleEndian: true,
            [],
            [
                MetadataFixtures.Ascii(0x9003, "2021:06:05 18:30:00"),
                MetadataFixtures.Ascii(0x9011, "+02:00")
            ]);

        var captured = EmbeddedMetadataReader.Read(data, XmpTestServices.Reader).CapturedAt;

        Assert.Equal(new DateTimeOffset(2021, 6, 5, 18, 30, 0, TimeSpan.FromHours(2)), captured);
    }

    [Fact]
    public void OriginalDate_BeatsTheIfd0FallbackEvenWhenWrittenLater()
    {
        var data = MetadataFixtures.TiffWithSubIfd(littleEndian: true,
            [MetadataFixtures.Ascii(0x0132, "2022:01:01 09:00:00")],
            [MetadataFixtures.Ascii(0x9003, "2021:06:05 18:30:00")]);

        var captured = EmbeddedMetadataReader.Read(data, XmpTestServices.Reader).CapturedAt;

        Assert.Equal(new DateTimeOffset(2021, 6, 5, 18, 30, 0, TimeSpan.Zero), captured);
    }

    [Fact]
    public void Ifd0Date_IsUsedWhenNoOriginalTimestampExists()
    {
        var data = MetadataFixtures.Tiff(littleEndian: true,
            MetadataFixtures.Ascii(0x0132, "2020:03:04 05:06:07"));

        var captured = EmbeddedMetadataReader.Read(data, XmpTestServices.Reader).CapturedAt;

        Assert.Equal(new DateTimeOffset(2020, 3, 4, 5, 6, 7, TimeSpan.Zero), captured);
    }

    [Fact]
    public void UnreadableDates_ProduceNoTimestamp()
    {
        var data = MetadataFixtures.Tiff(littleEndian: true,
            MetadataFixtures.Ascii(0x0132, "not a date"));

        Assert.Null(EmbeddedMetadataReader.Read(data, XmpTestServices.Reader).CapturedAt);
    }

    [Fact]
    public void ExifAndXmpCandidatesArePublishedInPriorityOrder()
    {
        var packet = Encoding.UTF8.GetBytes(MetadataFixtures.Xmp(
            keywords: ["from xmp"], description: "XMP caption", rating: 5));
        var data = MetadataFixtures.Tiff(littleEndian: true,
            MetadataFixtures.Ascii(0x010E, "EXIF description"),
            MetadataFixtures.Utf16(0x9C9E, "from xp", littleEndian: true),
            MetadataFixtures.Short(0x4746, 1, littleEndian: true),
            MetadataFixtures.Raw(0x02BC, packet));

        var metadata = EmbeddedMetadataReader.Read(data, XmpTestServices.Reader);

        Assert.Equal(new object[] { "XMP caption", "EXIF description" }, Values(metadata, KnownPropertyKeys.Comment));
        Assert.Equal(new object[] { 5L, 1L }, Values(metadata, KnownPropertyKeys.Rating));
        Assert.Equal(new object[] { "from xmp", "from xp" }, Values(metadata, KnownPropertyKeys.Tags));
    }

    [Fact]
    public void WindowsXpComment_IsDecodedAsACaption()
    {
        var data = MetadataFixtures.Tiff(littleEndian: true,
            MetadataFixtures.Utf16(0x9C9C, "Caption written by Explorer", littleEndian: true));

        Assert.Equal("Caption written by Explorer", Assert.Single(Values(EmbeddedMetadataReader.Read(data, XmpTestServices.Reader), KnownPropertyKeys.Comment)));
    }

    [Fact]
    public void ExifUserComment_IsDecodedAsACaption()
    {
        var payload = new byte[8 + 12];
        Encoding.ASCII.GetBytes("UNICODE\0").CopyTo(payload, 0);
        Encoding.BigEndianUnicode.GetBytes("Sunset").CopyTo(payload, 8);
        var data = MetadataFixtures.Tiff(littleEndian: true, MetadataFixtures.Raw(0x9286, payload, type: 7));

        Assert.Equal("Sunset", Assert.Single(Values(EmbeddedMetadataReader.Read(data, XmpTestServices.Reader), KnownPropertyKeys.Comment)));
    }

    [Fact]
    public void IntegerRating_BeatsContainerTextThroughTheShellScale()
    {
        var data = MetadataFixtures.Tiff(littleEndian: true,
            MetadataFixtures.Short(0x4749, 50, littleEndian: true));

        Assert.Equal(3L, Assert.Single(Values(EmbeddedMetadataReader.Read(data, XmpTestServices.Reader), KnownPropertyKeys.Rating)));
    }

    [Fact]
    public void XmpDescriptiveFields_ArePublishedWithCreatedAtAndCaptureDateFallback()
    {
        var capturedAt = new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2));
        var createdAt = new DateTimeOffset(2024, 5, 1, 8, 0, 0, TimeSpan.FromHours(2));
        var reader = new StaticXmpReader(new XmpPacketMetadata([], null, null)
        {
            Title = "Harbour at dusk",
            Creators = ["Ada Lovelace", "Grace Hopper"],
            Rights = "© 2024 Ada",
            CapturedAt = capturedAt,
            CreatedAt = createdAt,
            CreatorTool = "Darktable"
        });
        var data = MetadataFixtures.Tiff(littleEndian: true,
            MetadataFixtures.Raw(0x02BC, Encoding.UTF8.GetBytes(MetadataFixtures.Xmp())));

        var metadata = EmbeddedMetadataReader.Read(data, reader);

        Assert.Equal("Harbour at dusk", Assert.Single(Values(metadata, KnownPropertyKeys.Title)));
        Assert.Equal("Ada Lovelace; Grace Hopper", Assert.Single(Values(metadata, KnownPropertyKeys.Author)));
        Assert.Equal("© 2024 Ada", Assert.Single(Values(metadata, KnownPropertyKeys.Rights)));
        Assert.Equal(createdAt.ToString("O"), Assert.Single(Values(metadata, KnownPropertyKeys.CreationTime)));
        Assert.Equal("Darktable", Assert.Single(Values(metadata, KnownPropertyKeys.Software)));
        Assert.Equal(capturedAt, metadata.CapturedAt);
    }

    [Fact]
    public void ExifCaptureDate_BeatsXmpCapturedAt()
    {
        var reader = new StaticXmpReader(new XmpPacketMetadata([], null, null)
        {
            CapturedAt = new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2))
        });
        var data = MetadataFixtures.TiffWithSubIfd(littleEndian: true,
            [MetadataFixtures.Raw(0x02BC, Encoding.UTF8.GetBytes(MetadataFixtures.Xmp()))],
            [MetadataFixtures.Ascii(0x9003, "2021:06:05 18:30:00")]);

        var metadata = EmbeddedMetadataReader.Read(data, reader);

        Assert.Equal(new DateTimeOffset(2021, 6, 5, 18, 30, 0, TimeSpan.Zero), metadata.CapturedAt);
    }

    private static object?[] Values(EmbeddedMetadata metadata, string key) =>
        metadata.Candidates.Where(candidate => candidate.Key == key && candidate.Value is not null)
            .Select(candidate => candidate.Value).ToArray();
}
