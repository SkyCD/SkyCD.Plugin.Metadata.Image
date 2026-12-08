using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;
using SkyCD.Plugin.Metadata.Image.Parsing.Photoshop;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Image;

public sealed class PhotoshopDocumentPlugin : XmpMetadataConsumer, IMediaMetadataCapability
{
    public MediaDescriptor Descriptor => new(Extensions, [], ContainerSchema.Document);

    internal static readonly string[] Extensions = [".psd", ".psb"];

    public Task<MediaExtractionResult> ExtractAsync(
        MediaItem item, IMediaSource source, IProgress<MediaProgress>? progress, CancellationToken cancellationToken) =>
        ContainerReader.ExtractAsync(item, source, input => PhotoshopDocumentReader.ReadMetadata(input, XmpReader),
            progress, cancellationToken);
}
