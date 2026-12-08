using System.IO;
using System.Windows;
using Microsoft.Win32;
using SyncCase.ViewModels;

namespace SyncCase.Views;

public partial class PairEditorWindow : Window
{
    private readonly PairEditorViewModel _viewModel;

    public PairEditorWindow(PairEditorViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        _viewModel.RequestClose += result =>
        {
            DialogResult = result;
            Close();
        };
    }

    private void BrowseFolder1_Click(object sender, RoutedEventArgs e)
    {
        var selected = BrowseFolder("フォルダ 1 を選択", _viewModel.Folder1Path);
        if (selected is not null)
        {
            _viewModel.Folder1Path = selected;
        }
    }

    private void BrowseFolder2_Click(object sender, RoutedEventArgs e)
    {
        var selected = BrowseFolder("フォルダ 2 を選択", _viewModel.Folder2Path);
        if (selected is not null)
        {
            _viewModel.Folder2Path = selected;
        }
    }

    private static string? BrowseFolder(string title, string currentPath)
    {
        var dialog = new OpenFolderDialog
        {
            Title = title,
            Multiselect = false
        };

        if (!string.IsNullOrWhiteSpace(currentPath) && Directory.Exists(currentPath))
        {
            dialog.InitialDirectory = currentPath;
        }

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}
