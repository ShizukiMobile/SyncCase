using SyncCase.Infrastructure;
using SyncCase.Models;

namespace SyncCase.ViewModels;

public sealed record SyncActionChoice(string Label, SyncActionType Action);

/// <summary>
/// 同期対象プレビューリストの1行を表す ViewModel。
/// </summary>
public sealed class SyncPlanItemViewModel : ObservableObject
{
    private readonly string _folder1Name;
    private readonly string _folder2Name;
    private readonly string _folder1RootPath;
    private readonly string _folder2RootPath;

    public SyncPlanItem Model { get; }

    public SyncPlanItemViewModel(
        SyncPlanItem model,
        string folder1Name,
        string folder2Name,
        string folder1RootPath = "",
        string folder2RootPath = "")
    {
        Model = model;
        _folder1Name = folder1Name;
        _folder2Name = folder2Name;
        _folder1RootPath = folder1RootPath;
        _folder2RootPath = folder2RootPath;
    }

    public string Folder1DisplayName => _folder1Name;
    public string Folder2DisplayName => _folder2Name;
    public string? Folder1FilePath => Model.Folder1File?.FullPath;
    public string? Folder2FilePath => Model.Folder2File?.FullPath;
    public string Folder1RootPath => _folder1RootPath;
    public string Folder2RootPath => _folder2RootPath;

    public bool IsConflict => Model.IsConflict;

    public string RelativePath => Model.RelativePath;

    private ScannedFileInfo? TargetFile => Model.Action switch
    {
        SyncActionType.AddToFolder2 => Model.Folder1File,
        SyncActionType.OverwriteFolder2WithFolder1 => Model.Folder1File,
        SyncActionType.DeleteFromFolder1 => Model.Folder1File,
        SyncActionType.AddToFolder1 => Model.Folder2File,
        SyncActionType.OverwriteFolder1WithFolder2 => Model.Folder2File,
        SyncActionType.DeleteFromFolder2 => Model.Folder2File,
        _ => null
    };

    public string TargetLastWriteTimeText => TargetFile is { } file
        ? $"{file.LastWriteTimeUtc.ToLocalTime():yyyy/MM/dd HH:mm:ss}"
        : "-";

    public DateTime TargetLastWriteTimeSortKey => TargetFile?.LastWriteTimeUtc ?? DateTime.MinValue;

    public string TargetFileSizeText => TargetFile is { } file
        ? (file.IsDirectory ? "(フォルダ)" : FormatFileSize(file.Size))
        : "-";

    public long TargetFileSizeSortKey => TargetFile is { } file && !file.IsDirectory
        ? file.Size
        : -1;

    public int OperationSeverity => Model.Action switch
    {
        SyncActionType.Conflict => 5,
        SyncActionType.DeleteFromFolder1 or SyncActionType.DeleteFromFolder2 => 4,
        SyncActionType.OverwriteFolder1WithFolder2 or SyncActionType.OverwriteFolder2WithFolder1 => 3,
        SyncActionType.AddToFolder1 or SyncActionType.AddToFolder2 => 2,
        SyncActionType.Skip => 1,
        _ => 0
    };

    public string OperationText => Model.Action switch
    {
        SyncActionType.AddToFolder2 => $"{_folder2Name}に追加",
        SyncActionType.AddToFolder1 => $"{_folder1Name}に追加",
        SyncActionType.OverwriteFolder1WithFolder2 => $"{_folder1Name}を{_folder2Name}で上書き",
        SyncActionType.OverwriteFolder2WithFolder1 => $"{_folder2Name}を{_folder1Name}で上書き",
        SyncActionType.DeleteFromFolder1 => $"{_folder1Name}から削除",
        SyncActionType.DeleteFromFolder2 => $"{_folder2Name}から削除",
        SyncActionType.Conflict => "競合（解決が必要）",
        SyncActionType.Skip => "スキップ（今回は変更しない）",
        _ => string.Empty
    };

    public string OperationCategory => Model.Action switch
    {
        SyncActionType.AddToFolder1 or SyncActionType.AddToFolder2 => "Add",
        SyncActionType.OverwriteFolder1WithFolder2 or SyncActionType.OverwriteFolder2WithFolder1 => "Overwrite",
        SyncActionType.DeleteFromFolder1 or SyncActionType.DeleteFromFolder2 => "Delete",
        SyncActionType.Conflict => "Conflict",
        SyncActionType.Skip => "Skip",
        _ => string.Empty
    };

