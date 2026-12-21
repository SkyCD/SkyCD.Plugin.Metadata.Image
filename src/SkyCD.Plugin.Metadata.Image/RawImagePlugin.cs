using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.Plugin.Metadata.Image.Parsing.Raw;
using SkyCD.SDK.Scanning.Metadata.Gathering;
using SkyCD.SDK.Plugins;

namespace SkyCD.Plugin.Metadata.Image;

public sealed class RawImagePlugin(IPluginServiceContainer services) : XmpMetadataConsumer(services), IMetadataGathererCapability
{
    public string SourceId => "skycd.image.raw.metadata";
    public string DisplayName => "Raw Image";
    public bool IsSupported(MetadataGatheringInput input) =>
        input.MatchesFile(SupportedExtensions, SupportedContentTypes);

    public IReadOnlyList<string> SupportedExtensions => Extensions;
    public IReadOnlyList<string> SupportedContentTypes => [];
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    internal static readonly string[] Extensions = [".3fr", ".arw", ".cr2", ".crw", ".crx", ".dng", ".gpr", ".kdc", ".nef", ".orf", ".pef", ".raf", ".rw2", ".rwl", ".srw"];

    public Task<MetadataGatheringResult> GatherAsync(MetadataGatheringInput input, IDictionary<string, object> properties,
        CancellationToken cancellationToken) =>
        ContainerReader.GatherAsync(SourceId, input, properties, input => RawImageReader.ReadMetadata(input, XmpReader), cancellationToken);
}
