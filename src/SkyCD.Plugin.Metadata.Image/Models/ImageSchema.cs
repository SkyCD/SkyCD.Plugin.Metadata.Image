using System;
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

    public const string PreviewSchemaId = "skycd.image.preview";

    /// <summary>Tags read from TIFF containers the thumbnail decoder does not present.</summary>
    public const string ContainerTagsSchemaId = "skycd.image.tags";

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

    /// <summary>
    /// The preview image published through the properties dictionary.
    /// </summary>
    public static readonly IReadOnlyList<string> PreviewPropertyKeys = [KnownPropertyKeys.Thumbnail];

    /// <summary>Same fields as the metadata schema, published for containers whose pixels are not decoded.</summary>
}
