using SkyCD.SDK.Capabilities.Properties;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image.Models;

/// <summary>
/// Stable schema identities, field keys and source types published by the image plugin. Field keys and
/// units are part of the cached-data contract: changing the meaning or unit of a field requires a new
/// schema version, because the host keys stored results by schema id and version.
/// </summary>
public static class ImageSchema
{
    public const string MetadataSchemaId = "skycd.image.metadata";

    /// <summary>Version 3 publishes embedded tags under the SDK catalog property name.</summary>
    public const int MetadataSchemaVersion = 4;

    public const string PreviewSchemaId = "skycd.image.preview";
    public const int PreviewSchemaVersion = 3;

    /// <summary>Tags read from TIFF containers the thumbnail decoder does not present.</summary>
    public const string ContainerTagsSchemaId = "skycd.image.tags";
    public const int ContainerTagsSchemaVersion = 3;

    /// <summary>Oriented width in pixels, after applying EXIF rotation.</summary>
    public const string Width = KnownPropertyKeys.Width;

    /// <summary>Oriented height in pixels, after applying EXIF rotation.</summary>
    public const string Height = KnownPropertyKeys.Height;

    /// <summary>Container format in lowercase, for example <c>jpeg</c>, <c>png</c>, <c>webp</c> or <c>gif</c>.</summary>
    public const string Format = KnownPropertyKeys.Format;

    public const string HasAlpha = KnownPropertyKeys.HasAlpha;

    /// <summary>EXIF orientation as stored, 1 to 8; 1 when the source carries no orientation.</summary>
    public const string Orientation = KnownPropertyKeys.Orientation;

    /// <summary>Clockwise rotation the host must apply to display the image upright.</summary>
    public const string RotationDegrees = KnownPropertyKeys.RotationDegrees;

    /// <summary>Frames in the container; 1 for a still image.</summary>
    public const string FrameCount = KnownPropertyKeys.FrameCount;

    /// <summary>True when the container holds more than one frame. Only the first frame is previewed.</summary>
    public const string IsAnimated = KnownPropertyKeys.IsAnimated;

    /// <summary>Capture date from EXIF when present; omitted entirely when the source has none.</summary>
    public const string CapturedAt = KnownPropertyKeys.CapturedAt;

    /// <summary>Embedded keywords joined with <c>; </c>; omitted when the source carries none.</summary>
    public const string Tags = KnownPropertyKeys.Tags;

    /// <summary>Embedded caption or comment; omitted entirely when the source carries none.</summary>
    public const string Comment = KnownPropertyKeys.Comment;

    /// <summary>Embedded star rating from 0 to 5; omitted when the source carries none.</summary>
    public const string Rating = KnownPropertyKeys.Rating;

    /// <summary>Extensions the plugin claims, including the leading dot.</summary>
    public static readonly IReadOnlyList<string> Extensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

    /// <summary>
    /// TIFF containers. Their geometry is not decoded, but their tag
    /// carriers are in every photo tool's path, so they are claimed by a tags-only capability.
    /// </summary>
    public static readonly IReadOnlyList<string> ContainerExtensions =
        [".tif", ".tiff"];

    /// <summary>MIME types the plugin claims.</summary>
    public static readonly IReadOnlyList<string> ContentTypes =
        ["image/jpeg", "image/png", "image/webp", "image/gif"];

    public static readonly IReadOnlyList<string> ContainerContentTypes = ["image/tiff"];

    public static MediaMetadataSchema Metadata { get; } = new(MetadataSchemaId, MetadataSchemaVersion,
    [
        new MediaMetadataField(Width, "px"),
        new MediaMetadataField(Height, "px"),
        new MediaMetadataField(Format),
        new MediaMetadataField(HasAlpha),
        new MediaMetadataField(Orientation),
        new MediaMetadataField(RotationDegrees, "deg"),
        new MediaMetadataField(FrameCount),
        new MediaMetadataField(IsAnimated),
        new MediaMetadataField(CapturedAt),
        new MediaMetadataField(Tags),
        new MediaMetadataField(Comment),
        new MediaMetadataField(Rating)
    ]);

    /// <summary>
    /// The preview image published through the properties dictionary.
    /// </summary>
    public static MediaMetadataSchema Preview { get; } =
        new(PreviewSchemaId, PreviewSchemaVersion, [new(KnownPropertyKeys.Thumbnail)]);

    /// <summary>Same fields as the metadata schema, published for containers whose pixels are not decoded.</summary>
    public static MediaMetadataSchema ContainerTags { get; } =
        new(ContainerTagsSchemaId, ContainerTagsSchemaVersion,
        [
            new MediaMetadataField(Tags),
            new MediaMetadataField(Comment),
            new MediaMetadataField(Rating)
        ]);
}
