using System;
using System.Runtime.InteropServices;
using System.Threading;
using FusionPadWin.utils;

namespace FusionPadWin.windows;

/// <summary>
/// Displays a click-through copy of the current cursor at the gesture's starting
/// point. Fusion still receives real relative mouse movement behind the overlay,
/// while the user-visible cursor remains stationary.
/// </summary>
public sealed class FrozenCursorOverlay : IDisposable {
    private const string WindowClassName = "FusionPadWinFrozenCursorOverlay";
    private const uint CursorColorKey = 0x00FF00FF;
    private const uint WS_POPUP = 0x80000000;
    private const uint WS_EX_TOPMOST = 0x00000008;
    private const uint WS_EX_TRANSPARENT = 0x00000020;
    private const uint WS_EX_TOOLWINDOW = 0x00000080;
    private const uint WS_EX_LAYERED = 0x00080000;
    private const uint WS_EX_NOACTIVATE = 0x08000000;
    private const uint LWA_COLORKEY = 0x00000001;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private const int SW_HIDE = 0;
    private const int WM_ERASEBKGND = 0x0014;
    private const int WM_PAINT = 0x000F;
    private const int WM_CLOSE = 0x0010;
    private const int WM_NCHITTEST = 0x0084;
    private const int HTTRANSPARENT = -1;
    private const uint DI_NORMAL = 0x0003;
    private const int SM_CXCURSOR = 13;
    private const int SM_CYCURSOR = 14;
    private const int IDC_ARROW = 32512;
    private const int ERROR_CLASS_ALREADY_EXISTS = 1410;

    private static readonly object ClassLock = new();
    private static readonly WindowProcedureDelegate WindowProcedureCallback = HandleWindowMessage;
    private static FrozenCursorOverlay _activeInstance;
    private static bool _windowClassRegistered;

    private readonly object _stateLock = new();
    private IntPtr _windowHandle;
    private IntPtr _cursorIcon;
    private int _cursorWidth;
    private int _cursorHeight;
    private bool _disposed;

    public FrozenCursorOverlay(){
        if(!EnsureWindowClass()) return;

        Volatile.Write(ref _activeInstance, this);
        _windowHandle = CreateWindowEx(
            WS_EX_TOPMOST | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW |
            WS_EX_LAYERED | WS_EX_NOACTIVATE,
            WindowClassName,
            string.Empty,
            WS_POPUP,
            0,
            0,
            1,
            1,
            IntPtr.Zero,
            IntPtr.Zero,
            GetModuleHandle(null),
            IntPtr.Zero);

        if(_windowHandle == IntPtr.Zero){
            Volatile.Write(ref _activeInstance, null);
            Logger.LogCritical(
                $"Could not create the frozen-cursor overlay. Win32 error: {Marshal.GetLastWin32Error()}.");
            return;
        }

        if(!SetLayeredWindowAttributes(_windowHandle, CursorColorKey, 0, LWA_COLORKEY)){
            Logger.LogCritical(
                $"Could not configure the frozen-cursor overlay. Win32 error: {Marshal.GetLastWin32Error()}.");
            DestroyWindow(_windowHandle);
            _windowHandle = IntPtr.Zero;
            Volatile.Write(ref _activeInstance, null);
        }
    }

    public bool ShowAt(IntMousePoint anchor){
        if(_disposed || _windowHandle == IntPtr.Zero || !TryCopyCurrentCursor(
               out IntPtr cursorIcon,
               out int width,
               out int height,
               out int hotspotX,
               out int hotspotY)){
            return false;
        }

        lock(_stateLock){
            DestroyCursorIcon();
            _cursorIcon = cursorIcon;
            _cursorWidth = width;
            _cursorHeight = height;
        }

        if(!SetWindowPos(
               _windowHandle,
               new IntPtr(-1),
               anchor.x - hotspotX,
               anchor.y - hotspotY,
               width,
               height,
               SWP_NOACTIVATE | SWP_SHOWWINDOW)){
            Logger.LogCritical(
                $"Could not position the frozen-cursor overlay. Win32 error: {Marshal.GetLastWin32Error()}.");
            Hide();
            return false;
        }

        InvalidateRect(_windowHandle, IntPtr.Zero, false);
        UpdateWindow(_windowHandle);
        return true;
    }

    public void Hide(){
        if(_windowHandle != IntPtr.Zero) ShowWindowAsync(_windowHandle, SW_HIDE);
        lock(_stateLock){
            DestroyCursorIcon();
        }
    }

