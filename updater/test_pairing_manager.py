"""Verify device-specific revocation with disposable local records on a Windows CI machine."""
import os
import subprocess
import winreg
from pathlib import Path

from pywinauto import Application
from pywinauto.timings import wait_until

helper = Path(os.environ["ProgramFiles"]) / "YoriDesk" / "YoriPairing.exe"
path = r"SOFTWARE\YoriDesk\PairedControllers"
if int(os.environ.get("SOURCE_BUILD", "0")) >= 80:
    assert not helper.exists(), "Pairing manager must no longer ship"
    result = subprocess.run([str(helper.with_name("YoriDesk.exe")), "--reach-pairing-check",
                             "1234567", "ab" * 32, "123456"], timeout=15)
    assert result.returncode == 2, "Old grant attempts must always fail"
    raise SystemExit(0)

# These keys contain no private counterpart and cannot authenticate.
selected, untouched = "ab" * 32, "cd" * 32
with winreg.CreateKey(winreg.HKEY_LOCAL_MACHINE, path) as grants:
    for fingerprint, device in [(selected, "123456"), (untouched, "654321")]:
        winreg.SetValueEx(grants, fingerprint, 0, winreg.REG_SZ, device)

try:
    application = Application(backend="win32").start(f'"{helper}" manage')
    window = application.window(title="Yori 远程 · 已授权电脑")
    window.wait("visible", timeout=20)
    devices = window.child_window(class_name_re=r"WindowsForms10\.LISTBOX.*").wrapper_object()
    remove = window.child_window(title="撤销所选电脑的授权").wrapper_object()
    devices.select("123456  ·  " + selected[:16])
    wait_until(5, .2, remove.is_enabled)
    remove.click()
    wait_until(5, .2, lambda: devices.item_count() == 1)
    with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, path) as grants:
        assert winreg.QueryValueEx(grants, untouched)[0] == "654321"
        try:
            winreg.QueryValueEx(grants, selected)
        except FileNotFoundError:
            pass
        else:
            raise AssertionError("The selected record was still present after revocation")
    window.close()
    print("Verified actual installed manager revokes only the selected controller.")
finally:
    with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, path, 0, winreg.KEY_SET_VALUE) as grants:
        for fingerprint in (selected, untouched):
            try:
                winreg.DeleteValue(grants, fingerprint)
            except FileNotFoundError:
                pass
