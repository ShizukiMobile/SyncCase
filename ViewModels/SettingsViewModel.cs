using SyncCase.Infrastructure;
using SyncCase.Models;

namespace SyncCase.ViewModels;

/// <summary>
/// 設定画面用 ViewModel。
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    private bool _useNumberedEmptyName;
    private bool _useDirectoryNameEmptyName;
    private bool _showVolumeSerialNumber;

    public bool UseNumberedEmptyName
    {
        get => _useNumberedEmptyName;
        set
        {
            if (SetProperty(ref _useNumberedEmptyName, value) && value)
            {
                _useDirectoryNameEmptyName = false;
                OnPropertyChanged(nameof(UseDirectoryNameEmptyName));
            }
        }
    }

    public bool UseDirectoryNameEmptyName
    {
        get => _useDirectoryNameEmptyName;
        set
        {
            if (SetProperty(ref _useDirectoryNameEmptyName, value) && value)
            {
                _useNumberedEmptyName = false;
                OnPropertyChanged(nameof(UseNumberedEmptyName));
            }
        }
    }

    public bool ShowVolumeSerialNumber
    {
        get => _showVolumeSerialNumber;
        set => SetProperty(ref _showVolumeSerialNumber, value);
    }

    public RelayCommand SaveCommand { get; }

    public event Action<bool>? RequestClose;

    public SettingsViewModel(AppSettings currentSettings)
    {
        _useNumberedEmptyName = currentSettings.EmptyFolderNameMode == EmptyFolderNameMode.Numbered;
        _useDirectoryNameEmptyName = currentSettings.EmptyFolderNameMode == EmptyFolderNameMode.DirectoryName;
        _showVolumeSerialNumber = currentSettings.ShowVolumeSerialNumber;

        SaveCommand = new RelayCommand(() => RequestClose?.Invoke(true));
    }

    public void ApplyTo(AppSettings target)
    {
        target.EmptyFolderNameMode = UseDirectoryNameEmptyName
            ? EmptyFolderNameMode.DirectoryName
            : EmptyFolderNameMode.Numbered;
        target.ShowVolumeSerialNumber = ShowVolumeSerialNumber;
    }
}
