using System.Timers;
using Windows.ApplicationModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using FusionPadWin.utils;

namespace FusionPadWin.settings;

public sealed partial class AppSettings{
    private readonly Timer _timer = new(1000);
    private bool _runAtStartupLastValue;

    public AppSettings(){
        InitializeComponent();

        ElevatedStatus.Title = Utils.IsAppRunningAsAdministrator()
            ? "現在、管理者権限で実行しています。"
            : "現在、通常の権限で実行しています。";
        if(Utils.IsAppRunningAsAdministrator()) ElevatedStatus.Severity = InfoBarSeverity.Success;

        UpdateStartupStatus();

        _timer.Elapsed += (_, _) => {
            if(!App.SettingsData.RunElevated) DispatcherQueue.TryEnqueue(UpdateStartupStatus);
        };
        _timer.AutoReset = true;
        _timer.Start();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e){
        base.OnNavigatedFrom(e);
        _timer.Stop();
    }

    private bool DoRunAtStartup {
        get => RunAtStartup.IsOn;
        set{
            Logger.Log("Set DoRunAtStartup : " + value + " (last value : " + _runAtStartupLastValue + ")");
            _runAtStartupLastValue = value;
            if(RunAtStartup.IsOn != value) RunAtStartup.IsOn = value;
        }
    }

    private void RunAtStartup_Toggled(object sender, RoutedEventArgs e){
        if(DoRunAtStartup == _runAtStartupLastValue) return;
        Logger.Log("RunAtStartup_Toggled : " + DoRunAtStartup);

        if(App.SettingsData.RunElevated){
            if(DoRunAtStartup){
                if(!Utils.IsAppRunningAsAdministrator()){
                    DoRunAtStartup = false;
                    App.RestartElevated(SettingsData.StartupActionType.ENABLE_ELEVATED_STARTUP);
                    return;
                }

                StartupManager.EnableElevatedStartup();
            } else{
                if(!Utils.IsAppRunningAsAdministrator()){
                    DoRunAtStartup = true;
                    App.RestartElevated(SettingsData.StartupActionType.DISABLE_ELEVATED_STARTUP);
                    return;
                }

                StartupManager.DisableElevatedStartup();
                _ = StartupManager.DisableUnelevatedStartup();
            }

            UpdateStartupStatus();
        } else if(DoRunAtStartup){
            StartupManager.EnableUnelevatedStartup()
                .ContinueWith(_ => DispatcherQueue.TryEnqueue(UpdateStartupStatus));
        } else{
            StartupManager.DisableUnelevatedStartup()
                .ContinueWith(_ => DispatcherQueue.TryEnqueue(UpdateStartupStatus));
        }
    }

