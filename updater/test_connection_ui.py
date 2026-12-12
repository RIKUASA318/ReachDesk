"""Exercise the installed partner field and repeated connections to a loopback-only test peer."""
import os
import re
import socket
import subprocess
import time

import win32clipboard
from pywinauto.keyboard import send_keys
from pywinauto.timings import wait_until

from test_settings_ui import activate, app, find_label, uia, win32


def paste(text):
    win32clipboard.OpenClipboard()
    try:
        win32clipboard.EmptyClipboard()
        win32clipboard.SetClipboardText(text, win32clipboard.CF_UNICODETEXT)
    finally:
        win32clipboard.CloseClipboard()
    send_keys("^v")


def partner_field():
    activate("开始协助")
    window = find_label("连接伙伴设备", embedded=True).top_level_parent()
    window.set_focus()
    for field in window.descendants(control_type="Edit"):
        if not field.iface_value.CurrentIsReadOnly:
            return field
    raise RuntimeError("Partner device input missing")


def connect_button():
    window = find_label("连接伙伴设备", embedded=True).top_level_parent()
    for node in window.descendants():
        if node.window_text().strip() in ("Connect", "连接"):
            return node
    raise RuntimeError("Connect button missing")


field = partner_field()
field.click_input()
send_keys("^a{BACKSPACE}")
def button_appearance():
    # Flutter may expose the label as an enabled text node inside a disabled button.
    # Capture the label plus button fill to check the actual visible state.
    time.sleep(.45)
    button = connect_button()
    image = button.capture_as_image().convert("RGB")
    return max(image.getcolors(image.width * image.height))[1]


wait_until(5, .1, lambda: field.iface_value.CurrentValue == "")
empty_color = button_appearance()
paste("12          3456")
wait_until(5, .1, lambda: field.iface_value.CurrentValue == "123 456")
filled_color = button_appearance()
print("Connect button colors for empty and filled input:", empty_color, filled_color)
if int(os.environ["SOURCE_BUILD"]) >= 10:
    assert empty_color != filled_color
    send_keys("^a{BACKSPACE}")
    wait_until(5, .1, lambda: field.iface_value.CurrentValue == "")
    assert button_appearance() == empty_color

with socket.socket() as listener:
    listener.bind(("127.0.0.1", 0))
    listener.listen()
    listener.settimeout(45)
    address = "127.0.0.1:" + str(listener.getsockname()[1])
    for attempt in range(2):
        field = partner_field()
        field.click_input()
        send_keys("^a")
        paste(address)
        wait_until(5, .1, lambda: field.iface_value.CurrentValue == address)
        send_keys("{ENTER}")
        if int(os.environ["SOURCE_BUILD"]) >= 80:
            activate("请求对方允许")
        # Only this runner can reach the test endpoint. Closing the peer simulates a dropped link.
        conn, _ = listener.accept()
        remote = win32.window(title_re=re.escape(address) + ".*")
        with conn:
            if int(os.environ["SOURCE_BUILD"]) >= 21:
                remote.wait("visible", timeout=12)
                controls = uia.window(handle=remote.handle)
                wait_until(8, .2, lambda: any(
                    "正在连接设备" in node.window_text() or "Connecting to device" in node.window_text()
                    for node in controls.descendants()
                ))
                if attempt == 0:
                    remote.capture_as_image().save("reach-connecting.png")
        remote.wait("visible", timeout=15)
        remote.close()
        remote.wait_not("visible", timeout=15)
print("Verified empty input, spaced paste, local connection attempt and a second attempt after disconnect.")

if int(os.environ["SOURCE_BUILD"]) >= 45:
    # The loopback session above persisted a last remote ID, as in an existing installation.
    previous = win32.window(handle=partner_field().top_level_parent().handle)
    previous.close()
    previous.wait_not("exists", timeout=20)
    subprocess.Popen([str(app)])
    field = partner_field()
    assert field.iface_value.CurrentValue == "", "Last partner ID restored after restart"
    assert button_appearance() == empty_color
    print("Verified a fresh launch with a saved last partner leaves the field empty.")
