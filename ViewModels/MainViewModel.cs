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
    private readonly SyncExecutor _syncExecutor;
    private AppConfig _config;
    private SyncPairItemViewModel? _selectedPair;
    private string _statusMessage = "同期ペアを選択するか、「新しい同期ペアを追加」から作成してください。";
    private bool _isScanning;
    private bool _isSyncing;
    private bool _hasScanned;
    private string _summaryText = "「同期対象を確認」をクリックすると、変更のあるファイルが一覧表示されます。";
    private string? _resolvedFolder1Path;
    private string? _resolvedFolder2Path;
    private int _syncProgressValue;
    private int _syncProgressMax = 1;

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
                ExecuteSyncCommand?.RaiseCanExecuteChanged();
                ClearScanPreview();
                OnPropertyChanged(nameof(HasSelectedPair));
                OnPropertyChanged(nameof(ShowVolumeSerialNumber));
                NotifyEmptyGuideChanged();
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
                ExecuteSyncCommand?.RaiseCanExecuteChanged();
                NotifyEmptyGuideChanged();
            }
        }
    }

    public bool IsSyncing
    {
        get => _isSyncing;
        private set
        {
            if (SetProperty(ref _isSyncing, value))
            {
                CheckSyncCommand?.RaiseCanExecuteChanged();
                ExecuteSyncCommand?.RaiseCanExecuteChanged();
            }
        }
    }

    public int SyncProgressValue
    {
        get => _syncProgressValue;
        private set => SetProperty(ref _syncProgressValue, value);
    }

    public int SyncProgressMax
    {
        get => _syncProgressMax;
        private set => SetProperty(ref _syncProgressMax, value);
    }

    public bool HasScanned
    {
        get => _hasScanned;
        private set
        {
            if (SetProperty(ref _hasScanned, value))
            {
                ExecuteSyncCommand?.RaiseCanExecuteChanged();
                NotifyEmptyGuideChanged();
            }
        }
    }

    public bool HasNoSyncItems => SyncItems.Count == 0;

    public string EmptyGuideTitle
    {
        get
        {
            if (!HasSelectedPair)
            {
                return "同期ペアが選択されていません";
            }

            if (IsScanning)
            {
                return "フォルダをスキャンしています...";
            }

            if (HasScanned && SyncItems.Count == 0)
            {
                return "変更のあるファイルはありません";
            }

            return "変更対象はまだ確認されていません";
        }
    }

    public string EmptyGuideSubtitle
    {
        get
        {
            if (!HasSelectedPair)
            {
                return "上部のドロップダウンから同期ペアを選択するか、「＋ 新しい同期ペアを追加」からペアを作成してください。";
            }

            if (IsScanning)
            {
                return "2 つのフォルダを比較して差分を検出しています。しばらくお待ちください。";
            }

            if (HasScanned && SyncItems.Count == 0)
            {
                return "両方のフォルダはすでに最新の状態で同期されています。";
            }

            return "上の「同期対象を確認」をクリックすると、変更のあるファイルだけがここに一覧表示されます。";
        }
    }

    private void NotifyEmptyGuideChanged()
    {
        OnPropertyChanged(nameof(HasNoSyncItems));
        OnPropertyChanged(nameof(EmptyGuideTitle));
        OnPropertyChanged(nameof(EmptyGuideSubtitle));
    }

    public int ConflictCount => SyncItems.Count(i => i.IsConflict);

    public bool HasConflicts => ConflictCount > 0;

    public int ExecutableCount => SyncItems.Count(i => i.Model.Action != SyncActionType.Skip);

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
    public RelayCommand ExecuteSyncCommand { get; }

    /// <summary>
    /// UI 側からダイアログ表示を差し込むためのデリゲート。
    /// </summary>
    public Func<AppSettings, SyncPair?, SyncPair?>? ShowPairEditorDialog { get; set; }
    public Func<AppSettings, bool>? ShowSettingsDialog { get; set; }
    public Func<SyncPairItemViewModel, bool>? ConfirmDeleteDialog { get; set; }
    public Func<bool>? ConfirmRescanDialog { get; set; }
    public Action<int>? ShowConflictWarningDialog { get; set; }
    public Action<string, string>? ShowErrorDialog { get; set; }
    public Action<string, string>? ShowInfoDialog { get; set; }
    public Func<AppSettings, int, Func<SyncPair?>, bool>? ShowTutorialDialog { get; set; }

    public MainViewModel(
        ConfigService? configService = null,
        SnapshotService? snapshotService = null,
        SyncExecutor? syncExecutor = null)
    {
        _configService = configService ?? new ConfigService();
        _snapshotService = snapshotService ?? new SnapshotService();
        _syncExecutor = syncExecutor ?? new SyncExecutor();
        _config = _configService.Load();

        AddPairCommand = new RelayCommand(AddPair);
        EditPairCommand = new RelayCommand(EditSelectedPair, () => SelectedPair is not null);
        DeletePairCommand = new RelayCommand(DeleteSelectedPair, () => SelectedPair is not null);
        OpenSettingsCommand = new RelayCommand(OpenSettings);
        CheckSyncCommand = new RelayCommand(() => _ = CheckSyncAsync(), () => SelectedPair is not null && !IsScanning && !IsSyncing);
        ExecuteSyncCommand = new RelayCommand(() => _ = ExecuteSyncAsync(), CanExecuteSync);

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
        _resolvedFolder1Path = null;
        _resolvedFolder2Path = null;
        SyncProgressValue = 0;
        SyncProgressMax = 1;
        SummaryText = "「同期対象を確認」をクリックすると、変更のあるファイルが一覧表示されます。";
        OnPropertyChanged(nameof(ConflictCount));
        OnPropertyChanged(nameof(HasConflicts));
        OnPropertyChanged(nameof(ExecutableCount));
        ExecuteSyncCommand?.RaiseCanExecuteChanged();
        NotifyEmptyGuideChanged();
    }

    private bool CanExecuteSync()
    {
        return HasScanned &&
               !IsScanning &&
               !IsSyncing &&
               !HasConflicts &&
               ExecutableCount > 0 &&
               !string.IsNullOrEmpty(_resolvedFolder1Path) &&
               !string.IsNullOrEmpty(_resolvedFolder2Path);
    }

    public void ChangeItemAction(SyncPlanItemViewModel item, SyncActionType action)
    {
        item.SetAction(action);
        UpdateSummary();
    }

    private async Task CheckSyncAsync()
    {
        if (SelectedPair is null || IsScanning)
        {
            return;
        }

        if (SyncItems.Count > 0 && ConfirmRescanDialog?.Invoke() == false)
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

                var excludedPatterns = _config.Settings.ExcludedPatterns.ToList();
                var syncEmptyFolders = _config.Settings.SyncEmptyFolders;
                var existingDirs1 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var existingDirs2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                var files1 = FolderScanner.Scan(res1.ResolvedPath!, excludedPatterns, syncEmptyFolders, existingDirs1);
                var files2 = FolderScanner.Scan(res2.ResolvedPath!, excludedPatterns, syncEmptyFolders, existingDirs2);
                var snapshot = _snapshotService.Load(pair.Id);
                var plan = SyncPlanner.BuildPlan(files1, files2, snapshot, existingDirs1, existingDirs2);

                return (Error: (string?)null, Plan: plan, Resolved1: res1.ResolvedPath, Resolved2: res2.ResolvedPath);
            });

            if (result.Error is not null)
            {
                SummaryText = result.Error;
                StatusMessage = "フォルダの確認に失敗しました。";
                ShowErrorDialog?.Invoke("同期対象の確認エラー", result.Error);
                return;
            }

            _resolvedFolder1Path = result.Resolved1;
            _resolvedFolder2Path = result.Resolved2;

            foreach (var item in result.Plan!)
            {
                SyncItems.Add(new SyncPlanItemViewModel(
                    item,
                    name1,
                    name2,
                    result.Resolved1 ?? string.Empty,
                    result.Resolved2 ?? string.Empty));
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
            var friendlyMessage = FriendlyErrorHelper.ToJapaneseMessage(ex);
            SummaryText = $"スキャン中にエラーが発生しました: {friendlyMessage}";
            StatusMessage = "スキャン中にエラーが発生しました。";
            ShowErrorDialog?.Invoke("スキャンエラー", friendlyMessage);
        }
        finally
        {
            IsScanning = false;
        }
    }

    private async Task ExecuteSyncAsync()
    {
        if (!CanExecuteSync() || SelectedPair is null)
        {
            return;
        }

        var pairVm = SelectedPair;
        var pair = pairVm.Model;
        var folder1Root = _resolvedFolder1Path!;
        var folder2Root = _resolvedFolder2Path!;
        var plan = SyncItems.Select(i => i.Model).ToList();

        IsSyncing = true;
        SyncProgressValue = 0;
        SyncProgressMax = Math.Max(1, ExecutableCount);
        StatusMessage = $"「{pairVm.PairTitle}」を同期しています...";

        var progress = new Progress<SyncProgress>(p =>
        {
            SyncProgressMax = Math.Max(1, p.Total);
            SyncProgressValue = p.Completed;
            StatusMessage = $"同期中 ({p.Completed}/{p.Total}): {p.CurrentRelativePath}";
        });

        var excludedPatterns = _config.Settings.ExcludedPatterns.ToList();
        var syncEmptyFolders = _config.Settings.SyncEmptyFolders;

        try
        {
            var result = await Task.Run(() =>
                _syncExecutor.Execute(
                    pair.Id,
                    folder1Root,
                    folder2Root,
                    plan,
                    progress,
                    excludedPatterns,
                    syncEmptyFolders));

            _snapshotService.Save(result.NextSnapshot);
            pair.LastSyncedAt = DateTimeOffset.Now;
            _configService.Save(_config);
            pairVm.RefreshDisplay();

            var skippedCount = plan.Count(i => i.Action == SyncActionType.Skip);
            ClearScanPreview();

            if (result.Errors.Count > 0)
            {
                StatusMessage = $"同期完了（一部エラーあり: 成功 {result.SucceededCount} 件 / エラー {result.Errors.Count} 件）";
                SummaryText = $"同期完了: 成功 {result.SucceededCount} 件、エラー {result.Errors.Count} 件";
                var errorDetail = string.Join(Environment.NewLine, result.Errors.Take(10));
                if (result.Errors.Count > 10)
                {
                    errorDetail += $"{Environment.NewLine}...他 {result.Errors.Count - 10} 件";
                }
                ShowErrorDialog?.Invoke("同期中に一部のファイルでエラーが発生しました", errorDetail);
            }
            else
            {
                StatusMessage = $"同期完了: {result.SucceededCount} 件のファイルを同期しました。";
                SummaryText = skippedCount > 0
                    ? $"同期が完了しました（同期: {result.SucceededCount} 件、スキップ: {skippedCount} 件）。"
                    : $"同期が完了しました（{result.SucceededCount} 件）。";
                if (_config.Settings.ShowSyncCompletedDialog)
                {
                    ShowInfoDialog?.Invoke(
                        "同期完了",
                        skippedCount > 0
                            ? $"{result.SucceededCount} 件のファイルを同期しました（{skippedCount} 件はスキップされました）。"
                            : $"{result.SucceededCount} 件のファイルを同期しました。");
                }
            }
        }
        catch (Exception ex)
        {
            StatusMessage = "同期処理に失敗しました。";
            ShowErrorDialog?.Invoke("同期エラー", FriendlyErrorHelper.ToJapaneseMessage(ex));
        }
        finally
        {
            IsSyncing = false;
        }
    }

    private void UpdateSummary()
    {
        OnPropertyChanged(nameof(ConflictCount));
        OnPropertyChanged(nameof(HasConflicts));
        OnPropertyChanged(nameof(ExecutableCount));
        ExecuteSyncCommand?.RaiseCanExecuteChanged();
        NotifyEmptyGuideChanged();

        if (SyncItems.Count == 0)
        {
            SummaryText = "変更のあるファイルはありません（両フォルダは同期されています）。";
        }
        else if (HasConflicts)
        {
            SummaryText = $"変更対象: {SyncItems.Count} 件（うち競合: {ConflictCount} 件） 競合行を右クリックして操作を選択するまで同期を実行できません。";
        }
        else if (ExecutableCount == 0)
        {
            SummaryText = $"変更対象: {SyncItems.Count} 件（すべてスキップ指定のため実行対象なし）";
        }
        else
        {
            var skipCount = SyncItems.Count - ExecutableCount;
            SummaryText = skipCount > 0
                ? $"変更対象: {SyncItems.Count} 件（同期: {ExecutableCount} 件、スキップ: {skipCount} 件）"
                : $"変更対象: {SyncItems.Count} 件（競合なし）";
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

    public void ShowTutorialIfNeeded()
    {
        if (!_config.Settings.HasCompletedTutorial)
        {
            ShowTutorial();
        }
    }

    public void ShowTutorial()
    {
        if (ShowTutorialDialog is null)
        {
            return;
        }

        var completed = ShowTutorialDialog(_config.Settings, SyncPairs.Count, () =>
        {
            var created = ShowPairEditorDialog?.Invoke(_config.Settings, null);
            if (created is null)
            {
                return null;
            }

            _config.SyncPairs.Add(created);
            _configService.Save(_config);

            var vm = new SyncPairItemViewModel(created, () => _config.Settings);
            SyncPairs.Add(vm);
            SelectedPair = vm;
            StatusMessage = $"同期ペア「{vm.PairTitle}」を追加しました。";
            return created;
        });

        if (completed && !_config.Settings.HasCompletedTutorial)
        {
            _config.Settings.HasCompletedTutorial = true;
            _configService.Save(_config);
            StatusMessage = "チュートリアルを完了しました。";
        }
    }
}
