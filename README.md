# Clawd Desktop AI

Windows 版 [Clawd on Desk 1.8.0](https://github.com/rullerzhou-afk/clawd-on-desk/tree/v1.8.0) 的本地定制源码，基于 rullerzhou-afk 及贡献者的项目。上游及其修改遵循 AGPL-3.0-only，见 LICENSE。2026-12-29 整理。

## 功能

- Ctrl + Shift + Win + Z 打开 Clawd 的 Qwen 3.5 Fast 对话。使用本机 Ollama 的 qwen35-fast:latest 和 32768 上下文。关闭窗口会结束当前会话。
- Ctrl + Alt + X 或桌宠右键菜单打开模型助手。检查 Clawd 和浮点的模型配置，测试本地流式对话。修复时可启动 Ollama，恢复匹配的本地标签或重建浮点配置。替换已有配置前会询问并备份。无需安装浮点即可单独使用 Clawd。
- 右键菜单还可打开离线打字和长按复制。复制功能会更新系统剪贴板，打字前请确认目标窗口。
- 窗口助手提供聊天、离线打字置顶和重叠检测。尊重手动最小化，不保证覆盖安全桌面、独占全屏或所有管理员窗口。

## 在 Windows x64 上还原

需要 Node.js 22.12+、Windows PowerShell、.NET Framework 4.8 和上游 1.8.0 Windows 安装版。这里保留 7 个新增或修改的 Electron 源文件和配套工具，其他文件从原版读取。请使用未修改的原始 app.asar。脚本核对原件 SHA-256，只写入 build 子目录。

~~~powershell
node .\repack.cjs "D:\backup\app.asar"
.\build.ps1
~~~

将示例路径换成原件路径。退出桌宠及助手，先备份原文件，再将 build/app.asar 放到 Clawd on Desk 的 resources 目录，保留原版 app.asar.unpacked。升级后请重新核对版本。其他构建产物相对于 %LOCALAPPDATA%\Programs 安放如下。

| 文件 | 子目录 |
| --- | --- |
| ClawdTyping.exe | ClawdTyping |
| DragCopy.exe、Demo.exe | ClawdTyping\DragCopy |
| PetModelCare.exe | PetModelCare |
| ClawdWindowGuard.exe | ClawdChatHotkey |

启动桌宠、ClawdWindowGuard.exe 和 PetModelCare.exe（可加 --tray）。如需登录自启，将后两个程序的快捷方式放入当前用户启动目录。启动 Ollama，使用 ollama list 确认有上述自定义模型标签。恢复标签 petcare-qwen35-fast:latest 仅适用于源码中记录的原始模型摘要，无法恢复已丢失的权重。

## 源码与验证

main.js、menu.js、pet-window-runtime.js 及 qwen 系列文件对应上游 src 目录。build.ps1 列出各 C# 工具的编译输入。已在本机验证 5 个工具编译成功，并逐项核对重建包中 1429 个内嵌文件的内容。仓库不含聊天记录、用户配置、模型权重、安装包或编译产物。
