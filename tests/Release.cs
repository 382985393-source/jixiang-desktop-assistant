using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Jixiang
{
    static partial class Tests
    {
        static void Gate(int n,bool ok) {
            Check(ok,"R"+n.ToString("00")+(Ui.English?"-en":"-zh-CN"));
        }
        static void ReleaseCases() {
            var p=new Preferences();
            var app=(AssemblyInformationalVersionAttribute)Assembly.GetExecutingAssembly()
                .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute),false).Single();
            Gate(1,app.InformationalVersion=="1.0.0-rc.5" && Ui.T("即象AI桌面助手")==Ui.Pick("即象AI桌面助手","Jixiang AI Desktop Assistant"));
            Gate(2,p.Engine==0 && p.Shortcut==0 && p.QuickMode==0 &&
                VoiceCheck.Readiness(1,"en",false).Contains(LocalSpeech.Present(1)?Ui.Pick("待检查","Unchecked"):Ui.Pick("需安装","Install")) &&
                VoiceCheck.Readiness(0,"en",false).Length>0);
            var silent=AudioClip.Wave(new byte[8000]);
            Gate(3,Blocked(()=>VoiceCheck.Audible(silent)) && VoiceCheck.Device(0x80070005).Message!=VoiceCheck.Device(6).Message &&
                VoiceCheck.Device(4).Message!=VoiceCheck.Device(0x80070005).Message &&
                Blocked(()=>LocalSpeech.Recognize(3,"zh",silent,CancellationToken.None)));
            Gate(4,(Shortcut.Flags&0x4000)!=0 && Blocked(()=>new Preferences{Shortcut=4}.Validate()));
            Gate(5,Desktop.Inspect(IntPtr.Zero)==null && Desktop.Excluded("PasswordManager","Work") &&
                Desktop.Excluded("editor","Log in") && new Preferences{Exclusions="calc.exe"}.Excludes("CALC"));
            var frame=StateFrame();
            var label=Ui.Pick("筛选","Filter");
            frame.ById(5).Label=label;frame.Add(new Item{Key="f",Kind="click",Label=label});
            var found=Hints.Locate(frame,Ui.Pick("筛选在哪里？","Where is Filter?"));
            var pin=Hints.Pin(new Rect(845,640,32,22),850,650);
            Gate(6,found.Length==2 && found[0].Id==5 && found[1].Id==6 && pin.X==812 && pin.Y==626 &&
                (Overlay.Ignore&0x08000020)==0x08000020 && frame.Picture==null);
            for(int i=0;i<50;i++)frame.Add(new Item{Key="i"+i,Label="Option"+i,Kind="click"});
            string examples=Hints.Examples(frame,!Ui.English);
            Gate(7,!Hints.FindPhrases(frame,true).Any(x=>x.Contains("Option49")) &&
                !examples.Contains("Option49") && examples.Split('·').Length==3 && Hints.Locate(frame,"stop").Length==0);
            var draft=new DraftText();
            string text=Ui.Pick("点击发送","click send");
            draft.Set(p,text);draft.Edit("sample");draft.Restore();bool kept=draft.Text==text;draft.Clear();
            Gate(8,kept && !draft.HasText && draft.Original==null);
            var ct=CancellationToken.None;
            int sent=0;
            foreach(string before in new[]{" ","previous",null})
                Reject(()=>Desktop.SendOnce(new Attempt(),()=>before,()=>true,()=>sent++,ct),"nonempty or unreadable");
            bool bound=true;
            Gate(9,!Desktop.SingleLine("RichEdit",1) && !Desktop.SingleLine("Edit",4) && !Desktop.SingleLine("Edit",32) &&
                !Desktop.SingleLine("Edit",0x800) && Blocked(()=>Desktop.SendOnce(new Attempt(),()=>{bound=false;return "";},()=>bound,()=>sent++,ct)) && sent==0);
            var once=new Attempt();string field="";
            Action write=()=>Desktop.SendOnce(once,()=>"",()=>true,()=>{field=text;sent++;},ct);
            write();try{write();}catch(OperationCanceledException){}
            Gate(10,Desktop.SingleLine("Edit",0x40000000) && once.Sent && field==text && sent==1);
            var partial=new Attempt();
            Desktop.SendOnce(partial,()=>"",()=>true,()=>{sent++;field=text.Substring(0,2);},ct);
            draft.Set(p,text);
            Gate(11,partial.Failure(true)==ResultKind.Review && partial.Failure(false)==ResultKind.Review && field!=text && draft.Text==text && sent==2);
            var t=new Target();var choices=new Candidates(t,new Ambiguous(found,"click"));
            var changed=new Target();
            int position=Candidates.Number(Ui.Pick("等一下，第二个","wait, the second one"));
            Gate(12,position==2 && choices.Select(t,frame,position).Id==6 && choices.Select(changed,frame,position)==null &&
                Candidates.Number("wait, use the second one")==2 && Candidates.Number("等等，换第二个")==2 &&
                Candidates.Number("don't choose the second one")==0 && Voice.StopWord(Ui.Pick("停止","stop")));
            p.Words="云衫=云杉\nMayple=Maple";
            draft.Set(p,"不要云衫 42 Mayple 6 not");
            bool words=draft.Text=="不要云杉 42 Maple 6 not";draft.Restore();
            Gate(13,words && draft.Text=="不要云衫 42 Mayple 6 not" && SpeechCorrection.IsUncertain(Ui.Pick("不要勾选","do not check")));
            var stats=new SpeechTime();stats.Sample(5);
            Gate(14,stats.Memory[0]>0 && stats.Decode[0]==5 && stats.ToString().Contains("MiB") &&
                Blocked(()=>LocalSpeech.Recognize(5,"en",silent,ct,stats)) && stats.Load==0);
            var f=StateFrame();var after=StateFrame(true,true);
            var recent=new Recent();
            var check=new Step(f.ById(1),"check");var select=new Step(f.ById(2),"select");
            var outcome=new Outcome{State=ResultKind.Verified,Frame=after};
            recent.Record(t,check,outcome);recent.Record(t,select,outcome);
            var recipe=Recipe.Create("Filters",t,after,recent.Ranges(t).Single(),true);
            recent.Record(t,new Step(f.ById(4),"write","note"),outcome);
            bool interrupted=!recent.Ranges(t).Any();
            recent.Record(t,select,outcome);recent.Record(t,check,new Outcome{State=ResultKind.Review,Frame=after});
            Gate(15,interrupted && !recent.Ranges(t).Any() && !recent.Ranges(changed).Any() && recipe.Parts.Count==2);
            var lines=new List<string>();bool satisfied=recipe.Inspect(t,after,lines).Count==0;
            var missing=StateFrame();missing.ById(2).Label="Other";
            var tmp=new List<string>();bool absent=recipe.Inspect(t,missing,tmp)==null;
            var duplicate=StateFrame();duplicate.Add(new Item{Key="dupe",Label="Blue",Kind="check",Checked=false});
            Gate(16,satisfied && lines.Count==2 && lines.All(s=>s.Contains(Ui.Pick("已满足","Satisfied"))) && absent &&
                tmp[1].Contains(Ui.Pick("缺失","Missing")) && recipe.Inspect(t,duplicate,new List<string>())==null &&
                recipe.Inspect(t,StateFrame(true),new List<string>()).Count==1);
            Gate(17,!Desktop.SingleLine("RichEditD2DPT",0x40000000) && !Desktop.SingleLine("Chrome_RenderWidgetHostHWND",0x40000000));
            Gate(18,Ui.Pick("检查失败","Check failed").Length>0 && VoiceCheck.Failed.Contains(Ui.Pick("检查失败","Check failed")));
        }
        static void ReleaseWindows(Shell s,string suffix) {
            s.draftText.Set(new Preferences(),Ui.Pick("蓝色文件夹里有 3 份草稿。","The blue folder has 3 drafts."));
            var w=s.DraftWindow();w.WindowStartupLocation=WindowStartupLocation.Manual;
            w.Left=-30000;w.Top=-30000;w.ShowActivated=false;w.Show();Pump(65);RenderTool(w,"draft"+suffix);
            using(var first=new Shortcut(w,b=>{}))
            using(var second=new Shortcut(s.View,b=>{})) {
                int n=Enumerable.Range(1,3).FirstOrDefault(k=>first.Set(k));
                if(n==0)Console.WriteLine("SKIP all optional shortcuts busy");
                else {
                    Check(!second.Set(n),"real OS hotkey collision "+suffix);
                    first.Set(0);Check(second.Set(n),"real OS hotkey released "+suffix);
                }
            }
            w.Close();
            IntPtr before=Desktop.GetForegroundWindow();
            using(var hud=new Overlay(new Rect(-30000,-30000,680,360))) {
                Check(hud.Passive && hud.Draw("Sample",StateFrame().Items) && before==Desktop.GetForegroundWindow(),"nonactivating overlay "+suffix);
            }
            var input=s.Find<TextBox>("Request");string prior=input.Text;
            s.PreviewTranscript(Ui.Pick("点击发送","click send"),true);
            Check(input.Text==prior && !s.Find<Button>("Run").IsVisible && s.draftText.HasText,"dictation isolated from command entry "+suffix);
            s.draftText.Clear();
            var frame=(Frame)typeof(Shell).GetField("current",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(s);
            var choice=new Ambiguous(frame.Items.Take(2).ToArray(),"check");
            s.ShowChoices(choice);
            var correction=Ui.Pick("等一下，第二个","wait, the second one");
            s.Accepted(correction,0.98f,false,true);
            Check(input.Text.EndsWith("#2") && !s.Find<Button>("Run").IsVisible,"correction chooses one candidate without executing "+suffix);
            s.Accepted(correction,0.98f,false,true);
            Check(input.Text=="" && !s.Find<Button>("Run").IsVisible,"candidate expires after correction "+suffix);
            var mock=new Target{Window=new IntPtr(111)};
            var pass=new VoicePass(mock,frame,new[]{new Step(frame.ById(1),"check")});
            s.Accepted(correction,0.98f,false,true,pass);
            Check(pass.Count==0 && Blocked(()=>pass.Use(mock,"check #1",1f)),"correction revokes old permission "+suffix);
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr CreateWindowEx(int ex,string cls,string title,int style,int x,int y,int width,int height,IntPtr parent,IntPtr id,IntPtr instance,IntPtr param);
        static int NativeWindow() {
            var w=new Window{Width=410,Height=200,Left=10,Top=10,Title="Sample form",ShowActivated=false,
                ShowInTaskbar=false,WindowStyle=WindowStyle.None,Opacity=0.02};
            var limit=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(25)};
            limit.Tick+=(s,e)=>w.Close();limit.Start();
            w.Content=new Border();w.Loaded+=(sender,args)=>{
                var h=new WindowInteropHelper(w).Handle;
                CreateWindowEx(0,"Static","Notes",0x50000000,28,18,180,30,h,new IntPtr(100),IntPtr.Zero,IntPtr.Zero);
                var input=CreateWindowEx(0,"Edit","",0x50810080,28,52,280,36,h,new IntPtr(101),IntPtr.Zero,IntPtr.Zero);
                Console.WriteLine(h.ToInt64()+" "+input.ToInt64());Console.Out.Flush();
                Task.Run(()=>{Console.ReadLine();w.Dispatcher.BeginInvoke(new Action(w.Close));});
            };
            return new Application().Run(w);
        }
        static void TestNativeWindow() {
            var info=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--single-field"){
                UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardInput=true,CreateNoWindow=true};
            using(var child=Process.Start(info))try {
                var ready=child.StandardOutput.ReadLineAsync();
                if(!ready.Wait(8000))throw new Exception("fixture timeout");
                var ids=ready.Result.Split(' ');var host=new IntPtr(Int64.Parse(ids[0]));var h=new IntPtr(Int64.Parse(ids[1]));
                var t=Desktop.Inspect(host);
                Check(t!=null && t.Pid==child.Id && h!=IntPtr.Zero,"isolated standard single-line field");
                var frame=Desktop.Read(t,false,CancellationToken.None,true);
                Check(frame.Items.Any(i=>i.Kind=="write" && i.Label=="Notes"),"field present in full strict UIA scan");
                var item=Desktop.Describe(AutomationElement.FromHandle(h),Rect.Empty);
                Check(item!=null && item.Kind=="write","native EDIT exposes a write pattern");
                var vp=Desktop.NativeField(t,item,h);string note="Sample 42 云杉";
                var once=new Attempt();int calls=0;
                Desktop.SendOnce(once,()=>vp.Current.Value,()=>Desktop.Inspect(host).Pid==child.Id,()=>{calls++;vp.SetValue(note);},CancellationToken.None);
                Check(once.Sent && calls==1 && Desktop.ConfirmRead(note,()=>Desktop.NativeField(t,item,h).Current.Value,CancellationToken.None),"native same-field readback");
                Reject(()=>Desktop.SendOnce(new Attempt(),()=>vp.Current.Value,()=>true,()=>calls++,CancellationToken.None),"native populated field blocked");
            } finally {if(!child.HasExited){child.StandardInput.WriteLine();if(!child.WaitForExit(3000))child.Kill();}}
        }
        static void Corrupted() {
            foreach(bool en in new[]{false,true}) {
                Ui.English=en;var stats=new SpeechTime();
                Check(LocalSpeech.Present(1),"synthetic damaged fixture present");
                Reject(()=>LocalSpeech.Recognize(1,en?"en":"zh",AudioClip.Wave(new byte[16000]),CancellationToken.None,stats),"rejected invalid file digest");
                Check(stats.Load==0 && stats.Decode.Count==0,"failure before library loading");
            }
        }
        static void Benchmark() {
            foreach(string lang in new[]{"zh","en"})foreach(int kind in new[]{1,2}) {
                if(!LocalSpeech.Present(kind)){Console.WriteLine("SKIP optional engine "+kind);continue;}
                var audio=VoiceCheck.Sample(lang);var box=new TextBox{Width=300,Height=60};
                foreach(int rounds in new[]{1,1,1,1,1,1,6}) {
                    var stats=new SpeechTime();
                    var text=LocalSpeech.Recognize(kind,lang,audio,CancellationToken.None,stats,rounds);
                    var clock=Stopwatch.StartNew();box.Text=text;box.Measure(new Size(300,60));box.Arrange(new Rect(0,0,300,60));
                    new RenderTargetBitmap(300,60,96,96,PixelFormats.Pbgra32).Render(box);
                    stats.Display=clock.ElapsedMilliseconds;
                    Console.WriteLine("TIMING "+lang+" "+kind+" "+rounds+" "+stats.Verify+" "+stats.Load+" "+
                        String.Join(",",stats.Decode)+" "+stats.Display+" "+String.Join(",",stats.Memory));
                }
            }
        }
    }
}
