using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using FusionPadWin.utils;
using FusionPadWin.touchpad;

namespace FusionPadWin.utils;

// Derived from emoacht/RawInput.Touchpad (MIT), then modified by Clément Grennerat
// and fusion_pad_win contributors. See THIRD_PARTY_NOTICES.md.
internal static class TouchpadHelper {
    public const int WM_INPUT = 0x00FF;
    public const int WM_INPUT_DEVICE_CHANGE = 0x00FE;
    public const int RIM_INPUT = 0;
    public const int RIM_INPUTSINK = 1;
    
    private static Dictionary<IntPtr, TouchpadDeviceInfo> availableDeviceInfos = new Dictionary<IntPtr, TouchpadDeviceInfo>(2);
    private static readonly Dictionary<IntPtr, ParserInfo> ParserInfos = new(2);
    private static readonly object ParserInfoLock = new();
    // ParseInput is called synchronously by one hidden-window WndProc. Reusing its
    // native buffer avoids four allocations/copies for every touchpad report.
    private static IntPtr _rawInputBuffer;
    private static int _rawInputBufferCapacity;

    static TouchpadHelper(){
        AppDomain.CurrentDomain.ProcessExit += (_, _) => {
            DisposeParserInfos();
            DisposeRawInputBuffer();
        };
    }

    private sealed class ParserInfo {
        public ParserInfo(IntPtr preparsedData, HIDP_VALUE_CAPS[] valueCaps){
            PreparsedData = preparsedData;
            ValueCaps = valueCaps;
        }

        public IntPtr PreparsedData { get; }
        public HIDP_VALUE_CAPS[] ValueCaps { get; }
    }

    private struct ParseDebugLog {
#if DEBUG
        private StringBuilder _builder;
#endif

        [Conditional("DEBUG")]
        public void Append(string value){
#if DEBUG
            (_builder ??= new StringBuilder(256)).Append(value);
#endif
        }

        [Conditional("DEBUG")]
        public void Flush(){
#if DEBUG
            Logger.Log(_builder?.ToString() ?? string.Empty);
#endif
        }
    }

    private static bool TryGetParserInfo(IntPtr device, out ParserInfo parserInfo){
        lock(ParserInfoLock){
            if(ParserInfos.TryGetValue(device, out parserInfo)) return true;

            uint preparsedDataSize = 0;
            if(GetRawInputDeviceInfo(
                   device,
                   RIDI_PREPARSEDDATA,
                   IntPtr.Zero,
                   ref preparsedDataSize) != 0 || preparsedDataSize == 0){
                parserInfo = null;
                return false;
            }

            IntPtr preparsedData = Marshal.AllocHGlobal((int) preparsedDataSize);
            bool keepPreparsedData = false;
            try{
                if(GetRawInputDeviceInfo(
                       device,
                       RIDI_PREPARSEDDATA,
                       preparsedData,
                       ref preparsedDataSize) != preparsedDataSize ||
                   HidP_GetCaps(preparsedData, out HIDP_CAPS caps) != HIDP_STATUS_SUCCESS){
                    parserInfo = null;
                    return false;
                }

                ushort valueCapsLength = caps.NumberInputValueCaps;
                HIDP_VALUE_CAPS[] valueCaps = new HIDP_VALUE_CAPS[valueCapsLength];
                if(HidP_GetValueCaps(
                       HIDP_REPORT_TYPE.HidP_Input,
                       valueCaps,
                       ref valueCapsLength,
                       preparsedData) != HIDP_STATUS_SUCCESS){
                    parserInfo = null;
                    return false;
                }

                if(valueCapsLength != valueCaps.Length) Array.Resize(ref valueCaps, valueCapsLength);
                Array.Sort(valueCaps, static (left, right) =>
                    left.LinkCollection.CompareTo(right.LinkCollection));

                parserInfo = new ParserInfo(preparsedData, valueCaps);
                ParserInfos.Add(device, parserInfo);
                Logger.LogStatus($"Cached Precision Touchpad HID parser metadata: {valueCaps.Length} values.");
                keepPreparsedData = true;
                return true;
            } finally{
                if(!keepPreparsedData) Marshal.FreeHGlobal(preparsedData);
            }
        }
    }

