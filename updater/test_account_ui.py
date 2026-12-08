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
wait_until(15, .25, lambda: any(node.element_info.element.CurrentIsPassword
                               for node in window.descendants(control_type="Edit")))
print("Opened the account sign-in dialog from the header and paused and resumed incoming connections.")
