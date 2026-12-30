## v1.0.0-rc.5 · 2026-12-30 · 即象AI桌面助手 / Jixiang AI Desktop Assistant

- 双语窗口、桌面入口、程序文件、网页指引和下载包统一使用「即象AI桌面助手」及英文全名。
- 基础语音控制可以离线使用。看图答疑需要配置视觉模型，发送截图前须确认。此次更名没有新增联网、录音或操作权限。
- 从公开版 rc.3 升级还包括同名控件筛选、语音停止与撤权、位置复核、手动接管和指引期间的本机听写修复。
- 继续使用社区许可 1.0。原仓库、版权署名、历史 MIT 授权和第三方条款保留。

- The Windows apps, shortcuts, page guide and downloads now use Jixiang AI Desktop Assistant and its Chinese name.
- Basic voice control works offline. Screenshot questions need a configured vision model and confirmation before sending. The rename adds no permissions or network activity.
- Upgrading from public rc.3 also includes fixes for duplicate names, spoken stops, stale permissions, position checks, manual takeover and local dictation in guides.
- Community License 1.0 remains in effect. The repository, attribution, prior MIT grants and third-party terms are unchanged.

## v1.0.0-rc.4 · 2026-12-29 · 操作核对与语音修复 / Control and speech fixes

- 筛选同名控件后，口头改选仅使用可见候选。编辑指令清除旧候选。桌面和网页指引都支持按完整编号筛选。
- 控件读取不全、编号改变或位置变化时阻止旧动作。识别到带标点的停止指令会撤销授权。标签选中及面板展开后的正常尺寸变化可核对。
- 「我来做」允许手动勾选练习清单。指引期间只在本机听写。网页指引区分每次打开的连接。
- 中英文程序、程序集和扩展版本同步。继续使用社区许可 1.0，保留旧版 MIT 声明和第三方条款。

- Spoken corrections use only visible matches. Editing the command clears previous choices. The desktop and page guides support exact number filters.
- Incomplete reads, renumbering and movement invalidate old actions. Recognized stop commands revoke permission even with punctuation. Verification handles normal tab and group size changes.
- Manual takeover restores practice checkboxes. Guide mode uses local dictation. Each page guide opens its own connection.
- Both editions, the assembly and the extension now match. Community License 1.0 continues to apply. Earlier MIT grants and third-party terms remain intact.

## v1.0.0-rc.3 · 2026-12-29 · 许可与署名 / License and attribution

- 即象桌面助手采用社区许可 1.0，源码可见。原项目署名见「模型设置」底部和网页指引页脚。
- 个人及企业内部使用、学习、修改和免费分享均免费。收费转售、收费捆绑、换皮销售及付费 SaaS 需另行书面商业授权。可选官方增值服务可收费。
- 修改版保留署名和许可，须标注非官方。旧版 v1.0.0-rc.2 和更早版本仍按 MIT 授权，第三方条款不变。仅更新许可、署名及配套发布文件。
- 本版提供候选版源码，需运行 build.cmd 自行构建。

- Jixiang Desktop Assistant adopts the source-available Community License 1.0. See the bottom of Model settings and the page guide footer for attribution.
- Personal use, internal business use, study, modification and free sharing are free. Paid resale, paid bundles, rebranding for sale and paid SaaS require a separate written commercial license. Optional official services may cost extra.
- Keep notices and credit, and mark modified versions unofficial. Releases through v1.0.0-rc.2 retain MIT terms. Third-party terms are unchanged. Only licensing, attribution and related release files changed.
- Source candidate only. Run build.cmd to build both Windows launchers.

# 1.0.0-rc.2 · Jixiang Desktop Assistant · 2026-12-29

Windows x64 **source prerelease**. Extract the source ZIP, run `build.cmd` with .NET Framework 4.8 and open `out\Jixiang.en.exe` or `out\Jixiang.exe`. The older v0.3.0 portable ZIP is a separate download. No new executable or speech model is attached.

