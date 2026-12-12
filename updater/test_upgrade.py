"""Exercise only Reach's local installer dialogs on a disposable Windows runner."""
import hashlib
import os
import win32api
import win32con
import win32event
import win32process
import time

from test_settings_ui import dismiss_version_result, install_dir, open_update, uia
from pywinauto import Desktop
from pywinauto.uia_defines import NoPatternInterfaceError

helper = install_dir / ("YoriUpdate.exe" if (install_dir / "YoriUpdate.exe").exists() else "ReachUpdate.exe")
digest = lambda p: hashlib.sha256(p.read_bytes()).digest()
old_hash = digest(helper)
desktop = Desktop(backend="win32")
window = open_update(upgrading=True, about=int(os.environ["SOURCE_BUILD"]) >= 8)
pid = window.process_id()
process = win32api.OpenProcess(win32con.SYNCHRONIZE | win32con.PROCESS_QUERY_INFORMATION, False, pid)


def running():
    return win32event.WaitForSingleObject(process, 0) == win32event.WAIT_TIMEOUT


UPDATER_TITLES = ("Yori 远程 · 在线更新", "Reach 远程 · 在线更新")


def accept_prompt(expected):
    targets = (expected,) if isinstance(expected, str) else expected
    deadline = time.monotonic() + 300
    while time.monotonic() < deadline and running():
        for title in UPDATER_TITLES:
            for window in desktop.windows(process=pid, title=title):
                uia_win = uia.window(handle=window.handle)
                descendants = uia_win.descendants()
                labels = " ".join(w.window_text() for w in descendants if w.window_text())
                if any(target in labels for target in targets):
                    buttons = [b for b in descendants if b.element_info.control_type == "Button"]
                    if len(buttons) == 1:
                        target_btn = buttons[0]
                    else:
                        target_btn = next(
                            (b for b in buttons if b.element_info.automation_id == "PrimaryButton" or b.window_text().strip() in ("确定", "OK")),
                            buttons[-1],
                        )
                    try:
                        target_btn.invoke()
                    except (AttributeError, NotImplementedError, NoPatternInterfaceError):
                        target_btn.click_input()
                    return
                if labels and "更新未完成" in labels:
                    raise RuntimeError(labels)
        time.sleep(.3)
    raise RuntimeError("Missing updater prompt: " + str(expected))
accept_prompt(("发现 Yori 远程更新", "发现 Reach 远程更新"))
accept_prompt("安装包已验证")
deadline = time.monotonic() + 180
observed = set()
while time.monotonic() < deadline and running():
    for w in desktop.windows(class_name="#32770"):
        if w.window_text() not in ("ReachRemote",) + UPDATER_TITLES:
            continue
        details = " ".join(x.window_text() for x in w.children()
                           if x.class_name() in ("Static", "Button"))
        message = (w.window_text(), details)
        if message not in observed:
            print(ascii(message), flush=True)
            observed.add(message)
        # Windows Installer asks to restart the local preview's tray on upgrade.
        if w.window_text() == "ReachRemote" and "Automatically &close applications" in details:
            buttons = w.children(class_name="Button")
            next(b for b in buttons if "Automatically &close applications" in b.window_text()).click()
            next(b for b in buttons if b.window_text() == "OK").click()
            continue
        if (w.window_text() == "ReachRemote" and
                "The setup was unable to automatically close all requested applications" in details):
            next(b for b in w.children(class_name="Button") if b.window_text() == "OK").click()
            continue
        if w.process_id() == pid and "请重启 Windows" in details:
            w.children(class_name="Button")[0].click()
    for title in UPDATER_TITLES:
        for window in desktop.windows(process=pid, title=title):
            uia_win = uia.window(handle=window.handle)
            labels = " ".join(w.window_text() for w in uia_win.descendants() if w.window_text())
            if "更新未完成" in labels:
                raise RuntimeError(labels)
    time.sleep(.5)
if (win32event.WaitForSingleObject(process, 5000) != win32event.WAIT_OBJECT_0 or
        win32process.GetExitCodeProcess(process) != 0 or digest(helper) == old_hash):
    raise RuntimeError("The installed updater did not change to the new release")
result = dismiss_version_result(open_update(check_assist=True, about=True))
if result != "current":
    raise RuntimeError("The updated client did not report the current build")
print("Verified update prompt, signed download, in-place upgrade, new assistance page and Settings update check.")
