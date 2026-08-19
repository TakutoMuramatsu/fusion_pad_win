using System;

namespace FusionPadWin.touchpad;

public class TouchpadDeviceInfo
{
    public String deviceId { get; set; }
    
    public String vendorId { get; set; }
    
    public String productId { get; set; }
    
    public IntPtr hid { get; set; }

    public override string ToString()
    {
        return deviceId + "(" + productId + ":" + vendorId + ")";
    }
}