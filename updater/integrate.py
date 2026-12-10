"""Integrate Reach settings into the pinned, already patched upstream checkout."""
from pathlib import Path
from shutil import copyfile
import re
import sys
import subprocess

root = Path(sys.argv[1])
build = int(sys.argv[2])
source_dir = Path(__file__).resolve().parents[1]
branding = source_dir / "branding"
version = (source_dir / "VERSION").read_text().strip()
if not re.fullmatch(r"(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)", version):
    raise ValueError("Expected a three-part Reach release version")

copyfile(source_dir / "pairing/proof.rs", root / "src/reach_pairing_proof.rs")

# The runner, tray and MSI shortcuts resolve their icon from different files.
for target in ("flutter/windows/runner/resources/app_icon.ico", "flutter/assets/icon.ico",
               "res/icon.ico", "res/tray-icon.ico"):
    copyfile(branding / "ReachLink.ico", root / target)
for target in ("flutter/assets/icon.png", "flutter/assets/logo.png"):
    copyfile(branding / "ReachLink.png", root / target)

msi_resources = root / "res/msi/Package/Resources"
msi_resources.mkdir(exist_ok=True)
for name in ("WixUIDialogBmp.bmp", "WixUIBannerBmp.bmp"):
    copyfile(branding / name, msi_resources / name)


def edit(path, old, new):
    file = root / path
    source = file.read_text(encoding="utf-8")
    if source.count(old) != 1:
        raise ValueError(f"Unexpected upstream source: {path}, {old}")
    file.write_text(source.replace(old, new), encoding="utf-8")

# The machine's registered location also covers older Reach installations.
folders = "res/msi/Package/Components/Folders.wxs"
edit(folders, 'Id="InstallFolderSearch" Root="HKCR" Key="$(var.RegKeyRoot)"',
     r'Id="InstallFolderSearch" Root="HKLM" Key="Software\Classes\$(var.RegKeyRoot)"')
edit(folders, '<StandardDirectory Id="ProgramFiles6432Folder">', r'''<Property Id="REACHDESTINATION" Secure="yes" />
        <Property Id="REACHREGISTERED" Secure="yes">
            <RegistrySearch Id="ReachMachineLocation" Root="HKLM" Bitness="always64"
                Key="Software\$(var.Product)\InstallState\$(var.Product)" Name="InstallLocation" Type="raw" />
        </Property>
        <SetProperty Id="INSTALLFOLDER_INNER" Action="ReachRestoreDestination" Value="[REACHREGISTERED]"
            Before="CostInitialize" Sequence="first" Condition="REACHREGISTERED AND NOT REACHDESTINATION AND NOT SavedInstallFolderCmdLineValue" />
        <SetProperty Id="INSTALLFOLDER_INNER" Action="ReachSelectDestination" Value="[REACHDESTINATION]"
            Before="CostInitialize" Sequence="first" Condition="REACHDESTINATION" />
        <StandardDirectory Id="ProgramFiles6432Folder">''')
package = "res/msi/Package/Package.wxs"
edit(package, '<InstallExecuteSequence>', r'''<Binary Id="ReachFolderHelper" SourceFile="Resources\ReachFolder.exe" />
        <CustomAction Id="ReachPrepareFolder" BinaryRef="ReachFolderHelper"
            ExeCommand='prepare "[INSTALLFOLDER_INNER]." "[REACHREGISTERED]#"' Execute="deferred" Impersonate="no" Return="check" />
        <InstallExecuteSequence>
            <Custom Action="ReachPrepareFolder" Before="CreateFolders" Condition='NOT (REMOVE~="ALL")' />''')

pages = "flutter/lib/desktop/pages/"
settings = pages + "desktop_setting_page.dart"
conn = pages + "connection_page.dart"
edit(conn, "import 'dart:async';", """import 'dart:async';
import 'desktop_setting_page.dart';
import 'desktop_tab_page.dart';""")
edit(conn, "if (mounted) _allPeersLoader.getAllPeers();", """if (mounted) {
          _allPeersLoader.getAllPeers();
          ReachUpdateSettings.checkOnStartup();
        }""")
edit(settings, "  safety,\n  network,", "  safety,\n  keyboard,\n  network,")
edit(settings, "      SettingsTabKey.safety,","      SettingsTabKey.safety,\n    if (isWindows && !bind.isIncomingOnly()) SettingsTabKey.keyboard,")
edit(settings, "        case SettingsTabKey.network:\n          settingTabs", """        case SettingsTabKey.keyboard:
          settingTabs.add(_TabInfo(tab, 'Keyboard', Icons.keyboard_outlined, Icons.keyboard));
          break;
        case SettingsTabKey.network:
          settingTabs""")
