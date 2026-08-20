using System;
using System.Runtime.InteropServices;
using System.Threading;
using FusionPadWin.settings;
using FusionPadWin.utils;

namespace FusionPadWin.windows;

/// <summary>
/// Suppresses the native wheel messages Windows emits for a Precision Touchpad
/// only while fusion_pad_win is actively processing two contacts over the same
/// foreground Fusion window. After a natural contact release, same-direction
/// momentum events are suppressed for a bounded quiet-period tail. Injected events
/// and all events outside that narrow scope pass through unchanged.
/// </summary>
public sealed class FusionMouseWheelHook : IDisposable {
    private const int WH_MOUSE_LL = 14;
    private const int HC_ACTION = 0;
    private const uint WM_MOUSEWHEEL = 0x020A;
    private const uint WM_MOUSEHWHEEL = 0x020E;
    private const uint WM_QUIT = 0x0012;
    private const uint LLMHF_INJECTED = 0x00000001;
    private const uint PM_NOREMOVE = 0x0000;
    private const int SuppressionSafetyMarginMs = 80;
    private const int VerticalWheelAxis = 1;
    private const int HorizontalWheelAxis = 2;

    private readonly LowLevelMouseProc _hookCallback;
    private readonly ManualResetEventSlim _hookReady = new(false);
    private readonly Thread _hookThread;
    private IntPtr _hookHandle;
    private uint _hookThreadId;
    private int _hookInstallError;
    private IntPtr _fusionWindow;
    private long _suppressUntilTick;
    private long _verticalInertiaTailUntilTick;
    private long _horizontalInertiaTailUntilTick;
    private long _verticalInertiaTailMaximumTick;
    private long _horizontalInertiaTailMaximumTick;
    private long _lastNativeVerticalWheelTick;
    private long _lastNativeHorizontalWheelTick;
    private int _lastNativeVerticalWheelDirection;
    private int _lastNativeHorizontalWheelDirection;
    private int _gestureActive;
    private int _inertiaTailAxes;
    private int _blockedWheelEvents;
    private int _blockedInertiaWheelEvents;
    private int _reportedSuppression;
    private int _disposed;

    public FusionMouseWheelHook(){
        _hookCallback = HookCallback;
        _hookThread = new Thread(HookThreadMain){
            IsBackground = true,
            Name = "fusion_pad_win mouse hook",
            Priority = ThreadPriority.AboveNormal
        };
        _hookThread.SetApartmentState(ApartmentState.MTA);
        _hookThread.Start();

        if(!_hookReady.Wait(TimeSpan.FromSeconds(3))){
            Logger.LogCritical("Timed out while starting the Fusion mouse-wheel hook thread.");
            Logger.LogStatus("Native touchpad wheel suppression installed: False; hook thread timeout");
        } else if(Volatile.Read(ref _hookHandle) == IntPtr.Zero){
            int error = Volatile.Read(ref _hookInstallError);
            Logger.LogCritical($"Could not install the Fusion mouse-wheel hook. Win32 error: {error}.");
            Logger.LogStatus($"Native touchpad wheel suppression installed: False; Win32 error: {error}");
        } else{
            Logger.LogStatus("Native touchpad wheel suppression installed: True; thread: dedicated");
        }
    }

    public bool IsInstalled => Volatile.Read(ref _hookHandle) != IntPtr.Zero;

    public void BeginOrRefreshGesture(IntPtr fusionWindow){
        if(Volatile.Read(ref _disposed) != 0 || fusionWindow == IntPtr.Zero) return;

        bool startingNewGesture = Volatile.Read(ref _gestureActive) == 0;
        if(startingNewGesture){
            CancelInertiaTail();
            ReportAndResetBlockedEvents();
            ResetNativeWheelSequence();
        }

        Volatile.Write(ref _fusionWindow, fusionWindow);
        Volatile.Write(
            ref _suppressUntilTick,
            Environment.TickCount64 + GestureSettings.GestureTimeoutMs + SuppressionSafetyMarginMs);
        Volatile.Write(ref _gestureActive, 1);
    }

