# Reach Remote · Reach 远程

适用于 Windows x64 的远程桌面客户端，基于 RustDesk 1.5.4。控制方输入另一台电脑的设备码，被控方按会话决定是否允许访问。

## 两台电脑试用

1. 两边安装同一版本的 [ReachRemote-Setup.exe](https://github.com/RIKUASA318/ReachDesktop/releases/latest/download/ReachRemote-Setup.exe)，在开始菜单打开 ReachRemote。首次测试时，让两台电脑保持联网，并在被控端登录桌面。
2. 两边打开「开始协助」。在被控端的「本机设备码」卡片点「复制设备码」，等状态就绪后，在控制端的「连接伙伴设备」输入该设备码并发起连接。
3. 第一次在被控端点「拒绝」，确认控制端无法查看桌面。再次请求时核对来访设备信息，然后点「允许本次连接」。
4. 在远端打开记事本、输入文字、拖动窗口，再播放带声音的视频。需要时在会话工具栏启用音频，并检查被控端允许传输声音。
5. 从被控端断开，然后重新发起连接，确认再次出现授权请求。

当前版本沿用上游默认连接服务。设备码注册、跨网连接和实际延迟取决于网络和服务可用性。

## 源码与构建

Windows 构建工作流固定了 RustDesk 源码提交，并应用仓库里的 reach.patch。底层客户端与改动按 GNU AGPL v3 许可分发。完整的构建步骤、工具版本和上游提交见 [.github/workflows/windows.yml](.github/workflows/windows.yml)。上游项目见 [RustDesk](https://github.com/rustdesk/rustdesk)。

## 在线更新

在 Windows 客户端打开侧栏「设置 → 关于 → 检查更新」。从 1.5.10 及更早的 MSI 版本迁移时，请先手动运行一次新版 EXE 覆盖安装。之后可直接在线更新。客户端比较 Reach 构建号，从 GitHub 正式发布渠道下载安装包，验证 Sigstore 签名、发布工作流身份、构建号、大小和 SHA-256。用户确认后，客户端再次检查远程会话状态，并运行已验证的 EXE 就地升级。安装程序保留系统的权限确认界面。

维护者在预览版通过 Windows 安装验证并包含 reach-update.txt 和 reach-update.sigstore.json 后，才将该版设为正式版和 Latest。只有这一操作会向用户推送更新。回滚需要发布更高构建号的修复版。签名由 GitHub Actions 使用短期身份完成，仓库中无需保存签名私钥。

更新签名验证使用 [Sigstore Cosign 2.5.3](https://github.com/sigstore/cosign/tree/v2.5.3)，安装目录中的 reach-verifier.exe 为该项目发布的 Windows x64 二进制。其 Apache License 2.0 见 [updater/cosign-LICENSE.txt](updater/cosign-LICENSE.txt)。
