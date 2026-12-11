namespace SkyCD.Plugin.Metadata.Image.Exceptions;

public sealed class ImageEmptyDimensionsException(int width, int height)
    : ImageDecodeException($"the container reports an empty image of {width}x{height}");
