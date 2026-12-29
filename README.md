# 即象桌面助手 · Jixiang Desktop Assistant

[中文使用说明](README.zh-CN.md) · [Safety and privacy](SECURITY.md) · [Release notes](CHANGELOG.md) · [MIT](LICENSE)

**Voice control for one Windows window.** Pick a window, inspect its controls, then say or type the action. Jixiang uses Windows UI Automation to invoke buttons, fill fields and toggle checkboxes without moving the pointer. Basic commands and speech recognition work offline. The interface is in Simplified Chinese.

选一个窗口，用中文说出要做的事。可以先看每一步，也可以预先选定几个控件，在 30 秒内说一项、做一项。每项授权只用一次。基础操作无需账号或模型。

![Choose one window, review two controls and use each permission once](docs/voice.svg)

## Build and try it

Use an interactive Windows 10 22H2 or Windows 11 x64 desktop with .NET Framework 4.8. No NuGet restore or administrator rights are needed. This preview distributes source. Download the source ZIP, extract it to a fresh directory and run these commands there.

```bat
.\build.cmd
.\out\Jixiang.exe
```

1. Leave **练习窗口 · 今日清单** selected. The starter command checks two tasks. Press **预览步骤** and **确认执行 2 步**. Reset with **重置清单**.
2. In the focused assistant, press **F8** to speak. Say `勾选整理照片` with a Chinese speech recognizer or `check 1` with an English recognizer. In practice mode, **连说即勾选** enables high-confidence checkbox changes for up to 30 seconds. **自由听写** transcribes into the editor.
3. Choose a non-sensitive application from **目标窗口**. Select a row or type a command. Press Enter to preview. Confirm each external step separately. The selected app must expose supported controls.
4. To work by voice, Ctrl-select up to six controls, choose **语音执行所选项** and review the exact actions. Speak one action at a time. A matching command can act immediately. Each permission expires after use or 30 seconds. Text entry always requires manual review.

**Esc** in the assistant cancels pending work. Audio capture stops when the assistant loses focus. Actions already dispatched to another application and requests already transmitted cannot be recalled.

| Task | Example | What to expect |
| --- | --- | --- |
| Invoke a button | `点击 添加` or `click #2` | Uses the current control list |
| Set a checkbox | `勾选 整理照片` or `uncheck 1` | Rejects an already satisfied request |
| Replace field contents | `在新待办输入 整理书架` or `type Draft into #3` | Replaces the entire value |
| Scroll or select | `向下滚动` or `select #4` | Requires the matching UI Automation pattern |
| Combine steps | `勾选 整理照片，然后勾选 校对字幕` | Up to six different controls |

## Optional screen-aware planning

Open **模型设置** for local Ollama or an OpenAI-compatible Chat Completions endpoint. Supply the full request URL, a model name and an optional key. Plain HTTP is limited to numeric loopback addresses. Choose a model that accepts image inputs if you plan to send a screenshot.

- **交给模型** opens a review of the recipient, task and supported control metadata. An image is included only after **截取此窗口**. Returning to the list keeps the image attached until you choose **清除截图** or the request finishes.
- The service can propose a bounded plan or return a text answer. Responses cannot directly issue clicks, shell commands or arbitrary keystrokes. No microphone audio is sent by the app.
- Your selected service may store requests and charge fees. A local endpoint can relay to a hosted model. Check its configuration.

## Development

```bat
.\build.cmd out test
```

The test runner builds an isolated fixture window, exercises real UI Automation and window capture, serves mock HTTP responses on loopback, and writes practice-only UI renders to the output folder. The speech test uses a synthesized WAV in memory and may skip on computers without Chinese speech components. No personal application is a test target.

| File | Responsibility |
| --- | --- |
| [Commands.cs](src/Commands.cs) | Grammar, control identity, operation limits and local checks |
| [Desktop.cs](src/Desktop.cs) | Process binding, window capture, accessible controls and execution |
| [Voice.cs](src/Voice.cs) | Speech grammars and one-use voice permissions |
| [Planner.cs](src/Planner.cs) | Model payloads and response validation |
| [Shell.cs](src/Shell.cs) and [Interaction.cs](src/Interaction.cs) | WPF window, practice tasks, consent and cancellation |

### Limits

This is a Windows preview. The assistant does not control arbitrary pixels, games, a remote desktop, elevated windows or the entire operating system. Some applications have incomplete accessibility trees, change focus or return blank images. A successful invocation only confirms dispatch. Check the result in the target app. Never use real payment, credential or other sensitive screens for testing.

The workflow was inspired by [Freefall](https://github.com/walidboulanouar/freefall). This is an independent C# implementation with its own UI, permission model and tests. There is no affiliation with that project.
