using System.IO;
using SyncCase.Models;
using SyncCase.Services;
using Xunit;

namespace SyncCase.Tests;

public class FriendlyErrorHelperTests : IDisposable
{
    private readonly string _tempRoot;

    public FriendlyErrorHelperTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "SyncCaseFriendlyErrTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public void ToJapaneseMessage_MapsCommonExceptionsAndHResults()
    {
        var locked = new IOException("The process cannot access the file", unchecked((int)0x80070020));
        var diskFull = new IOException("There is not enough space on the disk", unchecked((int)0x80070070));
        var netErr = new IOException("The network path was not found", unchecked((int)0x80070035));
        var unauth = new UnauthorizedAccessException("Access denied");
        var notFound = new FileNotFoundException("Missing");

        Assert.Contains("使用中", FriendlyErrorHelper.ToJapaneseMessage(locked));
        Assert.Contains("空き容量", FriendlyErrorHelper.ToJapaneseMessage(diskFull));
        Assert.Contains("ネットワーク", FriendlyErrorHelper.ToJapaneseMessage(netErr));
        Assert.Contains("アクセス権限", FriendlyErrorHelper.ToJapaneseMessage(unauth));
        Assert.Contains("見つかりませんでした", FriendlyErrorHelper.ToJapaneseMessage(notFound));
    }

    [Fact]
    public void Execute_DeleteLockedFile_CapturesJapaneseErrorWithoutWindowsDialog()
    {
        var folder1 = Path.Combine(_tempRoot, "F1");
        var folder2 = Path.Combine(_tempRoot, "F2");
        Directory.CreateDirectory(folder1);
        Directory.CreateDirectory(folder2);

        var lockedFile = Path.Combine(folder1, "locked.txt");
        File.WriteAllText(lockedFile, "locked-content");

        using var lockStream = new FileStream(lockedFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var executor = new SyncExecutor();
        var plan = new List<SyncPlanItem>
        {
            new()
            {
                RelativePath = "locked.txt",
                Folder1File = new ScannedFileInfo("locked.txt", lockedFile, 14, DateTime.UtcNow),
                Action = SyncActionType.DeleteFromFolder1
            }
        };

        var result = executor.Execute(Guid.NewGuid(), folder1, folder2, plan);

        Assert.Equal(0, result.SucceededCount);
        var error = Assert.Single(result.Errors);
        Assert.Contains("locked.txt", error);
        Assert.Contains("使用中", error);
    }
}
