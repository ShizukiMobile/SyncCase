using SyncCase.Models;

namespace SyncCase.Services;

/// <summary>
/// 2つのフォルダと前回スナップショットを 3-way 比較し、同期計画を作成する。
/// </summary>
public static class SyncPlanner
{
    public const double TimestampToleranceSeconds = 2.0;

    public static bool AreEquivalent(long sizeA, DateTime utcA, long sizeB, DateTime utcB)
    {
        if (sizeA != sizeB)
        {
            return false;
        }

        return Math.Abs((utcA - utcB).TotalSeconds) <= TimestampToleranceSeconds;
    }

    public static List<SyncPlanItem> BuildPlan(
        IReadOnlyList<ScannedFileInfo> folder1Files,
        IReadOnlyList<ScannedFileInfo> folder2Files,
        SyncSnapshot? snapshot)
    {
        var map1 = folder1Files.ToDictionary(f => f.RelativePath, StringComparer.OrdinalIgnoreCase);
        var map2 = folder2Files.ToDictionary(f => f.RelativePath, StringComparer.OrdinalIgnoreCase);
        var mapBase = (snapshot?.Files ?? [])
            .ToDictionary(f => f.RelativePath, StringComparer.OrdinalIgnoreCase);

        var allPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        allPaths.UnionWith(map1.Keys);
        allPaths.UnionWith(map2.Keys);
        allPaths.UnionWith(mapBase.Keys);

        var plan = new List<SyncPlanItem>();

        foreach (var relativePath in allPaths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            map1.TryGetValue(relativePath, out var f1);
            map2.TryGetValue(relativePath, out var f2);
            mapBase.TryGetValue(relativePath, out var b);

            var action = DetermineAction(f1, f2, b);
            if (action is null)
            {
                continue;
            }

            plan.Add(new SyncPlanItem
            {
                RelativePath = relativePath,
                Folder1File = f1,
                Folder2File = f2,
                BaselineFile = b,
                Action = action.Value
            });
        }

        return plan;
    }

    private static SyncActionType? DetermineAction(
        ScannedFileInfo? f1,
        ScannedFileInfo? f2,
        FileEntrySnapshot? baseline)
    {
        // 前回スナップショットに存在しない（新規ファイルまたは初回同期）
        if (baseline is null)
        {
            if (f1 is not null && f2 is null)
            {
                return SyncActionType.AddToFolder2;
            }

            if (f1 is null && f2 is not null)
            {
                return SyncActionType.AddToFolder1;
            }

            if (f1 is not null && f2 is not null)
            {
                return AreEquivalent(f1.Size, f1.LastWriteTimeUtc, f2.Size, f2.LastWriteTimeUtc)
                    ? null
                    : SyncActionType.Conflict;
            }

            return null;
        }

        // 前回スナップショットに存在していた場合
        if (f1 is null && f2 is null)
        {
            // 両方から削除済み
            return null;
        }

        if (f1 is not null && f2 is null)
        {
            // フォルダ2で削除された。フォルダ1が前回から未変更なら削除、変更されていれば競合
            var f1Unchanged = AreEquivalent(f1.Size, f1.LastWriteTimeUtc, baseline.Size, baseline.LastWriteTimeUtc);
            return f1Unchanged ? SyncActionType.DeleteFromFolder1 : SyncActionType.Conflict;
        }

        if (f1 is null && f2 is not null)
        {
            // フォルダ1で削除された。フォルダ2が前回から未変更なら削除、変更されていれば競合
            var f2Unchanged = AreEquivalent(f2.Size, f2.LastWriteTimeUtc, baseline.Size, baseline.LastWriteTimeUtc);
            return f2Unchanged ? SyncActionType.DeleteFromFolder2 : SyncActionType.Conflict;
        }

        // 両方に存在する（f1 != null && f2 != null）
        if (AreEquivalent(f1!.Size, f1.LastWriteTimeUtc, f2!.Size, f2.LastWriteTimeUtc))
        {
            // 両方が同じ内容・更新日時なら変更なし（両方で同じ変更をした場合も含む）
            return null;
        }

        var f1SameAsBase = AreEquivalent(f1.Size, f1.LastWriteTimeUtc, baseline.Size, baseline.LastWriteTimeUtc);
        var f2SameAsBase = AreEquivalent(f2.Size, f2.LastWriteTimeUtc, baseline.Size, baseline.LastWriteTimeUtc);

        if (!f1SameAsBase && f2SameAsBase)
        {
            return SyncActionType.OverwriteFolder2WithFolder1;
        }

        if (f1SameAsBase && !f2SameAsBase)
        {
            return SyncActionType.OverwriteFolder1WithFolder2;
        }

        // 両方とも前回から変更されており、かつ互いに異なる → 競合
        return SyncActionType.Conflict;
    }
}
