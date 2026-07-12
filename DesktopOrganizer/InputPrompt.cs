using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DesktopOrganizer
{
    internal sealed class InputPrompt : Window
    {
        private readonly TextBox _input;
        private readonly ComboBox _layout;

        private InputPrompt(string title, string value, bool chooseLayout)
        {
            Title = title;
            Width = 320;
            Height = chooseLayout ? 190 : 145;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Brushes.White;

            Grid root = new Grid { Margin = new Thickness(16) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
            if (chooseLayout)
            {
                root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
            }
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Content = root;

            _input = new TextBox { Text = value ?? string.Empty, MinWidth = 260, Height = 28 };
            Grid.SetRow(_input, 0);
            root.Children.Add(_input);

            if (chooseLayout)
            {
                _layout = new ComboBox { Height = 28, MinWidth = 260, SelectedIndex = 0 };
                _layout.Items.Add("2 x 2");
                _layout.Items.Add("1 x 2");
                _layout.Items.Add("2 x 1");
                Grid.SetRow(_layout, 2);
                root.Children.Add(_layout);
            }

            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button cancel = new Button { Content = "取消", MinWidth = 68, Margin = new Thickness(0, 0, 8, 0) };
            cancel.Click += delegate { DialogResult = false; };
            Button confirm = new Button { Content = "确定", MinWidth = 68 };
            confirm.Click += delegate { DialogResult = true; };
            actions.Children.Add(cancel);
            actions.Children.Add(confirm);
            Grid.SetRow(actions, chooseLayout ? 4 : 2);
            root.Children.Add(actions);
            Loaded += delegate { _input.Focus(); _input.SelectAll(); };
        }

        internal static string Ask(string title, string initialValue)
        {
            InputPrompt prompt = new InputPrompt(title, initialValue, false);
            return prompt.ShowDialog() == true && !string.IsNullOrWhiteSpace(prompt._input.Text) ? prompt._input.Text.Trim() : null;
        }

        internal static CollectionPromptResult AskForCollection(string title, string initialValue)
        {
            InputPrompt prompt = new InputPrompt(title, initialValue, true);
            if (prompt.ShowDialog() != true || string.IsNullOrWhiteSpace(prompt._input.Text)) return null;
            int rows = 2;
            int columns = 2;
            if (prompt._layout.SelectedIndex == 1) rows = 1;
            if (prompt._layout.SelectedIndex == 2) columns = 1;
            return new CollectionPromptResult { Name = prompt._input.Text.Trim(), Rows = rows, Columns = columns };
        }
    }

    internal sealed class CollectionPromptResult
    {
        internal string Name { get; set; }
        internal int Rows { get; set; }
        internal int Columns { get; set; }
    }
}
