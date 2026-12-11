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

                // Check if this is a child process assigned to a specific monitor index
                int? assignedMonitorIndex = null;

                foreach (var arg in args)
                {
                    if (arg.Trim().ToLower().StartsWith("/monitor:"))
                    {
                        if (int.TryParse(arg.Substring(9), out int idx))
                        {
                            assignedMonitorIndex = idx;
                        }
                    }
                }

                bool useMultipleMonitors = AppSettings.GetBooleanSetting(AppSettings.UseMultipleMonitorsSetting)
                                           && System.Windows.Forms.Screen.AllScreens.Length > 1;

                // If multi-monitor is enabled and we haven't assigned a monitor yet, act as coordinator
                if (useMultipleMonitors && assignedMonitorIndex == null)
                {
                    var childProcesses = new System.Collections.Generic.List<Process>();
                    string exePath = Process.GetCurrentProcess().MainModule.FileName;

                    for (int i = 0; i < System.Windows.Forms.Screen.AllScreens.Length; i++)
                    {
                        var startInfo = new ProcessStartInfo(exePath, $"/s /monitor:{i}")
                        {
                            UseShellExecute = false
                        };
                        childProcesses.Add(Process.Start(startInfo));
                    }

                    // Wait until ANY monitor detects mouse/keyboard input and exits
                    while (childProcesses.Count > 0)
                    {
                        foreach (var proc in childProcesses)
                        {
                            if (proc.HasExited)
                            {
                                // Kill all other monitor windows immediately so every screen wakes up together
                                foreach (var other in childProcesses)
                                {
                                    if (!other.HasExited)
                                    {
                                        try { other.Kill(); } catch { }
                                    }
                                }
                                return;
                            }
                        }
                        System.Threading.Thread.Sleep(50);
                    }
                    return;
                }

                // Single-monitor mode OR assigned child monitor process
                using (var game = new TravelersScreenSaver(assignedMonitorIndex))
                {
                    game.Run();
                }
            }
        }
    }
}
