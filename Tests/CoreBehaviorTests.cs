using System;
using System.IO;
using System.Reflection;
using System.Collections;
using Microsoft.Win32;

internal static class CoreBehaviorTests
{
    private static int _failures;

    private static void Main()
    {
        Run("accepts a folder inside the current user's desktop", AcceptsUserDesktopFolder);
        Run("accepts a shortcut inside the common desktop", AcceptsCommonDesktopShortcut);
        Run("accepts supported item types in either desktop scope", AcceptsAllDesktopScopes);
        Run("rejects ordinary files and paths outside both desktops", RejectsUnsupportedPaths);
        Run("remembers and restores the original hidden attribute", RestoresOriginalHiddenAttribute);
        Run("hides an item and restores its original visibility", HidesAndRestoresVisibility);
        Run("uses system-hidden attributes for desktop collection", UsesSystemHiddenAttributes);
        Run("persists a collection in SQLite", PersistsCollection);
        Run("persists an item's original system attribute", PersistsOriginalSystemAttribute);
        Run("builds a fixed four-cell collection preview", BuildsFixedFourCellPreview);
        Run("places new collections without overlapping the first tile", PlacesNewCollectionsWithoutOverlap);
        Run("preserves the shell hidden-item preference during automatic refresh", PreservesShellHiddenItemPreference);
        Run("constrains bubble matrix sizes to the supported range", ConstrainsBubbleMatrixSizes);
        Run("persists a collection's bubble matrix size", PersistsCollectionTileSize);
        Run("persists a collection's selected layout", PersistsCollectionLayout);
        Run("builds previews for the selected layout capacity", BuildsLayoutSizedPreview);
        Run("persists a collection cover image path", PersistsCollectionCoverImagePath);
        Run("reports a failed elevation launch", ReportsFailedElevationLaunch);
        Run("persists a collected item's canvas position", PersistsItemCanvasPosition);

        if (_failures != 0)
        {
            Environment.Exit(1);
        }
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            Console.WriteLine("PASS: " + name);
        }
        catch (Exception exception)
        {
            _failures++;
            Console.Error.WriteLine("FAIL: " + name + " - " + exception.Message);
        }
    }

    private static void AcceptsUserDesktopFolder()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            string folder = Directory.CreateDirectory(Path.Combine(workspace.UserDesktop, "Research")).FullName;
            object result = Invoke("TryCreate", folder, workspace.UserDesktop, workspace.CommonDesktop);
            AssertTrue((bool)GetProperty(result, "IsAccepted"), "Expected a desktop folder to be accepted.");
            AssertEqual("Folder", (string)GetProperty(result, "ItemType"), "Expected Folder item type.");
            AssertEqual(false, (bool)GetProperty(result, "RequiresElevation"), "User desktop folders must not require elevation.");
        }
    }

    private static void AcceptsCommonDesktopShortcut()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            string shortcut = Path.Combine(workspace.CommonDesktop, "Editor.lnk");
            File.WriteAllText(shortcut, "shortcut");
            object result = Invoke("TryCreate", shortcut, workspace.UserDesktop, workspace.CommonDesktop);
            AssertTrue((bool)GetProperty(result, "IsAccepted"), "Expected a common desktop shortcut to be accepted.");
            AssertEqual("Shortcut", (string)GetProperty(result, "ItemType"), "Expected Shortcut item type.");
            AssertEqual(true, (bool)GetProperty(result, "RequiresElevation"), "Common desktop shortcuts must require elevation.");
        }
    }

    private static void AcceptsAllDesktopScopes()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            string userShortcut = Path.Combine(workspace.UserDesktop, "Reader.lnk");
            File.WriteAllText(userShortcut, "shortcut");
            AssertTrue((bool)GetProperty(Invoke("TryCreate", userShortcut, workspace.UserDesktop, workspace.CommonDesktop), "IsAccepted"), "User desktop shortcuts must be accepted.");

            string commonFolder = Directory.CreateDirectory(Path.Combine(workspace.CommonDesktop, "SharedTools")).FullName;
            AssertTrue((bool)GetProperty(Invoke("TryCreate", commonFolder, workspace.UserDesktop, workspace.CommonDesktop), "IsAccepted"), "Common desktop folders must be accepted.");
        }
    }

    private static void RejectsUnsupportedPaths()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            string ordinaryFile = Path.Combine(workspace.UserDesktop, "Notes.txt");
            File.WriteAllText(ordinaryFile, "notes");
            object ordinaryResult = Invoke("TryCreate", ordinaryFile, workspace.UserDesktop, workspace.CommonDesktop);
            AssertEqual(false, (bool)GetProperty(ordinaryResult, "IsAccepted"), "Ordinary files must be rejected.");

            string outside = Directory.CreateDirectory(Path.Combine(workspace.Root, "Outside")).FullName;
            object outsideResult = Invoke("TryCreate", outside, workspace.UserDesktop, workspace.CommonDesktop);
            AssertEqual(false, (bool)GetProperty(outsideResult, "IsAccepted"), "Paths outside managed desktops must be rejected.");
        }
    }

    private static void RestoresOriginalHiddenAttribute()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            string folder = Directory.CreateDirectory(Path.Combine(workspace.UserDesktop, "HiddenAlready")).FullName;
            File.SetAttributes(folder, File.GetAttributes(folder) | FileAttributes.Hidden);
            object result = Invoke("TryCreate", folder, workspace.UserDesktop, workspace.CommonDesktop);
            AssertTrue((bool)GetProperty(result, "IsAccepted"), "Expected test folder to be accepted.");
            AssertEqual(true, (bool)GetProperty(result, "WasHidden"), "The original hidden state must be recorded.");
        }
    }

    private static void HidesAndRestoresVisibility()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            string folder = Directory.CreateDirectory(Path.Combine(workspace.UserDesktop, "VisibleBeforeCollection")).FullName;
            InvokeType("DesktopOrganizer.Core.DesktopItemVisibility", "Hide", folder);
            AssertEqual(true, IsHidden(folder), "The collected item must become hidden.");
            InvokeType("DesktopOrganizer.Core.DesktopItemVisibility", "Restore", folder, false, false);
            AssertEqual(false, IsHidden(folder), "A previously visible item must become visible when restored.");
        }
    }

    private static void UsesSystemHiddenAttributes()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            string folder = Directory.CreateDirectory(Path.Combine(workspace.UserDesktop, "CollectWithSystemAttribute")).FullName;
            InvokeType("DesktopOrganizer.Core.DesktopItemVisibility", "Hide", folder);
            FileAttributes hiddenAttributes = File.GetAttributes(folder);
            AssertTrue((hiddenAttributes & FileAttributes.Hidden) == FileAttributes.Hidden, "Collected items must be hidden.");
            AssertTrue((hiddenAttributes & FileAttributes.System) == FileAttributes.System, "Collected items must use the system attribute so Explorer hides them when hidden items are shown.");
            InvokeType("DesktopOrganizer.Core.DesktopItemVisibility", "Restore", folder, false, false);
            FileAttributes restoredAttributes = File.GetAttributes(folder);
            AssertEqual(false, (restoredAttributes & FileAttributes.System) == FileAttributes.System, "Previously non-system items must not remain system-marked after restore.");
        }
    }

    private static void PersistsCollection()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            object store = CreateInstance("DesktopOrganizer.Core.OrganizerStore", Path.Combine(workspace.Root, "organizer.db"));
            InvokeInstance(store, "Initialize");
            InvokeInstance(store, "SaveCollection", "study", "Study", 120.0, 260.0, 2, 184.0);
            IEnumerable collections = (IEnumerable)InvokeInstance(store, "LoadCollections");
            IEnumerator iterator = collections.GetEnumerator();
            AssertTrue(iterator.MoveNext(), "The saved collection must be returned.");
            object collection = iterator.Current;
            AssertEqual("study", (string)GetProperty(collection, "Id"), "The collection ID must be preserved.");
            AssertEqual("Study", (string)GetProperty(collection, "Name"), "The collection name must be preserved.");
            AssertEqual(120.0, (double)GetProperty(collection, "DesktopX"), "The X coordinate must be preserved.");
        }
    }

    private static void BuildsFixedFourCellPreview()
    {
        ArrayList source = new ArrayList();
        for (int index = 1; index <= 5; index++)
        {
            object item = CreateInstance("DesktopOrganizer.Core.CollectedItemRecord");
            SetProperty(item, "Id", "item-" + index);
            source.Add(item);
        }

        IList preview = (IList)InvokeType("DesktopOrganizer.Core.CollectionPreview", "Create", source);
        AssertEqual(4, preview.Count, "A desktop preview must always contain four cells.");
        AssertEqual("item-1", (string)GetProperty(preview[0], "Id"), "The preview must preserve item order.");
        AssertEqual("item-4", (string)GetProperty(preview[3], "Id"), "The preview must exclude items after the fourth.");
    }

    private static void PersistsOriginalSystemAttribute()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            object store = CreateInstance("DesktopOrganizer.Core.OrganizerStore", Path.Combine(workspace.Root, "organizer.db"));
            InvokeInstance(store, "Initialize");
            InvokeInstance(store, "SaveCollection", "study", "Study", 0.0, 0.0, 0, 184.0);
            object item = CreateInstance("DesktopOrganizer.Core.CollectedItemRecord");
            SetProperty(item, "Id", "system-item");
            SetProperty(item, "CollectionId", "study");
            SetProperty(item, "AbsolutePath", Path.Combine(workspace.UserDesktop, "SystemFolder"));
            SetProperty(item, "SourceScope", "UserDesktop");
            SetProperty(item, "ItemType", "Folder");
            SetProperty(item, "WasHidden", false);
            SetProperty(item, "WasSystem", true);
            SetProperty(item, "DisplayName", "SystemFolder");
            SetProperty(item, "IconCacheKey", String.Empty);
            SetProperty(item, "SortOrder", 0);
            InvokeInstance(store, "SaveItem", item);
            IEnumerable items = (IEnumerable)InvokeInstance(store, "LoadItems", "study");
            IEnumerator iterator = items.GetEnumerator();
            AssertTrue(iterator.MoveNext(), "The saved item must be returned.");
            AssertEqual(true, (bool)GetProperty(iterator.Current, "WasSystem"), "The original system attribute must be preserved.");
        }
    }

    private static void PlacesNewCollectionsWithoutOverlap()
    {
        object first = InvokeType("DesktopOrganizer.Core.DesktopCollectionLayout", "PositionForNewCollection", 0);
        object second = InvokeType("DesktopOrganizer.Core.DesktopCollectionLayout", "PositionForNewCollection", 1);
        AssertEqual(80.0, (double)GetProperty(first, "X"), "The first collection must use the desktop origin margin.");
        AssertEqual(80.0, (double)GetProperty(first, "Y"), "The first collection must use the desktop origin margin.");
        AssertEqual(288.0, (double)GetProperty(second, "X"), "The second collection must not overlap the first tile.");
        AssertEqual(80.0, (double)GetProperty(second, "Y"), "The second collection must remain on the first row.");
    }

    private static void PreservesShellHiddenItemPreference()
    {
        bool original = ReadShowHiddenItems();
        InvokeType("DesktopOrganizer.Core.DesktopItemVisibility", "RefreshHiddenItemDisplay");
        AssertEqual(original, ReadShowHiddenItems(), "Automatic refresh must restore the user's hidden-item preference.");
    }

    private static void ConstrainsBubbleMatrixSizes()
    {
        AssertEqual(140.0, (double)InvokeType("DesktopOrganizer.Core.BubbleMatrixSizing", "Clamp", 80.0), "Sizes below the minimum must clamp.");
        AssertEqual(232.0, (double)InvokeType("DesktopOrganizer.Core.BubbleMatrixSizing", "Clamp", 232.0), "Supported sizes must remain unchanged.");
        AssertEqual(360.0, (double)InvokeType("DesktopOrganizer.Core.BubbleMatrixSizing", "Clamp", 480.0), "Sizes above the maximum must clamp.");
    }

    private static void PersistsCollectionTileSize()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            object store = CreateInstance("DesktopOrganizer.Core.OrganizerStore", Path.Combine(workspace.Root, "organizer.db"));
            InvokeInstance(store, "Initialize");
            InvokeInstance(store, "SaveCollection", "study", "Study", 120.0, 260.0, 2, 232.0);
            IEnumerator collections = ((IEnumerable)InvokeInstance(store, "LoadCollections")).GetEnumerator();
            AssertTrue(collections.MoveNext(), "The saved collection must be returned.");
            AssertEqual(232.0, (double)GetProperty(collections.Current, "TileSize"), "The matrix size must be preserved.");
        }
    }

    private static void PersistsCollectionLayout()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            object store = CreateInstance("DesktopOrganizer.Core.OrganizerStore", Path.Combine(workspace.Root, "organizer.db"));
            InvokeInstance(store, "Initialize");
            InvokeInstance(store, "SaveCollection", "study", "Study", 120.0, 260.0, 2, 184.0, 1, 2);
            IEnumerator collections = ((IEnumerable)InvokeInstance(store, "LoadCollections")).GetEnumerator();
            AssertTrue(collections.MoveNext(), "The saved collection must be returned.");
            AssertEqual(1, (int)GetProperty(collections.Current, "LayoutRows"), "The selected row count must be preserved.");
            AssertEqual(2, (int)GetProperty(collections.Current, "LayoutColumns"), "The selected column count must be preserved.");
        }
    }

    private static void BuildsLayoutSizedPreview()
    {
        ArrayList source = new ArrayList();
        for (int index = 1; index <= 5; index++) source.Add(CreateInstance("DesktopOrganizer.Core.CollectedItemRecord"));

        IList horizontal = (IList)InvokeType("DesktopOrganizer.Core.CollectionPreview", "Create", source, 1, 2);
        IList vertical = (IList)InvokeType("DesktopOrganizer.Core.CollectionPreview", "Create", source, 2, 1);
        AssertEqual(2, horizontal.Count, "A 1x2 preview must contain two cells.");
        AssertEqual(2, vertical.Count, "A 2x1 preview must contain two cells.");
    }

    private static void PersistsCollectionCoverImagePath()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            object store = CreateInstance("DesktopOrganizer.Core.OrganizerStore", Path.Combine(workspace.Root, "organizer.db"));
            InvokeInstance(store, "Initialize");
            InvokeInstance(store, "SaveCollection", "study", "Study", 120.0, 260.0, 2, 184.0, 2, 2, "C:\\covers\\study.png");
            IEnumerator collections = ((IEnumerable)InvokeInstance(store, "LoadCollections")).GetEnumerator();
            AssertTrue(collections.MoveNext(), "The saved collection must be returned.");
            AssertEqual("C:\\covers\\study.png", (string)GetProperty(collections.Current, "CoverImagePath"), "The cover image path must be preserved.");
        }
    }

    private static void ReportsFailedElevationLaunch()
    {
        bool launched = (bool)InvokeType("DesktopOrganizer.Core.ElevationRequest", "TryStart", new Func<bool>(delegate { return false; }));
        AssertEqual(false, launched, "A rejected elevation launch must not be reported as successful.");
    }

    private static void PersistsItemCanvasPosition()
    {
        using (TestWorkspace workspace = new TestWorkspace())
        {
            object store = CreateInstance("DesktopOrganizer.Core.OrganizerStore", Path.Combine(workspace.Root, "organizer.db"));
            InvokeInstance(store, "Initialize");
            object item = CreateInstance("DesktopOrganizer.Core.CollectedItemRecord");
            SetProperty(item, "Id", "positioned-item");
            SetProperty(item, "CollectionId", "study");
            SetProperty(item, "AbsolutePath", Path.Combine(workspace.UserDesktop, "Positioned"));
            SetProperty(item, "SourceScope", "UserDesktop");
            SetProperty(item, "ItemType", "Folder");
            SetProperty(item, "DisplayName", "Positioned");
            SetProperty(item, "IconCacheKey", String.Empty);
            SetProperty(item, "CanvasX", 160.0);
            SetProperty(item, "CanvasY", 92.0);
            InvokeInstance(store, "SaveItem", item);
            IEnumerator items = ((IEnumerable)InvokeInstance(store, "LoadItems", "study")).GetEnumerator();
            AssertTrue(items.MoveNext(), "The saved item must be returned.");
            AssertEqual(160.0, (double)GetProperty(items.Current, "CanvasX"), "The X position must be preserved.");
            AssertEqual(92.0, (double)GetProperty(items.Current, "CanvasY"), "The Y position must be preserved.");
        }
    }

    private static object Invoke(string method, params string[] arguments)
    {
        return InvokeType("DesktopOrganizer.Core.DesktopItemPolicy", method, arguments);
    }

    private static object InvokeType(string typeName, string method, params object[] arguments)
    {
        string assemblyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DesktopOrganizer.Core.dll");
        Assembly assembly = Assembly.LoadFrom(assemblyPath);
        Type type = assembly.GetType(typeName, true);
        MethodInfo target = FindMethod(type, method, BindingFlags.Public | BindingFlags.Static, arguments.Length);
        return target.Invoke(null, arguments);
    }

    private static object CreateInstance(string typeName, params object[] arguments)
    {
        string assemblyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DesktopOrganizer.Core.dll");
        Assembly assembly = Assembly.LoadFrom(assemblyPath);
        return Activator.CreateInstance(assembly.GetType(typeName, true), arguments);
    }

    private static object InvokeInstance(object target, string method, params object[] arguments)
    {
        return FindMethod(target.GetType(), method, BindingFlags.Public | BindingFlags.Instance, arguments.Length).Invoke(target, arguments);
    }

    private static MethodInfo FindMethod(Type type, string name, BindingFlags flags, int parameterCount)
    {
        foreach (MethodInfo method in type.GetMethods(flags))
        {
            if (method.Name == name && method.GetParameters().Length == parameterCount) return method;
        }
        throw new MissingMethodException(type.FullName, name);
    }

    private static bool IsHidden(string path)
    {
        return (File.GetAttributes(path) & FileAttributes.Hidden) == FileAttributes.Hidden;
    }

    private static bool ReadShowHiddenItems()
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced"))
        {
            object value = key == null ? null : key.GetValue("Hidden", 2);
            return Convert.ToInt32(value) == 1;
        }
    }

    private static object GetProperty(object target, string name)
    {
        return target.GetType().GetProperty(name).GetValue(target, null);
    }

    private static void SetProperty(object target, string name, object value)
    {
        target.GetType().GetProperty(name).SetValue(target, value, null);
    }

    private static void AssertTrue(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!object.Equals(expected, actual)) throw new InvalidOperationException(message);
    }

    private sealed class TestWorkspace : IDisposable
    {
        public readonly string Root;
        public readonly string UserDesktop;
        public readonly string CommonDesktop;

        public TestWorkspace()
        {
            Root = Path.Combine(Path.GetTempPath(), "DesktopOrganizerTests", Guid.NewGuid().ToString("N"));
            UserDesktop = Directory.CreateDirectory(Path.Combine(Root, "UserDesktop")).FullName;
            CommonDesktop = Directory.CreateDirectory(Path.Combine(Root, "CommonDesktop")).FullName;
        }

        public void Dispose()
        {
            if (Directory.Exists(Root)) Directory.Delete(Root, true);
        }
    }
}
