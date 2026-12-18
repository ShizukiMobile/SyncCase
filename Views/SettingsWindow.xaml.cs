using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using SyncCase.Services;
using SyncCase.ViewModels;

namespace SyncCase.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;
    private readonly Action? _showTutorialAction;
    private bool _closingExplicitly;

    public SettingsWindow(SettingsViewModel viewModel, Action? showTutorialAction = null)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _showTutorialAction = showTutorialAction;
        DataContext = viewModel;
        Closing += SettingsWindow_Closing;

        viewModel.RequestClose += result =>
        {
            _closingExplicitly = true;
            DialogResult = result;
            Close();
        };
    }

    private void SettingsWindow_Closing(object? sender, CancelEventArgs e)
    {
        // 「保存」または「キャンセル」ボタン経由で閉じる場合は確認を出さない
        if (_closingExplicitly || DialogResult.HasValue || !_viewModel.HasUnsavedChanges)
        {
            return;
        }

        var choice = ModernMessageWindow.ShowSaveConfirm(
            this,
            "設定の変更",
            "設定が変更されています。保存して閉じますか？");

        switch (choice)
        {
            case ModernSaveConfirmResult.Save:
                _closingExplicitly = true;
                DialogResult = true;
                break;

            case ModernSaveConfirmResult.Discard:
                _closingExplicitly = true;
                DialogResult = false;
                break;

            case ModernSaveConfirmResult.Cancel:
                e.Cancel = true;
                break;
        }
    }

    private void OpenConfigLocation_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var configPath = _viewModel.ConfigFilePath;
            if (File.Exists(configPath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{configPath}\"")
                {
                    UseShellExecute = true
                });
                return;
            }

            var dir = Path.GetDirectoryName(configPath);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"")
                {
                    UseShellExecute = true
                });
                return;
            }

            ModernMessageWindow.ShowError(this, "フォルダを開けません", "設定ファイルの保存先フォルダが見つかりませんでした。");
        }
        catch (Exception ex)
        {
            ModernMessageWindow.ShowError(this, "エクスプローラーを起動できません", FriendlyErrorHelper.ToJapaneseMessage(ex));
        }
    }

    private void ShowTutorial_Click(object sender, RoutedEventArgs e)
    {
        _showTutorialAction?.Invoke();
    }
}
