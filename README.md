# 即象桌面助手 · Jixiang Desktop Assistant

[Earlier Windows x64 portable ZIP · v0.3.0](https://github.com/382985393-source/jixiang-desktop-assistant/releases/tag/v0.3.0)

**v0.7.0 source preview**　Build both editions below for verified control states, guided steps, offline speech options and reusable routines. The portable download above runs v0.3.0.

[中文使用说明](README.zh-CN.md) · [Safety and privacy](SECURITY.md) · [Release notes](CHANGELOG.md) · [MIT](LICENSE)

**Voice control for one Windows window.** Pick a window, inspect its controls, then say or type the action. Jixiang uses Windows UI Automation to invoke buttons, fill fields and toggle checkboxes without moving the pointer. Basic commands and speech recognition work offline. Choose the English or Simplified Chinese edition. Both include a language switch.

选一个窗口，用中文说出要做的事。可以先看每一步，也可以预先选定几个控件，在 30 秒内说一项、做一项。每项授权只用一次。基础操作无需账号或模型。

![Choose one window, review two controls and use each permission once](docs/voice.en.svg)

## Build v0.7.0 from source

Use an interactive Windows 10 22H2 or Windows 11 x64 desktop with .NET Framework 4.8. No NuGet restore or administrator rights are needed. To build from source, download the source ZIP, extract it to a fresh directory and run these commands there.

```bat
.\build.cmd
.\out\Jixiang.en.exe
```

The build produces both `Jixiang.en.exe` (English) and `Jixiang.exe` (Simplified Chinese). Click **中文** or **English** in the title bar to switch. Switching keeps checklist entries, typed drafts and session settings. It clears the preview, discards the image and returns to the practice window. An external window must be selected again.

## First run

1. Leave **Practice · Today’s list** selected. Press **Preview**, then **Run 2 steps**. Reset with **Reset list**.
2. Focus the assistant and press **F8**. Say `check Photos` or `check one`. **Live checks** applies high-confidence checkbox commands in practice mode for up to 30 seconds. **Dictate** transcribes a phrase into the editor.
3. Choose a non-sensitive application under **Target window**. Select a row or type a command. Press Enter to preview. Confirm each external step separately. The selected app must expose supported controls.
4. To work by voice, Ctrl-select up to six controls, choose **Enable voice** and review the exact actions. Speak one action at a time. A matching command can act immediately. Each permission expires after use or 30 seconds. Text entry always requires manual review.

Windows recognition is the default. If unavailable, type commands, install the matching desktop speech pack or select [an optional SenseVoice or Whisper pack](docs/Offline.md). Live permissions always require Windows recognition. Hold mode and local neural engines only preview commands. The program does not download speech models. Speech recognition needs microphone access.

**Esc** in the assistant cancels pending work. Audio capture stops when the assistant loses focus. Actions already dispatched to another application and requests already transmitted cannot be recalled.

| Task | Example | What to expect |
| --- | --- | --- |
| Invoke a button | `click Add` or `click #2` | Uses the current control list |
| Set a checkbox | `check Photos` or `uncheck 1` | Rejects an already satisfied request |
| Replace field contents | `type Draft into New task` or `type into #3 Draft` | Replaces the entire value |
| Scroll or select | `scroll down` or `select #4` | Requires the matching UI Automation pattern |
| Combine steps | `Check Photos then check Subtitles` | Up to six different controls |

Numbers count rows in the current list. For example, `click #2` refers to row two, while `click the second button` counts only buttons. Say one command at a time. The first ten positions support English number words.

## One-minute exercise

- **Guide me**. Reset the list, turn on the guide, enter `Where is Photos?` and choose **Show steps**. The checklist stays unchanged. For a selected window, capture it manually to see numbered highlights. Choose a number for duplicate labels. Refresh after the window moves or changes. Exiting clears the guide image and requires a fresh preview.
- **Routines**. Exit the guide and preview `Check Photos then check Subtitles`. Open Routines, name it Morning, choose **Add** and apply. Enter `routine Morning` to preview again. Keep up to 20 named routines of 2–4 toggles, selections or expansions. Choose the window each time. The assistant matches controls again, skips satisfied states and stops for missing, reordered or ambiguous targets. Typing, clicks, scrolling and approvals cannot be saved in routines.
- **Review**. The assistant reads back supported checkbox, selection and expansion states. Typing, ordinary clicks and scrolling require a visual check. If more steps remain, choose **Reviewed · Preview remaining steps** and confirm separately. Refreshing never retries an action. A verified control state cannot prove that a transaction completed.
- **History**. Review the last 24 actions for this target, including control number, operation, outcome, observable state and elapsed time. After a verified single toggle or expansion, **Undo preview** checks the target again before offering a reverse action. Confirm separately. Changing windows clears history.
- **Mini bar**. Check the target and status, stop or expand to review. Keyboard shortcuts work while the assistant has focus.
- **Speech & devices**. Set a separate recognition language, hold F8 and release to preview, or exclude apps by process name. Use one glossary pair per line, such as `JayShang=Jixiang`. Only dictation applies replacements. **Restore transcript** recovers the unedited text. After a correction or negation, repeat the command. Press Esc to stop and edit mistakes before previewing.

## Model settings

Choose **Model settings** to connect a local model or your own service. Basic commands work without a model.

1. Name a profile and select its protocol. You can keep up to 32 profiles. Enter a service URL and, if required, a key. A change of URL or protocol clears the key.
2. Type the model ID or choose **Fetch models**. **Test connection** also requests the displayed catalog with the configured key. Both commands send no task, image or audio. A successful check confirms catalog access only. Choose **Plan**, **Vision** or **Speech** to try a separate sample with the selected profile. Inspect the fictional controls, generated circles or synthesized phrase and recipient before approving each real request. The service may charge you. No desktop data or microphone audio is used in these probes. Reported capabilities, sample outcomes and elapsed times are separate. Changing the configuration invalidates results. A service can support generation without a catalog. You can still enter the ID manually.
3. Assign profiles under **Planning**, **Vision** and **Dictation**. For example, use a local model for text, an image-capable model for screenshots and Windows speech for dictation. A missing assignment stops that request.
4. Choose **Apply**. Settings stay in memory by default. To reuse them, select **Encrypt all settings, routines and keys here** before applying. Both editions in the same folder can open saved profiles under the same Windows account. Uncheck and apply to clear the saved set. See [storage and privacy](SECURITY.md).

| Protocol | Use | Address |
| --- | --- | --- |
| Ollama | Local planning or vision | Numeric loopback, e.g. `http://127.0.0.1:11434` |
| Chat Completions | Planning or vision | Compatible local service or HTTPS |
| Responses | Planning or vision | Service root, versioned base or request URL |
| Claude Messages | Planning or vision | Service root, versioned base or request URL |
| Gemini | Planning or vision with generateContent | Use the short model ID without `models/` |
| Audio transcriptions | Dictation only | Multipart WAV in, JSON text out |

Use HTTPS outside numeric loopback (`127.0.0.1` or `[::1]`). Omit credentials, query strings and fragments from URLs. For a custom base path, include its version or a trailing slash. Verify the final destination at every prompt. Catalog retrieval stops after six pages or 1,500 IDs. Actual model capabilities and access vary.

**Ask model** shows the recipient, task and control metadata before sending. **Capture window** attaches an image. Returning to the list keeps the image attached until you choose **Clear image** or a standard request finishes. In guide mode the image remains until you clear it, exit or refresh. A reply can produce a preview or a text answer. External steps require confirmation.

**F8** uses local recognition. With a transcription profile assigned, **AI dictation** records up to 15 seconds in memory. Finish recording to review the duration and recipient. Sending requires a separate confirmation. Esc or focus loss during recording discards the clip. Transcription only fills the editor. Review the text before previewing a plan. A service can retain data or charge fees, including through a local relay.

### Extending the protocols

A compatible service needs no code changes. To support another wire format, append an enum member without renumbering existing profiles. Add URL handling, authentication and catalog parsing in [Services.cs](src/Services.cs). Implement request and response mapping in [Planner.cs](src/Planner.cs) or [Dictation.cs](src/Dictation.cs). Update role validation, both languages and [loopback tests](tests/Models.cs). Keep confirmation, cancellation and local plan validation in place. Rebuild both editions.

## Development

```bat
.\build.cmd out test
```

The test runner builds an isolated fixture window, exercises real UI Automation and window capture, serves mock HTTP responses on loopback, and writes practice and sample profile renders to the output folder. The speech test uses a synthesized WAV in memory and may skip on computers without matching speech components. The test suite also checks bilingual controls, consent screens and safe cancellation across language changes. No personal application is a test target.

| File | Responsibility |
| --- | --- |
| [Commands.cs](src/Commands.cs) | Grammar, control identity, operation limits and local checks |
| [Desktop.cs](src/Desktop.cs) | Process binding, window capture, accessible controls and execution |
| [Ui.cs](src/Ui.cs) | Embedded interface translations for both editions |
| [Voice.cs](src/Voice.cs) | Speech grammars and one-use voice permissions |
| [ModelWindow.cs](src/ModelWindow.cs) and [Profiles.cs](src/Profiles.cs) | Profile editor, model assignments and optional Windows encryption |
| [Services.cs](src/Services.cs) and [Dictation.cs](src/Dictation.cs) | Transport, catalog lookup and opt-in audio transcription |
| [Planner.cs](src/Planner.cs) | Model payloads and response validation |
| [Shell.cs](src/Shell.cs) and [Interaction.cs](src/Interaction.cs) | WPF window, practice tasks, consent and cancellation |

See the [bilingual compatibility table and issue template](docs/Checks.md).

### Limits

This is a Windows preview. The assistant does not control arbitrary pixels, games, a remote desktop, elevated windows or the entire operating system. Some applications have incomplete accessibility trees, change focus or return blank images. A successful invocation only confirms dispatch. Check the result in the target app. Never use real payment, credential or other sensitive screens for testing.

The workflow was inspired by [Freefall](https://github.com/walidboulanouar/freefall). This is an independent C# implementation with its own UI, permission model and tests. There is no affiliation with that project.
