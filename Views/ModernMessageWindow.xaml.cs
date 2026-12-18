using System.Media;
using System.Windows;
using System.Windows.Media;

namespace SyncCase.Views;

public enum ModernDialogKind
{
    Info,
    Warning,
    Error,
    Confirm
}

public enum ModernSaveConfirmResult
{
    Cancel,
    Save,
    Discard
}

public partial class ModernMessageWindow : Window
{
    private bool _discardClicked;

    private ModernMessageWindow(
        string title,
        string message,
        ModernDialogKind kind,
        string confirmButtonText,
        string cancelButtonText,
        bool showCancelButton,
        bool isDanger,
        string? discardButtonText = null)
    {
        InitializeComponent();

        DataContext = new ModernMessageData(
            title,
            title,
            message,
            confirmButtonText,
            cancelButtonText,
            showCancelButton,
            discardButtonText ?? string.Empty,
            !string.IsNullOrEmpty(discardButtonText),
            GetIconBackground(kind, isDanger),
            GetIconForeground(kind, isDanger),
            GetIconGeometry(kind));

        var styleKey = isDanger ? "DangerButtonStyle" : "PrimaryButtonStyle";
        if (Application.Current.TryFindResource(styleKey) is Style buttonStyle)
        {
            ConfirmButton.Style = buttonStyle;
        }

        Loaded += (_, _) => PlaySystemSound(kind, isDanger);
    }

    private static void PlaySystemSound(ModernDialogKind kind, bool isDanger)
    {
        switch (kind)
        {
            case ModernDialogKind.Info:
                SystemSounds.Asterisk.Play();
                break;
            case ModernDialogKind.Warning:
                SystemSounds.Exclamation.Play();
                break;
            case ModernDialogKind.Error:
                SystemSounds.Hand.Play();
                break;
            case ModernDialogKind.Confirm:
                if (isDanger)
                {
                    SystemSounds.Exclamation.Play();
                }
                else
                {
                    SystemSounds.Question.Play();
                }
                break;
        }
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void DiscardButton_Click(object sender, RoutedEventArgs e)
    {
        _discardClicked = true;
        DialogResult = false;
        Close();
    }

    public static void ShowInfo(Window owner, string title, string message)
    {
        var window = new ModernMessageWindow(
            title,
            message,
            ModernDialogKind.Info,
            "OK",
            string.Empty,
            showCancelButton: false,
            isDanger: false)
        {
            Owner = owner
        };
        window.ShowDialog();
    }

    public static void ShowWarning(Window owner, string title, string message)
    {
        var window = new ModernMessageWindow(
            title,
            message,
            ModernDialogKind.Warning,
            "OK",
            string.Empty,
            showCancelButton: false,
            isDanger: false)
        {
            Owner = owner
        };
        window.ShowDialog();
    }

    public static void ShowError(Window owner, string title, string message)
    {
        var window = new ModernMessageWindow(
            title,
            message,
            ModernDialogKind.Error,
            "OK",
            string.Empty,
            showCancelButton: false,
            isDanger: false)
        {
            Owner = owner
        };
        window.ShowDialog();
    }

    public static bool ShowConfirm(
        Window owner,
        string title,
        string message,
        string confirmButtonText = "はい",
        string cancelButtonText = "キャンセル",
        bool isDanger = false)
    {
        var window = new ModernMessageWindow(
            title,
            message,
            ModernDialogKind.Confirm,
            confirmButtonText,
            cancelButtonText,
            showCancelButton: true,
            isDanger: isDanger)
        {
            Owner = owner
        };
        return window.ShowDialog() == true;
    }

    public static ModernSaveConfirmResult ShowSaveConfirm(
        Window owner,
        string title,
        string message,
        string saveButtonText = "保存して閉じる",
        string discardButtonText = "保存せずに閉じる",
        string cancelButtonText = "キャンセル")
    {
        var window = new ModernMessageWindow(
            title,
            message,
            ModernDialogKind.Confirm,
            saveButtonText,
            cancelButtonText,
            showCancelButton: true,
            isDanger: false,
            discardButtonText: discardButtonText)
        {
            Owner = owner
        };

        var result = window.ShowDialog();
        if (result == true)
        {
            return ModernSaveConfirmResult.Save;
        }

        return window._discardClicked
            ? ModernSaveConfirmResult.Discard
            : ModernSaveConfirmResult.Cancel;
    }

    private static Brush GetIconBackground(ModernDialogKind kind, bool isDanger) => kind switch
    {
        ModernDialogKind.Warning => CreateFrozenBrush("#FEF3C7"),
        ModernDialogKind.Error => CreateFrozenBrush("#FEE2E2"),
        ModernDialogKind.Confirm when isDanger => CreateFrozenBrush("#FEE2E2"),
        _ => CreateFrozenBrush("#DBEAFE")
    };

    private static Brush GetIconForeground(ModernDialogKind kind, bool isDanger) => kind switch
    {
        ModernDialogKind.Warning => CreateFrozenBrush("#B45309"),
        ModernDialogKind.Error => CreateFrozenBrush("#DC2626"),
        ModernDialogKind.Confirm when isDanger => CreateFrozenBrush("#DC2626"),
        _ => CreateFrozenBrush("#1D4ED8")
    };

    private static Geometry GetIconGeometry(ModernDialogKind kind) => kind switch
    {
        ModernDialogKind.Info => Geometry.Parse("M11,9 L13,9 L13,7 L11,7 Z M11,17 L13,17 L13,11 L11,11 Z M12,2 C6.48,2 2,6.48 2,12 C2,17.52 6.48,22 12,22 C17.52,22 22,17.52 22,12 C22,6.48 17.52,2 12,2 Z M12,20 C7.59,20 4,16.41 4,12 C4,7.59 7.59,4 12,4 C16.41,4 20,7.59 20,12 C20,16.41 16.41,20 12,20 Z"),
        ModernDialogKind.Warning => Geometry.Parse("M1,21 L23,21 L12,2 L1,21 Z M13,18 L11,18 L11,16 L13,16 L13,18 Z M13,14 L11,14 L11,10 L13,10 L13,14 Z"),
        ModernDialogKind.Error => Geometry.Parse("M19,6.41 L17.59,5 L12,10.59 L6.41,5 L5,6.41 L10.59,12 L5,17.59 L6.41,19 L12,13.41 L17.59,19 L19,17.59 L13.41,12 Z"),
        ModernDialogKind.Confirm => Geometry.Parse("M11,18 L13,18 L13,16 L11,16 L11,18 Z M12,2 C6.48,2 2,6.48 2,12 C2,17.52 6.48,22 12,22 C17.52,22 22,17.52 22,12 C22,6.48 17.52,2 12,2 Z M12,20 C7.59,20 4,16.41 4,12 C4,7.59 7.59,4 12,4 C16.41,4 20,7.59 20,12 C20,16.41 16.41,20 12,20 Z M12,6 C9.79,6 8,7.79 8,10 L10,10 C10,8.9 10.9,8 12,8 C13.1,8 14,8.9 14,10 C14,12 11,11.75 11,15 L13,15 C13,12.75 16,12.5 16,10 C16,7.79 14.21,6 12,6 Z"),
        _ => Geometry.Empty
    };

    private static SolidColorBrush CreateFrozenBrush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    private sealed record ModernMessageData(
        string WindowTitle,
        string Heading,
        string Message,
        string ConfirmButtonText,
        string CancelButtonText,
        bool ShowCancelButton,
        string DiscardButtonText,
        bool ShowDiscardButton,
        Brush IconBackground,
        Brush IconForeground,
        Geometry IconData);
}
