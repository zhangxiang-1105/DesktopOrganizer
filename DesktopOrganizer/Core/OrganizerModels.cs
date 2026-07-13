namespace DesktopOrganizer.Core
{
    public sealed class CollectionRecord
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public double DesktopX { get; set; }
        public double DesktopY { get; set; }
        public int IconStyle { get; set; }
        public double TileSize { get; set; }
        public int LayoutRows { get; set; }
        public int LayoutColumns { get; set; }
        public string CoverImagePath { get; set; }
    }

    public sealed class CollectedItemRecord
    {
        public string Id { get; set; }
        public string CollectionId { get; set; }
        public string AbsolutePath { get; set; }
        public string SourceScope { get; set; }
        public string ItemType { get; set; }
        public bool WasHidden { get; set; }
        public bool WasSystem { get; set; }
        public string DisplayName { get; set; }
        public string IconCacheKey { get; set; }
        public int SortOrder { get; set; }
        public double CanvasX { get; set; }
        public double CanvasY { get; set; }
    }
}
