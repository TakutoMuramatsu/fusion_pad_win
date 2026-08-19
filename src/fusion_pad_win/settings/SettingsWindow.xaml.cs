using System;
using System.Collections.Generic;
using Windows.Graphics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using FusionPadWin.utils;

namespace FusionPadWin.settings;

public sealed partial class SettingsWindow {
    private readonly App _app;

    public SettingsWindow(App app, bool openApplicationSettings){
        _app = app;
        Logger.Log("Starting SettingsWindow...");

        InitializeComponent();
        AppWindow.Resize(new SizeInt32(1080, 760));

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBar);
        ConfigureTitleBarColors();

        NavigationView.SelectedItem = openApplicationSettings ? ApplicationSettings : FusionSetup;
    }

    private void ConfigureTitleBarColors(){
        var titleBar = AppWindow.TitleBar;
        titleBar.ButtonForegroundColor = Windows.UI.Color.FromArgb(255, 38, 59, 80);
        titleBar.ButtonHoverForegroundColor = Windows.UI.Color.FromArgb(255, 38, 59, 80);
        titleBar.ButtonHoverBackgroundColor = Windows.UI.Color.FromArgb(255, 210, 229, 245);
        titleBar.ButtonPressedForegroundColor = Windows.UI.Color.FromArgb(255, 255, 255, 255);
        titleBar.ButtonPressedBackgroundColor = Windows.UI.Color.FromArgb(255, 79, 126, 173);
        titleBar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(255, 93, 113, 133);
    }

    private void NavigationView_SelectionChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs e){
        if(ReferenceEquals(e.SelectedItem, FusionSetup)){
            sender.Header = "Fusion の設定";
            ContentFrame.Navigate(typeof(FusionSettings));
        } else if(ReferenceEquals(e.SelectedItem, Touchpad)){
            sender.Header = "タッチパッド";
            ContentFrame.Navigate(typeof(TouchpadSettings));
        } else if(ReferenceEquals(e.SelectedItem, ApplicationSettings)){
            sender.Header = "アプリ";
            ContentFrame.Navigate(typeof(AppSettings));
        } else if(ReferenceEquals(e.SelectedItem, Logs)){
            sender.Header = "ログ";
            ContentFrame.Navigate(typeof(LogSettings));
        } else if(ReferenceEquals(e.SelectedItem, About)){
            sender.Header = "About";
            ContentFrame.Navigate(typeof(OtherSettings));
        } else if(ReferenceEquals(e.SelectedItem, Licenses)){
            sender.Header = "ライセンス";
            ContentFrame.Navigate(typeof(LicenseSettings));
        }
    }

    private void Window_Closed(object sender, WindowEventArgs e){
        Logger.Log("Closing SettingsWindow, saving data...");
        App.SettingsData.save();

        // Navigating away stops the current settings page's background work.
        ContentFrame.Navigate(typeof(FusionSettings));
        _app.OnClosePrefsWindow();
    }

    // Kept for the existing touchpad callback contract. Settings no longer formats
    // every raw frame into UI text because that can add visible gesture latency.
    public void OnTouchpadContact(IntPtr currentDevice, IReadOnlyList<TouchpadContact> contacts){ }

    public void OnTouchpadInitialized(){
        if(ContentFrame.Content is TouchpadSettings touchpadSettings){
            touchpadSettings.OnTouchpadInitialized();
        }
    }
}
