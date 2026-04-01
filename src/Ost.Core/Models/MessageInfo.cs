namespace Ost.Core.Models;

/// <summary>
/// Summary information about a message (used in list/search results).
/// </summary>
public class MessageInfo
{
    public string EntryId { get; init; } = "";
    public string Subject { get; init; } = "";
    public string From { get; init; } = "";
    public string To { get; init; } = "";
    public string Cc { get; init; } = "";
    public DateTime? ReceivedTime { get; init; }
    public DateTime? SubmittedTime { get; init; }
    public DateTime? Date => ReceivedTime ?? SubmittedTime;
    public string FolderPath { get; init; } = "";
    public bool HasAttachments { get; init; }
    public int AttachmentCount { get; init; }
    public string DisplayDate => Date?.ToString("yyyy-MM-dd HH:mm") ?? "<unknown>";
    public string TruncatedSubject => Subject?.Length > 60 ? Subject[..60] + "…" : (Subject ?? "(no subject)");
}
