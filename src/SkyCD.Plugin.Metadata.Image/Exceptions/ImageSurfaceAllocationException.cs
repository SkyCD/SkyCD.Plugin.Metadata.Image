namespace SkyCD.Plugin.Metadata.Image.Exceptions;

public sealed class ImageSurfaceAllocationException(int width, int height)
    : ImageDecodeException($"a {width}x{height} surface could not be allocated");
