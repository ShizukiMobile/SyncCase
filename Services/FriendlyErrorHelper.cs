using System.ComponentModel;
using System.IO;

namespace SyncCase.Services;

/// <summary>
/// 例外や Win32 エラーコードをユーザー向けの日本語エラーメッセージに変換するヘルパー。
/// </summary>
public static class FriendlyErrorHelper
{
    public static string ToJapaneseMessage(Exception exception)
    {
        var ex = Unwrap(exception);

        if (ex is UnauthorizedAccessException)
        {
            return "アクセス権限がないため操作できません。読み取り専用や管理者権限が必要な場所でないか確認してください。";
        }

        if (ex is PathTooLongException)
        {
            return "ファイルパスが長すぎるため処理できません。";
        }

        if (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return "対象のファイルまたはフォルダが見つかりませんでした。";
        }

        if (ex is OperationCanceledException)
        {
            return "処理がキャンセルされました。";
        }

        if (ex is Win32Exception win32Ex)
        {
            return FromWin32ErrorCode(win32Ex.NativeErrorCode)
                   ?? "ファイル操作中にシステムエラーが発生しました。";
        }

        if (ex is IOException ioEx)
        {
            var win32Code = ExtractWin32ErrorCode(ioEx.HResult);
            if (win32Code.HasValue)
            {
                var mapped = FromWin32ErrorCode(win32Code.Value);
                if (mapped is not null)
                {
                    return mapped;
                }
            }

            return "ファイルの読み書き中にエラーが発生しました。別のアプリで使用中でないか確認してください。";
        }

        if (ex is InvalidOperationException && ContainsJapanese(ex.Message))
        {
            return ex.Message;
        }

        return "処理中に予期せぬエラーが発生しました。";
    }

    public static string? FromWin32ErrorCode(int errorCode) => errorCode switch
    {
        2 or 3 or 0x7C => "対象のファイルまたはフォルダが見つかりませんでした。",
        5 or 0x78 => "アクセス権限がないか、別のプログラムが使用中のため操作できません。",
        19 => "ドライブが書き込み禁止になっているため操作できません。",
        21 => "ドライブの準備ができていません。USB メモリ等の接続状態を確認してください。",
        32 or 33 => "別のプログラムがこのファイル（またはフォルダ）を使用中のため操作できません。開いているアプリを閉じてからやり直してください。",
        39 or 112 => "保存先ドライブの空き容量が不足しているため、操作できません。",
        53 or 67 or 1231 => "ネットワークドライブまたは共有フォルダに接続できません。接続状態を確認してください。",
        206 => "ファイルパスが長すぎるため処理できません。",
        _ => null
    };

    private static Exception Unwrap(Exception exception)
    {
        while (exception is AggregateException agg && agg.InnerException is not null)
        {
            exception = agg.InnerException;
        }

        return exception;
    }

    private static int? ExtractWin32ErrorCode(int hResult)
    {
        var unsigned = (uint)hResult;
        // FACILITY_WIN32 = 7 (0x8007xxxx)
        if ((unsigned & 0xFFFF0000u) == 0x80070000u)
        {
            return (int)(unsigned & 0xFFFFu);
        }

        return null;
    }

    private static bool ContainsJapanese(string text)
    {
        foreach (var ch in text)
        {
            if ((ch >= '\u3040' && ch <= '\u30FF') || (ch >= '\u4E00' && ch <= '\u9FFF'))
            {
                return true;
            }
        }

        return false;
    }
}
