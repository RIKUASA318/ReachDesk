"""Drive the actual Windows directory page on a disposable fresh machine or during a version upgrade."""
import os
import sys
from pathlib import Path
from pywinauto import Application
from pywinauto.timings import wait_until

target = Path(sys.argv[1])
app = Application(backend="uia").start(str(Path("ReachDesk.exe").resolve()))
wizard = app.window(title="YoriDesk Setup")
wizard.wait("visible", timeout=30)
combo = wizard.child_window(auto_id="LanguageCombo", control_type="ComboBox").wrapper_object()
combo.expand()
wait_until(10, .2, lambda: len(combo.descendants(control_type="ListItem")) == 3)
next(i for i in combo.descendants(control_type="ListItem") if "English" in i.window_text()).click_input()
edit = wizard.child_window(auto_id="InstallDirBox", control_type="Edit")
edit.wait("visible enabled", timeout=15)
edit_wrapper = edit.wrapper_object()
assert Path(edit_wrapper.get_value()) == Path(os.environ["ProgramFiles"]) / "ReachRemote", edit_wrapper.get_value()
edit_wrapper.set_edit_text(str(target))
install = wizard.child_window(auto_id="InstallButton", control_type="Button")
install.wait("visible enabled", timeout=15)
assert "Install" in install.window_text(), install.window_text()
wizard.capture_as_image().save("reach-setup-directory.png")
install.wrapper_object().click_input()
finish = wizard.child_window(auto_id="FinishButton", control_type="Button")
try:
    finish.wait("visible enabled", timeout=180)
except Exception:
    print(ascii([(c.element_info.automation_id, c.window_text()) for c in wizard.descendants()]))
    raise
wizard.capture_as_image().save("reach-setup-finish.png")
finish.wrapper_object().click_input()
app.wait_for_process_exit(timeout=20)
assert (target / "ReachRemote.exe").is_file(), target
