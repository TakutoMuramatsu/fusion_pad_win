using System;
using System.Collections.Generic;
using System.Threading;
using FusionPadWin.settings;
using FusionPadWin.utils;
using FusionPadWin.windows;

namespace FusionPadWin.gestures;

/// <summary>
/// Converts exactly two Precision Touchpad contacts into Fusion's standard mouse
/// navigation input. A mode is selected after the start dead zone and remains locked
/// until contact release, identity change, foreground loss, cancellation, or timeout.
/// </summary>
public sealed class FusionTouchpadGesture : IDisposable {
    private const int VK_SHIFT = 0x10;

    private readonly object _stateLock = new();
    private readonly Timer _timeoutTimer;
    private readonly FusionMouseWheelHook _mouseWheelHook;
    private readonly FrozenCursorOverlay _frozenCursorOverlay;

    private GestureState _state = GestureState.Idle;
    private bool _tracking;
    private bool _nativePassthroughTracking;
    private bool _middleButtonDown;
    private bool _cursorSuppressed;
    private bool _disposed;
    private int _cursorVisibilityAdjustments;
    private IntMousePoint _cursorAnchor;
    private int _reportedGestureTimeout;
    private int _firstContactId;
    private int _secondContactId;
    private double _startCenterX;
    private double _startCenterY;
    private double _startDistance;
    private double _previousCenterX;
    private double _previousCenterY;
    private double _previousDistance;
    private double _wheelAccumulator;
    private long _lastInputTick;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    public FusionTouchpadGesture(FusionMouseWheelHook mouseWheelHook){
        _mouseWheelHook = mouseWheelHook;
        _frozenCursorOverlay = new FrozenCursorOverlay();
        _timeoutTimer = new Timer(
            OnTimeoutTimer,
            null,
            Timeout.Infinite,
            Timeout.Infinite);
    }

    public GestureState State {
        get {
            lock(_stateLock) return _state;
        }
    }

