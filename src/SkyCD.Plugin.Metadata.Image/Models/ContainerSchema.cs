using System.Collections.Generic;
using System;
using SkyCD.SDK.Capabilities.Properties;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image.Models;

internal static class ContainerSchema
{
    public static readonly IReadOnlyList<string> PreviewPropertyKeys = [KnownPropertyKeys.Thumbnail];

    public static readonly IReadOnlyDictionary<string, string> RawUnits = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [KnownPropertyKeys.Width] = "px",
        [KnownPropertyKeys.Height] = "px",
        [KnownPropertyKeys.RotationDegrees] = "deg",
        [KnownPropertyKeys.FocalLength] = "mm"
    };
    public static readonly IReadOnlyList<string> RawPropertyKeys = [
        KnownPropertyKeys.Format, KnownPropertyKeys.Width, KnownPropertyKeys.Height,
        KnownPropertyKeys.Orientation, KnownPropertyKeys.RotationDegrees, KnownPropertyKeys.CapturedAt,
        KnownPropertyKeys.CameraMake, KnownPropertyKeys.CameraModel, KnownPropertyKeys.LensModel, KnownPropertyKeys.Iso,
        KnownPropertyKeys.Aperture, KnownPropertyKeys.ExposureTime, KnownPropertyKeys.FocalLength,
        KnownPropertyKeys.Software, MetadataPropertyNames.Tags,
        KnownPropertyKeys.Comment, KnownPropertyKeys.Rating
    ];

    public static readonly IReadOnlyList<string> DocumentPropertyKeys = [
        KnownPropertyKeys.Format, KnownPropertyKeys.Width, KnownPropertyKeys.Height, KnownPropertyKeys.Title,
        KnownPropertyKeys.Author, KnownPropertyKeys.Software, KnownPropertyKeys.ColorMode, KnownPropertyKeys.BitDepth,
        KnownPropertyKeys.LayerCount, KnownPropertyKeys.CapturedAt, MetadataPropertyNames.Tags,
        KnownPropertyKeys.Comment, KnownPropertyKeys.Rating
    ];
}
