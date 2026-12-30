# Safety and privacy · 安全与隐私

The desktop program runs as the current user. It does not install a service, request elevation, bind a listening port, register a global input hook, launch a shell or retry actions automatically. The build and test programs are separate. Tests start another copy of the test fixture and a temporary loopback HTTP server.

## Version 1.0.0-rc.5

- In guide mode, dictation stays local even if you configured a transcription service. Editing a command discards old choices. Partial control reads cannot authorize or run actions. A moved window, changed control or ambiguous identity requires another review. A spoken stop cannot recall actions already sent.
- A global shortcut is optional and off by default. It uses Windows hotkey registration without keyboard hooks. The current-window modes inspect the foreground target on demand, without taking pictures or calling configured models. The numbered overlay does not accept input. Anyone looking at your screen can see the preview.
- Choosing a voice shortcut authorizes up to ten seconds of local audio each time you press it. Press again to finish or switch windows to cancel. A microphone trial records up to five seconds. The synthetic sample uses no microphone. Stop during offline recognition discards late output. Spoken stops apply after recognition.
- Two draft texts and their originals remain in process memory for the session. Only **Copy only** writes the draft to the system clipboard, where history or sync may retain it. An explicit move into the command editor makes text eligible for normal command or model review. Never dictate secrets.
- Guarded writing requires a stable, readable, empty, labelled, single-line native Edit control and a separate confirmation. A focus, process, window, label or value change can block a write. Checks and the write are separate operations. Verify the target yourself. A readback mismatch or timeout after dispatch requires review. There is no automatic retry or submit. Disable the shortcut in shared environments.
- A dry run uses current control data. Saved routines retain fingerprints, action order, optional pin, phrase and language. Draft text, microphone samples and prior permissions are excluded. A configuration without a shortcut defaults to off.

## 中文 · 1.0.0-rc.5

- 即使已配置转写服务，指引期间也只在本机听写。编辑指令会清除旧候选。控件读取不全时无法授权或执行。窗口移动、控件变化或目标不唯一时需要重新核对。口头停止无法撤回已经发出的操作。
- 全局快捷键默认关闭，通过系统注册，无键盘钩子。仅在主动唤起时识别当前窗口，快捷模式不截图、不请求已配置的模型。标记层不接收输入。旁人可能看见预览。
- 选择语音快捷模式后，每次按键最多在本机录音 10 秒，再按结束，切窗取消。主动试说最长 5 秒，无麦演练不收音。离线推理期间停止会丢弃晚到的结果。口头停止要等识别完成才生效。
- 两份草稿及原文仅在会话内保留。只有点「仅复制」才写入系统剪贴板，系统历史或同步可能留存。主动移至指令框后可进入原有指令预览或模型确认流程。请勿听写秘密信息。
- 快捷写入要求有标签、可读回的 Windows 标准单行空框和单独确认。焦点、进程、窗口、标签或内容变化可能阻断操作。检查与写入之间仍有时间差。结果不同或发出后超时，请手动核对。程序不会自动重试或提交。共用环境请关闭快捷键。
- 试匹配只读取当前控件。保存流程只保留匹配摘要、动作顺序、可选固定状态、短语及语种，不保存听写、录音或旧授权。未设过快捷键的旧配置默认关闭快捷键。

See [Page guide / 本页指引](docs/Pilot.md) for the separate pilot's temporary tab access and limits. 独立试点的标签页访问范围、有效期与局限见上述说明。

## Existing controls · 既有保护

- Read-only guidance blocks execution. Guide mode disables new captures and model requests. A previous image can remain visible. Excluding a process filters the list after eligible window titles have been enumerated.
- Every planning, vision or speech probe uses a separate synthetic example with your selected model and authentication. Approval can result in a paid request. A catalog entry or a passed sample cannot predict every future response.
- The current target has an in-memory history of up to 24 control numbers, actions, states and durations. Unknown outcomes require human review. An undo preview checks observable state again. Another process can still change it between checks.
- Encrypted storage also covers routine names, hashes of application and control labels, expected actions and relative order, glossary entries, preferences and exclusions. Hashes can be guessed. Do not use secrets as labels. Stored routines have no handles, field values, recordings, images or past permissions.
- Optional native speech needs explicit selection. The app reads the known pack beside the executable, checks fixed SHA-256 values and loads absolute DLL paths with system dependency lookup. Install only in a private location. Third-party code runs with your permissions. Keep the Windows option if you do not trust it. Local recognition failures never start a network request.

## Trust boundaries

