using System.Collections;
using System.Collections.Generic;

namespace DesktopOrganizer.Core
{
    public static class CollectionPreview
    {
        public static List<CollectedItemRecord> Create(IList items)
        {
            return Create(items, CollectionLayout.DefaultRows, CollectionLayout.DefaultColumns);
        }

        public static List<CollectedItemRecord> Create(IList items, int rows, int columns)
        {
            CollectionLayout.Normalize(ref rows, ref columns);
            List<CollectedItemRecord> preview = new List<CollectedItemRecord>();
            for (int index = 0; index < rows * columns; index++)
            {
                preview.Add(index < items.Count ? (CollectedItemRecord)items[index] : null);
            }
            return preview;
        }
    }
}
