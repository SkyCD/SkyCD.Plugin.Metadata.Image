using System.Collections.Generic;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.MediaMetadata.Models;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;

namespace SkyCD.Plugin.Metadata.Image;

/// <summary>
/// Publishes the keywords, comment and rating stored inside TIFF containers.
/// The thumbnail decoder does not present these containers, so only a bounded header prefix is read: the
/// carriers sit in the first IFD and early regions, which keeps a scan cheap on large TIFF files.
/// </summary>
public sealed class ContainerTagsPlugin : XmpMetadataConsumer, IMetadataGatherer
{
    public string SourceId => Descriptor.Schema.Id;
    public string DisplayName => "Container Tags";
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

    private const int ProviderPriority = 10;

    /// <summary>Enough for the first IFD, its out-of-line values and an embedded XMP packet.</summary>
    private const int MaxScanBytes = 1024 * 1024;

    public MediaDescriptor Descriptor => new(ImageSchema.ContainerExtensions,
        ImageSchema.ContainerContentTypes, ImageSchema.ContainerTags, Priority: ProviderPriority);

    public async Task<MediaExtractionResult> ExtractAsync(
        MediaItem item,
        IMediaSource source,
        IProgress<MediaProgress>? progress,
        CancellationToken cancellationToken)
    {
        if (RawImagePlugin.Extensions.Contains(item.Extension, StringComparer.OrdinalIgnoreCase))
        {
            return new MediaExtractionResult([]);
        }

        var data = await SourcePrefix.ReadAsync(source, item.Length, MaxScanBytes, cancellationToken)
            .ConfigureAwait(false);
        progress?.Report(new MediaProgress(0.6));

        // A damaged container must never fail the item; the reader yields an empty scan instead, and the
        // catalog keeps the file without tags.
        var embedded = EmbeddedMetadataReader.Read(data, XmpReader);

        progress?.Report(new MediaProgress(1));
        return new MediaExtractionResult(
            MetadataValues.Build(embedded.Tags, ImageSchema.Tags, ImageSchema.Comment, ImageSchema.Rating));
    }
}
