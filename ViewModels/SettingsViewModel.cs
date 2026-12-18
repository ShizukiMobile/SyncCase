using System.Reflection;
using SyncCase.Infrastructure;
using SyncCase.Models;
using SyncCase.Services;

namespace SyncCase.ViewModels;

/// <summary>
/// 設定画面用 ViewModel。
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly bool _initialShowVolumeSerialNumber;
    private readonly bool _initialSyncEmptyFolders;
    private readonly bool _initialShowSyncCompletedDialog;
    private readonly List<string> _initialExcludedPatterns;

    private bool _showVolumeSerialNumber;
    private bool _syncEmptyFolders;
    private bool _showSyncCompletedDialog;
    private string _excludedPatternsText;

    public bool ShowVolumeSerialNumber
    {
        get => _showVolumeSerialNumber;
        set => SetProperty(ref _showVolumeSerialNumber, value);
    }

    public bool SyncEmptyFolders
    {
        get => _syncEmptyFolders;
        set => SetProperty(ref _syncEmptyFolders, value);
    }

    public bool ShowSyncCompletedDialog
    {
        get => _showSyncCompletedDialog;
        set => SetProperty(ref _showSyncCompletedDialog, value);
    }

    public string ExcludedPatternsText
    {
        get => _excludedPatternsText;
        set => SetProperty(ref _excludedPatternsText, value);
    }

    public string AppVersionText { get; }

    public string ConfigFilePath { get; }

    public bool HasUnsavedChanges =>
        ShowVolumeSerialNumber != _initialShowVolumeSerialNumber ||
        SyncEmptyFolders != _initialSyncEmptyFolders ||
        ShowSyncCompletedDialog != _initialShowSyncCompletedDialog ||
        !ParseExcludedPatterns(ExcludedPatternsText).SequenceEqual(_initialExcludedPatterns, StringComparer.OrdinalIgnoreCase);

    public RelayCommand ResetExcludedPatternsCommand { get; }
    public RelayCommand SaveCommand { get; }

    public event Action<bool>? RequestClose;

    public SettingsViewModel(AppSettings currentSettings, string? configFilePath = null)
    {
        _initialShowVolumeSerialNumber = currentSettings.ShowVolumeSerialNumber;
        _initialSyncEmptyFolders = currentSettings.SyncEmptyFolders;
        _initialShowSyncCompletedDialog = currentSettings.ShowSyncCompletedDialog;
        _initialExcludedPatterns = NormalizePatterns(currentSettings.ExcludedPatterns);

        _showVolumeSerialNumber = _initialShowVolumeSerialNumber;
        _syncEmptyFolders = _initialSyncEmptyFolders;
        _showSyncCompletedDialog = _initialShowSyncCompletedDialog;
        _excludedPatternsText = string.Join(Environment.NewLine, currentSettings.ExcludedPatterns);

        AppVersionText = ResolveAppVersionText();
        ConfigFilePath = string.IsNullOrWhiteSpace(configFilePath)
            ? new ConfigService().ConfigFilePath
            : configFilePath;

        ResetExcludedPatternsCommand = new RelayCommand(() =>
        {
            ExcludedPatternsText = string.Join(Environment.NewLine, AppSettings.DefaultExcludedPatterns);
        });

        SaveCommand = new RelayCommand(() => RequestClose?.Invoke(true));
    }

    public void ApplyTo(AppSettings target)
    {
        target.ShowVolumeSerialNumber = ShowVolumeSerialNumber;
        target.SyncEmptyFolders = SyncEmptyFolders;
        target.ShowSyncCompletedDialog = ShowSyncCompletedDialog;
        target.ExcludedPatterns = ParseExcludedPatterns(ExcludedPatternsText);
    }

    private static List<string> ParseExcludedPatterns(string text)
    {
        return NormalizePatterns(text.Split(["\r\n", "\n", "\r"], StringSplitOptions.RemoveEmptyEntries));
    }

    private static List<string> NormalizePatterns(IEnumerable<string> patterns)
    {
        return patterns
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrEmpty(line))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string ResolveAppVersionText()
    {
        var infoVersion = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (string.IsNullOrWhiteSpace(infoVersion))
        {
            return "v0.8.0-beta1";
        }

        var plusIndex = infoVersion.IndexOf('+');
        var clean = plusIndex >= 0 ? infoVersion[..plusIndex] : infoVersion;
        return clean.StartsWith('v') ? clean : $"v{clean}";
    }
}