    private static void DisposeParserInfos(){
        lock(ParserInfoLock){
            foreach(ParserInfo parserInfo in ParserInfos.Values){
                if(parserInfo.PreparsedData != IntPtr.Zero){
                    Marshal.FreeHGlobal(parserInfo.PreparsedData);
                }
            }
            ParserInfos.Clear();
        }
    }

    private static IntPtr EnsureRawInputBuffer(int requiredSize){
        if(requiredSize <= _rawInputBufferCapacity) return _rawInputBuffer;

        int newCapacity = Math.Max(256, _rawInputBufferCapacity);
        while(newCapacity < requiredSize){
            newCapacity = checked(newCapacity * 2);
        }

        _rawInputBuffer = _rawInputBuffer == IntPtr.Zero
            ? Marshal.AllocHGlobal(newCapacity)
            : Marshal.ReAllocHGlobal(_rawInputBuffer, new IntPtr(newCapacity));
        _rawInputBufferCapacity = newCapacity;
        return _rawInputBuffer;
    }

    private static void DisposeRawInputBuffer(){
        if(_rawInputBuffer == IntPtr.Zero) return;
        Marshal.FreeHGlobal(_rawInputBuffer);
        _rawInputBuffer = IntPtr.Zero;
        _rawInputBufferCapacity = 0;
    }

    private static TouchpadDeviceInfo GetDeviceInfoFromHid(IntPtr hwnd)
    {
        TouchpadDeviceInfo touchpadDevice = new TouchpadDeviceInfo();
        touchpadDevice.hid = hwnd;
        
        uint nameSize = 0;
        if (GetRawInputDeviceInfo(hwnd, RIDI_DEVICENAME, IntPtr.Zero, ref nameSize) == unchecked((uint)-1))
        {
            touchpadDevice.deviceId = "default";
            return touchpadDevice;
        }
        
        var ptr = Marshal.AllocHGlobal((int)nameSize);
        try
        {
            if (GetRawInputDeviceInfo(hwnd, RIDI_DEVICENAME, ptr, ref nameSize) != unchecked((uint)-1))
            {
                touchpadDevice.deviceId = ComputeMD5(Marshal.PtrToStringAnsi(ptr));
            }
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }

        return touchpadDevice;
    }
    
    public static bool Exists(IntPtr hwnd)
    {
        uint deviceInfoSize = 0;

        if (GetRawInputDeviceInfo(
                hwnd,
                RIDI_DEVICEINFO,
                IntPtr.Zero,
                ref deviceInfoSize) != 0)
            return false;

        var deviceInfo = new RID_DEVICE_INFO { cbSize = deviceInfoSize };

        if (GetRawInputDeviceInfo(
                hwnd,
                RIDI_DEVICEINFO,
                ref deviceInfo,
                ref deviceInfoSize) == unchecked((uint)-1))
            return false;

        if (deviceInfo.hid.usUsagePage == 0x000D &&
            deviceInfo.hid.usUsage == 0x0005)
        {
            // Build the immutable HID parser metadata during startup so the first
            // two-finger frame does not pay this one-time initialization cost.
            _ = TryGetParserInfo(hwnd, out _);
            if (!availableDeviceInfos.ContainsKey(hwnd))
            {
                availableDeviceInfos[hwnd] = GetDeviceInfoFromHid(hwnd);
                availableDeviceInfos[hwnd].vendorId = deviceInfo.hid.dwVendorId.ToString();
                availableDeviceInfos[hwnd].productId = deviceInfo.hid.dwProductId.ToString();
            }
            return true;
        }
        return false;
    }
    
    public static bool Exists() {
        uint deviceListCount = 0;
        var rawInputDeviceListSize = (uint) Marshal.SizeOf<RAWINPUTDEVICELIST>();
        
        
        if(GetRawInputDeviceList(
               null,
               ref deviceListCount,
               rawInputDeviceListSize) != 0)
            return false;

        var devices = new RAWINPUTDEVICELIST[deviceListCount];

        if(GetRawInputDeviceList(
               devices,
               ref deviceListCount,
               rawInputDeviceListSize) != deviceListCount)
            return false;

        foreach (var device in devices.Where(x => x.dwType == RIM_TYPEHID))
        {
            if (Exists(device.hDevice))
            {
                return true;
            }
        }
        return false;
    }
    
