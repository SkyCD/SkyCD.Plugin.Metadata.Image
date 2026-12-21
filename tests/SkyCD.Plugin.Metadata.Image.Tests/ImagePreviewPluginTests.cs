using SkyCD.SDK.Database.Catalog.Properties;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkiaSharp;
using SkyCD.SDK.Scanning.Metadata.Gathering;
using SkyCD.Plugin.Metadata.Image.Exceptions;
using SkyCD.Plugin.Metadata.Image.Parsing;
using Xunit;
using SkyCD.Plugin.Metadata.Image.Models;

namespace SkyCD.Plugin.Metadata.Image.Tests;

public class ImagePreviewPluginTests
{
    [Fact]
    public void Descriptor_ClaimsTheDocumentedImageTypes()
    {
        var descriptor = new ImagePreviewPlugin();

        Assert.Equal(ImageSchema.Extensions, descriptor.SupportedExtensions);
        Assert.Equal(ImageSchema.ContentTypes, descriptor.SupportedContentTypes);

    }

    [Fact]
    public async Task LargeImage_IsScaledDownToTheLongestEdgeWithItsAspectRatio()
    {
        var thumbnail = await RenderAsync(ImageFixtures.Jpeg(1200, 800), ".jpg", "image/jpeg", maxDimension: 256);

        var (width, height) = ImageFixtures.Dimensions(thumbnail);
        Assert.Equal(256, width);
        Assert.Equal(171, height);
        Assert.True(Math.Abs(width / (double)height - 1200 / 800.0) < 0.02);
    }

    [Fact]
    public async Task SmallImage_IsNeverUpscaled()
    {
        var thumbnail = await RenderAsync(ImageFixtures.OpaquePng(24, 16), ".png", "image/png", maxDimension: 256);

        Assert.Equal((24, 16), ImageFixtures.Dimensions(thumbnail));
    }

    [Fact]
    public async Task VeryWideImage_KeepsAtLeastOnePixelOnTheShortEdge()
    {
        var thumbnail = await RenderAsync(ImageFixtures.OpaquePng(400, 3), ".png", "image/png", maxDimension: 64);

        var (width, height) = ImageFixtures.Dimensions(thumbnail);
        Assert.Equal(64, width);
        Assert.Equal(1, height);
    }

    [Fact]
    public async Task RotatedJpeg90_ProducesAnUprightPortraitThumbnail()
    {
        // The fixture stores 40x20 with its dark quadrant top-left; upright that quadrant belongs top-right.
        var thumbnail = await RenderAsync(
            ImageFixtures.JpegWithExif(40, 20, orientation: 6), ".jpg", "image/jpeg", maxDimension: 256);

        var (width, height) = ImageFixtures.Dimensions(thumbnail);
        Assert.Equal(20, width);
        Assert.Equal(40, height);
        Assert.True(IsDark(Pixel(thumbnail, width - 3, height / 4)), "The dark quadrant should have moved to the top right.");
        Assert.True(IsLight(Pixel(thumbnail, 2, height / 4)), "The top left should now be light.");
        Assert.True(IsLight(Pixel(thumbnail, width - 3, (height * 3) / 4)), "The bottom right should now be light.");
    }

    [Fact]
    public async Task RotatedJpeg180_MovesTheDarkQuadrantToTheBottomRight()
    {
        var thumbnail = await RenderAsync(
            ImageFixtures.JpegWithExif(40, 20, orientation: 3), ".jpg", "image/jpeg", maxDimension: 256);

        Assert.Equal((40, 20), ImageFixtures.Dimensions(thumbnail));
        Assert.True(IsDark(Pixel(thumbnail, 35, 15)));
        Assert.True(IsLight(Pixel(thumbnail, 5, 5)));
    }

    [Fact]
    public async Task MirroredJpeg_FlipsHorizontally()
    {
        var thumbnail = await RenderAsync(
            ImageFixtures.JpegWithExif(40, 20, orientation: 2), ".jpg", "image/jpeg", maxDimension: 256);

        Assert.Equal((40, 20), ImageFixtures.Dimensions(thumbnail));
        Assert.True(IsDark(Pixel(thumbnail, 35, 5)), "The dark quadrant should have mirrored to the top right.");
        Assert.True(IsLight(Pixel(thumbnail, 5, 5)));
    }

