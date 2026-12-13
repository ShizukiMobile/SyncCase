using System.IO;
using SyncCase.Models;

namespace SyncCase.Services;

/// <summary>
/// フォルダ表示名の解決と保存時の初期名決定を行うヘルパー。
/// </summary>
public static class FolderDisplayHelper
{
    /// <summary>
    /// ペア保存時に両フォルダのパスと入力名を比較し、空欄時の表示名を確定する。
    /// 同名フォルダになる場合はドライブレター・サーバー名・親フォルダ名を末尾に付与して判別可能にする。
    /// </summary>
    public static (string Name1, string Name2) ResolvePairNamesOnSave(
        string customName1,
        string folderPath1,
        string customName2,
        string folderPath2)
    {
        var hasCustom1 = !string.IsNullOrWhiteSpace(customName1);
        var hasCustom2 = !string.IsNullOrWhiteSpace(customName2);

        var name1 = hasCustom1 ? customName1.Trim() : GetBaseFolderName(folderPath1, 1);
        var name2 = hasCustom2 ? customName2.Trim() : GetBaseFolderName(folderPath2, 2);

        if (!string.Equals(name1, name2, StringComparison.OrdinalIgnoreCase))
        {
            return (name1, name2);
        }

        // 同名になった場合、空欄だった側（多くは両方）に判別用サフィックスを付与する
        var (suffix1, suffix2) = BuildDisambiguationSuffixes(folderPath1, folderPath2);

        if (!hasCustom1 && !string.IsNullOrWhiteSpace(suffix1))
        {
            name1 = $"{name1} ({suffix1})";
        }

        if (!hasCustom2 && !string.IsNullOrWhiteSpace(suffix2))
        {
            name2 = $"{name2} ({suffix2})";
        }

        return (name1, name2);
    }

    /// <summary>
    /// 単体フォルダ保存時の表示名解決（互換用）。
    /// </summary>
    public static string ResolveNameOnSave(string customName, string folderPath, int slotNumber)
    {
        if (!string.IsNullOrWhiteSpace(customName))
        {
            return customName.Trim();
        }

        return GetBaseFolderName(folderPath, slotNumber);
    }

    /// <summary>
    /// 画面表示用のフォルダ名を返す。
    /// </summary>
    public static string ResolveDisplayName(SyncFolderEndpoint endpoint, int slotNumber)
    {
        return string.IsNullOrWhiteSpace(endpoint.CustomName)
            ? $"フォルダ{slotNumber}"
            : endpoint.CustomName.Trim();
    }

    private static string GetBaseFolderName(string folderPath, int slotNumber)
    {
        if (!string.IsNullOrWhiteSpace(folderPath))
        {
            var trimmed = Path.TrimEndingDirectorySeparator(folderPath.Trim());
            var dirName = Path.GetFileName(trimmed);
            if (!string.IsNullOrWhiteSpace(dirName))
            {
                return dirName;
            }

            if (!string.IsNullOrWhiteSpace(trimmed))
            {
                return trimmed;
            }
        }

        return $"フォルダ{slotNumber}";
    }

    private static (string? Suffix1, string? Suffix2) BuildDisambiguationSuffixes(string path1, string path2)
    {
        var info1 = AnalyzePath(path1);
        var info2 = AnalyzePath(path2);

        // ローカルとネットワーク (UNCパス)
        if (info1.IsUnc != info2.IsUnc)
        {
            return (
                info1.IsUnc ? info1.ServerName : info1.DriveLabel,
                info2.IsUnc ? info2.ServerName : info2.DriveLabel);
        }

        // 両方ともネットワーク (UNCパス)
        if (info1.IsUnc && info2.IsUnc)
        {
            if (!string.Equals(info1.ServerName, info2.ServerName, StringComparison.OrdinalIgnoreCase))
            {
                return (info1.ServerName, info2.ServerName);
            }

            return (
                info1.ParentFolderName ?? info1.ServerName,
                info2.ParentFolderName ?? info2.ServerName);
        }

        // 両方ともローカル (別ドライブ)
        if (!string.Equals(info1.DriveLabel, info2.DriveLabel, StringComparison.OrdinalIgnoreCase))
        {
            return (info1.DriveLabel, info2.DriveLabel);
        }

        // 同ドライブの同名フォルダ: 1つ上のフォルダ名を末尾に追加
        return (
            info1.ParentFolderName ?? info1.DriveLabel,
            info2.ParentFolderName ?? info2.DriveLabel);
    }

    private sealed record PathLocationInfo(
        bool IsUnc,
        string? DriveLabel,
        string? ServerName,
        string? ParentFolderName);

    private static PathLocationInfo AnalyzePath(string rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
        {
            return new PathLocationInfo(false, null, null, null);
        }

        var trimmed = Path.TrimEndingDirectorySeparator(rawPath.Trim());
        var isUnc = trimmed.StartsWith(@"\\", StringComparison.Ordinal);

        string? serverName = null;
        string? driveLabel = null;

        if (isUnc)
        {
            var withoutPrefix = trimmed.AsSpan(2);
            var slashIndex = withoutPrefix.IndexOfAny('\\', '/');
            serverName = slashIndex >= 0
                ? withoutPrefix[..slashIndex].ToString()
                : withoutPrefix.ToString();
        }
        else
        {
            var root = Path.GetPathRoot(trimmed);
            if (!string.IsNullOrWhiteSpace(root))
            {
                driveLabel = root.TrimEnd('\\', '/');
            }
        }

        string? parentFolderName = null;
        var parentDir = Path.GetDirectoryName(trimmed);
        if (!string.IsNullOrWhiteSpace(parentDir))
        {
            var parentName = Path.GetFileName(Path.TrimEndingDirectorySeparator(parentDir));
            if (!string.IsNullOrWhiteSpace(parentName))
            {
                parentFolderName = parentName;
            }
        }

        return new PathLocationInfo(isUnc, driveLabel, serverName, parentFolderName);
    }
}
