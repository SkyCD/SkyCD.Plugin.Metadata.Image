using SkyCD.Plugin.Metadata.Xmp;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Provisioning;

namespace SkyCD.Plugin.Metadata.Image.Tests;

internal sealed class XmpTestServices : IPluginServiceContainer
{
    internal static IXmpPacketReader Reader { get; } = new XmpMetadataPlugin();

    internal static T WithReader<T>(T plugin) where T : IRequiredPluginConsumer
    {
        plugin.InitializeRequiredPlugin(new XmpTestServices());
        return plugin;
    }

    public TService? GetService<TService>() where TService : class => Reader as TService;
}
