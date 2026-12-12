// Unified modern WPF installer & uninstaller for YoriDesk (Yori 远程).
// Single-layer architecture: embeds app.zip directly (no NSIS / WiX Burn / MSI).
// Compiled twice:
//   - ReachDesk.exe      (embeds app.zip + icon.png): full installer & CLI runner
//   - ReachUninstall.exe (embeds icon.png only):      lightweight modern uninstaller
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using WinForms = System.Windows.Forms;

internal static class ReachSetup {
    [STAThread]
    static int Main(string[] args) {
        try {
            bool hasApp = SetupEngine.HasEmbeddedApp();
            bool quiet = false;
            bool uninstall = !hasApp;
            bool applyInstall = false;
            bool applyUninstall = false;
            bool uninstallUi = false;
            string dirArg = null;
            string langArg = null;
            string logPath = null;
            string cleanupTemp = null;
            bool? desktopOpt = null;
            bool? startupOpt = null;

            for (int i = 0; i < args.Length; i++) {
                string a = args[i] ?? "";
                string low = a.ToLowerInvariant();
                if (low == "/quiet" || low == "/qn" || low == "/passive" || low == "--quiet" || low == "-q") {
                    quiet = true;
                } else if (low == "/norestart" || low == "--norestart") {
                    // Accepted for Burn/MSI CLI compatibility.
                } else if (low == "/uninstall" || low == "--uninstall" || low == "/x") {
                    uninstall = true;
                } else if (low == "--apply-install") {
                    applyInstall = true;
                } else if (low == "--apply-uninstall") {
                    applyUninstall = true;
                } else if (low == "--uninstall-ui") {
                    uninstallUi = true;
                    uninstall = true;
                } else if ((low == "/log" || low == "--log") && i + 1 < args.Length) {
                    logPath = args[++i];
                } else if (low == "--dir" && i + 1 < args.Length) {
                    dirArg = args[++i];
                } else if (low == "--lang" && i + 1 < args.Length) {
                    langArg = args[++i];
                } else if (low == "--desktop" && i + 1 < args.Length) {
                    desktopOpt = args[++i] != "0";
                } else if (low == "--startup" && i + 1 < args.Length) {
                    startupOpt = args[++i] != "0";
                } else if (low == "--cleanup-temp" && i + 1 < args.Length) {
                    cleanupTemp = args[++i];
                } else if (low.StartsWith("reachinstallfolder=", StringComparison.Ordinal)) {
                    dirArg = a.Substring("ReachInstallFolder=".Length).Trim('"');
                } else if (low.StartsWith("installfolder=", StringComparison.Ordinal)) {
                    dirArg = a.Substring("INSTALLFOLDER=".Length).Trim('"');
                }
            }

            try {
                // Internal elevated install worker
                if (applyInstall) {
                    string targetDir = string.IsNullOrEmpty(dirArg) ? SetupEngine.DefaultInstallDir() : dirArg;
                    string lang = string.IsNullOrEmpty(langArg) ? SetupEngine.DetectInitialLanguage() : langArg;
                    bool desktop = desktopOpt.HasValue ? desktopOpt.Value : SetupEngine.ReadInstalledFlag("DesktopShortcut", true);
                    bool startup = startupOpt.HasValue ? startupOpt.Value : SetupEngine.ReadInstalledFlag("StartupShortcut", true);
                    return SetupEngine.Install(targetDir, lang, desktop, startup, logPath);
                }

                // Internal elevated uninstall worker
                if (applyUninstall) {
                    return SetupEngine.Uninstall(dirArg, logPath);
                }

                // Headless CLI mode (/quiet or /passive — used by ReachUpdate.exe and CI)
                if (quiet) {
                    if (uninstall) {
                        string installDir = string.IsNullOrEmpty(dirArg) ? SetupEngine.ReadInstalledValue("InstallLocation") : dirArg;
                        if (SetupEngine.IsRunningInsideDir(installDir)) {
                            return SetupEngine.RelaunchUninstallerFromTemp(installDir, true, logPath);
                        }
                        if (!SetupEngine.IsAdministrator()) {
                            string elevArgs = "--apply-uninstall";
                            if (!string.IsNullOrEmpty(installDir)) elevArgs += " --dir " + SetupEngine.Quote(installDir);
                            if (!string.IsNullOrEmpty(logPath)) elevArgs += " --log " + SetupEngine.Quote(logPath);
                            return SetupEngine.RunElevatedSelf(elevArgs);
                        }
                        return SetupEngine.Uninstall(installDir, logPath);
                    } else {
                        string targetDir = string.IsNullOrEmpty(dirArg) ? SetupEngine.DefaultInstallDir() : dirArg;
                        string lang = string.IsNullOrEmpty(langArg) ? SetupEngine.DetectInitialLanguage() : langArg;
                        bool desktop = desktopOpt.HasValue ? desktopOpt.Value : SetupEngine.ReadInstalledFlag("DesktopShortcut", true);
                        bool startup = startupOpt.HasValue ? startupOpt.Value : SetupEngine.ReadInstalledFlag("StartupShortcut", true);
                        if (!SetupEngine.IsAdministrator()) {
                            string elevArgs = "--apply-install --dir " + SetupEngine.Quote(targetDir) +
                                " --lang " + lang +
                                " --desktop " + (desktop ? "1" : "0") +
                                " --startup " + (startup ? "1" : "0");
                            if (!string.IsNullOrEmpty(logPath)) elevArgs += " --log " + SetupEngine.Quote(logPath);
                            return SetupEngine.RunElevatedSelf(elevArgs);
                        }
                        return SetupEngine.Install(targetDir, lang, desktop, startup, logPath);
                    }
                }

                // Interactive uninstall UI: copy self to temp first so installDir isn't locked during deletion
                if (uninstall && !uninstallUi) {
                    string installDir = string.IsNullOrEmpty(dirArg) ? SetupEngine.ReadInstalledValue("InstallLocation") : dirArg;
                    if (SetupEngine.IsRunningInsideDir(installDir)) {
                        return SetupEngine.RelaunchUninstallerFromTemp(installDir, false, logPath);
                    }
                }

                // Launch interactive modern WPF UI (install or uninstall)
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                var window = new SetupWindow(uninstall, dirArg);
                app.MainWindow = window;
                app.Run(window);
                return window.ExitCode;
            } finally {
                if (!string.IsNullOrEmpty(cleanupTemp)) {
                    SetupEngine.ScheduleSelfTempCleanup(cleanupTemp);
                }
            }
        } catch (Exception ex) {
            try {
                MessageBox.Show(ex.Message, "YoriDesk Setup", MessageBoxButton.OK, MessageBoxImage.Error);
            } catch { }
            return 1;
        }
    }
}

