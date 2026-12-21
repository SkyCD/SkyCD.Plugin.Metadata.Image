using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.Plugin.Metadata.Image.Parsing.Photoshop;
using SkyCD.SDK.Scanning.Metadata.Gathering;
using SkyCD.SDK.Plugins;

namespace SkyCD.Plugin.Metadata.Image;

public sealed class PhotoshopDocumentPlugin(IPluginServiceContainer services) : XmpMetadataConsumer(services), IMetadataGathererCapability
{
    public string SourceId => "skycd.image.document.metadata";
    public string DisplayName => "Photoshop Document";
    public bool IsSupported(MetadataGatheringInput input) =>
        input.MatchesFile(SupportedExtensions, SupportedContentTypes);

    public IReadOnlyList<string> SupportedExtensions => Extensions;
    public IReadOnlyList<string> SupportedContentTypes => [];
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    internal static readonly string[] Extensions = [".psd", ".psb"];

    public Task<MetadataGatheringResult> GatherAsync(MetadataGatheringInput input, IDictionary<string, object> properties,
        CancellationToken cancellationToken) =>
        ContainerReader.GatherAsync(SourceId, input, properties, input => PhotoshopDocumentReader.ReadMetadata(input, XmpReader), cancellationToken);
}
