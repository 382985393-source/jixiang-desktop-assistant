# Compatibility and reporting · 兼容性与反馈

[English](../README.md) · [中文](../README.zh-CN.md) · [Safety / 安全](../SECURITY.md)

Run `build.cmd out test` from the source root on an interactive Windows x64 desktop. Use mock data only. The fixture runs in another process and closes after the test. A skip means the prerequisite was unavailable. The extra packs are [optional](Offline.md).

在 Windows x64 桌面从源码根目录运行 `build.cmd out test`，仅使用虚构数据。测试窗口在单独进程运行，完成后关闭。SKIP 表示缺少对应组件。[额外语音包](Offline.md)可选。

| Surface / 对象 | Language / 语言 | Evidence for 0.7.0 / 证据 | Limits / 边界 |
| --- | --- | --- | --- |
| WPF practice / 练习 | 中文 · English | Preview, guide, undo, mini bar and routines / 预览、指引、还原、悬浮条、流程 | Automated UI / 自动界面测试 |
| WPF fixture / 隔离窗口 | 中文 · English | Real UI Automation for input, button, toggle, tab and expansion / 真实控件接口 | Synthetic data only / 仅虚构数据 |
| T01–T16 | 中文 · English | 32 automated case groups covering late results, cancellation, identity and model boundaries / 延迟、取消、身份与模型边界 | Mixed unit and UI tests / 单元及界面测试 |
| Six protocols / 六种协议 | 中文 · English | Loopback mock services and consent dialogs / 回环模拟与确认界面 | No live provider validation / 未验证真实服务 |
| Windows speech / 系统识别 | 中文 | Synthesized voice / 合成语音 | English recognizer unavailable on test machine / 测试机缺英文识别器 |
| SenseVoiceSmall and Whisper tiny | 中文 · English | Local inference from synthesized commands and dictation / 合成口令及听写，本地推理 | Tiny misheard a Chinese command. Check every draft / 小模型听错过中文指令，请逐条核对 |
| Notepad, Explorer / 记事本、资源管理器 | 中文 · English | Unverified / 未验证 | Depends on OS and control provider / 随系统和控件实现变化 |

The checks do not establish microphone accuracy, physical multi-monitor behavior, paid service compatibility or user completion rates. An action result verifies only the exposed control state.

以上结果不代表真人麦克风识别率、实体多屏兼容性、付费服务可用性或用户完成率。操作验证只核对可读取的控件状态。

## Issue template · 问题模板

- Version, Windows version and interface language / 程序版本、系统版本、界面语言
- Practice or test window, operation and input mode / 练习或测试窗口、动作、输入方式
- Short reproduction with fictional labels / 用虚构名称写出最短复现步骤
- Expected result and observed status, including whether the action actually happened / 预期、实际提示、动作是否发生

Omit identities, private labels, recordings, screenshots of real apps, logs, URLs and keys. Follow the safety guide for sensitive reports.

请勿附身份、真实控件名、录音、真实应用截图、日志、地址或密钥。敏感问题按安全说明反馈。