    public static string ComputeMD5(string input)
    {
        if (string.IsNullOrEmpty(input))
            return null;

        using (MD5 md5 = MD5.Create())
        {
            byte[] inputBytes = Encoding.UTF8.GetBytes(input);
            byte[] hashBytes = md5.ComputeHash(inputBytes);

            // 转换为十六进制字符串
            StringBuilder sb = new StringBuilder();
            foreach (byte b in hashBytes)
            {
                sb.Append(b.ToString("x2")); // 小写十六进制，如 "a1b2c3"
                // 或使用 sb.Append(b.ToString("X2")); // 大写，如 "A1B2C3"
            }
            return sb.ToString();
        }
    }

    public static TouchpadDeviceInfo GetDeivceInfo(IntPtr currentDevice)
    {
        if (availableDeviceInfos.ContainsKey(currentDevice))
        {
            return availableDeviceInfos[currentDevice];
        }
        return null;
    }

    public static List<TouchpadDeviceInfo> GetAllDeivceInfos()
    {
        return availableDeviceInfos.Values.ToList();
    }

    public static bool RegisterInput(IntPtr hwndTarget){
        // Precision Touchpad (PTP) in HID Clients Supported in Windows
        // https://docs.microsoft.com/en-us/windows-hardware/drivers/hid/hid-architecture#hid-clients-supported-in-windows
        var device = new RAWINPUTDEVICE{
            usUsagePage = 0x000D,
            usUsage = 0x0005,
            dwFlags = 0x00002100, // Messages come even if the window is in the background/foreground.
            hwndTarget = hwndTarget
        };

        return RegisterRawInputDevices(new[]{ device }, 1, (uint) Marshal.SizeOf<RAWINPUTDEVICE>());
    }