- **Draft only** works independently of a target and configured models. Review the original, undo individual edits and switch between two session drafts. A guarded write still needs a labelled blank native field and a separate confirmation.
- **Guide me** can check the step you performed. Filter controls by area or name. **I'll do it** revokes access and keeps the remaining instructions.
- Sample results distinguish a match from a transcription. The microphone trial has its own level indicator. Reusing a recognizer is a synthetic benchmark option only.
- Pin verified routines, repair a failed step in a copy and add a language-specific phrase that opens a fresh preview.
- The optional **Page guide** pilot in `extension` is independent. It highlights visible controls on the current page and has no desktop connection.

507 automated checks passed with the optional packs. Two Windows English speech checks were skipped. No participant, real microphone, paid model or physical multi-monitor result is claimed. See `docs/Checks.md` and `docs/Pilot.md`.

## 即象桌面助手 1.0.0-rc.2

Windows x64 **源码预发行版**。解压源码 ZIP，在有 .NET Framework 4.8 的环境运行 `build.cmd`，打开中文 `out\Jixiang.exe` 或英文 `out\Jixiang.en.exe`。旧的 v0.3.0 免安装包另存。本次未附新版程序或语音模型。

- 「只记文字」独立于目标窗口和已配置的模型。对照原文、逐项还原，在两份会话草稿间切换。快捷写入仍须有标签的标准空白单行框和单独确认。
- 「教我做」可核对你完成的步骤。按区域或名称筛选控件。「我来做」撤销许可，保留剩余说明。
- 样句区分识别出文字和准确匹配。麦克风试说单独显示音量。识别器复用仅用于合成语音实验。
- 已验证流程可固定，失效步骤可修成副本，按识别语言设置的个人口令只打开新预览。
- `extension` 中的「本页指引」是独立可选试点，仅标记当前页可见控件，不连接桌面程序。

选装离线包后通过 507 项自动检查，跳过两项 Windows 英文语音检查。未做真人、真实麦克风、付费模型及实体多屏验收。详见 `docs/Checks.md` 和 `docs/Pilot.md`。

# 1.0.0-rc.1 · Jixiang Desktop Assistant · 2026-12-29

Windows x64 **source candidate**. Extract the source ZIP and run `build.cmd` with .NET Framework 4.8. Open `out\Jixiang.en.exe` or `out\Jixiang.exe`. The existing v0.3.0 portable download remains separate. No speech models are bundled.

- Check the selected speech engine with synthetic audio or start a five-second local microphone trial. Both routes stop at a preview.
- Opt into a registered shortcut for in-place numbers or spoken guidance. Switch windows to cancel. F8 remains available in the assistant.
- Review dictation in a separate draft. Copy explicitly or confirm one guarded write to a labelled, empty, standard single-line field. An uncertain result needs manual review.
- Correct a current choice with “wait, the second one” and preview again. Review glossary changes and restore the original. Compare six offline passes with `Checks.exe --bench`.
- Choose two to four consecutive verified actions to create a routine. Dry runs show missing, ambiguous, reordered and satisfied steps before any action.
- See the bilingual compatibility table in `docs/Checks.md`. One display, synthetic voices and loopback model tests were used. Physical multi-display behavior, live microphones, paid services and first-time user outcomes remain unverified.

## 即象桌面助手 1.0.0-rc.1

本次发布为 Windows x64 **候选版源码**。解压源码 ZIP，在具备 .NET Framework 4.8 的电脑运行 `build.cmd`，启动中文版 `out\Jixiang.exe` 或英文版 `out\Jixiang.en.exe`。原免安装附件仍为 v0.3.0。语音模型需另行选装。

