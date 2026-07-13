using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using DesktopOrganizer.Core;
using Forms = System.Windows.Forms;

namespace DesktopOrganizer
{
    internal sealed class MainWindow : Window
    {
        private readonly OrganizerService _service;
        private readonly Canvas _desktop;
        private readonly Forms.NotifyIcon _trayIcon;
        private bool _isExiting;
        private Point _dragOrigin;
        private CollectionRecord _draggedCollection;
        private bool _didDrag;
        private bool _isResizing;

        internal MainWindow()
        {
            _service = new OrganizerService();
            Left = 0;
            Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            _desktop = new Canvas { AllowDrop = true, Background = Brushes.Transparent };
            _desktop.DragOver += OnDesktopDragOver;
            _desktop.Drop += OnDesktopDrop;
            Content = _desktop;
            _desktop.ContextMenu = CreateDesktopMenu();
            Loaded += delegate { RefreshCollections(); };
            Closing += OnClosing;

            _trayIcon = new Forms.NotifyIcon();
            _trayIcon.Text = "桌面收纳夹";
            _trayIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName) ?? System.Drawing.SystemIcons.Application;
            _trayIcon.Visible = true;
            _trayIcon.ContextMenuStrip = CreateTrayMenu();
            _trayIcon.DoubleClick += delegate { ToggleVisible(); };
        }

