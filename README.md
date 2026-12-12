# YoriDesk · Yori 远程

通过 Windows 客户端或浏览器，远程操作一台已授权的 Windows 电脑。你可以协助他人排查问题，也可以连接自己的常用设备。

**[下载 Windows x64 安装包](https://github.com/RIKUASA318/YoriDesk/releases/latest/download/YoriDesk-Setup.exe)** · **[打开网页控制端](https://rikuasa318.github.io/YoriDesk/web-demo/)** · [官网](https://rikuasa318.github.io/YoriDesk/) · [更新日志](https://rikuasa318.github.io/YoriDesk/releases.html)

> 从 1.6.10 或更早版本升级时，请手动下载并运行一次 `YoriDesk-Setup.exe` 完成迁移。1.7.0 起支持客户端内更新。

## 第一次连接

1. **被控端**安装并打开 Yori 远程，在「开始协助」查看本机设备码和访问模式，将设备码发给协助者。
2. **控制端**打开客户端或免登录的网页控制端，输入对方的设备码，点击「连接」。
3. **按访问模式授权**。手动确认时，被控端核对请求后点击「允许本次连接」。使用临时密码时，由控制端输入被控端提供的密码。

临时协助请只向可信的人提供密码，结束后可刷新密码。长期访问自己的电脑，可在「设置 → 安全」管理固定访问密码，或在确认连接时授权可信设备配对。

[连接指南](https://rikuasa318.github.io/YoriDesk/guide.html) · [常见问题](https://rikuasa318.github.io/YoriDesk/faq.html)

## 常用功能

- **设备管理**：从最近连接或收藏中选择设备，发起远程桌面、仅查看或文件传输。
- **远控会话**：查看直连或中继状态、延迟和帧率，按网络情况切换画质。
- **网页控制**：支持多屏切换、远程音频、双向剪贴板和聊天。被控电脑仍需运行客户端。
- **问题排查**：在「设置 → 关于 → 支持与诊断」导出日志。分享前请检查并遮盖敏感信息。

## 源码与构建

YoriDesk 基于 [RustDesk](https://github.com/rustdesk/rustdesk) 开发，默认使用上游公共中继服务，也可配置自定义服务器。

- [Windows 构建流程](.github/workflows/windows.yml) 拉取指定版本的上游源码，通过 [集成脚本](updater/integrate.py) 应用[补丁](patches/)并整合[配对](pairing/)、[设备](devices/)、[会话](session/)和[设置](settings/)模块。
- [安装程序](installer/)与[在线更新器](updater/)使用 WPF。更新器通过 Sigstore 离线验证更新清单。
- [网页控制端构建说明](web/README.md) · [官网源码](docs/) · [Pages 部署流程](.github/workflows/pages.yml)。官网图标在部署时从 [branding/](branding/) 复制到站点的 `assets/` 目录。

本项目采用 [GNU AGPL v3](LICENCE) 许可。
