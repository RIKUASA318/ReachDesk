// Compiled into the Windows installer. Only the public Reach release channel is accepted.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal static class ReachUpdate {
    const int Build = BUILD_NUMBER;
    const string ClientVersion = "REACH_VERSION";
    const string Repo = "RIKUASA318/ReachDesktop";
    const string Title = "Reach 远程 · 在线更新";
    const string Asset = "ReachRemote-x64.msi";
    static string Root = AppDomain.CurrentDomain.BaseDirectory;
    static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromMinutes(8) };
    sealed class Release { public string name { get; set; } public string tag_name { get; set; } public bool prerelease { get; set; } public bool draft { get; set; } }

    [STAThread]
    static int Main(string[] args) {
        int rootArg = Array.IndexOf(args, "--root");
        if (rootArg >= 0) {
            if (rootArg + 1 >= args.Length) return 1;
            Root = Path.GetFullPath(args[rootArg + 1]);
        }
        bool quiet = Array.IndexOf(args, "--startup") >= 0;
        bool probe = Array.IndexOf(args, "--verify-channel") >= 0;
        using (var mutex = new Mutex(false, @"Local\ReachRemote.Update")) {
            try { if (!mutex.WaitOne(0)) { if (!quiet && !probe) Show("另一个更新窗口正在运行。"); return 0; } }
            catch (AbandonedMutexException) { /* prior updater terminated */ }
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Client.DefaultRequestHeaders.UserAgent.ParseAdd("ReachRemote-Updater/" + ClientVersion);
            try { return Run(quiet, probe); }
            catch (OperationCanceledException) {
                if (!quiet && !probe) Show("检查或下载更新超时。请确认网络能够访问 GitHub，然后重新检查更新。");
                return 1;
            }
            catch (Exception ex) {
                if (!quiet && !probe) Show("更新未完成。\n" + ex.GetBaseException().Message);
                return 1;
            }
        }
    }

    static void Show(string message) { MessageBox.Show(message, Title); }
    static bool Confirm(string message) {
        return MessageBox.Show(message, Title, MessageBoxButtons.OKCancel,
            MessageBoxIcon.Information, MessageBoxDefaultButton.Button2) == DialogResult.OK;
    }

    static int Run(bool quiet, bool probe) {
        string raw;
        using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
        using (var response = Client.GetAsync("https://api.github.com/repos/" + Repo + "/releases/latest", deadline.Token).GetAwaiter().GetResult()) {
            response.EnsureSuccessStatusCode();
            raw = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        }
        var rel = new JavaScriptSerializer().Deserialize<Release>(raw);
        var tag = Regex.Match(rel.tag_name ?? "", @"^preview-([1-9][0-9]{0,8})$");
        if (!tag.Success || rel.draft || rel.prerelease) throw new Exception("发布渠道返回了未知版本。");
        int next = Int32.Parse(tag.Groups[1].Value);
        if (next < Build || (next == Build && !probe)) {
            if (!quiet && !probe) Show("当前已是最新版本（" + ClientVersion + "）。");
            return 0;
        }
        var label = Regex.Match(rel.name ?? "", @"(?:^|\s)v?([0-9]+\.[0-9]+\.[0-9]+)$");
        string update = label.Success ? ClientVersion + " → " + label.Groups[1].Value : "有新版本可用";
        if (!probe && !Confirm("发现 Reach 远程更新：" + update + "。\n现在下载安装包并验证发布签名？")) return 0;
        string dir = Path.Combine(Path.GetTempPath(), "ReachUpdate-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            string baseUrl = "https://github.com/" + Repo + "/releases/download/" + rel.tag_name + "/";
            string manifest = Path.Combine(dir, "reach-update.txt");
            string bundle = Path.Combine(dir, "reach-update.sigstore.json");
            string msi = Path.Combine(dir, Asset);
            Download(baseUrl, manifest, 4096);
            Download(baseUrl, bundle, 262144);
            string identity = "https://github.com/" + Repo + "/.github/workflows/verify.yml@refs/heads/main";
            if (Execute(Path.Combine(Root, "reach-verifier.exe"),
                "verify-blob --bundle " + Q(bundle) + " --certificate-identity " + identity +
                " --certificate-oidc-issuer https://token.actions.githubusercontent.com " + Q(manifest), false) != 0)
                throw new Exception("发布签名校验失败，请检查网络后重试。");
            var match = Regex.Match(File.ReadAllText(manifest),
                @"\AReachRemote-x64\n([0-9]+)\n([0-9]+)\n([a-f0-9]{64})\n\z");
            if (!match.Success || Int32.Parse(match.Groups[1].Value) != next)
                throw new Exception("签名清单与发布版本不匹配。");
            long size = Int64.Parse(match.Groups[2].Value);
            if (size <= 0 || size > 512L * 1024 * 1024) throw new Exception("安装包大小异常。");
            if (probe) Download(baseUrl, msi, size);
            else if (!DownloadWithProgress(baseUrl, msi, size)) return 0;
            using (var stream = File.Open(msi, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var sha = SHA256.Create()) {
                string digest = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                if (stream.Length != size || digest != match.Groups[3].Value) throw new Exception("安装包校验失败。");
                if (probe) return 0;
                if (!Confirm("安装包已验证。请保存工作并结束远程会话，然后点击确定升级。")) return 0;
                if (Execute(Path.Combine(Root, "ReachRemote.exe"), "--reach-update-idle", false) != 0)
                    throw new Exception("有正在使用的远程连接，或当前无法确认连接状态。请稍后再试。");
                int result = Execute(Path.Combine(Environment.SystemDirectory, "msiexec.exe"),
                    "/i " + Q(msi) + " /qb /norestart", true);
                if (result == 3010) { Show("更新完成。请重启 Windows 以完成文件替换。"); return 0; }
                if (result != 0) throw new Exception("Windows 安装程序返回 " + result + "。");
            }
            Process.Start(Path.Combine(Root, "ReachRemote.exe"));
            return 0;
        } finally { try { Directory.Delete(dir, true); } catch (IOException) {} }
    }
    static string Q(string path) { return "\"" + path + "\""; }
    static int Execute(string exe, string arguments, bool elevate) {
        var info = new ProcessStartInfo(exe, arguments) { UseShellExecute = elevate, CreateNoWindow = !elevate };
        if (elevate) info.Verb = "runas";
        using (var process = Process.Start(info)) { process.WaitForExit(); return process.ExitCode; }
    }
    static bool DownloadWithProgress(string url, string target, long size) {
        Exception failure = null;
        using (var window = new Form())
        using (var cancel = new CancellationTokenSource()) {
            window.Text = Title;
            window.StartPosition = FormStartPosition.CenterScreen;
            window.ClientSize = new System.Drawing.Size(430, 95);
            window.FormBorderStyle = FormBorderStyle.FixedDialog;
            window.MaximizeBox = false;
            var label = new Label { Left = 16, Top = 12, Width = 400, Text = "正在下载安装包…" };
            var bar = new ProgressBar { Left = 16, Top = 45, Width = 398 };
            window.Controls.Add(label);
            window.Controls.Add(bar);
            bool finished = false;
            window.FormClosing += (sender, args) => {
                if (!finished) {
                    args.Cancel = true;
                    label.Text = "正在取消下载…";
                    cancel.Cancel();
                }
            };
            window.Shown += async (sender, args) => {
                try {
                    await Task.Run(() => Download(url, target, size, percent =>
                        window.BeginInvoke((Action)(() => {
                            bar.Value = percent;
                            label.Text = "正在下载安装包 · " + percent + "%";
                        })), cancel.Token));
                } catch (Exception ex) { failure = ex; }
                finally { finished = true; window.Close(); }
            };
            window.ShowDialog();
            if (cancel.IsCancellationRequested) return false;
            if (failure != null) throw failure;
            return true;
        }
    }

    internal static void Download(string baseUrl, string path, long limit, Action<int> progress = null,
                                  CancellationToken token = default(CancellationToken), int idleMillis = 45000) {
        using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(token)) {
            deadline.CancelAfter(idleMillis);
            try {
                using (var response = Client.GetAsync(baseUrl + Path.GetFileName(path),
                    HttpCompletionOption.ResponseHeadersRead, deadline.Token).GetAwaiter().GetResult()) {
                    response.EnsureSuccessStatusCode();
                    // Framework network streams can ignore a read token after headers arrive.
                    // Closing the response also wakes a blocked read on cancel or timeout.
                    using (deadline.Token.Register(response.Dispose))
                    using (var input = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
                    using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                        byte[] buf = new byte[65536];
                        int previous = -1;
                        while (true) {
                            deadline.CancelAfter(idleMillis);
                            int count = input.ReadAsync(buf, 0, buf.Length, deadline.Token).GetAwaiter().GetResult();
                            deadline.Token.ThrowIfCancellationRequested();
                            if (count == 0) break;
                            if (output.Position + count > limit) throw new IOException("下载文件过大。");
                            output.Write(buf, 0, count);
                            int percent = (int)(output.Position * 100 / limit);
                            if (progress != null && percent != previous) { previous = percent; progress(percent); }
                        }
                    }
                }
            } catch (Exception) {
                if (!deadline.IsCancellationRequested) throw;
                token.ThrowIfCancellationRequested();
                throw new TimeoutException("更新下载长时间没有收到数据。请检查网络后重新点「检查更新」。");
            }
        }
    }
}
