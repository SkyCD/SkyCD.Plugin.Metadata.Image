using System;
using SkyCD.SDK.Properties;
using System.Collections.Generic;
using SkyCD.Plugin.Metadata.Image.Parsing;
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

    private static readonly IReadOnlyList<string> BaseExtensions =
        [".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp", ".ico"];

    /// <summary>Extensions the plugin claims, including the leading dot.</summary>
    public static readonly IReadOnlyList<string> Extensions = BuildExtensions();

    private static readonly IReadOnlyList<string> BaseContentTypes =
        ["image/jpeg", "image/png", "image/webp", "image/gif", "image/bmp", "image/vnd.microsoft.icon", "image/x-icon"];

    /// <summary>MIME types the plugin claims.</summary>
    public static readonly IReadOnlyList<string> ContentTypes = BuildContentTypes();

    private static IReadOnlyList<string> BuildExtensions()
    {
        var extensions = new List<string>(BaseExtensions);
        if (NativeImageReader.CanReadHeif)
        {
            extensions.Add(".heic");
            extensions.Add(".heif");
        }
        if (NativeImageReader.CanReadAvif)
        {
            extensions.Add(".avif");
        }
        return extensions;
    }

    private static IReadOnlyList<string> BuildContentTypes()
    {
        var contentTypes = new List<string>(BaseContentTypes);
        if (NativeImageReader.CanReadHeif)
        {
            contentTypes.Add("image/heic");
            contentTypes.Add("image/heif");
        }
        if (NativeImageReader.CanReadAvif)
        {
            contentTypes.Add("image/avif");
        }
        return contentTypes;
    }

    /// <summary>
    /// TIFF containers. Their geometry is not decoded, but their tag
    /// carriers are in every photo tool's path, so they are claimed by a tags-only capability.
    /// </summary>
    public static readonly IReadOnlyList<string> ContainerExtensions =
        [".tif", ".tiff"];

    public static readonly IReadOnlyList<string> ContainerContentTypes = ["image/tiff"];

    /// <summary>
    /// The preview image published through the properties dictionary.
    /// </summary>
    public static readonly IReadOnlyList<string> PreviewPropertyKeys = [KnownPropertyKeys.Thumbnail];

    /// <summary>Same fields as the metadata schema, published for containers whose pixels are not decoded.</summary>
}
