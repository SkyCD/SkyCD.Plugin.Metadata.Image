using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.Plugin.Metadata.Image.Parsing.Vector;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image;

public sealed class VectorImagePlugin : XmpMetadataConsumer, IMetadataGatherer
{
    public string SourceId => Descriptor.SchemaId;
    public string DisplayName => "Vector Image";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public MediaDescriptor FileDescriptor => Descriptor;

    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    public MediaDescriptor Descriptor => ContainerSchema.Document with { Extensions = Extensions };

    internal static readonly string[] Extensions = [".svg", ".svgz", ".ai", ".eps", ".epsf", ".epsi", ".wmf", ".emf"];

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken) =>
        ContainerReader.GatherAsync(SourceId, input, properties, input => VectorImageReader.ReadMetadata(input, XmpReader), cancellationToken);
}
