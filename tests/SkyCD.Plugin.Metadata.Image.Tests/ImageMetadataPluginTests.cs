using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Image.Exceptions;
using SkyCD.Plugin.Metadata.Image.Parsing;
using Xunit;
using SkyCD.Plugin.Metadata.Image.Models;

namespace SkyCD.Plugin.Metadata.Image.Tests;

public class ImageMetadataPluginTests
{
    [Fact]
    public void Descriptor_ClaimsTheDocumentedImageTypes()
    {
        var descriptor = new ImageMetadataPlugin(new RecordingTranslationService(), XmpTestServices.Empty);

        Assert.Equal(ImageSchema.Extensions, descriptor.SupportedExtensions);
        Assert.Equal(ImageSchema.ContentTypes, descriptor.SupportedContentTypes);

        Assert.Contains(descriptor.SupportedExtensions, extension => extension == ".jpg");
        Assert.Contains(descriptor.SupportedExtensions, extension => extension == ".png");
        Assert.Contains(descriptor.SupportedExtensions, extension => extension == ".webp");
        Assert.Contains(descriptor.SupportedExtensions, extension => extension == ".gif");
        Assert.Contains(descriptor.SupportedExtensions, extension => extension == ".bmp");
        Assert.Contains(descriptor.SupportedExtensions, extension => extension == ".ico");
    }

    [Fact]
    public void Descriptor_ClaimsModernFormatsOnlyWhenRuntimeCodecSupportsThem()
    {
        var descriptor = new ImageMetadataPlugin(new RecordingTranslationService(), XmpTestServices.Empty);

        Assert.Equal(NativeImageReader.CanReadHeif, descriptor.SupportedExtensions.Contains(".heic"));
        Assert.Equal(NativeImageReader.CanReadHeif, descriptor.SupportedExtensions.Contains(".heif"));
        Assert.Equal(NativeImageReader.CanReadHeif, descriptor.SupportedContentTypes.Contains("image/heic"));
        Assert.Equal(NativeImageReader.CanReadHeif, descriptor.SupportedContentTypes.Contains("image/heif"));
        Assert.Equal(NativeImageReader.CanReadAvif, descriptor.SupportedExtensions.Contains(".avif"));
        Assert.Equal(NativeImageReader.CanReadAvif, descriptor.SupportedContentTypes.Contains("image/avif"));
    }

    [Fact]
    public async Task Bmp_ReportsDimensionsFormatAndSingleFrame()
    {
        var result = await ExtractAsync(ImageFixtures.Bmp(24, 16), ".bmp", "image/bmp");

        Assert.Equal(24L, Integer(result, KnownPropertyKeys.Width));
        Assert.Equal(16L, Integer(result, KnownPropertyKeys.Height));
        Assert.Equal("bmp", Text(result, KnownPropertyKeys.Format));
        Assert.Equal(1L, Integer(result, KnownPropertyKeys.FrameCount));
    }

    [Fact]
    public async Task Ico_ReportsDimensionsAndFormat()
    {
        var result = await ExtractAsync(ImageFixtures.Ico(24, 16), ".ico", "image/vnd.microsoft.icon");

        Assert.Equal(24L, Integer(result, KnownPropertyKeys.Width));
        Assert.Equal(16L, Integer(result, KnownPropertyKeys.Height));
        Assert.Equal("ico", Text(result, KnownPropertyKeys.Format));
        Assert.Equal(1L, Integer(result, KnownPropertyKeys.FrameCount));
    }

    [Fact]
    public async Task Avif_WhenRuntimeCodecSupportsIt_ReportsDimensionsAndFormat()
    {
        if (!NativeImageReader.CanReadAvif)
        {
            return;
        }

        var result = await ExtractAsync(ImageFixtures.Avif(24, 16), ".avif", "image/avif");

        Assert.Equal(24L, Integer(result, KnownPropertyKeys.Width));
        Assert.Equal(16L, Integer(result, KnownPropertyKeys.Height));
        Assert.Equal("avif", Text(result, KnownPropertyKeys.Format));
        Assert.Equal(1L, Integer(result, KnownPropertyKeys.FrameCount));
    }

