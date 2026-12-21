using SkyCD.SDK.Database.Catalog.Properties;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Scanning.Metadata.Gathering;
using Xunit;

namespace SkyCD.Plugin.Metadata.Image.Tests;

internal static class GatheringTestInput
{
    internal static async Task<Dictionary<string, object>> GatherAsync(IMetadataGathererCapability gatherer, string extension,
        Stream source, string? contentType = null, IProgress<MediaProgress>? progress = null,
        CancellationToken token = default)
    {
        var fileName = "test" + extension;
        var properties = new Dictionary<string, object>();
        if (contentType is not null)
            properties[KnownPropertyKeys.MimeType] = contentType;

        using var input = new MetadataGatheringInput(fileName, source) { Progress = progress, MimeType = contentType };
        if (!gatherer.IsSupported(input)) return [];
        await gatherer.GatherAsync(input, properties, token);
        properties.Remove(KnownPropertyKeys.MimeType);
        return properties;
    }
}
