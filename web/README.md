# ReachDesk 网页控制测试

在 Debian 桌面浏览器输入一次性测试机的设备码。Windows 被控端显示来访名称 `ReachDesk Web`，由本机用户选择拒绝或允许本次连接。页面使用 ReachDesk 自己的界面，连接、显示、键鼠输入和断开都在同一来源完成。

## 复现

测试分支 `test/reachdesk-browser` 的 CI 会构建页面，并在一次性 Windows 虚拟机上安装已校验 SHA-256 的 ReachDesk 1.6.4。WSL 2 Debian 虚拟机运行 Chromium、测试页面，以及一套临时的 hbbs/hbbr。Windows 被控端注册到这套独立服务。测试网页只绑定控制端回环地址，连接网关只转发到这两个固定的测试服务。任务结束时虚拟机关闭。

测试用浏览器发起两次请求。第一次在 Windows 拒绝，断言页面没有远程画布。第二次在 Windows 允许，断言浏览器解码并显示 Windows 测试窗口的颜色，在浏览器里点击、键入随机文本，再由 Windows 窗口实际收到的事件核对。成功运行附有浏览器端的 `approved-web-session` 截图。

## 源码

页面在 `control.js`，构建命令为 `bash web/build.sh`（需要 Git、Node.js 22+ 和 npm）。签名验证、加密、协议、视频解码、输入映射复用 [Ferry 的协议核心](https://github.com/notryanfraser/ferry/tree/9aebdd25a1ce13be576b23e9e1095c2aad802ecb/core)。`approval.patch` 让浏览器用空密码字段请求对端人工批准。是否允许连接由被控端决定。

测试用的同源网关和回环 HTTP 服务在 `lab/`。对外部署需要另行配置 HTTPS/WSS、服务的固定公钥和网络访问范围。

公共线路演示使用 `bash web/build.sh --public-demo` 单独构建。该入口通过 RustDesk 的第三方登录接口获取 GitHub 授权，登录后才可请求测试设备。账号令牌仅驻留内存。独立服务与现有桌面客户端使用各自原有的配置。
