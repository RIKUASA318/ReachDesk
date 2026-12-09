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
    static string Title { get { return Language.Text("Reach 远程 · 已授权电脑", "Reach Remote · Authorized computers", "Reach リモート · 許可済みのパソコン"); } }
    [STAThread]
    static int Main(string[] args) {
        if (args.Length > 0 && args[args.Length - 1].StartsWith("--ui=")) {
            Language.Set(args[args.Length - 1].Substring(5));
            Array.Resize(ref args, args.Length - 1);
        }
        if (args.Length == 2 && args[0] == "open-app") {
            try { return QuickApps.Open(args[1]); } catch { return 5; }
        }
        bool apps = args.Length == 1 && args[0] == "apps";
        bool grant = args.Length == 4 && args[0] == "add"
            && Regex.IsMatch(args[1], @"\A[a-f0-9]{64}\z")
            && Regex.IsMatch(args[2], @"\A[A-Za-z0-9_-]{1,64}\z") && Regex.IsMatch(args[3], @"\A[0-9]{1,10}\z");
        if (!grant && !apps && !(args.Length == 1 && args[0] == "manage")) return 2;
        try {
            if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)) {
                var info = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, String.Join(" ", args) + " --ui=" + Language.Code);
                info.UseShellExecute = true;
                info.Verb = "runas";
                using (var process = Process.Start(info)) { process.WaitForExit(); return process.ExitCode; }
            }
            Application.EnableVisualStyles();
            if (apps) return QuickApps.Manage();
            if (grant) {
                if (MessageBox.Show(Language.Text("允许设备 ", "Allow device ", "デバイス ") + args[2] + Language.Text(" 今后在无人值守时连接这台电脑？\n\n请与发起连接的电脑核对设备密钥指纹：", " to connect unattended?\n\nCompare this fingerprint with the connecting computer: ", " に無人アクセスを許可しますか？\n\n相手の画面の指紋と照合してください：") +
                    args[1].Substring(0, 16) + Language.Text("\n可在「设置 → 安全 → 已授权电脑」撤销。", "\nRevoke access under Settings → Security → Authorized computers.", "\n設定 → セキュリティ → 許可済みのパソコンで取り消せます。"), Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return 1;
                var app = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ReachRemote.exe");
                var query = new ProcessStartInfo(app, "--reach-pairing-check " + args[3] + " " + args[1] + " " + args[2]) {
                    UseShellExecute = false, CreateNoWindow = true
                };
                using (var check = Process.Start(query)) {
                    check.WaitForExit();
                    if (check.ExitCode != 0) {
                        MessageBox.Show(Language.Text("请先结束其他远程会话，再从仍在等待的连接请求中授权。", "End other remote sessions, then approve the pending request on this computer.", "他の遠隔セッションを終了して、このパソコンで待機中の要求を承認してください。"), Title);
                        return 2;
                    }
                }
                using (var key = Registry.LocalMachine.CreateSubKey(Path)) key.SetValue(args[1], args[2], RegistryValueKind.String);
            } else {
                using (var form = new Form { Text = Title, Width = 480, Height = 320, StartPosition = FormStartPosition.CenterScreen })
                using (var list = new ListBox { Dock = DockStyle.Fill, DisplayMember = "Label" })
                using (var remove = new Button { Text = Language.Text("撤销所选电脑的授权", "Revoke selected computer", "選択したパソコンの許可を取り消す"), Dock = DockStyle.Bottom, Enabled = false, Height = 38 })
                using (var key = Registry.LocalMachine.CreateSubKey(Path)) {
                    foreach (var name in key.GetValueNames()) {
                        if (Regex.IsMatch(name, @"\A[a-f0-9]{64}\z"))
                            list.Items.Add(new Device { Key = name, Label = key.GetValue(name) + "  ·  " + name.Substring(0, 16) });
                    }
                    var hint = new Label { Dock = DockStyle.Top, Height = 32,
                        Text = list.Items.Count == 0 ? Language.Text("当前没有已授权的电脑", "No authorized computers", "許可済みのパソコンはありません") : Language.Text("撤销后，该电脑下次连接需要在本机重新确认。", "After revocation, the next connection requires local approval.", "取り消した後は次の接続時に再び許可が必要です。") };
                    list.SelectedIndexChanged += (s, e) => remove.Enabled = list.SelectedItem != null;
                    remove.Click += (s, e) => {
                        var device = list.SelectedItem as Device;
                        if (device == null) return;
                        key.DeleteValue(device.Key, false);
                        list.Items.Remove(device);
                        if (list.Items.Count == 0) hint.Text = Language.Text("当前没有已授权的电脑", "No authorized computers", "許可済みのパソコンはありません");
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
