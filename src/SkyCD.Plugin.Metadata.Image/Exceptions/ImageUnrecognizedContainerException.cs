namespace SkyCD.Plugin.Metadata.Image.Exceptions;

public sealed class ImageUnrecognizedContainerException()
    : ImageDecodeException("the source is not a recognized image container");
