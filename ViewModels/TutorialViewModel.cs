using SyncCase.Infrastructure;
using SyncCase.Models;
using SyncCase.Services;

namespace SyncCase.ViewModels;

/// <summary>
/// 初回起動時チュートリアルウィザード用 ViewModel。
/// </summary>
public sealed class TutorialViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private int _currentStep = 1;
    private bool _isDisclaimerAgreed;
    private string _pairStatusText;
    private bool _hasPairReady;

    public int CurrentStep
    {
        get => _currentStep;
        private set
        {
            if (SetProperty(ref _currentStep, value))
            {
                OnPropertyChanged(nameof(IsStep1));
                OnPropertyChanged(nameof(IsStep2));
                OnPropertyChanged(nameof(IsStep3));
                OnPropertyChanged(nameof(Step2NextButtonText));
                PreviousStepCommand.RaiseCanExecuteChanged();
                NextStepCommand.RaiseCanExecuteChanged();
                FinishCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsStep1 => CurrentStep == 1;
    public bool IsStep2 => CurrentStep == 2;
    public bool IsStep3 => CurrentStep == 3;

    public bool HasPairReady
    {
        get => _hasPairReady;
        private set
        {
            if (SetProperty(ref _hasPairReady, value))
            {
                OnPropertyChanged(nameof(Step2NextButtonText));
            }
        }
    }

    public string PairStatusText
    {
        get => _pairStatusText;
        private set => SetProperty(ref _pairStatusText, value);
    }

    public string Step2NextButtonText => HasPairReady ? "次へ" : "スキップして次へ";

    public bool IsDisclaimerAgreed
    {
        get => _isDisclaimerAgreed;
        set
        {
            if (SetProperty(ref _isDisclaimerAgreed, value))
            {
                FinishCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public RelayCommand CreatePairCommand { get; }
    public RelayCommand PreviousStepCommand { get; }
    public RelayCommand NextStepCommand { get; }
    public RelayCommand FinishCommand { get; }

    public Func<SyncPair?>? OpenCreatePairDialog { get; set; }
    public event Action<bool>? RequestClose;

    public TutorialViewModel(AppSettings settings, int existingPairCount)
    {
        _settings = settings;
        _hasPairReady = existingPairCount > 0;
        _pairStatusText = existingPairCount > 0
            ? $"現在 {existingPairCount} 件の同期ペアが登録されています。追加で作成することも、このまま次へ進むこともできます。"
            : "まだ同期ペアが登録されていません。「最初の同期ペアを作成...」から登録するか、スキップして後から作成できます。";

        CreatePairCommand = new RelayCommand(ExecuteCreatePair);
        PreviousStepCommand = new RelayCommand(() => CurrentStep = Math.Max(1, CurrentStep - 1), () => CurrentStep > 1);
        NextStepCommand = new RelayCommand(() => CurrentStep = Math.Min(3, CurrentStep + 1), () => CurrentStep < 3);
        FinishCommand = new RelayCommand(() => RequestClose?.Invoke(true), () => CurrentStep == 3 && IsDisclaimerAgreed);
    }

    private void ExecuteCreatePair()
    {
        var created = OpenCreatePairDialog?.Invoke();
        if (created is null)
        {
            return;
        }

        var name1 = FolderDisplayHelper.ResolveDisplayName(created.Folder1, 1);
        var name2 = FolderDisplayHelper.ResolveDisplayName(created.Folder2, 2);
        HasPairReady = true;
        PairStatusText = $"同期ペア「{name1} ⇄ {name2}」を作成しました！";
    }
}
