using Ost.Core.Models;

namespace Ost.Service;

/// <summary>
/// Provides attachment extraction functionality.
/// </summary>
public class AttachService
{
    private readonly PstService _pstService;

    public AttachService(PstService pstService)
    {
        _pstService = pstService;
    }

    /// <summary>
    /// Extracts all attachments from a message to the specified directory.
    /// </summary>
    public List<string> ExtractAttachments(MessageDetail message, string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        var reader = _pstService.GetReader();
        var extractedPaths = new List<string>();

        foreach (var attachment in message.Attachments)
        {
            if (attachment.IsEmbeddedMessage) continue;

            var outputPath = Path.Combine(outputDir, attachment.FileName);
            using var stream = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
            reader.SaveAttachment(message, attachment, stream);
            extractedPaths.Add(outputPath);
        }

        return extractedPaths;
    }

    /// <summary>
    /// Extracts attachments from all messages in a folder.
    /// </summary>
    public AttachmentExtractResult ExtractAllAttachments(string folderPath, string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        var reader = _pstService.GetReader();
        var folder = reader.FindFolder(folderPath);
        if (folder == null)
            throw new InvalidOperationException($"Folder not found: {folderPath}");

        var messages = reader.GetMessages(folder);
        var totalExtracted = 0;
        var totalSkipped = 0;

        foreach (var msgInfo in messages)
        {
            if (!msgInfo.HasAttachments) continue;

            try
            {
                var detail = reader.GetMessageDetail(msgInfo);
                // Create a sub-folder per message
                var msgFolder = SanitizeFileName($"{detail.Date:yyyy-MM-dd_HHmm} {detail.Subject}");
                var msgOutputDir = Path.Combine(outputDir, msgFolder);

                foreach (var att in detail.Attachments)
                {
                    if (att.IsEmbeddedMessage) { totalSkipped++; continue; }

                    Directory.CreateDirectory(msgOutputDir);
                    var outputPath = Path.Combine(msgOutputDir, att.FileName);
                    using var stream = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
                    reader.SaveAttachment(detail, att, stream);
                    totalExtracted++;
                }
            }
            catch (Exception)
            {
                totalSkipped++;
            }
        }

        return new AttachmentExtractResult
        {
            TotalExtracted = totalExtracted,
            TotalSkipped = totalSkipped,
            OutputDirectory = outputDir,
        };
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = new string(name.Where(c => !invalid.Contains(c)).ToArray());
        return string.IsNullOrWhiteSpace(sanitized) ? "unnamed" : sanitized;
    }
}

/// <summary>
/// Result of a batch attachment extraction.
/// </summary>
public class AttachmentExtractResult
{
    public int TotalExtracted { get; init; }
    public int TotalSkipped { get; init; }
    public string OutputDirectory { get; init; } = "";
}
