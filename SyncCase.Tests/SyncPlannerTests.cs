using SyncCase.Models;
using SyncCase.Services;
using Xunit;

namespace SyncCase.Tests;

public class SyncPlannerTests
{
    private static readonly DateTime BaseTime = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void InitialSync_NewFilesOnEachSide_ShouldPlanAdds()
    {
        var f1 = new List<ScannedFileInfo>
        {
            new("a.txt", @"C:\F1\a.txt", 100, BaseTime)
        };
        var f2 = new List<ScannedFileInfo>
        {
            new("b.txt", @"D:\F2\b.txt", 200, BaseTime)
        };

        var plan = SyncPlanner.BuildPlan(f1, f2, snapshot: null);

        Assert.Equal(2, plan.Count);
        Assert.Equal(SyncActionType.AddToFolder2, plan[0].Action);
        Assert.Equal(SyncActionType.AddToFolder1, plan[1].Action);
    }

    [Fact]
    public void InitialSync_SameFileWithin2Seconds_ShouldBeIgnored()
    {
        var f1 = new List<ScannedFileInfo>
        {
            new("same.txt", @"C:\F1\same.txt", 100, BaseTime)
        };
        var f2 = new List<ScannedFileInfo>
        {
            new("same.txt", @"D:\F2\same.txt", 100, BaseTime.AddSeconds(2))
        };

        var plan = SyncPlanner.BuildPlan(f1, f2, snapshot: null);

        Assert.Empty(plan);
    }

    [Fact]
    public void InitialSync_SameFileOver2SecondsDiff_ShouldBeConflict()
    {
        var f1 = new List<ScannedFileInfo>
        {
            new("diff.txt", @"C:\F1\diff.txt", 100, BaseTime)
        };
        var f2 = new List<ScannedFileInfo>
        {
            new("diff.txt", @"D:\F2\diff.txt", 100, BaseTime.AddSeconds(3))
        };

        var plan = SyncPlanner.BuildPlan(f1, f2, snapshot: null);

        var item = Assert.Single(plan);
        Assert.Equal(SyncActionType.Conflict, item.Action);
    }

    [Fact]
    public void ThreeWay_ModifiedOnOneSide_ShouldOverwriteOtherSide()
    {
        var snapshot = new SyncSnapshot
        {
            Files =
            [
                new FileEntrySnapshot { RelativePath = "doc.txt", Size = 100, LastWriteTimeUtc = BaseTime }
            ]
        };

        var f1 = new List<ScannedFileInfo>
        {
            new("doc.txt", @"C:\F1\doc.txt", 100, BaseTime)
        };
        var f2 = new List<ScannedFileInfo>
        {
            new("doc.txt", @"D:\F2\doc.txt", 150, BaseTime.AddMinutes(5))
        };

        var plan = SyncPlanner.BuildPlan(f1, f2, snapshot);

        var item = Assert.Single(plan);
        Assert.Equal(SyncActionType.OverwriteFolder1WithFolder2, item.Action);
    }

    [Fact]
    public void ThreeWay_DeletedOnOneSideAndUnchangedOnOther_ShouldDelete()
    {
        var snapshot = new SyncSnapshot
        {
            Files =
            [
                new FileEntrySnapshot { RelativePath = "old.txt", Size = 100, LastWriteTimeUtc = BaseTime }
            ]
        };

        var f1 = new List<ScannedFileInfo>
        {
            new("old.txt", @"C:\F1\old.txt", 100, BaseTime.AddSeconds(1))
        };
        var f2 = new List<ScannedFileInfo>();

        var plan = SyncPlanner.BuildPlan(f1, f2, snapshot);

        var item = Assert.Single(plan);
        Assert.Equal(SyncActionType.DeleteFromFolder1, item.Action);
    }

    [Fact]
    public void ThreeWay_DeletedOnOneSideButModifiedOnOther_ShouldBeConflict()
    {
        var snapshot = new SyncSnapshot
        {
            Files =
            [
                new FileEntrySnapshot { RelativePath = "important.txt", Size = 100, LastWriteTimeUtc = BaseTime }
            ]
        };

        var f1 = new List<ScannedFileInfo>
        {
            new("important.txt", @"C:\F1\important.txt", 120, BaseTime.AddMinutes(1))
        };
        var f2 = new List<ScannedFileInfo>();

        var plan = SyncPlanner.BuildPlan(f1, f2, snapshot);

        var item = Assert.Single(plan);
        Assert.Equal(SyncActionType.Conflict, item.Action);
    }

    [Fact]
    public void ThreeWay_ModifiedDifferentlyOnBothSides_ShouldBeConflict()
    {
        var snapshot = new SyncSnapshot
        {
            Files =
            [
                new FileEntrySnapshot { RelativePath = "shared.txt", Size = 100, LastWriteTimeUtc = BaseTime }
            ]
        };

        var f1 = new List<ScannedFileInfo>
        {
            new("shared.txt", @"C:\F1\shared.txt", 110, BaseTime.AddMinutes(1))
        };
        var f2 = new List<ScannedFileInfo>
        {
            new("shared.txt", @"D:\F2\shared.txt", 120, BaseTime.AddMinutes(2))
        };

        var plan = SyncPlanner.BuildPlan(f1, f2, snapshot);

        var item = Assert.Single(plan);
        Assert.Equal(SyncActionType.Conflict, item.Action);
    }
}
