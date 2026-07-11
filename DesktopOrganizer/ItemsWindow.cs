using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopOrganizer.Core;

namespace DesktopOrganizer
{
    internal sealed class ItemsWindow : Window
    {
        private readonly OrganizerService _service;
        private readonly CollectionRecord _collection;
        private readonly WrapPanel _items;
        private readonly Action _onCollectionChanged;

        internal ItemsWindow(OrganizerService service, CollectionRecord collection, Action onCollectionChanged)
        {
            _service = service;
            _collection = collection;
            _onCollectionChanged = onCollectionChanged;
            Title = collection.Name;
            Width = 440;
            Height = 360;
            MinWidth = 320;
            MinHeight = 240;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = Math.Min(collection.DesktopX + 202, SystemParameters.WorkArea.Right - Width - 12);
            Top = collection.DesktopY + 44;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            AllowDrop = true;
            DragOver += OnDragOver;
            Drop += OnDrop;
            Deactivated += delegate { Close(); };

            Border panel = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(226, 30, 43, 55)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(96, 236, 252, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14)
            };
            DockPanel root = new DockPanel();
            panel.Child = root;
            Content = panel;
            ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            _items = new WrapPanel { ItemWidth = 96, ItemHeight = 92 };
            scroll.Content = _items;
            root.Children.Add(scroll);
            Refresh();
        }

        private void OnDragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        }

        private void OnDrop(object sender, DragEventArgs e)
        {
            string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths == null) return;
            foreach (string path in paths)
            {
                string problem = _service.Collect(_collection, path);
                if (problem != null) MessageBox.Show(problem, "桌面收纳夹", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            Refresh();
            _onCollectionChanged();
        }

        private void Refresh()
        {
            _items.Children.Clear();
            List<CollectedItemRecord> items = _service.LoadItems(_collection.Id);
            foreach (CollectedItemRecord item in items)
            {
                _items.Children.Add(CreateItem(item));
            }
        }

        private UIElement CreateItem(CollectedItemRecord item)
        {
            Border card = new Border { Width = 86, Height = 80, Margin = new Thickness(4), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            StackPanel content = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            Border mark = new Border { Width = 38, Height = 32, Background = item.ItemType == "Folder" ? new SolidColorBrush(Color.FromRgb(225, 170, 56)) : new SolidColorBrush(Color.FromRgb(68, 137, 216)), CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 2, 0, 6) };
            mark.Child = new TextBlock { Text = item.ItemType == "Folder" ? "DIR" : "APP", Foreground = Brushes.White, FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(mark);
            content.Children.Add(new TextBlock { Text = item.DisplayName, Width = 86, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.Wrap, MaxHeight = 32 });
            card.Child = content;
            card.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ClickCount != 2) return;
                try { _service.Open(item); }
                catch (Exception exception) { MessageBox.Show(exception.Message, "无法打开", MessageBoxButton.OK, MessageBoxImage.Warning); }
            };
            ContextMenu menu = new ContextMenu();
            MenuItem remove = new MenuItem { Header = "移出收纳夹并还原" };
            remove.Click += delegate
            {
                string problem = _service.RemoveItem(item);
                if (problem != null) MessageBox.Show(problem, "桌面收纳夹", MessageBoxButton.OK, MessageBoxImage.Warning);
                Refresh();
                _onCollectionChanged();
            };
            menu.Items.Add(remove);
            card.ContextMenu = menu;
            return card;
        }
    }
}
