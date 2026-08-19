using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Microsoft.Win32;
using Microsoft.Win32.TaskScheduler;

namespace FusionPadWin.utils;

public static class StartupManager
{
    private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunRegistryValueName = "fusion_pad_win";


    public static void EnableElevatedStartup()
    {
        _ = DisableUnelevatedStartup();

        Logger.Log("Enabling elevated startup task...");

        using TaskService taskService = new TaskService();
        TaskFolder folder = taskService.RootFolder.CreateFolder("FusionPadWin", null, false);
        folder.AllTasks.ToList().ForEach(task => folder.DeleteTask(task.Name, false));

        TaskDefinition taskDefinition = taskService.NewTask();
        taskDefinition.RegistrationInfo.Description = "Starting fusion_pad_win on system startup with elevated privileges.";
        taskDefinition.RegistrationInfo.Author = "Takuto Muramatsu and fusion_pad_win contributors";
        taskDefinition.Principal.RunLevel = TaskRunLevel.Highest;
        taskDefinition.Settings.DisallowStartIfOnBatteries = false;
        taskDefinition.Settings.StopIfGoingOnBatteries = false;
        taskDefinition.Settings.IdleSettings.StopOnIdleEnd = false;
        taskDefinition.Settings.ExecutionTimeLimit = TimeSpan.Zero;
        taskDefinition.Settings.AllowHardTerminate = false;
        taskDefinition.Settings.Priority = ProcessPriorityClass.High;

        LogonTrigger logonTrigger = new LogonTrigger();
        taskDefinition.Triggers.Add(logonTrigger);

        ExecAction execAction = new ExecAction(Utils.GetAppPath(), "");
        taskDefinition.Actions.Add(execAction);

        folder.RegisterTaskDefinition(
            "Run on Startup", // Task name
            taskDefinition,
            TaskCreation.CreateOrUpdate,
            null, // User credentials (null for current user)
            null, // User account password
            TaskLogonType.InteractiveToken);
    }
    public static void DisableElevatedStartup()
    {
        Logger.Log("Disabling elevated startup task...");

        using TaskService taskService = new TaskService();
        TaskFolder folder = taskService.RootFolder.CreateFolder("FusionPadWin", null, false);
        folder.AllTasks.ToList().ForEach(task => folder.DeleteTask(task.Name, false));
        taskService.RootFolder.DeleteFolder("FusionPadWin", false);
    }
    public static bool IsElevatedStartupOn()
    {
        using TaskService taskService = new TaskService();
        return taskService.RootFolder.SubFolders.Any(folder => folder.Name == "FusionPadWin" && folder.Tasks.Count != 0);
    }


    public static Task<bool> EnableUnelevatedStartup()
    {
        Logger.Log("Enabling unelevated startup through HKCU Run...");

        try
        {
            using RegistryKey runKey = Registry.CurrentUser.CreateSubKey(RunRegistryPath, true);
            runKey.SetValue(
                RunRegistryValueName,
                $"\"{Utils.GetAppPath()}\" --startup",
                RegistryValueKind.String);
            return System.Threading.Tasks.Task.FromResult(true);
        }
        catch (Exception exception)
        {
            Logger.Log("Could not enable unelevated startup: " + exception);
            return System.Threading.Tasks.Task.FromResult(false);
        }
    }

    public static Task<bool> DisableUnelevatedStartup()
    {
        Logger.Log("Disabling unelevated startup through HKCU Run...");

        try
        {
            using RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true);
            runKey?.DeleteValue(RunRegistryValueName, false);
            return System.Threading.Tasks.Task.FromResult(true);
        }
        catch (Exception exception)
        {
            Logger.Log("Could not disable unelevated startup: " + exception);
            return System.Threading.Tasks.Task.FromResult(false);
        }
    }

    public static Task<StartupTaskState> GetUnelevatedStartupStatus()
    {
        try
        {
            using RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false);
            string command = runKey?.GetValue(RunRegistryValueName) as string;
            return System.Threading.Tasks.Task.FromResult(string.IsNullOrWhiteSpace(command)
                ? StartupTaskState.Disabled
                : StartupTaskState.Enabled);
        }
        catch (Exception exception)
        {
            Logger.Log("Could not read unelevated startup status: " + exception);
            return System.Threading.Tasks.Task.FromResult(StartupTaskState.Disabled);
        }
    }
}
