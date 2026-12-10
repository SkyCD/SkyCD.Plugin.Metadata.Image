using SkyCD.SDK.Capabilities.Properties;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image.Models;

internal static class ContainerSchema
{
    public static MediaMetadataSchema Preview { get; } = new("skycd.image.container.preview", 3, [new(KnownPropertyKeys.Thumbnail)]);

    public static MediaMetadataSchema Raw { get; } = new("skycd.image.raw.metadata", 3,
    [
        new(KnownPropertyKeys.Format), new(KnownPropertyKeys.Width, "px"), new(KnownPropertyKeys.Height, "px"),
        new(KnownPropertyKeys.Orientation), new(KnownPropertyKeys.RotationDegrees, "deg"), new(KnownPropertyKeys.CapturedAt),
        new(KnownPropertyKeys.CameraMake), new(KnownPropertyKeys.CameraModel), new(KnownPropertyKeys.LensModel), new(KnownPropertyKeys.Iso),
        new(KnownPropertyKeys.Aperture), new(KnownPropertyKeys.ExposureTime), new(KnownPropertyKeys.FocalLength, "mm"),
        new(KnownPropertyKeys.Software), new(MetadataPropertyNames.Tags),
        new(KnownPropertyKeys.Comment), new(KnownPropertyKeys.Rating)
    ]);

    public static MediaMetadataSchema Document { get; } = new("skycd.image.document.metadata", 3,
    [
        new(KnownPropertyKeys.Format), new(KnownPropertyKeys.Width), new(KnownPropertyKeys.Height), new(KnownPropertyKeys.Title),
        new(KnownPropertyKeys.Author), new(KnownPropertyKeys.Software), new(KnownPropertyKeys.ColorMode), new(KnownPropertyKeys.BitDepth),
        new(KnownPropertyKeys.LayerCount), new(KnownPropertyKeys.CapturedAt), new(MetadataPropertyNames.Tags),
        new(KnownPropertyKeys.Comment), new(KnownPropertyKeys.Rating)
    ]);
}
