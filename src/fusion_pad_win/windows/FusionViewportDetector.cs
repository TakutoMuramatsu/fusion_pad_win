using System;
using System.Runtime.InteropServices;
using System.Text;
using FusionPadWin.utils;

namespace FusionPadWin.windows;

/// <summary>
/// Classifies the Fusion UI below the cursor without querying the Fusion process
/// on every touchpad frame. Fusion's 3D QTCanvas is hosted by a large nested Qt
/// child HWND, while Browser/palette surfaces are Qt tool windows and the Data
/// panel's windowless web view resolves to the main HWND.
/// </summary>
public static class FusionViewportDetector {
    private const uint GA_ROOT = 2;
    private const double MinimumViewportWidthRatio = 0.40;
    private const double MinimumViewportHeightRatio = 0.40;

    public static bool ShouldConvertGesture(IntPtr fusionWindow){
        if(fusionWindow == IntPtr.Zero || !GetCursorPos(out Point cursorPoint)){
            return PreserveNavigationFallback("cursor position unavailable");
        }

        IntPtr targetWindow = WindowFromPoint(cursorPoint);
        if(targetWindow == IntPtr.Zero){
            return PreserveNavigationFallback("WindowFromPoint returned no window");
        }

        GetWindowThreadProcessId(fusionWindow, out uint fusionProcessId);
        GetWindowThreadProcessId(targetWindow, out uint targetProcessId);
        if(fusionProcessId == 0 || targetProcessId != fusionProcessId){
            GestureDebugLogger.Log(
                $"Gesture target: native pass-through; cursor HWND belongs to PID {targetProcessId}");
            return false;
        }

        // Fusion's Data panel is a windowless web view. WindowFromPoint resolves
        // it to the main Fusion HWND rather than to the nested 3D canvas.
        if(targetWindow == fusionWindow){
            GestureDebugLogger.Log("Gesture target: native pass-through; Fusion main/Data panel");
            return false;
        }

        string className = GetWindowClassName(targetWindow);
        if(className.Contains("QWindowTool", StringComparison.OrdinalIgnoreCase)){
            GestureDebugLogger.Log(
                $"Gesture target: native pass-through; Qt tool surface {className}");
            return false;
        }

        IntPtr rootWindow = GetAncestor(targetWindow, GA_ROOT);
        if(rootWindow != fusionWindow){
            GestureDebugLogger.Log(
                $"Gesture target: native pass-through; cursor HWND root 0x{rootWindow.ToInt64():X}");
            return false;
        }

        if(!GetWindowRect(fusionWindow, out Rect fusionRect) ||
           !GetWindowRect(targetWindow, out Rect targetRect)){
            return PreserveNavigationFallback("window bounds unavailable");
        }

        int fusionWidth = fusionRect.Right - fusionRect.Left;
        int fusionHeight = fusionRect.Bottom - fusionRect.Top;
        int targetWidth = targetRect.Right - targetRect.Left;
        int targetHeight = targetRect.Bottom - targetRect.Top;
        if(fusionWidth <= 0 || fusionHeight <= 0 || targetWidth <= 0 || targetHeight <= 0){
            return PreserveNavigationFallback("invalid window bounds");
        }

        bool qtCanvasHost = className.Contains("QWindowIcon", StringComparison.OrdinalIgnoreCase) &&
                            targetWidth >= fusionWidth * MinimumViewportWidthRatio &&
                            targetHeight >= fusionHeight * MinimumViewportHeightRatio;
        if(qtCanvasHost){
            GestureDebugLogger.Log(
                $"Gesture target: 3D viewport; HWND=0x{targetWindow.ToInt64():X}, class={className}");
            return true;
        }

        // Small nested Qt windows are the top toolbar, ViewCube/navigation UI,
        // status overlays, and similar non-canvas controls.
        if(className.Contains("QWindowIcon", StringComparison.OrdinalIgnoreCase)){
            GestureDebugLogger.Log(
                $"Gesture target: native pass-through; small Qt surface {className}");
            return false;
        }

        return PreserveNavigationFallback($"unrecognized Fusion surface {className}");
    }

    private static bool PreserveNavigationFallback(string reason){
        // Fusion may rename its private Qt classes in a future update. If a surface
        // cannot be classified, retain the existing model-navigation behavior
        // instead of silently disabling fusion_pad_win everywhere.
        GestureDebugLogger.Log($"Gesture target unknown; using 3D navigation fallback: {reason}");
        return true;
    }

    private static string GetWindowClassName(IntPtr window){
        var className = new StringBuilder(128);
        return GetClassName(window, className, className.Capacity) > 0
            ? className.ToString()
            : string.Empty;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(Point point);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint flags);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder className, int maximumCount);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out Rect rect);
}
