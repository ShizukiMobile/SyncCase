using System.Windows;
using SyncCase.Models;
using SyncCase.ViewModels;
using SyncCase.Views;

namespace SyncCase;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var viewModel = new MainViewModel
        {
            ShowPairEditorDialog = ShowPairEditor,
            ShowSettingsDialog = ShowSettings,
            ConfirmDeleteDialog = ConfirmDelete,
            ShowConflictWarningDialog = ShowConflictWarning,
            ShowErrorDialog = ShowError
        };

        DataContext = viewModel;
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
            "競合するファイルがある状態では同期を実行できません。\n" +
            "（Step 3 実装後は、一覧の該当行を右クリックしてどちらを優先するか選択できるようになります。）",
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
}
