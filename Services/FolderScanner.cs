using System.IO;
using SyncCase.Models;

namespace SyncCase.Services;

/// <summary>
/// 同期対象フォルダを再帰的にスキャンしてファイル情報を収集する。
/// </summary>
public static class FolderScanner
{
    private static readonly HashSet<string> ExcludedDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "$RECYCLE.BIN",
        "System Volume Information"
    };

    private static readonly HashSet<string> ExcludedFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Thumbs.db",
        "desktop.ini"
    };

    public static List<ScannedFileInfo> Scan(string rootFolderPath)
    {
        var rootFull = Path.GetFullPath(rootFolderPath);
        var results = new List<ScannedFileInfo>();
        ScanDirectory(new DirectoryInfo(rootFull), rootFull, results);
        return results;
    }

    private static void ScanDirectory(DirectoryInfo currentDir, string rootFull, List<ScannedFileInfo> results)
    {
        foreach (var file in currentDir.EnumerateFiles())
        {
            if (ExcludedFileNames.Contains(file.Name))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(rootFull, file.FullName);
            results.Add(new ScannedFileInfo(
                relativePath,
                file.FullName,
                file.Length,
                file.LastWriteTimeUtc));
        }

        foreach (var subDir in currentDir.EnumerateDirectories())
        {
            if (ExcludedDirectoryNames.Contains(subDir.Name))
            {
                continue;
            }

            // シンボリックリンク等のリパースポイントによる循環参照を回避
            if ((subDir.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                continue;
            }

            ScanDirectory(subDir, rootFull, results);
        }
    }
}
