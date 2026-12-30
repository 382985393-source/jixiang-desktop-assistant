# 即象AI桌面助手 · 本页指引 / Jixiang AI Desktop Assistant · Page guide

**1.0.0-rc.5 · Optional pilot / 独立可选试点**

## English

1. Review the seven files in the source archive's `extension` directory. In a separate test profile, use **Load unpacked** on the browser's extensions page if your policy permits local development extensions. Select the directory containing `manifest.json`. If blocked, keep using the desktop control list. Leave system protections in place.
2. Open an ordinary HTTP or HTTPS page with fictional content. Avoid sensitive pages. Click the extension action. It uses `activeTab` and `scripting` for a user-initiated scan in the top frame. No setup in the Windows app is needed. Select **中文** or **English** in the popup.
3. Filter by visible text, section or exact number such as `#1`. A row shows its original number, visible label, role and an available section label. Select a row to mark one control. Only the highlight is added to the page. The page can detect the temporary marker. Perform the task yourself.
4. Choose **End** or close the popup. The guide drops its list and mark on disconnect, page changes, tab hiding, scroll, resize, navigation or 45 seconds. Reopen the popup to start over. The browser manages the underlying tab permission separately. A site can change between checks.
5. To remove the pilot, close it and remove the unpacked extension in the test profile. The desktop app works separately. To check this, open the practice list and try **Guide me** with the two-step sample.

The filter uses only visible text on buttons and selected ARIA roles, with optional section labels. It does not read field values, cross frames, submit, type, store a history, use a clipboard, contact a server or connect to the assistant. It skips password and some payment indicators. Detection is incomplete. It can miss icon-only controls, shadow DOM, cropped items and custom widgets. If a dynamic page invalidates the list, reopen only after it settles.

## 中文

1. 核对源码压缩包中 `extension` 目录的七个文件。仅在允许本地开发扩展的独立测试配置中，使用浏览器扩展管理页的「加载已解压的扩展」，选择含 `manifest.json` 的目录。若被拦截，继续使用桌面控件列表，保留系统保护。
2. 在普通 HTTP 或 HTTPS 网页使用虚构资料，避开敏感页面。点扩展图标后，扩展才使用 `activeTab` 和 `scripting` 读取本页顶层控件。无须在桌面端配置。弹窗内可切换中文和英文。
3. 按可见文字、区域或完整编号（如 `#1`）筛选。每行保留原编号、可见标签、角色及可用的区域标签。选中一行只会标记对应控件。网页能察觉临时标记。操作由你自己完成。
4. 点「结束」或关弹窗。连接断开、页面变化、标签页隐藏、滚动、缩放、导航或满 45 秒后，指引清除列表和标记。需要时重新点图标。浏览器独立管理标签页权限。相邻两次核对之间页面仍可能改变。
5. 用完可关弹窗，在测试配置的扩展管理页移除它。桌面端独立可用。可在练习清单中点「教我做」，用两步示例核对。

筛选仅涉及按钮和部分 ARIA 角色的可见文字及所在区域标签。扩展不读表单值、不跨框架、不填写、不提交、不记录历史，不使用剪贴板、不联网、不连接桌面程序。会跳过带密码及部分支付标记的页面，无法自动识别全部敏感场景。纯图标、影子 DOM、裁切控件、自绘组件可能缺失。动态页面导致列表失效时，等页面稳定后再重新打开。
