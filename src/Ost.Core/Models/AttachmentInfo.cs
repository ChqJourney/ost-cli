namespace Ost.Core.Models;

/// <summary>
/// Information about an attachment.
/// </summary>
public class AttachmentInfo
{
    public string FileName { get; init; } = "";
    public long Size { get; init; }
    public string MimeTag { get; init; } = "";
    public string ContentType { get; init; } = "";
    public bool IsInline { get; init; }
    public bool IsEmbeddedMessage { get; init; }
    public string DisplaySize => FormatFileSize(Size);

    private static string FormatFileSize(long bytes)
    {
        if (bytes <= 0) return "0 B";
        string[] sizes = ["B", "KB", "MB", "GB"];
        int order = 0;
        double len = bytes;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}

/// <summary>
/// Information about a message recipient.
/// </summary>
public class RecipientInfo
{
    public string DisplayName { get; init; } = "";
    public string EmailAddress { get; init; } = "";
    public string RecipientType { get; init; } = "";
}
