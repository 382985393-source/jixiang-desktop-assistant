# 0.2.0 · English and Simplified Chinese · 2026-12-29

- Build both Windows editions from one source tree. Switch languages from the title bar.
- The interface, practice tasks, errors, microphone status and request permissions follow the selected language. User content and external control names remain unchanged.
- Switching clears the target, action plan and image. The checklist, drafts and session model settings carry over.
- English commands support number words and typed ordinal references such as `click the second button`. Speech requires a matching Windows desktop recognizer.
- This public preview ships source only. Build with `build.cmd` to produce both executables.

## 即象桌面助手 0.2.0 · 中英文双版本

- 同一份源码同时构建中文和英文程序，标题栏可切换语言。
- 界面、练习任务、错误、收音状态和发送授权同步切换，用户内容及外部控件名称保持原样。
- 切换时清除目标窗口、操作计划和截图，保留清单、草稿和本次模型设置。
- 新增英文数字和序数指令，支持区分行号与第几个按钮。语音需要对应的 Windows 桌面识别器。
- 公开预览版提供源码，运行 `build.cmd` 可同时构建两个语言版本。

# 0.1.0 · Windows preview · 2026-12-29

- Choose one window, review accessible controls or capture a single window image on demand.
- Use local Chinese or English commands with Windows speech recognition, text input and a built-in practice checklist.
- Confirm external steps individually or pre-approve up to six one-use spoken actions for 30 seconds.
- Optionally ask a local Ollama or compatible Chat Completions service for a plan or a visual answer.

Source preview for Windows x64. The UI is in Simplified Chinese. Real application coverage depends on UI Automation support. A microphone and a live model are not required for the included automated tests.

## 即象桌面助手 0.1.0 · Windows 预览版

- 选定窗口，查看控件，按需截取当前窗口。
- 本机中文、英文指令和语音识别，内置可操作的练习清单。
- 真实窗口逐步确认，或预先授权最多 6 项语音动作，30 秒内每项限一次。
- 可选本地模型或兼容服务，按次核对发送内容，支持生成计划和看图问答。

首发公开源码。界面为简体中文，应用兼容性取决于目标窗口的辅助功能接口。自动测试使用合成语音和模拟模型服务。