    [Fact]
    public async Task Heic_WhenRuntimeCodecSupportsIt_ReportsDimensionsAndHeifFormat()
    {
        if (!NativeImageReader.CanReadHeif)
        {
            return;
        }

        var result = await ExtractAsync(ImageFixtures.Heic(), ".heic", "image/heic");

        Assert.Equal(8L, Integer(result, KnownPropertyKeys.Width));
        Assert.Equal(8L, Integer(result, KnownPropertyKeys.Height));
        Assert.Equal("heif", Text(result, KnownPropertyKeys.Format));
        Assert.Equal(1L, Integer(result, KnownPropertyKeys.FrameCount));
    }

    [Fact]
    public async Task TruncatedModernContainer_IsSkippedWhenUnclaimedOrFailsWithADecodeError()
    {
        var bytes = ImageFixtures.IsoMediaHeader("heic");
        var plugin = new ImageMetadataPlugin(new RecordingTranslationService(), services: new XmpTestServices(XmpTestServices.Reader));

        if (!NativeImageReader.CanReadHeif)
        {
            using var source = new MeteredImageStream(bytes);
            Assert.Empty(await GatheringTestInput.GatherAsync(plugin, ".heic", source, "image/heic"));
            return;
        }

        await Assert.ThrowsAnyAsync<ImageDecodeException>(
            () => ExtractAsync(bytes, ".heic", "image/heic"));
    }

    [Fact]
    public async Task TransparentPng_ReportsDimensionsFormatAndAlpha()
    {
        var result = await ExtractAsync(ImageFixtures.TransparentPng(30, 12), ".png", "image/png");

        Assert.Equal(30L, Integer(result, KnownPropertyKeys.Width));
        Assert.Equal(12L, Integer(result, KnownPropertyKeys.Height));
        Assert.Equal("png", Text(result, KnownPropertyKeys.Format));
        Assert.True(Boolean(result, KnownPropertyKeys.HasAlpha));
        Assert.False(Boolean(result, KnownPropertyKeys.IsAnimated));
        Assert.Equal(1L, Integer(result, KnownPropertyKeys.FrameCount));
    }

    [Fact]
    public async Task OpaqueJpeg_ReportsNoAlphaAndUprightOrientation()
    {
        var result = await ExtractAsync(ImageFixtures.Jpeg(24, 16), ".jpg", "image/jpeg");

        Assert.Equal(24L, Integer(result, KnownPropertyKeys.Width));
        Assert.Equal(16L, Integer(result, KnownPropertyKeys.Height));
        Assert.Equal("jpeg", Text(result, KnownPropertyKeys.Format));
        Assert.False(Boolean(result, KnownPropertyKeys.HasAlpha));
        Assert.Equal(1L, Integer(result, KnownPropertyKeys.Orientation));
        Assert.Equal(0L, Integer(result, KnownPropertyKeys.RotationDegrees));
    }

    [Fact]
    public async Task Webp_ReportsItsContainerFormat()
    {
        var result = await ExtractAsync(ImageFixtures.Webp(16, 16), ".webp", "image/webp");

        Assert.Equal("webp", Text(result, KnownPropertyKeys.Format));
        Assert.Equal(16L, Integer(result, KnownPropertyKeys.Width));
    }

    [Fact]
    public async Task RotatedJpeg_ReportsDisplayDimensionsRatherThanStoredOnes()
    {
        var result = await ExtractAsync(ImageFixtures.JpegWithExif(40, 20, orientation: 6), ".jpg", "image/jpeg");

        Assert.Equal(6L, Integer(result, KnownPropertyKeys.Orientation));
        Assert.Equal(90L, Integer(result, KnownPropertyKeys.RotationDegrees));
        Assert.Equal(20L, Integer(result, KnownPropertyKeys.Width));
        Assert.Equal(40L, Integer(result, KnownPropertyKeys.Height));
        Assert.Equal(40L, Integer(result, KnownPropertyKeys.Height));
    }

