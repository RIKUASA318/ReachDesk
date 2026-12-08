"""Exercise the real language chooser and cancel before installation."""
import ctypes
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
wait_until(15, .25, lambda: any("次へ" in w.window_text()
    for w in app.top_window().descendants(class_name="Button")))
app.kill()
print("Verified Windows installer default and Japanese wizard.")
