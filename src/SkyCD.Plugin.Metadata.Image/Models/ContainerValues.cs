using System;
using System.Collections.Generic;
using SkyCD.Plugin.MediaMetadata.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;

namespace SkyCD.Plugin.Metadata.Image.Models;

internal sealed class ContainerValues(string format)
{
    public Dictionary<string, object> Values { get; } = new() { ["Format"] = format };

    public void Text(string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            Values[key] = value.Trim();
        }
    }

    public void Integer(string key, long? value)
    {
        if (value.HasValue)
        {
            Values[key] = value.Value;
        }
    }

    public void Size(long width, long height)
    {
        Integer("Width", width > 0 ? width : null);
        Integer("Height", height > 0 ? height : null);
    }

    public void Timestamp(string key, DateTimeOffset? value)
    {
        if (value.HasValue)
        {
            Values[key] = value.Value;
        }
    }

    public void AddEmbedded(EmbeddedMetadata embedded)
    {
        Timestamp("CapturedAt", embedded.CapturedAt);
        MetadataValues.Write(embedded.Tags, Values, ImageSchema.Tags, ImageSchema.Comment, ImageSchema.Rating);
    }
}
