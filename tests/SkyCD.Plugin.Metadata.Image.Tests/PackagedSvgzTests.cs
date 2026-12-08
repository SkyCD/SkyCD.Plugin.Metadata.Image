using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Metadata.Image.Tests;

public sealed class PackagedSvgzTests
{
    private const string PackageEntryVariable = "SKYCD_IMAGE_PACKAGE_ENTRY";

    [PackagedImageFact]
    public async Task PackagedSvgzMatchesTheUncompressedSvg()
    {
        const string assemblyName = "SkyCD.Plugin.Metadata.Image";
        var entryPath = Environment.GetEnvironmentVariable(PackageEntryVariable)!;
        var context = new PackagedPluginLoadContext(entryPath);
        var plugin = context.LoadFromAssemblyPath(entryPath);
        var metadata = (IMetadataGatherer)Activator.CreateInstance(plugin.GetType(assemblyName + ".VectorImagePlugin", true)!)!;
        var preview = (IMediaPreviewCapability)Activator.CreateInstance(plugin.GetType(assemblyName + ".VectorImagePreviewPlugin", true)!)!;
        var svg = """
            <svg xmlns="http://www.w3.org/2000/svg" width="320" height="180" viewBox="0 0 320 180"><rect width="320" height="180" fill="blue"/></svg>
            """u8.ToArray();
        // The same bytes compressed by Python gzip.compress.
        var svgz = Convert.FromBase64String(
            "H4sIACaPD2sC/3WNQQ6DMAwEv2L5AdiFS4XiHPoUIE0ihVKBwTyf8ACOu7OjddsR4ZzLbxNMqv+eyMwa65pljdQyM9UFguVJk2DXMkIKOSYVfL1rOHKwz3IKMjBUDHfr3RpGfZa+uRTBoewBybv7wV95EvmNiQAAAA==");

        var svgPreview = await Read(".svg", svg);
        var svgzPreview = await Read(".svgz", svgz);
        Assert.Equal(svgPreview.Data.ToArray(), svgzPreview.Data.ToArray());

        async Task<MediaPreviewArtifact> Read(string extension, byte[] input)
        {
            var item = new MediaItem(extension, "image/svg+xml", input.Length);
            var result = (await metadata.GatherAsync(MetadataTarget.Text(extension), item.Properties,
                new MetadataGatheringInput { File = item, FileSource = new ByteArrayMediaSource(input) },
                CancellationToken.None)).Extraction!;
            Assert.Equal(extension.TrimStart('.'), Assert.Single(result.Values, value => value.Key == "Format").Text);
            Assert.Equal(320L, Assert.Single(result.Values, value => value.Key == "Width").Integer);
            Assert.Equal(180L, Assert.Single(result.Values, value => value.Key == "Height").Integer);
            var artifact = Assert.Single((await preview.GeneratePreviewAsync(item, new ByteArrayMediaSource(input),
                null, CancellationToken.None)).Artifacts);
            Assert.Equal("image/jpeg", artifact.ContentType);
            Assert.Equal((320, 180), ImageFixtures.Dimensions(artifact.Data));
            return artifact;
        }
    }

    private sealed class PackagedImageFactAttribute : FactAttribute
    {
        public PackagedImageFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(PackageEntryVariable)))
            {
                Skip = $"Set {PackageEntryVariable} to the extracted NuGet package's entry DLL.";
            }
        }
    }

    private sealed class PackagedPluginLoadContext(string entryPath) : AssemblyLoadContext
    {
        private readonly AssemblyDependencyResolver resolver = new(entryPath);

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name == typeof(IMetadataGatherer).Assembly.GetName().Name)
            {
                return null;
            }

            var path = resolver.ResolveAssemblyToPath(assemblyName);
            return path is null ? null : LoadFromAssemblyPath(path);
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
        {
            // The test project's output also contains SkiaSharp. Require the packaged copy.
            var path = resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            if (path is not null)
            {
                return LoadUnmanagedDllFromPath(path);
            }

            return Path.GetFileNameWithoutExtension(unmanagedDllName).Equals("libSkiaSharp", StringComparison.OrdinalIgnoreCase)
                ? throw new DllNotFoundException(unmanagedDllName)
                : IntPtr.Zero;
        }
    }
}
