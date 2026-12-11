// App paths are chosen on the controlled PC. Peers only receive random IDs and labels.
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Windows.Forms;

internal static class QuickApps {
    const string Catalog = @"SOFTWARE\ReachRemote\QuickApps";
    static string T(string cn, string en, string ja) { return Language.Text(cn, en, ja); }

    static bool IsAllowedExecutable(string value) {
        if (String.IsNullOrWhiteSpace(value)) return false;
        if (value.StartsWith(@"\\", StringComparison.Ordinal) || value.IndexOf('/') >= 0) return false;
        string path;
        try { path = Path.GetFullPath(value); } catch (Exception) { return false; }
        if (path.Length < 4 || !Char.IsLetter(path[0]) || path[1] != ':' || path[2] != '\\') return false;
        if (path.Substring(2).IndexOf(':') >= 0) return false; // Reject NTFS alternate data streams.
        if (!String.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase)) return false;
        if (!File.Exists(path)) return false;
        try {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return false;
            var drive = new DriveInfo(path.Substring(0, 1));
            if (drive.DriveType != DriveType.Fixed) return false;
            string tempDir = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\') + @"\";
            if (path.StartsWith(tempDir, StringComparison.OrdinalIgnoreCase)) return false;
        } catch (Exception) {
            return false;
        }
        return true;
    }

    // This entry point must never elevate, use a shell, or accept an executable path.
    internal static int Open(string id) {
        Guid guid;
        if (!Guid.TryParseExact(id, "N", out guid) || id != guid.ToString("N")) return 2;
        var identity = WindowsIdentity.GetCurrent();
        if (identity.IsSystem || !Environment.UserInteractive ||
            new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return 3;
        using (var apps = Registry.LocalMachine.OpenSubKey(Catalog)) {
            var path = apps == null ? null : apps.GetValue(id) as string;
            if (!IsAllowedExecutable(path)) return 4;
            using (var process = Process.Start(new ProcessStartInfo(path) {
                UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path)
            })) { return process == null ? 5 : 0; }
        }
    }

    internal static int Manage() {
        using (var apps = Registry.LocalMachine.CreateSubKey(Catalog))
        using (var form = new Form {Text=T("可快速启动的应用","Quick launch apps","クイック起動アプリ"), Width=640, Height=390, StartPosition=FormStartPosition.CenterScreen})
        using (var list = new ListBox {Dock=DockStyle.Fill, HorizontalScrollbar=true}) {
            var note = new Label {Text=T("选择允许已授权电脑启动的本机应用。移除后立即停止共享。",
                "Choose local apps that paired computers may open. Removing an app stops sharing it.",
                "許可済みのPCで起動できるアプリを選びます。削除すると共有を停止します。"), Height=52, Dock=DockStyle.Top};
            var buttons = new FlowLayoutPanel { Dock=DockStyle.Bottom, Height=44 };
            var add = new Button {Text=T("添加应用","Add app","追加"), AutoSize=true};
            var remove = new Button {Text=T("移除","Remove","削除"), AutoSize=true};
            Action reload = delegate {
                list.Items.Clear();
                foreach (var id in apps.GetValueNames()) list.Items.Add(new Choice(id, apps.GetValue(id) as string));
            };
            add.Click += delegate {
                using (var file = new OpenFileDialog {Filter="Windows apps (*.exe)|*.exe", InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)}) {
                    if (file.ShowDialog(form) != DialogResult.OK) return;
                    if (!IsAllowedExecutable(file.FileName)) {
                        MessageBox.Show(form, T("请选择本机固定硬盘上的应用程序（.exe），不能选择网络路径、符号链接或临时目录中的文件。",
                            "Choose an application (.exe) on a local fixed drive, outside temporary folders and network shares.",
                            "ローカルの固定ドライブにあるアプリ（.exe）を選んでください。一時フォルダーやネットワーク共有は使用できません。")); return;
                    }
                    if (apps.ValueCount >= 64) { MessageBox.Show(form, T("最多 64 个应用。","Up to 64 apps.","上限は64件です。")); return; }
                    string normalized = Path.GetFullPath(file.FileName);
                    foreach (var id in apps.GetValueNames()) if (String.Equals((string)apps.GetValue(id), normalized, StringComparison.OrdinalIgnoreCase)) return;
                    apps.SetValue(Guid.NewGuid().ToString("N"), normalized, RegistryValueKind.String); reload();
                }
            };
            remove.Click += delegate { var row = list.SelectedItem as Choice; if (row != null) {apps.DeleteValue(row.Id,false); reload();} };
            buttons.Controls.AddRange(new Control[]{add,remove});
            form.Controls.Add(list); form.Controls.Add(note); form.Controls.Add(buttons); reload(); form.ShowDialog();
        }
        return 0;
    }
    sealed class Choice {
        internal readonly string Id;
        readonly string path;
        internal Choice(string id,string path) {Id=id; this.path=path;}
        public override string ToString() {return path;}
    }
}
