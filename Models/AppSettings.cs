namespace SyncCase.Models;

/// <summary>
/// フォルダ名が空欄のまま保存された場合のデフォルト表示名ルール。
/// </summary>
public enum EmptyFolderNameMode
{
    /// <summary>
    /// 1つ目を「フォルダ1」、2つ目を「フォルダ2」にする。
    /// </summary>
    Numbered = 0,

    /// <summary>
    /// 指定したフォルダのディレクトリ名を使用する。
    /// </summary>
    DirectoryName = 1
}

/// <summary>
/// アプリケーション全体の設定。
/// </summary>
public sealed class AppSettings
{
    public EmptyFolderNameMode EmptyFolderNameMode { get; set; } = EmptyFolderNameMode.Numbered;

    /// <summary>
    /// 設定画面で有効にした場合のみ、ドライブのボリュームシリアル番号を UI に表示する。
    /// </summary>
    public bool ShowVolumeSerialNumber { get; set; } = false;
}
