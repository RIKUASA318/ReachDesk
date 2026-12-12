# YoriDesk · Yori 远程

Yori 远程（YoriDesk）是一款基于 RustDesk 深度定制的 Windows x64 远程桌面客户端，采用单层现代 WPF 安装/卸载与离线 Sigstore 验签在线更新机制，并提供免登录网页端控制。

[下载 Windows 安装包](https://github.com/RIKUASA318/YoriDesk/releases/latest/download/YoriDesk-Setup.exe) · [官网](https://rikuasa318.github.io/YoriDesk/) · [网页控制](https://rikuasa318.github.io/YoriDesk/web-demo/) · [更新日志](https://rikuasa318.github.io/YoriDesk/releases.html) · [连接指南](https://rikuasa318.github.io/YoriDesk/guide.html) · [常见问题](https://rikuasa318.github.io/YoriDesk/faq.html)

## 快速开始

1. 在两台电脑上安装并打开 YoriDesk，在「开始协助」页面获取被控端设备码。
2. 在控制端输入对方设备码并点击「连接」（也支持浏览器打开 [网页控制](https://rikuasa318.github.io/YoriDesk/web-demo/) 直接免登录连接）。
3. 被控端确认请求并点击「允许本次连接」；如需长期管理自己的电脑，可勾选「以后始终允许这台电脑」完成配对，或在「设置 → 安全」配置固定访问密码。

## 仓库结构

- [`patches/`](patches/)：按领域拆分的 3 份互斥补丁（`rust-core` / `flutter-ui` / `i18n`），由 [`updater/integrate.py`](updater/integrate.py) 注入固定版本的上游源码。
- [`pairing/`](pairing/)、[`devices/`](devices/)、[`session/`](session/)、[`settings/`](settings/)：配对证明、快捷应用、弱网拥塞控制、远程实时状态胶囊与桌面设置模块。
- [`installer/`](installer/)、[`updater/`](updater/)：纯单层三语现代 WPF 安装/卸载一体器（`YoriDesk-Setup.exe`）与现代 WPF 离线 Sigstore 验签在线更新器（`YoriUpdate.exe`）。
- [`web/`](web/)：免登录浏览器网页控制端（详见 [`web/README.md`](web/README.md)）。
- [`docs/`](docs/)：官网、指南、FAQ 与自动同步 GitHub Releases 的更新日志（由 [`.github/workflows/pages.yml`](.github/workflows/pages.yml) 自动部署至 GitHub Pages）。

## 源码与许可

YoriDesk 基于 RustDesk 构建，默认使用上游公共中继服务，也支持自定义服务器。Windows 构建流水线固定上游源码版本，应用本仓库补丁并自动完成签名验证与发布。

[Windows 构建流程](.github/workflows/windows.yml) · [RustDesk](https://github.com/rustdesk/rustdesk) · [GNU AGPL v3](LICENCE)
