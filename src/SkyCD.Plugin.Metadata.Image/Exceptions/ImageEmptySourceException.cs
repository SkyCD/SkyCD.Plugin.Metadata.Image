namespace SkyCD.Plugin.Metadata.Image.Exceptions;

public sealed class ImageEmptySourceException()
    : ImageDecodeException("the source is empty");
