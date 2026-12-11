using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.Plugin.Metadata.Image.Parsing.Paint;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image;

public sealed class PaintDocumentPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "Paint Document";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    public string OutputSchemaId => "skycd.image.document.metadata";
    public int OutputSchemaVersion => 3;
    public IReadOnlyList<string> OutputPropertyKeys => ContainerSchema.DocumentPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> FileExtensions => Extensions;
    public IReadOnlyList<string> FileContentTypes => [];
    public int FilePriority => 0;
    public bool IsFileOptIn => false;

    internal static readonly string[] Extensions = [".xcf", ".kra", ".ora", ".clip", ".afphoto", ".afdesign", ".afpub", ".aftemplate"];

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken) =>
        ContainerReader.GatherAsync(SourceId, input, properties, PaintDocumentReader.ReadMetadata, cancellationToken);
}
