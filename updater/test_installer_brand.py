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
    "en": ("ReachDesk", "Uninstall", "Uninstall", "Uninstall Successfully Completed"),
    "zh-cn": ("Reach 远程", "卸载", "卸载", "卸载完成"),
    "ja": ("ReachDesk", "アンインストール", "アンインストール", "アンインストールが完了しました"),
}[lang]
app = Application(backend="win32").start(str(Path("ReachDesk.exe").resolve()))
dialog = app.window(class_name="#32770")
dialog.wait("visible", timeout=30)
combo = dialog.child_window(class_name="ComboBox").wrapper_object()
labels = combo.item_texts()
aliases = {"en": ("English",), "zh-cn": ("简体", "简体中文", "簡體", "Simp", "中文"), "ja": ("日本", "Japanese")}
combo.select(next(s for s in labels if any(key in s for key in aliases[lang])))
dialog.child_window(control_id=1).click()
wizard = app.window(title_re=".*ReachDesk.*", class_name="#32770")
wizard.wait("visible", timeout=30)
next_label = {"en": "Next", "zh-cn": "下一步", "ja": "次へ"}[lang]
def welcome_ready():
    button = wizard.child_window(control_id=1).wrapper_object()
    return button.is_visible() and button.is_enabled() and next_label in button.window_text()
wait_until(30, .25, welcome_ready)
wizard.child_window(control_id=1).click_input()
wizard.child_window(control_id=1019).wait("visible", timeout=20)
wizard.child_window(control_id=1).click()  # install in the default directory
done = {"en": "Finish", "zh-cn": "完成", "ja": "完了"}[lang]
wait_until(160, .5, lambda: done in wizard.child_window(control_id=1).window_text())
wizard.child_window(control_id=1).click()
app.wait_for_process_exit(timeout=20)
desktop = Path(os.environ["PUBLIC"]) / "Desktop"
assert (desktop / (shortcut + ".lnk")).is_file(), list(desktop.glob("*.lnk"))
with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\ReachRemote\InstallState\ReachRemote") as state:
    assert winreg.QueryValueEx(state, "SetupLanguage")[0] == lang
    bundle = winreg.QueryValueEx(state, "BundleId")[0]
with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall" + "\\" + bundle) as entry:
    assert winreg.QueryValueEx(entry, "DisplayName")[0] == "ReachDesk"
    command = winreg.QueryValueEx(entry, "UninstallString")[0]
window = Desktop(backend="win32").window(title=caption)
question, repair = {
    "en": ("Uninstall ReachDesk from this computer?", "Repair"),
    "zh-cn": ("要从这台电脑卸载 ReachDesk 吗？", "修复"),
    "ja": ("このコンピューターから ReachDesk をアンインストールしますか？", "修復"),
}[lang]

def visible_labels():
    return [c.window_text().replace("&", "") for c in window.descendants() if c.is_visible()]

def wait_for_confirmation():
    window.wait("visible", timeout=45)
    wait_until(30, .3, lambda: question in visible_labels())
    assert not ({"ReachDesk", repair} & set(visible_labels())), visible_labels()


# Cancelling from the Start menu must leave the application installed. Then use
# the actual Windows Installed apps command to exercise the other entry point.
start_link = Path(os.environ["ProgramData"]) / "Microsoft/Windows/Start Menu/Programs/ReachDesk/Uninstall ReachDesk.lnk"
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
