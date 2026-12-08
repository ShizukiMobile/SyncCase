namespace SyncCase.Models;

/// <summary>
/// 双方向同期を行う2つのフォルダのペア設定。
/// </summary>
public sealed class SyncPair
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public SyncFolderEndpoint Folder1 { get; set; } = new();

    public SyncFolderEndpoint Folder2 { get; set; } = new();

    public DateTimeOffset? LastSyncedAt { get; set; }
}
