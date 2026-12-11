using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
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
    public string SourceId => OutputSchemaId;
    public string DisplayName => "Container Tags";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const int ProviderPriority = 10;

    /// <summary>Enough for the first IFD, its out-of-line values and an embedded XMP packet.</summary>
    private const int MaxScanBytes = 1024 * 1024;

    public string OutputSchemaId => ImageSchema.ContainerTagsSchemaId;
    public int OutputSchemaVersion => ImageSchema.ContainerTagsSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => ImageSchema.ContainerTagsPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => ImageSchema.ContainerExtensions;
    public IReadOnlyList<string> SupportedContentTypes => ImageSchema.ContainerContentTypes;
    public int GatheringPriority => ProviderPriority;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (RawImagePlugin.Extensions.Contains("." + input.FileExtension, StringComparer.OrdinalIgnoreCase))
        {
            return MetadataGatheringResult.Skip(SourceId);
        }

        cancellationToken.ThrowIfCancellationRequested();
        using var prefix = input.OpenFileStream(0, MaxScanBytes);
        var data = new byte[prefix.Length];
        var read = await prefix.ReadAtLeastAsync(data, data.Length, throwOnEndOfStream: false, cancellationToken)
            .ConfigureAwait(false);
        if (read < data.Length)
            Array.Resize(ref data, read);
        input.Progress?.Report(new MediaProgress(0.6));

        // A damaged container must never fail the item; the reader yields an empty scan instead, and the
        // catalog keeps the file without tags.
        var embedded = EmbeddedMetadataReader.Read(data, XmpReader);

        input.Progress?.Report(new MediaProgress(1));
        embedded.WriteProperties(properties);
        return MetadataGatheringResult.Success(SourceId);
    }
}
