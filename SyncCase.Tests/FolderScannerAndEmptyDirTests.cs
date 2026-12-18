using System.IO;
using SyncCase.Models;
using SyncCase.Services;
using Xunit;

namespace SyncCase.Tests;

public class FolderScannerAndEmptyDirTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly string _folder1;
    private readonly string _folder2;

    public FolderScannerAndEmptyDirTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "SyncCaseEmptyDirTests_" + Guid.NewGuid().ToString("N"));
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
    public void Scan_WithCustomExcludedPatterns_ExcludesMatchingFilesAndDirectories()
    {
        File.WriteAllText(Path.Combine(_folder1, "keep.txt"), "ok");
        File.WriteAllText(Path.Combine(_folder1, "temp.tmp"), "ignore");
        Directory.CreateDirectory(Path.Combine(_folder1, "cache"));
        File.WriteAllText(Path.Combine(_folder1, "cache", "data.bin"), "ignore");

        var entries = FolderScanner.Scan(_folder1, ["*.tmp", "cache"], includeEmptyDirectories: false);

        var entry = Assert.Single(entries);
        Assert.Equal("keep.txt", entry.RelativePath);
    }

    [Fact]
    public void EmptyDirectory_AddAndDelete_WorksThroughPlannerAndExecutor()
    {
        var emptyDir1 = Path.Combine(_folder1, "NewEmpty");
        Directory.CreateDirectory(emptyDir1);

        var existing1 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existing2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var files1 = FolderScanner.Scan(_folder1, null, includeEmptyDirectories: true, existing1);
        var files2 = FolderScanner.Scan(_folder2, null, includeEmptyDirectories: true, existing2);

        var plan = SyncPlanner.BuildPlan(files1, files2, snapshot: null, existing1, existing2);
        var addDirItem = Assert.Single(plan);
        Assert.True(addDirItem.IsDirectory);
        Assert.Equal(SyncActionType.AddToFolder2, addDirItem.Action);

        var deletedDirs = new List<string>();
        var executor = new SyncExecutor(
            _ => { },
            dir =>
            {
                deletedDirs.Add(dir);
                Directory.Delete(dir, recursive: true);
            });

        var pairId = Guid.NewGuid();
        var execResult = executor.Execute(pairId, _folder1, _folder2, plan, syncEmptyFolders: true);

        Assert.True(Directory.Exists(Path.Combine(_folder2, "NewEmpty")));
        Assert.Contains(execResult.NextSnapshot.Files, f => f.RelativePath == "NewEmpty" && f.IsDirectory);

        // Folder2 側で空フォルダを削除した場合、Folder1 側も削除対象になること
        Directory.Delete(Path.Combine(_folder2, "NewEmpty"));
        existing1.Clear();
        existing2.Clear();
        var files1After = FolderScanner.Scan(_folder1, null, includeEmptyDirectories: true, existing1);
        var files2After = FolderScanner.Scan(_folder2, null, includeEmptyDirectories: true, existing2);

        var deletePlan = SyncPlanner.BuildPlan(files1After, files2After, execResult.NextSnapshot, existing1, existing2);
        var deleteDirItem = Assert.Single(deletePlan);
        Assert.Equal(SyncActionType.DeleteFromFolder1, deleteDirItem.Action);

        executor.Execute(pairId, _folder1, _folder2, deletePlan, syncEmptyFolders: true);
        Assert.False(Directory.Exists(emptyDir1));
        Assert.Single(deletedDirs);
    }

    [Fact]
    public void EmptyDirectory_WhenFileAddedInsideOnOneSide_DoesNotPlanDeletion()
    {
        // 前回は EmptyDir が空フォルダとして同期されていた状態
        Directory.CreateDirectory(Path.Combine(_folder1, "SharedDir"));
        Directory.CreateDirectory(Path.Combine(_folder2, "SharedDir"));
        File.WriteAllText(Path.Combine(_folder2, "SharedDir", "note.txt"), "hello");

        var snapshot = new SyncSnapshot
        {
            PairId = Guid.NewGuid(),
            Files =
            [
                new FileEntrySnapshot
                {
                    RelativePath = "SharedDir",
                    IsDirectory = true,
                    LastWriteTimeUtc = DateTime.UtcNow
                }
            ]
        };

        var existing1 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existing2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var files1 = FolderScanner.Scan(_folder1, null, includeEmptyDirectories: true, existing1);
        var files2 = FolderScanner.Scan(_folder2, null, includeEmptyDirectories: true, existing2);

        var plan = SyncPlanner.BuildPlan(files1, files2, snapshot, existing1, existing2);

        // SharedDir の削除は計画されず、SharedDir\note.txt の追加だけが計画されること
        var item = Assert.Single(plan);
        Assert.Equal(Path.Combine("SharedDir", "note.txt"), item.RelativePath);
        Assert.Equal(SyncActionType.AddToFolder1, item.Action);
    }
}
