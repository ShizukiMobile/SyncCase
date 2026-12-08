using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SyncCase.Models;
using SyncCase.ViewModels;
using SyncCase.Views;

namespace SyncCase;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel
        {
            ShowPairEditorDialog = ShowPairEditor,
            ShowSettingsDialog = ShowSettings,
            ConfirmDeleteDialog = ConfirmDelete,
            ShowConflictWarningDialog = ShowConflictWarning,
            ShowErrorDialog = ShowError,
            ShowInfoDialog = ShowInfo
        };

        DataContext = _viewModel;
    }

    private SyncPair? ShowPairEditor(AppSettings settings, SyncPair? existingPair)
    {
        var editorVm = new PairEditorViewModel(settings, existingPair);
        var window = new PairEditorWindow(editorVm) { Owner = this };
        if (window.ShowDialog() == true)
        {
            return editorVm.BuildResult(existingPair);
        }

        return null;
    }

    private bool ShowSettings(AppSettings currentSettings)
    {
        var settingsVm = new SettingsViewModel(currentSettings);
        var window = new SettingsWindow(settingsVm) { Owner = this };
        if (window.ShowDialog() == true)
        {
            settingsVm.ApplyTo(currentSettings);
            return true;
        }

        return false;
    }

    private bool ConfirmDelete(SyncPairItemViewModel pair)
    {
        var result = MessageBox.Show(
            this,
            $"同期ペア「{pair.PairTitle}」を削除しますか？\n（フォルダ内のファイル自体は削除されません）",
            "同期ペアの削除",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        return result == MessageBoxResult.Yes;
    }

    private void ShowConflictWarning(int conflictCount)
    {
        MessageBox.Show(
            this,
            $"両方のフォルダで編集内容が競合しているファイルが {conflictCount} 件あります。\n" +
            "競合するファイルがある状態では同期を実行できません。\n\n" +
            "一覧の該当行を右クリックして、どちらを保持するか（またはスキップするか）を選択してください。",
            "ファイルの競合が検出されました",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    private void ShowError(string title, string message)
    {
        MessageBox.Show(
            this,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    private void ShowInfo(string title, string message)
    {
        MessageBox.Show(
            this,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Information);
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

        foreach (var choice in item.GetAvailableChoices())
        {
            var menuItem = new MenuItem
            {
                Header = choice.Label,
                IsCheckable = true,
                IsChecked = choice.Action == item.Model.Action
            };
            menuItem.Click += (_, _) => _viewModel.ChangeItemAction(item, choice.Action);
            menu.Items.Add(menuItem);
        }
    }
}
