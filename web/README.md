# YoriDesk 网页控制端

免登录浏览器远程桌面客户端，自动随官网部署至 [https://rikuasa318.github.io/YoriDesk/web-demo/](https://rikuasa318.github.io/YoriDesk/web-demo/)。

## 主要功能

- 打开页面即可直接输入设备码发起连接（支持临时密码 / 被控端手动确认），无需账号登录。
- 支持公共中继线路与自定义 WSS 网关一键切换，本地记住最近连接设备。
- 完整远程会话工具栏：多屏切换、画质/帧率预设、自适应/1:1 缩放、远程音频、常用组合键、双向剪贴板、实时会话聊天、画面截屏与全屏模式。
- 界面支持简体中文 / 日本語 / English 三语切换。

## 本地构建

```bash
bash web/build.sh --public-demo
```

需要 Git、Node.js 22+ 与 npm。核心传输与解码复用 [Ferry](https://github.com/notryanfraser/ferry/tree/9aebdd25a1ce13be576b23e9e1095c2aad802ecb/core)，并通过 [`approval.patch`](approval.patch) 支持被控端人工确认连接。
