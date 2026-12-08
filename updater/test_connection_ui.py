"""Exercise the installed partner field and repeated connections to a loopback-only test peer."""
import socket
import time

import win32clipboard
from pywinauto.keyboard import send_keys
from pywinauto.timings import wait_until

from test_settings_ui import activate, find_label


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


field = partner_field()
field.click_input()
send_keys("^a{BACKSPACE}")
assert not find_label("连接").is_enabled()
paste("12          3456")
wait_until(5, .1, lambda: field.iface_value.CurrentValue == "123 456")
assert find_label("连接").is_enabled()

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
        # Only this runner can reach the test endpoint. Closing the peer simulates a dropped link.
        conn, _ = listener.accept()
        conn.close()
        time.sleep(2)
print("Verified empty input, spaced paste, local connection attempt and a second attempt after disconnect.")
