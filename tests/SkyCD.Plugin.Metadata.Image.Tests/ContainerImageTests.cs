using SkyCD.SDK.Database.Catalog.Properties;
using System;
using System.Collections.Generic;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ImageMagick;
using Microsoft.Data.Sqlite;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.SDK.Scanning.Metadata.Gathering;
using Xunit;
using XmpPacketMetadata = SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata;

namespace SkyCD.Plugin.Metadata.Image.Tests;

public sealed class ContainerImageTests
{
    [Fact]
    public void DescriptorsKeepTheFamiliesAndSchemasStable()
    {
        AssertPair(new RawImagePlugin(XmpTestServices.Empty), new RawImagePreviewPlugin(), "skycd.image.raw.metadata",
            [".3fr", ".arw", ".cr2", ".crw", ".crx", ".dng", ".gpr", ".kdc", ".nef", ".orf", ".pef", ".raf", ".rw2", ".rwl", ".srw"]);
        AssertPair(new PhotoshopDocumentPlugin(XmpTestServices.Empty), new PhotoshopDocumentPreviewPlugin(),
            "skycd.image.document.metadata", [".psd", ".psb"]);
        AssertPair(new VectorImagePlugin(XmpTestServices.Empty), new VectorImagePreviewPlugin(),
            "skycd.image.document.metadata", [".svg", ".svgz", ".ai", ".eps", ".epsf", ".epsi", ".wmf", ".emf"]);
        AssertPair(new PaintDocumentPlugin(), new PaintDocumentPreviewPlugin(),
            "skycd.image.document.metadata", [".xcf", ".kra", ".ora", ".clip", ".afphoto", ".afdesign", ".afpub", ".aftemplate"]);
    }

