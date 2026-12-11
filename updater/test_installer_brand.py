"""Validate the actual desktop link and registered uninstall UI for each setup language."""
import os
from pathlib import Path
import subprocess
import sys
import winreg

from pywinauto import Application, Desktop
from pywinauto.timings import wait_until

lang = sys.argv[1]
shortcut, caption, remove, success = {
    "en": ("YoriDesk", "Uninstall", "Uninstall", "Uninstall Successfully Completed"),
    "zh-cn": ("Yori 远程", "卸载", "卸载", "卸载完成"),
    "ja": ("YoriDesk", "アンインストール", "アンインストール", "アンインストールが完了しました"),
}[lang]
app = Application(backend="uia").start(str(Path("ReachDesk.exe").resolve()))
wizard = app.window(title="YoriDesk Setup")
wizard.wait("visible", timeout=30)
combo = wizard.child_window(auto_id="LanguageCombo", control_type="ComboBox").wrapper_object()
combo.expand()
wait_until(10, .2, lambda: len(combo.descendants(control_type="ListItem")) == 3)
aliases = {"en": ("English",), "zh-cn": ("简体", "中文"), "ja": ("日本", "Japanese")}
items = combo.descendants(control_type="ListItem")
next(i for i in items if any(key in i.window_text() for key in aliases[lang])).click_input()
install_btn = wizard.child_window(auto_id="InstallButton", control_type="Button")
install_btn.wait("visible enabled", timeout=15)
install_btn.wrapper_object().click_input()
finish_btn = wizard.child_window(auto_id="FinishButton", control_type="Button")
finish_btn.wait("visible enabled", timeout=180)
finish_btn.wrapper_object().click_input()
app.wait_for_process_exit(timeout=20)
desktop = Path(os.environ["PUBLIC"]) / "Desktop"
assert (desktop / (shortcut + ".lnk")).is_file(), list(desktop.glob("*.lnk"))
with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\ReachRemote\InstallState\ReachRemote") as state:
    assert winreg.QueryValueEx(state, "SetupLanguage")[0] == lang
    bundle = winreg.QueryValueEx(state, "BundleId")[0]
with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall" + "\\" + bundle) as entry:
    assert winreg.QueryValueEx(entry, "DisplayName")[0] == "YoriDesk"
    command = winreg.QueryValueEx(entry, "UninstallString")[0]
window = Desktop(backend="win32").window(title=caption)
question, repair = {
    "en": ("Uninstall YoriDesk from this computer?", "Repair"),
    "zh-cn": ("要从这台电脑卸载 YoriDesk 吗？", "修复"),
    "ja": ("このコンピューターから YoriDesk をアンインストールしますか？", "修復"),
}[lang]

def visible_labels():
    return [c.window_text().replace("&", "") for c in window.descendants() if c.is_visible()]

def wait_for_confirmation():
    window.wait("visible", timeout=45)
    wait_until(30, .3, lambda: question in visible_labels())
    assert not ({"YoriDesk", repair} & set(visible_labels())), visible_labels()


# Cancelling from the Start menu must leave the application installed. Then use
# the actual Windows Installed apps command to exercise the other entry point.
start_link = Path(os.environ["ProgramData"]) / "Microsoft/Windows/Start Menu/Programs/YoriDesk/Uninstall YoriDesk.lnk"
os.startfile(start_link)
wait_for_confirmation()
cancel = {"en": "Cancel", "zh-cn": "取消", "ja": "キャンセル"}[lang]
next(c for c in window.descendants() if c.is_visible() and c.window_text().replace("&", "") == cancel).click_input()
dialog = Desktop(backend="win32").window(process=window.process_id(), class_name="#32770")
dialog.wait("visible", timeout=15)
dialog.child_window(control_id=6).click()  # IDYES, confirm cancellation
window.wait_not("exists", timeout=30)
assert start_link.is_file() and (desktop / (shortcut + ".lnk")).is_file()

subprocess.Popen(command)
wait_for_confirmation()


def advance():
    elements = [c for c in window.descendants() if c.is_visible()]
    for c in elements:
        label = c.window_text().replace("&", "")
        if success in label:
            return True
        if c.friendly_class_name() == "Button" and label == remove and c.is_enabled():
            c.click()
            break
    return False
wait_until(150, .5, advance)
assert not (desktop / (shortcut + ".lnk")).exists()
print("Verified desktop shortcut, install language and completed uninstall:", lang)
