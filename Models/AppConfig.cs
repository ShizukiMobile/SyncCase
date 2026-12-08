namespace SyncCase.Models;

/// <summary>
/// config.json に保存するルート設定オブジェクト。
/// </summary>
public sealed class AppConfig
{
    public AppSettings Settings { get; set; } = new();

    public List<SyncPair> SyncPairs { get; set; } = [];
}
