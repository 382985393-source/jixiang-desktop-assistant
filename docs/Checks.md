# Compatibility and reporting · 兼容性与反馈

[English](../README.md) · [中文](../README.zh-CN.md) · [Safety / 安全](../SECURITY.md)

Run `build.cmd out test` from the source root on an interactive Windows x64 desktop. Use mock data only. The fixture runs in another process and closes after the test. A skip means the prerequisite was unavailable. The extra packs are [optional](Offline.md).

在 Windows x64 桌面从源码根目录运行 `build.cmd out test`，仅使用虚构数据。测试窗口在单独进程运行，完成后关闭。SKIP 表示缺少对应组件。[额外语音包](Offline.md)可选。

## 1.0.0-rc.5 · 2026-12-30

- Jixiang AI Desktop Assistant displays the full name in the title bar, taskbar, settings and page guide. Both languages passed compact window checks. The builds passed 546 checks without extra speech packs and 558 with the packs. The runs overlap. Each skipped two checks. The optional engines were absent in the first run and the Windows English recognizer was unavailable.
- 即象AI桌面助手在标题栏、任务栏、设置和网页指引中显示全名。中英文最小窗口检查通过。不带选配语音包通过 546 项，带包通过 558 项。两轮有重复，各跳过两项。第一轮无选配包，测试机缺 Windows 英文识别器。

## 1.0.0-rc.4 · 2026-12-29

- The build without optional models passed 542 checks. With both local speech packs it passed 554. These runs overlap. The latter skipped two checks because Windows English recognition was unavailable. Synthetic English and Chinese audio ran locally through both optional engines.
- Both editions cover visible-only corrections, exact number filters, manual takeover, partial reads, movement, stop phrases and edited drafts. Real Windows controls confirmed tab selection, expansion and collapse. Six protocol checks used local mock services.
- Read-only checks found 15 stable controls in a test document, 32 in a test directory and 10 in a browser form. Strict shortcut access was unavailable in the directory and browser. No actions were sent to these three apps.
- Browser tests used isolated pages and simulated extension messaging in two browsers. Exact numbers, both languages, highlighting and cleanup passed. No toolbar permission flow was tested.

- 未装选配语音包时通过 542 项，带两种离线语音包时通过 554 项。两组有重复。后一组因测试机缺少 Windows 英文识别组件跳过两项。两种离线引擎均跑过中英文合成语音。
- 双语版本覆盖筛选后改口、精确编号、手动接管、部分读取、移位、停止和编辑后恢复草稿。用真实 Windows 控件核对了选项切换、展开和收起。六种协议使用本机模拟服务。
- 记事本测试文档、资源管理器测试目录和浏览器测试表单分别稳定读取 15、32、10 个控件。后两者的严格快捷模式不可用。未向这三个应用发出操作。
- 两款浏览器使用隔离页面和模拟的扩展消息通道，核对精确编号、语言切换、标记和清除。未实测工具栏授权流程。

## Earlier results · 历史结果

