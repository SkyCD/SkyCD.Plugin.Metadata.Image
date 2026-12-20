using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.Plugin.Metadata.Image.Parsing.Raw;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Provisioning;

namespace SkyCD.Plugin.Metadata.Image;

public sealed class RawImagePlugin(IPluginServiceContainer services) : XmpMetadataConsumer(services), IMetadataGatherer
{
    public string SourceId => "skycd.image.raw.metadata";
    public string DisplayName => "Raw Image";
    public bool IsSupported(MetadataGatheringInput input) =>
        input.MatchesFile(SupportedExtensions, SupportedContentTypes);

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    public IReadOnlyList<string> SupportedExtensions => Extensions;
    public IReadOnlyList<string> SupportedContentTypes => [];
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    internal static readonly string[] Extensions = [".3fr", ".arw", ".cr2", ".crw", ".crx", ".dng", ".gpr", ".kdc", ".nef", ".orf", ".pef", ".raf", ".rw2", ".rwl", ".srw"];

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken) =>
        ContainerReader.GatherAsync(SourceId, input, properties, input => RawImageReader.ReadMetadata(input, XmpReader), cancellationToken);
}
