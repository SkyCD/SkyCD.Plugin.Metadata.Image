using System;
using System.Collections.Generic;
using SkyCD.Plugin.MediaMetadata.Parsing;

namespace SkyCD.Plugin.MediaMetadata.Models;

/// <summary>Publishes the tag, comment and rating fields from one metadata scan.</summary>
internal static class MetadataValues
{
    public static void Write(MetadataScan scan, IDictionary<string, object> properties, string tagsKey,
        string commentKey, string ratingKey)
    {
        ArgumentNullException.ThrowIfNull(scan);

        if (scan.Keywords.Count > 0)
            properties[tagsKey] = string.Join("; ", scan.Keywords);

        if (scan.Comment is not null)
            properties[commentKey] = scan.Comment;

        if (scan.Rating is { } rating)
            properties[ratingKey] = (long)rating;
    }
}
