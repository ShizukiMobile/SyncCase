using System.IO;
using SyncCase.Models;

namespace SyncCase.Services;

public sealed record PathResolutionResult(bool Success, string? ResolvedPath, string? ErrorMessage);

/// <summary>
/// 保存されたパスとボリュームシリアル番号から、現在のアクセス可能なフォルダパスを解決するサービス。
/// </summary>
public static class PathResolutionService
{
    public static PathResolutionResult ResolveFolderPath(SyncFolderEndpoint endpoint, string displayName)
    {
        if (string.IsNullOrWhiteSpace(endpoint.Path))
        {
            return new PathResolutionResult(false, null, $"{displayName} のパスが設定されていません。");
        }

        var savedPath = endpoint.Path.Trim();

        // 1. ボリュームシリアル番号が記録されている場合は、シリアル番号一致を優先してドライブを解決する
        if (!string.IsNullOrWhiteSpace(endpoint.VolumeSerialNumber))
        {
            var currentSerialAtSavedPath = VolumeInfoService.GetVolumeSerialNumber(savedPath);
            if (string.Equals(currentSerialAtSavedPath, endpoint.VolumeSerialNumber, StringComparison.OrdinalIgnoreCase) &&
                Directory.Exists(savedPath))
            {
                return new PathResolutionResult(true, savedPath, null);
            }

            // ドライブレターが変わっている可能性を考慮し、接続中ドライブから同じシリアル番号を探索
            var relocated = TryRelocateByVolumeSerial(savedPath, endpoint.VolumeSerialNumber);
            if (relocated is not null)
            {
                if (Directory.Exists(relocated))
                {
                    return new PathResolutionResult(true, relocated, null);
                }

                return new PathResolutionResult(
                    false,
                    null,
                    $"{displayName} のドライブは検出されましたが、フォルダが見つかりません: {relocated}");
            }

            return new PathResolutionResult(
                false,
                null,
                $"{displayName} のドライブ（S/N: {endpoint.VolumeSerialNumber}）が見つかりません。USB メモリ等が接続されているか確認してください。");
        }

        // 2. UNC パスなどシリアル番号がない場合はパス文字列で直接確認
        if (Directory.Exists(savedPath))
        {
            return new PathResolutionResult(true, savedPath, null);
        }

        return new PathResolutionResult(
            false,
            null,
            $"{displayName} のフォルダが見つかりません: {savedPath}");
    }

    private static string? TryRelocateByVolumeSerial(string savedPath, string targetSerial)
    {
        var savedRoot = Path.GetPathRoot(savedPath);
        if (string.IsNullOrEmpty(savedRoot) || savedRoot.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return null;
        }

        var relativeFromRoot = Path.GetRelativePath(savedRoot, savedPath);

        foreach (var drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady)
            {
                continue;
            }

            var serial = VolumeInfoService.GetVolumeSerialNumber(drive.Name);
            if (string.Equals(serial, targetSerial, StringComparison.OrdinalIgnoreCase))
            {
                return relativeFromRoot == "."
                    ? drive.Name
                    : Path.Combine(drive.Name, relativeFromRoot);
            }
        }

        return null;
    }
}
