using System.IO;
using Microsoft.VisualBasic.FileIO;
using SyncCase.Models;

namespace SyncCase.Services;

public sealed record SyncProgress(int Completed, int Total, string CurrentRelativePath);

public sealed record SyncExecutionResult(
    int SucceededCount,
    IReadOnlyList<string> Errors,
    SyncSnapshot NextSnapshot);

/// <summary>
/// 同期計画に基づいてファイルコピー・上書き・ごみ箱削除・空フォルダ操作を実行し、次回用スナップショットを構築するサービス。
/// </summary>
public sealed class SyncExecutor
{
    private readonly Action<string> _sendFileToRecycleBin;
    private readonly Action<string> _sendDirectoryToRecycleBin;

    public SyncExecutor(
        Action<string>? sendFileToRecycleBin = null,
        Action<string>? sendDirectoryToRecycleBin = null)
    {
        _sendFileToRecycleBin = sendFileToRecycleBin ?? DefaultSendFileToRecycleBin;
        _sendDirectoryToRecycleBin = sendDirectoryToRecycleBin ?? DefaultSendDirectoryToRecycleBin;
    }

    public SyncExecutionResult Execute(
        Guid pairId,
        string folder1Root,
        string folder2Root,
        IReadOnlyList<SyncPlanItem> plan,
        IProgress<SyncProgress>? progress = null,
        IReadOnlyList<string>? excludedPatterns = null,
        bool syncEmptyFolders = false)
    {
        if (plan.Any(item => item.Action == SyncActionType.Conflict))
        {
            throw new InvalidOperationException("未解決の競合が存在するため同期を実行できません。");
        }

        var targets = plan.Where(item => item.Action != SyncActionType.Skip).ToList();
        var total = targets.Count;
        var completed = 0;
        var succeeded = 0;
        var errors = new List<string>();
        var skippedOrFailedItems = new Dictionary<string, FileEntrySnapshot?>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in plan)
        {
            if (item.Action == SyncActionType.Skip)
            {
                skippedOrFailedItems[item.RelativePath] = item.BaselineFile;
            }
        }

        foreach (var item in targets)
        {
            progress?.Report(new SyncProgress(completed, total, item.RelativePath));

            try
            {
                ExecuteSingleItem(folder1Root, folder2Root, item);
                succeeded++;
            }
            catch (Exception ex)
            {
                errors.Add($"{item.RelativePath}: {ex.Message}");
                skippedOrFailedItems[item.RelativePath] = item.BaselineFile;
            }
            finally
            {
                completed++;
                progress?.Report(new SyncProgress(completed, total, item.RelativePath));
            }
        }

        var nextSnapshot = BuildNextSnapshot(
            pairId,
            folder1Root,
            skippedOrFailedItems,
            excludedPatterns,
            syncEmptyFolders);
        return new SyncExecutionResult(succeeded, errors, nextSnapshot);
    }

    private void ExecuteSingleItem(string folder1Root, string folder2Root, SyncPlanItem item)
    {
        var path1 = Path.Combine(folder1Root, item.RelativePath);
        var path2 = Path.Combine(folder2Root, item.RelativePath);

        if (item.IsDirectory)
        {
            ExecuteDirectoryItem(path1, path2, item.Action);
            return;
        }

        switch (item.Action)
        {
            case SyncActionType.AddToFolder2:
            case SyncActionType.OverwriteFolder2WithFolder1:
                CopyFileWithDirectory(path1, path2);
                break;

            case SyncActionType.AddToFolder1:
            case SyncActionType.OverwriteFolder1WithFolder2:
                CopyFileWithDirectory(path2, path1);
                break;

            case SyncActionType.DeleteFromFolder1:
                if (File.Exists(path1))
                {
                    _sendFileToRecycleBin(path1);
                }
                break;

            case SyncActionType.DeleteFromFolder2:
                if (File.Exists(path2))
                {
                    _sendFileToRecycleBin(path2);
                }
                break;

            case SyncActionType.Skip:
                break;

            default:
                throw new InvalidOperationException($"未対応の同期操作です: {item.Action}");
        }
    }

    private void ExecuteDirectoryItem(string path1, string path2, SyncActionType action)
    {
        switch (action)
        {
            case SyncActionType.AddToFolder2:
            case SyncActionType.OverwriteFolder2WithFolder1:
                Directory.CreateDirectory(path2);
                break;

            case SyncActionType.AddToFolder1:
            case SyncActionType.OverwriteFolder1WithFolder2:
                Directory.CreateDirectory(path1);
                break;

            case SyncActionType.DeleteFromFolder1:
                if (Directory.Exists(path1))
                {
                    _sendDirectoryToRecycleBin(path1);
                }
                break;

            case SyncActionType.DeleteFromFolder2:
                if (Directory.Exists(path2))
                {
                    _sendDirectoryToRecycleBin(path2);
                }
                break;

            case SyncActionType.Skip:
                break;

            default:
                throw new InvalidOperationException($"未対応の同期操作です: {action}");
        }
    }

    private static void CopyFileWithDirectory(string sourcePath, string destinationPath)
    {
        var destinationDir = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(destinationDir))
        {
            Directory.CreateDirectory(destinationDir);
        }

        if (File.Exists(destinationPath))
        {
            var attrs = File.GetAttributes(destinationPath);
            if ((attrs & FileAttributes.ReadOnly) != 0)
            {
                File.SetAttributes(destinationPath, attrs & ~FileAttributes.ReadOnly);
            }
        }

        File.Copy(sourcePath, destinationPath, overwrite: true);
    }

    private static SyncSnapshot BuildNextSnapshot(
        Guid pairId,
        string folder1Root,
        Dictionary<string, FileEntrySnapshot?> skippedOrFailedItems,
        IReadOnlyList<string>? excludedPatterns,
        bool syncEmptyFolders)
    {
        var currentFiles = FolderScanner.Scan(folder1Root, excludedPatterns, syncEmptyFolders);
        var entries = new List<FileEntrySnapshot>();

        foreach (var file in currentFiles)
        {
            if (skippedOrFailedItems.ContainsKey(file.RelativePath))
            {
                continue;
            }

            entries.Add(new FileEntrySnapshot
            {
                RelativePath = file.RelativePath,
                Size = file.Size,
                LastWriteTimeUtc = file.LastWriteTimeUtc,
                IsDirectory = file.IsDirectory
            });
        }

        foreach (var (_, baseline) in skippedOrFailedItems)
        {
            if (baseline is not null)
            {
                entries.Add(new FileEntrySnapshot
                {
                    RelativePath = baseline.RelativePath,
                    Size = baseline.Size,
                    LastWriteTimeUtc = baseline.LastWriteTimeUtc,
                    IsDirectory = baseline.IsDirectory
                });
            }
        }

        return new SyncSnapshot
        {
            PairId = pairId,
            SavedAt = DateTimeOffset.Now,
            Files = entries.OrderBy(e => e.RelativePath, StringComparer.OrdinalIgnoreCase).ToList()
        };
    }

    private static void DefaultSendFileToRecycleBin(string filePath)
    {
        FileSystem.DeleteFile(
            filePath,
            UIOption.OnlyErrorDialogs,
            RecycleOption.SendToRecycleBin);
    }

    private static void DefaultSendDirectoryToRecycleBin(string directoryPath)
    {
        FileSystem.DeleteDirectory(
            directoryPath,
            UIOption.OnlyErrorDialogs,
            RecycleOption.SendToRecycleBin);
    }
}
