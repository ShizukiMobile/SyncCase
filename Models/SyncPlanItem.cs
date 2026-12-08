namespace SyncCase.Models;

/// <summary>
/// スキャンで見つかったファイル情報（フルパス・サイズ・更新日時）。
/// </summary>
public sealed record ScannedFileInfo(
    string RelativePath,
    string FullPath,
    long Size,
    DateTime LastWriteTimeUtc);

/// <summary>
/// 同期計画の1エントリ。
/// </summary>
public sealed class SyncPlanItem
{
    public string RelativePath { get; init; } = string.Empty;

    public ScannedFileInfo? Folder1File { get; init; }

    public ScannedFileInfo? Folder2File { get; init; }

    public FileEntrySnapshot? BaselineFile { get; init; }

    public SyncActionType Action { get; set; }

    public bool IsConflict => Action == SyncActionType.Conflict;
}
