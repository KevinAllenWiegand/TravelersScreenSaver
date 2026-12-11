using Microsoft.Win32;

namespace Travelers
{
    public static class AppSettings
    {
        public const string MonitorSetting = "monitor";
        public const string UseMultipleMonitorsSetting = "useMultipleMonitors";

        private const string _RegistryKeyPath = @"Software\TravelersScreenSaver";

        public static string GetStringSetting(string key)
        {
            using (var regKey = Registry.CurrentUser.OpenSubKey(_RegistryKeyPath))
            {
                return regKey?.GetValue(key)?.ToString() ?? string.Empty;
            }
        }

        public static int GetIntSetting(string key)
        {
            using (var regKey = Registry.CurrentUser.OpenSubKey(_RegistryKeyPath))
            {
                var value = regKey?.GetValue(key)?.ToString();
                int.TryParse(value, out int result);
                return result;
            }
        }

        public static bool GetBooleanSetting(string key)
        {
            using (var regKey = Registry.CurrentUser.OpenSubKey(_RegistryKeyPath))
            {
                var value = regKey?.GetValue(key)?.ToString();
                bool.TryParse(value, out bool result);
                return result;
            }
        }

        public static void SetStringSetting(string key, string value)
        {
            using (var regKey = Registry.CurrentUser.CreateSubKey(_RegistryKeyPath))
            {
                regKey?.SetValue(key, value ?? string.Empty);
            }
        }

        public static void SetIntSetting(string key, int value)
        {
            using (var regKey = Registry.CurrentUser.CreateSubKey(_RegistryKeyPath))
            {
                regKey?.SetValue(key, value.ToString());
            }
        }

        public static void SetBooleanSetting(string key, bool value)
        {
            using (var regKey = Registry.CurrentUser.CreateSubKey(_RegistryKeyPath))
            {
                regKey?.SetValue(key, value.ToString());
            }
        }
    }
}