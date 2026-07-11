using System;
using System.Windows;

namespace DesktopOrganizer
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application application = new Application();
            application.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.Message, "桌面收纳夹", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            application.Run(new MainWindow());
        }
    }
}
