using System.IO;
using System.IO.Enumeration;
using SyncCase.Models;

namespace SyncCase.Services;

/// <summary>
/// 同期対象フォルダを再帰的にスキャンしてファイル情報（および設定に応じて空フォルダ）を収集する。
/// </summary>
public static class FolderScanner
{
    public static List<ScannedFileInfo> Scan(
        string rootFolderPath,
        IReadOnlyList<string>? excludedPatterns = null,
        bool includeEmptyDirectories = false,
        HashSet<string>? existingDirectories = null)
    {
        var rootFull = Path.GetFullPath(rootFolderPath);
        var patterns = NormalizePatterns(excludedPatterns ?? AppSettings.DefaultExcludedPatterns);
        var results = new List<ScannedFileInfo>();
        ScanDirectory(new DirectoryInfo(rootFull), rootFull, patterns, includeEmptyDirectories, existingDirectories, results);
        return results;
    }

    private static List<string> NormalizePatterns(IReadOnlyList<string> rawPatterns)
    {
        return rawPatterns
            .Select(p => p.Trim())
            .Where(p => !string.IsNullOrEmpty(p))
            .ToList();
    }

    /// <summary>
    /// 指定ディレクトリ配下をスキャンし、除外対象外の要素（ファイルまたはサブフォルダ）が1つ以上存在したかを返す。
    /// </summary>
    private static bool ScanDirectory(
        DirectoryInfo currentDir,
        string rootFull,
        List<string> patterns,
        bool includeEmptyDirectories,
        HashSet<string>? existingDirectories,
        List<ScannedFileInfo> results)
    {
        var hasAnyChild = false;

        foreach (var file in currentDir.EnumerateFiles())
        {
            var relativePath = Path.GetRelativePath(rootFull, file.FullName);
            if (IsExcluded(file.Name, relativePath, patterns))
            {
                continue;
            }

            hasAnyChild = true;
            results.Add(new ScannedFileInfo(
                relativePath,
                file.FullName,
                file.Length,
                file.LastWriteTimeUtc,
                IsDirectory: false));
        }

        foreach (var subDir in currentDir.EnumerateDirectories())
        {
            var relativePath = Path.GetRelativePath(rootFull, subDir.FullName);
            if (IsExcluded(subDir.Name, relativePath, patterns))
            {
                continue;
            }

            // シンボリックリンク等のリパースポイントによる循環参照を回避
            if ((subDir.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                continue;
            }

            hasAnyChild = true;
            existingDirectories?.Add(relativePath);

            var subHasChildren = ScanDirectory(
                subDir,
                rootFull,
                patterns,
                includeEmptyDirectories,
                existingDirectories,
                results);

            if (includeEmptyDirectories && !subHasChildren)
            {
                results.Add(new ScannedFileInfo(
                    relativePath,
                    subDir.FullName,
                    0,
                    subDir.LastWriteTimeUtc,
                    IsDirectory: true));
            }
        }

        return hasAnyChild;
    }

    private static bool IsExcluded(string name, string relativePath, List<string> patterns)
    {
        foreach (var pattern in patterns)
        {
            if (pattern.Contains('\\') || pattern.Contains('/'))
            {
                var normalizedPattern = pattern.Replace('/', '\\').TrimStart('\\');
                if (FileSystemName.MatchesSimpleExpression(normalizedPattern.AsSpan(), relativePath.AsSpan(), ignoreCase: true))
                {
                    return true;
                }
            }
            else if (FileSystemName.MatchesSimpleExpression(pattern.AsSpan(), name.AsSpan(), ignoreCase: true))
            {
                return true;
            }
        }

        return false;
    }
}
