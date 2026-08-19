using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace FusionPadWin.settings;

public sealed partial class TouchpadSettings {
    // Slider.ValueChanged can fire from InitializeComponent when XAML applies the
    // minimum value. Keep handlers muted until saved values have been loaded.
    private bool _updatingControls = true;

    public TouchpadSettings(){
        InitializeComponent();
        LoadSettingsIntoControls();

        if(App.Instance.HandlerWindow == null || !App.Instance.HandlerWindow.TouchpadInitialized){
            Loader.Visibility = Visibility.Visible;
            TouchpadStatus.Visibility = Visibility.Collapsed;
        } else{
            OnTouchpadInitialized();
        }
    }

    public void OnTouchpadInitialized(){
        Loader.Visibility = Visibility.Collapsed;
        TouchpadStatus.Visibility = Visibility.Visible;

        if(App.Instance.HandlerWindow.TouchpadExists && App.Instance.HandlerWindow.InputReceiverInstalled){
            TouchpadStatus.Title = "Windows Precision Touchpad を検出しました";
            TouchpadStatus.Message = "Fusion を前面にすると、2本指ジェスチャーが有効になります。";
            TouchpadStatus.Severity = InfoBarSeverity.Success;
        } else if(App.Instance.HandlerWindow.TouchpadExists){
            TouchpadStatus.Title = "タッチパッド入力を登録できませんでした";
            TouchpadStatus.Message = "アプリを終了してから、もう一度起動してください。";
            TouchpadStatus.Severity = InfoBarSeverity.Warning;
        } else{
            TouchpadStatus.Title = "Windows Precision Touchpad が見つかりません";
            TouchpadStatus.Message = "対応タッチパッドが有効になっていることを確認してください。";
            TouchpadStatus.Severity = InfoBarSeverity.Error;
        }
    }

    private void LoadSettingsIntoControls(){
        _updatingControls = true;

        PanSensitivitySlider.Value = Math.Clamp(App.SettingsData.PanSensitivity, 0.10, 1.0);
        OrbitSensitivitySlider.Value = Math.Clamp(App.SettingsData.OrbitSensitivity, 0.10, 1.0);
        ZoomSensitivitySlider.Value = Math.Clamp(App.SettingsData.ZoomSensitivity, 0.1, 2.0);
        InvertPanX.IsOn = App.SettingsData.InvertPanX;
        InvertPanY.IsOn = App.SettingsData.InvertPanY;
        InvertOrbitX.IsOn = App.SettingsData.InvertOrbitX;
        InvertOrbitY.IsOn = App.SettingsData.InvertOrbitY;
        InvertZoom.IsOn = App.SettingsData.InvertZoom;

        UpdateValueLabels();
        _updatingControls = false;
    }

    private void PanSensitivity_ValueChanged(object sender, RangeBaseValueChangedEventArgs e){
        if(!_updatingControls) App.SettingsData.PanSensitivity = e.NewValue;
        if(PanSensitivityValue != null) PanSensitivityValue.Text = e.NewValue.ToString("0.00");
    }

    private void OrbitSensitivity_ValueChanged(object sender, RangeBaseValueChangedEventArgs e){
        if(!_updatingControls) App.SettingsData.OrbitSensitivity = e.NewValue;
        if(OrbitSensitivityValue != null) OrbitSensitivityValue.Text = e.NewValue.ToString("0.00");
    }

    private void ZoomSensitivity_ValueChanged(object sender, RangeBaseValueChangedEventArgs e){
        if(!_updatingControls) App.SettingsData.ZoomSensitivity = e.NewValue;
        if(ZoomSensitivityValue != null) ZoomSensitivityValue.Text = e.NewValue.ToString("0.00");
    }

    private void Direction_Toggled(object sender, RoutedEventArgs e){
        if(_updatingControls) return;

        App.SettingsData.InvertPanX = InvertPanX.IsOn;
        App.SettingsData.InvertPanY = InvertPanY.IsOn;
        App.SettingsData.InvertOrbitX = InvertOrbitX.IsOn;
        App.SettingsData.InvertOrbitY = InvertOrbitY.IsOn;
        App.SettingsData.InvertZoom = InvertZoom.IsOn;
    }

    private void ResetDefaults_Click(object sender, RoutedEventArgs e){
        App.SettingsData.PanSensitivity = GestureSettings.DefaultPanSensitivity;
        App.SettingsData.OrbitSensitivity = GestureSettings.DefaultOrbitSensitivity;
        App.SettingsData.ZoomSensitivity = GestureSettings.DefaultZoomSensitivity;
        App.SettingsData.InvertPanX = GestureSettings.DefaultInvertPanX;
        App.SettingsData.InvertPanY = GestureSettings.DefaultInvertPanY;
        App.SettingsData.InvertOrbitX = GestureSettings.DefaultInvertOrbitX;
        App.SettingsData.InvertOrbitY = GestureSettings.DefaultInvertOrbitY;
        App.SettingsData.InvertZoom = GestureSettings.DefaultInvertZoom;
        LoadSettingsIntoControls();
    }

    private void UpdateValueLabels(){
        PanSensitivityValue.Text = PanSensitivitySlider.Value.ToString("0.00");
        OrbitSensitivityValue.Text = OrbitSensitivitySlider.Value.ToString("0.00");
        ZoomSensitivityValue.Text = ZoomSensitivitySlider.Value.ToString("0.00");
    }
}
