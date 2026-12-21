using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.Plugin.Metadata.Image.Parsing.Paint;
using SkyCD.SDK.Scanning.Metadata.Gathering;

namespace SkyCD.Plugin.Metadata.Image;

public sealed class PaintDocumentPreviewPlugin : IMetadataGathererCapability
{
    public PaintDocumentPreviewPlugin() => NativeImageReader.EnsureInitialized();

    public string SourceId => "skycd.image.container.preview";
    public string DisplayName => "Paint Document Preview";
    public bool IsSupported(MetadataGatheringInput input) =>
        input.MatchesFile(SupportedExtensions, SupportedContentTypes);

    public IReadOnlyList<string> SupportedExtensions => PaintDocumentPlugin.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => [];
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    public Task<MetadataGatheringResult> GatherAsync(MetadataGatheringInput input, IDictionary<string, object> properties,
        CancellationToken cancellationToken) =>
        ContainerReader.GatherPreviewAsync(SourceId, input, properties, PaintDocumentReader.ReadPreview, cancellationToken);
}
