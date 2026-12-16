using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace TowersOfBabble.Desktop;

public partial class MainWindow
{
    private const double CompactWidth = 248;
    private const double CompactHeight = 36;
    private WindowPlacement? fullPlacement;
    private NativeRect? compactPlacement;
    private Point? compactDragStart;

    private void OnAlwaysOnTopChanged(object sender, RoutedEventArgs e) =>
        Topmost = sender is CheckBox { IsChecked: true };

    private void OnCompactWindow(object sender, RoutedEventArgs e)
    {
        if (fullPlacement is not null) return;
        Rect bounds = RestoreBounds;
        if (bounds.IsEmpty) bounds = new Rect(Left, Top, Width, Height);
        fullPlacement = new WindowPlacement(bounds, WindowState, WindowStyle, ResizeMode, MinWidth, MinHeight);

        WindowState = WindowState.Normal;
        SolverLayout.Visibility = Visibility.Collapsed;
        CompactBar.Visibility = Visibility.Visible;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        MinWidth = 0;
        MinHeight = 0;
        Width = CompactWidth;
        Height = CompactHeight;
        RestoreWindow.Focus();
        Dispatcher.InvokeAsync(() => KeepCompactBarVisible(compactPlacement), DispatcherPriority.Loaded);
    }

    private void OnRestoreWindow(object sender, RoutedEventArgs e) => RestoreSolver();

    private void OnCompactBarPressed(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            RestoreSolver();
        }
        else
        {
            compactDragStart = e.GetPosition(CompactBar);
        }
        e.Handled = true;
    }

    private void OnCompactBarMoved(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            compactDragStart = null;
            return;
        }
        if (compactDragStart is not { } start) return;
        Vector movement = e.GetPosition(CompactBar) - start;
        if (Math.Abs(movement.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(movement.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        compactDragStart = null;
        DragMove();
        KeepCompactBarVisible();
        e.Handled = true;
    }

    private void RestoreSolver()
    {
        if (fullPlacement is not { } placement) return;
        nint window = new WindowInteropHelper(this).Handle;
        if (window != 0 && GetWindowRect(window, out NativeRect compactBounds))
            compactPlacement = compactBounds;
        fullPlacement = null;
        compactDragStart = null;

        CompactBar.Visibility = Visibility.Collapsed;
        SolverLayout.Visibility = Visibility.Visible;
        WindowStyle = placement.Style;
        ResizeMode = placement.Resize;
        Left = placement.Bounds.Left;
        Top = placement.Bounds.Top;
        Width = placement.Bounds.Width;
        Height = placement.Bounds.Height;
        MinWidth = placement.MinimumWidth;
        MinHeight = placement.MinimumHeight;
        WindowState = placement.State;
        CompactWindow.Focus();
    }

    private void KeepCompactBarVisible(NativeRect? preferredPlacement = null)
    {
        if (fullPlacement is null) return;
        nint window = new WindowInteropHelper(this).Handle;
        if (window == 0 || !GetWindowRect(window, out NativeRect bounds)) return;

        // Use screen pixels for both the saved compact position and the monitor work area.
        NativeRect preferred = preferredPlacement ?? bounds;
        var monitor = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        nint nearest = MonitorFromRect(ref preferred, 2); // MONITOR_DEFAULTTONEAREST
        if (nearest == 0 || !GetMonitorInfo(nearest, ref monitor)) return;
        NativeRect work = monitor.WorkArea;
        int x = Math.Clamp(preferred.Left, work.Left, Math.Max(work.Left, work.Right - (bounds.Right - bounds.Left)));
        int y = Math.Clamp(preferred.Top, work.Top, Math.Max(work.Top, work.Bottom - (bounds.Bottom - bounds.Top)));
        if (x == bounds.Left && y == bounds.Top) return;
        const uint keepSizeAndZOrder = 0x0001 | 0x0004;
        const uint doNotActivate = 0x0010;
        SetWindowPos(window, 0, x, y, 0, 0, keepSizeAndZOrder | doNotActivate);
    }

    private sealed record WindowPlacement(Rect Bounds, WindowState State, WindowStyle Style,
        ResizeMode Resize, double MinimumWidth, double MinimumHeight);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public uint Size; public NativeRect MonitorArea, WorkArea; public uint Flags; }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint window, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromRect(ref NativeRect rect, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
}
