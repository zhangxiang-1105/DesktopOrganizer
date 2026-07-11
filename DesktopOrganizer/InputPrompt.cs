using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DesktopOrganizer
{
    internal sealed class InputPrompt : Window
    {
        private readonly TextBox _input;

        private InputPrompt(string title, string value)
        {
            Title = title;
            Width = 320;
            Height = 145;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Brushes.White;

            Grid root = new Grid { Margin = new Thickness(16) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Content = root;

            _input = new TextBox { Text = value ?? string.Empty, MinWidth = 260, Height = 28 };
            Grid.SetRow(_input, 0);
            root.Children.Add(_input);

            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button cancel = new Button { Content = "取消", MinWidth = 68, Margin = new Thickness(0, 0, 8, 0) };
            cancel.Click += delegate { DialogResult = false; };
            Button confirm = new Button { Content = "确定", MinWidth = 68 };
            confirm.Click += delegate { DialogResult = true; };
            actions.Children.Add(cancel);
            actions.Children.Add(confirm);
            Grid.SetRow(actions, 2);
            root.Children.Add(actions);
            Loaded += delegate { _input.Focus(); _input.SelectAll(); };
        }

        internal static string Ask(string title, string initialValue)
        {
            InputPrompt prompt = new InputPrompt(title, initialValue);
            return prompt.ShowDialog() == true && !string.IsNullOrWhiteSpace(prompt._input.Text) ? prompt._input.Text.Trim() : null;
        }
    }
}