    public string ConflictDetailText
    {
        get
        {
            if (!IsConflict)
            {
                return string.Empty;
            }

            var part1 = FormatEndpointDetail(_folder1Name, Model.Folder1File);
            var part2 = FormatEndpointDetail(_folder2Name, Model.Folder2File);
            return $"{part1}   |   {part2}";
        }
    }

    public string HoverTooltipText
    {
        get
        {
            var lines = new List<string>
            {
                $"相対パス: {Model.RelativePath}",
                $"操作: {OperationText}",
                string.Empty,
                FormatHoverEndpoint(_folder1Name, Model.Folder1File, _folder1RootPath),
                string.Empty,
                FormatHoverEndpoint(_folder2Name, Model.Folder2File, _folder2RootPath)
            };
            return string.Join(Environment.NewLine, lines);
        }
    }

    private string FormatHoverEndpoint(string folderName, ScannedFileInfo? file, string rootPath)
    {
        if (file is null)
        {
            var missingPath = string.IsNullOrWhiteSpace(rootPath)
                ? "（存在しません）"
                : $"{System.IO.Path.Combine(rootPath, Model.RelativePath)}（存在しません）";
            return $"[{folderName}] {missingPath}";
        }

        var localTime = file.LastWriteTimeUtc.ToLocalTime();
        var sizeText = file.IsDirectory ? "(フォルダ)" : FormatFileSize(file.Size);
        return $"[{folderName}] {file.FullPath}{Environment.NewLine}  更新日時: {localTime:yyyy/MM/dd HH:mm:ss}  |  サイズ: {sizeText}";
    }

    private static string FormatEndpointDetail(string folderName, ScannedFileInfo? file)
    {
        if (file is null)
        {
            return $"{folderName}: （削除済み）";
        }

        var localTime = file.LastWriteTimeUtc.ToLocalTime();
        return $"{folderName}: {localTime:yyyy/MM/dd HH:mm:ss} ({FormatFileSize(file.Size)})";
    }

    private static string FormatFileSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unitIndex = 0;
        while (value >= 1024 && unitIndex < units.Length - 1)
        {
            value /= 1024;
            unitIndex++;
        }

        return unitIndex == 0
            ? $"{bytes} B"
            : $"{value:0.#} {units[unitIndex]}";
    }

    public IReadOnlyList<SyncActionChoice> GetAvailableChoices()
    {
        var has1 = Model.Folder1File is not null;
        var has2 = Model.Folder2File is not null;

        if (has1 && has2)
        {
            return
            [
                new SyncActionChoice($"「{_folder1Name}」を保持（{_folder2Name}を上書き）", SyncActionType.OverwriteFolder2WithFolder1),
                new SyncActionChoice($"「{_folder2Name}」を保持（{_folder1Name}を上書き）", SyncActionType.OverwriteFolder1WithFolder2),
                new SyncActionChoice("スキップ（今回は変更しない）", SyncActionType.Skip)
            ];
        }

        if (has1)
        {
            return
            [
                new SyncActionChoice($"「{_folder1Name}」を保持（{_folder2Name}に復元 / 追加）", SyncActionType.AddToFolder2),
                new SyncActionChoice($"「{_folder1Name}」から削除（ごみ箱）", SyncActionType.DeleteFromFolder1),
                new SyncActionChoice("スキップ（今回は変更しない）", SyncActionType.Skip)
            ];
        }

        if (has2)
        {
            return
            [
                new SyncActionChoice($"「{_folder2Name}」を保持（{_folder1Name}に復元 / 追加）", SyncActionType.AddToFolder1),
                new SyncActionChoice($"「{_folder2Name}」から削除（ごみ箱）", SyncActionType.DeleteFromFolder2),
                new SyncActionChoice("スキップ（今回は変更しない）", SyncActionType.Skip)
            ];
        }

        return [new SyncActionChoice("スキップ（今回は変更しない）", SyncActionType.Skip)];
    }

    public void SetAction(SyncActionType action)
    {
        Model.Action = action;
        Refresh();
    }

    public void Refresh()
    {
        OnPropertyChanged(nameof(IsConflict));
        OnPropertyChanged(nameof(RelativePath));
        OnPropertyChanged(nameof(TargetLastWriteTimeText));
        OnPropertyChanged(nameof(TargetLastWriteTimeSortKey));
        OnPropertyChanged(nameof(TargetFileSizeText));
        OnPropertyChanged(nameof(TargetFileSizeSortKey));
        OnPropertyChanged(nameof(OperationText));
        OnPropertyChanged(nameof(OperationCategory));
        OnPropertyChanged(nameof(OperationSeverity));
        OnPropertyChanged(nameof(ConflictDetailText));
        OnPropertyChanged(nameof(HoverTooltipText));
    }
}