internal sealed class SetupStrings {
    internal string BrandTitle;
    internal string Subtitle;
    internal string Tagline;
    internal string InstallNow;
    internal string CustomOptions;
    internal string InstallDirLabel;
    internal string Browse;
    internal string BrowseDescription;
    internal string DesktopShortcut;
    internal string StartupShortcut;
    internal string LicenseText;
    internal string BadFolder;
    internal string PreparingTitle;
    internal string PreparingDetail;
    internal string InstallingTitle;
    internal string InstallingDetail;
    internal string DoneTitle;
    internal string LaunchNow;
    internal string Finish;
    internal string ErrorTitle;
    internal string ErrorGeneric;

    internal string FailureDetail(Exception ex, string lang) {
        Exception cause = ex.GetBaseException();
        string hint = "";
        if (cause is UnauthorizedAccessException)
            hint = lang == "zh-cn" ? "请检查安装目录的写入权限。" : lang == "ja" ? "インストール先の書き込み権限を確認してください。" : "Check write access to the installation folder.";
        else if (cause is IOException)
            hint = lang == "zh-cn" ? "请检查磁盘空间并关闭占用安装文件的程序。" : lang == "ja" ? "空き容量を確認し、ファイルを使用中のアプリを閉じてください。" : "Check free disk space and close apps using the installation files.";
        return hint.Length == 0 ? ex.Message : hint + Environment.NewLine + cause.Message;
    }
    internal string Retry;
    internal string Close;

    // Uninstaller strings
    internal string UninstallQuestion;
    internal string UninstallNote;
    internal string UninstallAction;
    internal string CancelAction;
    internal string UninstallingTitle;
    internal string UninstallingDetail;
    internal string UninstallDoneTitle;
    internal string UninstallDoneSubtitle;

    internal static SetupStrings For(string lang) {
        if (lang == "zh-cn") {
            return new SetupStrings {
                BrandTitle = "Yori 远程",
                Subtitle = "YoriDesk · Windows 远程桌面  v" + SetupBuild.Version,
                Tagline = "开源免费 · 安全可控 · 流畅直连",
                InstallNow = "立即安装",
                CustomOptions = "自定义安装选项",
                InstallDirLabel = "安装目录",
                Browse = "浏览...",
                BrowseDescription = "选择 YoriDesk 的安装目录（本机 NTFS 硬盘上的新文件夹或空文件夹）",
                DesktopShortcut = "创建桌面快捷方式",
                StartupShortcut = "开机自动启动托盘",
                LicenseText = "已阅读并同意 GNU AGPL v3 开源许可协议",
                BadFolder = "请选择本机 NTFS 硬盘上的新文件夹或空文件夹（例如 D:\\YoriDesk、E:\\YoriDesk），不要选择已有其他文件的目录或系统目录。",
                PreparingTitle = "正在准备安装…",
                PreparingDetail = "校验目录并准备安装环境，请稍候。",
                InstallingTitle = "正在安装 Yori 远程…",
                InstallingDetail = "写入程序文件、配置后台服务与快捷方式，如有权限提示请点击允许。",
                DoneTitle = "安装完成",
                LaunchNow = "立即启动 Yori 远程",
                Finish = "完成",
                ErrorTitle = "操作未能完成",
                ErrorGeneric = "程序返回错误代码：",
                Retry = "返回重试",
                Close = "关闭",
                UninstallQuestion = "要从这台电脑卸载 YoriDesk 吗？",
                UninstallNote = "将停止后台服务并移除程序文件与快捷方式。",
                UninstallAction = "卸载",
                CancelAction = "取消",
                UninstallingTitle = "正在卸载 Yori 远程…",
                UninstallingDetail = "正在停止后台服务并清理程序文件与快捷方式。",
                UninstallDoneTitle = "卸载完成",
                UninstallDoneSubtitle = "Yori 远程已从这台电脑移除。"
            };
        }
        if (lang == "ja") {
            return new SetupStrings {
                BrandTitle = "YoriDesk",
                Subtitle = "Windows リモートデスクトップ  v" + SetupBuild.Version,
                Tagline = "オープンソース・安全・低遅延リモート操作",
                InstallNow = "今すぐインストール",
                CustomOptions = "カスタムインストール設定",
                InstallDirLabel = "インストール先",
                Browse = "参照...",
                BrowseDescription = "YoriDesk のインストール先フォルダーを選択してください（ローカル NTFS ドライブの新しいフォルダーまたは空のフォルダー）",
                DesktopShortcut = "デスクトップショートカットを作成",
                StartupShortcut = "サインイン時にトレイで自動起動",
                LicenseText = "GNU AGPL v3 オープンソースライセンスに同意する",
                BadFolder = "ローカル NTFS ドライブ上の新しいフォルダーまたは空のフォルダーを選んでください（例 D:\\YoriDesk、E:\\YoriDesk）。既存ファイルのあるフォルダーやシステムフォルダーは指定できません。",
                PreparingTitle = "インストールを準備しています…",
                PreparingDetail = "インストール先を確認しています。",
                InstallingTitle = "YoriDesk をインストールしています…",
                InstallingDetail = "ファイル・サービス・ショートカットを構成しています。権限の確認が表示されたら許可してください。",
                DoneTitle = "インストール完了",
                LaunchNow = "YoriDesk を起動",
                Finish = "完了",
                ErrorTitle = "処理を完了できませんでした",
                ErrorGeneric = "終了コード：",
                Retry = "やり直す",
                Close = "閉じる",
                UninstallQuestion = "このコンピューターから YoriDesk をアンインストールしますか？",
                UninstallNote = "バックグラウンドサービス、アプリファイル、ショートカットが削除されます。",
                UninstallAction = "アンインストール",
                CancelAction = "キャンセル",
                UninstallingTitle = "YoriDesk をアンインストールしています…",
                UninstallingDetail = "サービスを停止し、プログラムファイルとショートカットを削除しています。",
                UninstallDoneTitle = "アンインストールが完了しました",
                UninstallDoneSubtitle = "YoriDesk はこのコンピューターから削除されました。"
            };
        }
        return new SetupStrings {
            BrandTitle = "YoriDesk",
            Subtitle = "Windows Remote Desktop  v" + SetupBuild.Version,
            Tagline = "Open-source · Verified · Fast direct connection",
            InstallNow = "Install Now",
            CustomOptions = "Custom install options",
            InstallDirLabel = "Install folder",
            Browse = "Browse...",
            BrowseDescription = "Choose a new or empty folder on a local NTFS drive for YoriDesk",
            DesktopShortcut = "Create desktop shortcut",
            StartupShortcut = "Start tray automatically at sign-in",
            LicenseText = "I agree to the GNU AGPL v3 open-source license",
            BadFolder = "Choose a new or empty folder on a local NTFS drive, such as D:\\YoriDesk or E:\\YoriDesk. Avoid folders containing other files or system directories.",
            PreparingTitle = "Preparing installation…",
            PreparingDetail = "Validating destination folder.",
            InstallingTitle = "Installing YoriDesk…",
            InstallingDetail = "Copying files, starting background service, and creating shortcuts. Approve UAC if prompted.",
            DoneTitle = "Installation Complete",
            LaunchNow = "Launch YoriDesk",
            Finish = "Finish",
            ErrorTitle = "Operation did not complete",
            ErrorGeneric = "Exited with code: ",
            Retry = "Try Again",
            Close = "Close",
            UninstallQuestion = "Uninstall YoriDesk from this computer?",
            UninstallNote = "This will stop the background service and remove application files and shortcuts.",
            UninstallAction = "Uninstall",
            CancelAction = "Cancel",
            UninstallingTitle = "Uninstalling YoriDesk…",
            UninstallingDetail = "Stopping service and removing program files and shortcuts.",
            UninstallDoneTitle = "Uninstall Successfully Completed",
            UninstallDoneSubtitle = "YoriDesk has been removed from this computer."
        };
    }
}