    [Fact]
    public async Task UprightJpeg_KeepsTheDarkQuadrantTopLeft()
    {
        var thumbnail = await RenderAsync(ImageFixtures.Jpeg(40, 20), ".jpg", "image/jpeg", maxDimension: 256);

        Assert.Equal((40, 20), ImageFixtures.Dimensions(thumbnail));
        Assert.True(IsDark(Pixel(thumbnail, 5, 5)));
        Assert.True(IsLight(Pixel(thumbnail, 35, 15)));
    }

    [Fact]
    public async Task TransparentPng_IsEncodedAsPngAndKeepsItsAlphaChannel()
    {
        var thumbnail = await RenderAsync(ImageFixtures.TransparentPng(30, 12), ".png", "image/png", maxDimension: 256);

        Assert.Equal((30, 12), ImageFixtures.Dimensions(thumbnail));
        Assert.Equal(0, Pixel(thumbnail, 2, 6).Alpha);
        Assert.True(Pixel(thumbnail, 26, 6).Alpha > 0);
    }

    [Fact]
    public async Task OpaqueJpeg_IsEncodedAsJpegAndStaysWithinTheHostArtifactBudget()
    {
        var thumbnail = await RenderAsync(ImageFixtures.Jpeg(900, 900), ".jpg", "image/jpeg", maxDimension: 512);

        Assert.Equal((512, 512), ImageFixtures.Dimensions(thumbnail));
        Assert.True(thumbnail.Length <= 4 * 1024 * 1024,
            $"Thumbnail was {thumbnail.Length} bytes, above the host artifact budget.");
    }

    [Fact]
    public async Task AnimatedGif_IsPreviewedByItsFirstFrameOnly()
    {
        var thumbnail = await RenderAsync(ImageFixtures.AnimatedGif(6, 4, frameCount: 4), ".gif", "image/gif", maxDimension: 256);

        Assert.Equal((6, 4), ImageFixtures.Dimensions(thumbnail));
        Assert.True(thumbnail.Length > 0);
    }

    [Fact]
    public async Task Bmp_IsScaledWithinTheThumbnailBound()
    {
        var thumbnail = await RenderAsync(ImageFixtures.Bmp(300, 200), ".bmp", "image/bmp", maxDimension: 64);

        var (width, height) = ImageFixtures.Dimensions(thumbnail);
        Assert.InRange(Math.Max(width, height), 1, 64);
        Assert.True(width == 64 && height is >= 42 and <= 43, $"Unexpected thumbnail size {width}x{height}.");
    }

    [Fact]
    public async Task Ico_IsRenderedAtItsSourceDimensions()
    {
        var thumbnail = await RenderAsync(ImageFixtures.Ico(24, 16), ".ico", "image/vnd.microsoft.icon", maxDimension: 256);

        Assert.Equal((24, 16), ImageFixtures.Dimensions(thumbnail));
        Assert.True(thumbnail.Length > 0);
    }

    [Fact]
    public async Task Avif_WhenRuntimeCodecSupportsIt_IsRenderedWithinTheThumbnailBound()
    {
        if (!NativeImageReader.CanReadAvif)
        {
            return;
        }

        var thumbnail = await RenderAsync(
            ImageFixtures.Avif(120, 80), ".avif", "image/avif", maxDimension: 64);

        var (width, height) = ImageFixtures.Dimensions(thumbnail);
        Assert.InRange(Math.Max(width, height), 1, 64);
        Assert.True(width == 64 && height is >= 42 and <= 43, $"Unexpected thumbnail size {width}x{height}.");
    }

    [Fact]
    public async Task Heic_WhenRuntimeCodecSupportsIt_IsRenderedAtItsSourceDimensions()
    {
        if (!NativeImageReader.CanReadHeif)
        {
            return;
        }

        var thumbnail = await RenderAsync(ImageFixtures.Heic(), ".heic", "image/heic", maxDimension: 256);

        Assert.Equal((8, 8), ImageFixtures.Dimensions(thumbnail));
        Assert.True(thumbnail.Length > 0);
    }

