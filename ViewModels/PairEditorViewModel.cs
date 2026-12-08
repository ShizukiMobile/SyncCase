using System.IO;
using SyncCase.Infrastructure;
using SyncCase.Models;
using SyncCase.Services;

namespace SyncCase.ViewModels;

/// <summary>
/// 同期ペアの追加・編集ダイアログ用 ViewModel。
/// </summary>
public sealed class PairEditorViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private string _folder1Path = string.Empty;
    private string _folder1CustomName = string.Empty;
    private string? _folder1Serial;

    private string _folder2Path = string.Empty;
    private string _folder2CustomName = string.Empty;
    private string? _folder2Serial;

    private string _errorMessage = string.Empty;
    private bool _isValid;

    public bool IsEditMode { get; }

    public string DialogTitle => IsEditMode ? "同期ペアを編集" : "新しい同期ペアを追加";

    public bool ShowVolumeSerialNumber { get; }

    public string Folder1Path
    {
        get => _folder1Path;
        set
        {
            if (SetProperty(ref _folder1Path, value))
            {
                Folder1Serial = VolumeInfoService.GetVolumeSerialNumber(value);
                OnPropertyChanged(nameof(Folder1SerialDisplay));
                Validate();
            }
        }
    }

    public string Folder1CustomName
    {
        get => _folder1CustomName;
        set => SetProperty(ref _folder1CustomName, value);
    }

    public string? Folder1Serial
    {
        get => _folder1Serial;
        private set
        {
            if (SetProperty(ref _folder1Serial, value))
            {
                OnPropertyChanged(nameof(Folder1SerialDisplay));
            }
        }
    }

    public string Folder1SerialDisplay => string.IsNullOrWhiteSpace(Folder1Path)
        ? "-"
        : (Folder1Serial ?? "取得不可（UNC等）");

    public string Folder2Path
    {
        get => _folder2Path;
        set
        {
            if (SetProperty(ref _folder2Path, value))
            {
                Folder2Serial = VolumeInfoService.GetVolumeSerialNumber(value);
                OnPropertyChanged(nameof(Folder2SerialDisplay));
                Validate();
            }
        }
    }

    public string Folder2CustomName
    {
        get => _folder2CustomName;
        set => SetProperty(ref _folder2CustomName, value);
    }

    public string? Folder2Serial
    {
        get => _folder2Serial;
        private set
        {
            if (SetProperty(ref _folder2Serial, value))
            {
                OnPropertyChanged(nameof(Folder2SerialDisplay));
            }
        }
    }

    public string Folder2SerialDisplay => string.IsNullOrWhiteSpace(Folder2Path)
        ? "-"
        : (Folder2Serial ?? "取得不可（UNC等）");

    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public RelayCommand SaveCommand { get; }

    public event Action<bool>? RequestClose;

    public PairEditorViewModel(AppSettings settings, SyncPair? existingPair = null)
    {
        _settings = settings;
        ShowVolumeSerialNumber = settings.ShowVolumeSerialNumber;
        IsEditMode = existingPair is not null;

        if (existingPair is not null)
        {
            _folder1Path = existingPair.Folder1.Path;
            _folder1CustomName = existingPair.Folder1.CustomName;
            _folder1Serial = existingPair.Folder1.VolumeSerialNumber
                             ?? VolumeInfoService.GetVolumeSerialNumber(_folder1Path);

            _folder2Path = existingPair.Folder2.Path;
            _folder2CustomName = existingPair.Folder2.CustomName;
            _folder2Serial = existingPair.Folder2.VolumeSerialNumber
                             ?? VolumeInfoService.GetVolumeSerialNumber(_folder2Path);
        }

        SaveCommand = new RelayCommand(ExecuteSave, CanSave);
        Validate();
    }

    private bool CanSave() => _isValid;

    private bool Validate()
    {
        ErrorMessage = GetValidationError();
        _isValid = string.IsNullOrEmpty(ErrorMessage);
        SaveCommand?.RaiseCanExecuteChanged();
        return _isValid;
    }

    private string GetValidationError()
    {
        if (string.IsNullOrWhiteSpace(Folder1Path) || string.IsNullOrWhiteSpace(Folder2Path))
        {
            return "2つのフォルダを両方指定してください。";
        }

        string full1;
        string full2;
        try
        {
            full1 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Folder1Path.Trim()));
            full2 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Folder2Path.Trim()));
        }
        catch
        {
            return "フォルダパスの形式が正しくありません。";
        }

        if (string.Equals(full1, full2, StringComparison.OrdinalIgnoreCase))
        {
            return "同じフォルダ同士は同期ペアに設定できません。";
        }

        if (IsSubPathOf(full1, full2) || IsSubPathOf(full2, full1))
        {
            return "親子関係にあるフォルダ同士は同期ペアに設定できません。";
        }

        return string.Empty;
    }

    private static bool IsSubPathOf(string candidateChild, string parent)
    {
        var parentWithSep = parent.EndsWith(Path.DirectorySeparatorChar)
            ? parent
            : parent + Path.DirectorySeparatorChar;
        return candidateChild.StartsWith(parentWithSep, StringComparison.OrdinalIgnoreCase);
    }

    private void ExecuteSave()
    {
        if (!Validate())
        {
            return;
        }

        RequestClose?.Invoke(true);
    }

    public SyncPair BuildResult(SyncPair? existing = null)
    {
        var pair = existing ?? new SyncPair();
        var path1 = Folder1Path.Trim();
        var path2 = Folder2Path.Trim();

        pair.Folder1 = new SyncFolderEndpoint
        {
            Path = path1,
            CustomName = FolderDisplayHelper.ResolveNameOnSave(Folder1CustomName, path1, 1, _settings),
            VolumeSerialNumber = VolumeInfoService.GetVolumeSerialNumber(path1)
        };
        pair.Folder2 = new SyncFolderEndpoint
        {
            Path = path2,
            CustomName = FolderDisplayHelper.ResolveNameOnSave(Folder2CustomName, path2, 2, _settings),
            VolumeSerialNumber = VolumeInfoService.GetVolumeSerialNumber(path2)
        };
        return pair;
    }
}
