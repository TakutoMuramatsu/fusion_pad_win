using System.Collections.Concurrent;
using System.Diagnostics;
using Windows.Storage;

namespace FusionPadWin.utils;

using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public class Logger
{
    private static readonly ConcurrentQueue<string> _logMessages = new();
    private static readonly int _maxLogCount = 10000;
    private static readonly object _criticalLogLock = new();
    private static readonly object _statusLogLock = new();

    [Conditional("DEBUG")]
    public static void Log(string message)
    {
        Debug.WriteLine(message);
        if (App.SettingsData != null && !App.SettingsData.RecordLogs)
        {
            return;
        }

        string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        string logEntry = $"[{timestamp}] {message}";

        if (_logMessages.Count >= _maxLogCount)
        {
            _logMessages.TryDequeue(out _);
        }
        _logMessages.Enqueue(logEntry);
    }

    /// <summary>
    /// Records low-frequency gesture lifecycle events in Release builds when the
    /// user explicitly enables diagnostic logging. Never use this for frame data.
    /// </summary>
    public static void LogDiagnostic(string message)
    {
        if (App.SettingsData?.RecordLogs != true) return;

        string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        if (_logMessages.Count >= _maxLogCount) _logMessages.TryDequeue(out _);
        _logMessages.Enqueue($"[{timestamp}] {message}");
    }

    /// <summary>
    /// Persists fatal startup/runtime failures in Release builds as well as Debug
    /// builds. This is intentionally separate from the high-frequency gesture log.
    /// </summary>
    public static void LogCritical(string message, Exception exception = null)
    {
        try
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "fusion_pad_win");
            Directory.CreateDirectory(directory);

            string logPath = Path.Combine(directory, "fusion_pad_win-error.log");
            string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}{Environment.NewLine}";
            if (exception != null) entry += exception + Environment.NewLine;

            lock (_criticalLogLock)
            {
                File.AppendAllText(logPath, entry, Encoding.UTF8);
            }
            Debug.WriteLine(entry);
        }
        catch
        {
            // Error reporting must never become another startup failure.
        }
    }

    public static void StartStatusSession()
    {
        try
        {
            string directory = GetLogDirectory();
            Directory.CreateDirectory(directory);
            string header = $"fusion_pad_win startup status - {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}{Environment.NewLine}";
            lock (_statusLogLock)
            {
                File.WriteAllText(Path.Combine(directory, "fusion_pad_win-status.log"), header, Encoding.UTF8);
            }
        }
        catch
        {
            // Status logging must never prevent the app from starting.
        }
    }

    public static void LogStatus(string message)
    {
        try
        {
            string directory = GetLogDirectory();
            Directory.CreateDirectory(directory);
            string entry = $"[{DateTime.Now:HH:mm:ss.fff}] {message}{Environment.NewLine}";
            lock (_statusLogLock)
            {
                File.AppendAllText(Path.Combine(directory, "fusion_pad_win-status.log"), entry, Encoding.UTF8);
            }
        }
        catch
        {
            // Status logging must never prevent the app from operating.
        }
    }

    public static string GetLogDirectory()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "fusion_pad_win");
    }

    public static async Task ExportLogsAsync(string path)
    {
        StringBuilder output = new();
        output.AppendLine($"fusion_pad_win diagnostic export - {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
        output.AppendLine();

        foreach (string fileName in new[] { "fusion_pad_win-status.log", "fusion_pad_win-error.log" })
        {
            string sourcePath = Path.Combine(GetLogDirectory(), fileName);
            output.AppendLine($"===== {fileName} =====");
            output.AppendLine(File.Exists(sourcePath) ? await File.ReadAllTextAsync(sourcePath) : "(not found)");
        }

        output.AppendLine("===== gesture diagnostics =====");
        foreach (string entry in _logMessages) output.AppendLine(entry);
        await File.WriteAllTextAsync(path, output.ToString(), Encoding.UTF8);
    }
}
