# Compatibility and reporting · 兼容性与反馈

[English](../README.md) · [中文](../README.zh-CN.md) · [Safety / 安全](../SECURITY.md)

Run `build.cmd out test` from the source root on an interactive Windows x64 desktop. Use mock data only. The fixture runs in another process and closes after the test. A skip means the prerequisite was unavailable. The extra packs are [optional](Offline.md).

在 Windows x64 桌面从源码根目录运行 `build.cmd out test`，仅使用虚构数据。测试窗口在单独进程运行，完成后关闭。SKIP 表示缺少对应组件。[额外语音包](Offline.md)可选。

| Surface / 对象 | Language / 语言 | Evidence for 1.0.0-rc.1 / 证据 | Limits / 边界 |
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

The local suite passed 457 automated checks and skipped two Windows English speech checks. Six separate corrupt-pack checks passed. For the fixed synthesized phrases, normalized exact matches were 4/4 for SenseVoice, 2/4 for Whisper tiny and 1/2 for Windows Chinese. One Whisper difference involved character variants. These counts measure this sample only. Run `out\Checks.exe --bench` after building tests and installing optional packs to compare six independent loads with a six-stream in-memory batch. Timings include verification, loading, decoding, rendering and process working set. Normal recognition releases each recognizer after use.

本机自动检查通过 457 项，跳过两项 Windows 系统英文语音检查。另有 6 项损坏包检查通过。合成短句忽略大小写、标点和空白后，SenseVoice 逐句一致 4/4，Whisper tiny 2/4，Windows 中文 1/2。Whisper 其中一项差异为繁简字。小样本不代表真人准确率。构建测试并选装语音包后可运行 `out\Checks.exe --bench`，比较逐次加载六轮和校验后单次加载六轮，记录校验、加载、推理、渲染和工作集。正式识别仍逐次释放识别器。

### First-use protocol · 首次使用试验

No first-time users were observed in either language. With consent, compare an earlier build and this candidate in separate folders using fictional data. Alternate build order. Ask participants to locate the correct version, preview a command, correct a choice, examine a draft, run a routine check and stop. Record each task separately. Count unavailable features separately from errors. Stop immediately on an unintended target, repeat dispatch or unexplained outbound transfer.

中英文新手实测均为 0 人。经同意后，分别用独立目录中的旧版和本候选版，交替版本顺序，仅使用虚构内容。任务包括辨认版本、预览、改口、核对草稿、试匹配和停止。逐任务记录，版本不支持与操作错误分列。若出现目标错误、重复发出或未经同意外传，立即停止该项。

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
