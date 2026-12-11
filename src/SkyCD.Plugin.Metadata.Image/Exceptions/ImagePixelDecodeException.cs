namespace SkyCD.Plugin.Metadata.Image.Exceptions;

public sealed class ImagePixelDecodeException()
    : ImageDecodeException("the container was recognized but its pixels could not be decoded");
