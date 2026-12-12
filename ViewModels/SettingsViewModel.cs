using SyncCase.Infrastructure;
using SyncCase.Models;

namespace SyncCase.ViewModels;

/// <summary>
/// 設定画面用 ViewModel。
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    private bool _showVolumeSerialNumber;

    public bool ShowVolumeSerialNumber
    {
        get => _showVolumeSerialNumber;
        set => SetProperty(ref _showVolumeSerialNumber, value);
    }

    public RelayCommand SaveCommand { get; }

    public event Action<bool>? RequestClose;

    public SettingsViewModel(AppSettings currentSettings)
    {
        _showVolumeSerialNumber = currentSettings.ShowVolumeSerialNumber;
        SaveCommand = new RelayCommand(() => RequestClose?.Invoke(true));
    }

    public void ApplyTo(AppSettings target)
    {
        target.ShowVolumeSerialNumber = ShowVolumeSerialNumber;
    }
}
