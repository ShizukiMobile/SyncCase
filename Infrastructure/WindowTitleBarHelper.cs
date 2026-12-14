using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SyncCase.Infrastructure;

/// <summary>
/// Windows 11 以降の DWM API を使用してタイトルバー背景色・文字色を設定する添付プロパティ。
/// </summary>
public static class WindowTitleBarHelper
{
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attr,
        ref uint attrValue,
        int attrSize);

    public static readonly DependencyProperty CaptionColorProperty =
        DependencyProperty.RegisterAttached(
            "CaptionColor",
            typeof(Color?),
            typeof(WindowTitleBarHelper),
            new PropertyMetadata(null, OnCaptionColorChanged));

    public static Color? GetCaptionColor(DependencyObject obj) =>
        (Color?)obj.GetValue(CaptionColorProperty);

    public static void SetCaptionColor(DependencyObject obj, Color? value) =>
        obj.SetValue(CaptionColorProperty, value);

    private static void OnCaptionColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Window window)
        {
            return;
        }

        window.SourceInitialized -= Window_SourceInitialized;
        if (e.NewValue is Color)
        {
            window.SourceInitialized += Window_SourceInitialized;
            if (PresentationSource.FromVisual(window) is not null)
            {
                ApplyColors(window);
            }
        }
    }

    private static void Window_SourceInitialized(object? sender, EventArgs e)
    {
        if (sender is Window window)
        {
            ApplyColors(window);
        }
    }

    private static void ApplyColors(Window window)
    {
        if (GetCaptionColor(window) is not Color captionColor)
        {
            return;
        }

        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        var captionRef = ToColorRef(captionColor);
        _ = DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref captionRef, sizeof(uint));

        // タイトル文字色を濃いスレート色 (#0F172A) に設定
        var textColor = Color.FromRgb(0x0F, 0x17, 0x2A);
        var textRef = ToColorRef(textColor);
        _ = DwmSetWindowAttribute(hwnd, DwmwaTextColor, ref textRef, sizeof(uint));
    }

    private static uint ToColorRef(Color color) =>
        (uint)(color.R | (color.G << 8) | (color.B << 16));
}
