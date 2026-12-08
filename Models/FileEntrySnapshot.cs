namespace SyncCase.Models;

/// <summary>
/// 同期スナップショット内の1ファイル分の状態。
/// </summary>
public sealed class FileEntrySnapshot
{
    public string RelativePath { get; set; } = string.Empty;

    public long Size { get; set; }

    public DateTime LastWriteTimeUtc { get; set; }
}
