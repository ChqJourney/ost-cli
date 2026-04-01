using System.Text;
using Ost.Core.Models;

// Import XstReader.Api types (these are in the XstReader namespace from NuGet)
using XstFile = XstReader.XstFile;
using XstFolder = XstReader.XstFolder;
using XstMessage = XstReader.XstMessage;
using XstAttachment = XstReader.XstAttachment;
using XstBodyFormat = XstReader.XstMessageBodyFormat;

namespace Ost.Core;

/// <summary>
/// Implementation of IPstReader using XstReader.Api NuGet package.
/// </summary>
public class XstReaderAdapter : IPstReader
{
    private readonly string _filePath;
    private XstFile? _xstFile;
    private bool _disposed;

    public XstReaderAdapter(string filePath)
    {
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
    }

    public PstFile Open()
    {
        var fileInfo = new FileInfo(_filePath);
        if (!fileInfo.Exists)
            throw new FileNotFoundException($"PST/OST file not found: {_filePath}");

        _xstFile = new XstFile(_filePath);
        // Accessing RootFolder triggers the file to be read/parsed
        _ = _xstFile.RootFolder;

        return new PstFile
        {
            FilePath = _filePath,
            FileSizeBytes = fileInfo.Length,
        };
    }

    public FolderInfo GetRootFolder()
    {
        EnsureOpened();
        return MapFolder(_xstFile!.RootFolder);
    }

    public List<MessageInfo> GetMessages(FolderInfo folder)
    {
        EnsureOpened();
        var xstFolder = FindXstFolder(_xstFile!.RootFolder, folder.Path);
        if (xstFolder == null)
            return [];

        return xstFolder.GetMessages().Select(MapMessageToListItem).ToList();
    }

    public FolderInfo? FindFolder(string path)
    {
        EnsureOpened();
        var xstFolder = FindXstFolder(_xstFile!.RootFolder, path);
        return xstFolder != null ? MapFolder(xstFolder) : null;
    }

    public MessageDetail GetMessageDetail(MessageInfo message)
    {
        EnsureOpened();
        var xstFolder = FindXstFolder(_xstFile!.RootFolder, message.FolderPath);
        if (xstFolder == null)
            throw new InvalidOperationException($"Folder not found: {message.FolderPath}");

        var xstMessage = xstFolder.GetMessages()
            .FirstOrDefault(m => GetEntryId(m) == message.EntryId);
        if (xstMessage == null)
            throw new InvalidOperationException($"Message not found: {message.EntryId}");

        return MapMessageToDetail(xstMessage);
    }

    public List<MessageInfo> SearchMessages(SearchCriteria criteria)
    {
        EnsureOpened();
        var results = new List<MessageInfo>();

        var folders = new List<XstFolder>();
        if (!string.IsNullOrEmpty(criteria.FolderPath))
        {
            var target = FindXstFolder(_xstFile!.RootFolder, criteria.FolderPath);
            if (target != null) folders.Add(target);
        }
        else
        {
            folders = GetAllFolders(_xstFile!.RootFolder);
        }

        foreach (var folder in folders)
        {
            if (folder.ContentCount == 0) continue;

            foreach (var msg in folder.GetMessages())
            {
                if (!MatchesCriteria(msg, folder, criteria))
                    continue;

                results.Add(MapMessageToListItem(msg));
            }
        }

        results.Sort((a, b) => (b.Date ?? DateTime.MinValue).CompareTo(a.Date ?? DateTime.MinValue));

        return results
            .Skip(criteria.Offset)
            .Take(criteria.Limit)
            .ToList();
    }

    public void SaveAttachment(MessageDetail message, AttachmentInfo attachment, Stream destination)
    {
        EnsureOpened();
        var xstFolder = FindXstFolder(_xstFile!.RootFolder, message.FolderPath);
        if (xstFolder == null)
            throw new InvalidOperationException($"Folder not found: {message.FolderPath}");

        var xstMessage = xstFolder.GetMessages()
            .FirstOrDefault(m => GetEntryId(m) == message.EntryId);
        if (xstMessage == null)
            throw new InvalidOperationException($"Message not found: {message.EntryId}");

        var xstAttachment = xstMessage.GetAttachments()
            .FirstOrDefault(a => a.FileNameForSaving == attachment.FileName);
        if (xstAttachment == null)
            throw new InvalidOperationException($"Attachment not found: {attachment.FileName}");

        xstAttachment.SaveToStream(destination);
    }

