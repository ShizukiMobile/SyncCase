using SyncCase.Services;
using Xunit;

namespace SyncCase.Tests;

public class FolderDisplayHelperTests
{
    [Fact]
    public void ResolvePairNamesOnSave_DifferentNames_ReturnsFolderNamesWithoutSuffix()
    {
        var (name1, name2) = FolderDisplayHelper.ResolvePairNamesOnSave(
            "",
            @"C:\Users\User\Documents",
            "",
            @"E:\Backup");

        Assert.Equal("Documents", name1);
        Assert.Equal("Backup", name2);
    }

    [Fact]
    public void ResolvePairNamesOnSave_SameNameDifferentDrives_AppendsDriveLetters()
    {
        var (name1, name2) = FolderDisplayHelper.ResolvePairNamesOnSave(
            "",
            @"C:\Users\User\Documents",
            "",
            @"E:\Documents");

        Assert.Equal("Documents (C:)", name1);
        Assert.Equal("Documents (E:)", name2);
    }

    [Fact]
    public void ResolvePairNamesOnSave_SameNameLocalAndUnc_AppendsDriveLetterAndServerName()
    {
        var (name1, name2) = FolderDisplayHelper.ResolvePairNamesOnSave(
            "",
            @"C:\Projects\SyncData",
            "",
            @"\\nas-server\share\SyncData");

        Assert.Equal("SyncData (C:)", name1);
        Assert.Equal("SyncData (nas-server)", name2);
    }

    [Fact]
    public void ResolvePairNamesOnSave_SameNameSameDrive_AppendsParentFolderNames()
    {
        var (name1, name2) = FolderDisplayHelper.ResolvePairNamesOnSave(
            "",
            @"C:\Work\Data",
            "",
            @"C:\Backup\Data");

        Assert.Equal("Data (Work)", name1);
        Assert.Equal("Data (Backup)", name2);
    }

    [Fact]
    public void ResolvePairNamesOnSave_SameNameSameDriveOneAtRoot_FallsBackToDriveForRoot()
    {
        var (name1, name2) = FolderDisplayHelper.ResolvePairNamesOnSave(
            "",
            @"C:\Data",
            "",
            @"C:\Backup\Data");

        Assert.Equal("Data (C:)", name1);
        Assert.Equal("Data (Backup)", name2);
    }

    [Fact]
    public void ResolvePairNamesOnSave_CustomNamesProvided_PreservesCustomNames()
    {
        var (name1, name2) = FolderDisplayHelper.ResolvePairNamesOnSave(
            "メインPC",
            @"C:\Data",
            "USB側",
            @"E:\Data");

        Assert.Equal("メインPC", name1);
        Assert.Equal("USB側", name2);
    }
}