    public static (IntPtr, List<TouchpadContact>, uint) ParseInput(IntPtr lParam){
        // Get RAWINPUT.
        uint rawInputSize = 0;
        var rawInputHeaderSize = (uint) Marshal.SizeOf<RAWINPUTHEADER>();
        
        IntPtr currentDevice = IntPtr.Zero;
        if(GetRawInputData(
               lParam,
               RID_INPUT,
               IntPtr.Zero,
               ref rawInputSize,
               rawInputHeaderSize) != 0)
            return (currentDevice, null, 0);

        IntPtr rawInputPointer = EnsureRawInputBuffer(checked((int) rawInputSize));
        if(GetRawInputData(
               lParam,
               RID_INPUT,
               rawInputPointer,
               ref rawInputSize,
               rawInputHeaderSize) != rawInputSize)
            return (currentDevice, null, 0);

        RAWINPUT rawInput = Marshal.PtrToStructure<RAWINPUT>(rawInputPointer);
        currentDevice = rawInput.Header.hDevice;

        int rawHidDataLength = checked((int) ((ulong) rawInput.Hid.dwSizeHid * rawInput.Hid.dwCount));
        int rawInputOffset = checked((int) rawInputSize) - rawHidDataLength;
        if(rawHidDataLength <= 0 || rawInputOffset < (int) rawInputHeaderSize + (sizeof(uint) * 2)){
            return (currentDevice, null, 0);
        }

        // The HID report bytes already live at the end of RAWINPUT. Parse them in
        // place while the reusable buffer remains valid instead of round-tripping
        // through two managed arrays and a second native allocation.
        IntPtr rawHidRawDataPointer = IntPtr.Add(rawInputPointer, rawInputOffset);
        if(!TryGetParserInfo(rawInput.Header.hDevice, out ParserInfo parserInfo))
            return (currentDevice, null, 0);

        {
            uint scanTime = 0;
            uint contactCount = 99;

            List<TouchpadContactCreator> creators = new();
            List<TouchpadContact> contacts = new();

            // Iterating though each value (scanTime, contactCount, contactId, x, y)
            // Sometimes, iterates also through contacts by looping these values for each contact
            ParseDebugLog debugLog = default;
            debugLog.Append("Parsing RawInput: ");
            foreach(var valueCap in parserInfo.ValueCaps){
                debugLog.Append("| ");
                // In case this valueCap contains multiple contacts at a time (rawInput.Hid.dwCount), iterates over each contact
                for(int contactIndex = 0; contactIndex < rawInput.Hid.dwCount; contactIndex++){
                    debugLog.Append($"{contactIndex}: ");
                    IntPtr rawHidRawDataPointerAdjusted = IntPtr.Add(rawHidRawDataPointer,
                        (int) (rawInput.Hid.dwSizeHid * contactIndex));

                    if(HidP_GetUsageValue(
                           HIDP_REPORT_TYPE.HidP_Input,
                           valueCap.UsagePage,
                           valueCap.LinkCollection,
                           valueCap.Usage,
                           out var value,
                           parserInfo.PreparsedData,
                           rawHidRawDataPointerAdjusted,
                           rawInput.Hid.dwSizeHid) != HIDP_STATUS_SUCCESS)
                        continue;

                    // Usage Page and ID in Windows Precision Touchpad input reports
                    // https://docs.microsoft.com/en-us/windows-hardware/design/component-guidelines/windows-precision-touchpad-required-hid-top-level-collections#windows-precision-touchpad-input-reports
                    switch(valueCap.LinkCollection){
                        case 0:
                            switch (valueCap.UsagePage, valueCap.Usage){
                                case (0x0D, 0x56): // Scan Time
                                    debugLog.Append($"sT{value} ");
                                    scanTime = value;
                                    break;

                                case (0x0D, 0x54): // Contact Count
                                    debugLog.Append($"cC{value} ");
                                    contactCount = value;
                                    break;
                                default:
                                    debugLog.Append($"0U{valueCap.UsagePage}/{valueCap.Usage} ");
                                    break;
                            }

                            break;

                        default:
                            while(creators.Count <= contactIndex){
                                creators.Add(new TouchpadContactCreator());
                            }

                            switch (valueCap.UsagePage, valueCap.Usage){
                                case (0x0D, 0x51): // Contact ID
                                    debugLog.Append($"ID{(int) value} ");
                                    creators[contactIndex].ContactId = (int) value;
                                    break;

                                case (0x01, 0x30): // X
                                    debugLog.Append("X ");
                                    creators[contactIndex].X = (int) value;
                                    break;

                                case (0x01, 0x31): // Y
                                    debugLog.Append("Y ");
                                    creators[contactIndex].Y = (int) value;
                                    break;
                                default:
                                    debugLog.Append($"U{valueCap.UsagePage}/{valueCap.Usage} ");
                                    break;
                            }

                            break;
                    }
                }

                foreach(TouchpadContactCreator creator in creators){
                    if((contactCount == 0 || contacts.Count < contactCount) && creator.TryCreate(out var contact)){
                        contacts.Add(contact);
                        creator.Clear();
                    }
                }
                if(contactCount != 0 && contacts.Count >= contactCount){
                    break;
                }
            }

            debugLog.Flush();

            return (currentDevice, contacts, contactCount);
        }
    }

    #region Win32

