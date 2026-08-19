using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using FusionPadWin.utils;

namespace FusionPadWin.windows;

/// <summary>
/// Checks the foreground HWND on every sample (cheap), but resolves its process only
/// when the foreground window changes. Autodesk documents Fusion360.exe as Fusion's
/// Windows application process.
/// </summary>
public static class FusionDetector {
    private static readonly object CacheLock = new();

    private static IntPtr _cachedWindow;
    private static uint _cachedProcessId;
    private static bool _cachedIsFusion;

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    public static bool IsFusionForeground(){
        return TryGetFusionForegroundWindow(out _);
    }

    public static bool TryGetFusionForegroundWindow(out IntPtr foregroundWindow){
        foregroundWindow = GetForegroundWindow();
        if(foregroundWindow == IntPtr.Zero) return false;

        lock(CacheLock){
            if(foregroundWindow == _cachedWindow) return _cachedIsFusion;

            _cachedWindow = foregroundWindow;
            GetWindowThreadProcessId(foregroundWindow, out uint processId);

            if(processId == 0){
                _cachedProcessId = 0;
                _cachedIsFusion = false;
                return false;
            }

            if(processId == _cachedProcessId) return _cachedIsFusion;

            _cachedProcessId = processId;
            _cachedIsFusion = IsFusionProcess(processId);
            GestureDebugLogger.Log($"Fusion foreground: {_cachedIsFusion} (PID {processId})");
            if(_cachedIsFusion){
                Logger.LogStatus($"Autodesk Fusion foreground detected; PID: {processId}");
            }
            return _cachedIsFusion;
        }
    }

    private static bool IsFusionProcess(uint processId){
        try{
            using Process process = Process.GetProcessById((int) processId);
            return process.ProcessName.Equals("Fusion360", StringComparison.OrdinalIgnoreCase);
        } catch(ArgumentException){
            return false;
        } catch(InvalidOperationException){
            return false;
        } catch(Win32Exception){
            return false;
        } catch(NotSupportedException){
            return false;
        }
    }
}
