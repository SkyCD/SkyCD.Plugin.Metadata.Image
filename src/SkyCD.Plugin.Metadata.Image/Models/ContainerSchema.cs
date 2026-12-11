using System.Collections.Generic;
using System;
using SkyCD.SDK.Capabilities.Properties;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image.Models;

internal static class ContainerSchema
{
    public static readonly IReadOnlyList<string> PreviewPropertyKeys = [KnownPropertyKeys.Thumbnail];

}
