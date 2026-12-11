using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using Xunit;

namespace SkyCD.Plugin.Metadata.Image.Tests;

internal static class GatheringTestInput
{
    internal static async Task<Dictionary<string, object>> GatherAsync(IMetadataGatherer gatherer, string extension,
        Stream source, string? contentType = null, IProgress<MediaProgress>? progress = null,
        CancellationToken token = default)
    {
        var fileName = "test" + extension;
        var properties = new Dictionary<string, object>();
        if (contentType is not null)
            properties[KnownPropertyKeys.MimeType] = contentType;

        using var input = new MetadataGatheringInput(fileName, source) { Progress = progress };
        var target = MetadataTarget.Text(fileName);
        Assert.True(gatherer.IsSupported(target, input, properties));
        var result = await gatherer.GatherAsync(target, properties, input, token);
        Assert.True(result.Succeeded || result.Skipped, result.Error);
        properties.Remove(KnownPropertyKeys.MimeType);
        return properties;
    }
}
