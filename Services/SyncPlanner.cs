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
        SyncSnapshot? snapshot,
        IReadOnlySet<string>? existingDirectories1 = null,
        IReadOnlySet<string>? existingDirectories2 = null)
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

            var action = DetermineAction(f1, f2, b, existingDirectories1, existingDirectories2);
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
        FileEntrySnapshot? baseline,
        IReadOnlySet<string>? existingDirectories1,
        IReadOnlySet<string>? existingDirectories2)
    {
        // 前回スナップショットに存在しない（新規エントリまたは初回同期）
        if (baseline is null)
        {
            if (f1 is not null && f2 is null)
            {
                // 相手側に既に同名ディレクトリが存在する場合は空フォルダの新規追加は不要
                if (f1.IsDirectory && existingDirectories2?.Contains(f1.RelativePath) == true)
                {
                    return null;
                }
                return SyncActionType.AddToFolder2;
            }

            if (f1 is null && f2 is not null)
            {
                if (f2.IsDirectory && existingDirectories1?.Contains(f2.RelativePath) == true)
                {
                    return null;
                }
                return SyncActionType.AddToFolder1;
            }

            if (f1 is not null && f2 is not null)
            {
                if (f1.IsDirectory && f2.IsDirectory)
                {
                    return null;
                }

                return AreEquivalent(f1.Size, f1.LastWriteTimeUtc, f2.Size, f2.LastWriteTimeUtc)
                    ? null
                    : SyncActionType.Conflict;
            }

            return null;
        }

        // 前回スナップショットに存在していた場合
        if (f1 is null && f2 is null)
        {
            // 両方から削除済み（または両方非空になった）
            return null;
        }

        if (f1 is not null && f2 is null)
        {
            if (baseline.IsDirectory)
            {
                // フォルダ2側が空でなくなっただけでディレクトリ自体は存在する場合は削除しない
                if (existingDirectories2?.Contains(baseline.RelativePath) == true)
                {
                    return null;
                }
                return f1.IsDirectory ? SyncActionType.DeleteFromFolder1 : SyncActionType.Conflict;
            }

            // フォルダ2で削除された。フォルダ1が前回から未変更なら削除、変更されていれば競合
            var f1Unchanged = AreEquivalent(f1.Size, f1.LastWriteTimeUtc, baseline.Size, baseline.LastWriteTimeUtc);
            return f1Unchanged ? SyncActionType.DeleteFromFolder1 : SyncActionType.Conflict;
        }

        if (f1 is null && f2 is not null)
        {
            if (baseline.IsDirectory)
            {
                if (existingDirectories1?.Contains(baseline.RelativePath) == true)
                {
                    return null;
                }
                return f2.IsDirectory ? SyncActionType.DeleteFromFolder2 : SyncActionType.Conflict;
            }

            // フォルダ1で削除された。フォルダ2が前回から未変更なら削除、変更されていれば競合
            var f2Unchanged = AreEquivalent(f2.Size, f2.LastWriteTimeUtc, baseline.Size, baseline.LastWriteTimeUtc);
            return f2Unchanged ? SyncActionType.DeleteFromFolder2 : SyncActionType.Conflict;
        }

        // 両方に存在する（f1 != null && f2 != null）
        if (f1 is null || f2 is null)
        {
            return null;
        }

        if (f1.IsDirectory && f2.IsDirectory)
        {
            return null;
        }

        if (AreEquivalent(f1.Size, f1.LastWriteTimeUtc, f2.Size, f2.LastWriteTimeUtc))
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