    public void OnTouchpadContact(IReadOnlyList<TouchpadContact> contacts, long elapsedMilliseconds){
        lock(_stateLock){
            if(_disposed) return;

            bool fusionForeground = FusionDetector.TryGetFusionForegroundWindow(out IntPtr fusionWindow);
            GestureDebugLogger.Log($"Fusion foreground: {fusionForeground}");
            GestureDebugLogger.Log($"finger count: {contacts.Count}");

            if(!fusionForeground){
                EndCurrentGestureCore("Fusion lost foreground");
                return;
            }

            if(contacts.Count != 2){
                EndCurrentGestureCore("finger count changed");
                return;
            }

            if(_nativePassthroughTracking){
                if(elapsedMilliseconds > GestureSettings.GestureTimeoutMs){
                    EndCurrentGestureCore("native pass-through input gap");
                } else{
                    Volatile.Write(ref _lastInputTick, Environment.TickCount64);
                    return;
                }
            }

            if(elapsedMilliseconds > GestureSettings.GestureTimeoutMs){
                EndCurrentGestureCore("input gap exceeded gesture timeout");
            }

            OrderContacts(contacts[0], contacts[1], out TouchpadContact first, out TouchpadContact second);

            if(_tracking &&
               (first.ContactId != _firstContactId || second.ContactId != _secondContactId)){
                EndCurrentGestureCore("contact identity changed");
            }

            if(!_tracking && !FusionViewportDetector.ShouldConvertGesture(fusionWindow)){
                BeginNativePassthrough();
                return;
            }

            // Start suppressing Windows' duplicate native wheel as soon as exactly
            // two contacts are present, including while still inside the dead zone.
            _mouseWheelHook.BeginOrRefreshGesture(fusionWindow);

            double centerX = ((double) first.X + second.X) / 2.0;
            double centerY = ((double) first.Y + second.Y) / 2.0;
            double fingerDeltaX = (double) second.X - first.X;
            double fingerDeltaY = (double) second.Y - first.Y;
            double distance = Math.Sqrt(fingerDeltaX * fingerDeltaX + fingerDeltaY * fingerDeltaY);

            if(!_tracking){
                BeginTracking(first.ContactId, second.ContactId, centerX, centerY, distance);
                LogFrame(first, second, centerX, centerY, 0, 0, distance, 0, 0, 0, IsShiftPressed());
                return;
            }

            // A volatile timestamp is sufficient for the watchdog. Re-arming a
            // System.Threading.Timer on every 100+ Hz touchpad frame needlessly
            // contends with the timer queue and the gesture lock.
            Volatile.Write(ref _lastInputTick, Environment.TickCount64);

            double deltaCenterX = centerX - _previousCenterX;
            double deltaCenterY = centerY - _previousCenterY;
            double deltaDistance = distance - _previousDistance;
            double translationMagnitude = Math.Sqrt(
                deltaCenterX * deltaCenterX + deltaCenterY * deltaCenterY);
            double pinchMagnitude = Math.Abs(deltaDistance);
            bool shiftPressed = IsShiftPressed();

            if(_state == GestureState.Idle){
                double totalCenterX = centerX - _startCenterX;
                double totalCenterY = centerY - _startCenterY;
                double totalTranslation = Math.Sqrt(
                    totalCenterX * totalCenterX + totalCenterY * totalCenterY);
                double totalPinch = Math.Abs(distance - _startDistance);

                if(totalPinch >= GestureSettings.PinchStartThreshold &&
                   totalPinch > totalTranslation * GestureSettings.PinchDominanceRatio){
                    _state = GestureState.Zoom;
                    _wheelAccumulator = 0;
                    GestureDebugLogger.Log("GestureState: Zoom");
                    Logger.LogDiagnostic("Gesture started: Zoom");
                } else if(totalTranslation >= GestureSettings.GestureStartThreshold){
                    _state = shiftPressed ? GestureState.Orbit : GestureState.Pan;
                    BeginCursorSuppression();
                    PressMiddleButton();
                    GestureDebugLogger.Log($"GestureState: {_state}");
                    Logger.LogDiagnostic($"Gesture started: {_state}");
                }
            }

            UpdatePanOrbitMode(shiftPressed);
            if(_state == GestureState.Pan || _state == GestureState.Orbit){
                KeepCursorSuppressed();
            }

            switch(_state){
                case GestureState.Pan:
                    MoveForPanOrOrbit(
                        deltaCenterX,
                        deltaCenterY,
                        (float) App.SettingsData.PanSensitivity,
                        App.SettingsData.InvertPanX,
                        App.SettingsData.InvertPanY);
                    break;
                case GestureState.Orbit:
                    MoveForPanOrOrbit(
                        deltaCenterX,
                        deltaCenterY,
                        (float) App.SettingsData.OrbitSensitivity,
                        App.SettingsData.InvertOrbitX,
                        App.SettingsData.InvertOrbitY);
                    break;
                case GestureState.Zoom:
                    AccumulateZoom(deltaDistance);
                    break;
            }

            if(_state == GestureState.Pan || _state == GestureState.Orbit){
                KeepCursorSuppressed();
            }

            LogFrame(first, second, centerX, centerY, deltaCenterX, deltaCenterY,
                distance, deltaDistance, translationMagnitude, pinchMagnitude, shiftPressed);

            _previousCenterX = centerX;
            _previousCenterY = centerY;
            _previousDistance = distance;
        }
    }

    public void EndCurrentGesture(string reason = "cancelled"){
        lock(_stateLock){
            if(_disposed) return;
            EndCurrentGestureCore(reason);
        }
    }

    public void Dispose(){
        lock(_stateLock){
            if(_disposed) return;
            EndCurrentGestureCore("application exit");
            _disposed = true;
            _timeoutTimer.Dispose();
            _frozenCursorOverlay.Dispose();
        }
    }

    private void BeginTracking(
        int firstContactId,
        int secondContactId,
        double centerX,
        double centerY,
        double distance){
        _tracking = true;
        _state = GestureState.Idle;
        _firstContactId = firstContactId;
        _secondContactId = secondContactId;
        _startCenterX = centerX;
        _startCenterY = centerY;
        _startDistance = distance;
        _previousCenterX = centerX;
        _previousCenterY = centerY;
        _previousDistance = distance;
        _wheelAccumulator = 0;
        MouseOperations.ResetRelativeMovementRemainder();
        Volatile.Write(ref _lastInputTick, Environment.TickCount64);
        _timeoutTimer.Change(GestureSettings.GestureTimeoutMs, Timeout.Infinite);
        GestureDebugLogger.Log("GestureState: Idle (tracking two contacts)");
    }

    private void BeginNativePassthrough(){
        // A previous viewport gesture may still have a short inertia tail armed.
        // Clear it before allowing this native scroll gesture through.
        _mouseWheelHook.EndGesture(false);
        _nativePassthroughTracking = true;
        Volatile.Write(ref _lastInputTick, Environment.TickCount64);
        _timeoutTimer.Change(GestureSettings.GestureTimeoutMs, Timeout.Infinite);
        GestureDebugLogger.Log("GestureState: native Windows pass-through");
        Logger.LogDiagnostic("Gesture started: native Windows pass-through");
    }

