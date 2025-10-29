using Microsoft.Win32;
using System;
using System.Windows.Forms;

namespace SpotifyController
{
    internal static class StartupHelper
    {
        public static bool IsInStartup()
        {
            try
            {
                string exePath = Application.ExecutablePath;
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key == null) return false;

                    object value = key.GetValue("SpotifyController");
                    if (value == null) return false;

                    // Compare stored path with current executable path
                    return string.Equals(value.ToString(), exePath, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }
        public static void AddToStartup()
        {
            try
            {
                string exePath = Application.ExecutablePath;
                RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", true);
                if (key != null)
                {
                    key.SetValue("SpotifyController", exePath);
                    key.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to add to startup: " + ex.Message);
            }
        }

        public static void RemoveFromStartup()
        {
            try
            {
                RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", true);
                if (key != null)
                {
                    key.DeleteValue("SpotifyController", false);
                    key.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to remove from startup: " + ex.Message);
            }
        }
    }
}
