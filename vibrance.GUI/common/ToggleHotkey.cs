using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace vibrance.GUI.common
{
    /// <summary>A system-wide key combination that turns vibranceGUI on or off, also while a game has focus.</summary>
    internal static class ToggleHotkey
    {
        internal const int WmHotkey = 0x0312;
        internal const int Id = 1;
        private const uint ModAlt = 0x1;
        private const uint ModControl = 0x2;
        private const uint ModShift = 0x4;
        private const uint ModNoRepeat = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr window, int id);

        /// <summary>A combination needs Ctrl or Alt, so it does not get in the way of normal typing.</summary>
        internal static bool IsValid(Keys keys)
        {
            Keys key = keys & Keys.KeyCode;
            if (key == Keys.None || key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu ||
                key == Keys.LWin || key == Keys.RWin)
                return false;
            return (keys & (Keys.Control | Keys.Alt)) != 0;
        }

        /// <summary>Returns false when the combination is not valid or another program already uses it.</summary>
        internal static bool Register(IntPtr window, Keys keys)
        {
            if (!IsValid(keys))
                return false;

            uint modifiers = ModNoRepeat;
            if ((keys & Keys.Alt) != 0)
                modifiers |= ModAlt;
            if ((keys & Keys.Control) != 0)
                modifiers |= ModControl;
            if ((keys & Keys.Shift) != 0)
                modifiers |= ModShift;
            return RegisterHotKey(window, Id, modifiers, (uint)(keys & Keys.KeyCode));
        }

        internal static void Unregister(IntPtr window)
        {
            UnregisterHotKey(window, Id);
        }

        internal static string Format(Keys keys)
        {
            var parts = new List<string>();
            if ((keys & Keys.Control) != 0)
                parts.Add("Ctrl");
            if ((keys & Keys.Alt) != 0)
                parts.Add("Alt");
            if ((keys & Keys.Shift) != 0)
                parts.Add("Shift");

            Keys key = keys & Keys.KeyCode;
            if (key >= Keys.D0 && key <= Keys.D9)
                parts.Add(((int)(key - Keys.D0)).ToString());
            else if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                parts.Add("Num " + (int)(key - Keys.NumPad0));
            else
                parts.Add(key.ToString());
            return string.Join(" + ", parts);
        }
    }
}