| Surface / 对象 | Language / 语言 | Evidence for 1.0.0-rc.2 / 证据 | Limits / 边界 |
| --- | --- | --- | --- |
| WPF practice / 练习 | 中文 · English | Preview, guide, undo, mini bar and routines / 预览、指引、还原、悬浮条、流程 | Automated UI / 自动界面测试 |
| WPF fixture / 隔离窗口 | 中文 · English | Real UI Automation for input, button, toggle, tab and expansion / 真实控件接口 | Synthetic data only / 仅虚构数据 |
| T01–T16 | 中文 · English | 32 automated case groups covering late results, cancellation, identity and model boundaries / 延迟、取消、身份与模型边界 | Mixed unit and UI tests / 单元及界面测试 |
| Six protocols / 六种协议 | 中文 · English | Loopback mock services and consent dialogs / 回环模拟与确认界面 | No live provider validation / 未验证真实服务 |
| Windows speech / 系统识别 | 中文 | Synthesized voice / 合成语音 | English recognizer unavailable on test machine / 测试机缺英文识别器 |
| SenseVoiceSmall and Whisper tiny | 中文 · English | Local inference from synthesized commands and dictation / 合成口令及听写，本地推理 | Tiny misheard a Chinese command. Check every draft / 小模型听错过中文指令，请逐条核对 |
| Win32 Edit fixture / 原生单行测试框 | 中文 · English | One write and matching readback in an isolated process, populated field refused / 隔离进程写一次并读回一致，已有值拒写 | Field API only, no human shortcut sequence / 字段接口，不含真人按键全程 |
| Notepad 11.2609.11.0 / 记事本 | 中文 · English | 15 stable controls on an empty test document / 空测试文档稳定读取 15 项 | Rich editor excluded from quick writing / 富文本不走快捷写入 |
| Explorer 10.0.26100.10068 / 资源管理器 | 中文 · English | 34 stable controls including the sample item / 测试目录稳定读取 34 项，含样例文件 | Strict scan blocked / 严格读取被阻止 |
| Edge 159.0.4402.78 / 浏览器离线表单 | 中文 · English | 10 stable controls, including one field and four matching controls / 稳定读取 10 项，含一个输入框与四个同名分组按钮 | Strict scan blocked / 严格读取被阻止 |

### Candidate evidence · 候选版实测

Windows 11 build 26300, one display, 168 DPI (175%). The assistant ran in both languages with Chinese input methods installed. Each of three real applications was read twice per language. All six read-only comparisons were stable. No screenshot or write was requested. **0 of 6** combinations exposed an eligible native single-line field in this sample. This is a support boundary. Full foreground shortcuts, IME composition and human voice input were not tested on these windows.

Windows 11 内部版本 26300，单屏，168 DPI（175%），已安装中文输入法。中英文入口分别对三种真实应用各读取两次。6 组只读对照均稳定，未截图、未写入。这 6 组样本中，符合快捷写入条件的原生单行框为 **0 组**。未在这些窗口完成前台快捷键全程、输入法组词或真人语音验收。

The local suite passed 507 automated checks and skipped two Windows English speech checks. Six separate corrupt-pack checks passed. For the fixed synthesized phrases, normalized exact matches were 4/4 for SenseVoice, 2/4 for Whisper tiny and 1/2 for Windows Chinese. One Whisper difference involved character variants. These counts measure this sample only. Run `out\Checks.exe --bench` after building tests and installing optional packs to compare six independent loads with a six-stream in-memory batch. Timings include verification, loading, decoding, rendering and process working set. Normal recognition releases each recognizer after use.

本机自动检查通过 507 项，跳过两项 Windows 系统英文语音检查。另有 6 项损坏包检查通过。合成短句忽略大小写、标点和空白后，SenseVoice 逐句一致 4/4，Whisper tiny 2/4，Windows 中文 1/2。Whisper 其中一项差异为繁简字。小样本不代表真人准确率。构建测试并选装语音包后可运行 `out\Checks.exe --bench`，比较逐次加载六轮和校验后单次加载六轮，记录校验、加载、推理、渲染和工作集。正式识别仍逐次释放识别器。

### Separate checks · 独立检查

The clean build without packs passed 495 checks. One earlier test saw a failed immediate readback. The final build only rechecks an empty read, up to four more times. No action is sent again. A different nonempty value needs review. All final native-field checks passed.

无包构建通过 495 项。较早一次测试中，即时读回未通过。最终版仅在读到空值时最多额外核对四次，不再写入。非空内容不符时立即提示待核对。最终原生框检查均通过。

`out\Checks.exe --paired` alternates order across 30 pairs for each engine and language, using one synthesized sentence per language. For sentence two, sum verification, load, decode and a WPF render. In the shared arm the second stream skips verification and load while files stay locked. P95 is the nearest rank. Numbers exclude human pauses and microphone capture. A timer resolution of one millisecond can yield zero for display. The repeated Chinese Whisper difference was 藍 vs 蓝. These figures cannot establish conversational accuracy or production latency.

