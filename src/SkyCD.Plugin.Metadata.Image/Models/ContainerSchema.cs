using System.Collections.Generic;
using System;
using SkyCD.SDK.Database.Catalog.Properties;


namespace SkyCD.Plugin.Metadata.Image.Models;

internal static class ContainerSchema
{
    public static readonly IReadOnlyList<string> PreviewPropertyKeys = [KnownPropertyKeys.Thumbnail];

}