edit(settings, "        case SettingsTabKey.network:\n          children", """        case SettingsTabKey.keyboard:
          children.add(const _General(keyboardOnly: true));
          break;
        case SettingsTabKey.network:
          children""")
edit(settings, "  const _General({Key? key})", "  final bool keyboardOnly;\n  const _General({Key? key, this.keyboardOnly = false})")
edit(settings, "        if (!isWeb) service(),", """        if (widget.keyboardOnly) keyboardShortcuts() else ...[
        if (isWindows) ...[
          _Card(title: 'Windows 启动与电源', children: [
            ListTile(title: const Text('登录时启动的应用'),
              subtitle: const Text('在 Windows 设置中管理登录后运行的程序'),
              onTap: () => launchUrlString('ms-settings:startupapps')),
            ListTile(title: const Text('休眠与远程连接'),
              subtitle: const Text('电脑休眠后无法接收请求。打开系统设置调整待机时间'),
              onTap: () => launchUrlString('ms-settings:powersleep')),
          ]),
        ],
        if (!isWeb) service(),""")
edit(settings, "        if (!bind.isIncomingOnly()) keyboardShortcuts(),", "        if (!isWindows && !bind.isIncomingOnly()) keyboardShortcuts(),\n        ],")
edit(settings, "      if (showAutoUpdate)", "      if (!isWindows && showAutoUpdate)")
edit(settings, "class _General extends", """class ReachUpdateSettings extends StatefulWidget {
  const ReachUpdateSettings({super.key});
  static const keyName = 'reach-check-updates-on-start';
  static Future<int> launch({bool startup = false}) async {
    final app = File(Platform.resolvedExecutable).parent;
    // Keep the updater itself replaceable while Windows Installer is running.
    final dir = await Directory.systemTemp.createTemp('ReachCheck-');
    try {
      final exe = await File('${app.path}/ReachUpdate.exe').copy('${dir.path}/ReachUpdate.exe');
      final p = await Process.start(exe.path, ['--root', app.path, if (startup) '--startup']);
      return await p.exitCode;
    } finally {
      try { await dir.delete(recursive: true); } catch (_) {}
    }
  }

  static Future<void> checkOnStartup() async {
    if (bind.mainGetLocalOption(key: keyName) != 'Y') return;
    try { await launch(startup: true); } catch (_) {}
  }

  @override
  State<ReachUpdateSettings> createState() => _ReachUpdateSettingsState();
}

class _ReachUpdateSettingsState extends State<ReachUpdateSettings> {
  bool busy = false;
  String error = '';
  @override
  Widget build(BuildContext context) => _Card(title: 'Reach 远程', children: [
    ListTile(title: const Text('客户端版本'),
      subtitle: const SelectableText('REACH_VERSION'),
      trailing: TextButton(onPressed: busy ? null : () async {
        setState(() { busy = true; error = ''; });
        try {
          await ReachUpdateSettings.launch();
        } catch (_) {
          if (mounted) setState(() => error = '无法启动更新组件，请重新安装 Reach。');
        } finally { if (mounted) setState(() => busy = false); }
      }, child: Text(busy ? '正在检查或更新…' : '检查更新'))),
    if (error.isNotEmpty) Text(error),
    SwitchListTile(title: const Text('启动时检查更新'),
      subtitle: const Text('发现新版时提醒我，安装前询问'),
      value: bind.mainGetLocalOption(key: ReachUpdateSettings.keyName) == 'Y',
      onChanged: (v) async {
        await bind.mainSetLocalOption(key: ReachUpdateSettings.keyName, value: v ? 'Y' : 'N');
        if (mounted) setState(() {});
      }),
  ]);
}

class _General extends""")
edit("src/ipc.rs", '#[cfg(target_os = "macos")]\n    HasNoActiveConns', '#[cfg(any(windows, target_os = "macos"))]\n    HasNoActiveConns')
edit("src/ipc.rs", '#[cfg(target_os = "macos")]\n        Data::HasNoActiveConns', '#[cfg(any(windows, target_os = "macos"))]\n        Data::HasNoActiveConns')
edit("src/ipc.rs", "pub fn get_id() -> String {", """#[cfg(windows)]
#[tokio::main(flavor = "current_thread")]
pub async fn reach_update_idle() -> ResultType<bool> {
    let mut c = connect(1500, "").await?;
    c.send(&Data::HasNoActiveConns(None)).await?;
    Ok(matches!(c.next_timeout(1500).await?, Some(Data::HasNoActiveConns(Some(true)))))
}

pub fn get_id() -> String {""")
edit("src/core_main.rs", '        if args[0] == "--version" {', '''        #[cfg(windows)]
        if args[0] == "--reach-pairing-check" {
            let ok = args.len() == 4 && args[1].parse::<i32>().ok().map_or(false, |id|
                crate::ipc::reach_pairing_check(id, args[2].clone(), args[3].clone()).unwrap_or(false));
            std::process::exit(if ok { 0 } else { 2 });
        }
        #[cfg(windows)]
        if args[0] == "--reach-update-idle" {
            std::process::exit(if crate::ipc::reach_update_idle().unwrap_or(false) { 0 } else { 2 });
        }
        if args[0] == "--version" {''')