internal sealed class SetupWindow : Window {
    static readonly string[] LangCodes = new[] { "zh-cn", "ja", "en" };
    static readonly string[] LangLabels = new[] { "简体中文", "日本語", "English" };

    readonly bool uninstallMode;
    string currentLang;
    bool optionsExpanded = true;
    bool busy;
    string targetPath;
    public int ExitCode { get; private set; }

    ComboBox langCombo;
    Button minButton;
    Button closeButton;
    TextBlock brandTitleText;
    TextBlock subtitleText;
    TextBlock taglineText;

    // Install panels
    StackPanel readyPanel;
    Button installButton;
    Button customToggleButton;
    TextBlock customToggleLabel;
    TextBlock customChevron;
    StackPanel customBody;
    TextBlock installDirLabel;
    TextBox installDirBox;
    Button browseButton;
    TextBlock errorText;
    CheckBox desktopCheck;
    CheckBox startupCheck;
    CheckBox licenseCheck;

    // Uninstall confirm panel
    StackPanel uninstallPanel;
    TextBlock uninstallQuestionText;
    TextBlock uninstallNoteText;
    TextBlock uninstallPathText;
    Button uninstallButton;
    Button cancelUninstallButton;

    // Progress panel (shared)
    StackPanel progressPanel;
    TextBlock progressTitleText;
    TextBlock progressDetailText;

    // Finish panel (install or uninstall)
    StackPanel finishPanel;
    TextBlock doneTitleText;
    TextBlock doneSubtitleText;
    Button launchButton;
    Button finishButton;

    // Error panel (shared)
    StackPanel errorPanel;
    TextBlock errorHeadingText;
    TextBlock errorDetailText;
    Button retryButton;
    Button errorCloseButton;

    internal SetupWindow(bool isUninstall, string explicitDir) {
        uninstallMode = isUninstall;
        ExitCode = 0;
        currentLang = SetupEngine.DetectInitialLanguage();
        string initialDir = !string.IsNullOrEmpty(explicitDir)
            ? explicitDir.Trim().TrimEnd('\\')
            : SetupEngine.DefaultInstallDir();
        targetPath = initialDir;

        Title = uninstallMode ? "YoriDesk Uninstall" : "YoriDesk Setup";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Width = 596;
        SizeToContent = SizeToContent.Height;
        FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI, Yu Gothic UI");
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

        BuildUi(initialDir);
        ApplyLanguage();
    }

    static SolidColorBrush BrushOf(string hex) {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        b.Freeze();
        return b;
    }

