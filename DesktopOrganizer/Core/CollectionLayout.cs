namespace DesktopOrganizer.Core
{
    public static class CollectionLayout
    {
        public const int DefaultRows = 2;
        public const int DefaultColumns = 2;

        public static void Normalize(ref int rows, ref int columns)
        {
            if (!((rows == 2 && columns == 2) || (rows == 1 && columns == 2) || (rows == 2 && columns == 1)))
            {
                rows = DefaultRows;
                columns = DefaultColumns;
            }
        }
    }
}
