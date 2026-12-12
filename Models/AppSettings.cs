namespace SyncCase.Models;

/// <summary>
/// アプリケーション全体の設定。
/// </summary>
public sealed class AppSettings
{
    /// <summary>
    /// 設定画面で有効にした場合のみ、ドライブのボリュームシリアル番号を UI に表示する。
    /// </summary>
    public bool ShowVolumeSerialNumber { get; set; } = false;
}