# Keep the upstream protocol version intact; brand the public CLI and PE metadata.
edit("src/core_main.rs", 'println!("{}", crate::VERSION);\n            return None;',
     f'println!("{version}");\n            return None;')
pubspec = "flutter/pubspec.yaml"
upstream_versions = re.findall(r"(?m)^version: \d+\.\d+\.\d+\+\d+$", (root / pubspec).read_text(encoding="utf-8"))
if len(upstream_versions) != 1:
    raise ValueError("Expected one Flutter package version in the pinned upstream source")
edit(pubspec, upstream_versions[0], f"version: {version}+{build}")

subprocess.run(["git", "apply", str(source_dir / "reach-ui.patch")], cwd=root, check=True)
edit(settings, "SelectableText('REACH_VERSION')", f"SelectableText('{version}')")

copyfile(source_dir / "session/pacing.rs", root / "src/reach_stream.rs")
copyfile(source_dir / "session/reach_session.dart",
         root / "flutter/lib/common/widgets/reach_session.dart")
copyfile(source_dir / "session/reach_session_test.dart", root / "flutter/test/reach_session_test.dart")
subprocess.run(["git", "apply", str(source_dir / "reach-session.patch")], cwd=root, check=True)

subprocess.run(["git", "apply", str(source_dir / "reach-devices.patch")], cwd=root, check=True)
for module, destination in (
    ("reach_apps.rs", "src"),
    ("reach_device_ownership.dart", "flutter/lib/models"),
    ("reach_device_directory.dart", "flutter/lib/models"),
    ("reach_device_toolbar.dart", "flutter/lib/desktop/widgets"),
    ("reach_quick_apps.dart", "flutter/lib/desktop/widgets"),
    ("reach_device_ownership_test.dart", "flutter/test"),
):
    copyfile(source_dir / "devices" / module, root / destination / module)

subprocess.run(["git", "apply", str(source_dir / "reach-desktop-controls.patch")], cwd=root, check=True)

# Windows reads these version resources when listing startup applications.
runner = "flutter/windows/runner/Runner.rc"
edit(runner, '"RustDesk Remote Desktop"', '"ReachDesk"')
edit(runner, '"ProductName", "RustDesk"', '"ProductName", "ReachDesk"')
edit(runner, '"CompanyName", "Purslane Tech Pte. Ltd."', '"CompanyName", "ReachDesk"')
edit(runner, '"InternalName", "rustdesk"', '"InternalName", "ReachDesk"')
edit(runner, '"OriginalFilename", "rustdesk.exe"', '"OriginalFilename", "ReachRemote.exe"')
edit(runner, 'VS_VERSION_INFO VERSIONINFO', 'STRINGTABLE\nBEGIN\n  4101 "ReachDesk"\nEND\n\nVS_VERSION_INFO VERSIONINFO')

# Retain the upgrade code, service, settings and startup approval identifiers.
# MSI owns both desktop shortcut variants, including their removal.
shortcuts = "res/msi/Package/Components/RustDesk.wxs"
regs = "res/msi/Package/Components/Regs.wxs"
loc = "res/msi/Package/Language/Package.en-us.wxl"
edit(package, '<Package Name="$(var.Product)"', '<Package Name="ReachDesk" Codepage="936"')
edit(loc, 'Codepage="1252"', 'Codepage="936"')
edit(folders, '<Directory Id="App.StartMenu" Name="$(var.Product)"', '<Directory Id="App.StartMenu" Name="ReachDesk"')
edit(regs, '<RegistryValue Type="string" Name="InstallLocation"', '''<RegistryValue Type="string" Name="SetupLanguage" Value="[REACHLANG]" />
                    <RegistryValue Type="string" Name="BundleId" Value="[REACHBUNDLEID]" />
                    <RegistryValue Type="string" Name="InstallLocation"''')
