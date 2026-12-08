using System.IO;
using SyncCase.Models;
using SyncCase.Services;
using Xunit;

namespace SyncCase.Tests;

public class SyncExecutorTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly string _folder1;
    private readonly string _folder2;

    public SyncExecutorTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "SyncCaseTests_" + Guid.NewGuid().ToString("N"));
        _folder1 = Path.Combine(_tempRoot, "Folder1");
        _folder2 = Path.Combine(_tempRoot, "Folder2");
        Directory.CreateDirectory(_folder1);
        Directory.CreateDirectory(_folder2);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public void Execute_WithUnresolvedConflict_ThrowsInvalidOperationException()
    {
        var executor = new SyncExecutor(_ => { });
        var plan = new List<SyncPlanItem>
        {
            new() { RelativePath = "conflict.txt", Action = SyncActionType.Conflict }
        };

        Assert.Throws<InvalidOperationException>(() =>
            executor.Execute(Guid.NewGuid(), _folder1, _folder2, plan));
    }

    [Fact]
    public void Execute_AddOverwriteDeleteAndSkip_PerformsExpectedFileOpsAndSnapshot()
    {
        var baseTime = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        // Folder1: add1.txt (新規追加), sub/over.txt (上書き元), skip.txt (スキップ対象)
        File.WriteAllText(Path.Combine(_folder1, "add1.txt"), "hello");
        Directory.CreateDirectory(Path.Combine(_folder1, "sub"));
        File.WriteAllText(Path.Combine(_folder1, "sub", "over.txt"), "new-content");
        File.WriteAllText(Path.Combine(_folder1, "skip.txt"), "skip-me");

        // Folder2: sub/over.txt (上書き先), del2.txt (削除対象)
        Directory.CreateDirectory(Path.Combine(_folder2, "sub"));
        var over2Path = Path.Combine(_folder2, "sub", "over.txt");
        File.WriteAllText(over2Path, "old");
        File.SetLastWriteTimeUtc(over2Path, baseTime);
        var del2Path = Path.Combine(_folder2, "del2.txt");
        File.WriteAllText(del2Path, "delete-me");
        File.SetLastWriteTimeUtc(del2Path, baseTime);

        var deletedPaths = new List<string>();
        var executor = new SyncExecutor(p =>
        {
            deletedPaths.Add(p);
            File.Delete(p);
        });

        var files1 = FolderScanner.Scan(_folder1);
        var files2 = FolderScanner.Scan(_folder2);
        var prevSnapshot = new SyncSnapshot
        {
            PairId = Guid.NewGuid(),
            Files =
            [
                new FileEntrySnapshot
                {
                    RelativePath = Path.Combine("sub", "over.txt"),
                    Size = 3,
                    LastWriteTimeUtc = baseTime
                },
                new FileEntrySnapshot
                {
                    RelativePath = "del2.txt",
                    Size = 9,
                    LastWriteTimeUtc = baseTime
                }
            ]
        };

        var plan = SyncPlanner.BuildPlan(files1, files2, prevSnapshot);
        var skipItem = plan.Single(i => i.RelativePath == "skip.txt");
        skipItem.Action = SyncActionType.Skip;

        var result = executor.Execute(prevSnapshot.PairId, _folder1, _folder2, plan);

        Assert.Empty(result.Errors);
        Assert.Equal(3, result.SucceededCount);
        Assert.True(File.Exists(Path.Combine(_folder2, "add1.txt")));
        Assert.Equal("new-content", File.ReadAllText(Path.Combine(_folder2, "sub", "over.txt")));
        Assert.False(File.Exists(del2Path));
        Assert.Single(deletedPaths);

        // スナップショットには add1.txt と sub\over.txt が入り、skip.txt（前回なし）は入らない
        Assert.Contains(result.NextSnapshot.Files, f => f.RelativePath == "add1.txt");
        Assert.Contains(result.NextSnapshot.Files, f => f.RelativePath == Path.Combine("sub", "over.txt"));
        Assert.DoesNotContain(result.NextSnapshot.Files, f => f.RelativePath == "skip.txt");

        // 次回スキャンでも skip.txt だけが引き続き差分として検出されること
        var nextPlan = SyncPlanner.BuildPlan(
            FolderScanner.Scan(_folder1),
            FolderScanner.Scan(_folder2),
            result.NextSnapshot);
        var remaining = Assert.Single(nextPlan);
        Assert.Equal("skip.txt", remaining.RelativePath);
        Assert.Equal(SyncActionType.AddToFolder2, remaining.Action);
    }
}
