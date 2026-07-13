using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace DesktopOrganizer.Core
{
    public sealed class OrganizerStore
    {
        private readonly string _databasePath;

        public OrganizerStore(string databasePath)
        {
            _databasePath = databasePath;
        }

        public void Initialize()
        {
            string directory = Path.GetDirectoryName(_databasePath);
            if (!String.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            using (SqliteDatabase database = new SqliteDatabase(_databasePath))
            {
                database.Execute("CREATE TABLE IF NOT EXISTS collections (id TEXT PRIMARY KEY NOT NULL, name TEXT NOT NULL, desktop_x REAL NOT NULL, desktop_y REAL NOT NULL, icon_style INTEGER NOT NULL);");
                database.Execute("CREATE TABLE IF NOT EXISTS items (id TEXT PRIMARY KEY NOT NULL, collection_id TEXT NOT NULL, absolute_path TEXT NOT NULL, source_scope TEXT NOT NULL, item_type TEXT NOT NULL, was_hidden INTEGER NOT NULL, was_system INTEGER NOT NULL DEFAULT 0, display_name TEXT NOT NULL, icon_cache_key TEXT, sort_order INTEGER NOT NULL);");
                EnsureWasSystemColumn(database);
                EnsureTileSizeColumn(database);
                EnsureLayoutColumns(database);
                EnsureCoverImagePathColumn(database);
                EnsureCanvasPositionColumns(database);
            }
        }

        public void SaveCollection(string id, string name, double desktopX, double desktopY, int iconStyle, double tileSize)
        {
            SaveCollection(id, name, desktopX, desktopY, iconStyle, tileSize, CollectionLayout.DefaultRows, CollectionLayout.DefaultColumns);
        }

        public void SaveCollection(string id, string name, double desktopX, double desktopY, int iconStyle, double tileSize, int layoutRows, int layoutColumns)
        {
            SaveCollection(id, name, desktopX, desktopY, iconStyle, tileSize, layoutRows, layoutColumns, String.Empty);
        }

        public void SaveCollection(string id, string name, double desktopX, double desktopY, int iconStyle, double tileSize, int layoutRows, int layoutColumns, string coverImagePath)
        {
            CollectionLayout.Normalize(ref layoutRows, ref layoutColumns);
            using (SqliteDatabase database = new SqliteDatabase(_databasePath))
            {
                database.ExecuteNonQuery("INSERT OR REPLACE INTO collections (id, name, desktop_x, desktop_y, icon_style, tile_size, layout_rows, layout_columns, cover_image_path) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);", delegate(IntPtr statement)
                {
                    BindText(statement, 1, id);
                    BindText(statement, 2, name);
                    BindDouble(statement, 3, desktopX);
                    BindDouble(statement, 4, desktopY);
                    BindInt(statement, 5, iconStyle);
                    BindDouble(statement, 6, BubbleMatrixSizing.Clamp(tileSize));
                    BindInt(statement, 7, layoutRows);
                    BindInt(statement, 8, layoutColumns);
                    BindText(statement, 9, coverImagePath);
                });
            }
        }

        public List<CollectionRecord> LoadCollections()
        {
            List<CollectionRecord> result = new List<CollectionRecord>();
            using (SqliteDatabase database = new SqliteDatabase(_databasePath))
            {
                database.Query("SELECT id, name, desktop_x, desktop_y, icon_style, tile_size, layout_rows, layout_columns, cover_image_path FROM collections ORDER BY name COLLATE NOCASE;", delegate(IntPtr statement)
                {
                    result.Add(new CollectionRecord
                    {
                        Id = ReadText(statement, 0),
                        Name = ReadText(statement, 1),
                        DesktopX = SqliteNative.sqlite3_column_double(statement, 2),
                        DesktopY = SqliteNative.sqlite3_column_double(statement, 3),
                        IconStyle = SqliteNative.sqlite3_column_int(statement, 4),
                        TileSize = BubbleMatrixSizing.Clamp(SqliteNative.sqlite3_column_double(statement, 5)),
                        LayoutRows = SqliteNative.sqlite3_column_int(statement, 6),
                        LayoutColumns = SqliteNative.sqlite3_column_int(statement, 7),
                        CoverImagePath = ReadText(statement, 8)
                    });
                });
            }
            return result;
        }

        public void DeleteCollection(string collectionId)
        {
            using (SqliteDatabase database = new SqliteDatabase(_databasePath))
            {
                database.ExecuteNonQuery("DELETE FROM items WHERE collection_id = ?;", delegate(IntPtr statement) { BindText(statement, 1, collectionId); });
                database.ExecuteNonQuery("DELETE FROM collections WHERE id = ?;", delegate(IntPtr statement) { BindText(statement, 1, collectionId); });
            }
        }

        public void SaveItem(CollectedItemRecord item)
        {
            using (SqliteDatabase database = new SqliteDatabase(_databasePath))
            {
                database.ExecuteNonQuery("INSERT OR REPLACE INTO items (id, collection_id, absolute_path, source_scope, item_type, was_hidden, was_system, display_name, icon_cache_key, sort_order, canvas_x, canvas_y) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);", delegate(IntPtr statement)
                {
                    BindText(statement, 1, item.Id);
                    BindText(statement, 2, item.CollectionId);
                    BindText(statement, 3, item.AbsolutePath);
                    BindText(statement, 4, item.SourceScope);
                    BindText(statement, 5, item.ItemType);
                    BindInt(statement, 6, item.WasHidden ? 1 : 0);
                    BindInt(statement, 7, item.WasSystem ? 1 : 0);
                    BindText(statement, 8, item.DisplayName);
                    BindText(statement, 9, item.IconCacheKey);
                    BindInt(statement, 10, item.SortOrder);
                    BindDouble(statement, 11, item.CanvasX);
                    BindDouble(statement, 12, item.CanvasY);
                });
            }
        }

        public List<CollectedItemRecord> LoadItems(string collectionId)
        {
            List<CollectedItemRecord> result = new List<CollectedItemRecord>();
            using (SqliteDatabase database = new SqliteDatabase(_databasePath))
            {
                database.Query("SELECT id, collection_id, absolute_path, source_scope, item_type, was_hidden, was_system, display_name, icon_cache_key, sort_order, canvas_x, canvas_y FROM items WHERE collection_id = ? ORDER BY sort_order;", delegate(IntPtr statement)
                {
                    BindText(statement, 1, collectionId);
                }, delegate(IntPtr statement)
                {
                    result.Add(new CollectedItemRecord
                    {
                        Id = ReadText(statement, 0), CollectionId = ReadText(statement, 1), AbsolutePath = ReadText(statement, 2),
                        SourceScope = ReadText(statement, 3), ItemType = ReadText(statement, 4), WasHidden = SqliteNative.sqlite3_column_int(statement, 5) != 0, WasSystem = SqliteNative.sqlite3_column_int(statement, 6) != 0,
                        DisplayName = ReadText(statement, 7), IconCacheKey = ReadText(statement, 8), SortOrder = SqliteNative.sqlite3_column_int(statement, 9),
                        CanvasX = SqliteNative.sqlite3_column_double(statement, 10), CanvasY = SqliteNative.sqlite3_column_double(statement, 11)
                    });
                });
            }
            return result;
        }

        public List<CollectedItemRecord> LoadAllItems()
        {
            List<CollectedItemRecord> result = new List<CollectedItemRecord>();
            using (SqliteDatabase database = new SqliteDatabase(_databasePath))
            {
                database.Query("SELECT id, collection_id, absolute_path, source_scope, item_type, was_hidden, was_system, display_name, icon_cache_key, sort_order FROM items ORDER BY collection_id, sort_order;", delegate(IntPtr statement)
                {
                    result.Add(new CollectedItemRecord
                    {
                        Id = ReadText(statement, 0), CollectionId = ReadText(statement, 1), AbsolutePath = ReadText(statement, 2),
                        SourceScope = ReadText(statement, 3), ItemType = ReadText(statement, 4), WasHidden = SqliteNative.sqlite3_column_int(statement, 5) != 0, WasSystem = SqliteNative.sqlite3_column_int(statement, 6) != 0,
                        DisplayName = ReadText(statement, 7), IconCacheKey = ReadText(statement, 8), SortOrder = SqliteNative.sqlite3_column_int(statement, 9)
                    });
                });
            }
            return result;
        }

        public void DeleteItem(string itemId)
        {
            using (SqliteDatabase database = new SqliteDatabase(_databasePath))
            {
                database.ExecuteNonQuery("DELETE FROM items WHERE id = ?;", delegate(IntPtr statement) { BindText(statement, 1, itemId); });
            }
        }

        private static void BindText(IntPtr statement, int index, string value)
        {
            Check(SqliteNative.sqlite3_bind_text16(statement, index, value ?? String.Empty, -1, SqliteNative.Transient), IntPtr.Zero);
        }

        private static void EnsureWasSystemColumn(SqliteDatabase database)
        {
            bool exists = false;
            database.Query("PRAGMA table_info(items);", delegate(IntPtr statement)
            {
                if (ReadText(statement, 1) == "was_system") exists = true;
            });
            if (!exists) database.Execute("ALTER TABLE items ADD COLUMN was_system INTEGER NOT NULL DEFAULT 0;");
        }

        private static void EnsureTileSizeColumn(SqliteDatabase database)
        {
            bool exists = false;
            database.Query("PRAGMA table_info(collections);", delegate(IntPtr statement)
            {
                if (ReadText(statement, 1) == "tile_size") exists = true;
            });
            if (!exists) database.Execute("ALTER TABLE collections ADD COLUMN tile_size REAL NOT NULL DEFAULT 184;");
        }

        private static void EnsureLayoutColumns(SqliteDatabase database)
        {
            bool rowsExist = false;
            bool columnsExist = false;
            database.Query("PRAGMA table_info(collections);", delegate(IntPtr statement)
            {
                string name = ReadText(statement, 1);
                if (name == "layout_rows") rowsExist = true;
                if (name == "layout_columns") columnsExist = true;
            });
            if (!rowsExist) database.Execute("ALTER TABLE collections ADD COLUMN layout_rows INTEGER NOT NULL DEFAULT 2;");
            if (!columnsExist) database.Execute("ALTER TABLE collections ADD COLUMN layout_columns INTEGER NOT NULL DEFAULT 2;");
        }

        private static void EnsureCoverImagePathColumn(SqliteDatabase database)
        {
            bool exists = false;
            database.Query("PRAGMA table_info(collections);", delegate(IntPtr statement)
            {
                if (ReadText(statement, 1) == "cover_image_path") exists = true;
            });
            if (!exists) database.Execute("ALTER TABLE collections ADD COLUMN cover_image_path TEXT NOT NULL DEFAULT ''; ");
        }

        private static void EnsureCanvasPositionColumns(SqliteDatabase database)
        {
            bool xExists = false;
            bool yExists = false;
            database.Query("PRAGMA table_info(items);", delegate(IntPtr statement)
            {
                string name = ReadText(statement, 1);
                if (name == "canvas_x") xExists = true;
                if (name == "canvas_y") yExists = true;
            });
            if (!xExists) database.Execute("ALTER TABLE items ADD COLUMN canvas_x REAL NOT NULL DEFAULT -1;");
            if (!yExists) database.Execute("ALTER TABLE items ADD COLUMN canvas_y REAL NOT NULL DEFAULT -1;");
        }

        private static void BindInt(IntPtr statement, int index, int value)
        {
            Check(SqliteNative.sqlite3_bind_int(statement, index, value), IntPtr.Zero);
        }

        private static void BindDouble(IntPtr statement, int index, double value)
        {
            Check(SqliteNative.sqlite3_bind_double(statement, index, value), IntPtr.Zero);
        }

        private static string ReadText(IntPtr statement, int column)
        {
            IntPtr value = SqliteNative.sqlite3_column_text16(statement, column);
            return value == IntPtr.Zero ? String.Empty : Marshal.PtrToStringUni(value);
        }

        private static void Check(int result, IntPtr database)
        {
            if (result != SqliteNative.Ok) throw new InvalidOperationException("SQLite error " + result + ".");
        }

        private sealed class SqliteDatabase : IDisposable
        {
            private IntPtr _database;

            public SqliteDatabase(string path)
            {
                int result = SqliteNative.sqlite3_open16(path, out _database);
                if (result != SqliteNative.Ok) throw new InvalidOperationException("Unable to open the local database.");
            }

            public void Execute(string sql)
            {
                IntPtr error;
                int result = SqliteNative.sqlite3_exec(_database, sql, IntPtr.Zero, IntPtr.Zero, out error);
                if (result != SqliteNative.Ok)
                {
                    string message = error == IntPtr.Zero ? "SQLite error " + result + "." : Marshal.PtrToStringAnsi(error);
                    if (error != IntPtr.Zero) SqliteNative.sqlite3_free(error);
                    throw new InvalidOperationException(message);
                }
            }

            public void ExecuteNonQuery(string sql, Action<IntPtr> bind)
            {
                IntPtr statement = Prepare(sql);
                try
                {
                    bind(statement);
                    CheckStep(SqliteNative.sqlite3_step(statement));
                }
                finally
                {
                    SqliteNative.sqlite3_finalize(statement);
                }
            }

            public void Query(string sql, Action<IntPtr> readRow)
            {
                Query(sql, delegate(IntPtr statement) { }, readRow);
            }

            public void Query(string sql, Action<IntPtr> bind, Action<IntPtr> readRow)
            {
                IntPtr statement = Prepare(sql);
                try
                {
                    bind(statement);
                    int result;
                    while ((result = SqliteNative.sqlite3_step(statement)) == SqliteNative.Row)
                    {
                        readRow(statement);
                    }
                    CheckStep(result);
                }
                finally
                {
                    SqliteNative.sqlite3_finalize(statement);
                }
            }

            public void Dispose()
            {
                if (_database != IntPtr.Zero)
                {
                    SqliteNative.sqlite3_close(_database);
                    _database = IntPtr.Zero;
                }
            }

            private IntPtr Prepare(string sql)
            {
                IntPtr statement;
                int result = SqliteNative.sqlite3_prepare16_v2(_database, sql, -1, out statement, IntPtr.Zero);
                if (result != SqliteNative.Ok) throw new InvalidOperationException("Unable to prepare SQLite command.");
                return statement;
            }

            private static void CheckStep(int result)
            {
                if (result != SqliteNative.Done) throw new InvalidOperationException("SQLite step failed with code " + result + ".");
            }
        }
    }
}
