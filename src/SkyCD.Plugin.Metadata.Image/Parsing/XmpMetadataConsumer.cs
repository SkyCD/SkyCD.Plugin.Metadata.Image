using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Provisioning;

namespace SkyCD.Plugin.Metadata.Image.Parsing;

public abstract class XmpMetadataConsumer(IPluginServiceContainer services)
{
    protected IXmpPacketReader? XmpReader => services.GetService<IXmpPacketReader>();
}
