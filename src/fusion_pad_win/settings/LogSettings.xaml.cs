using System;
using System.Diagnostics;
using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using FusionPadWin.utils;
using KnownFolders = FusionPadWin.utils.KnownFolders;

namespace FusionPadWin.settings;

public sealed partial class LogSettings {
    private bool _initializing = true;

    public LogSettings(){
        InitializeComponent();
        RecordLogs.IsOn = App.SettingsData.RecordLogs;
        LogFolderPath.Text = Logger.GetLogDirectory();
        _initializing = false;
    }

    private void RecordLogs_Toggled(object sender, RoutedEventArgs e){
        if(_initializing) return;

        App.SettingsData.RecordLogs = RecordLogs.IsOn;
        App.SettingsData.save();
        Logger.LogDiagnostic(RecordLogs.IsOn
            ? "Detailed gesture logging enabled"
            : "Detailed gesture logging disabled");
    }

    private async void ExportLogs_Click(object sender, RoutedEventArgs e){
        try{
            string fileName = $"fusion_pad_win-logs-{DateTime.Now:yyyyMMdd-HHmmss}.txt";
            string path = Path.Combine(KnownFolders.GetPath(KnownFolder.Downloads), fileName);
            await Logger.ExportLogsAsync(path);

            ExportStatus.Title = "ログを書き出しました";
            ExportStatus.Message = path;
            ExportStatus.Severity = InfoBarSeverity.Success;
            ExportStatus.IsOpen = true;
        } catch(Exception exception){
            Logger.LogCritical("Failed to export diagnostic logs.", exception);
            ExportStatus.Title = "ログを書き出せませんでした";
            ExportStatus.Message = exception.Message;
            ExportStatus.Severity = InfoBarSeverity.Error;
            ExportStatus.IsOpen = true;
        }
    }

    private void OpenLogFolder_Click(object sender, RoutedEventArgs e){
        try{
            Directory.CreateDirectory(Logger.GetLogDirectory());
            Process.Start(new ProcessStartInfo{
                FileName = Logger.GetLogDirectory(),
                UseShellExecute = true
            });
        } catch(Exception exception){
            Logger.LogCritical("Failed to open the log directory.", exception);
            ExportStatus.Title = "ログフォルダーを開けませんでした";
            ExportStatus.Message = exception.Message;
            ExportStatus.Severity = InfoBarSeverity.Error;
            ExportStatus.IsOpen = true;
        }
    }
}
