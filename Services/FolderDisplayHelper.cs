using System.IO;
using SyncCase.Models;

namespace SyncCase.Services;

/// <summary>
/// フォルダ表示名の解決と保存時の初期名決定を行うヘルパー。
/// </summary>
public static class FolderDisplayHelper
{
    /// <summary>
    /// ペア保存時に空欄の表示名を現在の設定に従って確定する。
    /// </summary>
    public static string ResolveNameOnSave(string customName, string folderPath, int slotNumber, AppSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(customName))
        {
            return customName.Trim();
        }

        if (settings.EmptyFolderNameMode == EmptyFolderNameMode.DirectoryName &&
            !string.IsNullOrWhiteSpace(folderPath))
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

    /// <summary>
    /// 画面表示用のフォルダ名を返す（既存ペアが設定変更の影響を受けないよう、設定には依存しない）。
    /// </summary>
    public static string ResolveDisplayName(SyncFolderEndpoint endpoint, int slotNumber)
    {
        return string.IsNullOrWhiteSpace(endpoint.CustomName)
            ? $"フォルダ{slotNumber}"
            : endpoint.CustomName.Trim();
    }
}
