// Modern self-extracting WPF setup wrapper for YoriDesk (Yori 远程).
// Preserves full Burn/MSI CLI compatibility when invoked with arguments,
// and presents a single-screen trilingual installer UI when launched interactively.
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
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
    const string StateKey = @"SOFTWARE\ReachRemote\InstallState\ReachRemote";
    const string UserKey = @"Software\ReachRemote";

    [DllImport("kernel32.dll")]
    static extern ushort GetUserDefaultUILanguage();

    [STAThread]
    static int Main(string[] args) {
        if (args != null && args.Length > 0) {
            return RunHeadless(GetRawArguments());
        }
        try {
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            var window = new SetupWindow();
            app.MainWindow = window;
            app.Run(window);
            return window.ExitCode;
        } catch (Exception ex) {
            MessageBox.Show(ex.Message, "YoriDesk Setup", MessageBoxButton.OK, MessageBoxImage.Error);
            return 1;
        }
    }

    internal static string DetectInitialLanguage() {
        string stored = ReadInstalledValue("SetupLanguage");
        if (stored == "zh-cn" || stored == "ja" || stored == "en") return stored;
        int primary = GetUserDefaultUILanguage() & 0x3ff;
        if (primary == 4) return "zh-cn";
        if (primary == 17) return "ja";
        return "en";
    }

    internal static string ReadInstalledValue(string name) {
        try {
            using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (var key = machine.OpenSubKey(StateKey)) {
                return key == null ? null : key.GetValue(name) as string;
            }
        } catch {
            return null;
        }
    }

    internal static string DefaultInstallDir(out bool sameVersion) {
        sameVersion = false;
        string fallback = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ReachRemote");
        string existing = ReadInstalledValue("InstallLocation");
        if (string.IsNullOrEmpty(existing)) return fallback;
        existing = existing.Trim().TrimEnd('\\');
        string exe = System.IO.Path.Combine(existing, "ReachRemote.exe");
        if (!File.Exists(exe)) return fallback;
        try {
            string ver = FileVersionInfo.GetVersionInfo(exe).FileVersion ?? "";
            if (ver == SetupBuild.Version || ver.StartsWith(SetupBuild.Version + ".", StringComparison.Ordinal)) {
                sameVersion = true;
            }
        } catch {
            // Treat unreadable version as upgradeable.
        }
        return existing;
    }

    internal static void WritePendingLanguage(string lang) {
        try {
            using (var key = Registry.CurrentUser.CreateSubKey(UserKey)) {
                if (key != null) key.SetValue("PendingLanguage", lang, RegistryValueKind.String);
            }
        } catch {
            // Non-fatal: app falls back to system locale if user key is unavailable.
        }
    }

    internal static string CreateTempDir() {
        string dir = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "YoriSetup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    internal static void TryDeleteDir(string dir) {
        if (string.IsNullOrEmpty(dir)) return;
        try {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        } catch {
            // Best-effort cleanup of temp installer payload.
        }
    }

    internal static string ExtractEntry(string targetDir, string entryName, string outputName) {
        string outPath = System.IO.Path.Combine(targetDir, outputName);
        if (File.Exists(outPath)) return outPath;
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip")) {
            if (stream == null) throw new InvalidOperationException("Embedded installer payload is missing.");
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read)) {
                ZipArchiveEntry entry = archive.GetEntry(entryName);
                if (entry == null) throw new InvalidOperationException("Missing payload entry: " + entryName);
                entry.ExtractToFile(outPath, true);
            }
        }
        return outPath;
    }

    static string GetRawArguments() {
        string cmd = Environment.CommandLine ?? "";
        int i = 0;
        bool inQuotes = false;
        while (i < cmd.Length) {
            char c = cmd[i];
            if (c == '"') inQuotes = !inQuotes;
            else if (char.IsWhiteSpace(c) && !inQuotes) break;
            i++;
        }
        return i < cmd.Length ? cmd.Substring(i).Trim() : "";
    }

    static int RunHeadless(string rawArgs) {
        string tempDir = null;
        try {
            string lang = DetectInitialLanguage();
            tempDir = CreateTempDir();
            ExtractEntry(tempDir, "ReachRemote-x64.msi", "ReachRemote-x64.msi");
            string engine = ExtractEntry(tempDir, "ReachEngine-" + lang + ".exe", "ReachEngine.exe");
            var info = new ProcessStartInfo(engine, rawArgs) {
                WorkingDirectory = tempDir,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var process = Process.Start(info)) {
                process.WaitForExit();
                return process.ExitCode;
            }
        } catch {
            return 1;
        } finally {
            TryDeleteDir(tempDir);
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
    internal string SameVersionHint;
    internal string BadFolder;
    internal string PreparingTitle;
    internal string PreparingDetail;
    internal string InstallingTitle;
    internal string InstallingDetail;
    internal string FinishingTitle;
    internal string FinishingDetail;
    internal string DoneTitle;
    internal string DoneRebootNote;
    internal string LaunchNow;
    internal string Finish;
    internal string ErrorTitle;
    internal string ErrorGeneric;
    internal string Retry;
    internal string Close;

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
                SameVersionHint = "已安装相同版本，将原地修复/更新当前目录。",
                BadFolder = "请选择本机 NTFS 硬盘上的新文件夹或空文件夹，例如 D:\\ReachRemote。请使用仅管理员能更改程序文件的位置。",
                PreparingTitle = "正在准备安装文件…",
                PreparingDetail = "校验目录并解压安装组件，请稍候。",
                InstallingTitle = "正在安装 Yori 远程…",
                InstallingDetail = "配置系统服务与桌面快捷方式，如有权限提示请点击允许。",
                FinishingTitle = "即将完成…",
                FinishingDetail = "正在写入语言偏好并清理临时文件。",
                DoneTitle = "安装完成",
                DoneRebootNote = "已完成安装，请重启 Windows 以完成文件替换。",
                LaunchNow = "立即启动 Yori 远程",
                Finish = "完成",
                ErrorTitle = "安装未能完成",
                ErrorGeneric = "安装程序返回错误代码：",
                Retry = "返回重试",
                Close = "关闭"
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
                SameVersionHint = "同じバージョンがインストールされているため、現在のフォルダーを更新します。",
                BadFolder = "ローカルの NTFS ドライブ上の、新しいフォルダーまたは空のフォルダーを選んでください（例 D:\\ReachRemote）。プログラムファイルを管理者だけが変更できる場所を使用してください。",
                PreparingTitle = "インストールを準備しています…",
                PreparingDetail = "インストール先を確認し、ファイルを展開しています。",
                InstallingTitle = "YoriDesk をインストールしています…",
                InstallingDetail = "サービスとショートカットを構成しています。権限の確認が表示されたら許可してください。",
                FinishingTitle = "まもなく完了します…",
                FinishingDetail = "言語設定を保存し、一時ファイルを削除しています。",
                DoneTitle = "インストール完了",
                DoneRebootNote = "インストールは完了しました。ファイルの置換を完了するため Windows を再起動してください。",
                LaunchNow = "YoriDesk を起動",
                Finish = "完了",
                ErrorTitle = "インストールを完了できませんでした",
                ErrorGeneric = "インストーラーの終了コード：",
                Retry = "やり直す",
                Close = "閉じる"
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
            SameVersionHint = "The same version is already installed; files will be updated in place.",
            BadFolder = "Choose a new or empty folder on a local NTFS drive, such as D:\\ReachRemote. Use a location where only administrators can change program files.",
            PreparingTitle = "Preparing installation…",
            PreparingDetail = "Validating destination and extracting setup files.",
            InstallingTitle = "Installing YoriDesk…",
            InstallingDetail = "Setting up background service and shortcuts. Approve UAC if prompted.",
            FinishingTitle = "Finishing up…",
            FinishingDetail = "Saving language preference and cleaning up temporary files.",
            DoneTitle = "Installation Complete",
            DoneRebootNote = "Installation finished. Restart Windows to finish replacing files.",
            LaunchNow = "Launch YoriDesk",
            Finish = "Finish",
            ErrorTitle = "Installation did not complete",
            ErrorGeneric = "Installer exited with code: ",
            Retry = "Try Again",
            Close = "Close"
        };
    }
}

