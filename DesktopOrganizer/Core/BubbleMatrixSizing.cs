using System;

namespace DesktopOrganizer.Core
{
    public static class BubbleMatrixSizing
    {
        public const double DefaultSize = 184.0;
        public const double MinimumSize = 140.0;
        public const double MaximumSize = 360.0;

        public static double Clamp(double requestedSize)
        {
            return Math.Max(MinimumSize, Math.Min(MaximumSize, requestedSize));
        }
    }
}
