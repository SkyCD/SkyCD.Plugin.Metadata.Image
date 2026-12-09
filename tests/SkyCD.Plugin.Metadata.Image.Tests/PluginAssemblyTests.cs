using System.Reflection;
using SkyCD.SDK.Capabilities.Media;
using Xunit;

namespace SkyCD.Plugin.Metadata.Image.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var assembly = Assembly.Load("SkyCD.Plugin.Metadata.Image");

        Assert.Contains(assembly.GetExportedTypes(), type => typeof(IMetadataGatherer).IsAssignableFrom(type));
    }
}