    [Fact]
    public async Task PhotoshopReadsTheHeaderAndEmbeddedResource()
    {
        var jpeg = ImageFixtures.Jpeg(50, 20);
        var bytes = PhotoshopHeader(1, 100 + jpeg.Length);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(30), (uint)(40 + jpeg.Length + jpeg.Length % 2));
        "8BIM"u8.CopyTo(bytes.AsSpan(34));
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(38), 1036);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(42), (uint)(28 + jpeg.Length));
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(46), 1);
        jpeg.CopyTo(bytes, 74);

        var metadata = await Extract(new PhotoshopDocumentPlugin(XmpTestServices.Empty), ".psd", bytes);
        Assert.Equal(640L, Assert.IsType<long>(metadata[KnownPropertyKeys.Width]));
        Assert.Equal(8L, Assert.IsType<long>(metadata[KnownPropertyKeys.BitDepth]));
        Assert.Equal("RGB", Assert.IsType<string>(metadata[KnownPropertyKeys.ColorMode]));
        AssertPreview(Assert.Single(await Preview(new PhotoshopDocumentPreviewPlugin(), ".psd", bytes)),
            "image/jpeg", 50, 20);

        var psb = await Extract(new PhotoshopDocumentPlugin(XmpTestServices.Empty), ".psb", PhotoshopHeader(2, 26));
        Assert.Equal("psb", Assert.IsType<string>(psb[KnownPropertyKeys.Format]));
    }

    [Fact]
    public async Task PhotoshopRendersTheFlattenedCompositeWithoutAnEmbeddedThumbnail()
    {
        const int width = 64;
        const int height = 42;
        const int pixelCount = width * height;
        const int compositeOffset = 40;
        var bytes = PhotoshopHeader(1, compositeOffset + 3 * pixelCount);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(14), height);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(18), width);
        // The three section lengths and raw compression field are zero. Pixel data is planar RGB.
        bytes.AsSpan(compositeOffset, pixelCount).Fill(255);

        var result = await Preview(new PhotoshopDocumentPreviewPlugin(), ".psd", bytes);

        AssertPreview(Assert.Single(result), "image/jpeg", width, height);
    }

    [Theory]
    [InlineData(".svg")]
    [InlineData(".svgz")]
    public async Task SvgReadsViewBoxAndRendersTransparency(string extension)
    {
        var svg = """
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 800 400">
              <title>Example</title><desc>Half filled</desc>
              <rect x="400" width="400" height="400" fill="red"/>
            </svg>
            """u8.ToArray();
        if (extension == ".svgz")
        {
            using var output = new MemoryStream();
            using (var gzip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
            {
                gzip.Write(svg);
            }
            svg = output.ToArray();
        }

        var metadata = await Extract(new VectorImagePlugin(XmpTestServices.Empty), extension, svg);
        Assert.Equal(800L, Assert.IsType<long>(metadata[KnownPropertyKeys.Width]));
        Assert.Equal("Example", Assert.IsType<string>(metadata[KnownPropertyKeys.Title]));
        Assert.Equal("Half filled", Assert.IsType<string>(metadata[KnownPropertyKeys.Comment]));
        AssertPreview(Assert.Single(await Preview(new VectorImagePreviewPlugin(), extension, svg)),
            "image/png", 512, 256);
    }

    [Fact]
    public async Task SvgXmp_ProvidesDescriptiveFieldsAndCaptureDate()
    {
        var capturedAt = new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2));
        var reader = new StaticXmpReader(new XmpPacketMetadata([], "Description from XMP", 4)
        {
            Title = "Vector poster",
            Creators = ["Ada Lovelace", "Grace Hopper"],
            Rights = "CC BY",
            CapturedAt = capturedAt,
            CreatedAt = new DateTimeOffset(2024, 5, 1, 8, 0, 0, TimeSpan.FromHours(2)),
            CreatorTool = "Inkscape"
        });
        var svg = """
            <svg xmlns="http://www.w3.org/2000/svg" width="32" height="16">
              <metadata xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#">
                <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#">
                  <rdf:Description rdf:about=""/>
                </rdf:RDF>
              </metadata>
            </svg>
            """u8.ToArray();
        var plugin = new VectorImagePlugin(new XmpTestServices(reader));

        var metadata = await Extract(plugin, ".svg", svg);

        Assert.Equal("Vector poster", Assert.IsType<string>(metadata[KnownPropertyKeys.Title]));
        Assert.Equal("Ada Lovelace; Grace Hopper", Assert.IsType<string>(metadata[KnownPropertyKeys.Author]));
        Assert.Equal("CC BY", Assert.IsType<string>(metadata[KnownPropertyKeys.Rights]));
        Assert.Equal("Inkscape", Assert.IsType<string>(metadata[KnownPropertyKeys.Software]));
        Assert.Equal(capturedAt, Assert.IsType<DateTimeOffset>(metadata[KnownPropertyKeys.CapturedAt]));
        Assert.Equal("2024-05-01T08:00:00.0000000+02:00", Assert.IsType<string>(metadata[KnownPropertyKeys.CreationTime]));
    }

    [Fact]
    public async Task PdfBasedIllustratorUsesPdfPropertiesAndRendersTheFirstPage()
    {
        using var pdf = new UglyToad.PdfPig.Writer.PdfDocumentBuilder();
        pdf.DocumentInformation.Title = "Vector drawing";
        pdf.DocumentInformation.Author = "Example artist";
        pdf.AddPage(80, 40);
        pdf.AddPage(20, 20);
        var bytes = pdf.Build();

        var metadata = await Extract(new VectorImagePlugin(XmpTestServices.Empty), ".ai", bytes);
        Assert.Equal("Vector drawing", Assert.IsType<string>(metadata[KnownPropertyKeys.Title]));
        Assert.Equal("Example artist", Assert.IsType<string>(metadata[KnownPropertyKeys.Author]));
        Assert.Equal(80L, Assert.IsType<long>(metadata[KnownPropertyKeys.Width]));
        var artifact = Assert.Single(await Preview(new VectorImagePreviewPlugin(), ".ai", bytes));
        Assert.Equal((80, 40), ImageFixtures.Dimensions(artifact));
    }

    [Theory]
    [InlineData(".ai")]
    [InlineData(".eps")]
    [InlineData(".epsi")]
    [InlineData(".epsf")]
    public async Task PostScriptExtractsDscWithoutRendering(string extension)
    {
        var bytes = "%!PS-Adobe-3.0 EPSF-3.0\n%%Title: Sample\n%%Creator: Example\n%%BoundingBox: -10 20 100 60\n"u8.ToArray();
        var metadata = await Extract(new VectorImagePlugin(XmpTestServices.Empty), extension, bytes);
        Assert.Equal(110L, Assert.IsType<long>(metadata[KnownPropertyKeys.Width]));
        Assert.Equal("Sample", Assert.IsType<string>(metadata[KnownPropertyKeys.Title]));
        Assert.Empty(await Preview(new VectorImagePreviewPlugin(), extension, bytes));
    }

    [Theory]
    [InlineData(".ora", "stack.xml", "Thumbnails/thumbnail.png", "<image w='90' h='70'><stack name='Layers'><layer/></stack></image>")]
    [InlineData(".kra", "maindoc.xml", "preview.png", "<DOC><IMAGE width='90' height='70'/></DOC>")]
    public async Task LayeredArchivePrefersPreviewOverMergedImage(string extension, string xmlName, string preferred, string xml)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddEntry(archive, xmlName, Encoding.UTF8.GetBytes(xml));
            AddEntry(archive, preferred, ImageFixtures.TransparentPng(48, 24));
            AddEntry(archive, "mergedimage.png", ImageFixtures.OpaquePng(90, 70));
        }

        var bytes = stream.ToArray();
        var metadata = await Extract(new PaintDocumentPlugin(), extension, bytes);
        Assert.Equal(90L, Assert.IsType<long>(metadata[KnownPropertyKeys.Width]));
        if (extension == ".ora")
        {
            Assert.Equal(1L, Assert.IsType<long>(metadata[KnownPropertyKeys.LayerCount]));
        }
        AssertPreview(Assert.Single(await Preview(new PaintDocumentPreviewPlugin(), extension, bytes)),
            "image/png", 48, 24);
    }

    [Fact]
    public async Task ClipOpensTheEmbeddedDatabaseReadOnly()
    {
        var workspace = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(workspace.FullName, "clip.sqlite");

            var settings = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false };
            using (var connection = new SqliteConnection(settings.ConnectionString))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = """
                    CREATE TABLE Canvas (CanvasWidth INTEGER, CanvasHeight INTEGER);
                    INSERT INTO Canvas VALUES (640, 480);
                    CREATE TABLE CanvasPreview (ImageData BLOB);
                    INSERT INTO CanvasPreview VALUES ($preview);
                    """;
                command.Parameters.AddWithValue("$preview", ImageFixtures.OpaquePng(60, 40));
                command.ExecuteNonQuery();
            }

            var bytes = new byte[128].Concat(await File.ReadAllBytesAsync(path)).ToArray();
            var metadata = await Extract(new PaintDocumentPlugin(), ".clip", bytes);
            Assert.Equal(640L, Assert.IsType<long>(metadata[KnownPropertyKeys.Width]));
            AssertPreview(Assert.Single(await Preview(new PaintDocumentPreviewPlugin(), ".clip", bytes)),
                "image/jpeg", 60, 40);
        }
        finally
        {
            workspace.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task AffinitySelectsTheLargestEmbeddedPng()
    {
        var bytes = new byte[128].Concat(ImageFixtures.OpaquePng(16, 12))
            .Concat(ImageFixtures.TransparentPng(96, 48)).ToArray();
        var metadata = await Extract(new PaintDocumentPlugin(), ".afphoto", bytes);
        Assert.Equal(96L, Assert.IsType<long>(metadata[KnownPropertyKeys.Width]));
        AssertPreview(Assert.Single(await Preview(new PaintDocumentPreviewPlugin(), ".afphoto", bytes)),
            "image/png", 96, 48);
    }

    [Fact]
    public async Task XcfReadsThePropertyListAndFlattensTheLayer()
    {
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "tiny-layer.xcf"));
        var metadata = await Extract(new PaintDocumentPlugin(), ".xcf", bytes);
        Assert.Equal(4L, Assert.IsType<long>(metadata[KnownPropertyKeys.Width]));
        Assert.Equal(1L, Assert.IsType<long>(metadata[KnownPropertyKeys.LayerCount]));
        Assert.Equal("Test layer", Assert.IsType<string>(metadata[KnownPropertyKeys.Comment]));
        AssertPreview(Assert.Single(await Preview(new PaintDocumentPreviewPlugin(), ".xcf", bytes)),
            "image/png", 4, 2);
    }

    [Theory]
    [InlineData(".wmf")]
    [InlineData(".emf")]
    public async Task MetafileFrameProducesTwipDimensions(string extension)
    {
        var bytes = extension == ".wmf" ? PlaceableWmf() : EnhancedMetafile();
        var metadata = await Extract(new VectorImagePlugin(XmpTestServices.Empty), extension, bytes);
        Assert.Equal(1440L, Assert.IsType<long>(metadata[KnownPropertyKeys.Width]));
        Assert.Equal(720L, Assert.IsType<long>(metadata[KnownPropertyKeys.Height]));
        var preview = await Preview(new VectorImagePreviewPlugin(), extension, bytes);
        if (!NativeImageReader.CanRead(extension == ".wmf" ? MagickFormat.Wmf : MagickFormat.Emf))
        {
            Assert.Empty(preview);
        }
        else
        {
            var artifact = Assert.Single(preview);
            Assert.InRange(artifact.Length, 1, 4 * 1024 * 1024);
            var (width, height) = ImageFixtures.Dimensions(artifact);
            Assert.InRange(Math.Max(width, height), 1, 512);
        }
    }

    private static byte[] PlaceableWmf()
    {
        var bytes = new byte[46];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, 0x9ac6cdd7);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(10), 1440);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(12), 720);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(14), 1440);
        ushort checksum = 0;
        for (var offset = 0; offset < 20; offset += 2)
        {
            checksum ^= BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset));
        }
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(20), checksum);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(22), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(24), 9);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(26), 0x0300);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(28), 12);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(34), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(40), 3);
        return bytes;
    }

    private static byte[] EnhancedMetafile()
    {
        var bytes = new byte[108];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), 88);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(16), 96);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(20), 48);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(32), 2540);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(36), 1270);
        " EMF"u8.CopyTo(bytes.AsSpan(40));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(44), 0x10000);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(48), bytes.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(52), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(56), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(72), 960);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(76), 480);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(80), 254);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(84), 127);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(88), 14);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(92), 20);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(104), 20);
        return bytes;
    }

    [Fact]
    public async Task RawCameraMeasurementsAreGatheredAsNumbers()
    {
        static MetadataFixtures.TiffEntry Rational(ushort tag, uint numerator, uint denominator)
        {
            var bytes = new byte[8];
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, numerator);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), denominator);
            return new MetadataFixtures.TiffEntry(tag, 5, 1, bytes);
        }

        var data = MetadataFixtures.TiffWithSubIfd(littleEndian: true, [],
            [Rational(0x829D, 28, 10), Rational(0x829A, 1, 400), Rational(0x920A, 355, 10)]);

        var fields = await Extract(new RawImagePlugin(XmpTestServices.Empty), ".dng", data);

        Assert.Equal(2.8, Assert.IsType<double>(fields[KnownPropertyKeys.Aperture]));
        Assert.Equal(0.0025, Assert.IsType<double>(fields[KnownPropertyKeys.ExposureTime]));
        Assert.Equal(35.5, Assert.IsType<double>(fields[KnownPropertyKeys.FocalLength]));
    }

    [Fact]
    public async Task TruncatedSourcesAndUnavailableArtifactsDoNotFailExtraction()
    {
        Assert.Empty(await Extract(new RawImagePlugin(XmpTestServices.Empty), ".nef", [1, 2]));
        Assert.Empty(await Preview(new RawImagePreviewPlugin(), ".nef", [1, 2]));
        Assert.Empty(await Extract(new PaintDocumentPlugin(), ".clip", "SQLite format 3\0"u8.ToArray()));
        Assert.Empty(await Preview(new VectorImagePreviewPlugin(), ".svg", "<svg>"u8.ToArray()));
    }

    [Fact]
    public async Task NewProvidersHonorCancellationBeforeReading()
    {
        using var source = new MeteredImageStream([1]);
        var token = new CancellationToken(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            GatheringTestInput.GatherAsync(new RawImagePlugin(XmpTestServices.Empty), ".dng", source, token: token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            GatheringTestInput.GatherAsync(new PaintDocumentPreviewPlugin(), ".xcf", source, token: token));
    }

    [Theory]
    [InlineData(".dng", false, 4)]
    [InlineData(".dng", true, 32)]
    [InlineData(".psb", false, 4)]
    [InlineData(".psb", true, 32)]
    [InlineData(".xcf", false, 1)]
    [InlineData(".xcf", true, 0)]
    [InlineData(".clip", false, 64)]
    [InlineData(".afphoto", true, 64)]
    public async Task LargeSourcesNeverReadPastTheFormatCap(string extension, bool preview, int mebibytes)
    {
        using var source = new SparseImageStream();
        IMetadataGathererCapability provider = (extension, preview) switch
        {
            (".dng", true) => new RawImagePreviewPlugin(),
            (".psb", true) => new PhotoshopDocumentPreviewPlugin(),
            (_, true) => new PaintDocumentPreviewPlugin(),
            (".dng", false) => new RawImagePlugin(XmpTestServices.Empty),
            (".psb", false) => new PhotoshopDocumentPlugin(XmpTestServices.Empty),
            _ => new PaintDocumentPlugin()
        };

        Assert.Empty(await GatheringTestInput.GatherAsync(provider, extension, source));
        Assert.Equal(mebibytes * 1024L * 1024, source.BytesRead);
    }

    private sealed class SparseImageStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => 129 * 1024 * 1024;
        public override long Position { get; set; }
        public long BytesRead { get; private set; }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Assert.Equal(BytesRead, Position);
            Assert.InRange(buffer.Length, 1, 256 * 1024);
            buffer.Span.Clear();
            BytesRead += buffer.Length;
            Position += buffer.Length;
            return ValueTask.FromResult(buffer.Length);
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Fact]
    public void MagickLimitsAreAppliedAndMetafileSupportFollowsTheNativeBuild()
    {
        _ = new PaintDocumentPreviewPlugin();
        Assert.Equal(256UL * 1024 * 1024, ResourceLimits.Memory);
        Assert.Equal(0UL, ResourceLimits.Disk);
        Assert.Equal(8192UL, ResourceLimits.Width);
        Assert.Equal(8192UL, ResourceLimits.Height);
        Assert.Equal(30UL, ResourceLimits.Time);
        foreach (var coder in new[] { MagickFormat.Wmf, MagickFormat.Emf })
        {
            Assert.Equal(MagickNET.SupportedFormats.Any(format => format.Format == coder && format.SupportsReading),
                NativeImageReader.CanRead(coder));
        }
    }

    private static byte[] PhotoshopHeader(ushort version, int length)
    {
        var bytes = new byte[length];
        "8BPS"u8.CopyTo(bytes);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(4), version);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(12), 3);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(14), 480);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(18), 640);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(22), 8);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(24), 3);
        return bytes;
    }

    private static void AddEntry(ZipArchive archive, string name, byte[] bytes)
    {
        using var entry = archive.CreateEntry(name).Open();
        entry.Write(bytes);
    }

    private static async Task<Dictionary<string, object>> Extract(IMetadataGathererCapability capability, string extension, byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        return await GatheringTestInput.GatherAsync(capability, extension, stream);
    }

    private static async Task<byte[][]> Preview(IMetadataGathererCapability capability, string extension, byte[] bytes)
    {
        var properties = await Extract(capability, extension, bytes);
        return properties.TryGetValue(KnownPropertyKeys.Thumbnail, out var image)
            ? [Assert.IsType<byte[]>(image)]
            : [];
    }

    private static void AssertPreview(byte[] artifact, string mimeType, int width, int height)
    {

        Assert.InRange(artifact.Length, 1, 4 * 1024 * 1024);
        Assert.Equal((width, height), ImageFixtures.Dimensions(artifact));
    }

    private static void AssertPair(IMetadataGathererCapability metadata, IMetadataGathererCapability preview,
        string schema, string[] extensions)
    {
        foreach (var extension in extensions)
        {
            using var input = new MetadataGatheringInput { FileName = "test" + extension };
            Assert.True(metadata.IsSupported(input));
            Assert.True(preview.IsSupported(input));
        }
    }
}
