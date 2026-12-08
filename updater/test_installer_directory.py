"""Drive the actual Windows directory page on a disposable fresh machine or during a version upgrade."""
import os
import sys
from pathlib import Path
from pywinauto import Application
from pywinauto.timings import wait_until

target = Path(sys.argv[1])
app = Application(backend="win32").start(str(Path("ReachRemote-Setup.exe").resolve()))
language = app.window(class_name="#32770")
language.wait("visible", timeout=30)
languages = language.child_window(class_name="ComboBox").wrapper_object()
languages.select(next(text for text in languages.item_texts() if "English" in text))
language.child_window(control_id=1).click()
next_button = lambda: app.top_window().child_window(control_id=1)
wait_until(20, .25, lambda: "Next" in next_button().window_text())
next_button().click()
wizard = app.window(title_re=r"Reach Remote Setup.*", class_name="#32770")
edit = wizard.child_window(control_id=1019)
edit.wait("visible", timeout=15)
assert Path(edit.window_text()) == Path(os.environ["ProgramFiles"]) / "ReachRemote", edit.window_text()
edit.set_edit_text(str(target))
edit.type_keys("{TAB}")
install = wizard.child_window(control_id=1)
install.wait("visible enabled ready", timeout=15)
assert "Install" in install.window_text()
wizard.capture_as_image().save("reach-setup-directory.png")
install.click_input()
try:
    wait_until(120, .5, lambda: "Finish" in wizard.child_window(control_id=1).window_text())
except Exception:
    print(ascii([(w.window_text(), [(c.class_name(), c.window_text()) for c in w.descendants()])
                 for w in app.windows()]))
    raise
wizard.capture_as_image().save("reach-setup-finish.png")
wizard.child_window(control_id=1).click()
app.wait_for_process_exit(timeout=20)
assert (target / "ReachRemote.exe").is_file(), target