- Opening the selector enumerates eligible local window titles. Selecting one reads its accessible controls. UI Automation providers supply their own names and states. They can be incomplete, stale or misleading. The application may change its own focus or data in response to any action.
- Checks cover process identity, window handle, title, runtime element identity, type, name, available action and checkbox state where applicable. Checks reduce mistakes. They cannot make inspection and dispatch atomic. Reused controls and changes inside one page can be indistinguishable.
- Password controls reported by the provider are skipped. Detected protected controls and incomplete scans prevent screenshot capture. Images can still include private content. Inspect the original in the send dialog. Avoid sensitive windows entirely.
- Language changes invalidate the preview and return to practice. Only built-in labels are translated. Review external window titles, labels and values in their original language.
- F8 commands and default dictation use the local speech engine. Microphone activation is explicit. F8 works while the assistant is focused. Spoken commands can be misheard. Anyone nearby can speak during the listening interval. Each external voice permission applies to one reviewed action for up to 30 seconds.
- Model access is optional. A request may contain the user task, control labels, kinds, state, window dimensions, an optional image with control positions and the configured authorization header. Planning and vision requests exclude audio. The chosen service can store, forward or charge for the data. Redirects are disabled. A loopback service may itself use the internet.
- **Fetch models** and **Test connection** send the configured authorization header to the displayed catalog without tasks, screenshots or audio. Changing the URL or protocol clears the key. Keep secrets out of URLs and profile names.
- Assigning a transcription profile enables optional audio upload. A separate confirmation covers a single recording of up to 15 seconds, the selected model, language and key. It excludes the task, window and screenshot. Review the destination before approving. The app does not save a recording or transcript history.
- Profile persistence is off by default. When enabled, the entire set is encrypted with Windows DPAPI for the current account in `private/profiles.bin` beside the app. Other software running under that account may decrypt it. Keep the folder private. Never commit or share it, including temporary files. A second window cannot overwrite a newer revision. Reopen the app to load changes.
- To clear saved profiles, uncheck encrypted storage and apply. This replaces the saved set with an encrypted empty set. Restart all open copies to end their sessions. Backups and operating system diagnostics are outside the app's control. There is no telemetry or automatic screenshot archive.
- Avoid payment, deletion, login, messaging, system administration and other consequential workflows. Local name filters are incomplete. Esc cancels pending work in the focused assistant. Already submitted operations cannot be undone by cancellation.

If you find a safety issue, stop using the affected path. Use private vulnerability reporting on the repository if available. Otherwise open a minimal issue requesting a private contact channel. Never attach keys, account details, real task contents, raw logs or unredacted screenshots.

## 中文

只读指引禁止执行。指引期间禁止新截图和模型请求，先前的截图可能仍可见。应用排除列表在枚举可用窗口标题后过滤。

规划、看图、转写自检分别使用虚构控件、临时图卡或合成音频。每次确认会使用所选模型和认证信息，可能收费。服务声明和单次样例结果均不能保证后续表现。

当前窗口最多在内存中保留 24 条编号、动作、状态和耗时。结果不明时请人工核对。还原预览会再次检查状态，检查与执行之间仍可能发生外部变化。

加密保存还包括流程名、应用及控件标签的摘要、预期操作、相对顺序、词表、偏好和排除项。摘要可能被猜出，请勿使用敏感名称。流程不含句柄、字段值、截图、录音和旧授权。

可选离线识别需手动选择。程序只读取同目录的指定文件，按固定 SHA-256 校验，再从绝对路径加载动态库并限制系统依赖查找。第三方代码拥有当前用户权限，请在私有目录安装。不信任时请保留 Windows 选项。本地识别失败不会触发网络请求。

程序按当前用户权限运行，不申请管理员权限，不常驻监听，不安装服务，不接管全局键鼠。构建与测试工具独立，测试会启动专用窗口和临时回环模拟服务。

展开选择框会读取符合条件的本机窗口标题。选定后读取该窗口的辅助功能控件。控件名、状态和密码标记由目标程序提供，可能不完整或随时变化。授权和执行之间仍有时间差。程序会复查窗口、进程、控件和勾选状态，但无法排除同一控件复用或页面内容变化。

规划或视觉请求经逐次确认后才发送，可能含任务、控件名、可用操作、状态、尺寸、可选原始截图及控件位置和所配密钥，不含音频。「获取模型」和「测试连接」只向界面显示的列表地址发送含所填密钥的查询，不附任务、截图或音频。更换地址或协议会清除密钥。不要在地址或配置名中填写凭据。服务可能保存、转发或收费。程序不跟随重定向，本地服务仍可能联网。

F8 和默认听写使用本机识别。指定转写服务后，每次最多录音 15 秒，经单独确认才发送本段音频、模型、语言和所配密钥，不含任务、窗口或截图。程序不保存音频、转写历史或自动截图库，无遥测。

配置默认仅本次有效。勾选加密保存后，整组配置通过当前 Windows 账户的 DPAPI 加密，存入程序旁的 `private/profiles.bin`。同账户运行的其他软件也可能解密。请勿分享或提交该目录及其临时文件。多窗口遇到版本冲突时请重启再编辑。

取消勾选并应用会用加密空配置替换已保存的内容。请关闭所有已打开的副本以结束各自会话。程序无法控制备份、系统诊断或外部服务的留存。

切换语言会让旧的预览失效，并回到练习窗口。程序只翻译内置文案，请按原文核对外部窗口标题、控件和数据。

周围人声可能触发误操作。请避开隐私、账户、支付、发送、删除和系统管理场景。Esc 只能取消待处理工作。发现问题时停用相关功能，优先使用仓库私密报告渠道。公开讨论中不要贴真实数据、密钥、原始日志和未脱敏图片。