internal sealed class SetupWindow : Window {
    static readonly string[] LangCodes = new[] { "zh-cn", "ja", "en" };
    static readonly string[] LangLabels = new[] { "简体中文", "日本語", "English" };

    string currentLang;
    bool sameVersion;
    bool optionsExpanded = true;
    bool installing;
    string installedPath;
    bool rebootRequired;
    public int ExitCode { get; private set; }

    ComboBox langCombo;
    Button minButton;
    Button closeButton;
    TextBlock brandTitleText;
    TextBlock subtitleText;
    TextBlock taglineText;

    StackPanel readyPanel;
    Button installButton;
    Button customToggleButton;
    TextBlock customToggleLabel;
    TextBlock customChevron;
    StackPanel customBody;
    TextBlock installDirLabel;
    TextBox installDirBox;
    Button browseButton;
    TextBlock sameVersionHintText;
    TextBlock errorText;
    CheckBox desktopCheck;
    CheckBox startupCheck;
    CheckBox licenseCheck;

    StackPanel progressPanel;
    TextBlock progressTitleText;
    TextBlock progressDetailText;

    StackPanel finishPanel;
    TextBlock doneTitleText;
    TextBlock doneSubtitleText;
    Button launchButton;
    Button finishButton;

    StackPanel errorPanel;
    TextBlock errorHeadingText;
    TextBlock errorDetailText;
    Button retryButton;
    Button errorCloseButton;

