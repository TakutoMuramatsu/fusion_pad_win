using System.Diagnostics;

namespace FusionPadWin.utils;

internal static class GestureDebugLogger {
    [Conditional("DEBUG")]
    public static void Log(string message){
        Logger.Log("Fusion gesture: " + message);
    }
}
