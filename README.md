# YoriDesk · Yori 远程

通过 Windows 客户端或浏览器，远程操作一台已授权的 Windows 电脑。你可以协助他人排查问题，也可以连接自己的常用设备。

**[下载 Windows x64 安装包](https://github.com/RIKUASA318/YoriDesk/releases/latest/download/YoriDesk-Setup.exe)** · **[打开网页控制端](https://rikuasa318.github.io/YoriDesk/web-demo/)** · [官网](https://rikuasa318.github.io/YoriDesk/) · [更新日志](https://rikuasa318.github.io/YoriDesk/releases.html)

> 从 1.6.10 或更早版本升级时，请手动下载并运行一次 `YoriDesk-Setup.exe` 完成迁移。1.7.0 起支持客户端内更新。

## 第一次连接

1. **被控端**在「开始协助」查看本机设备码，打开「允许远程协助」。
2. **控制端**输入设备码，选择「请求对方允许」或输入验证码。网页端留空验证码即可发送手动请求。
3. **被控端**收到请求时核对来源，点击「允许本次连接」。使用正确的验证码可直接连接，验证码连接启用两步验证时还须完成第二步。

如果 RustDesk 公共服务器要求登录，请在**发起连接的电脑**上通过主窗口右上角的账户图标登录，再重新连接。公共服务器登录和被控端的设备验证是两个独立步骤。

1.8.1 默认使用临时验证码，每次远控结束后刷新。可在首页切换为自定义验证码或同时接受两种验证码。复制分享只包含设备码和临时码。自定义验证码长期有效，请勿分享。手动请求可在「设置 → 安全」单独关闭。

升级前请确保能在被控电脑上操作。旧版「始终允许」授权不再生效，依赖该授权的远程快捷启动也已停用。请先在本机设置自定义验证码，再测试无人值守访问。

[连接指南](https://rikuasa318.github.io/YoriDesk/guide.html) · [常见问题](https://rikuasa318.github.io/YoriDesk/faq.html)

## 常用功能

- **设备管理**：从最近连接或收藏中选择设备，发起远程桌面、仅查看或文件传输。
- **远控会话**：查看直连或中继状态、延迟和帧率，按网络情况切换画质。
- **网页控制**：支持多屏切换、远程音频和双向剪贴板。被控电脑仍需运行客户端。
- **问题排查**：在「设置 → 关于 → 支持与诊断」导出日志。分享前请检查并遮盖敏感信息。

## 源码与构建

YoriDesk 基于 [RustDesk](https://github.com/rustdesk/rustdesk) 开发，默认使用上游公共中继服务，也可配置自定义服务器。

- [Windows 构建流程](.github/workflows/windows.yml) 拉取指定版本的上游源码，通过 [集成脚本](updater/integrate.py) 应用[补丁](patches/)并整合[设备](devices/)、[会话](session/)和[设置](settings/)模块。
- [安装程序](installer/)与[在线更新器](updater/)使用 WPF。更新器通过 Sigstore 离线验证更新清单。
- [网页控制端构建说明](web/README.md) · [官网源码](docs/) · [Pages 部署流程](.github/workflows/pages.yml)。官网图标在部署时从 [branding/](branding/) 复制到站点的 `assets/` 目录。

本项目采用 [GNU AGPL v3](LICENCE) 许可。
