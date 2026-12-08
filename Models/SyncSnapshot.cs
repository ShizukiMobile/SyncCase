namespace SyncCase.Models;

/// <summary>
/// 前回同期完了時点のフォルダ内ファイル状態スナップショット。
/// </summary>
public sealed class SyncSnapshot
{
    public Guid PairId { get; set; }

    public DateTimeOffset SavedAt { get; set; }

    public List<FileEntrySnapshot> Files { get; set; } = [];
}
