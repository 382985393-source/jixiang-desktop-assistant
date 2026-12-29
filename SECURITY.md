# Safety and privacy · 安全与隐私

The desktop program runs as the current user. It does not install a service, request elevation, bind a listening port, register a global input hook, launch a shell or retry actions automatically. The build and test programs are separate. Tests start another copy of the test fixture and a temporary loopback HTTP server.

## Trust boundaries

- Opening the selector enumerates eligible local window titles. Selecting one reads its accessible controls. UI Automation providers supply their own names and states. They can be incomplete, stale or misleading. The application may change its own focus or data in response to any action.
- Checks cover process identity, window handle, title, runtime element identity, type, name, available action and checkbox state where applicable. Checks reduce mistakes. They cannot make inspection and dispatch atomic. Reused controls and changes inside one page can be indistinguishable.
- Password controls reported by the provider are skipped. Detected protected controls and incomplete scans prevent screenshot capture. Images can still include private content. Inspect the original in the send dialog. Avoid sensitive windows entirely.
- Language changes invalidate the preview and return to practice. Only built-in labels are translated. Review external window titles, labels and values in their original language.
- The speech engine runs locally. Microphone activation is explicit. Shortcuts work while the assistant is focused. Spoken commands can be misheard. Anyone nearby can speak during the listening interval. Each external voice permission applies to one reviewed action for up to 30 seconds.
- Model access is optional. A request may contain the user task, control labels, kinds, state, window dimensions, an optional image with control positions and the configured authorization header. Audio is excluded. The chosen service can store, forward or charge for the data. Redirects are disabled. A loopback service may itself use the internet.
- There is no application transcript file, automatic screenshot archive, analytics or persistent key store. In-memory content, operating system diagnostics and other software on the device remain outside this guarantee.
- Avoid payment, deletion, login, messaging, system administration and other consequential workflows. Local name filters are incomplete. Esc cancels pending work in the focused assistant. Already submitted operations cannot be undone by cancellation.

If you find a safety issue, stop using the affected path. Use private vulnerability reporting on the repository if available. Otherwise open a minimal issue requesting a private contact channel. Never attach keys, account details, real task contents, raw logs or unredacted screenshots.

## 中文

程序按当前用户权限运行，不申请管理员权限，不常驻监听，不安装服务，不接管全局键鼠。构建与测试工具独立，测试会启动专用窗口和临时回环模拟服务。

展开选择框会读取符合条件的本机窗口标题。选定后读取该窗口的辅助功能控件。控件名、状态和密码标记由目标程序提供，可能不完整或随时变化。授权和执行之间仍有时间差。程序会复查窗口、进程、控件和勾选状态，但无法排除同一控件复用或页面内容变化。

只在确认内容和接收地址后请求模型。请求可能含任务、控件名、类型、状态、尺寸、可选原始截图及控件位置和所配密钥。使用本地服务也要确认是否转发。程序不会主动把语音、截图或密钥写入历史文件，无法控制操作系统诊断、内存和外部服务的留存。

切换语言会让旧的预览失效，并回到练习窗口。程序只翻译内置文案，请按原文核对外部窗口标题、控件和数据。

周围人声可能触发误操作。请避开隐私、账户、支付、发送、删除和系统管理场景。Esc 只能取消待处理工作。发现问题时停用相关功能，优先使用仓库私密报告渠道。公开讨论中不要贴真实数据、密钥、原始日志和未脱敏图片。