for prop, reg_name in (("REACHLANG", "SetupLanguage"), ("REACHBUNDLEID", "BundleId")):
    edit(folders, '<Property Id="REACHDESTINATION"', f'''<Property Id="{prop}" Secure="yes" />
        <Property Id="SAVED{prop}" Secure="yes">
            <RegistrySearch Id="Find{prop}" Root="HKLM" Bitness="always64"
                Key="Software\\ReachRemote\\InstallState\\ReachRemote" Name="{reg_name}" Type="raw" />
        </Property>
        <SetProperty Id="{prop}" Value="[SAVED{prop}]" After="AppSearch" Sequence="first"
            Condition="NOT {prop} AND SAVED{prop}" />
        <Property Id="REACHDESTINATION"''')
desktop = re.search(r'<Component Id="App.Desktop.Shortcut".*?</Component>', (root / shortcuts).read_text(), re.S).group()
en = desktop.replace('Condition="', 'Transitive="yes" Condition="REACHLANG &lt;&gt; &quot;zh-cn&quot; AND (', 1).replace('&quot;y&quot;">', '&quot;y&quot;)">', 1)
en = en.replace('Name="!(loc.SC_Client)"', 'Name="ReachDesk"')
cn = en.replace('App.Desktop.Shortcut','App.Desktop.ShortcutCN').replace('CA8FB7AA-17F7-4E36-A58A-5A016A303709','D3457018-8950-4BFC-A8EC-CA261A369486').replace('&lt;&gt;', '=').replace('Name="ReachDesk"', 'Name="Reach 远程"')
edit(shortcuts, desktop, en+'\n            '+cn)
edit(shortcuts, '<ComponentRef Id="App.Desktop.Shortcut" />', '<ComponentRef Id="App.Desktop.Shortcut" />\n            <ComponentRef Id="App.Desktop.ShortcutCN" />')
edit(shortcuts, 'Id="App.StartupFolder.ShortcutTray" Name=', 'Id="App.StartupFolder.ShortcutTray" DisplayResourceDll="[!App.exe]" DisplayResourceId="4101" Name=')
edit(shortcuts, 'Description="!(loc.SC_Client_Tray_Desc)" Target="[!App.exe]" Arguments="--tray"',
     'Description="!(loc.SC_Client_Tray_Desc)" Target="[INSTALLFOLDER_INNER]ReachUpdate.exe" Arguments="--tray-startup login"')
edit(shortcuts, 'Id="App.StartMenu.ShortcutUninstall" Name="!(loc.SC_Uninstall)" Description="!(loc.SC_Uninstall_Desc)" Target="[System6432Folder]msiexec.exe" Arguments="/x [ProductCode]"',
     'Id="App.StartMenu.ShortcutUninstall" Name="!(loc.SC_Uninstall)" Description="!(loc.SC_Uninstall_Desc)" Target="[INSTALLFOLDER_INNER]ReachUpdate.exe" Arguments="--uninstall"')
for key, value in (('SC_Client','ReachDesk'), ('SC_Client_Desc','ReachDesk'), ('SC_Uninstall','Uninstall ReachDesk'),
                   ('SC_Uninstall_Desc','Uninstall ReachDesk'), ('SC_Client_Tray_Desc','ReachDesk')):
    old = re.search(r'<String Id="'+key+r'" Value="[^"]+"', (root / loc).read_text()).group()
    edit(loc, old, f'<String Id="{key}" Value="{value}"')

copyfile(source_dir / "settings/reach_setting_icon.dart",
         root / "flutter/lib/common/widgets/reach_setting_icon.dart")
copyfile(source_dir / "settings/reach_settings.dart",
         root / "flutter/lib/desktop/pages/reach_settings.dart")
subprocess.run(["git", "apply", str(source_dir / "settings/desktop.patch")], cwd=root, check=True)
subprocess.run(["git", "apply", str(source_dir / "settings/caption.patch")], cwd=root, check=True)
subprocess.run(["git", "apply", str(source_dir / "reach-client-features.patch")], cwd=root, check=True)
subprocess.run(["git", "apply", str(source_dir / "session/controls.patch")], cwd=root, check=True)
subprocess.run(["git", "apply", str(source_dir / "session/control-center.patch")], cwd=root, check=True)

copyfile(source_dir / "settings/reach_keyboard_settings.dart",
         root / "flutter/lib/common/widgets/keyboard_shortcuts/reach_keyboard_settings.dart")
subprocess.run(["git", "apply", str(source_dir / "settings/layout.patch")], cwd=root, check=True)
subprocess.run(["git", "apply", str(branding / "window-title.patch")], cwd=root, check=True)
subprocess.run(["git", "apply", str(source_dir / "devices/history-menu.patch")], cwd=root, check=True)
subprocess.run(["git", "apply", str(source_dir / "session/network-recovery.patch")], cwd=root, check=True)