    private void EndCurrentGestureCore(string reason){
        _timeoutTimer.Change(Timeout.Infinite, Timeout.Infinite);

        // Windows Precision Touchpad scrolling can keep producing momentum wheel
        // events after the HID contacts disappear. Only natural contact endings
        // retain a narrow suppression tail; focus loss, shutdown, and exceptional
        // cancellation clear the hook immediately.
        bool hadTrackedGesture = _tracking ||
                                 _state != GestureState.Idle ||
                                 _middleButtonDown;
        bool naturalContactEnding = IsNaturalContactEnding(reason);
        bool horizontalPanOrOrbitEnding =
            naturalContactEnding &&
            (_state == GestureState.Pan || _state == GestureState.Orbit) &&
            IsPredominantlyHorizontalTranslation();
        if(hadTrackedGesture){
            _mouseWheelHook.EndGesture(
                _state != GestureState.Idle && naturalContactEnding,
                horizontalPanOrOrbitEnding);
        } else if(!naturalContactEnding){
            // Repeated one-finger/released frames must not cancel an already armed
            // inertia tail, but focus loss and shutdown must always clear it.
            _mouseWheelHook.EndGesture(false);
        }

        if((reason == "gesture timeout" || reason == "input gap exceeded gesture timeout") &&
           Interlocked.Exchange(ref _reportedGestureTimeout, 1) == 0){
            Logger.LogStatus($"Gesture timeout observed: {reason}");
        }

        ReleaseMiddleButton();
        EndCursorSuppression();

        if(_tracking || _state != GestureState.Idle){
            GestureDebugLogger.Log($"Gesture ended: {reason}");
            Logger.LogDiagnostic($"Gesture ended: state={_state}, reason={reason}");
        } else if(_nativePassthroughTracking){
            GestureDebugLogger.Log($"Native pass-through ended: {reason}");
        }

        _tracking = false;
        _nativePassthroughTracking = false;
        _state = GestureState.Idle;
        _wheelAccumulator = 0;
        Volatile.Write(ref _lastInputTick, 0);
        MouseOperations.ResetRelativeMovementRemainder();
    }

    private static bool IsNaturalContactEnding(string reason){
        return reason == "finger count changed" ||
               reason == "gesture timeout" ||
               reason == "input gap exceeded gesture timeout" ||
               reason == "contact identity changed";
    }

    private bool IsPredominantlyHorizontalTranslation(){
        double horizontalTravel = Math.Abs(_previousCenterX - _startCenterX);
        double verticalTravel = Math.Abs(_previousCenterY - _startCenterY);
        bool horizontal = horizontalTravel >= GestureSettings.GestureStartThreshold &&
                          horizontalTravel >= verticalTravel *
                          GestureSettings.NativeHorizontalInertiaDominanceRatio;
        if(horizontal){
            GestureDebugLogger.Log(
                $"Horizontal inertia expected: X={horizontalTravel:F2}, Y={verticalTravel:F2}");
        }
        return horizontal;
    }

    private void PressMiddleButton(){
        if(_middleButtonDown) return;

        MouseOperations.MouseClick(MouseOperations.MOUSEEVENTF_MIDDLEDOWN);
        _middleButtonDown = true;
        GestureDebugLogger.Log("MMB DOWN");
    }

    private void ReleaseMiddleButton(){
        if(!_middleButtonDown) return;

        MouseOperations.MouseClick(MouseOperations.MOUSEEVENTF_MIDDLEUP);
        _middleButtonDown = false;
        GestureDebugLogger.Log("MMB UP");
    }

    private void BeginCursorSuppression(){
        if(_cursorSuppressed || !MouseOperations.TryGetCursorPosition(out _cursorAnchor)) return;

        _frozenCursorOverlay.ShowAt(_cursorAnchor);
        _cursorVisibilityAdjustments = MouseOperations.HideCursorTemporarily();
        _cursorSuppressed = true;
        GestureDebugLogger.Log(
            $"Cursor visually frozen at X={_cursorAnchor.x}, Y={_cursorAnchor.y}");
    }

    private void KeepCursorSuppressed(){
        if(!_cursorSuppressed) return;
        MouseOperations.EnsureCursorHiddenTemporarily(ref _cursorVisibilityAdjustments);
    }

    private void EndCursorSuppression(){
        if(!_cursorSuppressed) return;

        // MMB is already up here, so restoring the screen position cannot produce
        // an inverse Pan/Orbit movement in Fusion. Never move the cursor after an
        // Alt+Tab or other foreground change; fusion_pad_win must not inject
        // movement into another application.
        if(FusionDetector.IsFusionForeground()){
            MouseOperations.RestoreCursorPosition(_cursorAnchor);
        }
        _frozenCursorOverlay.Hide();
        MouseOperations.RestoreCursorVisibility(_cursorVisibilityAdjustments);
        _cursorVisibilityAdjustments = 0;
        _cursorSuppressed = false;
        GestureDebugLogger.Log("Cursor position and visibility restored");
    }

