// The host owner's local Windows administrator confirmation controls the grant list.
using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Windows.Forms;

internal static class ReachPairing {
    const string Path = @"SOFTWARE\ReachRemote\PairedControllers";
    const string Title = "Reach 远程 · 已授权电脑";
    [STAThread]
    static int Main(string[] args) {
        bool grant = args.Length == 4 && args[0] == "add"
            && Regex.IsMatch(args[1], @"\A[a-f0-9]{64}\z")
            && Regex.IsMatch(args[2], @"\A[A-Za-z0-9_-]{1,64}\z") && Regex.IsMatch(args[3], @"\A[0-9]{1,10}\z");
        if (!grant && !(args.Length == 1 && args[0] == "manage")) return 2;
        try {
            if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)) {
                var info = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, String.Join(" ", args));
                info.UseShellExecute = true;
                info.Verb = "runas";
                using (var process = Process.Start(info)) { process.WaitForExit(); return process.ExitCode; }
            }
            Application.EnableVisualStyles();
            if (grant) {
                if (MessageBox.Show("允许设备 " + args[2] + " 今后在无人值守时连接这台电脑？\n\n请与发起连接的电脑核对设备密钥指纹：" +
                    args[1].Substring(0, 16) + "\n可在「设置 → 安全 → 已授权电脑」撤销。", Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return 1;
                var app = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ReachRemote.exe");
                var query = new ProcessStartInfo(app, "--reach-pairing-check " + args[3] + " " + args[1] + " " + args[2]) {
                    UseShellExecute = false, CreateNoWindow = true
                };
                using (var check = Process.Start(query)) {
                    check.WaitForExit();
                    if (check.ExitCode != 0) {
                        MessageBox.Show("请先结束其他远程会话，再从仍在等待的连接请求中授权。", Title);
                        return 2;
                    }
                }
                using (var key = Registry.LocalMachine.CreateSubKey(Path)) key.SetValue(args[1], args[2], RegistryValueKind.String);
            } else {
                using (var form = new Form { Text = Title, Width = 480, Height = 320, StartPosition = FormStartPosition.CenterScreen })
                using (var list = new ListBox { Dock = DockStyle.Fill, DisplayMember = "Label" })
                using (var remove = new Button { Text = "撤销所选电脑的授权", Dock = DockStyle.Bottom, Enabled = false, Height = 38 })
                using (var key = Registry.LocalMachine.CreateSubKey(Path)) {
                    foreach (var name in key.GetValueNames()) {
                        if (Regex.IsMatch(name, @"\A[a-f0-9]{64}\z"))
                            list.Items.Add(new Device { Key = name, Label = key.GetValue(name) + "  ·  " + name.Substring(0, 16) });
                    }
                    var hint = new Label { Dock = DockStyle.Top, Height = 32,
                        Text = list.Items.Count == 0 ? "当前没有已授权的电脑" : "撤销后，该电脑下次连接需要在本机重新确认。" };
                    list.SelectedIndexChanged += (s, e) => remove.Enabled = list.SelectedItem != null;
                    remove.Click += (s, e) => {
                        var device = list.SelectedItem as Device;
                        if (device == null) return;
                        key.DeleteValue(device.Key, false);
                        list.Items.Remove(device);
                        if (list.Items.Count == 0) hint.Text = "当前没有已授权的电脑";
                    };
                    form.Controls.Add(list);
                    form.Controls.Add(remove);
                    form.Controls.Add(hint);
                    Application.Run(form);
                }
            }
            return 0;
        } catch (Win32Exception ex) {
            if (ex.NativeErrorCode == 1223) return 1;
            MessageBox.Show(ex.Message, Title); return 2;
        } catch (Exception ex) { MessageBox.Show(ex.Message, Title); return 2; }
    }
    sealed class Device { public string Key { get; set; } public string Label { get; set; } }
}
