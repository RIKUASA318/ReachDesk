"""Check installer language handoff and live client translation on a disposable Windows desktop."""
import ctypes
import subprocess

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
diagnostics = open("reach-client.log", "w", encoding="utf-8")
subprocess.Popen([str(client)], stdout=diagnostics, stderr=diagnostics)
home = find_label("サポートを開始", embedded=True).top_level_parent()
activate("設定")
# The language row is below the Windows power and theme cards. Bring it into
# the visible scroll area before clicking the custom picker.
window = home
window.set_focus()
import time
from pywinauto import mouse
def select_language_option(label, picker=False):
    deadline = time.monotonic() + 12
    while time.monotonic() < deadline:
        elements = window.descendants()
        element = next((e for e in elements if label in e.window_text()), None)
        if element is not None:
            box = element.rectangle()
            x = (box.left + box.right) // 2
            y = box.bottom - 28 if picker else (box.top + box.bottom) // 2
            if 0 <= x < ctypes.windll.user32.GetSystemMetrics(0) and 0 <= y < ctypes.windll.user32.GetSystemMetrics(1):
                print("Selecting", ascii(label), box, (x, y), flush=True)
                mouse.move(coords=(x,y))
                time.sleep(.25)
                mouse.press(coords=(x,y))
                time.sleep(.12)
                mouse.release(coords=(x,y))
                return
        time.sleep(.3)
    raise RuntimeError("Missing visible language option " + label)
time.sleep(1.5)
for _ in range(3):
    select_language_option("日本語", picker=True)
    time.sleep(.8)
    if any("English" in e.window_text() for e in window.descendants()):
        break
    from pywinauto.keyboard import send_keys
    send_keys("{ENTER}")
    time.sleep(.5)
    if any("English" in e.window_text() for e in window.descendants()):
        break
try:
    select_language_option("English")
except RuntimeError:
    # Capture the disposable test window to diagnose how native accessibility groups this dialog.
    print(ascii(Path("reach-client.log").read_text(errors="replace")[-2500:]), flush=True)
    from io import BytesIO
    import base64
    im = window.capture_as_image().convert("RGB")
    im.thumbnail((720, 540))
    data = BytesIO()
    im.save(data, format="JPEG", quality=70)
    print("LANGUAGE_SCREEN " + base64.b64encode(data.getvalue()).decode("ascii"), flush=True)
    print(ascii([(e.element_info.control_type, e.window_text(), str(e.rectangle()))
                 for e in window.descendants() if e.window_text()]), flush=True)
    raise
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
