namespace SyncCase.Models;

/// <summary>
/// スキャンで見つかったファイルまたは空フォルダの情報。
/// </summary>
public sealed record ScannedFileInfo(
    string RelativePath,
    string FullPath,
    long Size,
    DateTime LastWriteTimeUtc,
    bool IsDirectory = false);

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

    public bool IsDirectory =>
        Folder1File?.IsDirectory ?? Folder2File?.IsDirectory ?? BaselineFile?.IsDirectory ?? false;
}
