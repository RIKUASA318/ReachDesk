// The MSI registers one machine-wide shortcut in the Windows Startup folder.
using System;
using System.IO;
using System.Diagnostics;
using System.Security.Principal;
using Microsoft.Win32;

internal static class TrayStartup {
    const string Link = "ReachRemote Tray.lnk";
    const string Approval = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";
    // Exit codes returned to the settings page: on, off, absent, write/read failure.
    internal static int Run(string action) {
        try {
            var folder = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);
            if (!File.Exists(Path.Combine(folder, Link))) return 2;
            using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) {
                if (action == "read") {
                    using (var key = machine.OpenSubKey(Approval)) {
                        var entry = key == null ? null : key.GetValue(Link) as byte[];
                        return entry == null || entry.Length == 0 || (entry[0] & 1) == 0 ? 0 : 1;
                    }
                }
                if (action != "on" && action != "off") return 3;
                using (var identity = WindowsIdentity.GetCurrent()) {
                    if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) {
                        var info = new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,
                            "--tray-startup " + action) { UseShellExecute = true, Verb = "runas" };
                        using (var child = Process.Start(info)) {
                            child.WaitForExit();
                            return child.ExitCode;
                        }
                    }
                }
                using (var key = machine.CreateSubKey(Approval)) {
                    if (action == "on") {
                        key.DeleteValue(Link, false);
                    } else {
                        var state = new byte[12];
                        state[0] = 3;
                        BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(state, 4);
                        key.SetValue(Link, state, RegistryValueKind.Binary);
                    }
                }
                return Run("read");
            }
        } catch (Exception e) {
            Trace.TraceError("Cannot access the ReachDesk startup entry: " + e.Message);
            return 3;
        }
    }
}
