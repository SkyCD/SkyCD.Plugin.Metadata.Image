using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;

namespace SkyCD.Plugin.Metadata.Image;

/// <summary>
/// Renders one bounded thumbnail per image. Animated containers are represented by their first frame only;
/// the frame count stays available through <see cref="ImageMetadataPlugin"/> so a host can label the preview
/// as a still from an animation. The original is only ever read, never modified.
/// </summary>
public sealed class ImagePreviewPlugin : IMetadataGatherer
{
    private readonly ImagePluginOptions options;

    public ImagePreviewPlugin()
        : this(ImagePluginOptions.Default)
    {
    }

    public ImagePreviewPlugin(ImagePluginOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public string SourceId => OutputSchemaId;
    public string DisplayName => "Image Preview";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    public string OutputSchemaId => ImageSchema.PreviewSchemaId;
    public int OutputSchemaVersion => ImageSchema.PreviewSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => ImageSchema.PreviewPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => ImageSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => ImageSchema.ContentTypes;
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var data = await ImageSourceReader.ReadAllAsync(input.Stream, properties, options.MaxSourceBytes, cancellationToken)
            .ConfigureAwait(false);

        var probe = ImageDecoder.Probe(data);
        input.Progress?.Report(new MediaProgress(0.2));

        var thumbnail = ImageDecoder.RenderThumbnail(
            data, probe, options.MaxThumbnailDimension, options.JpegQuality, cancellationToken);
        input.Progress?.Report(new MediaProgress(1));

        properties[KnownPropertyKeys.Thumbnail] = new MediaPreviewArtifact(thumbnail.ContentType, thumbnail.Data);
        return MetadataGatheringResult.Success(SourceId);
    }
}
