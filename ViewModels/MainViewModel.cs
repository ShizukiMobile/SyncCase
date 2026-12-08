using System.Collections.ObjectModel;
using SyncCase.Infrastructure;
using SyncCase.Models;
using SyncCase.Services;

namespace SyncCase.ViewModels;

/// <summary>
/// メインウィンドウ用 ViewModel。
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly ConfigService _configService;
    private readonly SnapshotService _snapshotService;
    private AppConfig _config;
    private SyncPairItemViewModel? _selectedPair;
    private string _statusMessage = "同期ペアを選択するか、「新しい同期ペアを追加」から作成してください。";
    private bool _isScanning;
    private bool _hasScanned;
    private string _summaryText = "「同期対象を確認」をクリックすると、変更のあるファイルが一覧表示されます。";

    public ObservableCollection<SyncPairItemViewModel> SyncPairs { get; } = [];

    public ObservableCollection<SyncPlanItemViewModel> SyncItems { get; } = [];

    public SyncPairItemViewModel? SelectedPair
    {
        get => _selectedPair;
        set
        {
            if (SetProperty(ref _selectedPair, value))
            {
                EditPairCommand?.RaiseCanExecuteChanged();
                DeletePairCommand?.RaiseCanExecuteChanged();
                CheckSyncCommand?.RaiseCanExecuteChanged();
                ClearScanPreview();
                OnPropertyChanged(nameof(HasSelectedPair));
                OnPropertyChanged(nameof(ShowVolumeSerialNumber));
            }
        }
    }

    public bool HasSelectedPair => SelectedPair is not null;

    public bool ShowVolumeSerialNumber => _config.Settings.ShowVolumeSerialNumber;

    public AppSettings Settings => _config.Settings;

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
            {
                CheckSyncCommand?.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HasScanned
    {
        get => _hasScanned;
        private set => SetProperty(ref _hasScanned, value);
    }

    public int ConflictCount => SyncItems.Count(i => i.IsConflict);

    public bool HasConflicts => ConflictCount > 0;

    public string SummaryText
    {
        get => _summaryText;
        private set => SetProperty(ref _summaryText, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string ConfigPathDisplay => _configService.ConfigFilePath;

    public RelayCommand AddPairCommand { get; }
    public RelayCommand EditPairCommand { get; }
    public RelayCommand DeletePairCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public RelayCommand CheckSyncCommand { get; }

    /// <summary>
    /// UI 側からダイアログ表示を差し込むためのデリゲート。
    /// </summary>
    public Func<AppSettings, SyncPair?, SyncPair?>? ShowPairEditorDialog { get; set; }
    public Func<AppSettings, bool>? ShowSettingsDialog { get; set; }
    public Func<SyncPairItemViewModel, bool>? ConfirmDeleteDialog { get; set; }
    public Action<int>? ShowConflictWarningDialog { get; set; }
    public Action<string, string>? ShowErrorDialog { get; set; }

    public MainViewModel(ConfigService? configService = null, SnapshotService? snapshotService = null)
    {
        _configService = configService ?? new ConfigService();
        _snapshotService = snapshotService ?? new SnapshotService();
        _config = _configService.Load();

        AddPairCommand = new RelayCommand(AddPair);
        EditPairCommand = new RelayCommand(EditSelectedPair, () => SelectedPair is not null);
        DeletePairCommand = new RelayCommand(DeleteSelectedPair, () => SelectedPair is not null);
        OpenSettingsCommand = new RelayCommand(OpenSettings);
        CheckSyncCommand = new RelayCommand(() => _ = CheckSyncAsync(), () => SelectedPair is not null && !IsScanning);

        foreach (var pair in _config.SyncPairs)
        {
            SyncPairs.Add(new SyncPairItemViewModel(pair, () => _config.Settings));
        }

        SelectedPair = SyncPairs.FirstOrDefault();
    }

    private void ClearScanPreview()
    {
        SyncItems.Clear();
        HasScanned = false;
        SummaryText = "「同期対象を確認」をクリックすると、変更のあるファイルが一覧表示されます。";
        OnPropertyChanged(nameof(ConflictCount));
        OnPropertyChanged(nameof(HasConflicts));
    }

    private async Task CheckSyncAsync()
    {
        if (SelectedPair is null || IsScanning)
        {
            return;
        }

        var pairVm = SelectedPair;
        var pair = pairVm.Model;
        var name1 = pairVm.Folder1DisplayName;
        var name2 = pairVm.Folder2DisplayName;

        IsScanning = true;
        SyncItems.Clear();
        HasScanned = false;
        SummaryText = "フォルダをスキャンしています...";
        StatusMessage = $"「{pairVm.PairTitle}」の同期対象を確認中...";

        try
        {
            var result = await Task.Run(() =>
            {
                var res1 = PathResolutionService.ResolveFolderPath(pair.Folder1, name1);
                if (!res1.Success)
                {
                    return (Error: res1.ErrorMessage, Plan: (List<SyncPlanItem>?)null, Resolved1: (string?)null, Resolved2: (string?)null);
                }

                var res2 = PathResolutionService.ResolveFolderPath(pair.Folder2, name2);
                if (!res2.Success)
                {
                    return (Error: res2.ErrorMessage, Plan: (List<SyncPlanItem>?)null, Resolved1: (string?)null, Resolved2: (string?)null);
                }

                var files1 = FolderScanner.Scan(res1.ResolvedPath!);
                var files2 = FolderScanner.Scan(res2.ResolvedPath!);
                var snapshot = _snapshotService.Load(pair.Id);
                var plan = SyncPlanner.BuildPlan(files1, files2, snapshot);

                return (Error: (string?)null, Plan: plan, Resolved1: res1.ResolvedPath, Resolved2: res2.ResolvedPath);
            });

            if (result.Error is not null)
            {
                SummaryText = result.Error;
                StatusMessage = "フォルダの確認に失敗しました。";
                ShowErrorDialog?.Invoke("同期対象の確認エラー", result.Error);
                return;
            }

            foreach (var item in result.Plan!)
            {
                SyncItems.Add(new SyncPlanItemViewModel(item, name1, name2));
            }

            HasScanned = true;
            UpdateSummary();

            if (HasConflicts)
            {
                StatusMessage = $"スキャン完了: {SyncItems.Count} 件の変更（うち競合 {ConflictCount} 件）";
                ShowConflictWarningDialog?.Invoke(ConflictCount);
            }
            else if (SyncItems.Count == 0)
            {
                StatusMessage = "スキャン完了: 変更はありません。";
            }
            else
            {
                StatusMessage = $"スキャン完了: {SyncItems.Count} 件の変更があります。";
            }
        }
        catch (Exception ex)
        {
            SummaryText = $"スキャン中にエラーが発生しました: {ex.Message}";
            StatusMessage = "スキャン中にエラーが発生しました。";
            ShowErrorDialog?.Invoke("スキャンエラー", ex.Message);
        }
        finally
        {
            IsScanning = false;
        }
    }

    private void UpdateSummary()
    {
        OnPropertyChanged(nameof(ConflictCount));
        OnPropertyChanged(nameof(HasConflicts));

        if (SyncItems.Count == 0)
        {
            SummaryText = "変更のあるファイルはありません（両フォルダは同期されています）。";
        }
        else if (HasConflicts)
        {
            SummaryText = $"変更対象: {SyncItems.Count} 件（うち競合: {ConflictCount} 件） — 競合を解決するまで同期を実行できません。";
        }
        else
        {
            SummaryText = $"変更対象: {SyncItems.Count} 件（競合なし）";
        }
    }

    private void AddPair()
    {
        var created = ShowPairEditorDialog?.Invoke(_config.Settings, null);
        if (created is null)
        {
            return;
        }

        _config.SyncPairs.Add(created);
        _configService.Save(_config);

        var vm = new SyncPairItemViewModel(created, () => _config.Settings);
        SyncPairs.Add(vm);
        SelectedPair = vm;
        StatusMessage = $"同期ペア「{vm.PairTitle}」を追加しました。";
    }

    private void EditSelectedPair()
    {
        if (SelectedPair is null)
        {
            return;
        }

        var updated = ShowPairEditorDialog?.Invoke(_config.Settings, SelectedPair.Model);
        if (updated is null)
        {
            return;
        }

        _configService.Save(_config);
        SelectedPair.RefreshDisplay();
        ClearScanPreview();
        StatusMessage = $"同期ペア「{SelectedPair.PairTitle}」を更新しました。";
    }

    private void DeleteSelectedPair()
    {
        if (SelectedPair is null)
        {
            return;
        }

        var target = SelectedPair;
        var confirmed = ConfirmDeleteDialog?.Invoke(target) ?? true;
        if (!confirmed)
        {
            return;
        }

        _config.SyncPairs.Remove(target.Model);
        _configService.Save(_config);

        SyncPairs.Remove(target);
        SelectedPair = SyncPairs.FirstOrDefault();
        StatusMessage = $"同期ペア「{target.PairTitle}」を削除しました。";
    }

    private void OpenSettings()
    {
        var saved = ShowSettingsDialog?.Invoke(_config.Settings) ?? false;
        if (!saved)
        {
            return;
        }

        _configService.Save(_config);
        OnPropertyChanged(nameof(ShowVolumeSerialNumber));
        foreach (var item in SyncPairs)
        {
            item.RefreshDisplay();
        }

        StatusMessage = "設定を保存しました。";
    }
}
