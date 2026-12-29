using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Speech.AudioFormat;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Jixiang
{
    sealed class SpeechTime
    {
        public long Verify,Load,Display;
        public readonly List<long> Decode=new List<long>(),Memory=new List<long>();
        public void Sample(long milliseconds) {
            Decode.Add(milliseconds);
            using(var proc=Process.GetCurrentProcess())Memory.Add(proc.WorkingSet64/1048576);
        }
        public override string ToString() {
            return Ui.Pick("校验 / 加载 / 推理 / 显示   ","Verify / load / decode / display   ")+
                Verify+" / "+Load+" / "+Decode.Last()+" / "+Display+" ms   ·   "+Memory.Last()+" MiB";
        }
    }

    static class VoiceCheck
    {
        internal static Notice Device(uint code) {
            if(code==0x80070005)return new Notice(Ui.Pick("麦克风权限被拒绝。请检查 Windows 麦克风隐私设置。","Microphone access denied. Check Windows microphone privacy settings."));
            if(code==2 || code==3 || code==6)return new Notice(Ui.Pick("未找到输入设备。请连接麦克风并选为默认输入。","No input device. Connect a microphone and select it as the default input."));
            if(code==4)return new Notice(Ui.Pick("麦克风正忙。请关闭占用它的应用。","Microphone busy. Close the app using it."));
            return new Notice(Ui.Pick("无法录音。请检查默认设备、格式和麦克风权限。","Cannot record. Check the default input, format and microphone permission."));
        }
        public static bool Denied() {
            try {
                const string prefix="Windows.Devices.Enumeration.",tail=", Windows, ContentType=WindowsRuntime";
                var api=Type.GetType(prefix+"DeviceAccessInformation"+tail,true);
                var device=Type.GetType(prefix+"DeviceClass"+tail,true);
                var access=api.GetMethod("CreateFromDeviceClass").Invoke(null,new[]{Enum.Parse(device,"AudioCapture")});
                return api.GetProperty("CurrentStatus").GetValue(access,null).ToString().StartsWith("Denied",StringComparison.Ordinal);
            } catch(Exception){return false;} // The recording API remains authoritative.
        }
        internal static void Audible(byte[] data) {
            int loud=0;
            for(int i=44;i+1<data.Length;i+=2)
                if(Math.Abs((int)BitConverter.ToInt16(data,i))>=120 && ++loud>=80)return;
            throw new Notice(Ui.Pick("未检测到声音。请检查静音和输入音量。","No sound. Check mute and the input level."));
        }
        internal static bool Present(int kind,string lang) {
            return kind==0?SpeechRecognitionEngine.InstalledRecognizers().Any(r=>r.Culture.TwoLetterISOLanguageName==lang):LocalSpeech.Present(kind);
        }
        internal static string Readiness(int kind,string lang,bool tested) {
            try {
                if(!Present(kind,lang))return Ui.Pick("需安装 · 可直接打字，或选择其他本地引擎。","Install required · Type or select another local engine.");
                if(!tested)return Ui.Pick("待检查 · 无麦演练可验证所选引擎。","Unchecked · Run the sample to test this engine.");
                return kind==0?Ui.Pick("可用 · 本地听写已验证。实时口令需另行授权。","Available · Local dictation tested. Live commands require separate permission."):
                    Ui.Pick("仅预览 · 本地听写和指令，不支持实时授权。","Preview only · Local dictation and commands. No live grants.");
            } catch(Exception){return Failed;}
        }
        public static string Failed {get{return Ui.Pick("检查失败 · 请切换引擎或检查离线包。","Check failed · Switch engines or check the pack.");}}
        internal static string Phrase(string lang){return lang=="zh"?"今天的天空是蓝色的":"The sky is blue today";}
        internal static byte[] Sample(string lang) {
            using(var synth=new SpeechSynthesizer())
            using(var audio=new MemoryStream()) {
                var voice=synth.GetInstalledVoices().FirstOrDefault(v=>v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName==lang);
                if(voice==null)throw new Notice(Ui.Pick("无对应的合成语音。可以选择试说。","No matching synthesis voice. You can try the microphone."));
                synth.SelectVoice(voice.VoiceInfo.Name);
                synth.SetOutputToAudioStream(audio,new SpeechAudioFormatInfo(16000,AudioBitsPerSample.Sixteen,AudioChannel.Mono));
                synth.Speak(Phrase(lang));synth.SetOutputToNull();
                return AudioClip.Wave(audio.ToArray());
            }
        }
        internal static string Decode(int engine,string lang,byte[] data,CancellationToken ct,SpeechTime stats,Frame commands=null) {
            ct.ThrowIfCancellationRequested();Audible(data);
            if(engine!=0)return LocalSpeech.Recognize(engine,lang,data,ct,stats);
            var clock=Stopwatch.StartNew();
            using(var worker=Voice.Create(commands??new Frame(),commands==null,new Preferences{Language=lang}))
            using(var audio=new MemoryStream(data)) {
                worker.SetInputToWaveStream(audio);
                stats.Load=clock.ElapsedMilliseconds;clock.Restart();ct.ThrowIfCancellationRequested();
                var result=worker.Recognize(TimeSpan.FromSeconds(5));
                ct.ThrowIfCancellationRequested();
                if(result==null||String.IsNullOrWhiteSpace(result.Text)||(commands!=null && result.Confidence<0.62f))
                    throw new Notice(Ui.Pick("没有听清，请再说一次。","Not clear. Try speaking again."));
                stats.Sample(clock.ElapsedMilliseconds);
                return result.Text;
            }
        }
    }

    sealed partial class Workshop
    {
        readonly TextBlock ready=Label("",14),metrics=Label("",12);
        readonly TextBox heard=Edit(650,64);
        readonly ComboBox keys=new ComboBox{Height=36,VerticalContentAlignment=VerticalAlignment.Center};
        readonly ComboBox mode=new ComboBox{Height=36,VerticalContentAlignment=VerticalAlignment.Center};
        Button sampleButton,recordButton,stopButton;
        AudioClip trial;
        CancellationTokenSource checking;
        void Shortcuts(StackPanel page) {
            page.Children.Add(Label(T("当前窗口快捷键 · 试验功能","Current window shortcut · Experimental"),16));
            keys.ItemsSource=new[]{T("关闭 · 窗口内使用 F8","Off · Use F8 inside the app"),"Ctrl + Alt + J","Ctrl + Alt + K","Ctrl + Alt + L"};
            keys.SelectedIndex=options.Shortcut;page.Children.Add(keys);
            page.Children.Add(Label(T("按下后","On press"),16));
            mode.ItemsSource=new[]{T("仅标记控件 · 不开麦","Show numbers · No microphone"),T("语音指路 · 只读","Spoken guidance · Read only"),T("本地听写 · 先看草稿","Local dictation · Review draft first"),T("使用现有草稿 · 不开麦","Use current draft · No microphone")};
            mode.SelectedIndex=options.QuickMode;page.Children.Add(mode);
            page.Children.Add(Label(T("语音模式最多听 10 秒。再按结束，切换窗口取消。仅在本机识别。","Voice modes listen for up to 10 seconds. Press again to finish or switch windows to cancel. Recognition stays local.")));
            page.Children.Add(Label(T("仅标准空白单行框可用 Ctrl + Alt + Enter 确认一次写入。其他情况请在「草稿」中核对或复制。","Only a blank, standard single-line field accepts Ctrl + Alt + Enter to confirm one write. Otherwise use Draft to review or copy.")));
            page.Children.Add(Button(T("关闭快捷键，保留 F8","Turn off shortcut, keep F8"),()=>{keys.SelectedIndex=0;mode.SelectedIndex=0;}));
        }
        string LanguageCode {get{return Language.SelectedIndex==0?(Ui.English?"en":"zh"):Language.SelectedIndex==1?"zh":"en";}}
        void TrialState(bool active) {
            sampleButton.IsEnabled=recordButton.IsEnabled=!active;
            stopButton.IsEnabled=active;
        }
        internal void CancelTrial() {
            if(checking!=null){checking.Cancel();checking=null;}
            if(trial!=null){trial.Dispose();trial=null;}
            TrialState(false);heard.Clear();metrics.Text="";
            ready.Text=VoiceCheck.Readiness(Engine.SelectedIndex,LanguageCode,false);
        }
        void AddTrials(StackPanel speech) {
            ready.Foreground=Paint("#126358");speech.Children.Add(ready);
            var row=new WrapPanel();
            sampleButton=Button(T("无麦演练","Run sample"),()=>Trial(false),true);
            recordButton=Button(T("试说 5 秒","Test mic · 5 s"),()=>Trial(true));
            stopButton=Button(T("停止并清除","Stop and clear"),CancelTrial);
            row.Children.Add(sampleButton);row.Children.Add(recordButton);row.Children.Add(stopButton);speech.Children.Add(row);
            heard.IsReadOnly=true;heard.Margin=new Thickness(0,9,0,0);heard.IsUndoEnabled=false;
            speech.Children.Add(heard);speech.Children.Add(metrics);
            speech.Children.Add(Label(T("试说只在本机生成临时文字，不执行指令。离线包请按 Offline.md 放入程序旁的 offline-speech 文件夹。","Tests only produce temporary local text. For optional packs see Offline.md and the offline-speech folder beside the app."),13));
            Language.SelectionChanged+=(s,e)=>CancelTrial();Engine.SelectionChanged+=(s,e)=>CancelTrial();
            Tabs.SelectionChanged+=(s,e)=>{if(e.Source==Tabs)CancelTrial();};
            View.Deactivated+=(s,e)=>{if(checking!=null)CancelTrial();};
            View.Closing+=(s,e)=>CancelTrial();
            CancelTrial();
        }
        internal bool TrialComplete {get{return checking==null && !String.IsNullOrWhiteSpace(heard.Text) && metrics.Text.Contains("MiB");}}
        internal async void Trial(bool mic) {
            if(checking!=null || (mic && !View.IsActive))return;
            CancelTrial();
            int kind=Engine.SelectedIndex;string lang=LanguageCode;
            var source=new CancellationTokenSource();checking=source;var ct=source.Token;
            byte[] data=null;var stats=new SpeechTime();
            try {
                if(!VoiceCheck.Present(kind,lang))return;
                TrialState(true);
                if(mic) {
                    trial=new AudioClip(5);
                    ready.Text=T("正在试说 · 5 秒内自动结束","Listening · Stops after 5 seconds");
                    var until=Stopwatch.StartNew();
                    do{
                        await Task.Delay(125,ct);ct.ThrowIfCancellationRequested();
                        int peak=trial.Peak();
                        metrics.Text=peak<0?T("未提供音量","Level unavailable"):T("输入峰值 ","Input peak ")+peak+"%";
                    }while(until.ElapsedMilliseconds<5000);
                    try {data=trial.Finish();}finally{trial.Dispose();trial=null;}
                } else {
                    ready.Text=T("合成演练 · 未开麦","Synthetic sample · Mic off");
                    data=await Task.Run(()=>VoiceCheck.Sample(lang),ct);
                }
                ct.ThrowIfCancellationRequested();
                ready.Text=T("正在本机识别 · 麦克风已关闭","Recognizing locally · Microphone off");
                string result=await Task.Run(()=>VoiceCheck.Decode(kind,lang,data,ct,stats),ct);
                ct.ThrowIfCancellationRequested();
                var sw=Stopwatch.StartNew();heard.Text=result;
                ready.Text=mic?T("试说结果 · 请核对文字","Mic result · Review the text"):
                    Revision.SampleResult(VoiceCheck.Phrase(lang),result);
                await View.Dispatcher.InvokeAsync(()=>heard.UpdateLayout(),DispatcherPriority.Render,ct);
                ct.ThrowIfCancellationRequested();
                stats.Display=sw.ElapsedMilliseconds;
                metrics.Text=(mic?T("试说","Mic test"):T("样句   ","Sample   ")+VoiceCheck.Phrase(lang))+"\n"+stats;
            } catch(OperationCanceledException){}catch(Exception ex){
                if(checking==source)ready.Text=ex is Notice?T("检查失败 · ","Check failed · ")+ex.Message:VoiceCheck.Failed;
            } finally {
                if(data!=null)Array.Clear(data,0,data.Length);
                if(checking==source){checking=null;TrialState(false);stopButton.IsEnabled=heard.Text.Length>0;}
                source.Dispose();
            }
        }
    }
}
