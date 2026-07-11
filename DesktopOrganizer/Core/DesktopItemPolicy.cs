using System;
using System.IO;

namespace DesktopOrganizer.Core
{
    public sealed class DesktopItemDecision
    {
        public bool IsAccepted { get; set; }
        public string ItemType { get; set; }
        public bool RequiresElevation { get; set; }
        public bool WasHidden { get; set; }
        public bool WasSystem { get; set; }
    }

    public static class DesktopItemPolicy
    {
        public static DesktopItemDecision TryCreate(string path, string userDesktop, string commonDesktop)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                return new DesktopItemDecision();
            }

            string fullPath = Path.GetFullPath(path);
            string userRoot = Path.GetFullPath(userDesktop).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string commonRoot = Path.GetFullPath(commonDesktop).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            bool isUserDesktop = fullPath.StartsWith(userRoot, StringComparison.OrdinalIgnoreCase);
            bool isCommonDesktop = fullPath.StartsWith(commonRoot, StringComparison.OrdinalIgnoreCase);
            bool isFolder = Directory.Exists(fullPath);
            bool isShortcut = File.Exists(fullPath) && fullPath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase);
            if ((!isUserDesktop && !isCommonDesktop) || (!isFolder && !isShortcut))
            {
                return new DesktopItemDecision();
            }

            return new DesktopItemDecision
            {
                IsAccepted = true,
                ItemType = isFolder ? "Folder" : "Shortcut",
                RequiresElevation = isCommonDesktop,
                WasHidden = (File.GetAttributes(fullPath) & FileAttributes.Hidden) == FileAttributes.Hidden,
                WasSystem = (File.GetAttributes(fullPath) & FileAttributes.System) == FileAttributes.System
            };
        }
    }
}
