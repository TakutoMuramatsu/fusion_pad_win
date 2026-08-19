using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.Windows.AppLifecycle;
using FusionPadWin.utils;
using Application = Microsoft.UI.Xaml.Application;
using Utils = FusionPadWin.utils.Utils;

namespace FusionPadWin;

public class Program {
    [STAThread]
    static Task<int> Main(string[] args){
        WinRT.ComWrappersSupport.InitializeComWrappers();

        (AppInstance existingInstance, bool existingInstanceIsAdmin) = FindExistingInstance();

        if(existingInstance != null){
            if(Utils.IsAppRunningAsAdministrator() && !existingInstanceIsAdmin && TerminateOldInstance(existingInstance.ProcessId)){
                Logger.Log("Unelevated instance found and killed. Starting the app");
                StartApp();
            } else{
                Logger.Log("Instance found, redirecting activation.");
                RedirectActivation(existingInstance);
            }
        } else{
            Logger.Log("No instance found, starting the app.");
            StartApp();
        }
        return Task.FromResult(0);
    }

    private static void RedirectActivation(AppInstance instance){
        AppActivationArguments args = AppInstance.GetCurrent().GetActivatedEventArgs();
        _ = instance.RedirectActivationToAsync(args);
    }

    private static void StartApp(){
        // Only the primary process owns the status log. Secondary launches are
        // used to reopen Settings and must not erase the active session log.
        Logger.StartStatusSession();
        Logger.LogStatus($"Executable: {Environment.ProcessPath}");

        AppInstance.FindOrRegisterForKey("FusionPadWin-SingleInstance-" + (Utils.IsAppRunningAsAdministrator() ? "Admin" : "User"));
        AppInstance.GetCurrent().Activated += OnActivated;

        Application.Start((p) => {
            var context = new DispatcherQueueSynchronizationContext(
                DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            try{
                new App();
            } catch(Exception ex){
                Logger.LogCritical("fusion_pad_win failed during startup.", ex);
                throw;
            }
        });
    }

    private static (AppInstance, bool) FindExistingInstance(){
        foreach(AppInstance appInstance in AppInstance.GetInstances()){
            if(appInstance.IsCurrent) continue;
            if(appInstance.Key.Equals("FusionPadWin-SingleInstance-User")){
                return (appInstance, false);
            }

            if(appInstance.Key.Equals("FusionPadWin-SingleInstance-Admin")){
                return (appInstance, true);
            }
        }

        return (null, false);
    }

    private static void OnActivated(object sender, AppActivationArguments args){
        (Application.Current as App)?.DispatcherQueue.TryEnqueue(() => { (Application.Current as App)?.OpenSettingsWindow(); });
    }

    private static bool TerminateOldInstance(uint processId){
        try{
            Process oldInstance = Process.GetProcessById((int) processId);
            oldInstance.Kill();
        } catch(Exception ex){
            Logger.Log(ex.ToString());
            return false;
        }

        return true;
    }
}
