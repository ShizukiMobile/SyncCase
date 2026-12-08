namespace SyncCase.Models;

/// <summary>
/// 同期対象ファイルに対する操作種別。
/// </summary>
public enum SyncActionType
{
    AddToFolder2,
    AddToFolder1,
    OverwriteFolder1WithFolder2,
    OverwriteFolder2WithFolder1,
    DeleteFromFolder1,
    DeleteFromFolder2,
    Conflict,
    Skip
}
