using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ImageMagick;
using ImageMagick.Formats;
using SkiaSharp;
using SkyCD.Plugin.Metadata.Image.Exceptions;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.SDK.Capabilities.Media;
using static SkyCD.Plugin.Metadata.Image.Parsing.ContainerReader;

namespace SkyCD.Plugin.Metadata.Image.Parsing;

internal static class NativeImageReader
{
    private static readonly Lazy<HashSet<MagickFormat>> Formats = new(Initialize);

    public static void EnsureInitialized() => _ = Formats.Value;

    public static bool CanRead(MagickFormat format) => Formats.Value.Contains(format);

    public static bool CanReadHeif => CanRead(MagickFormat.Heic) || CanRead(MagickFormat.Heif);

    public static bool CanReadAvif => CanRead(MagickFormat.Avif);

    public static bool CanReadModern(byte[] data) =>
        IsModernContainer(data) && (CanReadHeif || CanReadAvif);

    public static bool IsModernContainer(ReadOnlySpan<byte> data)
    {
        if (data.Length < 12 || !data.Slice(4, 4).SequenceEqual("ftyp"u8))
        {
            return false;
        }

        var boxSize = BinaryPrimitives.ReadUInt32BigEndian(data);
        var end = Math.Min(data.Length, (int)Math.Min(boxSize, 256u));
        if (end < 12)
        {
            return false;
        }

        if (IsModernBrand(data.Slice(8, 4)))
        {
            return true;
        }

        for (var offset = 16; offset + 4 <= end; offset += 4)
        {
            if (IsModernBrand(data.Slice(offset, 4)))
            {
                return true;
            }
        }

        return false;
    }

    public static ImageProbeInfo ProbeModern(byte[] data)
    {
        EnsureInitialized();
        try
        {
            using var image = new MagickImage();
            image.Ping(data, new MagickReadSettings { FrameIndex = 0, FrameCount = 1 });
            if (!IsModernFormat(image.Format))
            {
                throw new ImageUnrecognizedContainerException();
            }

            var storedWidth = (int)image.Width;
            var storedHeight = (int)image.Height;
            if (storedWidth <= 0 || storedHeight <= 0)
            {
                throw new ImageEmptyDimensionsException(storedWidth, storedHeight);
            }

            var orientation = (int)image.Orientation is >= 1 and <= 8 and var value ? value : 1;
            var rotation = ImageDecoder.RotationDegrees((SKEncodedOrigin)orientation);
            var swapsAxes = rotation is 90 or 270;
            return new ImageProbeInfo(
                storedWidth,
                storedHeight,
                swapsAxes ? storedHeight : storedWidth,
                swapsAxes ? storedWidth : storedHeight,
                ModernFormatName(image.Format),
                image.HasAlpha,
                orientation,
                rotation,
                1);
        }
        catch (MagickException)
        {
            throw new ImagePixelDecodeException();
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException
            or TypeInitializationException or BadImageFormatException)
        {
            throw new ImageUnrecognizedContainerException();
        }
    }

    public static ImageThumbnail RenderModernThumbnail(
        byte[] data,
        ImageProbeInfo probe,
        int maxDimension,
        int jpegQuality,
        CancellationToken cancellationToken)
    {
        EnsureInitialized();
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var settings = new MagickReadSettings { FrameIndex = 0, FrameCount = 1 };
            using var image = new MagickImage(data, settings);
            cancellationToken.ThrowIfCancellationRequested();
            image.AutoOrient();
            var (width, height) = ImageDecoder.ScaleTo(probe.Width, probe.Height, maxDimension);
            if (width != image.Width || height != image.Height)
            {
                image.Resize((uint)width, (uint)height);
            }

            cancellationToken.ThrowIfCancellationRequested();
            image.Quality = (uint)jpegQuality;
            var encoded = probe.HasAlpha
                ? image.ToByteArray(MagickFormat.Png)
                : image.ToByteArray(MagickFormat.Jpeg);
            return new ImageThumbnail(
                probe.HasAlpha ? "image/png" : "image/jpeg",
                encoded,
                width,
                height);
        }
        catch (MagickException)
        {
            throw new ImagePixelDecodeException();
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException
            or TypeInitializationException or BadImageFormatException)
        {
            throw new ImageUnrecognizedContainerException();
        }
    }

    private static HashSet<MagickFormat> Initialize()
    {
        try
        {
            MagickNET.SetEnvironmentVariable("MAGICK_MAP_LIMIT", "512MiB");
            ResourceLimits.Memory = 256 * MiB;
            ResourceLimits.Disk = 0;
            ResourceLimits.Width = 8192;
            ResourceLimits.Height = 8192;
            ResourceLimits.Time = 30;
            return MagickNET.SupportedFormats.Where(format => format.SupportsReading)
                .Select(format => format.Format).ToHashSet();
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException
            or TypeInitializationException or BadImageFormatException)
        {
            return [];
        }
    }

    public static byte[]? Composite(byte[]? data, MagickFormat format, Input input)
    {
        if (data is null || format is not (MagickFormat.Psd or MagickFormat.Psb or MagickFormat.Xcf
            or MagickFormat.Wmf or MagickFormat.Emf) || !CanRead(format))
        {
            return null;
        }

        input.Token.ThrowIfCancellationRequested();
        var settings = new MagickReadSettings { Format = format, FrameIndex = 0, FrameCount = 1 };
        using var image = new MagickImage(data, settings);
        image.AutoOrient();
        var (width, height) = ImageDecoder.ScaleTo((int)image.Width, (int)image.Height, ThumbnailEdge);
        if (width != image.Width || height != image.Height)
        {
            image.Resize((uint)width, (uint)height);
        }

        return Thumbnail(image.ToByteArray(MagickFormat.Png), input.Token);
    }

    public static byte[]? RawThumbnail(byte[]? data, Input input, int orientation)
    {
        if (data is null || !CanRead(MagickFormat.Dng))
        {
            return null;
        }

        input.Token.ThrowIfCancellationRequested();
        var settings = new MagickReadSettings { Format = MagickFormat.Dng };
        settings.SetDefines(new DngReadDefines { ReadThumbnail = true, MaxRawMemory = 256 });
        using var image = new MagickImage();
        image.Ping(data, settings);
        return Thumbnail(image.GetProfile("dng:thumbnail")?.ToByteArray(), input.Token, orientation);
    }

    private static bool IsModernBrand(ReadOnlySpan<byte> brand) =>
        brand.SequenceEqual("avif"u8) || brand.SequenceEqual("avis"u8) ||
        brand.SequenceEqual("heic"u8) || brand.SequenceEqual("heix"u8) ||
        brand.SequenceEqual("heim"u8) || brand.SequenceEqual("heis"u8) ||
        brand.SequenceEqual("hevc"u8) || brand.SequenceEqual("hevx"u8) ||
        brand.SequenceEqual("heif"u8) || brand.SequenceEqual("mif1"u8) ||
        brand.SequenceEqual("msf1"u8);

    private static bool IsModernFormat(MagickFormat format) =>
        format is MagickFormat.Avif or MagickFormat.Heic or MagickFormat.Heif;

    private static string ModernFormatName(MagickFormat format) => format switch
    {
        MagickFormat.Avif => "avif",
        MagickFormat.Heic or MagickFormat.Heif => "heif",
        _ => format.ToString().ToLowerInvariant()
    };
}