    [Theory]
    [InlineData((ushort)1, 0)]
    [InlineData((ushort)3, 180)]
    [InlineData((ushort)6, 90)]
    [InlineData((ushort)8, 270)]
    public async Task ExifOrientation_IsPublishedAsBothCodeAndRotation(ushort orientation, int expectedDegrees)
    {
        var result = await ExtractAsync(ImageFixtures.JpegWithExif(20, 20, orientation), ".jpg", "image/jpeg");

        Assert.Equal(orientation, Integer(result, KnownPropertyKeys.Orientation));
        Assert.Equal(expectedDegrees, Integer(result, KnownPropertyKeys.RotationDegrees));
    }

    [Fact]
    public async Task ExifCaptureDate_IsReportedAsATypedTimestamp()
    {
        var capturedAt = new DateTime(2023, 7, 4, 12, 34, 56, DateTimeKind.Unspecified);
        var result = await ExtractAsync(ImageFixtures.JpegWithExif(16, 16, orientation: 1, capturedAt), ".jpg", "image/jpeg");

        var value = Assert.IsType<DateTimeOffset>(result[KnownPropertyKeys.CapturedAt]);
        Assert.Equal(new DateTimeOffset(2023, 7, 4, 12, 34, 56, TimeSpan.Zero), value);
    }

    [Fact]
    public async Task SourceWithoutExif_OmitsTheCaptureDateInsteadOfGuessing()
    {
        var result = await ExtractAsync(ImageFixtures.Jpeg(16, 16), ".jpg", "image/jpeg");

        Assert.DoesNotContain(KnownPropertyKeys.CapturedAt, result.Keys);
    }

    [Fact]
    public async Task JpegXmp_ProvidesTagsCommentAndRating()
    {
        var image = ImageFixtures.WithXmp(
            ImageFixtures.Jpeg(24, 16),
            ImageFixtures.Xmp(
                keywords: ["sunset", "beach"],
                description: "Golden hour over the bay",
                rating: 4));

        var result = await ExtractAsync(image, ".jpg", "image/jpeg");

        Assert.Equal("sunset; beach", Text(result, KnownPropertyKeys.Tags));
        Assert.Equal("Golden hour over the bay", Text(result, KnownPropertyKeys.Comment));
        Assert.Equal(4L, Integer(result, KnownPropertyKeys.Rating));
        Assert.Equal(24L, Integer(result, KnownPropertyKeys.Width));
    }

    [Fact]
    public async Task JpegPhotoshopIptc_ProvidesKeywordsAndCaption()
    {
        var image = ImageFixtures.WithIptc(ImageFixtures.Jpeg(8, 8),
            (25, "alpha"), (25, "beta"), (120, "Caption written by the IPTC editor"));

        var result = await ExtractAsync(image, ".jpg", "image/jpeg");

        Assert.Equal("alpha; beta", Text(result, KnownPropertyKeys.Tags));
        Assert.Equal("Caption written by the IPTC editor", Text(result, KnownPropertyKeys.Comment));
    }

    [Fact]
    public async Task JpegCommentSegment_IsUsedWhenThePacketHasNoCaption()
    {
        var image = ImageFixtures.WithComment(ImageFixtures.Jpeg(8, 8), "Legacy comment");

        var result = await ExtractAsync(image, ".jpg", "image/jpeg");

        Assert.Equal("Legacy comment", Text(result, KnownPropertyKeys.Comment));
        Assert.DoesNotContain(KnownPropertyKeys.Tags, result.Keys);
    }

    [Fact]
    public async Task JpegWithoutPortableTags_OmitsTheTagFields()
    {
        var result = await ExtractAsync(ImageFixtures.Jpeg(8, 8), ".jpg", "image/jpeg");

        Assert.DoesNotContain(KnownPropertyKeys.Tags, result.Keys);
        Assert.DoesNotContain(KnownPropertyKeys.Comment, result.Keys);
        Assert.DoesNotContain(KnownPropertyKeys.Rating, result.Keys);
    }