    private void UpdatePanOrbitMode(bool shiftPressed){
        if(_state != GestureState.Pan && _state != GestureState.Orbit) return;

        GestureState desiredState = shiftPressed ? GestureState.Orbit : GestureState.Pan;
        if(_state == desiredState) return;

        // Fusion samples Shift when a middle-button drag starts. Releasing and
        // immediately re-pressing MMB at the current cursor position establishes
        // the new modifier combination without requiring finger release.
        ReleaseMiddleButton();
        _state = desiredState;
        PressMiddleButton();
        GestureDebugLogger.Log($"GestureState switched during drag: {_state}");
        Logger.LogDiagnostic($"Gesture switched during drag: {_state}");
    }

    private static void MoveForPanOrOrbit(
        double deltaX,
        double deltaY,
        float sensitivity,
        bool invertX,
        bool invertY){
        float x = (float) (deltaX * sensitivity * (invertX ? -1 : 1));
        float y = (float) (deltaY * sensitivity * (invertY ? -1 : 1));
        if(x != 0 || y != 0) MouseOperations.ShiftCursorPosition(x, y);
    }

    private void AccumulateZoom(double deltaDistance){
        if(Math.Abs(deltaDistance) < GestureSettings.PinchReleaseThreshold) return;

        double direction = App.SettingsData.InvertZoom ? -1.0 : 1.0;
        _wheelAccumulator += deltaDistance * App.SettingsData.ZoomSensitivity * direction;
        GestureDebugLogger.Log($"Wheel accumulator: {_wheelAccumulator:F2}");

        int wheelSteps = (int) (_wheelAccumulator / GestureSettings.WheelStep);
        if(wheelSteps == 0) return;

        // A fast pinch can cross several wheel steps in one HID report. Emit one
        // proportional wheel input instead of queuing many individual events that
        // Fusion would replay later.
        int wheelDelta = wheelSteps * GestureSettings.WheelDelta;
        MouseOperations.SendMouseWheel(wheelDelta);
        _wheelAccumulator -= wheelSteps * GestureSettings.WheelStep;
        GestureDebugLogger.Log($"Wheel delta: {wheelDelta}");
    }

    private void OnTimeoutTimer(object state){
        lock(_stateLock){
            if(_disposed || (!_tracking && !_nativePassthroughTracking)) return;

            long elapsed = Environment.TickCount64 - Volatile.Read(ref _lastInputTick);
            if(elapsed >= GestureSettings.GestureTimeoutMs){
                EndCurrentGestureCore("gesture timeout");
                return;
            }

            int remaining = Math.Max(1, GestureSettings.GestureTimeoutMs - (int) elapsed);
            _timeoutTimer.Change(remaining, Timeout.Infinite);
        }
    }

    private static bool IsShiftPressed(){
        return (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;
    }

    private static void OrderContacts(
        TouchpadContact left,
        TouchpadContact right,
        out TouchpadContact first,
        out TouchpadContact second){
        if(left.ContactId <= right.ContactId){
            first = left;
            second = right;
        } else{
            first = right;
            second = left;
        }
    }

    private void LogFrame(
        TouchpadContact first,
        TouchpadContact second,
        double centerX,
        double centerY,
        double deltaCenterX,
        double deltaCenterY,
        double distance,
        double deltaDistance,
        double translationMagnitude,
        double pinchMagnitude,
        bool shiftPressed){
        GestureDebugLogger.Log($"finger 1: ID={first.ContactId}, X={first.X}, Y={first.Y}");
        GestureDebugLogger.Log($"finger 2: ID={second.ContactId}, X={second.X}, Y={second.Y}");
        GestureDebugLogger.Log($"center: X={centerX:F2}, Y={centerY:F2}");
        GestureDebugLogger.Log($"center delta: X={deltaCenterX:F2}, Y={deltaCenterY:F2}");
        GestureDebugLogger.Log($"finger distance: {distance:F2}, delta: {deltaDistance:F2}");
        GestureDebugLogger.Log($"translation magnitude: {translationMagnitude:F2}");
        GestureDebugLogger.Log($"pinch magnitude: {pinchMagnitude:F2}");
        GestureDebugLogger.Log($"Shift pressed: {shiftPressed}");
        GestureDebugLogger.Log($"GestureState: {_state}");
    }
}