    private void UpdateStartupStatus(){
        bool turnOnStartupToggle = true;
        bool disableStartupToggle = false;

        if(App.SettingsData.RunElevated){
            ElevatedStartupInformation.Visibility = Visibility.Visible;
            if(StartupManager.IsElevatedStartupOn()){
                Logger.Log("UpdateStartupStatus : Elevated startup is on");
                StartupStatus.Title = Utils.IsAppRunningAsAdministrator()
                    ? "管理者権限で自動起動するよう設定されています。"
                    : "管理者権限で自動起動するよう設定されています。無効化には管理者権限での再起動が必要です。";
                StartupStatus.Severity = InfoBarSeverity.Success;
            } else{
                Logger.Log("UpdateStartupStatus : Elevated startup is off");
                StartupStatus.Title = Utils.IsAppRunningAsAdministrator()
                    ? "自動起動は無効です。ここから管理者権限での自動起動を有効にできます。"
                    : "自動起動は無効です。有効化するには管理者権限でアプリを再起動します。";
                StartupStatus.Severity = Utils.IsAppRunningAsAdministrator()
                    ? InfoBarSeverity.Informational
                    : InfoBarSeverity.Warning;
                turnOnStartupToggle = false;
            }

            DoRunAtStartup = turnOnStartupToggle;
            RunAtStartup.IsEnabled = true;
            return;
        }

        ElevatedStartupInformation.Visibility = Visibility.Collapsed;
        StartupManager.GetUnelevatedStartupStatus().ContinueWith(task => {
            DispatcherQueue.TryEnqueue(() => {
                switch(task.Result){
                    case StartupTaskState.Enabled:
                        StartupStatus.Title = "Windows 起動時に自動起動します。";
                        StartupStatus.Severity = InfoBarSeverity.Success;
                        break;
                    case StartupTaskState.Disabled:
                        StartupStatus.Title = "自動起動は無効です。";
                        StartupStatus.Severity = InfoBarSeverity.Informational;
                        turnOnStartupToggle = false;
                        break;
                    case StartupTaskState.DisabledByUser:
                        StartupStatus.Title =
                            "Windows の［スタートアップ アプリ］で無効にされています。Windows 設定から有効にしてください。";
                        StartupStatus.Severity = InfoBarSeverity.Warning;
                        turnOnStartupToggle = false;
                        disableStartupToggle = true;
                        break;
                    case StartupTaskState.EnabledByPolicy:
                        StartupStatus.Title = "グループポリシーによって自動起動が有効になっています。";
                        StartupStatus.Severity = InfoBarSeverity.Warning;
                        turnOnStartupToggle = false;
                        break;
                    case StartupTaskState.DisabledByPolicy:
                        StartupStatus.Title = "グループポリシーによって自動起動が無効になっています。";
                        StartupStatus.Severity = InfoBarSeverity.Error;
                        turnOnStartupToggle = false;
                        disableStartupToggle = true;
                        break;
                }

                DoRunAtStartup = turnOnStartupToggle;
                RunAtStartup.IsEnabled = !disableStartupToggle;
            });
        });
    }

    private void RunElevated_Toggled(object sender, RoutedEventArgs e){
        if(App.SettingsData.RunElevated == RunElevated.IsOn) return;
        Logger.Log("RunElevated_Toggled : " + RunElevated.IsOn);
        App.SettingsData.RunElevated = RunElevated.IsOn;

        if(!Utils.IsAppRunningAsAdministrator()){
            Logger.Log("RunElevated_Toggled : Restarting elevated");
            if(RunElevated.IsOn){
                if(DoRunAtStartup){
                    Logger.Log("RunElevated_Toggled : Restarting elevated to enable startup");
                    SetRunElevatedProperty(false);

                    if(!App.RestartElevated(SettingsData.StartupActionType.ENABLE_ELEVATED_RUN_WITH_STARTUP)){
                        StartupManager.DisableUnelevatedStartup()
                            .ContinueWith(_ => DispatcherQueue.TryEnqueue(UpdateStartupStatus));
                        RunElevated.IsOn = true;
                    }
                } else{
                    App.SettingsData.save();
                    App.RestartElevated();
                }
            } else if(DoRunAtStartup){
                Logger.Log("RunElevated_Toggled : Restarting elevated to disable startup");
                SetRunElevatedProperty(true);
                RunElevated.IsOn = true;
                App.RestartElevated(SettingsData.StartupActionType.DISABLE_ELEVATED_RUN_WITH_STARTUP);
            }
        } else if(DoRunAtStartup){
            if(RunElevated.IsOn){
                StartupManager.DisableUnelevatedStartup()
                    .ContinueWith(_ => DispatcherQueue.TryEnqueue(UpdateStartupStatus));
                StartupManager.EnableElevatedStartup();
            } else{
                StartupManager.DisableElevatedStartup();
                StartupManager.EnableUnelevatedStartup()
                    .ContinueWith(_ => DispatcherQueue.TryEnqueue(UpdateStartupStatus));
            }
        }

        UpdateStartupStatus();
    }

    public bool RunElevatedProperty {
        get => App.SettingsData.RunElevated;
        set => App.SettingsData.RunElevated = value;
    }

    private void SetRunElevatedProperty(bool value){
        App.SettingsData.RunElevated = value;
        RunElevatedProperty = value;
    }
}
