using System.Collections.Generic;
using System;
using SkyCD.SDK.Capabilities.Properties;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image.Models;

internal static class ContainerSchema
{
    public static MediaMetadataSchema Preview { get; } = new("skycd.image.container.preview", 3, [KnownPropertyKeys.Thumbnail]);

    public static MediaMetadataSchema Raw { get; } = new("skycd.image.raw.metadata", 3,
    [
        KnownPropertyKeys.Format, KnownPropertyKeys.Width, KnownPropertyKeys.Height,
        KnownPropertyKeys.Orientation, KnownPropertyKeys.RotationDegrees, KnownPropertyKeys.CapturedAt,
        KnownPropertyKeys.CameraMake, KnownPropertyKeys.CameraModel, KnownPropertyKeys.LensModel, KnownPropertyKeys.Iso,
        KnownPropertyKeys.Aperture, KnownPropertyKeys.ExposureTime, KnownPropertyKeys.FocalLength,
        KnownPropertyKeys.Software, MetadataPropertyNames.Tags,
        KnownPropertyKeys.Comment, KnownPropertyKeys.Rating
    ], new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [KnownPropertyKeys.Width] = "px",
        [KnownPropertyKeys.Height] = "px",
        [KnownPropertyKeys.RotationDegrees] = "deg",
        [KnownPropertyKeys.FocalLength] = "mm"
    });

    public static MediaMetadataSchema Document { get; } = new("skycd.image.document.metadata", 3,
    [
        KnownPropertyKeys.Format, KnownPropertyKeys.Width, KnownPropertyKeys.Height, KnownPropertyKeys.Title,
        KnownPropertyKeys.Author, KnownPropertyKeys.Software, KnownPropertyKeys.ColorMode, KnownPropertyKeys.BitDepth,
        KnownPropertyKeys.LayerCount, KnownPropertyKeys.CapturedAt, MetadataPropertyNames.Tags,
        KnownPropertyKeys.Comment, KnownPropertyKeys.Rating
    ]);
}