    internal SetupWindow() {
        ExitCode = 0;
        currentLang = ReachSetup.DetectInitialLanguage();
        string initialDir = ReachSetup.DefaultInstallDir(out sameVersion);
        installedPath = initialDir;

        Title = "YoriDesk Setup";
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
            "    <Trigger Property='IsMouseOver' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Opacity' Value='0.93' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsPressed' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Opacity' Value='0.84' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#CBD5E1' />" +
            "      <Setter TargetName='Bd' Property='Effect' Value='{x:Null}' />" +
            "    </Trigger>" +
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
            "    <Trigger Property='IsPressed' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#EEF2FF' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'>" +
            "      <Setter TargetName='Bd' Property='Opacity' Value='0.5' />" +
            "    </Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var pillSecondaryBtnTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "  <Border x:Name='Bd' CornerRadius='20' Background='#FFFFFF' BorderBrush='#D5DAE8' BorderThickness='1' Padding='24,0'>" +
            "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' />" +
            "  </Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#F8FAFF' />" +
            "      <Setter TargetName='Bd' Property='BorderBrush' Value='#B8C0D9' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsPressed' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#EEF2FF' />" +
            "    </Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var chromeBtnTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "  <Border x:Name='Bd' CornerRadius='7' Background='Transparent'>" +
            "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' />" +
            "  </Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#14000000' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'>" +
            "      <Setter TargetName='Bd' Property='Opacity' Value='0.35' />" +
            "    </Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var closeBtnTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
            "  <Border x:Name='Bd' CornerRadius='7' Background='Transparent'>" +
            "    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' />" +
            "  </Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsMouseOver' Value='True'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#FEE2E2' />" +
            "      <Setter Property='Foreground' Value='#DC2626' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'>" +
            "      <Setter TargetName='Bd' Property='Opacity' Value='0.35' />" +
            "    </Trigger>" +
            "  </ControlTemplate.Triggers>" +
            "</ControlTemplate>");

