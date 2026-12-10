// Explorer owns approval for the MSI's common shortcut. Each signed-in user
// can independently opt out of starting the tray from that shortcut.
using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

internal static class TrayStartup {
    const string Link = "ReachRemote Tray.lnk";
    const string Approval = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";
    const string Settings = @"Software\ReachRemote";
    const string Preference = "StartTrayAtSignIn";

    static bool DisabledByWindows(RegistryKey hive) {
        using (var key = hive.OpenSubKey(Approval)) {
            var state = key == null ? null : key.GetValue(Link) as byte[];
            return state != null && state.Length > 0 && (state[0] & 1) != 0;
        }
    }

    // 0 enabled, 1 disabled for this user, 2 not installed, 3 failure, 4 disabled by Windows.
    internal static int Run(string action) {
        try {
            if (action != "read" && action != "on" && action != "off" && action != "login") return 3;
            var folder = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);
            if (!File.Exists(Path.Combine(folder, Link))) return 2;
            using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (var user = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) {
                if (DisabledByWindows(machine) || DisabledByWindows(user)) return 4;
                if (action == "on" || action == "off") {
                    using (var key = user.CreateSubKey(Settings)) {
                        key.SetValue(Preference, action == "on" ? 1 : 0, RegistryValueKind.DWord);
                    }
                }
                using (var key = user.OpenSubKey(Settings)) {
                    if (key != null && Object.Equals(key.GetValue(Preference), 0)) return 1;
                }
                if (action == "login") {
                    string root = AppDomain.CurrentDomain.BaseDirectory;
                    using (Process.Start(new ProcessStartInfo(Path.Combine(root, "ReachRemote.exe"), "--tray") {
                        WorkingDirectory = root, UseShellExecute = false
                    })) {}
                }
                return 0;
            }
        } catch (Exception e) {
            Trace.TraceError("Cannot access the ReachDesk startup entry: " + e.Message);
            return 3;
        }
    }
}