    [Fact]
    public async Task PngTextChunks_ProvideKeywordsAndComment()
    {
        var image = ImageFixtures.WithPngText(ImageFixtures.OpaquePng(8, 8), "Keywords", "cats, dogs");
        image = ImageFixtures.WithPngText(image, "Comment", "Two pets on a sofa");

        var result = await ExtractAsync(image, ".png", "image/png");

        Assert.Equal("cats, dogs", Text(result, KnownPropertyKeys.Tags));
        Assert.Equal("Two pets on a sofa", Text(result, KnownPropertyKeys.Comment));
        Assert.Equal(8L, Integer(result, KnownPropertyKeys.Width));
    }

    [Fact]
    public async Task PngXmpChunk_ProvidesRating()
    {
        var image = ImageFixtures.WithPngXmp(ImageFixtures.TransparentPng(8, 8),
            ImageFixtures.Xmp(keywords: ["mountain"], rating: 5));

        var result = await ExtractAsync(image, ".png", "image/png");

        Assert.Equal("mountain", Text(result, KnownPropertyKeys.Tags));
        Assert.Equal(5L, Integer(result, KnownPropertyKeys.Rating));
    }

    [Fact]
    public async Task WebpXmp_ProvidesTagsAndComment()
    {
        var image = ImageFixtures.WithWebpXmp(ImageFixtures.Webp(16, 16),
            ImageFixtures.Xmp(keywords: ["archive"], description: "Stored losslessly"));

        var result = await ExtractAsync(image, ".webp", "image/webp");

        Assert.Equal("archive", Text(result, KnownPropertyKeys.Tags));
        Assert.Equal("Stored losslessly", Text(result, KnownPropertyKeys.Comment));
        Assert.Equal("webp", Text(result, KnownPropertyKeys.Format));
    }

    [Fact]
    public async Task GifCarriesNoPortableTags()
    {
        var result = await ExtractAsync(ImageFixtures.AnimatedGif(4, 4, frameCount: 2), ".gif", "image/gif");

        Assert.DoesNotContain(KnownPropertyKeys.Tags, result.Keys);
        Assert.DoesNotContain(KnownPropertyKeys.Comment, result.Keys);
        Assert.DoesNotContain(KnownPropertyKeys.Rating, result.Keys);
    }

    [Fact]
    public async Task AnimatedGif_ReportsFrameCountAndTheAnimationFlag()
    {
        var result = await ExtractAsync(ImageFixtures.AnimatedGif(4, 4, frameCount: 3), ".gif", "image/gif");

        Assert.Equal("gif", Text(result, KnownPropertyKeys.Format));
        Assert.Equal(3L, Integer(result, KnownPropertyKeys.FrameCount));
        Assert.True(Boolean(result, KnownPropertyKeys.IsAnimated));
    }

    [Fact]
    public async Task StillImage_ReportsASingleFrame()
    {
        var result = await ExtractAsync(ImageFixtures.OpaquePng(8, 8), ".png", "image/png");

        Assert.Equal(1L, Integer(result, KnownPropertyKeys.FrameCount));
        Assert.False(Boolean(result, KnownPropertyKeys.IsAnimated));
    }

    [Fact]
    public async Task CorruptSource_FailsWithADecodeError()
    {
        await Assert.ThrowsAnyAsync<ImageDecodeException>(
            () => ExtractAsync(ImageFixtures.NotAnImage(), ".jpg", "image/jpeg"));
    }

    [Fact]
    public async Task TruncatedImage_FailsWithADecodeError()
    {
        var truncated = ImageFixtures.Truncated(ImageFixtures.Jpeg(60, 40));

        await Assert.ThrowsAnyAsync<ImageDecodeException>(() => ExtractAsync(truncated, ".jpg", "image/jpeg"));
    }

    [Fact]
    public async Task EmptySource_FailsWithADecodeError()
    {
        await Assert.ThrowsAnyAsync<ImageDecodeException>(() => ExtractAsync([], ".png", "image/png"));
    }

    [Fact]
    public async Task OversizedSource_IsRejectedBeforeAnyByteIsRead()
    {
        var image = ImageFixtures.Jpeg(200, 200);
        using var source = new MeteredImageStream(image);
        var plugin = new ImageMetadataPlugin(new RecordingTranslationService(), XmpTestServices.Empty, new ImagePluginOptions(maxSourceBytes: image.Length - 1));

        await Assert.ThrowsAsync<ImageSourceTooLargeException>(() => GatheringTestInput.GatherAsync(plugin, ".jpg", source, "image/jpeg", token: CancellationToken.None));

        Assert.Equal(0, source.ChargedBytes);
    }

