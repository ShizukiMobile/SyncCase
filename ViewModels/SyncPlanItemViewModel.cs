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

    public SyncPlanItem Model { get; }

    public SyncPlanItemViewModel(SyncPlanItem model, string folder1Name, string folder2Name)
    {
        Model = model;
        _folder1Name = folder1Name;
        _folder2Name = folder2Name;
    }

    public bool IsConflict => Model.IsConflict;

    public string Location => Model.Action switch
    {
        SyncActionType.AddToFolder2 => _folder1Name,
        SyncActionType.OverwriteFolder1WithFolder2 => _folder1Name,
        SyncActionType.DeleteFromFolder1 => _folder1Name,
        SyncActionType.AddToFolder1 => _folder2Name,
        SyncActionType.OverwriteFolder2WithFolder1 => _folder2Name,
        SyncActionType.DeleteFromFolder2 => _folder2Name,
        SyncActionType.Conflict => "両方 (競合)",
        SyncActionType.Skip => "-",
        _ => string.Empty
    };

    public string FilePath => Model.Action switch
    {
        SyncActionType.AddToFolder2 => Model.Folder1File?.FullPath ?? Model.RelativePath,
        SyncActionType.OverwriteFolder1WithFolder2 => Model.Folder1File?.FullPath ?? Model.RelativePath,
        SyncActionType.DeleteFromFolder1 => Model.Folder1File?.FullPath ?? Model.RelativePath,
        SyncActionType.AddToFolder1 => Model.Folder2File?.FullPath ?? Model.RelativePath,
        SyncActionType.OverwriteFolder2WithFolder1 => Model.Folder2File?.FullPath ?? Model.RelativePath,
        SyncActionType.DeleteFromFolder2 => Model.Folder2File?.FullPath ?? Model.RelativePath,
        SyncActionType.Conflict => Model.RelativePath,
        _ => Model.Folder1File?.FullPath ?? Model.Folder2File?.FullPath ?? Model.RelativePath
    };

    public string OperationText => Model.Action switch
    {
        SyncActionType.AddToFolder2 => $"{_folder2Name}に追加",
        SyncActionType.AddToFolder1 => $"{_folder1Name}に追加",
        SyncActionType.OverwriteFolder1WithFolder2 => $"{_folder2Name}で上書き",
        SyncActionType.OverwriteFolder2WithFolder1 => $"{_folder1Name}で上書き",
        SyncActionType.DeleteFromFolder1 => "削除（ごみ箱）",
        SyncActionType.DeleteFromFolder2 => "削除（ごみ箱）",
        SyncActionType.Conflict => "競合（解決が必要）",
        SyncActionType.Skip => "スキップ（今回は変更しない）",
        _ => string.Empty
    };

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
        OnPropertyChanged(nameof(Location));
        OnPropertyChanged(nameof(FilePath));
        OnPropertyChanged(nameof(OperationText));
    }
}
