using Ost.Core.Models;

namespace Ost.Core;

/// <summary>
/// Abstract interface for reading PST/OST files.
/// Isolates the concrete XstReader implementation from upper layers.
/// </summary>
public interface IPstReader : IDisposable
{
    /// <summary>Opens a PST/OST file and returns file metadata.</summary>
    PstFile Open();

    /// <summary>Reads the folder tree structure.</summary>
    FolderInfo GetRootFolder();

    /// <summary>Gets all messages in a folder (metadata only, no body).</summary>
    List<MessageInfo> GetMessages(FolderInfo folder);

    /// <summary>Gets all folders matching a path (e.g., "收件箱\Project").</summary>
    FolderInfo? FindFolder(string path);

    /// <summary>Reads full message details including body and attachments.</summary>
    MessageDetail GetMessageDetail(MessageInfo message);

    /// <summary>Searches messages across all folders with filters.</summary>
    List<MessageInfo> SearchMessages(SearchCriteria criteria);

    /// <summary>Saves a single attachment to a stream.</summary>
    void SaveAttachment(MessageDetail message, AttachmentInfo attachment, Stream destination);

    /// <summary>Exports a message to EML format.</summary>
    void ExportToEml(MessageDetail message, string outputPath);

    /// <summary>Exports a message to Mbox format.</summary>
    void ExportToMbox(List<MessageDetail> messages, string outputPath);
}

/// <summary>
/// Criteria for searching messages.
/// </summary>
public record SearchCriteria
{
    public string? Query { get; init; }         // Keyword search in subject/body
    public string? From { get; init; }          // Filter by sender
    public string? To { get; init; }            // Filter by recipient
    public string? FolderPath { get; init; }    // Limit to specific folder
    public DateTime? After { get; init; }       // Messages after this date
    public DateTime? Before { get; init; }      // Messages before this date
    public int Limit { get; init; } = 100;      // Max results
    public int Offset { get; init; } = 0;       // Skip first N results
}
