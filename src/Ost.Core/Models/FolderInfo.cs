namespace Ost.Core.Models;

/// <summary>
/// Represents a folder within a PST/OST file.
/// </summary>
public class FolderInfo
{
    public string Name { get; init; } = "";
    public string Path { get; init; } = "";
    public int ContentCount { get; init; }
    public List<FolderInfo> SubFolders { get; init; } = [];
    public int TotalMessageCount => ContentCount + SubFolders.Sum(f => f.TotalMessageCount);
}
