using SyncCase.Infrastructure;
using SyncCase.Models;
using SyncCase.Services;

namespace SyncCase.ViewModels;

/// <summary>
/// メイン画面の同期ペア一覧に表示する ViewModel。
/// </summary>
public sealed class SyncPairItemViewModel : ObservableObject
{
    private readonly Func<AppSettings> _getSettings;

    public SyncPair Model { get; }

    public SyncPairItemViewModel(SyncPair model, Func<AppSettings> getSettings)
    {
        Model = model;
        _getSettings = getSettings;
    }

    public string Folder1DisplayName => FolderDisplayHelper.ResolveDisplayName(Model.Folder1, 1);

    public string Folder2DisplayName => FolderDisplayHelper.ResolveDisplayName(Model.Folder2, 2);

    public string PairTitle => $"{Folder1DisplayName} ⇄ {Folder2DisplayName}";

    public string Folder1Path => Model.Folder1.Path;

    public string Folder2Path => Model.Folder2.Path;

    public bool ShowVolumeSerialNumber => _getSettings().ShowVolumeSerialNumber;

    public string Folder1SerialText => string.IsNullOrWhiteSpace(Model.Folder1.VolumeSerialNumber)
        ? "取得不可（UNC等）"
        : Model.Folder1.VolumeSerialNumber;

    public string Folder2SerialText => string.IsNullOrWhiteSpace(Model.Folder2.VolumeSerialNumber)
        ? "取得不可（UNC等）"
        : Model.Folder2.VolumeSerialNumber;

    public string LastSyncedText => Model.LastSyncedAt.HasValue
        ? $"最終同期: {Model.LastSyncedAt.Value.LocalDateTime:yyyy/MM/dd HH:mm:ss}"
        : "未同期";

    /// <summary>
    /// 設定変更やペア編集後に表示プロパティを再評価する。
    /// </summary>
    public void RefreshDisplay()
    {
        OnPropertyChanged(nameof(Folder1DisplayName));
        OnPropertyChanged(nameof(Folder2DisplayName));
        OnPropertyChanged(nameof(PairTitle));
        OnPropertyChanged(nameof(Folder1Path));
        OnPropertyChanged(nameof(Folder2Path));
        OnPropertyChanged(nameof(ShowVolumeSerialNumber));
        OnPropertyChanged(nameof(Folder1SerialText));
        OnPropertyChanged(nameof(Folder2SerialText));
        OnPropertyChanged(nameof(LastSyncedText));
    }
}
