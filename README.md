# ReachDesk · Reach 远程

Reach 远程是一款 Windows x64 远程桌面客户端。你可以在另一台电脑上操作鼠标键盘、听远端声音，也可以传文件。临时协助由对方确认，自己的电脑可以配对后重复连接。

[下载 Windows 安装包](https://github.com/RIKUASA318/ReachDesk/releases/latest/download/ReachDesk.exe) · [官网](https://reach-remote.dicedclef4.chatgpt.site/) · [网页控制（公测）](https://reach-remote.dicedclef4.chatgpt.site/web-demo/) · [更新日志](https://reach-remote.dicedclef4.chatgpt.site/releases.html)

## 第一次连接

1. 两台电脑安装并打开 Reach，在「开始协助」找到被控电脑的设备码。
2. 在控制电脑输入对方的设备码，点击「连接」。如果公共服务要求登录，从顶部账户入口登录后重试。
3. 被控端核对请求并点「允许本次连接」。为自己的电脑设置无人值守时，可勾选「以后始终允许这台电脑」，按提示核对指纹并完成配对。

[连接指南](https://reach-remote.dicedclef4.chatgpt.site/guide.html) · [常见问题](https://reach-remote.dicedclef4.chatgpt.site/faq.html)

## 源码与许可

Reach 基于 RustDesk，默认使用上游公共连接服务。Windows 构建流程固定上游源码版本，应用本仓库的改动并生成安装包。

[Windows 构建流程](.github/workflows/windows.yml) · [RustDesk](https://github.com/rustdesk/rustdesk) · [GNU AGPL v3](LICENCE)
