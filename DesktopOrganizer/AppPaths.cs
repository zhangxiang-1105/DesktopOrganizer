using System;
using System.IO;

namespace DesktopOrganizer
{
    internal static class AppPaths
    {
        internal static string DatabasePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DesktopOrganizer", "organizer.db");
            }
        }

        internal static string CoverDirectory
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DesktopOrganizer", "covers");
            }
        }
    }
}
