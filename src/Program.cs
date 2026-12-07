using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace TaskManagerPro
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            RunInternal(null, null);
        }

        public static void RunFromPowerShell(string scriptPath, string iconPath)
        {
            RunInternal(scriptPath, iconPath);
        }

        private static void RunInternal(string scriptPath, string iconPath)
        {
            NativeApi.LauncherScriptPath = scriptPath;
            NativeApi.EnablePerMonitorDpi();

            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                try
                {
                    Exception ex = e.ExceptionObject as Exception;
                    MessageBox.Show("Unexpected error: " + (ex != null ? ex.Message : "Unknown"), "Task Manager", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch { }
            };

            Application app = Application.Current;
            bool createdApp = false;
            if (app == null)
            {
                app = new Application();
                createdApp = true;
            }
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
            {
                e.Handled = true;
            };

            app.Resources.MergedDictionaries.Add(Theme.BuildFluentDarkResources());

            MainWindow win = new MainWindow();
            if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
            {
                try
                {
                    win.Icon = BitmapFrame.Create(new Uri(iconPath, UriKind.Absolute));
                }
                catch { }
            }

            if (createdApp)
                app.Run(win);
            else
                win.ShowDialog();
        }
    }
}
