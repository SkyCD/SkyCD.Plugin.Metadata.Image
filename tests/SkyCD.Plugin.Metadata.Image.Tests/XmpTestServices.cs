using System;
using SkyCD.Plugin.Metadata.Xmp;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Provisioning;
using IXmpPacketReader = SkyCD.Plugin.Metadata.Xmp.Parsing.IXmpPacketReader;
using XmpPacketMetadata = SkyCD.Plugin.Metadata.Xmp.Models.XmpPacketMetadata;

namespace SkyCD.Plugin.Metadata.Image.Tests;

internal sealed class XmpTestServices(IXmpPacketReader? reader) : IPluginServiceContainer
{
    internal static IPluginServiceContainer Empty { get; } = new XmpTestServices(null);

    internal static IXmpPacketReader Reader { get; } = new XmpMetadataPlugin();

    public TService? GetService<TService>() where TService : class => reader as TService;
}

internal sealed class StaticXmpReader(XmpPacketMetadata metadata) : IXmpPacketReader
{
    public XmpPacketMetadata? ReadPacket(ReadOnlySpan<byte> packet) => metadata;
}