        var textBoxTemplate = ParseTemplate(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='TextBox'>" +
            "  <Border x:Name='Bd' CornerRadius='8' Background='#FFFFFF' BorderBrush='#D5DAE8' BorderThickness='1' Padding='8,0'>" +
            "    <ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center' />" +
            "  </Border>" +
            "  <ControlTemplate.Triggers>" +
            "    <Trigger Property='IsKeyboardFocused' Value='True'>" +
            "      <Setter TargetName='Bd' Property='BorderBrush' Value='#635BFF' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'>" +
            "      <Setter TargetName='Bd' Property='Background' Value='#EEF1F7' />" +
            "      <Setter Property='Foreground' Value='#6B7280' />" +
            "    </Trigger>" +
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
            "    <Trigger Property='IsMouseOver' Value='True'>" +
            "      <Setter TargetName='Box' Property='BorderBrush' Value='#635BFF' />" +
            "    </Trigger>" +
            "    <Trigger Property='IsEnabled' Value='False'>" +
            "      <Setter Property='Opacity' Value='0.55' />" +
            "    </Trigger>" +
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

        // Top subtle purple-to-mint soft aura matching the YoriDesk website
        var topAura = new Border {
            Height = 200,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
            Background = new LinearGradientBrush {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0.35),
                GradientStops = new GradientStopCollection {
                    new GradientStop((Color)ColorConverter.ConvertFromString("#ECEBFF"), 0.0),
                    new GradientStop((Color)ColorConverter.ConvertFromString("#F7F8FF"), 0.52),
                    new GradientStop((Color)ColorConverter.ConvertFromString("#E4FBF3"), 1.0)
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

        // Top window bar (drag handle + language selector + minimize + close)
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
            var item = new ComboBoxItem {
                Content = LangLabels[i],
                Padding = new Thickness(10, 6, 10, 6),
                FontSize = 12.5,
                Cursor = Cursors.Hand
            };
            langCombo.Items.Add(item);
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
            if (!installing) Close();
        };

        topControls.Children.Add(langCombo);
        topControls.Children.Add(minButton);
        topControls.Children.Add(closeButton);
        topBar.Children.Add(topControls);
        rootStack.Children.Add(topBar);

        // Hero section (icon tile + title/subtitle/tagline)
        var heroPanel = new StackPanel {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(32, 10, 32, 24),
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

        // === STATE 1: READY PANEL ===
        readyPanel = new StackPanel();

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

        // Collapsible Custom Options Card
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
            Template = textBoxTemplate,
            IsEnabled = !sameVersion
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
            Template = secondaryBtnTemplate,
            IsEnabled = !sameVersion
        };
        AutomationProperties.SetAutomationId(browseButton, "BrowseButton");
        browseButton.Click += (s, e) => { BrowseForFolder(); };
        Grid.SetColumn(browseButton, 2);

        dirRow.Children.Add(installDirLabel);
        dirRow.Children.Add(installDirBox);
        dirRow.Children.Add(browseButton);
        customBody.Children.Add(dirRow);

        sameVersionHintText = new TextBlock {
            FontSize = 11.5,
            Foreground = BrushOf("#6B7280"),
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Visibility = sameVersion ? Visibility.Visible : Visibility.Collapsed
        };
        customBody.Children.Add(sameVersionHintText);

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
            IsChecked = true,
            FontSize = 12.5,
            Foreground = BrushOf("#374151"),
            Cursor = Cursors.Hand,
            Template = checkBoxTemplate,
            Margin = new Thickness(0, 0, 22, 0)
        };
        AutomationProperties.SetAutomationId(desktopCheck, "DesktopShortcutCheck");

        startupCheck = new CheckBox {
            IsChecked = true,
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

        // Footer license consent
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

        // === STATE 2: INSTALLING PANEL ===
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
                    new GradientStop((Color)ColorConverter.ConvertFromString("#5B52F6"), 0.0),
                    new GradientStop((Color)ColorConverter.ConvertFromString("#00C48C"), 1.0)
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

        // === STATE 3: FINISHED PANEL ===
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
            Margin = new Thickness(0, 0, 12, 0)
        };
        AutomationProperties.SetAutomationId(launchButton, "LaunchButton");
        launchButton.Click += (s, e) => {
            try {
                string appExe = System.IO.Path.Combine(installedPath, "ReachRemote.exe");
                if (File.Exists(appExe)) {
                    Process.Start(new ProcessStartInfo(appExe) {
                        WorkingDirectory = installedPath,
                        UseShellExecute = true
                    });
                }
            } catch {
                // Ignore launch failure on close.
            }
            ExitCode = 0;
            Close();
        };
        finishButton = new Button {
            Height = 42,
            MinWidth = 104,
            FontSize = 14,
            FontWeight = FontWeights.Medium,
            Foreground = BrushOf("#374151"),
            Cursor = Cursors.Hand,
            Template = pillSecondaryBtnTemplate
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

        // === STATE 4: ERROR PANEL ===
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
        retryButton.Click += (s, e) => { ShowReadyState(); };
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
        if (installing) {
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
        sameVersionHintText.Text = s.SameVersionHint;
        desktopCheck.Content = s.DesktopShortcut;
        startupCheck.Content = s.StartupShortcut;
        licenseCheck.Content = s.LicenseText;
        doneTitleText.Text = s.DoneTitle;
        doneSubtitleText.Text = rebootRequired ? s.DoneRebootNote : installedPath;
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
                installDirBox.Text = dialog.SelectedPath.TrimEnd('\\');
            }
        }
    }

    void ShowReadyState() {
        installing = false;
        langCombo.IsEnabled = true;
        closeButton.IsEnabled = true;
        readyPanel.Visibility = Visibility.Visible;
        progressPanel.Visibility = Visibility.Collapsed;
        finishPanel.Visibility = Visibility.Collapsed;
        errorPanel.Visibility = Visibility.Collapsed;
    }

