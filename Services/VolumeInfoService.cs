using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace SyncCase.Services;

/// <summary>
/// ドライブのボリュームシリアル番号を取得するサービス。
/// </summary>
public static class VolumeInfoService
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeInformation(
        string lpRootPathName,
        StringBuilder lpVolumeNameBuffer,
        int nVolumeNameSize,
        out uint lpVolumeSerialNumber,
        out uint lpMaximumComponentLength,
        out uint lpFileSystemFlags,
        StringBuilder lpFileSystemNameBuffer,
        int nFileSystemNameSize);

    /// <summary>
    /// 指定されたパスが存在するドライブのボリュームシリアル番号を "XXXX-XXXX" 形式で取得する。
    /// UNC パスや取得できないドライブの場合は null を返す。
    /// </summary>
    public static string? GetVolumeSerialNumber(string? folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
        {
            return null;
        }

        string? root;
        try
        {
            var fullPath = Path.GetFullPath(folderPath.Trim());
            root = Path.GetPathRoot(fullPath);
        }
        catch
        {
            return null;
        }

        if (string.IsNullOrEmpty(root) || root.StartsWith(@"\\", StringComparison.Ordinal))
        {
            // UNC パス（ネットワーク共有）はボリュームシリアル番号での追跡対象外とする
            return null;
        }

        if (!root.EndsWith(Path.DirectorySeparatorChar))
        {
            root += Path.DirectorySeparatorChar;
        }

        var volumeName = new StringBuilder(261);
        var fsName = new StringBuilder(261);

        if (!GetVolumeInformation(
                root,
                volumeName,
                volumeName.Capacity,
                out uint serial,
                out _,
                out _,
                fsName,
                fsName.Capacity))
        {
            return null;
        }

        if (serial == 0)
        {
            return null;
        }

        var high = (serial >> 16) & 0xFFFF;
        var low = serial & 0xFFFF;
        return $"{high:X4}-{low:X4}";
    }
}
