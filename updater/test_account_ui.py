"""Check YoriDesk account entry and host availability on a disposable Windows install."""
import os
import re
import time

from pywinauto.timings import wait_until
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
    window.set_focus()
    wait_until(8, .2, button.is_enabled)
    button.click_input()


def current_window():
    return find_label("设置", embedded=True).top_level_parent()


def open_general():
    activate("设置")
    current = current_window()
    return current


source = int(os.environ["SOURCE_BUILD"])
if source > 80:
    activate("开始协助")
    # Flutter merges static text into the card's semantics node.
    # Action buttons each expose a distinct screen rectangle.
    device = find_label("复制设备码", embedded=True)
    method = find_label("立即刷新", embedded=True)
    share = find_label("复制并分享", embedded=True)
    left, middle, right = [control.rectangle() for control in (device, method, share)]
    assert left.left < middle.left < right.left, (left, middle, right)
    assert max(r.top for r in (left, middle, right)) < min(r.bottom for r in (left, middle, right)), (left, middle, right)
    print("Verified horizontal device ID, verification method and sharing controls.", left, middle, right)

if source >= 83:
    # This suite runs only on a disposable Windows VM. Inspect the copied
    # number without printing it or the temporary access code to the CI log.
    import win32clipboard
    import win32con

    def copied_nine_digits():
        try:
            win32clipboard.OpenClipboard()
            try:
                number = win32clipboard.GetClipboardData(win32con.CF_UNICODETEXT)
                return bool(re.fullmatch(r"[1-9][0-9]{8}", number))
            finally:
                win32clipboard.CloseClipboard()
        except Exception:
            return False

    wait_until(15, .25, device.is_enabled)
    device.click_input()
    wait_until(8, .25, copied_nine_digits)
    print("Verified a nine-digit ID copied from a fresh Windows installation.")

window = open_general()
assert not any(node.window_text().strip() in ("Account", "账户") for node in window.descendants())
if source >= 86:
    # Only navigate. Never accept a PIN/UAC dialog or change a security option.
    # The sidebar 'Settings' label exists before Flutter replaces the home page.
    # Wait for a control from the General page before querying the tab strip.
    window = find_label("开机自启动", embedded=True).top_level_parent()

    def verify_settings_tab(tab, *expected):
        try:
            press(window, tab)
            for label in expected:
                find_label(label, embedded=True)
        except Exception:
            print("Settings controls", ascii([node.window_text() for node in window.descendants()
                                              if node.window_text()][:48]), flush=True)
            raise
        labels = [node.window_text() for node in window.descendants()]
        for removed in ("高级安全设置", "高级设置", "音频输入设备"):
            assert not any(removed in text for text in labels), removed
        return labels

    security = verify_settings_tab("安全", "远程权限", "两步验证")
    if any("管理权限" in text for text in security):
        press(window, "管理权限")
        find_label("允许传输系统声音", embedded=True)
    verify_settings_tab("画面", "默认显示方式", "显示远程光标")
    verify_settings_tab("网络", "允许局域网发现", "代理设置")
    verify_settings_tab("常规", "开机自启动")
    print("Verified settings navigation and visible display and network controls.")

if int(os.environ["SOURCE_BUILD"]) >= 16:
    labels = [c.window_text() for c in window.descendants()]
    assert not any("暂停接收连接" in text or "恢复接收连接" in text for text in labels)
else:
    for action, expected in (("暂停接收连接", "恢复接收连接"), ("恢复接收连接", "暂停接收连接")):
        find_label(action, embedded=True)
        press(window, action)
        time.sleep(2)
        window = open_general()
        find_label(expected, embedded=True)

if 72 <= source <= 80:
    labels = [node.window_text().strip() for node in window.descendants() if node.window_text()]
    assert not any("账户登录" in text or "Sign in to YoriDesk" in text for text in labels), labels
    print("Legacy build hides sign-in on public servers.")
else:
    press(window, "登录服务器" if source > 80 else "账户登录")
    def login_visible():
        labels = [node.window_text().strip().lower() for node in window.descendants()]
        if source > 80:
            return any(provider in label for label in labels
                       for provider in ("github", "google", "microsoft"))
        return (any("github" in label or "google" in label or "microsoft" in label for label in labels)
                or (any("username" in label or "用户名" in label for label in labels)
                    and any("password" in label or "密码" in label for label in labels)))

    try:
        wait_until(20, .25, login_visible)
    except Exception:
        print("Visible account controls", ascii([(c.element_info.control_type, c.window_text())
              for c in window.descendants() if c.window_text()][:80]), flush=True)
        raise
    print("Opened server sign-in from the header and verified sign-in options.")
