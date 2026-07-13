using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DesktopOrganizer
{
    internal sealed class BuiltinCoverOption
    {
        internal BuiltinCoverOption(string resourceName, string extension, string label)
        {
            ResourceName = resourceName;
            Extension = extension;
            Label = label;
        }

        internal string ResourceName { get; private set; }
        internal string Extension { get; private set; }
        internal string Label { get; private set; }
    }

    internal sealed class CoverGalleryWindow : Window
    {
        private static readonly BuiltinCoverOption[] Covers =
        {
            new BuiltinCoverOption("DesktopOrganizer.Covers.Cover1.png", ".png", "\u5c01\u9762 1"),
            new BuiltinCoverOption("DesktopOrganizer.Covers.Cover2.png", ".png", "\u5c01\u9762 2"),
            new BuiltinCoverOption("DesktopOrganizer.Covers.Cover3.jpg", ".jpg", "\u5c01\u9762 3"),
            new BuiltinCoverOption("DesktopOrganizer.Covers.Cover4.jpg", ".jpg", "\u5c01\u9762 4")
        };

        private CoverGalleryWindow()
        {
            Title = "\u9009\u62e9\u5c01\u9762";
            Width = 520;
            Height = 360;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            Background = new SolidColorBrush(Color.FromRgb(243, 246, 249));

            Grid root = new Grid { Margin = new Thickness(14) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Content = root;

            TextBlock heading = new TextBlock
            {
                Text = "\u9009\u62e9\u4e00\u5f20\u5185\u7f6e\u56fe\u7247\u4f5c\u4e3a\u6536\u7eb3\u5939\u5c01\u9762",
                FontSize = 15,
                Foreground = new SolidColorBrush(Color.FromRgb(31, 45, 58)),
                Margin = new Thickness(6, 2, 6, 0)
            };
            root.Children.Add(heading);

            Grid gallery = new Grid();
            gallery.RowDefinitions.Add(new RowDefinition());
            gallery.RowDefinitions.Add(new RowDefinition());
            gallery.ColumnDefinitions.Add(new ColumnDefinition());
            gallery.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetRow(gallery, 2);
            root.Children.Add(gallery);

            for (int index = 0; index < Covers.Length; index++)
            {
                BuiltinCoverOption option = Covers[index];
                Button button = new Button
                {
                    Tag = option,
                    ToolTip = option.Label,
                    Margin = new Thickness(6),
                    Padding = new Thickness(3),
                    Background = Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(177, 190, 202)),
                    BorderThickness = new Thickness(1),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                button.Content = new Image
                {
                    Source = LoadCover(option.ResourceName),
                    Stretch = Stretch.UniformToFill,
                    Width = 218,
                    Height = 116
                };
                button.Click += SelectCover;
                Grid.SetRow(button, index / 2);
                Grid.SetColumn(button, index % 2);
                gallery.Children.Add(button);
            }
        }

        internal BuiltinCoverOption SelectedCover { get; private set; }

        internal static BuiltinCoverOption Choose(Window owner)
        {
            CoverGalleryWindow gallery = new CoverGalleryWindow { Owner = owner };
            return gallery.ShowDialog() == true ? gallery.SelectedCover : null;
        }

        private void SelectCover(object sender, RoutedEventArgs e)
        {
            SelectedCover = (BuiltinCoverOption)((Button)sender).Tag;
            DialogResult = true;
        }

        private static ImageSource LoadCover(string resourceName)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (stream == null) throw new InvalidOperationException("\u5185\u7f6e\u5c01\u9762\u8d44\u6e90\u7f3a\u5931\uff1a" + resourceName);
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }
    }
}