    public void EndGesture(
        bool suppressInertiaTail = false,
        bool expectHorizontalInertia = false){
        long now = Environment.TickCount64;
        int inertiaTailAxes = 0;
        if(Volatile.Read(ref _lastNativeVerticalWheelTick) > 0){
            inertiaTailAxes |= VerticalWheelAxis;
        }
        if(Volatile.Read(ref _lastNativeHorizontalWheelTick) > 0){
            inertiaTailAxes |= HorizontalWheelAxis;
        }
        if(expectHorizontalInertia){
            // Some Precision Touchpads emit their first WM_MOUSEHWHEEL only after
            // the HID contacts have disappeared. Arm a short learning window so
            // that first post-release event does not leak into Fusion.
            inertiaTailAxes |= HorizontalWheelAxis;
        }
        bool canSuppressTail = suppressInertiaTail &&
                               inertiaTailAxes != 0 &&
                               Volatile.Read(ref _fusionWindow) != IntPtr.Zero;

        if(canSuppressTail){
            Volatile.Write(
                ref _verticalInertiaTailMaximumTick,
                now + GestureSettings.NativeWheelInertiaMaximumWindowMs);
            Volatile.Write(
                ref _verticalInertiaTailUntilTick,
                (inertiaTailAxes & VerticalWheelAxis) != 0
                    ? now + GestureSettings.NativeWheelInertiaInitialWindowMs
                    : 0);
            Volatile.Write(
                ref _horizontalInertiaTailMaximumTick,
                now + GestureSettings.NativeHorizontalInertiaMaximumWindowMs);
            Volatile.Write(
                ref _horizontalInertiaTailUntilTick,
                (inertiaTailAxes & HorizontalWheelAxis) != 0
                    ? now + GestureSettings.NativeHorizontalInertiaInitialWindowMs
                    : 0);

            // Publish the bit mask last so the hook cannot observe a newly armed
            // axis before its timing fields have been initialized.
            Volatile.Write(ref _inertiaTailAxes, inertiaTailAxes);
            // Keep active suppression enabled until the tail is fully published.
            // Otherwise a wheel message arriving at the exact contact-release
            // boundary can slip through between the two modes.
            Volatile.Write(ref _gestureActive, 0);
            Volatile.Write(ref _suppressUntilTick, 0);
            GestureDebugLogger.Log(
                $"Native wheel inertia suppression armed: axes={inertiaTailAxes}, " +
                $"expectedHorizontal={expectHorizontalInertia}");
        } else{
            Volatile.Write(ref _gestureActive, 0);
            Volatile.Write(ref _suppressUntilTick, 0);
            CancelInertiaTail();
            ReportAndResetBlockedEvents();
        }
    }

    public void Dispose(){
        if(Interlocked.Exchange(ref _disposed, 1) != 0) return;
        EndGesture(false);

        uint hookThreadId = Volatile.Read(ref _hookThreadId);
        if(hookThreadId != 0 && _hookThread.IsAlive){
            if(!PostThreadMessage(hookThreadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero)){
                Logger.LogCritical(
                    $"Could not stop the Fusion mouse-wheel hook thread. Win32 error: {Marshal.GetLastWin32Error()}.");
            }
        }

        bool hookThreadStopped = !_hookThread.IsAlive ||
                                 _hookThread.Join(TimeSpan.FromSeconds(3));
        if(!hookThreadStopped){
            Logger.LogCritical("The Fusion mouse-wheel hook thread did not stop within three seconds.");
        } else{
            _hookReady.Dispose();
        }
    }