        private void OnDesktopDragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(typeof(CollectedItemRecord)) ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        }

        private void OnDesktopDrop(object sender, DragEventArgs e)
        {
            CollectedItemRecord item = e.Data.GetData(typeof(CollectedItemRecord)) as CollectedItemRecord;
            if (item == null) return;
            string problem = _service.RemoveItem(item);
            if (problem != null) MessageBox.Show(problem, "\u79fb\u51fa\u6536\u7eb3\u5939", MessageBoxButton.OK, MessageBoxImage.Warning);
            RefreshCollections();
            e.Handled = true;
        }

        private ContextMenu CreateDesktopMenu()
        {
            ContextMenu menu = new ContextMenu();
            MenuItem create = new MenuItem { Header = "新建收纳夹" };
            create.Click += delegate { CreateCollection(); };
            MenuItem restore = new MenuItem { Header = "还原全部项目" };
            restore.Click += delegate { RestoreAll(); };
            menu.Items.Add(create);
            menu.Items.Add(restore);
            return menu;
        }

        private Forms.ContextMenuStrip CreateTrayMenu()
        {
            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            menu.Items.Add("显示/隐藏", null, delegate { ToggleVisible(); });
            menu.Items.Add("新建收纳夹", null, delegate { Dispatcher.Invoke(new Action(CreateCollection)); });
            Forms.ToolStripMenuItem startup = new Forms.ToolStripMenuItem("开机启动");
            startup.Checked = IsStartupEnabled();
            startup.CheckOnClick = true;
            startup.CheckedChanged += delegate { SetStartupEnabled(startup.Checked); };
            menu.Items.Add(startup);
            menu.Items.Add("还原全部项目", null, delegate { Dispatcher.Invoke(new Action(RestoreAll)); });
            menu.Items.Add("退出", null, delegate { Dispatcher.Invoke(new Action(ExitApplication)); });
            return menu;
        }

        private void RefreshCollections()
        {
            _desktop.Children.Clear();
            List<CollectionRecord> collections = _service.LoadCollections();
            foreach (CollectionRecord collection in collections)
            {
                _desktop.Children.Add(CreateTile(collection));
            }
        }

        private UIElement CreateTile(CollectionRecord collection)
        {
            List<CollectedItemRecord> items = _service.LoadItems(collection.Id);
            List<CollectedItemRecord> preview = CollectionPreview.Create(items, collection.LayoutRows, collection.LayoutColumns);
            double initialScale = BubbleMatrixSizing.Clamp(collection.TileSize) / BubbleMatrixSizing.DefaultSize;
            Border tile = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = collection.Name, AllowDrop = true };
            StackPanel content = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            Grid previewBox = new Grid();
            Border matrixFrame = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(32, 196, 228, 242)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(96, 242, 252, 255)),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 5, Opacity = 0.24, Color = Colors.Black }
            };
            UniformGrid matrix = new UniformGrid { Rows = collection.LayoutRows, Columns = collection.LayoutColumns };
            matrixFrame.Child = matrix;
            if (File.Exists(collection.CoverImagePath))
            {
                ImageBrush coverBrush = CreateCoverBrush(collection.CoverImagePath);
                if (coverBrush != null)
                {
                    matrixFrame.Background = coverBrush;
                    matrix.Visibility = Visibility.Collapsed;
                }
            }
            previewBox.Children.Add(matrixFrame);
            Border countBadge = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = new SolidColorBrush(Color.FromArgb(190, 14, 27, 38)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(100, 240, 250, 255)),
                BorderThickness = new Thickness(1)
            };
            TextBlock countText = new TextBlock { Text = items.Count.ToString(), Foreground = Brushes.White };
            countBadge.Child = countText;
            previewBox.Children.Add(countBadge);
            Grid resizeMark = new Grid { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false, Opacity = 0 };
            Border horizontalMark = new Border { Height = 2, Background = new SolidColorBrush(Color.FromArgb(180, 240, 250, 255)), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 2, 2) };
            Border verticalMark = new Border { Width = 2, Background = new SolidColorBrush(Color.FromArgb(180, 240, 250, 255)), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 2, 2) };
            resizeMark.Children.Add(horizontalMark);
            resizeMark.Children.Add(verticalMark);
            previewBox.Children.Add(resizeMark);
            Thumb resizeGrip = new Thumb
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Cursor = Cursors.SizeNWSE,
                ToolTip = "拖动以调整收纳夹大小",
                Opacity = 0
            };
            previewBox.Children.Add(resizeGrip);
            content.Children.Add(previewBox);
            TextBlock title = new TextBlock { Text = collection.Name, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White };
            content.Children.Add(title);
            tile.Child = content;
            Action<double> applySize = delegate(double requestedSize)
            {
                collection.TileSize = BubbleMatrixSizing.Clamp(requestedSize);
                double scale = collection.TileSize / BubbleMatrixSizing.DefaultSize;
                double previewWidth = 87 * collection.LayoutColumns * scale;
                double previewHeight = 87 * collection.LayoutRows * scale;
                tile.Width = previewWidth + 10 * scale;
                tile.Height = previewHeight + 44 * scale;
                previewBox.Width = previewWidth;
                previewBox.Height = previewHeight;
                previewBox.Margin = new Thickness(0, 4 * scale, 0, 6 * scale);
                matrixFrame.Width = Math.Max(1, previewWidth - 4 * scale);
                matrixFrame.Height = Math.Max(1, previewHeight - 4 * scale);
                matrixFrame.CornerRadius = new CornerRadius(24 * scale);
                matrix.Margin = new Thickness(10 * scale);
                matrix.Children.Clear();
                foreach (CollectedItemRecord item in preview) matrix.Children.Add(CreateBubbleCell(item, scale));
                countBadge.CornerRadius = new CornerRadius(12 * scale);
                countBadge.Padding = new Thickness(8 * scale, 3 * scale, 8 * scale, 3 * scale);
                countBadge.Margin = new Thickness(0, 0, -2 * scale, -2 * scale);
                countText.FontSize = 11 * scale;
                title.Width = previewWidth + 10 * scale;
                title.FontSize = 12 * scale;
                title.MaxHeight = 34 * scale;
                resizeGrip.Width = 16 * scale;
                resizeGrip.Height = 16 * scale;
                resizeMark.Width = 12 * scale;
                resizeMark.Height = 12 * scale;
                horizontalMark.Width = 8 * scale;
                verticalMark.Height = 8 * scale;
            };
            applySize(initialScale * BubbleMatrixSizing.DefaultSize);
            Canvas.SetLeft(tile, collection.DesktopX);
            Canvas.SetTop(tile, collection.DesktopY);
            previewBox.MouseEnter += delegate
            {
                resizeGrip.Opacity = 0.58;
                resizeMark.Opacity = 0.58;
            };
            previewBox.MouseLeave += delegate
            {
                if (_isResizing) return;
                resizeGrip.Opacity = 0;
                resizeMark.Opacity = 0;
            };
            resizeGrip.PreviewMouseLeftButtonDown += delegate { _isResizing = true; };
            resizeGrip.DragStarted += delegate { _isResizing = true; };
            resizeGrip.DragDelta += delegate(object sender, DragDeltaEventArgs e)
            {
                applySize(collection.TileSize + Math.Max(e.HorizontalChange, e.VerticalChange));
            };
            resizeGrip.DragCompleted += delegate
            {
                _isResizing = false;
                _service.SaveCollection(collection);
                resizeGrip.Opacity = 0;
                resizeMark.Opacity = 0;
            };
            tile.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (_isResizing) return;
                _draggedCollection = collection;
                _dragOrigin = e.GetPosition(_desktop);
                _didDrag = false;
                tile.CaptureMouse();
            };
            tile.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (_isResizing) return;
                if (_draggedCollection != collection || e.LeftButton != MouseButtonState.Pressed) return;
                Point now = e.GetPosition(_desktop);
                if (Math.Abs(now.X - _dragOrigin.X) > 1 || Math.Abs(now.Y - _dragOrigin.Y) > 1) _didDrag = true;
                collection.DesktopX = Math.Max(0, collection.DesktopX + now.X - _dragOrigin.X);
                collection.DesktopY = Math.Max(0, collection.DesktopY + now.Y - _dragOrigin.Y);
                Canvas.SetLeft(tile, collection.DesktopX);
                Canvas.SetTop(tile, collection.DesktopY);
                _dragOrigin = now;
            };
            tile.MouseLeftButtonUp += delegate
            {
                if (_isResizing) return;
                if (_draggedCollection == collection)
                {
                    _service.SaveCollection(collection);
                    _draggedCollection = null;
                    tile.ReleaseMouseCapture();
                    if (!_didDrag) new ItemsWindow(_service, collection, RefreshCollections).Show();
                }
            };
            tile.DragOver += delegate(object sender, DragEventArgs e)
            {
                e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Move : DragDropEffects.None;
                e.Handled = true;
            };
            tile.Drop += delegate(object sender, DragEventArgs e)
            {
                string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (paths == null) return;
                foreach (string path in paths)
                {
                    string problem = _service.Collect(collection, path);
                    if (problem != null) MessageBox.Show(problem, "桌面收纳夹", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                RefreshCollections();
            };
            ContextMenu menu = new ContextMenu();
            MenuItem open = new MenuItem { Header = "打开" };
            open.Click += delegate { new ItemsWindow(_service, collection, RefreshCollections).Show(); };
            MenuItem rename = new MenuItem { Header = "重命名" };
            rename.Click += delegate
            {
                string name = InputPrompt.Ask("重命名收纳夹", collection.Name);
                if (name == null) return;
                collection.Name = name;
                _service.SaveCollection(collection);
                RefreshCollections();
            };
            MenuItem delete = new MenuItem { Header = "删除并还原项目" };
            delete.Click += delegate
            {
                if (MessageBox.Show("删除此收纳夹并还原其中所有项目？", "桌面收纳夹", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                string problem = _service.DeleteCollection(collection);
                if (problem != null)
                {
                    MessageBox.Show(problem, "桌面收纳夹", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                RefreshCollections();
            };
            MenuItem editCover = new MenuItem { Header = "\u7f16\u8f91\u5c01\u9762" };
            editCover.Click += delegate
            {
                OpenFileDialog dialog = new OpenFileDialog
                {
                    Title = "\u9009\u62e9\u5c01\u9762\u56fe\u7247",
                    InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                    Filter = "Image files|*.jpg;*.jpeg;*.png;*.bmp;*.gif|All files|*.*",
                    CheckFileExists = true,
                    Multiselect = false
                };
                if (dialog.ShowDialog() != true) return;
                try
                {
                    _service.SetCoverImage(collection, dialog.FileName);
                    RefreshCollections();
                }
                catch (Exception exception)
                {
                    MessageBox.Show(exception.Message, "\u7f16\u8f91\u5c01\u9762", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            MenuItem selectCover = new MenuItem { Header = "\u9009\u62e9\u5c01\u9762" };
            selectCover.Click += delegate
            {
                try
                {
                    BuiltinCoverOption selected = CoverGalleryWindow.Choose(this);
                    if (selected == null) return;
                    _service.SetEmbeddedCover(collection, selected.ResourceName, selected.Extension);
                    RefreshCollections();
                }
                catch (Exception exception)
                {
                    MessageBox.Show(exception.Message, "\u9009\u62e9\u5c01\u9762", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            menu.Items.Add(open);
            menu.Items.Add(rename);
            menu.Items.Add(editCover);
            menu.Items.Add(selectCover);
            menu.Items.Add(delete);
            tile.ContextMenu = menu;
            return tile;
        }

        private static ImageBrush CreateCoverBrush(string path)
        {
            try
            {
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(path, UriKind.Absolute);
                image.EndInit();
                image.Freeze();
                return new ImageBrush(image) { Stretch = Stretch.UniformToFill };
            }
            catch
            {
                return null;
            }
        }

        private static Border CreateBubbleCell(CollectedItemRecord item, double scale)
        {
            byte borderAlpha = item == null ? (byte)44 : (byte)126;
            Color tint = item == null ? Color.FromArgb(24, 210, 232, 242) : item.ItemType == "Folder" ? Color.FromArgb(70, 236, 190, 90) : Color.FromArgb(70, 88, 171, 232);
            Border cell = new Border
            {
                Margin = new Thickness(4 * scale),
                Background = new SolidColorBrush(tint),
                BorderBrush = new SolidColorBrush(Color.FromArgb(borderAlpha, 246, 253, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(17 * scale),
                Effect = new DropShadowEffect { BlurRadius = 8, ShadowDepth = 2, Opacity = 0.16, Color = Colors.Black }
            };
            if (item == null) return cell;

            StackPanel content = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Border icon = new Border { Width = 28 * scale, Height = 23 * scale, Background = new SolidColorBrush(Color.FromArgb(125, 20, 45, 65)), CornerRadius = new CornerRadius(6 * scale), Margin = new Thickness(0, 2 * scale, 0, 4 * scale) };
            icon.Child = new TextBlock { Text = item.ItemType == "Folder" ? "DIR" : "APP", FontSize = 8 * scale, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(icon);
            content.Children.Add(new TextBlock { Text = item.DisplayName, Width = 55 * scale, FontSize = 9 * scale, Foreground = Brushes.White, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 24 * scale, TextWrapping = TextWrapping.Wrap });
            cell.Child = content;
            return cell;
        }

        private void CreateCollection()
        {
            CollectionPromptResult prompt = InputPrompt.AskForCollection("New collection", "New collection");
            if (prompt == null) return;
            DesktopCollectionPosition position = DesktopCollectionLayout.PositionForNewCollection(_service.LoadCollections().Count);
            _service.CreateCollection(prompt.Name, position.X, position.Y, prompt.Rows, prompt.Columns);
            RefreshCollections();
        }

        private void CreateCollectionLegacy()
        {
            string name = InputPrompt.Ask("新建收纳夹", "新收纳夹");
            if (name == null) return;
            DesktopCollectionPosition position = DesktopCollectionLayout.PositionForNewCollection(_service.LoadCollections().Count);
            _service.CreateCollection(name, position.X, position.Y);
            RefreshCollections();
        }

        private void RestoreAll()
        {
            if (MessageBox.Show("还原所有已收纳的项目？", "桌面收纳夹", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            string problem = _service.RestoreAll();
            if (problem != null)
            {
                MessageBox.Show(problem, "桌面收纳夹", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            RefreshCollections();
        }

        private void ToggleVisible()
        {
            if (Visibility == Visibility.Visible) Hide(); else Show();
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_isExiting) return;
            e.Cancel = true;
            Hide();
        }

        private void ExitApplication()
        {
            _isExiting = true;
            _trayIcon.Visible = false;
            Close();
        }

        private static bool IsStartupEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
            {
                return key != null && key.GetValue("DesktopOrganizer") != null;
            }
        }

        private static void SetStartupEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
            {
                if (key == null) return;
                if (enabled) key.SetValue("DesktopOrganizer", "\"" + Process.GetCurrentProcess().MainModule.FileName + "\"");
                else key.DeleteValue("DesktopOrganizer", false);
            }
        }
    }
}