- 语音引擎可做无麦演练，也可主动试说 5 秒。两种方式都只显示预览。
- 可选全局快捷键，原位显示编号或语音指路。切换窗口取消，助手内 F8 保留。
- 听写先进入独立草稿。可主动复制，或单独确认写入有标签的标准单行空框。结果不确定时保留草稿，不重试。
- 同一轮可以说“等一下，第二个”，重新预览后再确认。词表改写可还原。用 `Checks.exe --bench` 比较离线识别六轮耗时。
- 最近连续验证成功的 2 至 4 步可存为流程。试匹配逐步提示缺失、歧义、顺序变化或已满足。
- 双语兼容表见 `docs/Checks.md`。本轮使用单屏、合成语音和本机模拟服务。实体双屏、真人麦克风、真实付费服务和新手体验仍待验证。

# 0.7.0 · Guided desktop actions · 2026-12-29

Windows x64 source preview. Extract the source and run `build.cmd` with .NET Framework 4.8. Open `out\Jixiang.en.exe` or `out\Jixiang.exe`. The earlier portable ZIP remains on v0.3.0. Optional local engines require separate files.

- Check toggle, selection and expansion states after dispatch. Pause on uncertain results. Inspect recent actions or preview a verified single-step reversal.
- Test planning, vision and transcription independently with fictional controls, generated images and synthesized audio. Each real probe needs approval and may incur a charge.
- Use read-only guidance, numbered highlights, a mini bar, hold-to-talk, dictation corrections and optional offline SenseVoiceSmall or Whisper tiny.
- Save 2–4 supported steps as a routine. Refresh and confirm again before acting. Both editions share the same features.
- Test coverage includes isolated Windows controls, loopback services and synthetic speech. Check machine-specific prerequisites. No live model or microphone claim.

## 即象桌面助手 0.7.0 · 操作指引与结果核对

Windows x64 源码预览版。解压源码后使用 .NET Framework 4.8 运行 `build.cmd`，启动 `out\Jixiang.exe` 中文版或 `out\Jixiang.en.exe` 英文版。旧免安装包保留在 v0.3.0。额外本地语音引擎需单独安装。

- 勾选、选择、展开收起后读回状态。结果不明时暂停，可查看记录并预览已验证的单步反向操作。
- 用虚构控件、图卡和合成短音分别自检规划、看图与转写。每次真实请求需确认，可能收费。
- 新增只读指引、编号高亮、悬浮条、按住说话、听写纠词和可选的 SenseVoiceSmall、Whisper tiny 离线识别。
- 保存 2 至 4 步常用流程，重新读取并确认后再操作。中英文功能同步。
- 覆盖隔离窗口、模拟服务和合成语音。请按本机组件情况使用，未实测真实模型与真人麦克风。

# 0.3.0 · Model settings · 2026-12-29

- Assign separate profiles for planning, screenshot questions and dictation. Keep up to 32 profiles. Storage is session-only by default, with optional Windows encryption.
- Use local Ollama, Chat Completions, Responses, Claude Messages or Gemini for planning and supported vision tasks. Type model IDs or fetch a catalog. Connection tests check catalog access only.
- Add optional Audio Transcriptions dictation with a separate confirmation for each clip of up to 15 seconds. F8 stays local. Transcripts only fill the editor.
- The English and Chinese Windows editions share the same features. This source preview includes loopback tests. Live service access, pricing and model capabilities depend on your setup.

## 即象桌面助手 0.3.0 · 模型设置

- 操作规划、截图提问、语音听写可分别指定模型，最多 32 组配置。默认仅本次有效，可选 Windows 本机加密保存。
- 规划和视觉支持本机 Ollama、Chat Completions、Responses、Claude Messages 和 Gemini。可手填模型名或获取模型列表，测试连接只检查列表访问。
- 新增可选的语音转写服务，每段录音最长 15 秒，发送前单独确认。F8 口令留在本机，转写结果只填入输入框。
- 中英文 Windows 版本功能同步。公开预览版提供源码和本机模拟测试，真实服务权限、费用及模型能力以所选配置为准。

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
