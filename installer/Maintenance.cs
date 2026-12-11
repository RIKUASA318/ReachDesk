using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

internal static class Maintenance {
    // Use the cached bootstrapper registered by Burn, including on relocated installs.
    internal static int Uninstall() {
        try {
            using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (var state = machine.OpenSubKey(@"Software\ReachRemote\InstallState\ReachRemote")) {
                if (state == null) throw new IOException();
                var language = state.GetValue("SetupLanguage") as string;
                if (!String.IsNullOrEmpty(language)) Language.Set(language);
                var installLoc = state.GetValue("InstallLocation") as string;
                if (!String.IsNullOrEmpty(installLoc)) {
                    var uninstaller = Path.Combine(installLoc.Trim().TrimEnd('\\'), "ReachUninstall.exe");
                    if (File.Exists(uninstaller)) {
                        Process.Start(new ProcessStartInfo(uninstaller, "--uninstall") { UseShellExecute = false });
                        return 0;
                    }
                }
                Guid id;
                if (Guid.TryParse(state.GetValue("BundleId") as string, out id)) {
                    var key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + id.ToString("B");
                    using (var registration = machine.OpenSubKey(key)) {
                        var path = registration == null ? null : registration.GetValue("BundleCachePath") as string;
                        if (!File.Exists(path)) throw new IOException();
                        Process.Start(new ProcessStartInfo(path, "/uninstall") { UseShellExecute = false });
                    }
                } else {
                    if (!Guid.TryParse(state.GetValue("MsiProductCode") as string, out id)) throw new IOException();
                    Process.Start(Path.Combine(Environment.SystemDirectory, "msiexec.exe"), "/x " + id.ToString("B"));
                }
                return 0;
            }
        } catch (Exception) {
            MessageBox.Show(Language.Text("请从 Windows 的「已安装的应用」卸载 YoriDesk。",
                "Open Installed apps in Windows to uninstall YoriDesk.",
                "Windows の「インストールされているアプリ」から YoriDesk をアンインストールしてください。"), "YoriDesk");
            return 1;
        }
    }
}
