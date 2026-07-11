namespace DesktopOrganizer.Core
{
    public sealed class DesktopCollectionPosition
    {
        public double X { get; set; }
        public double Y { get; set; }
    }

    public static class DesktopCollectionLayout
    {
        public static DesktopCollectionPosition PositionForNewCollection(int existingCount)
        {
            int column = existingCount % 6;
            int row = existingCount / 6;
            return new DesktopCollectionPosition
            {
                X = 80 + column * 208,
                Y = 80 + row * 242
            };
        }
    }
}
