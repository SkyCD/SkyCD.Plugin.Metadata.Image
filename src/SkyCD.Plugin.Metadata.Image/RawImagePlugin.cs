using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.Plugin.Metadata.Image.Parsing.Raw;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image;

public sealed class RawImagePlugin : XmpMetadataConsumer, IMetadataGatherer
{
    public string SourceId => Descriptor.Schema.Id;
    public string DisplayName => "Raw Image";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public MediaDescriptor FileDescriptor => Descriptor;

    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input) =>
        input.File is not null && input.FileSource is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, string> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Success(SourceId, null, NoFacts));

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, string> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        var data = await ExtractAsync(input.File!, input.FileSource!, input.Progress, cancellationToken).ConfigureAwait(false);
        return new MetadataGatheringResult(SourceId, null, true, NoFacts, null) { Extraction = data };
    }

    private static readonly IReadOnlyDictionary<string, string> NoFacts = new Dictionary<string, string>();

    public MediaDescriptor Descriptor => new(Extensions, [], ContainerSchema.Raw);

    internal static readonly string[] Extensions = [".3fr", ".arw", ".cr2", ".crw", ".crx", ".dng", ".gpr", ".kdc", ".nef", ".orf", ".pef", ".raf", ".rw2", ".rwl", ".srw"];

    public Task<MediaExtractionResult> ExtractAsync(
        MediaItem item, IMediaSource source, IProgress<MediaProgress>? progress, CancellationToken cancellationToken) =>
        ContainerReader.ExtractAsync(item, source, input => RawImageReader.ReadMetadata(input, XmpReader),
            progress, cancellationToken);
}
