using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using DesktopOrganizer.Core;

namespace DesktopOrganizer
{
    internal sealed class OrganizerService
    {
        private readonly OrganizerStore _store;
        private readonly string _userDesktop;
        private readonly string _commonDesktop;

        internal OrganizerService()
        {
            _store = new OrganizerStore(AppPaths.DatabasePath);
            _store.Initialize();
            _userDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            _commonDesktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
            ReapplyCollectionVisibility();
        }

        internal List<CollectionRecord> LoadCollections()
        {
            return _store.LoadCollections();
        }

        internal List<CollectedItemRecord> LoadItems(string collectionId)
        {
            return _store.LoadItems(collectionId);
        }

        internal List<CollectedItemRecord> LoadAllItems()
        {
            return _store.LoadAllItems();
        }

        internal CollectionRecord CreateCollection(string name, double x, double y)
        {
            return CreateCollection(name, x, y, CollectionLayout.DefaultRows, CollectionLayout.DefaultColumns);
        }

        internal CollectionRecord CreateCollection(string name, double x, double y, int layoutRows, int layoutColumns)
        {
            CollectionLayout.Normalize(ref layoutRows, ref layoutColumns);
            CollectionRecord collection = new CollectionRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name,
                DesktopX = x,
                DesktopY = y,
                IconStyle = 0,
                TileSize = BubbleMatrixSizing.DefaultSize,
                LayoutRows = layoutRows,
                LayoutColumns = layoutColumns
            };
            SaveCollection(collection);
            return collection;
        }

        internal void SaveCollection(CollectionRecord collection)
        {
            collection.TileSize = BubbleMatrixSizing.Clamp(collection.TileSize);
            int layoutRows = collection.LayoutRows;
            int layoutColumns = collection.LayoutColumns;
            CollectionLayout.Normalize(ref layoutRows, ref layoutColumns);
            collection.LayoutRows = layoutRows;
            collection.LayoutColumns = layoutColumns;
            _store.SaveCollection(collection.Id, collection.Name, collection.DesktopX, collection.DesktopY, collection.IconStyle, collection.TileSize, layoutRows, layoutColumns, collection.CoverImagePath);
        }

        internal string DeleteCollection(CollectionRecord collection)
        {
            foreach (CollectedItemRecord item in _store.LoadItems(collection.Id))
            {
                string problem = RestoreItem(item);
                if (problem != null) return problem;
            }
            _store.DeleteCollection(collection.Id);
            if (!String.IsNullOrEmpty(collection.CoverImagePath)) File.Delete(collection.CoverImagePath);
            return null;
        }

        internal void SetCoverImage(CollectionRecord collection, string sourcePath)
        {
            string extension = Path.GetExtension(sourcePath);
            string coverDirectory = AppPaths.CoverDirectory;
            Directory.CreateDirectory(coverDirectory);
            string targetPath = Path.Combine(coverDirectory, collection.Id + extension);
            if (!String.IsNullOrEmpty(collection.CoverImagePath) && !String.Equals(collection.CoverImagePath, targetPath, StringComparison.OrdinalIgnoreCase) && File.Exists(collection.CoverImagePath)) File.Delete(collection.CoverImagePath);
            File.Copy(sourcePath, targetPath, true);
            collection.CoverImagePath = targetPath;
            SaveCollection(collection);
        }

