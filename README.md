# Jixiang AI Desktop Assistant · Offline Windows voice control, dictation and screenshot Q&A

[中文使用说明](README.zh-CN.md) · [Safety and privacy](SECURITY.md) · [Release notes](CHANGELOG.md) · [Community License 1.0](LICENSE)

[Download v1.0.0-rc.5 portable builds and the Page Guide extension](https://github.com/382985393-source/jixiang-desktop-assistant/releases/tag/v1.0.0-rc.5)

**Windows x64 · 1.0.0-rc.5 release candidate**　Build from source or open `Jixiang AI Desktop Assistant.exe` in the extracted English portable folder. Check the version in the title bar. First launch uses no network, download or microphone.

## Can I control Windows apps and dictate offline?

Jixiang AI Desktop Assistant supports offline voice control and dictation in English and Chinese. Install the relevant recognition components, select a window and check which control and action the app recognizes.

![Choose one window, review two controls and use each permission once](docs/voice.en.svg)

### When does a spoken command run?

In Jixiang AI Desktop Assistant, push-to-talk and optional offline models produce previews only. Live voice authorization still requires Windows speech recognition. First launch does not activate the microphone or download a model.

### What does the vision model receive when I ask about an app?

Configure a local or hosted vision model, then capture the selected window manually. Review the screenshot and destination before sending. Suggested actions require your confirmation before they run.

### Can I find a button in a Windows app without using the microphone?

In Jixiang AI Desktop Assistant, open Speech & devices → Shortcut and choose Numbers mode. Assign a shortcut, switch to the target window and press it to label recognized controls. This mode leaves the microphone off. If controls are missing, select the window again and refresh.

### How can I check dictated text before using it in another app?

Choose free dictation in Jixiang AI Desktop Assistant, then open the draft to review the text. To try the recognizer without recording your voice, use Run sample under Speech & devices. Select the microphone test only when you want to record.

### Returning to an earlier version

[Earlier portable ZIP · v0.3.0](https://github.com/382985393-source/jixiang-desktop-assistant/releases/tag/v0.3.0) runs the previous portable edition. Compare `Get-FileHash .\JixiangDesktopAssistant-0.3.0-Windows-x64.zip` with the release SHA-256 `b8fbdcbf8bbbeb08376583b75036feb56bfdc12a836a3f5add48e5861ce490e7`. Keep versions in separate folders and open the earlier folder to roll back.

## License and attribution

**v1.0.0-rc.5 · Source available** · [Community License 1.0](LICENSE) · [Attribution and prior MIT notice](NOTICE.md)

Personal use, learning, modification, internal business use and free sharing are free of charge. Paid resale, rebranding for sale, bundling with a paid product and paid SaaS require a separate written commercial license. Optional official services may cost extra. Use this repository’s Issues to request a private contact channel. Do not post sensitive information.

See the bottom of Model settings and the page guide footer for attribution. Modified versions must retain the original name, visible copyright credit, license and notices, describe changes and be labeled unofficial. Do not impersonate the project or misuse its name or logo. Prior MIT grants and third-party terms remain unchanged.

## Build 1.0.0-rc.5 from source

Use an interactive Windows 10 22H2 or Windows 11 x64 desktop with .NET Framework 4.8. No NuGet restore or administrator rights are needed. To build from source, download the source ZIP, extract it to a fresh directory and run these commands there.

```bat
.\build.cmd
.\out\JixiangAIDesktopAssistant.en.exe
```

The build produces both `JixiangAIDesktopAssistant.en.exe` (English) and `JixiangAIDesktopAssistant.exe` (Simplified Chinese). Click **中文** or **English** in the title bar to switch. Switching keeps checklist entries, typed drafts and session settings. It clears the preview, discards the image and returns to the practice window. An external window must be selected again.

## Try the candidate

1. **Check speech.** Select a language and engine under **Speech & devices**. **Run sample** uses local synthesis. **Test mic · 5 s** opens the microphone. Stop and clear, change focus or close the dialog to discard the trial. If the check fails, type or check the [optional files](docs/Offline.md). A successful decode can still contain errors.
2. **Guide in place.** Under **Speech & devices → Shortcut**, opt into Ctrl + Alt + J, K or L. Apply and return to the target. Numbers mode uses no microphone. In spoken guidance ask “Where is Filter?” Press again to finish or switch windows to cancel. Audio stays local and stops after 10 seconds. Review duplicate numbers yourself. F8 remains available inside the assistant on conflict.
3. **Review dictation.** Both local and model dictation go to **Draft**. Choose **Mini bar → Draft only** for a separate local session. Start recording explicitly or type. No window inspection or model call is required. **Previous** swaps the two most recent drafts in memory. Review numbers, names and negation. Select an individual change to undo it, or restore the original. Both drafts clear on exit. **Use as command** moves text into the command editor for a separate preview.
4. **Try a guarded write.** Enter a short test draft and choose **Use current draft** as the shortcut mode. Focus a labelled, blank, standard single-line Windows Edit field. Press your shortcut and check the app, field and entire text. Ctrl + Alt + Enter confirms one write of up to 120 ordinary characters. Nothing is submitted automatically. If review is required, inspect the field before continuing. If unsupported, use **Copy only** and proceed manually. Whole-field replacement still uses the original preview path.
5. **Correct a choice.** Within 30 seconds of seeing duplicate candidates, say “wait, the second one” or “use the second one” and preview again. Only the first four choices in the current set can be corrected this way. Refresh after a window change. Under **Glossary**, add `Mayple=Maple` for dictation only. Commands and service destinations stay unchanged.
6. **Reuse verified steps.** Check two items in practice mode. Under **Routines**, choose 2–4 consecutive verified actions from the dropdown, name the routine and add it. **Dry run** only reads. Satisfied steps are skipped. A missing, ambiguous or reordered target blocks the whole routine. Apply to keep changes.

7. **Follow a guide.** Reset the practice list, choose **Guide me** and **Show steps**. Check Photos yourself, then choose **Check step**. Repeat for Subtitles. Only toggles, selections, expand and collapse have verifiable states. **I'll do it** drops permissions and keeps instructions. **Stop** clears the session. Filter by label, section or exact number such as `#1`. A correction like “wait, the first one” uses the visible choices and keeps the original number. Editing the command clears pending choices. Dictation stays local while guiding.
8. **Personalize.** In Routines select a verified sequence, check **Pin to mini bar**, enter a phrase such as `morning plan` with English recognition, then choose **Update routine** and **Apply**. The pin opens guidance. A personal phrase requests a preview. Numbers, command words, some homophones and duplicates are rejected. Change the recognition language to disable a phrase in the other language. After a failed dry run pick a replacement, name the copy and recheck. The original stays available. A copy needs a new verified sequence to pin it.
9. **Optional browser pilot.** See the [Page guide instructions](docs/Pilot.md). The desktop app has no extension dependency.

See [compatibility and test coverage](docs/Checks.md). In-place modes are experimental. If a window is unsupported, select it manually and use the control list or snapshot guide.

## First run

1. Leave **Practice · Today’s list** selected. Press **Preview**, then **Run 2 steps**. Reset with **Reset list**.
2. Focus the assistant and press **F8**. Say `check Photos` or `check one`. **Live checks** applies high-confidence checkbox commands in practice mode for up to 30 seconds. **Dictate** saves a phrase to **Draft**.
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

- **Guide me**. Reset the list, turn on the guide, enter `Where is Photos?` and choose **Show steps**. The checklist stays unchanged. For numbered highlights, capture the selected window before entering the guide. Choose a number for duplicate labels. Refresh after the window moves or changes. Exiting clears the guide image and requires a fresh preview.
- **Routines**. Exit the guide and preview `Check Photos then check Subtitles`. Open Routines, name it Morning, choose **Add** and apply. Enter `routine Morning` to preview again. Keep up to 20 named routines of 2–4 toggles, selections or expansions. Choose the window each time. The assistant matches controls again, skips satisfied states and stops for missing, reordered or ambiguous targets. Typing, clicks, scrolling and approvals cannot be saved in routines.
- **Review**. The assistant reads back supported checkbox, selection and expansion states. Typing, ordinary clicks and scrolling require a visual check. If more steps remain, choose **Reviewed · Preview remaining steps** and confirm separately. Refreshing never retries an action. A verified control state cannot prove that a transaction completed.
- **History**. Review the last 24 actions for this target, including control number, operation, outcome, observable state and elapsed time. After a verified single toggle or expansion, **Undo preview** checks the target again before offering a reverse action. Confirm separately. Changing windows clears history.
- **Mini bar**. Check the target and status, stop or expand to review. F8 works while the assistant has focus.
- Under **Speech & devices**, enable hold-to-talk for F8 and release to preview. Repeat negative or incomplete commands.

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

**Ask model** shows the recipient, task and control metadata before sending. **Capture window** attaches an image. Returning to the list keeps the image attached until you choose **Clear image** or a standard request finishes. Guide mode disables new captures and model requests. You can still inspect an earlier image until it clears. A reply can produce a preview or a text answer. External steps require confirmation.

**F8** uses local recognition. With a transcription profile assigned, **AI dictation** records up to 15 seconds in memory. Finish recording to review the duration and recipient. Sending requires a separate confirmation. Esc or focus loss during recording discards the clip. Transcription only updates the session draft. A service can retain data or charge fees, including through a local relay.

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
