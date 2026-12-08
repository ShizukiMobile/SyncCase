using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using SyncCase.Models;

namespace SyncCase.Services;

/// <summary>
/// 実行ファイルと同じフォルダ配下の snapshots/ に前回同期状態を JSON で読み書きするサービス。
/// </summary>
public sealed class SnapshotService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string SnapshotsDirectory { get; }

    public SnapshotService(string? baseDirectory = null)
    {
        var dir = string.IsNullOrWhiteSpace(baseDirectory)
            ? AppContext.BaseDirectory
            : baseDirectory;
        SnapshotsDirectory = Path.Combine(dir, "snapshots");
    }

    public string GetSnapshotPath(Guid pairId) => Path.Combine(SnapshotsDirectory, $"{pairId:D}.json");

    public SyncSnapshot? Load(Guid pairId)
    {
        var path = GetSnapshotPath(pairId);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<SyncSnapshot>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public void Save(SyncSnapshot snapshot)
    {
        Directory.CreateDirectory(SnapshotsDirectory);
        var path = GetSnapshotPath(snapshot.PairId);
        var tempPath = path + ".tmp";
        var json = JsonSerializer.Serialize(snapshot, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, path, overwrite: true);
    }
}
