using SkyCD.SDK.Services;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Image.Models;
using SkyCD.Plugin.Metadata.Image.Parsing;

namespace SkyCD.Plugin.Metadata.Image;

/// <summary>
/// Extracts typed image metadata from the container header, EXIF and the portable tag carriers, without
/// rendering pixels. Dimensions are reported as displayed, so a rotated photo reports the size the user sees
/// rather than the stored one; the stored orientation and the rotation needed to reach it are published
/// alongside, followed by the keywords, comment and rating the file itself carries.
/// </summary>
public sealed class ImageMetadataPlugin : XmpMetadataConsumer, IMetadataGatherer
{
    public string SourceId => ImageSchema.MetadataSchemaId;
    public string DisplayName => "Image Metadata";
    public bool IsSupported(MetadataGatheringInput input) =>
        input.MatchesFile(SupportedExtensions, SupportedContentTypes);

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private readonly ImagePluginOptions options;

    public ImageMetadataPlugin(ITranslationService registry, ImagePluginOptions? options = null)
    {
        this.options = options ?? ImagePluginOptions.Default;
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(ImageMetadataPlugin).Assembly,
            "SkyCD.Plugin.Metadata.Image.Translations."));
    }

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
        input.Progress?.Report(new MediaProgress(0.7));

        // Best-effort: geometry is already known, so a source without tag carriers still yields a full
        // result, and the reader maps a damaged carrier to no values instead of failing the item.
        var embedded = EmbeddedMetadataReader.Read(data, XmpReader);
        input.Progress?.Report(new MediaProgress(1));

        properties[KnownPropertyKeys.Width] = (long)probe.Width;
        properties[KnownPropertyKeys.Height] = (long)probe.Height;
        properties[KnownPropertyKeys.Format] = probe.Format;
        properties[KnownPropertyKeys.HasAlpha] = probe.HasAlpha;
        properties[KnownPropertyKeys.Orientation] = (long)probe.Orientation;
        properties[KnownPropertyKeys.RotationDegrees] = (long)probe.RotationDegrees;
        properties[KnownPropertyKeys.FrameCount] = (long)probe.FrameCount;
        properties[KnownPropertyKeys.IsAnimated] = probe.IsAnimated;

        if (embedded.CapturedAt is { } timestamp)
        {
            properties[KnownPropertyKeys.CapturedAt] = timestamp;
        }

        embedded.WriteProperties(properties);

        return MetadataGatheringResult.Success(SourceId);
    }
}
