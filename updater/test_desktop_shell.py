"""Check first-launch size and the actual tray popup on a clean Windows runner."""
import subprocess
import time
from pathlib import Path

import psutil
import win32api
import win32gui
import win32process
from PIL import ImageGrab
from pywinauto.timings import wait_until_passes

from test_settings_ui import app


def find_window(class_name, *, hidden=False, pid=None):
    handles = []

    def visit(hwnd, _):
        if win32gui.GetClassName(hwnd) != class_name:
            return
        if not hidden and not win32gui.IsWindowVisible(hwnd):
            return
        owner = win32process.GetWindowThreadProcessId(hwnd)[1]
        if pid is not None and pid != owner:
            return
        try:
            if Path(psutil.Process(owner).exe()) == app:
                handles.append(hwnd)
        except psutil.Error:
            pass

    win32gui.EnumWindows(visit, None)
    if not handles:
        raise LookupError(class_name)
    return handles[0]


def wait_window(class_name, **kwargs):
    return wait_until_passes(25, .25, lambda: find_window(class_name, **kwargs),
                             exceptions=(LookupError,))


main = wait_window("FLUTTER_RUNNER_WIN32_WINDOW")
time.sleep(1)
x, y, right, bottom = win32gui.GetWindowRect(main)
work = win32api.GetMonitorInfo(win32api.MonitorFromWindow(main))["Work"]
width, height = work[2] - work[0], work[3] - work[1]
print("First launch", right - x, bottom - y, "work area", width, height)
assert min(1080, width - 32) - 20 <= right - x <= width + 16
assert min(744, height - 32) - 20 <= bottom - y <= height + 16

try:
    tray = find_window("tray_icon_app", hidden=True)
except LookupError:
    subprocess.Popen([str(app), "--tray"])
    tray = wait_window("tray_icon_app", hidden=True)

# A hidden icon only has a shell rectangle once the overflow pane opens.
# Drive the actual taskbar as the user does before measuring the popup.
from pywinauto import Desktop
from pywinauto.keyboard import send_keys

pid = win32process.GetWindowThreadProcessId(tray)[1]
desktop = Desktop(backend="uia")


def find_icon():
    for cls in ("NotifyIconOverflowWindow", "Shell_TrayWnd"):
        for panel in desktop.windows(class_name=cls):
            for node in panel.descendants(control_type="Button"):
                if "yori" in node.window_text().lower() and node.parent().window_text() != "Running applications":
                    return node
    return None


time.sleep(3)
button = find_icon()
if button is None:
    bar = desktop.window(class_name="Shell_TrayWnd")
    expander = next((c for c in bar.descendants(control_type="Button")
                     if c.window_text() in ("Notification Chevron", "Show hidden icons")), None)
    if expander:
        expander.click_input()
        time.sleep(1)
    button = find_icon()
if button is None:
    for cls in ("NotifyIconOverflowWindow", "Shell_TrayWnd"):
        for panel in desktop.windows(class_name=cls):
            print(cls, [(c.element_info.control_type, ascii(c.window_text())[:48])
                        for c in panel.descendants()][:45])
    raise AssertionError("No visible YoriDesk tray icon")
print("Tray button", button.rectangle(), pid)
button.click_input(button="right")
try:
    popup = wait_window("#32768", pid=pid)
    time.sleep(.4)
    bounds = win32gui.GetWindowRect(popup)
    w, h = bounds[2] - bounds[0], bounds[3] - bounds[1]
    image = ImageGrab.grab(bbox=bounds).convert("RGB")
    violet = sum(n for n, (r, g, b) in image.getcolors(w * h)
                 if b - r > 65 and b - g > 75)
    # Check that both the icons and the command text actually rendered.
    labels = image.crop((w // 4, 0, w - 4, h))
    ink = sum(n for n, rgb in labels.getcolors(w * h) if max(rgb) < 100)
    print("Tray menu", w, h, "violet icon pixels", violet, "text pixels", ink)
    assert w >= 190 and h >= 210 and violet > 30 and ink > 200
finally:
    send_keys("{ESC}")

# Check the effective installer output on the disposable Windows profile.
subprocess.run(["powershell.exe", "-NoProfile", "-NonInteractive", "-Command", r"""
$ErrorActionPreference = 'Stop'
$rules = @(Get-NetFirewallRule -PolicyStore PersistentStore -DisplayName 'YoriDesk Service')
if ($rules.Count -ne 2) { throw 'Expected exactly two YoriDesk rules' }
$protocols = foreach ($rule in $rules) {
    $addr = $rule | Get-NetFirewallAddressFilter
    $app = $rule | Get-NetFirewallApplicationFilter
    if ($rule.Direction -ne 'Inbound' -or $rule.Action -ne 'Allow' -or
        [int]$rule.Profile -ne 3 -or $rule.Enabled -ne 'True' -or
        ($addr.RemoteAddress -join ',') -ne 'LocalSubnet' -or
        [Environment]::ExpandEnvironmentVariables($app.Program) -ne "$env:ProgramFiles\YoriDesk\YoriDesk.exe") {
        throw 'Unexpected firewall exception'
    }
    ($rule | Get-NetFirewallPortFilter).Protocol
}
if (($protocols | Sort-Object) -join ',' -ne 'TCP,UDP') { throw 'Unexpected LAN protocols' }
$acl = [System.IO.Directory]::GetAccessControl("$env:ProgramFiles\YoriDesk")
if (-not $acl.AreAccessRulesProtected -or
    $acl.GetOwner([System.Security.Principal.SecurityIdentifier]).Value -ne 'S-1-5-32-544') {
    throw 'Unprotected service folder'
}
Write-Output 'Verified private/domain LAN firewall rules and protected service directory.'
"""], check=True)
