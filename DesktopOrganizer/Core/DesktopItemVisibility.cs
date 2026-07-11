using System.IO;
using System;
using System.Runtime.InteropServices;

namespace DesktopOrganizer.Core
{
    public static class DesktopItemVisibility
    {
        private const uint ShcneAttributes = 0x00000800;
        private const uint ShcneUpdateDir = 0x00001000;
        private const uint ShcnfPathW = 0x0005;
        private const uint ShcnfFlush = 0x1000;
        private const uint SsfShowAllObjects = 0x00000001;

        [StructLayout(LayoutKind.Sequential)]
        private struct ShellState
        {
            public uint Flags1;
            public uint Win95Unused;
            public uint Win95Unused2;
            public int SortParameter;
            public int SortDirection;
            public uint Version;
            public uint NotUsed;
            public uint Flags2;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern void SHChangeNotify(uint eventId, uint flags, string itemPath, IntPtr secondItem);

        [DllImport("shell32.dll")]
        private static extern void SHGetSetSettings(ref ShellState shellState, uint mask, bool set);

        public static void Hide(string path)
        {
            File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.Hidden | FileAttributes.System);
            NotifyShell(path);
            RefreshHiddenItemDisplay();
        }

        public static void Restore(string path, bool wasHidden, bool wasSystem)
        {
            FileAttributes attributes = File.GetAttributes(path);
            attributes = wasHidden ? attributes | FileAttributes.Hidden : attributes & ~FileAttributes.Hidden;
            attributes = wasSystem ? attributes | FileAttributes.System : attributes & ~FileAttributes.System;
            File.SetAttributes(path, attributes);
            NotifyShell(path);
            RefreshHiddenItemDisplay();
        }

        public static void RefreshHiddenItemDisplay()
        {
            bool original = ReadShowHiddenItems();
            try
            {
                SetShowHiddenItems(false);
                RefreshDesktopDirectory();
            }
            finally
            {
                SetShowHiddenItems(original);
                RefreshDesktopDirectory();
            }
        }

        private static void NotifyShell(string path)
        {
            SHChangeNotify(ShcneAttributes, ShcnfPathW, path, IntPtr.Zero);
        }

        private static bool ReadShowHiddenItems()
        {
            ShellState shellState = new ShellState();
            SHGetSetSettings(ref shellState, SsfShowAllObjects, false);
            return (shellState.Flags1 & SsfShowAllObjects) != 0;
        }

        private static void SetShowHiddenItems(bool show)
        {
            ShellState shellState = new ShellState();
            SHGetSetSettings(ref shellState, SsfShowAllObjects, false);
            shellState.Flags1 = show ? shellState.Flags1 | SsfShowAllObjects : shellState.Flags1 & ~SsfShowAllObjects;
            SHGetSetSettings(ref shellState, SsfShowAllObjects, true);
        }

        private static void RefreshDesktopDirectory()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            SHChangeNotify(ShcneUpdateDir, ShcnfPathW | ShcnfFlush, desktop, IntPtr.Zero);
        }
    }
}
