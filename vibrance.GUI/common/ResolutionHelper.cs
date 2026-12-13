using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace vibrance.GUI.common
{
    class ResolutionHelper
    {
        private const int EnumCurrentSettings = -1;
        private const uint DmBitsPerPel = 0x00040000;
        private const uint DmPelsWidth = 0x00080000;
        private const uint DmPelsHeight = 0x00100000;
        private const uint DmDisplayFrequency = 0x00400000;
        private const uint DmDisplayFixedOutput = 0x20000000;
        private static readonly Dictionary<string, ResolutionModeWrapper> OriginalProfileModes =
            new Dictionary<string, ResolutionModeWrapper>(StringComparer.OrdinalIgnoreCase);

        [DllImport("user32.dll")]
        public static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref Devmode devMode);

        [DllImport("user32.dll")]
        private static extern DispChange ChangeDisplaySettingsEx(
            string lpszDeviceName,
            ref Devmode lpDevMode,
            IntPtr hwnd,
            ChangeDisplaySettingsFlags dwflags,
            IntPtr lParam);

        public static bool GetCurrentResolutionSettings(out Devmode mode, string lpszDeviceName)
        {
            mode = new Devmode();
            mode.dmSize = (ushort)Marshal.SizeOf(mode);
            mode.dmDriverExtra = 0;

            return EnumDisplaySettings(lpszDeviceName, EnumCurrentSettings, ref mode);
        }

        /// <summary>Lists each mode the display supports once. Drivers often report the same mode several times.</summary>
        public static List<ResolutionModeWrapper> EnumerateSupportedResolutionModes(string deviceName)
        {
            List<ResolutionModeWrapper> resolutionList = new List<ResolutionModeWrapper>();
            var seen = new HashSet<ResolutionModeWrapper>();
            Devmode mode = new Devmode();
            mode.dmSize = (ushort)Marshal.SizeOf(mode);

            int index = 0;
            while (EnumDisplaySettings(deviceName, index++, ref mode))
            {
                var wrapper = new ResolutionModeWrapper(mode);
                if (seen.Add(wrapper))
                    resolutionList.Add(wrapper);
            }

            return resolutionList;
        }

        public static void ApplyProfileResolution(string deviceName, ResolutionModeWrapper resolutionMode,
            Dictionary<string, List<ResolutionModeWrapper>> supportedModes)
        {
            List<ResolutionModeWrapper> deviceModes = null;
            if (resolutionMode == null || deviceName == null || supportedModes == null ||
                !supportedModes.TryGetValue(deviceName, out deviceModes) || !deviceModes.Contains(resolutionMode))
            {
                RestoreProfileResolutions();
                return;
            }

            RestoreProfileResolutions(deviceName);
            Devmode currentMode;
            if (!TryGetCurrentMode(deviceName, out currentMode) || resolutionMode.Equals(currentMode))
                return;

            var originalMode = new ResolutionModeWrapper(currentMode);
            if (TryApplyResolution(deviceName, resolutionMode, currentMode) && !OriginalProfileModes.ContainsKey(deviceName))
                OriginalProfileModes.Add(deviceName, originalMode);
        }

        public static void RestoreProfileResolutions(string exceptDeviceName = null)
        {
            foreach (var entry in OriginalProfileModes.ToArray())
            {
                if (StringComparer.OrdinalIgnoreCase.Equals(entry.Key, exceptDeviceName))
                    continue;

                Devmode currentMode;
                if (!TryGetCurrentMode(entry.Key, out currentMode))
                {
                    // The monitor was disconnected, so there is nothing left to restore on it.
                    OriginalProfileModes.Remove(entry.Key);
                    continue;
                }

                if (entry.Value.Equals(currentMode) || TryApplyResolution(entry.Key, entry.Value, currentMode))
                    OriginalProfileModes.Remove(entry.Key);
            }
        }

        private static bool TryGetCurrentMode(string deviceName, out Devmode mode)
        {
            if (GetCurrentResolutionSettings(out mode, deviceName))
                return true;

            Trace.TraceWarning("Could not read the current display mode for {0}.", deviceName);
            return false;
        }

        private static bool TryApplyResolution(string deviceName, ResolutionModeWrapper resolutionMode, Devmode mode)
        {
            mode.dmPelsWidth = resolutionMode.DmPelsWidth;
            mode.dmPelsHeight = resolutionMode.DmPelsHeight;
            mode.dmBitsPerPel = resolutionMode.DmBitsPerPel;
            mode.dmDisplayFrequency = resolutionMode.DmDisplayFrequency;
            mode.dmDisplayFixedOutput = resolutionMode.DmDisplayFixedOutput;
            // Windows only reads the fields named in dmFields.
            mode.dmFields |= DmPelsWidth | DmPelsHeight | DmBitsPerPel | DmDisplayFrequency | DmDisplayFixedOutput;

            DispChange result = ChangeDisplaySettingsEx(deviceName, ref mode, IntPtr.Zero,
                ChangeDisplaySettingsFlags.CdsNone, IntPtr.Zero);
            if (result != DispChange.DispChangeSuccessful)
            {
                // Some drivers reject an explicit scaling mode. Retry with the driver's scaling.
                mode.dmFields &= ~DmDisplayFixedOutput;
                result = ChangeDisplaySettingsEx(deviceName, ref mode, IntPtr.Zero,
                    ChangeDisplaySettingsFlags.CdsNone, IntPtr.Zero);
            }

            if (result == DispChange.DispChangeSuccessful)
                return true;

            Trace.TraceWarning("Changing the display mode for {0} to {1} failed: {2}.", deviceName, resolutionMode, result);
            return false;
        }
    }

    public enum DispChange : int
    {
        DispChangeSuccessful = 0,
        DispChangeRestart = 1,
        DispChangeFailed = -1,
        DispChangeBadmode = -2,
        DispChangeNotupdated = -3,
        DispChangeBadflags = -4,
        DispChangeBadparam = -5
    };

    public enum Dmdfo : int
    {
        Default = 0,
        Stretch = 1,
        Center = 2
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct Devmode
    {
        // You can define the following constant
        // but OUTSIDE the structure because you know
        // that size and layout of the structure
        // is very important
        // CCHDEVICENAME = 32 = 0x50
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        // In addition you can define the last character array
        // as following:
        //[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        //public Char[] dmDeviceName;

        // After the 32-bytes array
        [MarshalAs(UnmanagedType.U2)]
        public UInt16 dmSpecVersion;

        [MarshalAs(UnmanagedType.U2)]
        public UInt16 dmDriverVersion;

        [MarshalAs(UnmanagedType.U2)]
        public UInt16 dmSize;

        [MarshalAs(UnmanagedType.U2)]
        public UInt16 dmDriverExtra;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmFields;

        public Pointl dmPosition;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmDisplayOrientation;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmDisplayFixedOutput;

        [MarshalAs(UnmanagedType.I2)]
        public Int16 dmColor;

        [MarshalAs(UnmanagedType.I2)]
        public Int16 dmDuplex;

        [MarshalAs(UnmanagedType.I2)]
        public Int16 dmYResolution;

        [MarshalAs(UnmanagedType.I2)]
        public Int16 dmTTOption;

        [MarshalAs(UnmanagedType.I2)]
        public Int16 dmCollate;

        // CCHDEVICENAME = 32 = 0x50
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        // Also can be defined as
        //[MarshalAs(UnmanagedType.ByValArray,
        //    SizeConst = 32, ArraySubType = UnmanagedType.U1)]
        //public Byte[] dmFormName;

        [MarshalAs(UnmanagedType.U2)]
        public UInt16 dmLogPixels;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmBitsPerPel;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmPelsWidth;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmPelsHeight;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmDisplayFlags;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmDisplayFrequency;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmICMMethod;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmICMIntent;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmMediaType;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmDitherType;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmReserved1;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmReserved2;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmPanningWidth;

        [MarshalAs(UnmanagedType.U4)]
        public UInt32 dmPanningHeight;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Pointl
    {
        [MarshalAs(UnmanagedType.I4)]
        public int x;
        [MarshalAs(UnmanagedType.I4)]
        public int y;
    }

    [Flags()]
    public enum ChangeDisplaySettingsFlags : uint
    {
        CdsNone = 0,
        CdsUpdateregistry = 0x00000001,
        CdsTest = 0x00000002,
        CdsFullscreen = 0x00000004,
        CdsGlobal = 0x00000008,
        CdsSetPrimary = 0x00000010,
        CdsVideoparameters = 0x00000020,
        CdsEnableUnsafeModes = 0x00000100,
        CdsDisableUnsafeModes = 0x00000200,
        CdsReset = 0x40000000,
        CdsResetEx = 0x20000000,
        CdsNoreset = 0x10000000
    }

}
