using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Timers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using FusionPadWin.gestures;
using FusionPadWin.utils;
using FusionPadWin.windows;

namespace FusionPadWin.touchpad;

public sealed partial class HandlerWindow : Window {
    private readonly App _app;
    private readonly ContactsManager _contactsManager;
    private readonly FusionMouseWheelHook _mouseWheelHook;
    private readonly FusionTouchpadGesture _fusionGesture;
    private bool _receivedTouchpadInput;

    public bool TouchpadInitialized; // Became true when the touchpad check is done, but does not confirm that the touchpad has been registered
    public bool TouchpadExists;
    public bool InputReceiverInstalled;

    public HandlerWindow(App app){
        Logger.Log("Starting HandlerWindow...");
        InitializeComponent();

        // This window intentionally stays hidden. Its visual tree therefore never
        // receives Loaded, which is where H.NotifyIcon normally creates the tray
        // icon. Create it explicitly for this windowless/background scenario.
        try{
            TaskbarIcon.ForceCreate(enablesEfficiencyMode: false);
            Logger.LogStatus($"Notification-area icon created: {TaskbarIcon.IsCreated}");
        } catch(Exception ex){
            // Raw Input can still operate without the icon. Persist the failure so
            // a Release build never fails silently again.
            Logger.LogCritical("Failed to create the notification-area icon.", ex);
        }

        _app = app;
        _contactsManager = new ContactsManager(this);
        _mouseWheelHook = new FusionMouseWheelHook();
        _fusionGesture = new FusionTouchpadGesture(_mouseWheelHook);
        Closed += (_, _) => {
            _fusionGesture.Dispose();
            _mouseWheelHook.Dispose();
            TaskbarIcon.Dispose();
        };

        // Let the _handlerWindow to be defined in App.xaml.cs before initializing the source
        Utils.runOnMainThreadAfter(100, () => {
            _contactsManager.InitializeSource();
        });

    }

    // TaskbarIcon Actions
    private void OpenSettingsWindow(object sender, ExecuteRequestedEventArgs e){
        Logger.Log("Opening SettingsWindow from HandlerWindow TaskbarIcon");
        _app.OpenSettingsWindow();
    }

    private void QuitApp(object sender, ExecuteRequestedEventArgs e){
        Logger.Log("Quitting App from HandlerWindow TaskbarIcon");
        _app.Quit();
    }


    // Touchpad
    // Called when the touchpad is detected and the events handlers are registered (or not)
    public void OnTouchpadInitialized(bool touchpadExists, bool inputReceiverInstalled){
        TouchpadExists = touchpadExists;
        InputReceiverInstalled = inputReceiverInstalled;
        if(!touchpadExists) Logger.Log("Touchpad is not detected.");
        else if(!inputReceiverInstalled) Logger.Log("Touchpad is detected but the input receiver couldn't be installed.");
        else Logger.Log("Touchpad is detected and registered.");

        Logger.LogStatus(
            $"Precision Touchpad detected: {touchpadExists}; Raw Input registered: {inputReceiverInstalled}");

        TouchpadInitialized = true;
        _app.OnTouchpadInitialized();
    }

    // Called when a new set of contacts has been registered

    private long _lastContactTick = Environment.TickCount64;

    public void OnTouchpadContact(IntPtr currentDevice, List<TouchpadContact> contacts){
        if(!_receivedTouchpadInput){
            _receivedTouchpadInput = true;
            Logger.LogStatus($"First Precision Touchpad input received; contacts: {contacts.Count}");
        }
        long currentTick = Environment.TickCount64;
        _fusionGesture.OnTouchpadContact(contacts, currentTick - _lastContactTick);

        _app.OnTouchpadContact(currentDevice, contacts); // Transfer to App for displaying contacts in SettingsWindow
        _lastContactTick = currentTick;
    }

    public void EndCurrentGesture(string reason = "cancelled"){
        _fusionGesture.EndCurrentGesture(reason);
    }

}