    public void Dispose(){
        if(_disposed) return;
        _disposed = true;
        Hide();

        IntPtr windowHandle = Interlocked.Exchange(ref _windowHandle, IntPtr.Zero);
        if(windowHandle != IntPtr.Zero) PostMessage(windowHandle, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        if(ReferenceEquals(Volatile.Read(ref _activeInstance), this)){
            Volatile.Write(ref _activeInstance, null);
        }
    }

    private static bool EnsureWindowClass(){
        lock(ClassLock){
            if(_windowClassRegistered) return true;

            var windowClass = new WindowClassEx{
                cbSize = (uint) Marshal.SizeOf<WindowClassEx>(),
                lpfnWndProc = Marshal.GetFunctionPointerForDelegate(WindowProcedureCallback),
                hInstance = GetModuleHandle(null),
                lpszClassName = WindowClassName
            };

            if(RegisterClassEx(ref windowClass) == 0){
                int error = Marshal.GetLastWin32Error();
                if(error != ERROR_CLASS_ALREADY_EXISTS){
                    Logger.LogCritical(
                        $"Could not register the frozen-cursor window class. Win32 error: {error}.");
                    return false;
                }
            }

            _windowClassRegistered = true;
            return true;
        }
    }

    private static bool TryCopyCurrentCursor(
        out IntPtr cursorIcon,
        out int width,
        out int height,
        out int hotspotX,
        out int hotspotY){
        var cursorInfo = new CursorInfo{ cbSize = (uint) Marshal.SizeOf<CursorInfo>() };
        IntPtr sourceCursor = GetCursorInfo(ref cursorInfo) ? cursorInfo.hCursor : IntPtr.Zero;
        if(sourceCursor == IntPtr.Zero){
            sourceCursor = LoadCursor(IntPtr.Zero, new IntPtr(IDC_ARROW));
        }

        cursorIcon = sourceCursor == IntPtr.Zero ? IntPtr.Zero : CopyIcon(sourceCursor);
        width = Math.Max(1, GetSystemMetrics(SM_CXCURSOR));
        height = Math.Max(1, GetSystemMetrics(SM_CYCURSOR));
        hotspotX = 0;
        hotspotY = 0;

        if(cursorIcon == IntPtr.Zero) return false;
        if(!GetIconInfo(cursorIcon, out IconInfo iconInfo)) return true;

        hotspotX = unchecked((int) iconInfo.xHotspot);
        hotspotY = unchecked((int) iconInfo.yHotspot);
        if(iconInfo.hbmMask != IntPtr.Zero) DeleteObject(iconInfo.hbmMask);
        if(iconInfo.hbmColor != IntPtr.Zero) DeleteObject(iconInfo.hbmColor);
        return true;
    }

    private static IntPtr HandleWindowMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam){
        FrozenCursorOverlay instance = Volatile.Read(ref _activeInstance);
        if(instance == null || instance._windowHandle != window){
            return DefWindowProc(window, message, wParam, lParam);
        }

        if(message == WM_NCHITTEST) return new IntPtr(HTTRANSPARENT);
        if(message == WM_ERASEBKGND) return new IntPtr(1);
        if(message != WM_PAINT) return DefWindowProc(window, message, wParam, lParam);

        IntPtr deviceContext = BeginPaint(window, out PaintStruct paint);
        if(deviceContext != IntPtr.Zero){
            try{
                GetClientRect(window, out Rect clientRect);
                IntPtr brush = CreateSolidBrush(CursorColorKey);
                if(brush != IntPtr.Zero){
                    FillRect(deviceContext, ref clientRect, brush);
                    DeleteObject(brush);
                }

                lock(instance._stateLock){
                    if(instance._cursorIcon != IntPtr.Zero){
                        DrawIconEx(
                            deviceContext,
                            0,
                            0,
                            instance._cursorIcon,
                            instance._cursorWidth,
                            instance._cursorHeight,
                            0,
                            IntPtr.Zero,
                            DI_NORMAL);
                    }
                }
            } finally{
                EndPaint(window, ref paint);
            }
        }
        return IntPtr.Zero;
    }

    private void DestroyCursorIcon(){
        if(_cursorIcon == IntPtr.Zero) return;
        DestroyIcon(_cursorIcon);
        _cursorIcon = IntPtr.Zero;
    }

    private delegate IntPtr WindowProcedureDelegate(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WindowClassEx {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo {
        public uint cbSize;
        public uint flags;
        public IntPtr hCursor;
        public IntMousePoint ptScreenPos;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IconInfo {
        [MarshalAs(UnmanagedType.Bool)] public bool fIcon;
        public uint xHotspot;
        public uint yHotspot;
        public IntPtr hbmMask;
        public IntPtr hbmColor;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PaintStruct {
        public IntPtr hdc;
        public int fErase;
        public Rect rcPaint;
        public int fRestore;
        public int fIncUpdate;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] rgbReserved;
    }

    [DllImport("user32.dll", EntryPoint = "RegisterClassExW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassEx(ref WindowClassEx windowClass);

    [DllImport("user32.dll", EntryPoint = "CreateWindowExW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(
        uint extendedStyle,
        string className,
        string windowName,
        uint style,
        int x,
        int y,
        int width,
        int height,
        IntPtr parent,
        IntPtr menu,
        IntPtr instance,
        IntPtr parameter);

    [DllImport("user32.dll", EntryPoint = "DefWindowProcW")]
    private static extern IntPtr DefWindowProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetLayeredWindowAttributes(IntPtr window, uint colorKey, byte alpha, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr window,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindowAsync(IntPtr window, int command);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool InvalidateRect(IntPtr window, IntPtr rect, [MarshalAs(UnmanagedType.Bool)] bool erase);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UpdateWindow(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr BeginPaint(IntPtr window, out PaintStruct paint);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EndPaint(IntPtr window, ref PaintStruct paint);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetClientRect(IntPtr window, out Rect rect);

    [DllImport("user32.dll")]
    private static extern int FillRect(IntPtr deviceContext, ref Rect rect, IntPtr brush);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateSolidBrush(uint color);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr graphicsObject);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DrawIconEx(
        IntPtr deviceContext,
        int x,
        int y,
        IntPtr icon,
        int width,
        int height,
        uint step,
        IntPtr flickerFreeBrush,
        uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorInfo(ref CursorInfo cursorInfo);

    [DllImport("user32.dll")]
    private static extern IntPtr CopyIcon(IntPtr icon);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetIconInfo(IntPtr icon, out IconInfo iconInfo);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);

    [DllImport("user32.dll", EntryPoint = "LoadCursorW")]
    private static extern IntPtr LoadCursor(IntPtr instance, IntPtr cursorName);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string moduleName);
}
