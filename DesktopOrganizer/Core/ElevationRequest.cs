using System;

namespace DesktopOrganizer.Core
{
    public static class ElevationRequest
    {
        public static bool TryStart(Func<bool> start)
        {
            try
            {
                return start != null && start();
            }
            catch
            {
                return false;
            }
        }
    }
}
