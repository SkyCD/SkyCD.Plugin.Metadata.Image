namespace SkyCD.Plugin.Metadata.Image.Exceptions;

public sealed class ImageIncompleteReadException(int read, int count)
    : ImageDecodeException($"the source returned {read} of {count} requested bytes");