`out\Checks.exe --paired` 按引擎和语言各交替运行 30 对，每种语言固定一句合成语音。第二句统计校验、加载、推理和 WPF 渲染之和。复用组文件保持锁定，第二次创建新流并省去前两项。P95 取最近秩，不含人声停顿和收音。毫秒精度下渲染可能计为 0。Whisper 中文样句反复出现「藍／蓝」差异。不能据此推算真人对话准确率或正常运行时延迟。

| Engine / 引擎 | Reload / 重载 P95 ms | Reuse / 复用 P95 ms | Reduction / 降幅 | Exact / 一致 |
|---|---:|---:|---:|---:|
| SenseVoice · zh | 2078 | 258 | 87.6% | 30/30 → 30/30 |
| Whisper tiny · zh | 932 | 268 | 71.2% | 0/30 → 0/30 |
| SenseVoice · en | 1982 | 197 | 90.1% | 30/30 → 30/30 |
| Whisper tiny · en | 874 | 223 | 74.5% | 30/30 → 30/30 |

`out\Checks.exe --idle` checks model file release after cancellation, completion, engine changes and 30 seconds idle. The app releases each recognizer after use. The runtime DLLs stay loaded until exit.

`out\Checks.exe --idle` 核对取消、完成、切换引擎以及空闲 30 秒后的模型文件释放。正式程序每次用完释放识别器，运行库随进程退出卸载。

The separate [browser pilot](Pilot.md) ran on isolated Edge and Chrome with simulated extension messaging. Each browser covered ten label pairs per language. All 40 synthetic locations matched. Tests also exercised popup language, filtering, invalidation, password blocks, hidden controls and no form changes. Edge registered the unpacked extension. Chrome registration, real toolbar grants, removal and participant timings remain unverified. Keep the desktop path as default until each group shows no loss in success, no wrong targets and at least a 20% lower median time.

独立[浏览器试点](Pilot.md)在隔离的 Edge、Chrome 中使用模拟扩展通信。每浏览器每语种各 10 对，40 对合成目标位置一致。另测弹窗切换语言、筛选、失效清除、密码页拦截、隐藏控件及表单不变。Edge 测试配置登记了扩展，Chrome 登记、真实工具栏授权、卸载和真人计时未证实。各组成功率不降、无错目标且中位用时下降至少 20% 前，继续默认使用桌面端。

### First-use protocol · 首次使用试验

No first-time users were observed in either language. Plan eight consenting participants per language. Compare an earlier build and this candidate in separate folders using fictional data. Alternate build order. Ask participants to locate the correct version, preview a command, correct a choice, examine a draft, run a routine check and stop. Record each task separately. Count unavailable features separately from errors. Stop immediately on an unintended target, repeat dispatch or unexplained outbound transfer.

中英文新手实测均为 0 人。每种语言计划招募 8 名同意参与的用户。分别用独立目录中的旧版和本候选版，交替版本顺序，仅使用虚构内容。任务包括辨认版本、预览、改口、核对草稿、试匹配和停止。逐任务记录，版本不支持与操作错误分列。若出现目标错误、重复发出或未经同意外传，立即停止该项。

| Language / 语言 | Build / 版本 | Task / 任务 | Seconds / 秒 | Help / 求助 | Errors / 错误 | Outcome / 结果 | Cause / 原因 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| — | — | — | — | — | — | Untested / 未测 | — |

The checks do not establish microphone accuracy, physical multi-monitor behavior, paid service compatibility or user completion rates. An action result verifies only the exposed control state.

以上结果不代表真人麦克风识别率、实体多屏兼容性、付费服务可用性或用户完成率。操作验证只核对可读取的控件状态。

## Issue template · 问题模板

- Version, Windows version and interface language / 程序版本、系统版本、界面语言
- Practice or test window, operation and input mode / 练习或测试窗口、动作、输入方式
- Short reproduction with fictional labels / 用虚构名称写出最短复现步骤
- Expected result and observed status, including whether the action actually happened / 预期、实际提示、动作是否发生

Omit identities, private labels, recordings, screenshots of real apps, logs, URLs and keys. Follow the safety guide for sensitive reports.

请勿附身份、真实控件名、录音、真实应用截图、日志、地址或密钥。敏感问题按安全说明反馈。
