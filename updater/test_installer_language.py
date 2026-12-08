"""Check installer language handoff and live client translation on a disposable Windows desktop."""
import ctypes
import subprocess
import winreg

import psutil
from test_settings_ui import app as client, activate, find_label
from pathlib import Path
from pywinauto import Application

app = Application(backend="win32").start(str(Path("ReachRemote-Setup.exe").resolve()))
dialog = app.window(class_name="#32770")
dialog.wait("visible", timeout=30)
combo = dialog.child_window(class_name="ComboBox").wrapper_object()
names = combo.item_texts()
selected = names[combo.selected_index()]
assert len(names) == 3, names
primary = ctypes.windll.kernel32.GetUserDefaultUILanguage() & 0x3ff
if primary not in (4, 17):
    assert "English" in selected, repr(selected)
jp = next(s for s in names if "日本" in s or "Japanese" in s)
combo.select(jp)
dialog.child_window(control_id=1).click()
from pywinauto.timings import wait_until
wait_until(20, .25, lambda: any(any(word in w.window_text() for word in ("次へ", "インストール"))
    for w in app.top_window().descendants(class_name="Button")))
app.top_window().child_window(control_id=1).click()
wait_until(120, .5, lambda: "完了" in app.top_window().child_window(control_id=1).window_text())
app.top_window().child_window(control_id=1).click()
with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\ReachRemote") as key:
    assert winreg.QueryValueEx(key, "PendingLanguage")[0] == "ja"
subprocess.Popen([str(client)])
home = find_label("サポートを開始", embedded=True).top_level_parent()
activate("設定")
activate("日本語")
activate("English")
find_label("Start assistance", embedded=True)
activate("All devices")
find_label("Connection history", embedded=True)
find_label("Favorites", embedded=True)
activate("Settings")
general = find_label("Windows startup and power", embedded=True).top_level_parent()
assert not any("Pause incoming" in c.window_text() for c in general.descendants())
general.capture_as_image().save("reach-general.png")
activate("Security")
security = find_label("Authorized computers", embedded=True).top_level_parent()
security.capture_as_image().save("reach-security.png")
activate("About")
find_label("Client version", embedded=True)
# Leave the CI desktop ready for a new user-interface process in the Chinese smoke suite.
process = psutil.Process(home.process_id())
assert Path(process.exe()) == client
process.terminate()
process.wait(15)
print("Verified Japanese setup and first launch, then English navigation, device tabs and About.")
