namespace SyncCase.Models;

/// <summary>
/// アプリケーション全体の設定。
/// </summary>
public sealed class AppSettings
{
    public static readonly IReadOnlyList<string> DefaultExcludedPatterns =
    [
        "$RECYCLE.BIN",
        "System Volume Information",
        "Thumbs.db",
        "desktop.ini"
    ];

    /// <summary>
    /// 設定画面で有効にした場合のみ、ドライブのボリュームシリアル番号を UI に表示する。
    /// </summary>
    public bool ShowVolumeSerialNumber { get; set; } = false;

    /// <summary>
    /// 空のフォルダも同期対象に含めるかどうか。
    /// </summary>
    public bool SyncEmptyFolders { get; set; } = false;

    /// <summary>
    /// 同期完了時に通知ダイアログを表示するかどうか。
    /// </summary>
    public bool ShowSyncCompletedDialog { get; set; } = true;

    /// <summary>
    /// 初回起動チュートリアルを完了したかどうか。
    /// </summary>
    public bool HasCompletedTutorial { get; set; } = false;

    /// <summary>
    /// 同期対象から除外するファイル・フォルダのパターン一覧（ワイルドカード可）。
    /// </summary>
    public List<string> ExcludedPatterns { get; set; } = [.. DefaultExcludedPatterns];
}
