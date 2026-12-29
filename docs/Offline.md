# Offline speech packs · 离线语音包

[English home](../README.md) · [中文首页](../README.zh-CN.md)

Windows speech remains the default. This optional setup is for Windows x64. The source archive contains no runtime or model. Read the terms for each component before installing. Use a folder that only you can modify.

1. Create `offline-speech` beside the application executable. From the [sherpa-onnx-core 2.0.4 files](https://pypi.org/project/sherpa-onnx-core/2.0.4/#files), open `sherpa_onnx_core-2.0.4-py3-none-win_amd64.whl` as a ZIP. Copy only the two runtime DLLs listed below from `sherpa_onnx/lib`. Python installation is unnecessary.
2. Choose one or both archives from [sherpa-onnx ASR models](https://github.com/k2-fsa/sherpa-onnx/releases/tag/asr-models). For SenseVoiceSmall use `sherpa-onnx-sense-voice-zh-en-ja-ko-yue-int8-2024-07-17.tar.bz2`. For Whisper tiny use `sherpa-onnx-whisper-tiny.tar.bz2`. Copy the indicated files directly into the same folder, without subfolders. Keep the license notices with your local installation.
3. Compare the SHA-256 values below, for example with `Get-FileHash .\offline-speech\*` in PowerShell. The dropdown checks file presence. The application verifies the required files before loading on use. If a file is missing, modified or incompatible, switch to Windows or type a command. There is no fallback upload.
4. Choose **Speech & devices**, select a recognition language and local engine, then choose **Run sample** before applying. The sample uses synthetic speech. Compare its expected and actual text. A nonempty result can be a mismatch. Only **Test mic · 5 s** starts the microphone here. F8 starts and finishes a clip, up to 15 seconds. In hold mode release F8 to preview. Esc cancels. SenseVoice uses automatic language detection. Whisper uses the selected language. Optional engines always preview commands. Use **Dictate** for a draft. A separately assigned transcription model changes that button to **AI dictation** and requires send approval.
5. To check a build without a microphone, place the pack under `out` and run `build.cmd out test`. With matching synthesis voices, the runner prints sample comparisons. A returned transcript can be wrong even when loading works. Inspect each MATCH or MISMATCH.

Windows 是默认引擎。下列步骤适用于 Windows x64。源码包不含运行库和权重。请阅读各组件的使用条款，使用仅自己可修改的目录。

1. 在程序旁新建 `offline-speech`。从上方 PyPI 链接下载指定版本的 Windows x64 轮子包，当作 ZIP 打开。从 `sherpa_onnx/lib` 仅取下表中的两个运行库，无需安装 Python。
2. 从上方模型发布页选装 SenseVoiceSmall、Whisper tiny 或两者。压缩包全名见英文第 2 步。把下表对应文件直接放入同一目录，不保留子目录。请保留对应许可文件。
3. 用 PowerShell 的 `Get-FileHash .\offline-speech\*` 核对摘要。下拉列表只检查文件是否存在，使用时程序会先校验文件。缺失、校验失败或无法加载时，改选 Windows 或打字。失败不会自动上传。
4. 打开「语音与设备」，选择识别语言和本地引擎，先「无麦演练」再应用。演练对照合成短句与识别文字，有输出也可能不符。此处只有点「试说 5 秒」才打开麦克风。按 F8 开始，再按结束，最长 15 秒。按住模式松开即预览，Esc 放弃。SenseVoice 自动判断语言，Whisper 使用选定语言。离线模型的口令只预览。「自由听写」只填入草稿。单独分配转写模型后按钮变为「模型听写」，发送前需另行确认。
5. 测试时把离线包放入 `out`，再执行 `build.cmd out test`。若有对应系统合成音色，程序会比较合成样本，无需麦克风。能输出文字也可能听错，请分别查看 MATCH 和 MISMATCH。

| Component / 组件 | File / 文件 | SHA-256 |
| --- | --- | --- |
| Runtime / 运行库 | `onnxruntime.dll` | `7F66F939A881BAF4F46A2216496798EDF4A1429878B646D12674AA62F27D8A25` |
| Runtime / 运行库 | `sherpa-onnx-c-api.dll` | `ED3560D8ABD22766F97C873C00E51701FA92BE2A2B9A20646E21A8CDE681FB6A` |
| SenseVoiceSmall | `model.int8.onnx` | `C71F0CE00BEC95B07744E116345E33D8CBBE08CEF896382CF907BF4B51A2CD51` |
| SenseVoiceSmall | `tokens.txt` | `F449EB28DC567533D7FA59BE34E2ABCA8784F771850C78A47FB731A31429A1DC` |
| Whisper tiny | `tiny-encoder.int8.onnx` | `D24FB083AE3B1041FC24E97971D60E280C9342201FBB67B0AB428A8B4A51A434` |
| Whisper tiny | `tiny-decoder.int8.onnx` | `D2FECE8DD42771F1DF975C6C0445770D0C292BF7547C2CAE04A6C0CC57540925` |
| Whisper tiny | `tiny-tokens.txt` | `B34B360DBB493E781E479794586D661700670D65564001F23024971D1F2FA126` |

[Runtime source](https://github.com/k2-fsa/sherpa-onnx/tree/v2.0.4) · [ONNX Runtime](https://github.com/microsoft/onnxruntime) · [SenseVoiceSmall model terms](https://huggingface.co/FunAudioLLM/SenseVoiceSmall/blob/main/MODEL_LICENSE.md) · [Whisper license](https://github.com/openai/whisper/blob/main/LICENSE)
