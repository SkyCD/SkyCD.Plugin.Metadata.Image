using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.Plugin.Metadata.Image.Parsing.Paint;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image;

public sealed class PaintDocumentPreviewPlugin : IMetadataGatherer
{
    public PaintDocumentPreviewPlugin() => NativeImageReader.EnsureInitialized();

    public string SourceId => OutputSchemaId;
    public string DisplayName => "Paint Document Preview";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    public string OutputSchemaId => "skycd.image.container.preview";
    public int OutputSchemaVersion => 3;
    public IReadOnlyList<string> OutputPropertyKeys => ContainerSchema.PreviewPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => PaintDocumentPlugin.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => [];
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken) =>
        ContainerReader.GatherPreviewAsync(SourceId, input, properties, PaintDocumentReader.ReadPreview, cancellationToken);
}
