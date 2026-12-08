namespace SyncCase.Models;

/// <summary>
/// 同期ペアの片側フォルダを表すモデル。
/// </summary>
public sealed class SyncFolderEndpoint
{
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// ユーザーが指定した任意の名前。空欄の場合は設定に応じて自動解決する。
    /// </summary>
    public string CustomName { get; set; } = string.Empty;

    /// <summary>
    /// ドライブのボリュームシリアル番号（例: "A1B2-C3D4"）。UNC パス等で取得不可の場合は null。
    /// </summary>
    public string? VolumeSerialNumber { get; set; }
}
