using System;
using SkyCD.Plugin.Metadata.Xmp;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Provisioning;

namespace SkyCD.Plugin.Metadata.Image.Tests;

internal sealed class XmpTestServices(IXmpPacketReader reader) : IPluginServiceContainer
{
    internal static IXmpPacketReader Reader { get; } = new XmpMetadataPlugin();

    internal static T WithReader<T>(T plugin) where T : IRequiredPluginConsumer =>
        WithReader(plugin, Reader);

    internal static T WithReader<T>(T plugin, IXmpPacketReader reader) where T : IRequiredPluginConsumer
    {
        plugin.InitializeRequiredPlugin(new XmpTestServices(reader));
        return plugin;
    }

    public TService? GetService<TService>() where TService : class => reader as TService;
}

internal sealed class StaticXmpReader(XmpPacketMetadata metadata) : IXmpPacketReader
{
    public XmpPacketMetadata? ReadPacket(ReadOnlySpan<byte> packet) => metadata;
}