    static BitmapImage LoadEmbeddedIcon() {
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.png")) {
            if (stream == null) return null;
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.StreamSource = stream;
            img.EndInit();
            img.Freeze();
            return img;
        }
    }

    static ControlTemplate ParseTemplate(string xaml) {
        return (ControlTemplate)XamlReader.Parse(xaml);
    }

    void BuildUi(string initialDir) {
        var primaryBtnTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "  <Border x:Name='Bd' CornerRadius='22' Padding='24,0'>" +
            "    <Border.Background>" +
            "      <LinearGradientBrush StartPoint='0,0' EndPoint='1,0.4'>" +
            "        <GradientStop Color='#5B52F6' Offset='0' />" +
            "        <GradientStop Color='#7B66FF' Offset='1' />" +
            "      </LinearGradientBrush>" +
            "    </Border.Background>" +
            "    <Border.Effect>" +
            "      <DropShadowEffect Color='#635BFF' BlurRadius='16' ShadowDepth='4' Direction='270' Opacity='0.30' />" +
            "    </Border.Effect>" +
            "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' />" +
            "  </Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Bd' Property='Opacity' Value='0.93' /></Trigger>" +
            "    <Trigger Property='IsPressed' Value='True'><Setter TargetName='Bd' Property='Opacity' Value='0.84' /></Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#CBD5E1' />" +
            "      <Setter TargetName='Bd' Property='Effect' Value='{x:Null}' />" +
            "    </Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var dangerBtnTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "  <Border x:Name='Bd' CornerRadius='21' Padding='26,0'>" +
            "    <Border.Background>" +
            "      <LinearGradientBrush StartPoint='0,0' EndPoint='1,0.4'>" +
            "        <GradientStop Color='#EF4444' Offset='0' />" +
            "        <GradientStop Color='#DC2626' Offset='1' />" +
            "      </LinearGradientBrush>" +
            "    </Border.Background>" +
            "    <Border.Effect>" +
            "      <DropShadowEffect Color='#EF4444' BlurRadius='14' ShadowDepth='4' Direction='270' Opacity='0.28' />" +
            "    </Border.Effect>" +
            "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' />" +
            "  </Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Bd' Property='Opacity' Value='0.93' /></Trigger>" +
            "    <Trigger Property='IsPressed' Value='True'><Setter TargetName='Bd' Property='Opacity' Value='0.84' /></Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var secondaryBtnTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "  <Border x:Name='Bd' CornerRadius='8' Background='#FFFFFF' BorderBrush='#D5DAE8' BorderThickness='1' Padding='{TemplateBinding Padding}'>" +
            "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' />" +
            "  </Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#F8FAFF' />" +
            "      <Setter TargetName='Bd' Property='BorderBrush' Value='#B8C0D9' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsPressed' Value='True'><Setter TargetName='Bd' Property='Background' Value='#EEF2FF' /></Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var pillSecondaryBtnTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "  <Border x:Name='Bd' CornerRadius='21' Background='#FFFFFF' BorderBrush='#D5DAE8' BorderThickness='1' Padding='24,0'>" +
            "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' />" +
            "  </Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#F8FAFF' />" +
            "      <Setter TargetName='Bd' Property='BorderBrush' Value='#B8C0D9' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsPressed' Value='True'><Setter TargetName='Bd' Property='Background' Value='#EEF2FF' /></Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var chromeBtnTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "  <Border x:Name='Bd' CornerRadius='7' Background='Transparent'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' /></Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Bd' Property='Background' Value='#14000000' /></Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Bd' Property='Opacity' Value='0.35' /></Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var closeBtnTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "  <Border x:Name='Bd' CornerRadius='7' Background='Transparent'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' /></Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#FEE2E2' />" +
            "      <Setter Property='Foreground' Value='#DC2626' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Bd' Property='Opacity' Value='0.35' /></Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var textBoxTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='TextBox'>" +
            "  <Border x:Name='Bd' CornerRadius='8' Background='#FFFFFF' BorderBrush='#D5DAE8' BorderThickness='1' Padding='8,0'>" +
            "    <ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center' />" +
            "  </Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Bd' Property='BorderBrush' Value='#635BFF' /></Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var checkBoxTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='CheckBox'>" +
            "  <StackPanel Orientation='Horizontal' VerticalAlignment='Center' Background='Transparent'>" +
            "    <Border x:Name='Box' Width='16' Height='16' CornerRadius='4' Background='#FFFFFF' BorderBrush='#CBD5E1' BorderThickness='1.3' VerticalAlignment='Center'>" +
            "      <Path x:Name='Mark' Data='M 3.5,8.2 L 6.6,11.2 L 12.2,4.8' Stroke='#FFFFFF' StrokeThickness='1.9' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed' />" +
            "    </Border>" +
            "    <ContentPresenter Margin='7,0,0,0' VerticalAlignment='Center' />" +
            "  </StackPanel>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsChecked' Value='True'>" +
            "      <Setter TargetName='Box' Property='Background' Value='#635BFF' />" +
            "      <Setter TargetName='Box' Property='BorderBrush' Value='#635BFF' />" +
            "      <Setter TargetName='Mark' Property='Visibility' Value='Visible' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Box' Property='BorderBrush' Value='#635BFF' /></Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var comboTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBox'>" +
            "  <Grid>" +
            "    <ToggleButton x:Name='ToggleButton' Focusable='False' ClickMode='Press' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>" +
            "      <ToggleButton.Template>" +
            "        <ControlTemplate TargetType='ToggleButton'>" +
            "          <Border x:Name='Pill' CornerRadius='14' Background='#EBF0FA' BorderBrush='#D9E0F2' BorderThickness='1' Padding='12,0,10,0'>" +
            "            <Grid>" +
            "              <Grid.ColumnDefinitions><ColumnDefinition Width='*' /><ColumnDefinition Width='Auto' /></Grid.ColumnDefinitions>" +
            "              <Path Grid.Column='1' Data='M 0,0 L 3.8,4 L 7.6,0 Z' Fill='#4B5563' VerticalAlignment='Center' Margin='6,1,0,0' />" +
            "            </Grid>" +
            "          </Border>" +
            "          <ControlTemplate.Triggers>" +
            "            <Trigger Property='IsMouseOver' Value='True'>" +
            "              <Setter TargetName='Pill' Property='Background' Value='#FFFFFF' />" +
            "              <Setter TargetName='Pill' Property='BorderBrush' Value='#C0C9E2' />" +
            "            </Trigger>" +
            "          </ControlTemplate.Triggers>" +
            "        </ControlTemplate>" +
            "      </ToggleButton.Template>" +
            "    </ToggleButton>" +
            "    <ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' Margin='12,0,24,0' VerticalAlignment='Center' HorizontalAlignment='Left' />" +
            "    <Popup x:Name='Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade' VerticalOffset='4'>" +
            "      <Border MinWidth='{TemplateBinding ActualWidth}' CornerRadius='10' Background='#FFFFFF' BorderBrush='#DCE1F0' BorderThickness='1' Padding='4'>" +
            "        <Border.Effect><DropShadowEffect BlurRadius='14' ShadowDepth='3' Opacity='0.14' /></Border.Effect>" +
            "        <ScrollViewer><ItemsPresenter /></ScrollViewer>" +
            "      </Border>" +
            "    </Popup>" +
            "  </Grid>" +
            "</ControlTemplate>");

        var outerContainer = new Grid { Margin = new Thickness(18) };

        var cardBorder = new Border {
            CornerRadius = new CornerRadius(16),
            Background = Brushes.White,
            BorderBrush = BrushOf("#E2E6F3"),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect {
                Color = Colors.Black,
                BlurRadius = 24,
                ShadowDepth = 6,
                Direction = 270,
                Opacity = 0.14
            }
        };

        var cardClipGrid = new Grid();
        cardClipGrid.Loaded += (s, e) => { UpdateCardClip(cardClipGrid); };
        cardClipGrid.SizeChanged += (s, e) => { UpdateCardClip(cardClipGrid); };

        var topAura = new Border {
            Height = 200,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
            Background = new LinearGradientBrush {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0.35),
                GradientStops = new GradientStopCollection {
                    new GradientStop((Color)ColorConverter.ConvertFromString(uninstallMode ? "#FDEEEB" : "#ECEBFF"), 0.0),
                    new GradientStop((Color)ColorConverter.ConvertFromString("#F7F8FF"), 0.52),
                    new GradientStop((Color)ColorConverter.ConvertFromString(uninstallMode ? "#F1EEFF" : "#E4FBF3"), 1.0)
                }
            },
            OpacityMask = new LinearGradientBrush {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1),
                GradientStops = new GradientStopCollection {
                    new GradientStop(Colors.Black, 0.0),
                    new GradientStop(Color.FromArgb(140, 0, 0, 0), 0.55),
                    new GradientStop(Colors.Transparent, 1.0)
                }
            }
        };
        cardClipGrid.Children.Add(topAura);

        var rootStack = new StackPanel();
        cardClipGrid.Children.Add(rootStack);

        // Top window bar
        var topBar = new Grid { Height = 44, Background = Brushes.Transparent };
        topBar.MouseLeftButtonDown += (s, e) => {
            if (e.ChangedButton == MouseButton.Left) DragMove();
        };

        var topControls = new StackPanel {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 8, 14, 0)
        };

        langCombo = new ComboBox {
            Width = 104,
            Height = 28,
            FontSize = 12,
            Foreground = BrushOf("#1F2937"),
            Cursor = Cursors.Hand,
            Template = comboTemplate,
            Margin = new Thickness(0, 0, 8, 0)
        };
        AutomationProperties.SetAutomationId(langCombo, "LanguageCombo");
        AutomationProperties.SetName(langCombo, "Language");
        for (int i = 0; i < LangLabels.Length; i++) {
            langCombo.Items.Add(new ComboBoxItem {
                Content = LangLabels[i],
                Padding = new Thickness(10, 6, 10, 6),
                FontSize = 12.5,
                Cursor = Cursors.Hand
            });
        }
        langCombo.SelectedIndex = Array.IndexOf(LangCodes, currentLang);
        if (langCombo.SelectedIndex < 0) langCombo.SelectedIndex = 2;
        langCombo.SelectionChanged += (s, e) => {
            if (langCombo.SelectedIndex >= 0 && langCombo.SelectedIndex < LangCodes.Length) {
                currentLang = LangCodes[langCombo.SelectedIndex];
                ApplyLanguage();
            }
        };

        minButton = new Button {
            Content = "—",
            Width = 30,
            Height = 28,
            FontSize = 12,
            Foreground = BrushOf("#4B5563"),
            Cursor = Cursors.Hand,
            Template = chromeBtnTemplate,
            Margin = new Thickness(0, 0, 2, 0)
        };
        AutomationProperties.SetAutomationId(minButton, "MinimizeButton");
        AutomationProperties.SetName(minButton, "Minimize");
        minButton.Click += (s, e) => { WindowState = WindowState.Minimized; };

        closeButton = new Button {
            Content = "✕",
            Width = 30,
            Height = 28,
            FontSize = 12,
            Foreground = BrushOf("#4B5563"),
            Cursor = Cursors.Hand,
            Template = closeBtnTemplate
        };
        AutomationProperties.SetAutomationId(closeButton, "CloseButton");
        AutomationProperties.SetName(closeButton, "Close");
        closeButton.Click += (s, e) => {
            if (!busy) Close();
        };

        topControls.Children.Add(langCombo);
        topControls.Children.Add(minButton);
        topControls.Children.Add(closeButton);
        topBar.Children.Add(topControls);
        rootStack.Children.Add(topBar);

        // Hero section
        var heroPanel = new StackPanel {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(32, 10, 32, 22),
            Background = Brushes.Transparent
        };
        heroPanel.MouseLeftButtonDown += (s, e) => {
            if (e.ChangedButton == MouseButton.Left) DragMove();
        };

        var iconTile = new Border {
            Width = 74,
            Height = 74,
            CornerRadius = new CornerRadius(18),
            Background = Brushes.White,
            BorderBrush = BrushOf("#ECEFF7"),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect {
                Color = (Color)ColorConverter.ConvertFromString("#4F46E5"),
                BlurRadius = 18,
                ShadowDepth = 4,
                Direction = 270,
                Opacity = 0.10
            }
        };
        var iconSource = LoadEmbeddedIcon();
        if (iconSource != null) {
            Icon = iconSource;
            var iconImage = new Image {
                Source = iconSource,
                Width = 50,
                Height = 50,
                Stretch = Stretch.Uniform
            };
            RenderOptions.SetBitmapScalingMode(iconImage, BitmapScalingMode.HighQuality);
            iconTile.Child = iconImage;
        }
        heroPanel.Children.Add(iconTile);

        var heroText = new StackPanel {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(20, 0, 0, 0)
        };
        brandTitleText = new TextBlock {
            FontSize = 26,
            FontWeight = FontWeights.Bold,
            Foreground = BrushOf("#111827")
        };
        subtitleText = new TextBlock {
            FontSize = 13,
            Foreground = BrushOf("#4B5563"),
            Margin = new Thickness(0, 4, 0, 0)
        };
        taglineText = new TextBlock {
            FontSize = 12,
            Foreground = BrushOf("#6B7280"),
            Margin = new Thickness(0, 3, 0, 0)
        };
        heroText.Children.Add(brandTitleText);
        heroText.Children.Add(subtitleText);
        heroText.Children.Add(taglineText);
        heroPanel.Children.Add(heroText);
        rootStack.Children.Add(heroPanel);

        // === INSTALL READY PANEL ===
        readyPanel = new StackPanel {
            Visibility = uninstallMode ? Visibility.Collapsed : Visibility.Visible
        };

        installButton = new Button {
            Width = 236,
            Height = 44,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            Cursor = Cursors.Hand,
            HorizontalAlignment = HorizontalAlignment.Center,
            Template = primaryBtnTemplate
        };
        AutomationProperties.SetAutomationId(installButton, "InstallButton");
        installButton.Click += (s, e) => { StartInstall(); };
        readyPanel.Children.Add(installButton);

        var optionsCard = new Border {
            Margin = new Thickness(32, 22, 32, 0),
            CornerRadius = new CornerRadius(12),
            Background = BrushOf("#F4F6FB"),
            BorderBrush = BrushOf("#E6EAF5"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(16, 10, 16, 12)
        };
        var optionsStack = new StackPanel();

        customToggleButton = new Button {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(0, 2, 0, 2)
        };
        customToggleButton.Template = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>" +
            "  <Border Background='Transparent'><ContentPresenter /></Border>" +
            "</ControlTemplate>");
        AutomationProperties.SetAutomationId(customToggleButton, "CustomOptionsToggle");
        var toggleHeader = new Grid();
        customToggleLabel = new TextBlock {
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = BrushOf("#1F2937"),
            VerticalAlignment = VerticalAlignment.Center
        };
        customChevron = new TextBlock {
            Text = "▾",
            FontSize = 14,
            Foreground = BrushOf("#6B7280"),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        toggleHeader.Children.Add(customToggleLabel);
        toggleHeader.Children.Add(customChevron);
        customToggleButton.Content = toggleHeader;
        customToggleButton.Click += (s, e) => {
            optionsExpanded = !optionsExpanded;
            customBody.Visibility = optionsExpanded ? Visibility.Visible : Visibility.Collapsed;
            customChevron.Text = optionsExpanded ? "▾" : "▸";
        };
        optionsStack.Children.Add(customToggleButton);

        customBody = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };

        var dirRow = new Grid();
        dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        installDirLabel = new TextBlock {
            FontSize = 12.5,
            Foreground = BrushOf("#4B5563"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0)
        };
        Grid.SetColumn(installDirLabel, 0);

        installDirBox = new TextBox {
            Text = initialDir,
            Height = 32,
            FontSize = 12.5,
            Foreground = BrushOf("#111827"),
            VerticalContentAlignment = VerticalAlignment.Center,
            Template = textBoxTemplate
        };
        AutomationProperties.SetAutomationId(installDirBox, "InstallDirBox");
        AutomationProperties.SetName(installDirBox, "Install folder");
        installDirBox.TextChanged += (s, e) => {
            if (errorText.Visibility == Visibility.Visible) errorText.Visibility = Visibility.Collapsed;
        };
        Grid.SetColumn(installDirBox, 1);

        browseButton = new Button {
            Height = 32,
            Padding = new Thickness(12, 0, 12, 0),
            Margin = new Thickness(8, 0, 0, 0),
            FontSize = 12.5,
            Foreground = BrushOf("#374151"),
            Cursor = Cursors.Hand,
            Template = secondaryBtnTemplate
        };
        AutomationProperties.SetAutomationId(browseButton, "BrowseButton");
        browseButton.Click += (s, e) => { BrowseForFolder(); };
        Grid.SetColumn(browseButton, 2);

        dirRow.Children.Add(installDirLabel);
        dirRow.Children.Add(installDirBox);
        dirRow.Children.Add(browseButton);
        customBody.Children.Add(dirRow);

        errorText = new TextBlock {
            FontSize = 11.5,
            Foreground = BrushOf("#DC2626"),
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed
        };
        AutomationProperties.SetAutomationId(errorText, "ErrorText");
        customBody.Children.Add(errorText);

        var checksRow = new WrapPanel { Margin = new Thickness(0, 12, 0, 2) };
        desktopCheck = new CheckBox {
            IsChecked = SetupEngine.ReadInstalledFlag("DesktopShortcut", true),
            FontSize = 12.5,
            Foreground = BrushOf("#374151"),
            Cursor = Cursors.Hand,
            Template = checkBoxTemplate,
            Margin = new Thickness(0, 0, 22, 0)
        };
        AutomationProperties.SetAutomationId(desktopCheck, "DesktopShortcutCheck");

        startupCheck = new CheckBox {
            IsChecked = SetupEngine.ReadInstalledFlag("StartupShortcut", true),
            FontSize = 12.5,
            Foreground = BrushOf("#374151"),
            Cursor = Cursors.Hand,
            Template = checkBoxTemplate
        };
        AutomationProperties.SetAutomationId(startupCheck, "StartupShortcutCheck");

        checksRow.Children.Add(desktopCheck);
        checksRow.Children.Add(startupCheck);
        customBody.Children.Add(checksRow);

        optionsStack.Children.Add(customBody);
        optionsCard.Child = optionsStack;
        readyPanel.Children.Add(optionsCard);

        licenseCheck = new CheckBox {
            IsChecked = true,
            FontSize = 11.5,
            Foreground = BrushOf("#6B7280"),
            Cursor = Cursors.Hand,
            Template = checkBoxTemplate,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(32, 16, 32, 20)
        };
        AutomationProperties.SetAutomationId(licenseCheck, "LicenseCheck");
        licenseCheck.Checked += (s, e) => { installButton.IsEnabled = true; };
        licenseCheck.Unchecked += (s, e) => { installButton.IsEnabled = false; };
        readyPanel.Children.Add(licenseCheck);
        rootStack.Children.Add(readyPanel);

        // === UNINSTALL CONFIRM PANEL ===
        uninstallPanel = new StackPanel {
            Margin = new Thickness(32, 0, 32, 26),
            Visibility = uninstallMode ? Visibility.Visible : Visibility.Collapsed
        };

        var warnCard = new Border {
            CornerRadius = new CornerRadius(12),
            Background = BrushOf("#FFF7F5"),
            BorderBrush = BrushOf("#FCDDD6"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(20, 16, 20, 16)
        };
        var warnStack = new StackPanel();
        uninstallQuestionText = new TextBlock {
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = BrushOf("#111827"),
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };
        AutomationProperties.SetAutomationId(uninstallQuestionText, "UninstallQuestion");
        uninstallNoteText = new TextBlock {
            FontSize = 12.5,
            Foreground = BrushOf("#6B7280"),
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0)
        };
        uninstallPathText = new TextBlock {
            Text = initialDir,
            FontSize = 11.5,
            Foreground = BrushOf("#9CA3AF"),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 6, 0, 0)
        };
        warnStack.Children.Add(uninstallQuestionText);
        warnStack.Children.Add(uninstallNoteText);
        warnStack.Children.Add(uninstallPathText);
        warnCard.Child = warnStack;
        uninstallPanel.Children.Add(warnCard);

        var uninstActions = new StackPanel {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 22, 0, 0)
        };
        uninstallButton = new Button {
            Height = 42,
            MinWidth = 148,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            Cursor = Cursors.Hand,
            Template = dangerBtnTemplate,
            Margin = new Thickness(0, 0, 12, 0)
        };
        AutomationProperties.SetAutomationId(uninstallButton, "UninstallButton");
        uninstallButton.Click += (s, e) => { StartUninstall(); };

        cancelUninstallButton = new Button {
            Height = 42,
            MinWidth = 116,
            FontSize = 14,
            FontWeight = FontWeights.Medium,
            Foreground = BrushOf("#374151"),
            Cursor = Cursors.Hand,
            Template = pillSecondaryBtnTemplate
        };
        AutomationProperties.SetAutomationId(cancelUninstallButton, "CancelUninstallButton");
        cancelUninstallButton.Click += (s, e) => {
            ExitCode = 0;
            Close();
        };
        uninstActions.Children.Add(uninstallButton);
        uninstActions.Children.Add(cancelUninstallButton);
        uninstallPanel.Children.Add(uninstActions);
        rootStack.Children.Add(uninstallPanel);

        // === PROGRESS PANEL (SHARED) ===
        progressPanel = new StackPanel {
            Margin = new Thickness(40, 12, 40, 36),
            Visibility = Visibility.Collapsed
        };
        progressTitleText = new TextBlock {
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = BrushOf("#111827"),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        AutomationProperties.SetAutomationId(progressTitleText, "ProgressStatus");
        progressDetailText = new TextBlock {
            FontSize = 12.5,
            Foreground = BrushOf("#6B7280"),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 18)
        };
        var trackBorder = new Border {
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Background = BrushOf("#E6EAF5"),
            ClipToBounds = true
        };
        var barTranslate = new TranslateTransform(-160, 0);
        var barRunner = new Border {
            Width = 160,
            Height = 8,
            CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Left,
            RenderTransform = barTranslate,
            Background = new LinearGradientBrush {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0),
                GradientStops = new GradientStopCollection {
                    new GradientStop((Color)ColorConverter.ConvertFromString(uninstallMode ? "#EF4444" : "#5B52F6"), 0.0),
                    new GradientStop((Color)ColorConverter.ConvertFromString(uninstallMode ? "#F97316" : "#00C48C"), 1.0)
                }
            }
        };
        var slideAnim = new DoubleAnimation(-160, 500, new Duration(TimeSpan.FromSeconds(1.45))) {
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        barTranslate.BeginAnimation(TranslateTransform.XProperty, slideAnim);
        trackBorder.Child = barRunner;
        progressPanel.Children.Add(progressTitleText);
        progressPanel.Children.Add(progressDetailText);
        progressPanel.Children.Add(trackBorder);
        rootStack.Children.Add(progressPanel);

        // === FINISH PANEL (SHARED) ===
        finishPanel = new StackPanel {
            Margin = new Thickness(36, 4, 36, 28),
            Visibility = Visibility.Collapsed
        };
        var okBadge = new Border {
            Width = 46,
            Height = 46,
            CornerRadius = new CornerRadius(23),
            Background = BrushOf("#E6FBF3"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = new System.Windows.Shapes.Path {
                Data = Geometry.Parse("M 13,23.5 L 20,30.5 L 33,16.5"),
                Stroke = BrushOf("#00C48C"),
                StrokeThickness = 3.2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            }
        };
        doneTitleText = new TextBlock {
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = BrushOf("#111827"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 12, 0, 4)
        };
        AutomationProperties.SetAutomationId(doneTitleText, "DoneTitle");
        doneSubtitleText = new TextBlock {
            FontSize = 12.5,
            Foreground = BrushOf("#6B7280"),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };
        var finishActions = new StackPanel {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 22, 0, 0)
        };
        launchButton = new Button {
            Height = 42,
            MinWidth = 176,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            Cursor = Cursors.Hand,
            Template = primaryBtnTemplate,
            Margin = new Thickness(0, 0, 12, 0),
            Visibility = uninstallMode ? Visibility.Collapsed : Visibility.Visible
        };
        AutomationProperties.SetAutomationId(launchButton, "LaunchButton");
        launchButton.Click += (s, e) => {
            try {
                string appExe = System.IO.Path.Combine(targetPath, "YoriDesk.exe");
                if (File.Exists(appExe)) {
                    Process.Start(new ProcessStartInfo(appExe) {
                        WorkingDirectory = targetPath,
                        UseShellExecute = true
                    });
                }
            } catch { }
            ExitCode = 0;
            Close();
        };
        finishButton = new Button {
            Height = 42,
            MinWidth = 112,
            FontSize = 14,
            FontWeight = uninstallMode ? FontWeights.SemiBold : FontWeights.Medium,
            Foreground = uninstallMode ? Brushes.White : BrushOf("#374151"),
            Cursor = Cursors.Hand,
            Template = uninstallMode ? primaryBtnTemplate : pillSecondaryBtnTemplate
        };
        AutomationProperties.SetAutomationId(finishButton, "FinishButton");
        finishButton.Click += (s, e) => {
            ExitCode = 0;
            Close();
        };
        finishActions.Children.Add(launchButton);
        finishActions.Children.Add(finishButton);
        finishPanel.Children.Add(okBadge);
        finishPanel.Children.Add(doneTitleText);
        finishPanel.Children.Add(doneSubtitleText);
        finishPanel.Children.Add(finishActions);
        rootStack.Children.Add(finishPanel);

        // === ERROR PANEL (SHARED) ===
        errorPanel = new StackPanel {
            Margin = new Thickness(36, 4, 36, 28),
            Visibility = Visibility.Collapsed
        };
        var errBadge = new Border {
            Width = 46,
            Height = 46,
            CornerRadius = new CornerRadius(23),
            Background = BrushOf("#FEE2E2"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = new TextBlock {
                Text = "!",
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = BrushOf("#DC2626"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        errorHeadingText = new TextBlock {
            FontSize = 17,
            FontWeight = FontWeights.Bold,
            Foreground = BrushOf("#111827"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 12, 0, 6)
        };
        errorDetailText = new TextBlock {
            FontSize = 12.5,
            Foreground = BrushOf("#6B7280"),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };
        var errActions = new StackPanel {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 20, 0, 0)
        };
        retryButton = new Button {
            Height = 40,
            MinWidth = 128,
            FontSize = 13.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            Cursor = Cursors.Hand,
            Template = primaryBtnTemplate,
            Margin = new Thickness(0, 0, 12, 0)
        };
        AutomationProperties.SetAutomationId(retryButton, "RetryButton");
        retryButton.Click += (s, e) => { ShowInitialState(); };
        errorCloseButton = new Button {
            Height = 40,
            MinWidth = 96,
            FontSize = 13.5,
            Foreground = BrushOf("#374151"),
            Cursor = Cursors.Hand,
            Template = pillSecondaryBtnTemplate
        };
        AutomationProperties.SetAutomationId(errorCloseButton, "ErrorCloseButton");
        errorCloseButton.Click += (s, e) => {
            ExitCode = 1;
            Close();
        };
        errActions.Children.Add(retryButton);
        errActions.Children.Add(errorCloseButton);
        errorPanel.Children.Add(errBadge);
        errorPanel.Children.Add(errorHeadingText);
        errorPanel.Children.Add(errorDetailText);
        errorPanel.Children.Add(errActions);
        rootStack.Children.Add(errorPanel);

        cardBorder.Child = cardClipGrid;
        outerContainer.Children.Add(cardBorder);
        Content = outerContainer;
    }

    protected override void OnClosing(CancelEventArgs e) {
        if (busy) {
            e.Cancel = true;
            return;
        }
        base.OnClosing(e);
    }

    static void UpdateCardClip(FrameworkElement element) {
        if (element.ActualWidth > 0 && element.ActualHeight > 0) {
            element.Clip = new RectangleGeometry(new Rect(0, 0, element.ActualWidth, element.ActualHeight), 15, 15);
        }
    }

    void ApplyLanguage() {
        var s = SetupStrings.For(currentLang);
        brandTitleText.Text = s.BrandTitle;
        subtitleText.Text = s.Subtitle;
        taglineText.Text = s.Tagline;
        installButton.Content = s.InstallNow;
        AutomationProperties.SetName(installButton, s.InstallNow);
        customToggleLabel.Text = s.CustomOptions;
        installDirLabel.Text = s.InstallDirLabel;
        browseButton.Content = s.Browse;
        AutomationProperties.SetName(browseButton, s.Browse);
        desktopCheck.Content = s.DesktopShortcut;
        startupCheck.Content = s.StartupShortcut;
        licenseCheck.Content = s.LicenseText;

        uninstallQuestionText.Text = s.UninstallQuestion;
        uninstallNoteText.Text = s.UninstallNote;
        uninstallButton.Content = s.UninstallAction;
        AutomationProperties.SetName(uninstallButton, s.UninstallAction);
        cancelUninstallButton.Content = s.CancelAction;
        AutomationProperties.SetName(cancelUninstallButton, s.CancelAction);

        doneTitleText.Text = uninstallMode ? s.UninstallDoneTitle : s.DoneTitle;
        doneSubtitleText.Text = uninstallMode ? s.UninstallDoneSubtitle : targetPath;
        launchButton.Content = s.LaunchNow;
        AutomationProperties.SetName(launchButton, s.LaunchNow);
        finishButton.Content = s.Finish;
        AutomationProperties.SetName(finishButton, s.Finish);

        errorHeadingText.Text = s.ErrorTitle;
        retryButton.Content = s.Retry;
        errorCloseButton.Content = s.Close;
    }

    void BrowseForFolder() {
        var s = SetupStrings.For(currentLang);
        using (var dialog = new WinForms.FolderBrowserDialog()) {
            dialog.Description = s.BrowseDescription;
            dialog.ShowNewFolderButton = true;
            string current = (installDirBox.Text ?? "").Trim();
            if (Directory.Exists(current)) dialog.SelectedPath = current;
            if (dialog.ShowDialog() == WinForms.DialogResult.OK && !string.IsNullOrEmpty(dialog.SelectedPath)) {
                string picked = dialog.SelectedPath.Trim();
                bool isRoot = picked.Length <= 3 && picked.Length >= 2 && picked[1] == ':';
                string trimmed = picked.TrimEnd('\\');
                string leafName = System.IO.Path.GetFileName(trimmed);
                bool alreadyYori = string.Equals(leafName, "YoriDesk", StringComparison.OrdinalIgnoreCase);
                bool hasFiles = false;
                try {
                    if (Directory.Exists(picked)) {
                        using (var en = Directory.EnumerateFileSystemEntries(picked).GetEnumerator()) {
                            hasFiles = en.MoveNext();
                        }
                    }
                } catch { hasFiles = true; }
                if (isRoot || (!alreadyYori && hasFiles)) {
                    picked = System.IO.Path.Combine(isRoot ? (picked.TrimEnd('\\') + "\\") : trimmed, "YoriDesk");
                } else {
                    picked = trimmed;
                }
                installDirBox.Text = picked;
            }
        }
    }

    void ShowInitialState() {
        busy = false;
        langCombo.IsEnabled = true;
        closeButton.IsEnabled = true;
        readyPanel.Visibility = uninstallMode ? Visibility.Collapsed : Visibility.Visible;
        uninstallPanel.Visibility = uninstallMode ? Visibility.Visible : Visibility.Collapsed;
        progressPanel.Visibility = Visibility.Collapsed;
        finishPanel.Visibility = Visibility.Collapsed;
        errorPanel.Visibility = Visibility.Collapsed;
    }

    void StartInstall() {
        if (busy) return;
        string chosenDir = (installDirBox.Text ?? "").Trim().TrimEnd('\\');
        string lang = currentLang;
        bool desktop = desktopCheck.IsChecked == true;
        bool startup = startupCheck.IsChecked == true;
        var s = SetupStrings.For(lang);

        // Validate folder synchronously (fast local check) before requesting UAC
        try {
            InstallFolder.Check(chosenDir, InstallFolder.RegisteredFolder(), false);
        } catch {
            optionsExpanded = true;
            customBody.Visibility = Visibility.Visible;
            customChevron.Text = "▾";
            errorText.Text = s.BadFolder;
            errorText.Visibility = Visibility.Visible;
            return;
        }

        busy = true;
        errorText.Visibility = Visibility.Collapsed;
        langCombo.IsEnabled = false;
        closeButton.IsEnabled = false;
        readyPanel.Visibility = Visibility.Collapsed;
        finishPanel.Visibility = Visibility.Collapsed;
        errorPanel.Visibility = Visibility.Collapsed;
        progressPanel.Visibility = Visibility.Visible;
        progressTitleText.Text = s.InstallingTitle;
        progressDetailText.Text = s.InstallingDetail;

        var worker = new Thread(() => {
            try {
                int code;
                if (SetupEngine.IsAdministrator()) {
                    code = SetupEngine.Install(chosenDir, lang, desktop, startup, null);
                } else {
                    string elevArgs = "--apply-install --dir " + SetupEngine.Quote(chosenDir) +
                        " --lang " + lang +
                        " --desktop " + (desktop ? "1" : "0") +
                        " --startup " + (startup ? "1" : "0");
                    code = SetupEngine.RunElevatedSelf(elevArgs);
                }

                if (code == 1223) {
                    Dispatcher.BeginInvoke((Action)(() => { ShowInitialState(); }));
                    return;
                }
                if (code != 0) {
                    Dispatcher.BeginInvoke((Action)(() => {
                        busy = false;
                        langCombo.IsEnabled = true;
                        closeButton.IsEnabled = true;
                        progressPanel.Visibility = Visibility.Collapsed;
                        errorDetailText.Text = s.ErrorGeneric + code;
                        errorPanel.Visibility = Visibility.Visible;
                    }));
                    return;
                }

                SetupEngine.WritePendingLanguage(lang);
                Dispatcher.BeginInvoke((Action)(() => {
                    busy = false;
                    langCombo.IsEnabled = true;
                    closeButton.IsEnabled = true;
                    targetPath = chosenDir;
                    progressPanel.Visibility = Visibility.Collapsed;
                    doneTitleText.Text = s.DoneTitle;
                    doneSubtitleText.Text = targetPath;
                    finishPanel.Visibility = Visibility.Visible;
                }));
            } catch (Exception ex) {
                Dispatcher.BeginInvoke((Action)(() => {
                    busy = false;
                    langCombo.IsEnabled = true;
                    closeButton.IsEnabled = true;
                    progressPanel.Visibility = Visibility.Collapsed;
                    errorDetailText.Text = s.FailureDetail(ex, lang);
                    errorPanel.Visibility = Visibility.Visible;
                }));
            }
        });
        worker.IsBackground = true;
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }

    void StartUninstall() {
        if (busy) return;
        string lang = currentLang;
        string removeDir = targetPath;
        var s = SetupStrings.For(lang);

        busy = true;
        langCombo.IsEnabled = false;
        closeButton.IsEnabled = false;
        uninstallPanel.Visibility = Visibility.Collapsed;
        finishPanel.Visibility = Visibility.Collapsed;
        errorPanel.Visibility = Visibility.Collapsed;
        progressPanel.Visibility = Visibility.Visible;
        progressTitleText.Text = s.UninstallingTitle;
        progressDetailText.Text = s.UninstallingDetail;

        var worker = new Thread(() => {
            try {
                int code;
                if (SetupEngine.IsAdministrator()) {
                    code = SetupEngine.Uninstall(removeDir, null);
                } else {
                    string elevArgs = "--apply-uninstall --dir " + SetupEngine.Quote(removeDir);
                    code = SetupEngine.RunElevatedSelf(elevArgs);
                }

                if (code == 1223) {
                    Dispatcher.BeginInvoke((Action)(() => { ShowInitialState(); }));
                    return;
                }
                if (code != 0) {
                    Dispatcher.BeginInvoke((Action)(() => {
                        busy = false;
                        langCombo.IsEnabled = true;
                        closeButton.IsEnabled = true;
                        progressPanel.Visibility = Visibility.Collapsed;
                        errorDetailText.Text = s.ErrorGeneric + code;
                        errorPanel.Visibility = Visibility.Visible;
                    }));
                    return;
                }

                Dispatcher.BeginInvoke((Action)(() => {
                    busy = false;
                    langCombo.IsEnabled = true;
                    closeButton.IsEnabled = true;
                    progressPanel.Visibility = Visibility.Collapsed;
                    doneTitleText.Text = s.UninstallDoneTitle;
                    doneSubtitleText.Text = s.UninstallDoneSubtitle;
                    finishPanel.Visibility = Visibility.Visible;
                }));
            } catch (Exception ex) {
                Dispatcher.BeginInvoke((Action)(() => {
                    busy = false;
                    langCombo.IsEnabled = true;
                    closeButton.IsEnabled = true;
                    progressPanel.Visibility = Visibility.Collapsed;
                    errorDetailText.Text = s.FailureDetail(ex, lang);
                    errorPanel.Visibility = Visibility.Visible;
                }));
            }
        });
        worker.IsBackground = true;
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }
}
