"""Exercise only Reach's local installer dialogs on a disposable Windows runner."""
import hashlib
import os
import shutil
import subprocess
import tempfile
import time
from pathlib import Path

from pywinauto import Desktop

app = Path(os.environ["ProgramFiles"]) / "ReachRemote"
helper = app / "ReachUpdate.exe"
digest = lambda p: hashlib.sha256(p.read_bytes()).digest()
old_hash = digest(helper)
desktop = Desktop(backend="win32")
with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as temp:
    copied = Path(temp) / helper.name
    shutil.copyfile(helper, copied)
    proc = subprocess.Popen([str(copied), "--root", str(app)])
    def accept_prompt(expected):
        deadline = time.monotonic() + 300
        while time.monotonic() < deadline and proc.poll() is None:
            for window in desktop.windows(process=proc.pid, class_name="#32770"):
                labels = " ".join(w.window_text() for w in window.children(class_name="Static"))
                if expected in labels:
                    buttons = window.children(class_name="Button")
                    # A one-button Windows information box can expose IDCANCEL.
                    if len(buttons) == 1:
                        buttons[0].click()
                    else:
                        next(b for b in buttons if b.control_id() == 1).click()
                    return
                if labels and "更新未完成" in labels:
                    raise RuntimeError(labels)
            time.sleep(.3)
        raise RuntimeError("Missing Reach prompt: " + expected)
    accept_prompt("发现 Reach 远程更新")
    accept_prompt("安装包已验证")
    deadline = time.monotonic() + 180
    observed = set()
    while time.monotonic() < deadline and proc.poll() is None:
        for w in desktop.windows(class_name="#32770"):
            if w.window_text() not in ("ReachRemote", "Reach 远程 · 在线更新"):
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
            if w.process_id() == proc.pid and "请重启 Windows" in details:
                next(b for b in w.children(class_name="Button") if b.control_id() == 1).click()
        for window in desktop.windows(process=proc.pid, class_name="#32770"):
            labels = " ".join(w.window_text() for w in window.children(class_name="Static"))
            if "更新未完成" in labels:
                raise RuntimeError(labels)
        time.sleep(.5)
    if proc.wait(timeout=5) != 0 or digest(helper) == old_hash:
        raise RuntimeError("The installed updater did not change to the new release")
    proc = subprocess.Popen([str(helper)])
    accept_prompt("当前已是最新版本")
    if proc.wait(timeout=30) != 0:
        raise RuntimeError("Current version check failed")
print("Confirmed live signed download, in-place Windows upgrade and up-to-date result.")
