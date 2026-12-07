"""Open Settings and check the public update channel from the installed Reach UI."""
import os
from pathlib import Path
import subprocess
import time

import psutil
from pywinauto import Desktop
from pywinauto.uia_defines import NoPatternInterfaceError

app = Path(os.environ["ProgramFiles"]) / "ReachRemote" / "ReachRemote.exe"
subprocess.Popen([str(app)])
win32 = Desktop(backend="win32")
uia = Desktop(backend="uia")


def find_label(label):
    end = time.monotonic() + 55
    seen = 0
    while time.monotonic() < end:
        for window in win32.windows(class_name="FLUTTER_RUNNER_WIN32_WINDOW"):
            try:
                if Path(psutil.Process(window.process_id()).exe()) != app:
                    continue
                window.maximize()
                elements = uia.window(handle=window.handle).descendants()
                seen = max(seen, len(elements))
                for element in elements:
                    if element.window_text().strip() == label:
                        return element
            except (psutil.NoSuchProcess, OSError):
                continue
        time.sleep(.7)
    raise RuntimeError(f"Missing Reach control {label!r}; saw {seen} accessible elements")


def activate(label):
    control = find_label(label)
    try:
        control.invoke()
    except (AttributeError, NotImplementedError, NoPatternInterfaceError):
        control.click_input()


activate("设置")
activate("检查更新")
end = time.monotonic() + 50
while time.monotonic() < end:
    for window in win32.windows(class_name="#32770", title="Reach 远程 · 在线更新"):
        labels = " ".join(w.window_text() for w in window.children(class_name="Static"))
        buttons = window.children(class_name="Button")
        if "发现 Reach 远程更新" in labels:
            next(b for b in buttons if b.control_id() == 2).click()
            print("Settings button opened a newer-build update offer.")
            break
        if "当前已是最新版本" in labels:
            buttons[0].click()
            print("Settings button verified the installed build is current.")
            break
        if "更新未完成" in labels:
            raise RuntimeError("The Reach update check failed")
    else:
        time.sleep(.5)
        continue
    break
else:
    raise RuntimeError("Settings check did not open the updater result")
