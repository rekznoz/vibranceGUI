using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace vibrance.GUI.AMD.vendor.utils
{
    public static class CommonUtils
    {
        public static string GetVibrance_GUI_AppDataPath()
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "vibranceGUI");
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            return path;
        }

        /// <summary>
        /// Extracts an embedded native library to the settings folder and loads it from there.
        /// The file is only rewritten when its contents differ, and a failed load throws with the Win32 error.
        /// </summary>
        public static string LoadUnmanagedLibraryFromResource(Assembly assembly,
            string libraryResourceName,
            string libraryName)
        {
            byte[] data;
            using (Stream resource = assembly.GetManifestResourceStream(libraryResourceName))
            {
                if (resource == null)
                    throw new FileNotFoundException("The embedded library was not found.", libraryResourceName);

                using (var memory = new MemoryStream())
                {
                    resource.CopyTo(memory);
                    data = memory.ToArray();
                }
            }

            string libraryPath = Path.Combine(GetVibrance_GUI_AppDataPath(), libraryName);
            if (!HasSameContents(libraryPath, data))
                File.WriteAllBytes(libraryPath, data);

            // The settings folder goes first in the DLL search order, so the extracted copy is the one loaded.
            // Later DllImport calls by name bind to this already loaded module.
            NativeMethods.SetDllDirectory(GetVibrance_GUI_AppDataPath());
            if (NativeMethods.LoadLibrary(libraryName) == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not load " + libraryName);

            return libraryPath;
        }

        private static bool HasSameContents(string path, byte[] data)
        {
            try
            {
                return File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(data);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