        internal void SetEmbeddedCover(CollectionRecord collection, string resourceName, string extension)
        {
            if (String.IsNullOrEmpty(extension)) throw new ArgumentException("Cover extension is required.", "extension");
            if (!extension.StartsWith(".", StringComparison.Ordinal)) extension = "." + extension;
            using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (source == null) throw new InvalidOperationException("\u5185\u7f6e\u5c01\u9762\u8d44\u6e90\u7f3a\u5931\uff1a" + resourceName);
                string coverDirectory = AppPaths.CoverDirectory;
                Directory.CreateDirectory(coverDirectory);
                string targetPath = Path.Combine(coverDirectory, collection.Id + extension);
                if (!String.IsNullOrEmpty(collection.CoverImagePath) && !String.Equals(collection.CoverImagePath, targetPath, StringComparison.OrdinalIgnoreCase) && File.Exists(collection.CoverImagePath)) File.Delete(collection.CoverImagePath);
                using (FileStream target = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    source.CopyTo(target);
                }
                collection.CoverImagePath = targetPath;
                SaveCollection(collection);
            }
        }

        internal string Collect(CollectionRecord collection, string path)
        {
            DesktopItemDecision decision = DesktopItemPolicy.TryCreate(path, _userDesktop, _commonDesktop);
            if (!decision.IsAccepted) return "只能收纳当前用户桌面或公共桌面中的快捷方式和文件夹。";

            foreach (CollectedItemRecord existing in _store.LoadAllItems())
            {
                if (String.Equals(existing.AbsolutePath, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
                {
                    return "该项目已经在“" + existing.CollectionId + "”收纳夹中。";
                }
            }

            try
            {
                DesktopItemVisibility.Hide(path);
            }
            catch (UnauthorizedAccessException)
            {
                if (!decision.RequiresElevation) return "\u65e0\u6cd5\u4fee\u6539\u8be5\u684c\u9762\u9879\u76ee\uff0c\u8bf7\u68c0\u67e5\u6587\u4ef6\u6743\u9650\u3002";
                if (!TryRequestElevation()) return "\u65e0\u6cd5\u4ee5\u7ba1\u7406\u5458\u8eab\u4efd\u542f\u52a8\u65b0\u7a97\u53e3\u3002\u8bf7\u786e\u8ba4 UAC \u8bf7\u6c42\u672a\u88ab\u53d6\u6d88\uff0c\u7136\u540e\u91cd\u8bd5\u3002";
                return "公共桌面项目需要管理员权限。应用已请求以管理员身份重新打开，请在新窗口中重试。";
            }

            CollectedItemRecord item = new CollectedItemRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                CollectionId = collection.Id,
                AbsolutePath = Path.GetFullPath(path),
                SourceScope = decision.RequiresElevation ? "CommonDesktop" : "UserDesktop",
                ItemType = decision.ItemType,
                WasHidden = decision.WasHidden,
                WasSystem = decision.WasSystem,
                DisplayName = Path.GetFileName(path),
                IconCacheKey = String.Empty,
                SortOrder = _store.LoadItems(collection.Id).Count,
                CanvasX = -1,
                CanvasY = -1
            };
            _store.SaveItem(item);
            return null;
        }

        internal string RemoveItem(CollectedItemRecord item)
        {
            string problem = RestoreItem(item);
            if (problem != null) return problem;
            _store.DeleteItem(item.Id);
            return null;
        }

        internal void UpdateItemPosition(CollectedItemRecord item, double canvasX, double canvasY)
        {
            item.CanvasX = canvasX;
            item.CanvasY = canvasY;
            _store.SaveItem(item);
        }

        internal string RestoreAll()
        {
            foreach (CollectedItemRecord item in _store.LoadAllItems())
            {
                string problem = RestoreItem(item);
                if (problem != null) return problem;
                _store.DeleteItem(item.Id);
            }
            return null;
        }

        internal void Open(CollectedItemRecord item)
        {
            if (!File.Exists(item.AbsolutePath) && !Directory.Exists(item.AbsolutePath))
            {
                throw new FileNotFoundException("原始项目已不存在。", item.AbsolutePath);
            }
            Process.Start(item.AbsolutePath);
        }

        private static string RestoreItem(CollectedItemRecord item)
        {
            try
            {
                if (File.Exists(item.AbsolutePath) || Directory.Exists(item.AbsolutePath))
                {
                    DesktopItemVisibility.Restore(item.AbsolutePath, item.WasHidden, item.WasSystem);
                }
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                if (item.SourceScope == "CommonDesktop" && !TryRequestElevation()) return "\u65e0\u6cd5\u4ee5\u7ba1\u7406\u5458\u8eab\u4efd\u542f\u52a8\u65b0\u7a97\u53e3\u3002\u8bf7\u786e\u8ba4 UAC \u8bf7\u6c42\u672a\u88ab\u53d6\u6d88\uff0c\u7136\u540e\u91cd\u8bd5\u3002";
                return item.SourceScope == "CommonDesktop" ? "公共桌面项目需要管理员权限。应用已请求以管理员身份重新打开，请在新窗口中重试。" : "没有权限还原该项目。";
            }
        }

        private static bool TryRequestElevation()
        {
            return ElevationRequest.TryStart(delegate
            {
                ProcessStartInfo startInfo = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName);
                startInfo.UseShellExecute = true;
                startInfo.Verb = "runas";
                return Process.Start(startInfo) != null;
            });
        }

        private void ReapplyCollectionVisibility()
        {
            foreach (CollectedItemRecord item in _store.LoadAllItems())
            {
                if (File.Exists(item.AbsolutePath) || Directory.Exists(item.AbsolutePath))
                {
                    DesktopItemVisibility.Hide(item.AbsolutePath);
                }
            }
        }
    }
}