    void StartInstall() {
        if (installing) return;
        string targetDir = (installDirBox.Text ?? "").Trim().TrimEnd('\\');
        string lang = currentLang;
        bool desktop = desktopCheck.IsChecked == true;
        bool startup = startupCheck.IsChecked == true;
        bool keepFolder = sameVersion;
        var s = SetupStrings.For(lang);

        installing = true;
        errorText.Visibility = Visibility.Collapsed;
        langCombo.IsEnabled = false;
        closeButton.IsEnabled = false;
        readyPanel.Visibility = Visibility.Collapsed;
        finishPanel.Visibility = Visibility.Collapsed;
        errorPanel.Visibility = Visibility.Collapsed;
        progressPanel.Visibility = Visibility.Visible;
        progressTitleText.Text = s.PreparingTitle;
        progressDetailText.Text = s.PreparingDetail;

        var worker = new Thread(() => {
            string tempDir = null;
            try {
                tempDir = ReachSetup.CreateTempDir();
                if (!keepFolder) {
                    string folderTool = ReachSetup.ExtractEntry(tempDir, "ReachFolder.exe", "ReachFolder.exe");
                    var checkInfo = new ProcessStartInfo(folderTool, "check \"" + targetDir + "\\.\"") {
                        WorkingDirectory = tempDir,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using (var checkProc = Process.Start(checkInfo)) {
                        checkProc.WaitForExit();
                        if (checkProc.ExitCode != 0) {
                            Dispatcher.BeginInvoke((Action)(() => {
                                ShowReadyState();
                                optionsExpanded = true;
                                customBody.Visibility = Visibility.Visible;
                                customChevron.Text = "▾";
                                errorText.Text = s.BadFolder;
                                errorText.Visibility = Visibility.Visible;
                            }));
                            return;
                        }
                    }
                }

                ReachSetup.ExtractEntry(tempDir, "ReachRemote-x64.msi", "ReachRemote-x64.msi");
                string engine = ReachSetup.ExtractEntry(tempDir, "ReachEngine-" + lang + ".exe", "ReachEngine.exe");

                Dispatcher.BeginInvoke((Action)(() => {
                    progressTitleText.Text = s.InstallingTitle;
                    progressDetailText.Text = s.InstallingDetail;
                }));

                string burnArgs = "/quiet /norestart \"ReachDesktopShortcut=" + (desktop ? "1" : "0") +
                    "\" \"ReachStartupShortcut=" + (startup ? "1" : "0") + "\"";
                if (!keepFolder) {
                    burnArgs += " \"ReachInstallFolder=" + targetDir + "\"";
                }

                int code;
                var burnInfo = new ProcessStartInfo(engine, burnArgs) {
                    WorkingDirectory = tempDir,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var burnProc = Process.Start(burnInfo)) {
                    burnProc.WaitForExit();
                    code = burnProc.ExitCode;
                }

                // 1602 = ERROR_INSTALL_USEREXIT, 1223 = ERROR_CANCELLED (user declined UAC)
                if (code == 1602 || code == 1223) {
                    Dispatcher.BeginInvoke((Action)(() => { ShowReadyState(); }));
                    return;
                }

                if (code != 0 && code != 3010) {
                    Dispatcher.BeginInvoke((Action)(() => {
                        installing = false;
                        langCombo.IsEnabled = true;
                        closeButton.IsEnabled = true;
                        progressPanel.Visibility = Visibility.Collapsed;
                        errorDetailText.Text = s.ErrorGeneric + code;
                        errorPanel.Visibility = Visibility.Visible;
                    }));
                    return;
                }

                Dispatcher.BeginInvoke((Action)(() => {
                    progressTitleText.Text = s.FinishingTitle;
                    progressDetailText.Text = s.FinishingDetail;
                }));

                ReachSetup.WritePendingLanguage(lang);
                string finalDir = ReachSetup.ReadInstalledValue("InstallLocation");
                if (!string.IsNullOrEmpty(finalDir)) {
                    targetDir = finalDir.Trim().TrimEnd('\\');
                }

                Dispatcher.BeginInvoke((Action)(() => {
                    installing = false;
                    langCombo.IsEnabled = true;
                    closeButton.IsEnabled = true;
                    installedPath = targetDir;
                    rebootRequired = (code == 3010);
                    progressPanel.Visibility = Visibility.Collapsed;
                    doneTitleText.Text = s.DoneTitle;
                    doneSubtitleText.Text = rebootRequired ? s.DoneRebootNote : installedPath;
                    finishPanel.Visibility = Visibility.Visible;
                }));
            } catch (Exception ex) {
                Dispatcher.BeginInvoke((Action)(() => {
                    installing = false;
                    langCombo.IsEnabled = true;
                    closeButton.IsEnabled = true;
                    progressPanel.Visibility = Visibility.Collapsed;
                    errorDetailText.Text = ex.Message;
                    errorPanel.Visibility = Visibility.Visible;
                }));
            } finally {
                ReachSetup.TryDeleteDir(tempDir);
            }
        });
        worker.IsBackground = true;
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }
}
