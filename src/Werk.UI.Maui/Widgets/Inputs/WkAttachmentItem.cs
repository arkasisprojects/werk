using System;
using System.Globalization;
using System.IO;
using Microsoft.Maui.Controls;
using Werk.UI.Maui.Theme;

namespace Werk.UI.Maui.Widgets.Inputs;

/// <summary>
/// Attachment item descriptor (file name, size, content type, path, optional thumbnail, and removability) rendered by <see cref="WkFilePicker"/>.
/// </summary>
public sealed partial record class WkAttachmentItem
{
    private const long BytesPerKilobyte = 1024L;

    /// <summary>
    /// Gets the display file name, including its extension when present.
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// Gets the file size in bytes, or <see langword="null"/> if unknown.
    /// </summary>
    public long? SizeBytes { get; init; }

    /// <summary>
    /// Gets the MIME content type of the attachment, if known.
    /// </summary>
    public string? ContentType { get; init; }

    /// <summary>
    /// Gets the local file-system path to the attachment, if available.
    /// </summary>
    public string? FullPath { get; init; }

    /// <summary>
    /// Gets an optional thumbnail image displayed in place of the resolved file-type glyph.
    /// </summary>
    public ImageSource? Thumbnail { get; init; }

    /// <summary>
    /// Gets an arbitrary caller-defined payload associated with this attachment.
    /// </summary>
    public object? Tag { get; init; }

    /// <summary>
    /// Gets a value indicating whether the user can remove this attachment from the picker list. Defaults to <see langword="true"/>.
    /// </summary>
    public bool IsRemovable { get; init; } = true;

    /// <summary>
    /// Formats <see cref="SizeBytes"/> into a human-readable string using 1024-byte units (<c>B</c>, <c>KB</c>, <c>MB</c>, or <c>GB</c>) and the current culture.
    /// </summary>
    /// <returns>The formatted file size, or <see langword="null"/> when <see cref="SizeBytes"/> is <see langword="null"/> or negative.</returns>
    public string? FormatSize()
    {
        if (SizeBytes is not long bytes || bytes < 0L)
        {
            return null;
        }

        if (bytes < BytesPerKilobyte)
        {
            return $"{bytes} B";
        }

        double kb = bytes / (double)BytesPerKilobyte;
        if (kb < BytesPerKilobyte)
        {
            return $"{kb.ToString("0.#", CultureInfo.CurrentCulture)} KB";
        }

        double mb = kb / BytesPerKilobyte;
        if (mb < BytesPerKilobyte)
        {
            return $"{mb.ToString("0.#", CultureInfo.CurrentCulture)} MB";
        }

        double gb = mb / BytesPerKilobyte;
        return $"{gb.ToString("0.##", CultureInfo.CurrentCulture)} GB";
    }

    /// <summary>
    /// Resolves a Material Symbols glyph representing the attachment type from the <see cref="FileName"/> extension and <see cref="ContentType"/>.
    /// </summary>
    /// <returns>A glyph string for PDF, image, text/document, or generic file types.</returns>
    public string ResolveGlyph()
    {
        string ext = Path.GetExtension(FileName).ToLowerInvariant();
        return ext == ".pdf"
            || (
                ContentType is not null
                && ContentType.Contains("pdf", StringComparison.OrdinalIgnoreCase)
            )
                ? MaterialGlyphs.PictureAsPdf
            : ext is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp" or ".heic"
            || (
                ContentType is not null
                && ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            )
                ? MaterialGlyphs.Image
            : ext is ".txt" or ".md" or ".csv" or ".doc" or ".docx" or ".xls" or ".xlsx"
            || (
                ContentType is not null
                && ContentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
            )
                ? MaterialGlyphs.Description
            : MaterialGlyphs.InsertDriveFile;
    }

    /// <summary>
    /// Formats a secondary metadata line combining <see cref="FormatSize"/> and the uppercase <see cref="FileName"/> extension.
    /// </summary>
    /// <returns>The size and extension separated by <c> · </c>, whichever component is available, or <see langword="null"/> if neither exists.</returns>
    public string? FormatMetadata()
    {
        string? size = FormatSize();
        string ext = Path.GetExtension(FileName).TrimStart('.').ToUpperInvariant();
        string? typeLabel = ext.Length > 0 ? ext : null;

        return size is not null && typeLabel is not null ? $"{size} · {typeLabel}"
            : size is not null ? size
            : typeLabel;
    }
}