    [DllImport("User32", SetLastError = true)]
    private static extern uint GetRawInputDeviceList(
        [Out] RAWINPUTDEVICELIST[] pRawInputDeviceList,
        ref uint puiNumDevices,
        uint cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICELIST {
        public readonly IntPtr hDevice;
        public readonly uint dwType; // RIM_TYPEMOUSE or RIM_TYPEKEYBOARD or RIM_TYPEHID
    }

    private const uint RIM_TYPEMOUSE = 0;
    private const uint RIM_TYPEKEYBOARD = 1;
    private const uint RIM_TYPEHID = 2;

    [DllImport("User32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterRawInputDevices(
        RAWINPUTDEVICE[] pRawInputDevices,
        uint uiNumDevices,
        uint cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICE {
        public ushort usUsagePage;
        public ushort usUsage;
        public uint dwFlags; // RIDEV_INPUTSINK
        public IntPtr hwndTarget;
    }

    private const uint RIDEV_INPUTSINK = 0x00000100;

    [DllImport("User32.dll", SetLastError = true)]
    private static extern uint GetRawInputData(
        IntPtr hRawInput, // lParam in WM_INPUT
        uint uiCommand, // RID_HEADER
        IntPtr pData,
        ref uint pcbSize,
        uint cbSizeHeader);

    private const uint RID_INPUT = 0x10000003;

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUT {
        public readonly RAWINPUTHEADER Header;
        public readonly RAWHID Hid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTHEADER {
        public readonly uint dwType; // RIM_TYPEMOUSE or RIM_TYPEKEYBOARD or RIM_TYPEHID
        public readonly uint dwSize;
        public readonly IntPtr hDevice;
        public readonly IntPtr wParam; // wParam in WM_INPUT
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWHID {
        public readonly uint dwSizeHid;
        public readonly uint dwCount;
        public readonly IntPtr bRawData; // This is not for use.
    }

    [DllImport("User32.dll", SetLastError = true)]
    private static extern uint GetRawInputDeviceInfo(
        IntPtr hDevice, // hDevice by RAWINPUTHEADER
        uint uiCommand, // RIDI_PREPARSEDDATA
        IntPtr pData,
        ref uint pcbSize);

    [DllImport("User32.dll", SetLastError = true)]
    private static extern uint GetRawInputDeviceInfo(
        IntPtr hDevice, // hDevice by RAWINPUTDEVICELIST
        uint uiCommand, // RIDI_DEVICEINFO
        ref RID_DEVICE_INFO pData,
        ref uint pcbSize);

    private const uint RIDI_PREPARSEDDATA = 0x20000005;
    private const uint RIDI_DEVICEINFO = 0x2000000b;
    private const uint RIDI_DEVICENAME = 0x20000007;

    [StructLayout(LayoutKind.Sequential)]
    internal struct RID_DEVICE_INFO {
        public uint cbSize; // This is determined to accommodate RID_DEVICE_INFO_KEYBOARD.
        public readonly uint dwType;
        public readonly RID_DEVICE_INFO_HID hid;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct RID_DEVICE_INFO_HID {
        public readonly uint dwVendorId;
        public readonly uint dwProductId;
        public readonly uint dwVersionNumber;
        public readonly ushort usUsagePage;
        public readonly ushort usUsage;
    }

    [DllImport("Hid.dll", SetLastError = true)]
    private static extern uint HidP_GetCaps(
        IntPtr PreparsedData,
        out HIDP_CAPS Capabilities);


    [DllImport("hid.dll", SetLastError = true)]
    private static extern uint HidP_GetButtonCaps(
        HIDP_REPORT_TYPE reportType,
        [Out] HIDP_BUTTON_CAPS[] buttonCaps,
        ref ushort buttonCapsLength,
        IntPtr preparsedData
    );

    [DllImport("hid.dll", SetLastError = true)]
    private static extern uint HidP_GetUsages(
        HIDP_REPORT_TYPE reportType,
        ushort usagePage,
        ushort linkCollection,
        [Out] uint[] usageList,
        ref uint usageLength,
        IntPtr preparsedData,
        byte[] report,
        uint reportLength
    );


    private const uint HIDP_STATUS_SUCCESS = 0x00110000;

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDP_CAPS {
        public readonly ushort Usage;
        public readonly ushort UsagePage;
        public readonly ushort InputReportByteLength;
        public readonly ushort OutputReportByteLength;
        public readonly ushort FeatureReportByteLength;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
        public readonly ushort[] Reserved;

        public readonly ushort NumberLinkCollectionNodes;
        public readonly ushort NumberInputButtonCaps;
        public readonly ushort NumberInputValueCaps;
        public readonly ushort NumberInputDataIndices;
        public readonly ushort NumberOutputButtonCaps;
        public readonly ushort NumberOutputValueCaps;
        public readonly ushort NumberOutputDataIndices;
        public readonly ushort NumberFeatureButtonCaps;
        public readonly ushort NumberFeatureValueCaps;
        public readonly ushort NumberFeatureDataIndices;
    }

    [DllImport("Hid.dll", CharSet = CharSet.Auto)]
    private static extern uint HidP_GetValueCaps(
        HIDP_REPORT_TYPE ReportType,
        [Out] HIDP_VALUE_CAPS[] ValueCaps,
        ref ushort ValueCapsLength,
        IntPtr PreparsedData);

    private enum HIDP_REPORT_TYPE {
        HidP_Input,
        HidP_Output,
        HidP_Feature
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDP_VALUE_CAPS {
        public readonly ushort UsagePage;
        public readonly byte ReportID;

        [MarshalAs(UnmanagedType.U1)] public readonly bool IsAlias;

        public readonly ushort BitField;
        public readonly ushort LinkCollection;
        public readonly ushort LinkUsage;
        public readonly ushort LinkUsagePage;

        [MarshalAs(UnmanagedType.U1)] public readonly bool IsRange;
        [MarshalAs(UnmanagedType.U1)] public readonly bool IsStringRange;
        [MarshalAs(UnmanagedType.U1)] public readonly bool IsDesignatorRange;
        [MarshalAs(UnmanagedType.U1)] public readonly bool IsAbsolute;
        [MarshalAs(UnmanagedType.U1)] public readonly bool HasNull;

        public readonly byte Reserved;
        public readonly ushort BitSize;
        public readonly ushort ReportCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
        public readonly ushort[] Reserved2;

        public readonly uint UnitsExp;
        public readonly uint Units;
        public readonly int LogicalMin;
        public readonly int LogicalMax;
        public readonly int PhysicalMin;
        public readonly int PhysicalMax;

        // Range
        public readonly ushort UsageMin;
        public readonly ushort UsageMax;
        public readonly ushort StringMin;
        public readonly ushort StringMax;
        public readonly ushort DesignatorMin;
        public readonly ushort DesignatorMax;
        public readonly ushort DataIndexMin;
        public readonly ushort DataIndexMax;

        // NotRange
        public ushort Usage => UsageMin;

        // ushort Reserved1;
        public ushort StringIndex => StringMin;

        // ushort Reserved2;
        public ushort DesignatorIndex => DesignatorMin;

        // ushort Reserved3;
        public ushort DataIndex => DataIndexMin;
        // ushort Reserved4;
    }

    [DllImport("Hid.dll", CharSet = CharSet.Auto)]
    private static extern uint HidP_GetUsageValue(
        HIDP_REPORT_TYPE ReportType,
        ushort UsagePage,
        ushort LinkCollection,
        ushort Usage,
        out uint UsageValue,
        IntPtr PreparsedData,
        IntPtr Report,
        uint ReportLength);

    #endregion
}

[StructLayout(LayoutKind.Sequential)]
public struct HIDP_BUTTON_CAPS
{
    public ushort UsagePage;
    public byte ReportID;
    public bool IsAlias;

    public ushort BitField;
    public ushort LinkCollection;
    public ushort LinkUsage;
    public ushort LinkUsagePage;

    public bool IsRange;
    public bool IsStringRange;
    public bool IsDesignatorRange;
    public bool IsAbsolute;

    [StructLayout(LayoutKind.Explicit)]
    public struct RangeOrNotRange
    {
        [FieldOffset(0)]
        public ushort UsageMin;
        [FieldOffset(2)]
        public ushort UsageMax;
        [FieldOffset(4)]
        public ushort StringMin;
        [FieldOffset(6)]
        public ushort StringMax;
        [FieldOffset(8)]
        public ushort DesignatorMin;
        [FieldOffset(10)]
        public ushort DesignatorMax;
        [FieldOffset(12)]
        public ushort DataIndexMin;
        [FieldOffset(14)]
        public ushort DataIndexMax;

        [FieldOffset(0)]
        public ushort Usage;
        [FieldOffset(2)]
        public ushort Reserved1;
        [FieldOffset(4)]
        public ushort StringIndex;
        [FieldOffset(6)]
        public ushort Reserved2;
        [FieldOffset(8)]
        public ushort DesignatorIndex;
        [FieldOffset(10)]
        public ushort Reserved3;
        [FieldOffset(12)]
        public ushort DataIndex;
        [FieldOffset(14)]
        public ushort Reserved4;
    }

    public RangeOrNotRange Range;
}
