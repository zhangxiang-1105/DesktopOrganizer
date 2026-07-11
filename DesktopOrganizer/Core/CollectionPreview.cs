using System.Collections;
using System.Collections.Generic;

namespace DesktopOrganizer.Core
{
    public static class CollectionPreview
    {
        public static List<CollectedItemRecord> Create(IList items)
        {
            List<CollectedItemRecord> preview = new List<CollectedItemRecord>();
            for (int index = 0; index < 4; index++)
            {
                preview.Add(index < items.Count ? (CollectedItemRecord)items[index] : null);
            }
            return preview;
        }
    }
}
