using System;
using System.Runtime.InteropServices;
using FusionPadWin.settings;

namespace FusionPadWin.utils;

public class MouseOperations {
    // "FPW1". The marker is architecture-safe and lets the low-level hook
    // identify fusion_pad_win input in addition to LLMHF_INJECTED.
    public static readonly IntPtr InjectedInputMarker = new(unchecked((int) 0x46505731));

    private const int INPUT_MOUSE = 0;
    private const int MOUSEEVENTF_MOVE = 0x0001;
    private const int MaxCursorVisibilityAdjustments = 32;
    private const int TargetHiddenCursorCount = -8;
    private const uint CURSOR_SHOWING = 0x00000001;
    public const int MOUSEEVENTF_LEFTDOWN = 0x0002;
    public const int MOUSEEVENTF_LEFTUP = 0x0004;
    public const int MOUSEEVENTF_RIGHTDOWN = 0x0008;
    public const int MOUSEEVENTF_RIGHTUP = 0x0010;
    public const int MOUSEEVENTF_MIDDLEDOWN = 0x0020;
    public const int MOUSEEVENTF_MIDDLEUP = 0x0040;
    public const int MOUSEEVENTF_WHEEL = 0x0800;

    // moving the cursor does not work with floating point values
    // decimal parts are kept and then added to be taken in account
    private static float _decimalX;
    private static float _decimalY;
    private static readonly int InputSize = Marshal.SizeOf<Input>();


    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out IntMousePoint lpFIntMousePoint);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern int ShowCursor([MarshalAs(UnmanagedType.Bool)] bool show);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorInfo(ref CursorInfo cursorInfo);


    public static IntMousePoint GetCursorPosition(){
        var gotPoint = TryGetCursorPosition(out IntMousePoint currentIntMousePoint);
        if(!gotPoint) currentIntMousePoint = new IntMousePoint(0, 0);
        return currentIntMousePoint;
    }

    public static bool TryGetCursorPosition(out IntMousePoint point){
        return GetCursorPos(out point);
    }

    /// <summary>
    /// Hides the shared cursor while preserving the exact ShowCursor counter so it
    /// can be restored without disturbing visibility requested by another app.
    /// </summary>
    public static int HideCursorTemporarily(){
        int adjustmentCount = 0;
        EnsureCursorHiddenTemporarily(ref adjustmentCount);
        return adjustmentCount;
    }

    /// <summary>
    /// Fusion may make its cursor visible again when its drag cursor changes. Only
    /// decrement the ShowCursor counter when Windows reports that it is currently
    /// visible, and retain every adjustment so the gesture can balance it later.
    /// </summary>
    public static void EnsureCursorHiddenTemporarily(ref int adjustmentCount){
        var cursorInfo = new CursorInfo{ cbSize = (uint) Marshal.SizeOf<CursorInfo>() };
        if(!GetCursorInfo(ref cursorInfo) || (cursorInfo.flags & CURSOR_SHOWING) == 0) return;

        int frameAdjustments = 0;
        while(frameAdjustments < MaxCursorVisibilityAdjustments){
            frameAdjustments++;
            // Keep a small negative reserve so ordinary Fusion cursor changes do
            // not make the moving native cursor flash back into view. Every call
            // is still counted and balanced when the gesture ends.
            if(ShowCursor(false) <= TargetHiddenCursorCount) break;
        }
        adjustmentCount += frameAdjustments;
    }

    public static void RestoreCursorVisibility(int adjustmentCount){
        for(int index = 0; index < adjustmentCount; index++){
            ShowCursor(true);
        }
    }

    public static void RestoreCursorPosition(IntMousePoint point){
        if(SetCursorPos(point.x, point.y)) return;
        Logger.LogCritical(
            $"SetCursorPos failed to restore the cursor position. Win32 error: {Marshal.GetLastWin32Error()}.");
    }

    public static void ShiftCursorPosition(float x, float y){
        var intX = (int) (x + _decimalX);
        var intY = (int) (y + _decimalY);
        _decimalX = x + _decimalX - intX;
        _decimalY = y + _decimalY - intY;

        if(intX == 0 && intY == 0) return;
        MoveMouse(intX, intY);
    }

    public static void ResetRelativeMovementRemainder(){
        _decimalX = 0;
        _decimalY = 0;
    }

    public static void SetCursorPosition(float x, float y){
        var intX = (int) (x + _decimalX);
        var intY = (int) (y + _decimalY);
        _decimalX = x + _decimalX - intX;
        _decimalY = y + _decimalY - intY;
        var point = GetCursorPosition();

        MoveMouse(intX - point.x, intY - point.y);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, ref Input pInputs, int cbSize);

    private static void MoveMouse(int dx, int dy){
        var input = new Input{
            type = INPUT_MOUSE,
            mi = new MouseInput{
                dx = dx,
                dy = dy,
                // Allow Windows to coalesce successive movement reports. Precision
                // Touchpads can report faster than Fusion renders; forcing every
                // intermediate WM_MOUSEMOVE to be delivered creates a visible queue
                // of stale movement that continues after the fingers have moved.
                dwFlags = MOUSEEVENTF_MOVE,
                dwExtraInfo = InjectedInputMarker
            }
        };

        var result = SendInput(1, ref input, InputSize);
        if(result == 0) LogSendInputFailure("move the mouse");
    }

    public static void MouseClick(int mouseEventFlag){
        var input = new Input{
            type = INPUT_MOUSE,
            mi = new MouseInput{
                dwFlags = mouseEventFlag,
                dwExtraInfo = InjectedInputMarker
            }
        };

        var result = SendInput(1, ref input, InputSize);

        if(result == 0) LogSendInputFailure("send a mouse button event");
    }

    public static void SendMouseWheel(int delta){
        var input = new Input{
            type = INPUT_MOUSE,
            mi = new MouseInput{
                mouseData = delta,
                dwFlags = MOUSEEVENTF_WHEEL,
                dwExtraInfo = InjectedInputMarker
            }
        };

        var result = SendInput(1, ref input, InputSize);
        if(result == 0) LogSendInputFailure("send a mouse wheel event");
    }

    private static void LogSendInputFailure(string operation){
        int error = Marshal.GetLastWin32Error();
        Logger.LogCritical($"SendInput failed to {operation}. Win32 error: {error}.");
    }

    public static void ThreeFingersDragMouseDown(){
        switch (App.SettingsData.ThreeFingerDragButton){
            case SettingsData.ThreeFingerDragButtonType.LEFT:
                MouseClick(MOUSEEVENTF_LEFTDOWN);
                break;
            case SettingsData.ThreeFingerDragButtonType.RIGHT:
                MouseClick(MOUSEEVENTF_RIGHTDOWN);
                break;
            case SettingsData.ThreeFingerDragButtonType.MIDDLE:
                MouseClick(MOUSEEVENTF_MIDDLEDOWN);
                break;
        }
    }

    public static void ThreeFingersDragMouseUp(){
        switch (App.SettingsData.ThreeFingerDragButton){
            case SettingsData.ThreeFingerDragButtonType.LEFT:
                MouseClick(MOUSEEVENTF_LEFTUP);
                break;
            case SettingsData.ThreeFingerDragButtonType.RIGHT:
                MouseClick(MOUSEEVENTF_RIGHTUP);
                break;
            case SettingsData.ThreeFingerDragButtonType.MIDDLE:
                MouseClick(MOUSEEVENTF_MIDDLEUP);
                break;
        }
    }


    [StructLayout(LayoutKind.Sequential)]
    private struct Input {
        public int type;
        public MouseInput mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput {
        public int dx;
        public int dy;
        public int mouseData;
        public int dwFlags;
        public int time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo {
        public uint cbSize;
        public uint flags;
        public IntPtr hCursor;
        public IntMousePoint ptScreenPos;
    }
}

public struct IntMousePoint {
    public int x;
    public int y;

    public IntMousePoint(int x, int y){
        this.x = x;
        this.y = y;
    }
}
