"""Check Reach account entry and host availability on a disposable Windows install."""
import time

from pywinauto.timings import wait_until
from pywinauto.uia_defines import NoPatternInterfaceError
from test_settings_ui import activate, find_label


def press(window, name):
    controls = window.descendants()
    matches = [c for c in controls if c.window_text().strip() == name]
    if not matches:
        matches = [c for c in controls if name in c.window_text()]
    if not matches:
        raise AssertionError(f"Missing button {name!r}")
    button = min(matches, key=lambda c: (c.element_info.control_type != "Button", len(c.window_text())))
    print("Activate", ascii(button.window_text()), button.element_info.control_type, flush=True)
    if name == "账户登录":
        button.click_input()
        return
    try:
        button.invoke()
    except (AttributeError, NoPatternInterfaceError, NotImplementedError):
        button.click_input()


def current_window():
    return find_label("设置", embedded=True).top_level_parent()


def open_general():
    activate("设置")
    current = current_window()
    print("Window controls", ascii([c.window_text() for c in current.descendants() if c.window_text()][:80]), flush=True)
    return current


window = open_general()
assert not any(node.window_text().strip() in ("Account", "账户") for node in window.descendants())
for action, expected in (("暂停接收连接", "恢复接收连接"), ("恢复接收连接", "暂停接收连接")):
    find_label(action, embedded=True)
    press(window, action)
    time.sleep(2)
    window = open_general()
    find_label(expected, embedded=True)

press(window, "账户登录")
def login_visible():
    labels = [node.window_text().strip().lower() for node in window.descendants()]
    return (any("github" in label or "google" in label or "microsoft" in label for label in labels)
            or (any("username" in label or "用户名" in label for label in labels)
                and any("password" in label or "密码" in label for label in labels)))

try:
    wait_until(20, .25, login_visible)
except Exception:
    print("Visible account controls", ascii([(c.element_info.control_type, c.window_text())
          for c in window.descendants() if c.window_text()][:80]), flush=True)
    raise
print("Opened the account sign-in dialog from the header and paused and resumed incoming connections.")
