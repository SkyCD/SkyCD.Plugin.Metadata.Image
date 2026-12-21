using SkyCD.SDK.Database.Catalog.Properties;
using System;
using System.Collections.Generic;
using SkyCD.Plugin.Metadata.Image.Parsing;

namespace SkyCD.Plugin.Metadata.Image.Models;

internal sealed class ContainerValues(string format)
{
    private readonly Dictionary<string, object> values = new() { [KnownPropertyKeys.Format] = format };
    private readonly List<EmbeddedMetadata> embeddedMetadata = [];

    public void Text(string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            values[key] = value.Trim();
        }
    }

    public void Integer(string key, long? value)
    {
        if (value.HasValue)
        {
            values[key] = value.Value;
        }
    }

    public void Number(string key, double? value)
    {
        if (value is { } number && double.IsFinite(number))
        {
            values[key] = number;
        }
    }

    public void Size(long width, long height)
    {
        Integer(KnownPropertyKeys.Width, width > 0 ? width : null);
        Integer(KnownPropertyKeys.Height, height > 0 ? height : null);
    }

    public void Timestamp(string key, DateTimeOffset? value)
    {
        if (value.HasValue)
        {
            values[key] = value.Value;
        }
    }

    public void AddEmbedded(EmbeddedMetadata embedded)
    {
        Timestamp(KnownPropertyKeys.CapturedAt, embedded.CapturedAt);
        embeddedMetadata.Add(embedded);
    }

    public void WriteProperties(IDictionary<string, object> properties)
    {
        foreach (var (key, value) in values)
            properties[key] = value;

        foreach (var embedded in embeddedMetadata)
            embedded.WriteProperties(properties);
    }
}
