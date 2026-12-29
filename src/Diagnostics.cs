using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Jixiang
{
    enum ProbeType { Planning, Vision, Dictation }

    // These challenges contain no data from the desktop, editor, microphone or clipboard.
    sealed class Challenge
    {
        public ProbeType Type;
        public Frame TestFrame;
        public string Language,Prompt,Expected;
        public static Challenge Create(ProbeType kind,string lang) {
            var item=new Challenge{Type=kind,Language=lang,TestFrame=new Frame()};
            if(kind==ProbeType.Planning) {
                item.TestFrame.Add(new Item{Key="sample-a",Label="Amber",Kind="check",Checked=false});
                item.TestFrame.Add(new Item{Key="sample-b",Label="Indigo",Kind="check",Checked=false});
                item.Prompt=Ui.Pick("只勾选 Indigo。","Check only Indigo.");
                item.Expected="check";return item;
            }
            if(kind==ProbeType.Dictation) {
                item.Prompt=lang=="en"?"Blue sky today":"今天的天空是蓝色的";
                item.Expected=lang=="en"?"blueskytoday":item.Prompt;return item;
            }
            int n=new Random(Guid.NewGuid().GetHashCode()).Next(2,9);
            item.Expected=n.ToString();
            item.Prompt=Ui.Pick("图中有多少个深色圆形？回答只用一位阿拉伯数字。","How many dark circles are visible? Answer with a single digit.");
            using(var bmp=new Bitmap(384,212))
            using(var g=Graphics.FromImage(bmp))
            using(var mem=new MemoryStream()) {
                g.Clear(Color.White);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                for(int i=0;i<n;i++)g.FillEllipse(Brushes.DarkSlateBlue,23+(i%4)*91,31+(i/4)*87,56,56);
                bmp.Save(mem,ImageFormat.Png);item.TestFrame.Picture=mem.ToArray();
                item.TestFrame.Width=bmp.Width;item.TestFrame.Height=bmp.Height;
            }
            return item;
        }
        public static byte[] Speak(string text,string language) {
            try {
                using(var synth=new SpeechSynthesizer())
                using(var mem=new MemoryStream()) {
                    var v=synth.GetInstalledVoices().FirstOrDefault(p=>p.Enabled && p.VoiceInfo.Culture.TwoLetterISOLanguageName==language);
                    if(v==null)throw new InvalidOperationException();
                    synth.SelectVoice(v.VoiceInfo.Name);
                    synth.SetOutputToWaveStream(mem);synth.Speak(text);synth.SetOutputToNull();
                    return mem.ToArray();
                }
            } catch(Exception) {throw new Notice(Ui.Pick("缺少对应的系统朗读语音，未发送。","Matching system voice unavailable. Nothing sent."));}
        }
        public async Task<bool> Run(Service service,CancellationToken token) {
            token.ThrowIfCancellationRequested();
            if(Type==ProbeType.Dictation) {
                var audio=await Task.Run(()=>Speak(Prompt,Language),token).ConfigureAwait(false);
                try {
                    var value=await Transcription.Send(service,audio,Language,token).ConfigureAwait(false);
                    return Regex.Replace(value,@"[\s\p{P}]","").ToLowerInvariant()==Expected;
                } finally {Array.Clear(audio,0,audio.Length);}
            }
            var result=await Planner.Query(service,TestFrame,Prompt,token).ConfigureAwait(false);
            if(Type==ProbeType.Vision)return result.Answer!=null && result.Answer.Trim()==Expected;
            return result.Steps!=null && result.Steps.Count==1 && result.Steps[0].Verb==Expected && result.Steps[0].Id==2;
        }
        internal Window Confirm(Window owner,Service dest) {
            var view=new Window{Owner=owner,Title=Ui.Pick("确认模型自检","Confirm live test"),FontFamily=owner.FontFamily,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,Width=490,Height=Math.Min(525,SystemParameters.WorkArea.Height-20),
                MinWidth=370,MinHeight=310,FontSize=14,Background=System.Windows.Media.Brushes.White};
            var root=new DockPanel{Margin=new Thickness(21)};
            var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
            var cancel=new Button{Content=Ui.T("取消"),IsCancel=true,IsDefault=true,Padding=new Thickness(15,7,15,7)};
            var go=new Button{Content=Ui.T("仅发送这一次"),Padding=cancel.Padding,Margin=new Thickness(8,0,0,0)};
            go.Click+=(s,e)=>view.DialogResult=true;
            actions.Children.Add(cancel);actions.Children.Add(go);DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
            var body=new StackPanel();
            string sample=Type==ProbeType.Planning?Ui.Pick("两个虚构复选框 · Amber / Indigo","Two fictional checkboxes · Amber / Indigo"):
                Type==ProbeType.Vision?Ui.Pick("随机生成的测试图","Generated test card"):Ui.Pick("系统合成音频","Synthetic speech");
            body.Children.Add(new TextBlock{Text=sample,FontWeight=FontWeights.SemiBold,FontSize=18,TextWrapping=TextWrapping.Wrap});
            body.Children.Add(new TextBlock{Text=Prompt+"\n\n"+dest.Address.AbsoluteUri+"\n"+dest.Model+" · "+
                (dest.Key.Length==0?Ui.T("未填密钥"):Ui.T("附带所填密钥")),Margin=new Thickness(0,12,0,10),TextWrapping=TextWrapping.Wrap});
            if(TestFrame.Picture!=null) {
                var bmp=new System.Windows.Media.Imaging.BitmapImage();
                using(var stream=new MemoryStream(TestFrame.Picture)){
                    bmp.BeginInit();bmp.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bmp.StreamSource=stream;bmp.EndInit();bmp.Freeze();
                }
                body.Children.Add(new System.Windows.Controls.Image{Source=bmp,Height=113});
            }
            body.Children.Add(new TextBlock{Text=Ui.Pick("本次将真实调用所选服务，可能收费。不含桌面内容或麦克风录音，结果不会执行。",
                "This sends a real request and may incur charges. No desktop data or microphone recordings. No action will run."),
                TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,0)});
            root.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            view.Content=root;return view;
        }
    }

    sealed partial class ModelWindow
    {
        readonly string[] results=new string[3];
        readonly string[] labels={Ui.Pick("规划","Plan"),Ui.Pick("看图","Vision"),Ui.Pick("转写","Speech")};
        readonly string[] ids={"CheckPlan","CheckVision","CheckAudio"};
        void ConnectDiagnostics() {
            for(int i=0;i<3;i++) {
                var type=(ProbeType)i;
                Btn(ids[i]).Content=labels[i];
                Btn(ids[i]).Click+=(s,e)=>Probe(type);
            }
        }
        void ClearTests() {
            if(updating||pending!=null)return;
            Array.Clear(results,0,results.Length);
            RefreshTests();
        }
        void RefreshTests() {
            bool voice=editing!=null && editing.Mode==Protocol.Transcription;
            var available=editing!=null && Btn("Fetch").IsEnabled;
            var lines=new List<string>();
            for(int i=0;i<3;i++){
                bool allowed=(i==2)==voice;
                Btn(ids[i]).IsEnabled=allowed&&available;
                if(allowed)lines.Add(labels[i]+" "+(results[i]??Ui.Pick("未测","untested")));
            }
            string declared=null;
            if(editing!=null && advertised!=null)advertised.TryGetValue(model.Text.Trim(),out declared);
            var label=Get<TextBlock>("TestState");
            label.Text=Ui.Pick("服务声明 · ","Reported · ")+(declared??Ui.Pick("未知","unknown"))+"     "+String.Join("    ",lines);
            label.ToolTip=label.Text;
        }
        Dictionary<string,string> advertised;
        async void Probe(ProbeType type) {
            if(pending!=null||editing==null||!Btn(ids[(int)type]).IsEnabled)return;
            var fields=Get<StackPanel>("Fields");
            try {
                CommitEditor();
                var dest=editing.Resolve();
                var challenge=Challenge.Create(type,Book.Options.Recognition);
                if(challenge.Confirm(View,dest).ShowDialog()!=true){Info(Ui.T("已取消，未发送。"));return;}
                if(editing==null || !dest.Same(editing.Resolve()) || challenge.Language!=Book.Options.Recognition) {
                    Info(Ui.Pick("配置已改变，请重新核对。","Settings changed. Review again."));return;
                }
                var cts=pending=new CancellationTokenSource();
                cts.CancelAfter(40000);
                fields.IsEnabled=remember.IsEnabled=Btn("Save").IsEnabled=false;
                Info(Ui.Pick("正在自检，关闭设置可停止等待。","Testing. Close settings to stop waiting."));
                var watch=Stopwatch.StartNew();
                bool ok=await challenge.Run(dest,cts.Token);
                if(closed)return;
                cts.Token.ThrowIfCancellationRequested();
                results[(int)type]=(ok?Ui.Pick("通过","passed"):Ui.Pick("不匹配","mismatch"))+" "+watch.ElapsedMilliseconds+" ms";
                Info(ok?Ui.Pick("仅此项样例通过，未执行操作。","This sample passed. No action was executed."):
                    Ui.Pick("样例结果不匹配。请核对模型能力或响应格式。","Sample mismatch. Check model capability and response format."),!ok);
            } catch(Exception e) {
                if(!closed) {
                    results[(int)type]=Ui.Pick("未通过","failed");
                    Info(e is Notice?e.Message:e is OperationCanceledException?Ui.T("等待超时，未自动重试。"):Ui.T("请检查模型设置。"),true);
                }
            } finally {
                if(pending!=null){pending.Dispose();pending=null;}
                if(!closed){fields.IsEnabled=remember.IsEnabled=Btn("Save").IsEnabled=true;RefreshTests();}
            }
        }
    }
}