    private void HookThreadMain(){
        try{
            _hookThreadId = GetCurrentThreadId();

            // Force creation of this thread's message queue before another thread
            // can attempt to post WM_QUIT during shutdown.
            PeekMessage(out _, IntPtr.Zero, 0, 0, PM_NOREMOVE);

            _hookHandle = SetWindowsHookEx(
                WH_MOUSE_LL,
                _hookCallback,
                GetModuleHandle(null),
                0);
            if(_hookHandle == IntPtr.Zero){
                _hookInstallError = Marshal.GetLastWin32Error();
                _hookReady.Set();
                return;
            }

            _hookReady.Set();

            int result;
            while((result = GetMessage(out MSG message, IntPtr.Zero, 0, 0)) > 0){
                TranslateMessage(ref message);
                DispatchMessage(ref message);
            }

            if(result < 0){
                Logger.LogCritical(
                    $"The Fusion mouse-wheel hook message loop failed. Win32 error: {Marshal.GetLastWin32Error()}.");
            }
        } catch(Exception ex){
            Logger.LogCritical("The Fusion mouse-wheel hook thread failed.", ex);
            if(!_hookReady.IsSet) _hookReady.Set();
        } finally{
            IntPtr hookHandle = Interlocked.Exchange(ref _hookHandle, IntPtr.Zero);
            if(hookHandle != IntPtr.Zero && !UnhookWindowsHookEx(hookHandle)){
                Logger.LogCritical(
                    $"Could not remove the Fusion mouse-wheel hook. Win32 error: {Marshal.GetLastWin32Error()}.");
            }
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam){
        if(nCode == HC_ACTION &&
           (Volatile.Read(ref _gestureActive) != 0 ||
            Volatile.Read(ref _inertiaTailAxes) != 0)){
            uint message = unchecked((uint) wParam.ToInt64());
            if(message == WM_MOUSEWHEEL || message == WM_MOUSEHWHEEL){
                MSLLHOOKSTRUCT hookData = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

                // Never consume fusion_pad_win's SendInput events (or input injected
                // by other accessibility/automation software).
                bool injected = (hookData.flags & LLMHF_INJECTED) != 0 ||
                                hookData.dwExtraInfo == MouseOperations.InjectedInputMarker;
                if(!injected){
                    long now = Environment.TickCount64;
                    IntPtr expectedFusionWindow = Volatile.Read(ref _fusionWindow);
                    bool fusionStillForeground = expectedFusionWindow != IntPtr.Zero &&
                                                 GetForegroundWindow() == expectedFusionWindow;

                    if(!fusionStillForeground){
                        CancelInertiaTail();
                    } else if(Volatile.Read(ref _gestureActive) != 0 &&
                              now <= Volatile.Read(ref _suppressUntilTick)){
                        RecordNativeWheel(message, hookData.mouseData, now);
                        Interlocked.Increment(ref _blockedWheelEvents);
                        return new IntPtr(1);
                    } else if(ShouldSuppressInertiaWheel(message, hookData.mouseData, now)){
                        Interlocked.Increment(ref _blockedInertiaWheelEvents);
                        return new IntPtr(1);
                    }
                }
            }
        }

        return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    private void RecordNativeWheel(uint message, uint mouseData, long now){
        int direction = GetWheelDirection(mouseData);
        if(message == WM_MOUSEWHEEL){
            Volatile.Write(ref _lastNativeVerticalWheelDirection, direction);
            Volatile.Write(ref _lastNativeVerticalWheelTick, now);
        } else{
            Volatile.Write(ref _lastNativeHorizontalWheelDirection, direction);
            Volatile.Write(ref _lastNativeHorizontalWheelTick, now);
        }
    }

    private bool ShouldSuppressInertiaWheel(uint message, uint mouseData, long now){
        int axis = message == WM_MOUSEWHEEL ? VerticalWheelAxis : HorizontalWheelAxis;
        if((Volatile.Read(ref _inertiaTailAxes) & axis) == 0) return false;

        long tailUntil = message == WM_MOUSEWHEEL
            ? Volatile.Read(ref _verticalInertiaTailUntilTick)
            : Volatile.Read(ref _horizontalInertiaTailUntilTick);
        long maximumTick = message == WM_MOUSEWHEEL
            ? Volatile.Read(ref _verticalInertiaTailMaximumTick)
            : Volatile.Read(ref _horizontalInertiaTailMaximumTick);
        if(now > tailUntil || now > maximumTick){
            CancelInertiaAxis(axis);
            return false;
        }

        int direction = GetWheelDirection(mouseData);
        long lastAxisTick = message == WM_MOUSEWHEEL
            ? Volatile.Read(ref _lastNativeVerticalWheelTick)
            : Volatile.Read(ref _lastNativeHorizontalWheelTick);
        int expectedDirection = message == WM_MOUSEWHEEL
            ? Volatile.Read(ref _lastNativeVerticalWheelDirection)
            : Volatile.Read(ref _lastNativeHorizontalWheelDirection);
        bool learningDeferredHorizontalSequence = axis == HorizontalWheelAxis &&
                                                  lastAxisTick == 0 &&
                                                  expectedDirection == 0;
        if(learningDeferredHorizontalSequence && direction != 0){
            RecordNativeWheel(message, mouseData, now);
            ExtendInertiaTail(message, maximumTick, now);
            GestureDebugLogger.Log(
                $"Deferred horizontal inertia captured: direction={direction}");
            return true;
        }

        bool matchesTouchpadSequence = direction != 0 &&
                                       direction == expectedDirection &&
                                       lastAxisTick > 0;
        if(!matchesTouchpadSequence){
            // A direction change is intentional new input on this axis. Do not
            // cancel the other axis: Precision Touchpads can emit horizontal and
            // vertical momentum at different rates after a diagonal movement.
            CancelInertiaAxis(axis);
            return false;
        }

        RecordNativeWheel(message, mouseData, now);
        ExtendInertiaTail(message, maximumTick, now);
        return true;
    }

    private void ExtendInertiaTail(uint message, long maximumTick, long now){
        int quietWindowMs = message == WM_MOUSEWHEEL
            ? GestureSettings.NativeWheelInertiaQuietWindowMs
            : GestureSettings.NativeHorizontalInertiaQuietWindowMs;
        long currentUntil = message == WM_MOUSEWHEEL
            ? Volatile.Read(ref _verticalInertiaTailUntilTick)
            : Volatile.Read(ref _horizontalInertiaTailUntilTick);
        // An event near the beginning of the initial grace window must not shorten
        // that window. This was especially visible for lower-cadence WM_MOUSEHWHEEL
        // momentum, whose next event could otherwise escape after only 110 ms.
        long extendedUntil = Math.Max(
            currentUntil,
            Math.Min(maximumTick, now + quietWindowMs));
        if(message == WM_MOUSEWHEEL){
            Volatile.Write(ref _verticalInertiaTailUntilTick, extendedUntil);
        } else{
            Volatile.Write(ref _horizontalInertiaTailUntilTick, extendedUntil);
        }
    }

    private void CancelInertiaAxis(int axis){
        while(true){
            int currentAxes = Volatile.Read(ref _inertiaTailAxes);
            if((currentAxes & axis) == 0) return;

            int remainingAxes = currentAxes & ~axis;
            if(Interlocked.CompareExchange(
                   ref _inertiaTailAxes,
                   remainingAxes,
                   currentAxes) != currentAxes){
                continue;
            }

            if(remainingAxes == 0 && Volatile.Read(ref _gestureActive) == 0){
                Volatile.Write(ref _fusionWindow, IntPtr.Zero);
            }
            if(axis == VerticalWheelAxis){
                Volatile.Write(ref _verticalInertiaTailUntilTick, 0);
                Volatile.Write(ref _verticalInertiaTailMaximumTick, 0);
            } else{
                Volatile.Write(ref _horizontalInertiaTailUntilTick, 0);
                Volatile.Write(ref _horizontalInertiaTailMaximumTick, 0);
            }
            return;
        }
    }

    private void CancelInertiaTail(){
        Volatile.Write(ref _inertiaTailAxes, 0);
        Volatile.Write(ref _verticalInertiaTailUntilTick, 0);
        Volatile.Write(ref _horizontalInertiaTailUntilTick, 0);
        Volatile.Write(ref _verticalInertiaTailMaximumTick, 0);
        Volatile.Write(ref _horizontalInertiaTailMaximumTick, 0);
        if(Volatile.Read(ref _gestureActive) == 0){
            Volatile.Write(ref _fusionWindow, IntPtr.Zero);
        }
    }

    private void ResetNativeWheelSequence(){
        Volatile.Write(ref _lastNativeVerticalWheelTick, 0);
        Volatile.Write(ref _lastNativeHorizontalWheelTick, 0);
        Volatile.Write(ref _lastNativeVerticalWheelDirection, 0);
        Volatile.Write(ref _lastNativeHorizontalWheelDirection, 0);
    }

    private void ReportAndResetBlockedEvents(){
        int blocked = Interlocked.Exchange(ref _blockedWheelEvents, 0);
        int blockedInertia = Interlocked.Exchange(ref _blockedInertiaWheelEvents, 0);
        if(blocked == 0 && blockedInertia == 0) return;

        GestureDebugLogger.Log(
            $"Blocked native wheel events: active={blocked}, inertia={blockedInertia}");
        if(Interlocked.Exchange(ref _reportedSuppression, 1) == 0){
            Logger.LogStatus(
                $"Native touchpad wheel suppression confirmed; active={blocked}, inertia={blockedInertia}");
        }
    }

    private static int GetWheelDirection(uint mouseData){
        short delta = unchecked((short) (mouseData >> 16));
        return Math.Sign(delta);
    }

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG {
        public IntPtr hwnd;
        public uint message;
        public UIntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
        public uint lPrivate;
    }

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int idHook,
        LowLevelMouseProc callback,
        IntPtr module,
        uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(
        IntPtr hook,
        int nCode,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetMessage(
        out MSG message,
        IntPtr window,
        uint minimumMessage,
        uint maximumMessage);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TranslateMessage(ref MSG message);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref MSG message);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostThreadMessage(
        uint threadId,
        uint message,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PeekMessage(
        out MSG message,
        IntPtr window,
        uint minimumMessage,
        uint maximumMessage,
        uint removeMessage);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string moduleName);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
}
