using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Windows.Graphics;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using FusionPadWin.utils;
using WinRT.Interop;

namespace FusionPadWin.settings;

public sealed partial class SettingsWindow {
    private readonly App _app;

    public SettingsWindow(App app, bool openApplicationSettings){
        _app = app;
        Logger.Log("Starting SettingsWindow...");

        InitializeComponent();
        ResizeForCurrentDisplay();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBar);
        ConfigureTitleBarColors();

        NavigationView.SelectedItem = openApplicationSettings ? ApplicationSettings : FusionSetup;
    }

    private void ResizeForCurrentDisplay(){
        const double desiredWidthDip = 1060;
        const double desiredHeightDip = 720;
        const int workAreaMargin = 48;

        IntPtr windowHandle = WindowNative.GetWindowHandle(this);
        double scale = Math.Max(1.0, GetDpiForWindow(windowHandle) / 96.0);
        DisplayArea displayArea = DisplayArea.GetFromWindowId(
            AppWindow.Id,
            DisplayAreaFallback.Primary);
        RectInt32 workArea = displayArea.WorkArea;

        int width = Math.Min(
            (int) Math.Round(desiredWidthDip * scale),
            Math.Max(640, workArea.Width - workAreaMargin));
        int height = Math.Min(
            (int) Math.Round(desiredHeightDip * scale),
            Math.Max(560, workArea.Height - workAreaMargin));
        int x = workArea.X + Math.Max(0, (workArea.Width - width) / 2);
        int y = workArea.Y + Math.Max(0, (workArea.Height - height) / 2);

        AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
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
            ContentFrame.Navigate(typeof(FusionSettings));
        } else if(ReferenceEquals(e.SelectedItem, Touchpad)){
            ContentFrame.Navigate(typeof(TouchpadSettings));
        } else if(ReferenceEquals(e.SelectedItem, ApplicationSettings)){
            ContentFrame.Navigate(typeof(AppSettings));
        } else if(ReferenceEquals(e.SelectedItem, Logs)){
            ContentFrame.Navigate(typeof(LogSettings));
        } else if(ReferenceEquals(e.SelectedItem, About)){
            ContentFrame.Navigate(typeof(OtherSettings));
        } else if(ReferenceEquals(e.SelectedItem, Licenses)){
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

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);
}
