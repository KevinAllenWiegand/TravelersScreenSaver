using System;
using System.Diagnostics;

namespace Travelers
{
    public static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            //args = new[] { "/s" };

            // No arguents means show the settings screen.
            if (args == null || args.Length == 0)
            {
                if (Debugger.IsAttached)
                {
                    args = new[] { "/s" };
                }
                else
                {
                    using (var settingsForm = new _SettingsForm())
                    {
                        settingsForm.ShowDialog();
                    }

                    return;
                }
            }

            // /c means to show the settings, possibly with a parent.
            if (args != null && args.Length > 0 && args[0].Trim().ToLower().StartsWith("/c"))
            {
                var parts = args[0].Split(new string[] { ":", " " }, StringSplitOptions.RemoveEmptyEntries);
                var hwndString = parts.Length > 0 ? parts[parts.Length - 1] : String.Empty;
                long hwnd;

                long.TryParse(hwndString, out hwnd);

                using (var settingsForm = new _SettingsForm())
                {
                    if (hwnd > 0)
                    {
                        settingsForm.ShowDialog(new ParentHwndWrapper((IntPtr)hwnd));
                    }
                    else
                    {
                        settingsForm.ShowDialog();
                    }
                }

                return;
            }

            // /s means to run the screen saver.
            if (args != null && args.Length > 0 && args[0].Trim().ToLower() == "/s")
            {
                System.IO.Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);

                var screens = System.Windows.Forms.Screen.AllScreens;
                var useMultipleMonitors = AppSettings.GetBooleanSetting(AppSettings.UseMultipleMonitorsSetting)
                                          && screens.Length > 1;
                System.Windows.Forms.Screen[] screensToUse;

                if (useMultipleMonitors)
                {
                    screensToUse = screens;
                }
                else
                {
                    var monitorSetting = AppSettings.GetIntSetting(AppSettings.MonitorSetting);
                    var selectedScreen = System.Windows.Forms.Screen.PrimaryScreen;
                    if (monitorSetting > 0 && monitorSetting - 1 < screens.Length)
                    {
                        selectedScreen = screens[monitorSetting - 1];
                    }

                    screensToUse = new[] { selectedScreen };
                }

                System.Windows.Forms.Application.EnableVisualStyles();
                System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
                using (var context = new ScreenSaverApplicationContext(screensToUse))
                {
                    System.Windows.Forms.Application.Run(context);
                }
            }
        }
    }
}
