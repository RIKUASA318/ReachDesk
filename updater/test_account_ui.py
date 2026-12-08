"""Check Reach account entry and host availability on a disposable Windows install."""
from pywinauto.timings import wait_until

from test_settings_ui import activate, find_label

activate("设置")
service = find_label("暂停接收连接", embedded=True)
window = service.top_level_parent()
assert not any(node.window_text().strip() in ("Account", "账户") for node in window.descendants())
activate("暂停接收连接")
find_label("恢复接收连接", embedded=True)
activate("恢复接收连接")
find_label("暂停接收连接", embedded=True)
activate("账户登录")
wait_until(15, .25, lambda: any(node.element_info.element.CurrentIsPassword
                               for node in window.descendants(control_type="Edit")))
print("Opened the account sign-in dialog from the header and paused and resumed incoming connections.")
