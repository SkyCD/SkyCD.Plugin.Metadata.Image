using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image.Models;

internal static class ContainerSchema
{
    public static MediaMetadataSchema Preview { get; } = new("skycd.image.container.preview", 2, [new(MetadataPropertyNames.Preview)]);

    public static MediaMetadataSchema Raw { get; } = new("skycd.image.raw.metadata", 2,
    [
        new("Format"), new("Width", "px"), new("Height", "px"),
        new("Orientation"), new("RotationDegrees", "deg"), new("CapturedAt"),
        new("CameraMake"), new("CameraModel"), new("LensModel"), new("Iso"),
        new("Aperture"), new("ExposureTime"), new("FocalLength", "mm"),
        new("Software"), new(MetadataPropertyNames.Tags),
        new("Comment"), new("Rating")
    ]);

    public static MediaMetadataSchema Document { get; } = new("skycd.image.document.metadata", 2,
    [
        new("Format"), new("Width"), new("Height"), new("Title"),
        new("Author"), new("Software"), new("ColorMode"), new("BitDepth"),
        new("LayerCount"), new("CapturedAt"), new(MetadataPropertyNames.Tags),
        new("Comment"), new("Rating")
    ]);
}
