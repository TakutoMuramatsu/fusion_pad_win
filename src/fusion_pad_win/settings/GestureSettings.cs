namespace FusionPadWin.settings;

/// <summary>
/// Raw touchpad coordinates are device units, so these values may need tuning for a
/// particular touchpad. Keeping them together makes that tuning deliberately small.
/// </summary>
public static class GestureSettings {
    public const double DefaultPanSensitivity = 0.35;
    public const double DefaultOrbitSensitivity = 0.25;
    public const double DefaultZoomSensitivity = 0.75;

    public const float GestureStartThreshold = 40.0f;
    public const float PinchStartThreshold = 28.0f;
    public const float PinchReleaseThreshold = 0.5f;
    public const float PinchDominanceRatio = 1.35f;

    public const bool DefaultInvertPanX = false;
    public const bool DefaultInvertPanY = false;
    public const bool DefaultInvertOrbitX = false;
    public const bool DefaultInvertOrbitY = false;
    public const bool DefaultInvertZoom = false;

    public const float WheelStep = 24.0f;
    public const int WheelDelta = 120;
    public const int GestureTimeoutMs = 120;

    // Windows may continue emitting touchpad wheel messages after the contacts
    // have been lifted. Keep the first window short to avoid affecting a physical
    // mouse, then extend it only while same-direction inertia actually continues.
    public const int NativeWheelInertiaInitialWindowMs = 180;
    public const int NativeWheelInertiaQuietWindowMs = 110;
    public const int NativeWheelInertiaMaximumWindowMs = 1200;

    // Windows can defer WM_MOUSEHWHEEL until after the contacts disappear, and
    // horizontal momentum is commonly delivered at a lower cadence than vertical
    // wheel input. These wider values apply only after a predominantly horizontal
    // Pan/Orbit gesture over Fusion.
    public const double NativeHorizontalInertiaDominanceRatio = 0.75;
    public const int NativeHorizontalInertiaInitialWindowMs = 420;
    public const int NativeHorizontalInertiaQuietWindowMs = 220;
    public const int NativeHorizontalInertiaMaximumWindowMs = 2200;
}
