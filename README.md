# 即象桌面助手 · Jixiang Desktop Assistant

[中文使用说明](README.zh-CN.md) · [Safety and privacy](SECURITY.md) · [Release notes](CHANGELOG.md) · [MIT](LICENSE)

**Voice control for one Windows window.** Pick a window, inspect its controls, then say or type the action. Jixiang uses Windows UI Automation to invoke buttons, fill fields and toggle checkboxes without moving the pointer. Basic commands and speech recognition work offline. Choose the English or Simplified Chinese edition. Both include a language switch.

选一个窗口，用中文说出要做的事。可以先看每一步，也可以预先选定几个控件，在 30 秒内说一项、做一项。每项授权只用一次。基础操作无需账号或模型。

![Choose one window, review two controls and use each permission once](docs/voice.en.svg)

## Build and try it

Use an interactive Windows 10 22H2 or Windows 11 x64 desktop with .NET Framework 4.8. No NuGet restore or administrator rights are needed. This preview distributes source. Download the source ZIP, extract it to a fresh directory and run these commands there.

```bat
.\build.cmd
.\out\Jixiang.en.exe
```

The build produces both `Jixiang.en.exe` (English) and `Jixiang.exe` (Simplified Chinese). Click **中文** or **English** in the title bar to switch. Switching keeps checklist entries, typed drafts and session settings. It clears the preview, discards the image and returns to the practice window. An external window must be selected again.

1. Leave **Practice · Today’s list** selected. Press **Preview**, then **Run 2 steps**. Reset with **Reset list**.
2. Focus the assistant and press **F8**. Say `check Photos` or `check one`. **Live checks** applies high-confidence checkbox commands in practice mode for up to 30 seconds. **Dictate** transcribes a phrase into the editor.
3. Choose a non-sensitive application under **Target window**. Select a row or type a command. Press Enter to preview. Confirm each external step separately. The selected app must expose supported controls.
4. To work by voice, Ctrl-select up to six controls, choose **Enable voice** and review the exact actions. Speak one action at a time. A matching command can act immediately. Each permission expires after use or 30 seconds. Text entry always requires manual review.

Speech uses the Windows desktop speech recognizer for the selected language. If it is missing, install a matching Windows speech pack or use typed commands. The program does not download speech models. Speech recognition needs microphone access.

**Esc** in the assistant cancels pending work. Audio capture stops when the assistant loses focus. Actions already dispatched to another application and requests already transmitted cannot be recalled.

| Task | Example | What to expect |
| --- | --- | --- |
| Invoke a button | `click Add` or `click #2` | Uses the current control list |
| Set a checkbox | `check Photos` or `uncheck 1` | Rejects an already satisfied request |
| Replace field contents | `type Draft into New task` or `type into #3 Draft` | Replaces the entire value |
| Scroll or select | `scroll down` or `select #4` | Requires the matching UI Automation pattern |
| Combine steps | `Check Photos then check Subtitles` | Up to six different controls |

Numbers count rows in the current list. For example, `click #2` refers to row two, while `click the second button` counts only buttons. Say one command at a time. The first ten positions support English number words.

## Optional screen-aware planning

Open **Model settings** for local Ollama or an OpenAI-compatible Chat Completions endpoint. Supply the full request URL, a model name and an optional key. Plain HTTP is limited to numeric loopback addresses. Choose a model that accepts image inputs if you plan to send a screenshot.

- **Ask model** opens a review of the recipient, task and supported control metadata. An image is included only after **Capture window**. Returning to the list keeps the image attached until you choose **Clear image** or the request finishes.
- The service can propose a bounded plan or return a text answer. Responses cannot directly issue clicks, shell commands or arbitrary keystrokes. No microphone audio is sent by the app.
- Your selected service may store requests and charge fees. A local endpoint can relay to a hosted model. Check its configuration.

## Development

```bat
.\build.cmd out test
```

The test runner builds an isolated fixture window, exercises real UI Automation and window capture, serves mock HTTP responses on loopback, and writes practice-only UI renders to the output folder. The speech test uses a synthesized WAV in memory and may skip on computers without matching speech components. The test suite also checks bilingual controls, consent screens and safe cancellation across language changes. No personal application is a test target.

| File | Responsibility |
| --- | --- |
| [Commands.cs](src/Commands.cs) | Grammar, control identity, operation limits and local checks |
| [Desktop.cs](src/Desktop.cs) | Process binding, window capture, accessible controls and execution |
| [Ui.cs](src/Ui.cs) | Embedded interface translations for both editions |
| [Voice.cs](src/Voice.cs) | Speech grammars and one-use voice permissions |
| [Planner.cs](src/Planner.cs) | Model payloads and response validation |
| [Shell.cs](src/Shell.cs) and [Interaction.cs](src/Interaction.cs) | WPF window, practice tasks, consent and cancellation |

### Limits

This is a Windows preview. The assistant does not control arbitrary pixels, games, a remote desktop, elevated windows or the entire operating system. Some applications have incomplete accessibility trees, change focus or return blank images. A successful invocation only confirms dispatch. Check the result in the target app. Never use real payment, credential or other sensitive screens for testing.

The workflow was inspired by [Freefall](https://github.com/walidboulanouar/freefall). This is an independent C# implementation with its own UI, permission model and tests. There is no affiliation with that project.
