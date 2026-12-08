using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Provisioning;

namespace SkyCD.Plugin.Metadata.Image.Parsing;

/// <summary>Receives the embedded XMP reader from the installed provider.</summary>
public abstract class XmpMetadataConsumer : IRequiredPluginConsumer
{
    protected IXmpPacketReader? XmpReader { get; private set; }

    string IRequiredPluginConsumer.ProviderId => "SkyCD.Plugin.Xmp";

    void IRequiredPluginConsumer.InitializeRequiredPlugin(IPluginServiceContainer? provider) =>
        XmpReader = provider?.GetService<IXmpPacketReader>();
}
