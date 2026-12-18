using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using SyncCase.Models;
using SyncCase.Services;
using SyncCase.ViewModels;
using SyncCase.Views;

namespace SyncCase;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _startupTutorialChecked;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel
        {
            ShowPairEditorDialog = ShowPairEditor,
            ShowSettingsDialog = ShowSettings,
            ConfirmDeleteDialog = ConfirmDelete,
            ConfirmRescanDialog = ConfirmRescan,
            ShowConflictWarningDialog = ShowConflictWarning,
            ShowErrorDialog = ShowError,
            ShowInfoDialog = ShowInfo,
            ShowTutorialDialog = ShowTutorial
        };

        DataContext = _viewModel;
        ContentRendered += MainWindow_ContentRendered;
    }

    private void MainWindow_ContentRendered(object? sender, EventArgs e)
    {
        if (_startupTutorialChecked)
        {
            return;
        }

        _startupTutorialChecked = true;
        _viewModel.ShowTutorialIfNeeded();
    }

    private Window GetActiveOwner() =>
        Application.Current.Windows.OfType<Window>().LastOrDefault(w => w.IsVisible && w.IsActive) ?? this;

    private SyncPair? ShowPairEditor(AppSettings settings, SyncPair? existingPair)
    {
        var editorVm = new PairEditorViewModel(settings, existingPair);
        var window = new PairEditorWindow(editorVm) { Owner = GetActiveOwner() };
        if (window.ShowDialog() == true)
        {
            return editorVm.BuildResult(existingPair);
        }

        return null;
    }

    private bool ShowSettings(AppSettings currentSettings)
    {
        var settingsVm = new SettingsViewModel(currentSettings);
        var window = new SettingsWindow(settingsVm, () => _viewModel.ShowTutorial()) { Owner = this };
        if (window.ShowDialog() == true)
        {
            settingsVm.ApplyTo(currentSettings);
            return true;
        }

        return false;
    }

    private bool ShowTutorial(AppSettings settings, int existingPairCount, Func<SyncPair?> createPairCallback)
    {
        var tutorialVm = new TutorialViewModel(settings, existingPairCount)
        {
            OpenCreatePairDialog = createPairCallback
        };
        var window = new TutorialWindow(tutorialVm) { Owner = GetActiveOwner() };
        return window.ShowDialog() == true;
    }

    private bool ConfirmDelete(SyncPairItemViewModel pair)
    {
        return ModernMessageWindow.ShowConfirm(
            this,
            "同期ペアの削除",
            $"同期ペア「{pair.PairTitle}」を削除しますか？\n（フォルダ内のファイル自体は削除されません）",
            confirmButtonText: "削除する",
            cancelButtonText: "キャンセル",
            isDanger: true);
    }

    private bool ConfirmRescan()
    {
        return ModernMessageWindow.ShowConfirm(
            this,
            "同期対象の再確認",
            "現在の同期リストはクリアされ、リスト上で行った操作の変更もリセットされます。\n再度同期対象を確認してもよろしいですか？",
            confirmButtonText: "再確認する",
            cancelButtonText: "キャンセル",
            isDanger: false);
    }

    private void ShowConflictWarning(int conflictCount)
    {
        ModernMessageWindow.ShowWarning(
            this,
            "ファイルの競合が検出されました",
            $"両方のフォルダで編集内容が競合しているファイルが {conflictCount} 件あります。\n" +
            "競合するファイルがある状態では同期を実行できません。\n\n" +
            "一覧の該当行を右クリックして、「操作を変更」からどちらを保持するか（またはスキップするか）を選択してください。");
    }

    private void ShowError(string title, string message)
    {
        ModernMessageWindow.ShowError(this, title, message);
    }

    private void ShowInfo(string title, string message)
    {
        ModernMessageWindow.ShowInfo(this, title, message);
    }

    private void SyncPlanGrid_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var hit = e.OriginalSource as DependencyObject;
        while (hit is not null && hit is not DataGridRow)
        {
            hit = VisualTreeHelper.GetParent(hit);
        }

        if (hit is DataGridRow row)
        {
            row.IsSelected = true;
            row.Focus();
        }
    }

    private void SyncPlanGrid_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (SyncPlanGrid.SelectedItem is not SyncPlanItemViewModel item || SyncPlanGrid.ContextMenu is null)
        {
            e.Handled = true;
            return;
        }

        var menu = SyncPlanGrid.ContextMenu;
        menu.Items.Clear();

        // 1. ファイルを開く
        menu.Items.Add(CreateOpenFileMenuItem(item.Folder1DisplayName, item.Folder1FilePath));
        menu.Items.Add(CreateOpenFileMenuItem(item.Folder2DisplayName, item.Folder2FilePath));

        menu.Items.Add(new Separator());

        // 2. ファイルの場所を開く
        menu.Items.Add(CreateOpenLocationMenuItem(
            item.Folder1DisplayName, item.Folder1FilePath, item.Folder1RootPath, item.Model.RelativePath));
        menu.Items.Add(CreateOpenLocationMenuItem(
            item.Folder2DisplayName, item.Folder2FilePath, item.Folder2RootPath, item.Model.RelativePath));

        menu.Items.Add(new Separator());

        // 3. 操作を変更
        var changeActionMenu = new MenuItem { Header = "操作を変更" };
        foreach (var choice in item.GetAvailableChoices())
        {
            var menuItem = new MenuItem
            {
                Header = choice.Label,
                IsCheckable = true,
                IsChecked = choice.Action == item.Model.Action
            };
            menuItem.Click += (_, _) => _viewModel.ChangeItemAction(item, choice.Action);
            changeActionMenu.Items.Add(menuItem);
        }
        menu.Items.Add(changeActionMenu);
    }

    private MenuItem CreateOpenFileMenuItem(string folderName, string? filePath)
    {
        var exists = !string.IsNullOrEmpty(filePath) && File.Exists(filePath);
        var menuItem = new MenuItem
        {
            Header = $"「{folderName}」のファイルを開く",
            IsEnabled = exists
        };

        if (exists)
        {
            menuItem.Click += (_, _) => OpenFileWithDefaultApp(filePath!);
        }

        return menuItem;
    }

    private MenuItem CreateOpenLocationMenuItem(
        string folderName,
        string? filePath,
        string rootPath,
        string relativePath)
    {
        var menuItem = new MenuItem
        {
            Header = $"エクスプローラーで「{folderName}」を開く"
        };
        menuItem.Click += (_, _) => OpenLocationInExplorer(filePath, rootPath, relativePath);
        return menuItem;
    }

    private void OpenFileWithDefaultApp(string filePath)
    {
        try
        {
            Process.Start(new ProcessStartInfo(filePath)
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            ShowError("ファイルを開けません", FriendlyErrorHelper.ToJapaneseMessage(ex));
        }
    }

    private void OpenLocationInExplorer(string? filePath, string rootPath, string relativePath)
    {
        try
        {
            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{filePath}\"")
                {
                    UseShellExecute = true
                });
                return;
            }

            var targetDir = ResolveExistingDirectory(rootPath, relativePath);
            if (targetDir is not null)
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{targetDir}\"")
                {
                    UseShellExecute = true
                });
                return;
            }

            ShowError("フォルダを開けません", "対象のフォルダが見つかりませんでした。");
        }
        catch (Exception ex)
        {
            ShowError("エクスプローラーを起動できません", FriendlyErrorHelper.ToJapaneseMessage(ex));
        }
    }

    private static string? ResolveExistingDirectory(string rootPath, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            return null;
        }

        var candidate = Path.GetDirectoryName(Path.Combine(rootPath, relativePath));
        while (!string.IsNullOrEmpty(candidate))
        {
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            if (string.Equals(
                    Path.TrimEndingDirectorySeparator(candidate),
                    Path.TrimEndingDirectorySeparator(rootPath),
                    StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            candidate = Path.GetDirectoryName(candidate);
        }

        return Directory.Exists(rootPath) ? rootPath : null;
    }

    private void SyncPlanGrid_Sorting(object sender, DataGridSortingEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Column.SortMemberPath))
        {
            return;
        }

        e.Handled = true;

        var nextDirection = e.Column.SortDirection == ListSortDirection.Descending
            ? ListSortDirection.Ascending
            : ListSortDirection.Descending;

        foreach (var column in SyncPlanGrid.Columns)
        {
            column.SortDirection = null;
        }

        e.Column.SortDirection = nextDirection;

        var view = CollectionViewSource.GetDefaultView(SyncPlanGrid.ItemsSource);
        if (view is null)
        {
            return;
        }

        view.SortDescriptions.Clear();
        view.SortDescriptions.Add(new SortDescription(e.Column.SortMemberPath, nextDirection));
    }
}
