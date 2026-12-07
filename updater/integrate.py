"""Integrate Reach settings into the pinned, already patched upstream checkout."""
from pathlib import Path
from shutil import copyfile
import sys

root = Path(sys.argv[1])
build = int(sys.argv[2])
branding = Path(__file__).resolve().parents[1] / "branding"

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
  static const buildNumber = BUILD_NUMBER;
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
      subtitle: Text(error.isEmpty ? '构建 BUILD_NUMBER · Windows x64' : error),
      trailing: TextButton(onPressed: busy ? null : () async {
        setState(() { busy = true; error = ''; });
        try {
          await ReachUpdateSettings.launch();
        } catch (_) {
          if (mounted) setState(() => error = '无法启动更新组件，请重新安装 Reach。');
        } finally { if (mounted) setState(() => busy = false); }
      }, child: Text(busy ? '正在检查或更新…' : '检查更新'))),
    SwitchListTile(title: const Text('启动时检查更新'),
      subtitle: const Text('发现新版时提醒我，安装前询问'),
      value: bind.mainGetLocalOption(key: ReachUpdateSettings.keyName) == 'Y',
      onChanged: (v) async {
        await bind.mainSetLocalOption(key: ReachUpdateSettings.keyName, value: v ? 'Y' : 'N');
        if (mounted) setState(() {});
      }),
    ListTile(title: const Text('开源许可'), trailing: const Icon(Icons.chevron_right),
      onTap: () => showLicensePage(context: context, applicationName: 'Reach 远程',
        applicationVersion: '构建 BUILD_NUMBER',
        applicationLegalese: '基于 RustDesk，按 GNU AGPL v3 分发。版权归原作者及贡献者所有。')),
  ]);
}

class _General extends""".replace("BUILD_NUMBER", str(build)))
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
        if args[0] == "--reach-update-idle" {
            std::process::exit(if crate::ipc::reach_update_idle().unwrap_or(false) { 0 } else { 2 });
        }
        if args[0] == "--version" {''')
