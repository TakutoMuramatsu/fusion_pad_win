using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using Microsoft.UI.Dispatching;
using FusionPadWin.settings;
using FusionPadWin.touchpad;
using FusionPadWin.utils;

namespace FusionPadWin;

public partial class App {

    public readonly DispatcherQueue DispatcherQueue;

    public static App Instance;
    public static SettingsData SettingsData;
    public static SettingsWindow SettingsWindow;

    public HandlerWindow HandlerWindow;

    public App(){
        Instance = this;
        UnhandledException += (_, args) => {
            HandlerWindow?.EndCurrentGesture("unhandled UI exception");
            Logger.LogCritical("Unhandled UI exception.", args.Exception);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => {
            HandlerWindow?.EndCurrentGesture("unhandled exception");
            Logger.LogCritical(
                "Unhandled application exception.",
                args.ExceptionObject as Exception ?? new Exception(args.ExceptionObject?.ToString()));
        };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => HandlerWindow?.EndCurrentGesture("process exit");
        DispatcherQueue = DispatcherQueue.GetForCurrentThread();
        SettingsData = SettingsData.load();

        if(SettingsData.RunElevated && !Utils.IsAppRunningAsAdministrator()){
            if(RestartElevated()) return;
        }
        if(SettingsData.RunElevated && Utils.IsAppRunningAsAdministrator()){
            // Elevated startup uses Task Scheduler. Remove a stale HKCU Run value
            // left by an installer upgrade so Windows does not launch two instances.
            _ = StartupManager.DisableUnelevatedStartup();
        }
        Logger.Log("Starting fusion_pad_win...");
        InitializeComponent();
        Logger.LogStatus("WinUI application initialized.");

        bool openApplicationSettings = false;
        Logger.Log("StartupAction: " + SettingsData.StartupAction);
        if(SettingsData.StartupAction != SettingsData.StartupActionType.NONE){
            if(Utils.IsAppRunningAsAdministrator()){
                openApplicationSettings = true;
                switch(SettingsData.StartupAction){
                    case SettingsData.StartupActionType.ENABLE_ELEVATED_RUN_WITH_STARTUP :
                        StartupManager.EnableElevatedStartup();
                        SettingsData.RunElevated = true;
                        break;
                    case SettingsData.StartupActionType.DISABLE_ELEVATED_RUN_WITH_STARTUP :
                        StartupManager.DisableElevatedStartup();
                        _ = StartupManager.EnableUnelevatedStartup();
                        SettingsData.RunElevated = false;
                        break;
                    case SettingsData.StartupActionType.ENABLE_ELEVATED_STARTUP :
                        StartupManager.EnableElevatedStartup();
                        break;
                    case SettingsData.StartupActionType.DISABLE_ELEVATED_STARTUP :
                        StartupManager.DisableElevatedStartup();
                        _ = StartupManager.DisableUnelevatedStartup();
                        break;
                }
            }
            SettingsData.StartupAction = SettingsData.StartupActionType.NONE;
            SettingsData.save();
        }

        if(SettingsData.DidVersionChanged || openApplicationSettings){
            Logger.Log("First run detected, or StartupAction not NONE.");
            OpenSettingsWindow(openApplicationSettings);
            Utils.runOnMainThreadAfter(3000, () => HandlerWindow = new HandlerWindow(this));
        } else{
            HandlerWindow = new HandlerWindow(this);
        }
    }


    public void OpenSettingsWindow(bool openApplicationSettings = false){
        Logger.Log("Opening SettingsWindow...");
        SettingsWindow ??= new SettingsWindow(this, openApplicationSettings);
        SettingsWindow.Activate();
        Utils.FocusWindow(SettingsWindow);
    }

    public void OnClosePrefsWindow(){
        SettingsWindow = null;
    }

    public void Quit(){
        HandlerWindow?.EndCurrentGesture("application exit");
        HandlerWindow?.Close();
        SettingsWindow?.Close();
    }

    public static bool RestartElevated(SettingsData.StartupActionType startupActionType = SettingsData.StartupActionType.NONE){
        SettingsData.StartupAction = startupActionType;
        SettingsData.save();

        var path = Utils.GetElevatorPath();
        Logger.Log("Running the Elevator app at " + path);
        ProcessStartInfo processInfo = new ProcessStartInfo{
            Verb = "runas",
            UseShellExecute = true,
            FileName = path
        };

        try{
            Process.Start(processInfo);
        } catch(Win32Exception ex){
            // Probably the user canceled the UAC window,
            SettingsData.StartupAction = SettingsData.StartupActionType.NONE;
            SettingsData.save();
            Logger.Log(ex.ToString());
            return false;
        }
        // Close app
        Instance.Quit();
        // During initial startup HandlerWindow does not exist yet, so closing
        // windows alone leaves Application.Start's message loop alive. Exit after
        // the elevated launcher has started to avoid a windowless stale instance.
        Environment.Exit(0);
        return true;
    }

    public void OnTouchpadContact(IntPtr currentDevice, IReadOnlyList<TouchpadContact> contacts){
        SettingsWindow?.OnTouchpadContact(currentDevice, contacts);
    }
    public void OnTouchpadInitialized(){
        SettingsWindow?.OnTouchpadInitialized();
    }
}
