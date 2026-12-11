# YoriDesk · Yori 远程

Yori 远程是一款 Windows x64 远程桌面客户端。你可以在另一台电脑上操作鼠标键盘、听远端声音，也可以传文件。临时协助由对方确认，自己的电脑可以配对后重复连接。

[下载 Windows 安装包](https://github.com/RIKUASA318/ReachDesk/releases/latest/download/ReachDesk.exe) · [官网](https://rikuasa318.github.io/ReachDesk/) · [网页控制（公测）](https://rikuasa318.github.io/ReachDesk/web-demo/) · [更新日志](https://rikuasa318.github.io/ReachDesk/releases.html) · [连接指南](https://rikuasa318.github.io/ReachDesk/guide.html) · [常见问题](https://rikuasa318.github.io/ReachDesk/faq.html)

## 第一次连接

1. 两台电脑安装并打开 Yori 远程，在「开始协助」找到被控电脑的设备码。
2. 在控制电脑输入对方的设备码，点击「连接」。如果公共服务要求登录，从顶部账户入口登录后重试。
3. 被控端核对请求并点「允许本次连接」。为自己的电脑设置无人值守时，可勾选「以后始终允许这台电脑」，按提示核对指纹并完成配对。

## 仓库结构

- [`patches/`](patches/)：按领域拆分的 4 份互斥补丁（`rust-core` / `flutter-ui` / `i18n` / `msi`），由 [`updater/integrate.py`](updater/integrate.py) 统一注入固定版本的上游源码。
- [`pairing/`](pairing/)、[`devices/`](devices/)、[`session/`](session/)、[`settings/`](settings/)：配对证明、快捷应用、弱网拥塞控制与桌面设置模块。
- [`installer/`](installer/)、[`updater/`](updater/)：三语 Windows 安装引导与离线 Sigstore 验签在线更新器。
- [`web/`](web/)：独立浏览器网页控制端与测试环境（详见 [`web/README.md`](web/README.md)）。
- [`docs/`](docs/)：官网、指南、FAQ 与自动同步 GitHub Releases 的更新日志（由 [`.github/workflows/pages.yml`](.github/workflows/pages.yml) 部署至 GitHub Pages）。

## 源码与许可

YoriDesk 基于 RustDesk，默认使用上游公共连接服务。Windows 构建流程固定上游源码版本，应用本仓库的改动并生成安装包。

[Windows 构建流程](.github/workflows/windows.yml) · [RustDesk](https://github.com/rustdesk/rustdesk) · [GNU AGPL v3](LICENCE)
