using System.Windows;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.Views.Shell;
public partial class MainWindow : Window
{
    private readonly double normalMinWidth;
    private readonly double normalMinHeight;
    public bool LogoutRequested { get; private set; }

    public MainWindow(UserSession session)
    {
        InitializeComponent();
        var layout = new Layout(session);
        ShellHost.Child = layout;
        layout.LogoutRequested += (_, _) =>
        {
            LogoutRequested = true;
            Close();
        };
        Closing += (_, e) =>
        {
            e.Cancel = !layout.CoTheDong();
            if (e.Cancel) LogoutRequested = false;
        };
        normalMinWidth = MinWidth;
        normalMinHeight = MinHeight;
        StateChanged += (_, _) =>
        {
            // Maximized work areas can be smaller than the normal minimum at high DPI.
            if (WindowState == WindowState.Maximized) { MinWidth = 0; MinHeight = 0; }
            else if (WindowState == WindowState.Normal) { MinWidth = normalMinWidth; MinHeight = normalMinHeight; }
        };
        SourceInitialized += (_, _) => HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WindowMessage);
    }

    private IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != 0x0024) return IntPtr.Zero; // WM_GETMINMAXINFO
        var monitor = MonitorFromWindow(hwnd, 2);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
        {
            var bounds = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            // Native work-area pixels already account for taskbars, monitor origins and DPI.
            bounds.MaxPosition = new PointNative { X = info.Work.Left - info.Monitor.Left, Y = info.Work.Top - info.Monitor.Top };
            bounds.MaxSize = new PointNative { X = info.Work.Right - info.Work.Left, Y = info.Work.Bottom - info.Work.Top };
            Marshal.StructureToPtr(bounds, lParam, false);
            handled = true;
        }
        return IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential)] private struct PointNative { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct RectNative { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MinMaxInfo
    { public PointNative Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo
    { public int Size; public RectNative Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}