    public void ExportToEml(MessageDetail message, string outputPath)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"From: {message.From}");
        sb.AppendLine($"To: {message.To}");
        if (!string.IsNullOrEmpty(message.Cc))
            sb.AppendLine($"Cc: {message.Cc}");
        sb.AppendLine($"Subject: {message.Subject}");
        sb.AppendLine($"Date: {message.Date?.ToString("R")}");
        sb.AppendLine("MIME-Version: 1.0");
        sb.AppendLine("Content-Type: text/plain; charset=utf-8");
        sb.AppendLine();
        sb.AppendLine(message.BodyText);

        File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
    }

    public void ExportToMbox(List<MessageDetail> messages, string outputPath)
    {
        var sb = new StringBuilder();
        foreach (var msg in messages.OrderBy(m => m.Date))
        {
            sb.AppendLine($"From {msg.From} {msg.Date?.ToString("ddd MMM dd HH:mm:ss yyyy")}");
            sb.AppendLine($"From: {msg.From}");
            sb.AppendLine($"To: {msg.To}");
            if (!string.IsNullOrEmpty(msg.Cc))
                sb.AppendLine($"Cc: {msg.Cc}");
            sb.AppendLine($"Subject: {msg.Subject}");
            sb.AppendLine($"Date: {msg.Date?.ToString("R")}");
            sb.AppendLine();
            sb.AppendLine(msg.BodyText ?? "");
            sb.AppendLine();
        }

        File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
    }

    private void EnsureOpened()
    {
        if (_xstFile == null)
            throw new InvalidOperationException("File has not been opened. Call Open() first.");
    }

    #region Mapping helpers

    private static string GetEntryId(XstMessage msg)
    {
        return msg.Path ?? msg.GetHashCode().ToString();
    }

    private static FolderInfo MapFolder(XstFolder xstFolder)
    {
        return new FolderInfo
        {
            Name = xstFolder.DisplayName ?? "(root)",
            Path = xstFolder.Path ?? "",
            ContentCount = xstFolder.ContentCount,
            SubFolders = xstFolder.GetFolders().Select(MapFolder).ToList(),
        };
    }

    private static MessageInfo MapMessageToListItem(XstMessage xstMsg)
    {
        var fileAttachments = xstMsg.GetAttachments()
            .Where(a => a.IsFile && !a.Hide)
            .ToList();

        return new MessageInfo
        {
            EntryId = GetEntryId(xstMsg),
            Subject = xstMsg.Subject ?? "",
            From = xstMsg.From ?? "",
            To = xstMsg.To ?? "",
            Cc = xstMsg.Cc ?? "",
            ReceivedTime = xstMsg.ReceivedTime,
            SubmittedTime = xstMsg.SubmittedTime,
            FolderPath = xstMsg.ParentFolder?.Path ?? "",
            HasAttachments = fileAttachments.Count > 0,
            AttachmentCount = fileAttachments.Count,
        };
    }

    private static MessageDetail MapMessageToDetail(XstMessage xstMsg)
    {
        // Read body
        var body = xstMsg.GetBody();
        string bodyText = body?.Text ?? "";
        string bodyHtml = "";
        string bodyType = "Text";

        if (body != null)
        {
            bodyType = body.Format switch
            {
                XstBodyFormat.PlainText => "Text",
                XstBodyFormat.Html => "HTML",
                XstBodyFormat.Rtf => "RTF",
                _ => "Unknown",
            };

            if (body.Format == XstBodyFormat.Html && body.Bytes != null)
            {
                bodyHtml = Encoding.UTF8.GetString(body.Bytes);
                bodyText = StripHtml(bodyHtml);
            }
            else if (body.Bytes != null)
            {
                bodyText = body.Text ?? Encoding.UTF8.GetString(body.Bytes);
            }
        }

        var fileAttachments = xstMsg.GetAttachments()
            .Where(a => a.IsFile && !a.Hide)
            .ToList();

        return new MessageDetail
        {
            EntryId = GetEntryId(xstMsg),
            Subject = xstMsg.Subject ?? "",
            From = xstMsg.From ?? "",
            To = xstMsg.To ?? "",
            Cc = xstMsg.Cc ?? "",
            ReceivedTime = xstMsg.ReceivedTime,
            SubmittedTime = xstMsg.SubmittedTime,
            FolderPath = xstMsg.ParentFolder?.Path ?? "",
            HasAttachments = fileAttachments.Count > 0,
            AttachmentCount = fileAttachments.Count,
            BodyText = bodyText,
            BodyHtml = bodyHtml,
            BodyType = bodyType,
            Attachments = fileAttachments.Select(a => new AttachmentInfo
            {
                FileName = a.FileNameForSaving ?? a.DisplayName ?? "unnamed",
                Size = a.Size,
                ContentType = a.Description ?? "application/octet-stream",
                IsInline = a.IsInlineAttachment,
                IsEmbeddedMessage = a.IsEmail,
            }).ToList(),
            Recipients = xstMsg.Recipients?.GetRecipients()?.Select(r => new RecipientInfo
            {
                DisplayName = r.Address ?? "",
                EmailAddress = r.Address ?? "",
                RecipientType = r.RecipientType.ToString(),
            }).ToList() ?? [],
        };
    }

    private static string StripHtml(string html)
    {
        var result = System.Text.RegularExpressions.Regex.Replace(html, @"<[^>]+>", "");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"&nbsp;", " ");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"&amp;", "&");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"&lt;", "<");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"&gt;", ">");
        result = System.Text.RegularExpressions.Regex.Replace(result, @"\s+", " ").Trim();
        return result;
    }

    #endregion

    #region Navigation helpers

    private static List<XstFolder> GetAllFolders(XstFolder root)
    {
        var folders = new List<XstFolder>();
        CollectFolders(root, folders);
        return folders;
    }

    private static void CollectFolders(XstFolder folder, List<XstFolder> list)
    {
        list.Add(folder);
        foreach (var sub in folder.GetFolders())
            CollectFolders(sub, list);
    }

    private static XstFolder? FindXstFolder(XstFolder root, string path)
    {
        if (string.IsNullOrEmpty(path)) return root;
        var normalized = path.Replace('/', '\\').TrimStart('\\').TrimEnd('\\');

        var current = root;
        foreach (var segment in normalized.Split('\\'))
        {
            var next = current.GetFolders().FirstOrDefault(f =>
                string.Equals(f.DisplayName, segment, StringComparison.OrdinalIgnoreCase));
            if (next == null) return null;
            current = next;
        }
        return current;
    }

    private static bool MatchesCriteria(XstMessage msg, XstFolder folder, SearchCriteria criteria)
    {
        if (!string.IsNullOrEmpty(criteria.From))
        {
            var from = (msg.From ?? "").ToLowerInvariant();
            if (!from.Contains(criteria.From.ToLowerInvariant()))
                return false;
        }

        if (!string.IsNullOrEmpty(criteria.To))
        {
            var to = (msg.To ?? "").ToLowerInvariant();
            if (!to.Contains(criteria.To.ToLowerInvariant()))
                return false;
        }

        var msgDate = msg.ReceivedTime ?? msg.SubmittedTime;
        if (criteria.After.HasValue && (!msgDate.HasValue || msgDate.Value < criteria.After.Value))
            return false;
        if (criteria.Before.HasValue && (!msgDate.HasValue || msgDate.Value > criteria.Before.Value))
            return false;

        if (!string.IsNullOrEmpty(criteria.Query))
        {
            var query = criteria.Query.ToLowerInvariant();
            var subject = (msg.Subject ?? "").ToLowerInvariant();
            var from = (msg.From ?? "").ToLowerInvariant();
            if (!subject.Contains(query) && !from.Contains(query))
                return false;
        }

        return true;
    }

    #endregion

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _xstFile?.Dispose();
            _xstFile = null;
        }
    }
}
