using System.IO;
using System.Runtime.InteropServices;

namespace SyncCase.Services;

/// <summary>
/// Windows 標準のエラーダイアログを表示せずにファイル・フォルダをごみ箱へ移動するサービス。
/// </summary>
public static class RecycleBinService
{
    private const uint FoDelete = 0x0003;
    private const ushort FofSilent = 0x0004;
    private const ushort FofNoConfirmation = 0x0010;
    private const ushort FofAllowUndo = 0x0040;
    private const ushort FofNoErrorUi = 0x0400;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileOpStruct
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string? pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref ShFileOpStruct lpFileOp);

    public static void SendFileToRecycleBin(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return;
        }

        ExecuteDelete(filePath);

        if (File.Exists(filePath))
        {
            throw CreateSharingViolationException();
        }
    }

    public static void SendDirectoryToRecycleBin(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
        {
            return;
        }

        ExecuteDelete(directoryPath);

        if (Directory.Exists(directoryPath))
        {
            throw CreateSharingViolationException();
        }
    }

    private static void ExecuteDelete(string fullPath)
    {
        var normalized = Path.GetFullPath(fullPath);
        var fileOp = new ShFileOpStruct
        {
            wFunc = FoDelete,
            pFrom = normalized + "\0\0",
            fFlags = FofAllowUndo | FofNoConfirmation | FofNoErrorUi | FofSilent
        };

        var result = SHFileOperation(ref fileOp);
        if (result != 0)
        {
            var hResult = unchecked((int)(0x80070000 | (uint)(result & 0xFFFF)));
            throw new IOException("Recycle bin operation failed.", hResult);
        }

        if (fileOp.fAnyOperationsAborted)
        {
            throw new OperationCanceledException();
        }
    }

    private static IOException CreateSharingViolationException()
    {
        // ERROR_SHARING_VIOLATION (0x20)
        return new IOException("File is in use.", unchecked((int)0x80070020));
    }
}
