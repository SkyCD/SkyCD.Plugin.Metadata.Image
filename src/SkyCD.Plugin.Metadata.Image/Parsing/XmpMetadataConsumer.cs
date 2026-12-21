
using SkyCD.SDK.Plugins;
using IXmpPacketReader = SkyCD.Plugin.Metadata.Xmp.Parsing.IXmpPacketReader;

namespace SkyCD.Plugin.Metadata.Image.Parsing;

public abstract class XmpMetadataConsumer(IPluginServiceContainer services)
{
    protected IXmpPacketReader? XmpReader => services.GetService<IXmpPacketReader>();
}