    [Fact]
    public async Task CorruptSource_FailsWithADecodeError()
    {
        await Assert.ThrowsAnyAsync<ImageDecodeException>(
            () => RenderAsync(ImageFixtures.NotAnImage(), ".jpg", "image/jpeg"));
    }

    [Fact]
    public async Task TruncatedImage_FailsWithADecodeError()
    {
        var truncated = ImageFixtures.Truncated(ImageFixtures.Jpeg(80, 60));

        await Assert.ThrowsAnyAsync<ImageDecodeException>(
            () => RenderAsync(truncated, ".jpg", "image/jpeg"));
    }

    [Fact]
    public async Task OversizedSource_IsRejectedBeforeAnyByteIsRead()
    {
        var image = ImageFixtures.Jpeg(120, 120);
        using var source = new MeteredImageStream(image);
        var plugin = new ImagePreviewPlugin(new ImagePluginOptions(maxSourceBytes: image.Length - 1));

        await Assert.ThrowsAsync<ImageSourceTooLargeException>(() => GatheringTestInput.GatherAsync(plugin, ".jpg", source, "image/jpeg"));

        Assert.Equal(0, source.ChargedBytes);
    }

    [Fact]
    public async Task CancelledToken_StopsBeforeReadingTheSource()
    {
        var image = ImageFixtures.Jpeg(32, 32);
        using var source = new MeteredImageStream(image);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GatheringTestInput.GatherAsync(new ImagePreviewPlugin(), ".jpg", source, "image/jpeg", token: cancelled.Token));

        Assert.Equal(0, source.ChargedBytes);
    }

    [Fact]
    public async Task Rendering_LeavesTheSourceBytesUnchanged()
    {
        var image = ImageFixtures.JpegWithExif(48, 32, orientation: 6, new DateTime(2022, 11, 12, 13, 14, 15));
        var before = (byte[])image.Clone();

        await RenderAsync(image, ".jpg", "image/jpeg", maxDimension: 32);

        Assert.Equal(before, image);
    }

    [Fact]
    public async Task Progress_IsReportedFromStartToFinish()
    {
        var fractions = new System.Collections.Generic.List<double>();
        var progress = new InlineProgress(value => fractions.Add(value.Fraction));
        var image = ImageFixtures.Jpeg(200, 100);

        using var source = new MeteredImageStream(image);
        await GatheringTestInput.GatherAsync(new ImagePreviewPlugin(), ".jpg", source, "image/jpeg", progress);

        Assert.Contains(fractions, fraction => fraction >= 0.99);
        Assert.All(fractions, fraction => Assert.InRange(fraction, 0, 1));
    }

    [Fact]
    public void Options_RejectValuesThatCannotBeHonoured()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ImagePluginOptions(maxThumbnailDimension: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ImagePluginOptions(jpegQuality: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ImagePluginOptions(jpegQuality: 101));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ImagePluginOptions(maxSourceBytes: 0));
    }

    private static async Task<byte[]> RenderAsync(
        byte[] image,
        string extension,
        string contentType,
        int maxDimension = 512)
    {
        var plugin = new ImagePreviewPlugin(new ImagePluginOptions(maxThumbnailDimension: maxDimension));
        using var source = new MeteredImageStream(image);

        var properties = await GatheringTestInput.GatherAsync(plugin, extension, source, contentType);
        return Assert.IsType<byte[]>(properties[KnownPropertyKeys.Thumbnail]);
    }

    private static SKColor Pixel(ReadOnlyMemory<byte> image, int x, int y)
    {
        using var bitmap = SKBitmap.Decode(image.Span)
                          ?? throw new InvalidOperationException("The thumbnail could not be decoded by the test.");
        return bitmap.GetPixel(x, y);
    }

    private static bool IsDark(SKColor color) => Luminance(color) < 96;

    private static bool IsLight(SKColor color) => Luminance(color) > 160;

    private static int Luminance(SKColor color) => (color.Red + color.Green + color.Blue) / 3;

    private sealed class InlineProgress(Action<MediaProgress> report) : IProgress<MediaProgress>
    {
        public void Report(MediaProgress value) => report(value);
    }
}
