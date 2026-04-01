using Ost.Core;
using Ost.Core.Models;

namespace Ost.Service;

/// <summary>
/// Manages PST/OST file lifecycle and provides folder browsing.
/// </summary>
public class PstService : IDisposable
{
    private IPstReader? _reader;

    /// <summary>Opens a PST/OST file and returns metadata.</summary>
    public PstFile OpenFile(string filePath)
    {
        _reader = new XstReaderAdapter(filePath);
        return _reader.Open();
    }

    /// <summary>Gets the root folder tree.</summary>
    public FolderInfo GetFolderTree()
    {
        EnsureOpen();
        return _reader!.GetRootFolder();
    }

    /// <summary>Lists messages in a folder.</summary>
    public List<MessageInfo> ListMessages(string folderPath)
    {
        EnsureOpen();
        var folder = _reader!.FindFolder(folderPath);
        if (folder == null)
            throw new InvalidOperationException($"Folder not found: {folderPath}");
        return _reader.GetMessages(folder);
    }

    /// <summary>Gets a single message detail by entry ID.</summary>
    public MessageDetail GetMessage(string entryId)
    {
        EnsureOpen();
        // Search all folders for the message with matching entry ID
        var root = _reader!.GetRootFolder();
        var msgInfo = FindMessageInFolders(root, entryId);
        if (msgInfo == null)
            throw new InvalidOperationException($"Message not found: {entryId}");
        return _reader.GetMessageDetail(msgInfo);
    }

    private MessageInfo? FindMessageInFolders(FolderInfo folder, string entryId)
    {
        // Try to find in this folder's messages
        if (folder.ContentCount > 0)
        {
            var messages = _reader!.GetMessages(folder);
            var found = messages.FirstOrDefault(m => m.EntryId == entryId);
            if (found != null) return found;
        }

        // Recurse into sub-folders
        foreach (var sub in folder.SubFolders)
        {
            var found = FindMessageInFolders(sub, entryId);
            if (found != null) return found;
        }

        return null;
    }

    /// <summary>Finds messages by index in a folder.</summary>
    public MessageDetail GetMessageByIndex(string folderPath, int index)
    {
        EnsureOpen();
        var folder = _reader!.FindFolder(folderPath);
        if (folder == null)
            throw new InvalidOperationException($"Folder not found: {folderPath}");
        var messages = _reader.GetMessages(folder);
        if (index < 0 || index >= messages.Count)
            throw new ArgumentOutOfRangeException(nameof(index), $"Index {index} is out of range (0-{messages.Count - 1})");
        return _reader.GetMessageDetail(messages[index]);
    }

    internal IPstReader GetReader()
    {
        EnsureOpen();
        return _reader!;
    }

    private void EnsureOpen()
    {
        if (_reader == null)
            throw new InvalidOperationException("No file is currently open. Call OpenFile() first.");
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _reader = null;
    }
}
