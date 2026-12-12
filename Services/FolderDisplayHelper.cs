using System.IO;
using SyncCase.Models;

namespace SyncCase.Services;

/// <summary>
/// フォルダ表示名の解決と保存時の初期名決定を行うヘルパー。
/// </summary>
public static class FolderDisplayHelper
{
    /// <summary>
    /// ペア保存時に空欄の表示名を、指定したフォルダ名から確定する。
    /// </summary>
    public static string ResolveNameOnSave(string customName, string folderPath, int slotNumber)
    {
        if (!string.IsNullOrWhiteSpace(customName))
        {
            return customName.Trim();
        }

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

    /// <summary>
    /// 画面表示用のフォルダ名を返す。
    /// </summary>
    public static string ResolveDisplayName(SyncFolderEndpoint endpoint, int slotNumber)
    {
        return string.IsNullOrWhiteSpace(endpoint.CustomName)
            ? $"フォルダ{slotNumber}"
            : endpoint.CustomName.Trim();
    }
}
