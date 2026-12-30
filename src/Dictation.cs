using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Threading;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace Jixiang
{
    // A single bounded waveIn buffer, with no disk-backed recording or audio callback.
    sealed class AudioClip : IDisposable
    {
        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct Format {
            public ushort Type,Channels;
            public uint Rate,ByteRate;
            public ushort Align,Bits,Extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Header {
            public IntPtr Data;
            public uint Size,Used;
            public IntPtr User;
            public uint Flags,Loops;
            public IntPtr Next,Reserved;
        }
        [DllImport("winmm.dll")]static extern uint waveInOpen(out IntPtr device,uint id,ref Format f,IntPtr cb,IntPtr instance,uint flags);
        [DllImport("winmm.dll")]static extern uint waveInPrepareHeader(IntPtr device,IntPtr h,uint size);
        [DllImport("winmm.dll")]static extern uint waveInAddBuffer(IntPtr device,IntPtr h,uint size);
        [DllImport("winmm.dll")]static extern uint waveInStart(IntPtr device);
        [DllImport("winmm.dll")]static extern uint waveInReset(IntPtr device);
        [DllImport("winmm.dll")]static extern uint waveInUnprepareHeader(IntPtr device,IntPtr h,uint size);
        [DllImport("winmm.dll")]static extern uint waveInClose(IntPtr device);
        [StructLayout(LayoutKind.Explicit,Size=12)]
        struct Position { [FieldOffset(0)]public uint Type;[FieldOffset(4)]public uint Offset; }
        [DllImport("winmm.dll")]static extern uint waveInGetPosition(IntPtr h,ref Position value,uint size);
        public int Peak() {
            var pos=new Position{Type=4};
            if(device==IntPtr.Zero || waveInGetPosition(device,ref pos,12)!=0 || pos.Type!=4)return -1;
            int end=(int)Math.Min(Limit,pos.Offset)&~1,peak=0;
            for(int i=Math.Max(0,end-7200);i<end;i+=2)peak=Math.Max(peak,Math.Abs((int)Marshal.ReadInt16(data,i)));
            return peak*100/32768;
        }
        const int Limit=32000*15;
        readonly uint size=(uint)Marshal.SizeOf(typeof(Header));
        IntPtr device,header,data;
        bool prepared;
        static void Check(uint code) {
            if(code!=0)throw VoiceCheck.Device(code);
        }
        public AudioClip(int seconds=15) {
            if(seconds<1 || seconds>15)throw new ArgumentOutOfRangeException();
            if(VoiceCheck.Denied())throw VoiceCheck.Device(0x80070005);
            try {
                var fmt=new Format{Type=1,Channels=1,Rate=16000,ByteRate=32000,Align=2,Bits=16};
                Check(waveInOpen(out device,UInt32.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
                data=Marshal.AllocHGlobal(Limit);Marshal.Copy(new byte[Limit],0,data,Limit);
                header=Marshal.AllocHGlobal((int)size);
                Marshal.StructureToPtr(new Header{Data=data,Size=(uint)(32000*seconds)},header,false);
                Check(waveInPrepareHeader(device,header,size));prepared=true;
                Check(waveInAddBuffer(device,header,size));
                Check(waveInStart(device));
            } catch {Dispose();throw;}
        }
        public static byte[] Wave(byte[] pcm) {
            if(pcm==null || pcm.Length<6400 || pcm.Length>Limit || pcm.Length%2!=0)
                throw new Notice(Ui.Pick("录音太短或格式无效，请重试。","The clip is too short or invalid. Try again."));
            using(var mem=new MemoryStream())
            using(var writer=new BinaryWriter(mem)) {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+pcm.Length);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);
                writer.Write((short)1);writer.Write((short)1);writer.Write(16000);writer.Write(32000);
                writer.Write((short)2);writer.Write((short)16);writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(pcm.Length);writer.Write(pcm);writer.Flush();
                return mem.ToArray();
            }
        }
        public byte[] Finish() {
            Check(waveInReset(device));
            var h=(Header)Marshal.PtrToStructure(header,typeof(Header));
            if(h.Used>Limit)throw new InvalidDataException();
            var pcm=new byte[h.Used];
            Marshal.Copy(data,pcm,0,pcm.Length);
            try{return Wave(pcm);}finally{Array.Clear(pcm,0,pcm.Length);}
        }
        public void Dispose() {
            if(device!=IntPtr.Zero) {
                waveInReset(device);
                if(prepared && waveInUnprepareHeader(device,header,size)!=0)return;
                waveInClose(device);device=IntPtr.Zero;
            }
            if(header!=IntPtr.Zero){Marshal.FreeHGlobal(header);header=IntPtr.Zero;}
            if(data!=IntPtr.Zero){Marshal.Copy(new byte[Limit],0,data,Limit);Marshal.FreeHGlobal(data);data=IntPtr.Zero;}
        }
    }

    static class Transcription
    {
        public static async Task<string> Send(Service service,byte[] wave,string language,CancellationToken token) {
            if(service.Mode!=Protocol.Transcription || (language!="zh" && language!="en"))
                throw new Notice(Ui.Pick("请指定语音转写协议。","Choose the audio transcription protocol."));
            using(var parts=new MultipartFormDataContent()) {
                var clip=new ByteArrayContent(wave);
                clip.Headers.ContentType=new MediaTypeHeaderValue("audio/wav");
                parts.Add(clip,"file","dictation.wav");
                parts.Add(new StringContent(service.Model),"model");
                parts.Add(new StringContent(language),"language");
                parts.Add(new StringContent("json"),"response_format");
                string raw=await Transport.Send(service,service.Address,parts,token).ConfigureAwait(false);
                try {
                    var response=(Map)new JavaScriptSerializer{RecursionLimit=12,MaxJsonLength=65536}.DeserializeObject(raw);
                    if(response.ContainsKey("error"))throw new FormatException();
                    string value=((string)response["text"]).Trim();
                    if(value.Length==0 || value.Length>650 || service.EchoesKey(value) ||
                        Regex.IsMatch(value,@"(?i)[\p{Cf}\p{Cc}]|https?://|bearer\s|api[_ -]?key|traceback|stack trace|(?:\d{1,3}\.){3}\d{1,3}"))throw new FormatException();
                    return value;
                } catch(Exception) {throw new Notice(Ui.Pick("没有可用的听写结果，请重试。","No usable transcript. Try again."));}
            }
        }
    }

    sealed partial class Shell
    {
        bool nativeCapture,nativeDictate;
        void StartNative(bool dictate,bool hold) {
            if(!LocalSpeech.Present(profiles.Options.Engine)) {
                Status(Ui.Pick("未找到离线语音包，请在语音与设备中切换引擎。","Missing offline pack. Switch engines under Speech & devices."),true);return;
            }
            try {
                recording=new AudioClip();nativeCapture=true;nativeDictate=dictate;holding=hold;busy=true;
                recordingTimer.Tick+=RecordingLimit;recordingTimer.Start();State();
                Status(hold?Ui.Pick("本地收音 · 松开 F8 预览，Esc 放弃。","Local audio · Release F8 to preview. Esc discards."):
                    Ui.Pick("本地收音 · 最长 15 秒。再次按 F8 结束，Esc 放弃。","Local audio · 15 seconds max. F8 to finish. Esc discards."));
            } catch(Exception e){CancelRecording();State();Error(e);}
        }
        async void FinishNative() {
            if(!nativeCapture || recording==null)return;
            byte[] data=null;
            bool dictate=nativeDictate;
            int kind=profiles.Options.Engine;
            string language=profiles.Options.Recognition;
            try {data=recording.Finish();}
            catch(Exception ex){Error(ex);return;}
            finally {CancelRecording();State();}
            var token=Begin();
            Status(Ui.Pick("正在本机识别 · Esc 取消","Recognizing locally · Esc to cancel"));
            string text=null;
            try {
                text=await Task.Run(()=>LocalSpeech.Recognize(kind,language,data,token));
                token.ThrowIfCancellationRequested();
            } catch(OperationCanceledException){return;}catch(Exception e){if(!token.IsCancellationRequested)Error(e);return;}
            finally {Array.Clear(data,0,data.Length);Finish();}
            if(!closed && !token.IsCancellationRequested)PreviewTranscript(text,dictate);
        }
        internal void PreviewTranscript(string text,bool dictate) {
            if(dictate){PutDictation(text);return;}
            var phrase=text.Trim().TrimEnd('.','。','!','！');
            if(CorrectChoice(phrase))return;
            if(Voice.StopWord(phrase) || SpeechCorrection.IsUncertain(phrase)) {
                Cancel(Ui.Pick("已停止。请重新说完整口令。","Stopped. Repeat the complete command."));return;
            }
            Input.Text=phrase;Preview();
        }
        AudioClip recording;
        readonly DispatcherTimer recordingTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
        void RecordingLimit(object sender,EventArgs args) {if(recording!=null)Dictate();}
        void CancelRecording() {
            if(recording==null)return;
            recordingTimer.Stop();recordingTimer.Tick-=RecordingLimit;
            recording.Dispose();recording=null;busy=false;nativeCapture=false;nativeDictate=false;holding=false;
        }
        internal Window ReviewAudio(Service dest,int seconds) {
            var text=Ui.Pick("接收地址和模型","Endpoint and model")+"\n"+dest.Address.AbsoluteUri+"\n"+dest.Model+
                "\n\n"+seconds+Ui.Pick(" 秒录音 · 不含窗口和截图"," seconds of audio · No controls or screenshot")+
                "\n"+(dest.Key.Length==0?Ui.T("未填密钥"):Ui.T("附带所填密钥"))+
                Ui.Pick("\n服务可能保留录音或收费。听写只生成临时草稿。",
                        "\nThe service may keep recordings or charge fees. The transcript becomes a temporary draft.");
            return ReviewVoice(text,Ui.Pick("确认发送录音","Review audio"),Ui.T("仅发送这一次"));
        }
        async void Dictate() {
            if(nativeCapture){FinishNative();return;}
            var dest=guiding?null:profiles.Dictation();
            if(dest==null){Listen(true);return;}
            if(recording==null) {
                if(busy || speech!=null || preparing || !View.IsActive)return;
                ResetPlan();
                try {
                    recording=new AudioClip();busy=true;
                    recordingTimer.Tick+=RecordingLimit;recordingTimer.Start();
                    State();
                    Status(Ui.Pick("正在录音 · 最长 15 秒。结束后核对，Esc 放弃。","Recording · Up to 15 seconds. Finish to review. Esc discards."));
                } catch(Exception e){CancelRecording();State();Error(e);}
                return;
            }
            byte[] data=null;
            try {data=recording.Finish();}
            catch(Exception e){Error(e);return;}
            finally {CancelRecording();State();}
            try {
                string lang=profiles.Options.Recognition;
                var book=profiles;
                if(ReviewAudio(dest,(int)Math.Ceiling((data.Length-44)/32000.0)).ShowDialog()!=true) {
                    Status(Ui.T("已取消，未发送。"));return;
                }
                if(guiding || book!=profiles || lang!=profiles.Options.Recognition || !dest.Same(profiles.Dictation())) {
                    Status(Ui.Pick("配置已改变，请重新核对。","Settings changed. Review again."));return;
                }
                var token=Begin();
                Status(Ui.Pick("正在转写 · Esc 取消","Transcribing · Esc to cancel"));
                try {
                    var result=await Transcription.Send(dest,data,lang,token);
                    token.ThrowIfCancellationRequested();
                    if(book==profiles && lang==profiles.Options.Recognition && dest.Same(profiles.Dictation()))PutDictation(result);
                } catch(OperationCanceledException){} catch(Exception e){Error(e);}
                finally {Finish();}
            } finally {Array.Clear(data,0,data.Length);}
        }
    }
}
