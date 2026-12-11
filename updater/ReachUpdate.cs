// Compiled into the Windows installer. Only the public Reach release channel is accepted.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class ReachUpdate {
    const int Build = BUILD_NUMBER;
    const string ClientVersion = "REACH_VERSION";
    const string Repo = "RIKUASA318/ReachDesk";
    static string Title { get { return Language.Text("Reach 远程 · 在线更新", "ReachDesk · Updates", "ReachDesk · 更新"); } }
    const string Asset = "ReachDesk.exe";
    static string Root = AppDomain.CurrentDomain.BaseDirectory;
    static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromMinutes(8) };
    static readonly HttpClient RedirectClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(30) };

    [STAThread]
    static int Main(string[] args) {
        if (args.Length == 2 && args[0] == "--tray-startup") return TrayStartup.Run(args[1]);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 1 && args[0] == "--uninstall") return Maintenance.Uninstall();
        int rootArg = Array.IndexOf(args, "--root");
        if (rootArg >= 0) {
            if (rootArg + 1 >= args.Length) return 1;
            Root = Path.GetFullPath(args[rootArg + 1]);
        }
        bool quiet = Array.IndexOf(args, "--startup") >= 0;
        bool probe = Array.IndexOf(args, "--verify-channel") >= 0;
        using (var mutex = new Mutex(false, @"Local\ReachRemote.Update")) {
            try { if (!mutex.WaitOne(0)) { if (!quiet && !probe) Show(Language.Text("另一个更新窗口正在运行。", "An update window is already open.", "更新画面は既に開いています。")); return 0; } }
            catch (AbandonedMutexException) { /* prior updater terminated */ }
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Client.DefaultRequestHeaders.UserAgent.ParseAdd("ReachRemote-Updater/" + ClientVersion);
            RedirectClient.DefaultRequestHeaders.UserAgent.ParseAdd("ReachRemote-Updater/" + ClientVersion);
            try { return Run(quiet, probe); }
            catch (OperationCanceledException) {
                if (!quiet && !probe) Show(Language.Text("检查或下载更新超时。请确认网络能够访问 GitHub，然后重新检查更新。", "The update request timed out. Check your connection to GitHub and try again.", "更新がタイムアウトしました。GitHub への接続を確認して再試行してください。"));
                return 1;
            }
            catch (Exception ex) {
                if (!quiet && !probe) Show(Language.Text("更新未完成。\n", "Update incomplete.\n", "更新が完了しませんでした。\n") + ex.GetBaseException().Message);
                return 1;
            }
        }
    }

    static void Show(string message) { Prompt(message, false); }
    static bool Confirm(string message) { return Prompt(message, true); }

    static bool Prompt(string message, bool confirm) {
        using (var form = new Form())
        using (var headingFont = new Font(SystemFonts.MessageBoxFont.FontFamily, 13, FontStyle.Bold))
        using (var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
        using (var image = icon.ToBitmap()) {
            form.Text = Title;
            form.Icon = icon;
            form.Font = SystemFonts.MessageBoxFont;
            form.AutoScaleDimensions = new SizeF(96, 96);
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MinimizeBox = form.MaximizeBox = false;
            form.BackColor = SystemColors.Window;
            form.ForeColor = SystemColors.WindowText;
            form.AutoSize = true;
            form.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            var body = new TableLayoutPanel {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2, RowCount = 3, Padding = new Padding(20)
            };
            body.Controls.Add(new PictureBox { Image = image, SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(26, 26), Margin = new Padding(0, 0, 9, 0) }, 0, 0);
            body.Controls.Add(new Label { AutoSize = true, Anchor = AnchorStyles.Left, Font = headingFont,
                Text = Language.Text("Reach 远程更新", "ReachDesk updates", "ReachDeskの更新") }, 1, 0);
            var detail = new Label { AutoSize = true, MinimumSize = new Size(310, 0),
                MaximumSize = new Size(410, 0), Margin = new Padding(0, 16, 0, 18), Text = message };
            body.Controls.Add(detail, 0, 1);
            body.SetColumnSpan(detail, 2);
            var actions = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, WrapContents = false };
            var ok = new Button { Text = Language.Text("确定", "OK", "OK"), AutoSize = true,
                DialogResult = DialogResult.OK, UseVisualStyleBackColor = true };
            if (confirm) {
                var cancel = new Button { Text = Language.Text("取消", "Cancel", "キャンセル"),
                    AutoSize = true, DialogResult = DialogResult.Cancel, UseVisualStyleBackColor = true };
                actions.Controls.Add(cancel);
                form.CancelButton = cancel;
                form.AcceptButton = cancel;
            } else {
                form.AcceptButton = ok;
                form.CancelButton = ok;
            }
            actions.Controls.Add(ok);
            body.Controls.Add(actions, 0, 2);
            body.SetColumnSpan(actions, 2);
            form.Controls.Add(body);
            form.ActiveControl = (Control)form.AcceptButton;
            return form.ShowDialog() == DialogResult.OK;
        }
    }

    internal static bool TryParseReleaseTag(string location, out string tagName, out int buildNumber) {
        tagName = null;
        buildNumber = 0;
        if (String.IsNullOrEmpty(location)) return false;
        var match = Regex.Match(location, @"/" + Regex.Escape(Repo) + @"/releases/tag/(preview-([1-9][0-9]{0,8}))(?:[?#].*)?$", RegexOptions.IgnoreCase);
        if (!match.Success) return false;
        tagName = match.Groups[1].Value;
        return Int32.TryParse(match.Groups[2].Value, out buildNumber);
    }

    static string ResolveLatestRelease(out int next) {
        // Resolve the /releases/latest HTTP redirect directly instead of calling api.github.com
        // so shared IPs never hit GitHub's 60 req/hr unauthenticated REST API rate limit.
        string targetLocation = null;
        using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
        using (var request = new HttpRequestMessage(HttpMethod.Head, "https://github.com/" + Repo + "/releases/latest"))
        using (var response = RedirectClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token).GetAwaiter().GetResult()) {
            int status = (int)response.StatusCode;
            if (status >= 300 && status < 400 && response.Headers.Location != null) {
                targetLocation = response.Headers.Location.ToString();
            } else if (response.IsSuccessStatusCode && response.RequestMessage != null && response.RequestMessage.RequestUri != null) {
                targetLocation = response.RequestMessage.RequestUri.AbsoluteUri;
            } else {
                response.EnsureSuccessStatusCode();
            }
        }
        string tagName;
        if (!TryParseReleaseTag(targetLocation, out tagName, out next))
            throw new Exception(Language.Text("发布渠道返回了未知版本。", "Unrecognized release version.", "リリースのバージョンを確認できません。"));
        return tagName;
    }

    static string TryFetchDisplayVersion(string baseUrl) {
        try {
            using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
            using (var response = Client.GetAsync(baseUrl + "reach-version.txt", HttpCompletionOption.ResponseHeadersRead, deadline.Token).GetAwaiter().GetResult()) {
                if (!response.IsSuccessStatusCode) return null;
                string raw = response.Content.ReadAsStringAsync().GetAwaiter().GetResult().Trim();
                return Regex.IsMatch(raw, @"\A[0-9]+\.[0-9]+\.[0-9]+\z") ? raw : null;
            }
        } catch (Exception) {
            return null;
        }
    }

    static int Run(bool quiet, bool probe) {
        int next;
        string tagName = ResolveLatestRelease(out next);
        if (next < Build || (next == Build && !probe)) {
            if (!quiet && !probe) Show(Language.Text("当前已是最新版本（", "You are up to date (", "最新バージョンです（") + ClientVersion + Language.Text("）。", ").", "）。"));
            return 0;
        }
        string baseUrl = "https://github.com/" + Repo + "/releases/download/" + tagName + "/";
        string nextVersion = probe ? null : TryFetchDisplayVersion(baseUrl);
        string update = nextVersion != null ? ClientVersion + " → " + nextVersion : Language.Text("有新版本可用", "An update is available", "更新があります");
        if (!probe && !Confirm(Language.Text("发现 Reach 远程更新：", "ReachDesk update: ", "ReachDeskの更新：") + update + Language.Text("。\n现在下载安装包并验证发布签名？", ".\nDownload the installer and verify its signature?", "。\nインストーラーをダウンロードし、署名を検証しますか？"))) return 0;
        string dir = Path.Combine(Path.GetTempPath(), "ReachUpdate-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            string manifest = Path.Combine(dir, "reach-update.txt");
            string bundle = Path.Combine(dir, "reach-update.sigstore.json");
            string installer = Path.Combine(dir, Asset);
            Download(baseUrl, manifest, 4096);
            Download(baseUrl, bundle, 262144);
            string identity = "https://github.com/" + Repo + "/.github/workflows/verify.yml@refs/heads/main";
            if (!SigstoreVerifier.Verify(File.ReadAllBytes(manifest), File.ReadAllText(bundle), identity,
                "https://token.actions.githubusercontent.com"))
                throw new Exception(Language.Text("发布签名校验失败，请检查网络后重试。", "Release signature verification failed. Check your connection and retry.", "リリース署名を検証できません。接続を確認して再試行してください。"));
            var match = Regex.Match(File.ReadAllText(manifest),
                @"\A" + Regex.Escape(Asset) + @"\n([0-9]+)\n([0-9]+)\n([a-f0-9]{64})\n\z");
            if (!match.Success || Int32.Parse(match.Groups[1].Value) != next)
                throw new Exception(Language.Text("签名清单与发布版本不匹配。", "The signed manifest does not match this release.", "署名された情報がリリースと一致しません。"));
            long size = Int64.Parse(match.Groups[2].Value);
            if (size <= 0 || size > 512L * 1024 * 1024) throw new Exception(Language.Text("安装包大小异常。", "Unexpected installer size.", "インストーラーのサイズが正しくありません。"));
            if (probe) Download(baseUrl, installer, size);
            else if (!DownloadWithProgress(baseUrl, installer, size)) return 0;
            using (var stream = File.Open(installer, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var sha = SHA256.Create()) {
                string digest = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                if (stream.Length != size || digest != match.Groups[3].Value) throw new Exception(Language.Text("安装包校验失败。", "Installer verification failed.", "インストーラーの検証に失敗しました。"));
                if (probe) return 0;
                if (!Confirm(Language.Text("安装包已验证。请保存工作并结束远程会话，然后点击确定升级。", "Installer verified. Save your work and end remote sessions, then select OK to update.", "検証が完了しました。作業を保存し、遠隔セッションを終了してから OK で更新してください。"))) return 0;
                if (Execute(Path.Combine(Root, "ReachRemote.exe"), "--reach-update-idle", false) != 0)
                    throw new Exception(Language.Text("有正在使用的远程连接，或当前无法确认连接状态。请稍后再试。", "A remote session is active or its status could not be checked. Try again later.", "使用中のセッションがあるか、状態を確認できません。後でもう一度お試しください。"));
                int result;
                try {
                    result = Execute(installer, "/passive /norestart", true);
                } catch (Win32Exception ex) {
                    if (ex.NativeErrorCode == 1223) return 0;
                    throw;
                }
                if (result == 3010) { Show(Language.Text("更新完成。请重启 Windows 以完成文件替换。", "Updated. Restart Windows to finish replacing the files.", "更新しました。Windows を再起動して完了してください。")); return 0; }
                if (result != 0) throw new Exception(Language.Text("Windows 安装程序返回 ", "Windows Installer returned ", "Windows インストーラーの終了コード：") + result + Language.Text("。", ".", "。"));
            }
            Process.Start(Path.Combine(Root, "ReachRemote.exe"));
            return 0;
        } finally { try { Directory.Delete(dir, true); } catch (IOException) {} }
    }
    static int Execute(string exe, string arguments, bool elevate) {
        var info = new ProcessStartInfo(exe, arguments) { UseShellExecute = elevate, CreateNoWindow = !elevate };
        if (elevate) info.Verb = "runas";
        using (var process = Process.Start(info)) { process.WaitForExit(); return process.ExitCode; }
    }
    static bool DownloadWithProgress(string url, string target, long size) {
        Exception failure = null;
        using (var window = new Form())
        using (var cancel = new CancellationTokenSource()) {
            window.AutoScaleDimensions = new SizeF(96, 96);
            window.AutoScaleMode = AutoScaleMode.Dpi;
            window.Text = Title;
            window.StartPosition = FormStartPosition.CenterScreen;
            window.ClientSize = new System.Drawing.Size(430, 95);
            window.FormBorderStyle = FormBorderStyle.FixedDialog;
            window.MaximizeBox = false;
            var label = new Label { Left = 16, Top = 12, Width = 400, Text = Language.Text("正在下载安装包…", "Downloading installer…", "インストーラーをダウンロード中…") };
            var bar = new ProgressBar { Left = 16, Top = 45, Width = 398 };
            window.Controls.Add(label);
            window.Controls.Add(bar);
            bool finished = false;
            window.FormClosing += (sender, args) => {
                if (!finished) {
                    args.Cancel = true;
                    label.Text = Language.Text("正在取消下载…", "Cancelling download…", "ダウンロードを取り消しています…");
                    cancel.Cancel();
                }
            };
            window.Shown += async (sender, args) => {
                try {
                    await Task.Run(() => Download(url, target, size, percent =>
                        window.BeginInvoke((Action)(() => {
                            bar.Value = percent;
                            label.Text = Language.Text("正在下载安装包 · ", "Downloading installer · ", "ダウンロード中 · ") + percent + "%";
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
                            if (output.Position + count > limit) throw new IOException(Language.Text("下载文件过大。", "The downloaded file is too large.", "ダウンロードしたファイルが大きすぎます。"));
                            output.Write(buf, 0, count);
                            int percent = (int)(output.Position * 100 / limit);
                            if (progress != null && percent != previous) { previous = percent; progress(percent); }
                        }
                    }
                }
            } catch (Exception) {
                if (!deadline.IsCancellationRequested) throw;
                token.ThrowIfCancellationRequested();
                throw new TimeoutException(Language.Text("更新下载长时间没有收到数据。请检查网络后重新点「检查更新」。", "The download stalled. Check your connection and try again.", "ダウンロードが停止しました。ネットワークを確認して再試行してください。"));
            }
        }
    }
}
