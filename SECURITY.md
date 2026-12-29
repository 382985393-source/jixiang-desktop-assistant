# Safety and privacy · 安全与隐私

The desktop program runs as the current user. It does not install a service, request elevation, bind a listening port, register a global input hook, launch a shell or retry actions automatically. The build and test programs are separate. Tests start another copy of the test fixture and a temporary loopback HTTP server.

## Trust boundaries

- Opening the selector enumerates eligible local window titles. Selecting one reads its accessible controls. UI Automation providers supply their own names and states. They can be incomplete, stale or misleading. The application may change its own focus or data in response to any action.
- Checks cover process identity, window handle, title, runtime element identity, type, name, available action and checkbox state where applicable. Checks reduce mistakes. They cannot make inspection and dispatch atomic. Reused controls and changes inside one page can be indistinguishable.
- Password controls reported by the provider are skipped. Detected protected controls and incomplete scans prevent screenshot capture. Images can still include private content. Inspect the original in the send dialog. Avoid sensitive windows entirely.
- Language changes invalidate the preview and return to practice. Only built-in labels are translated. Review external window titles, labels and values in their original language.
- F8 commands and default dictation use the local speech engine. Microphone activation is explicit. Shortcuts work while the assistant is focused. Spoken commands can be misheard. Anyone nearby can speak during the listening interval. Each external voice permission applies to one reviewed action for up to 30 seconds.
- Model access is optional. A request may contain the user task, control labels, kinds, state, window dimensions, an optional image with control positions and the configured authorization header. Planning and vision requests exclude audio. The chosen service can store, forward or charge for the data. Redirects are disabled. A loopback service may itself use the internet.
- **Fetch models** and **Test connection** send the configured authorization header to the displayed catalog without tasks, screenshots or audio. Changing the URL or protocol clears the key. Keep secrets out of URLs and profile names.
- Assigning a transcription profile enables optional audio upload. A separate confirmation covers a single recording of up to 15 seconds, the selected model, language and key. It excludes the task, window and screenshot. Review the destination before approving. The app does not save a recording or transcript history.
- Profile persistence is off by default. When enabled, the entire set is encrypted with Windows DPAPI for the current account in `private/profiles.bin` beside the app. Other software running under that account may decrypt it. Keep the folder private. Never commit or share it, including temporary files. A second window cannot overwrite a newer revision. Reopen the app to load changes.
- To clear saved profiles, uncheck encrypted storage and apply. This replaces the saved set with an encrypted empty set. Restart all open copies to end their sessions. Backups and operating system diagnostics are outside the app's control. There is no telemetry or automatic screenshot archive.
- Avoid payment, deletion, login, messaging, system administration and other consequential workflows. Local name filters are incomplete. Esc cancels pending work in the focused assistant. Already submitted operations cannot be undone by cancellation.

If you find a safety issue, stop using the affected path. Use private vulnerability reporting on the repository if available. Otherwise open a minimal issue requesting a private contact channel. Never attach keys, account details, real task contents, raw logs or unredacted screenshots.

## 中文

程序按当前用户权限运行，不申请管理员权限，不常驻监听，不安装服务，不接管全局键鼠。构建与测试工具独立，测试会启动专用窗口和临时回环模拟服务。

展开选择框会读取符合条件的本机窗口标题。选定后读取该窗口的辅助功能控件。控件名、状态和密码标记由目标程序提供，可能不完整或随时变化。授权和执行之间仍有时间差。程序会复查窗口、进程、控件和勾选状态，但无法排除同一控件复用或页面内容变化。

规划或视觉请求经逐次确认后才发送，可能含任务、控件名、可用操作、状态、尺寸、可选原始截图及控件位置和所配密钥，不含音频。「获取模型」和「测试连接」只向界面显示的列表地址发送含所填密钥的查询，不附任务、截图或音频。更换地址或协议会清除密钥。不要在地址或配置名中填写凭据。服务可能保存、转发或收费。程序不跟随重定向，本地服务仍可能联网。

F8 和默认听写使用本机识别。指定转写服务后，每次最多录音 15 秒，经单独确认才发送本段音频、模型、语言和所配密钥，不含任务、窗口或截图。程序不保存音频、转写历史或自动截图库，无遥测。

配置默认仅本次有效。勾选加密保存后，整组配置通过当前 Windows 账户的 DPAPI 加密，存入程序旁的 `private/profiles.bin`。同账户运行的其他软件也可能解密。请勿分享或提交该目录及其临时文件。多窗口遇到版本冲突时请重启再编辑。

取消勾选并应用会用加密空配置替换已保存的内容。请关闭所有已打开的副本以结束各自会话。程序无法控制备份、系统诊断或外部服务的留存。

切换语言会让旧的预览失效，并回到练习窗口。程序只翻译内置文案，请按原文核对外部窗口标题、控件和数据。

周围人声可能触发误操作。请避开隐私、账户、支付、发送、删除和系统管理场景。Esc 只能取消待处理工作。发现问题时停用相关功能，优先使用仓库私密报告渠道。公开讨论中不要贴真实数据、密钥、原始日志和未脱敏图片。
