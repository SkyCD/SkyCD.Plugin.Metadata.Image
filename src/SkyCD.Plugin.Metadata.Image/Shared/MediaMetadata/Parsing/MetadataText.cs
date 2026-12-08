using System;

namespace SkyCD.Plugin.MediaMetadata.Parsing;

/// <summary>
/// Normalizes metadata values before they are stored in the scan.
/// </summary>
internal static class MetadataText
{
    /// <summary>Replaces embedded NULs (UTF-16 padding decodes to them) and trims surrounding whitespace.</summary>
    public static string Clean(string? value) =>
        value is null ? string.Empty : value.Replace("\0", string.Empty, StringComparison.Ordinal).Trim();

    /// <summary>Shortens a value to the schema's per-field limit without splitting a surrogate pair.</summary>
    public static string Cap(string value, int maxLength)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        var length = maxLength;
        if (length > 0 && char.IsHighSurrogate(value[length - 1]))
        {
            length--;
        }

        return value[..length];
    }

    /// <summary>
    /// Normalizes one keyword: semicolons and line breaks become spaces because they would otherwise split or
    /// corrupt the semicolon-joined field the host reads.
    /// </summary>
    public static string NormalizeKeyword(string value) =>
        Clean(value).Replace(';', ' ').Replace('\r', ' ').Replace('\n', ' ');
}