    [Fact]
    public async Task Extraction_LeavesTheSourceBytesUnchanged()
    {
        var image = ImageFixtures.JpegWithExif(32, 24, orientation: 3, new DateTime(2020, 5, 6, 7, 8, 9));
        var before = (byte[])image.Clone();

        await ExtractAsync(image, ".jpg", "image/jpeg");

        Assert.Equal(before, image);
    }

    [Fact]
    public async Task CancelledToken_StopsBeforeReadingTheSource()
    {
        var image = ImageFixtures.Jpeg(16, 16);
        using var source = new MeteredImageStream(image);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GatheringTestInput.GatherAsync(new ImageMetadataPlugin(new RecordingTranslationService(), XmpTestServices.Empty), ".jpg", source, "image/jpeg", token: cancelled.Token));

        Assert.Equal(0, source.ChargedBytes);
    }

    [Fact]
    public async Task MetadataReads_ChargeEachByteExactlyOnce()
    {
        var image = ImageFixtures.JpegWithExif(1600, 1200, orientation: 1, new DateTime(2019, 3, 2, 1, 0, 0));
        using var source = new MeteredImageStream(image);

        var result = await GatheringTestInput.GatherAsync(new ImageMetadataPlugin(new RecordingTranslationService(), XmpTestServices.Empty), ".jpg", source, "image/jpeg", token: CancellationToken.None);

        Assert.Equal(1600L, Integer(result, KnownPropertyKeys.Width));
        Assert.Equal(image.Length, source.ChargedBytes);
        Assert.True(source.ReadCount < 64, $"A {image.Length} byte source took {source.ReadCount} host reads.");
    }

    [Fact]
    public async Task ExhaustedHostBudget_FailsOnThePluginStackRatherThanInsideTheDecoder()
    {
        // Regression guard: Skia pulls bytes through a native callback, so a budget exception raised while
        // the decoder is reading cannot cross back into managed code and takes the process down with it.
        // The plugin therefore reads the source itself, where the failure is an ordinary provider error.
        var image = ImageFixtures.Jpeg(200, 200);
        using var source = new MeteredImageStream(image, budget: 64);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => GatheringTestInput.GatherAsync(new ImageMetadataPlugin(new RecordingTranslationService(), XmpTestServices.Empty), ".jpg", source, "image/jpeg"));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => GatheringTestInput.GatherAsync(new ImagePreviewPlugin(), ".jpg", source, "image/jpeg"));
    }

    [Fact]
    public async Task MalformedExif_IsIgnoredAndGeometryIsStillReported()
    {
        var image = ImageFixtures.JpegWithExif(24, 16, orientation: 1, new DateTime(2023, 7, 4, 12, 34, 56));
        ImageFixtures.CorruptExifIfdOffset(image);

        var result = await ExtractAsync(image, ".jpg", "image/jpeg");

        Assert.Equal(24L, Integer(result, KnownPropertyKeys.Width));
        Assert.Equal(16L, Integer(result, KnownPropertyKeys.Height));
        Assert.DoesNotContain(KnownPropertyKeys.CapturedAt, result.Keys);
    }

    private static async Task<Dictionary<string, object>> ExtractAsync(byte[] image, string extension, string contentType)
    {
        using var source = new MeteredImageStream(image);
        return await GatheringTestInput.GatherAsync(new ImageMetadataPlugin(new RecordingTranslationService(), services: new XmpTestServices(XmpTestServices.Reader)),
            extension, source, contentType);
    }

    private static long Integer(IReadOnlyDictionary<string, object> result, string key) =>
        Assert.IsType<long>(result[key]);

    private static string Text(IReadOnlyDictionary<string, object> result, string key) =>
        Assert.IsType<string>(result[key]);

    private static bool Boolean(IReadOnlyDictionary<string, object> result, string key) =>
        Assert.IsType<bool>(result[key]);
}
