using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using SyncCase.ViewModels;

namespace SyncCase.Views;

public partial class TutorialWindow : Window
{
    private const uint MfByCommand = 0x00000000;
    private const uint MfGrayed = 0x00000001;
    private const uint ScClose = 0xF060;

    [DllImport("user32.dll")]
    private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool bRevert);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnableMenuItem(IntPtr hMenu, uint uIDEnableItem, uint uEnable);

    private bool _allowClose;

    public TutorialWindow(TutorialViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        SourceInitialized += TutorialWindow_SourceInitialized;
        Closing += TutorialWindow_Closing;

        viewModel.RequestClose += result =>
        {
            _allowClose = true;
            DialogResult = result;
            Close();
        };
    }

    private void TutorialWindow_SourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        var systemMenu = GetSystemMenu(hwnd, false);
        if (systemMenu != IntPtr.Zero)
        {
            EnableMenuItem(systemMenu, ScClose, MfByCommand | MfGrayed);
        }
    }

    private void TutorialWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
        }
    }
}
