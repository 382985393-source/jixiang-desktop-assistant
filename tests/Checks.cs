using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Jixiang
{
    static partial class Tests
    {
        static int count;
        static string Folder {get {return AppDomain.CurrentDomain.BaseDirectory;}}
        static void Check(bool ok,string what) {
            if(!ok) {Console.Error.WriteLine("Failed check "+(count+1)+" "+what);throw new Exception();}
            Console.WriteLine("PASS "+(++count)+" "+what);
        }
        static void Reject(Action op,string what) {
            try {op();} catch(Notice) {Check(true,what);return;}
            Check(false,what);
        }
        [STAThread]
        public static int Main(string[] args) {
            Desktop.SetDpi();
            Console.OutputEncoding=new UTF8Encoding(false);
            if (args.Contains("--fixture")) return Fixture(args.Contains("--states"));
            if(args.Contains("--single-field"))return NativeWindow();
            try {
                if(args.Contains("--corrupt-fixture")){Corrupted();return 0;}
                if(args.Contains("--native-check")){TestNativeWindow();return 0;}
                if(args.Contains("--idle")){IdleCheck();return 0;}
                if(args.Contains("--paired")){Paired();return 0;}
                if(args.Contains("--bench")){Benchmark();return 0;}
                if(args.Contains("--speech-check")){TestPacks();return 0;}
                Logic();
                ProfileChecks();
                ProtocolChecks().GetAwaiter().GetResult();
                Network().GetAwaiter().GetResult();
                Ui.English=true;
                try {Network().GetAwaiter().GetResult();} finally {Ui.English=false;}
                DiagnosticsTests().GetAwaiter().GetResult();
                foreach(bool en in new[]{false,true}) {Ui.English=en;Cases();ReleaseCases();RoundThree();}
                Ui.English=false;
                TestSpeech();
                TestPacks();
                TestDesktop();TestNativeWindow();
                StateControls();
                TestUi();
                Console.WriteLine("OK "+count+" passed");return 0;
            } catch(Exception e) {
                Console.Error.WriteLine("Checks stopped after "+count+" ("+e.GetType().Name+").");return 1;
            }
        }
        static Frame Sample() {
            var f=new Frame();
            f.Add(new Item{Label="整理照片",Key="a",Kind="check",Checked=false});
            f.Add(new Item{Label="添加",Key="b",Kind="click"});
            f.Add(new Item{Label="新待办",Key="c",Kind="write"});
            f.Add(new Item{Label="内容",Key="d",Kind="scroll"});
            return f;
        }
        static void Logic() {
            var f=Sample();
            var steps=Commands.Parse(f,"请勾选 整理照片，然后点击添加。");
            Check(Voice.MatchesPermission(steps[1],steps[1],0.95f),"voice permission for matching target");
            Check(!Voice.MatchesPermission(steps[1],steps[0],0.95f),"voice target mismatch");
            Check(!Voice.MatchesPermission(steps[0],steps[0],0.52f),"voice confidence gate");
            var edit=new Step(f.Items[2],"write","hello");
            Check(!Voice.MatchesPermission(edit,edit,1f),"voice shortcut excludes input");
            var dest=new Target{Window=new IntPtr(1)};
            var pass=new VoicePass(dest,f,steps);
            Reject(()=>pass.Use(new Target(),"点击添加",1f),"voice pinned window");
            Reject(()=>pass.Use(dest,"点击添加",0.5f),"reject low confidence in batch");
            Reject(()=>pass.Use(dest,"向下滚动",1f),"reject extra spoken control");
            Check(pass.Use(dest,"勾选整理照片",0.95f)==steps[0] && pass.Count==1,"consume voice checkbox");
            Reject(()=>pass.Use(dest,"勾选整理照片",0.95f),"cannot reuse approval");
            var moved=Sample();moved.Items.Reverse();
            Check(pass.StillMatches(f) && !pass.StillMatches(moved),"voice cancels on renumbering");
            Check(pass.Use(dest,"点击添加",0.95f)==steps[1] && pass.Count==0,"second approved command");
            Reject(()=>new VoicePass(dest,f,new []{edit}),"no voice-pass editing");
            Check(steps.Count==2 && steps[0].Verb=="check" && steps[1].Id==2,"Chinese plan");
            Check(Commands.Parse(f,"在新待办输入 整理书架，然后点击 添加")[0].Value=="整理书架","named input");
            Check(Commands.Parse(f,"点击第二个")[0].Id==2,"spoken ordinal");
            Check(Commands.Parse(f,"scroll down")[0].Id==4,"English scroll");
            Check(Commands.Parse(f,"type hello into #3")[0].Value=="hello","English input");
            Check(Commands.Parse(f,"点击 #2")[0].Verb=="click","number");
            Reject(()=>Commands.Parse(f,"点击"),"missing argument");
            Reject(()=>Commands.Parse(f,"点击 #7"),"unknown id");
            Reject(()=>Commands.Parse(f,"点击 #3"),"capability mismatch");
            Reject(()=>Commands.Parse(f,"点击添加；点击添加"),"duplicate action");
            Reject(()=>Commands.Parse(f,"输入 javascript:void(0)"),"script URL");
            Reject(()=>Commands.Parse(f,"输入 hello\tthing"),"escape character");
            Reject(()=>Commands.Parse(f,"输入 我的验证码"),"sensitive input");
            Reject(()=>Commands.Parse(f,"执行任意命令"),"unknown operation");
            Reject(()=>Commands.Parse(f,"取消勾选 #1"),"no toggle replay");
            f.Items[0].Checked=true;
            Reject(()=>f.Resolve(steps[0]),"changed state");
            f.Items[1].Key="new";
            Reject(()=>f.Resolve(steps[1]),"replaced item");
            f.Add(new Item{Label="添加",Key="second",Kind="click"});
            Reject(()=>Commands.Parse(f,"点击 添加"),"ambiguous match");
            foreach(string bad in new[]{"密码","删除","发 送","Pay now","Sign in","ＳＥＮＤ","关机","运行脚本","Allow","填\u202e写"})
                Check(Rules.Protected(bad),"sensitive label blocked");
            Check(Desktop.Excluded("KeePassXC","Vault") && Desktop.Excluded("example","登录") &&
                Desktop.Excluded("powershell","console"),"sensitive windows");
            var config=new Service("http://127.0.0.1:11434/api/chat","local-test","",true);
            Reject(()=>new Service("http://model.invalid/chat","m","",false),"remote HTTP");
            Reject(()=>new Service("http://127.0.0.1.example.org/chat","m","",false),"host lookalike");
            Reject(()=>new Service("https://model.invalid/chat?k=x","m","",false),"query string");
            Reject(()=>new Service("https://x@y.invalid/chat","m","",false),"URL with credentials");
            string msg=Planner.Payload(config,f,"read window");
            Check(!msg.Contains("images")&&!msg.Contains("second"),"control mode excludes image and runtime keys");
            f.Picture=new byte[]{1,2,3};
            Check(Planner.Payload(config,f,"question").Contains("AQID"),"native image envelope");
            Check(Planner.Payload(new Service("https://example.invalid/complete","m","",false),f,"question").Contains("image_url"),"compatible image envelope");
            Check(Planner.Decode(Wrap(@"{""steps"":[{""id"":2,""op"":""click""}]}"),false,f).Steps.Count==1,"valid plan");
            Check(Planner.Decode(Wrap(@"{""answer"":""你好""}",true),true,f).Answer=="你好","read-only answer");
            foreach(var raw in new[]{
                @"{""steps"":[{""op"":""click"",""id"":900}]}",
                @"{""steps"":[{""op"":""shell"",""id"":2}]}",
                @"{""steps"":[{""op"":""click"",""id"":2,""extra"":true}]}",
                @"{""steps"":[{""op"":""click"",""id"":3}]}",
                @"{""steps"":[{""op"":""click"",""id"":""2""}]}",
                @"{""steps"":[{""op"":""click"",""id"":2},{""op"":""click"",""id"":2}]}",
                @"{""steps"":[]}",
                @"{""answer"":""https://example.invalid""}",
                @"{""steps"":[],""answer"":""done""}","unstructured text"})
                Reject(()=>Planner.Decode(Wrap(raw),false,f),"invalid model output");
        }

        static string heard;
        static float score;
        static void TestSpeech() {
            bool zh=SpeechRecognitionEngine.InstalledRecognizers().Any(r=>r.Culture.Name=="zh-CN");
            if(!zh){Console.WriteLine("SKIP speech: zh-CN recognizer missing");return;}
            using(var synth=new SpeechSynthesizer())
            using(var audio=new MemoryStream())
            using(var engine=Voice.Create(Sample(),false)) {
                var v=synth.GetInstalledVoices().FirstOrDefault(p=>p.Enabled && p.VoiceInfo.Culture.Name=="zh-CN");
                if(v==null){Console.WriteLine("SKIP speech: no test voice");return;}
                synth.SelectVoice(v.VoiceInfo.Name); synth.SetOutputToWaveStream(audio);
                synth.Speak("点击添加");synth.SetOutputToNull();
                audio.Position=0;
                engine.SetInputToWaveStream(audio);
                var result=engine.Recognize(TimeSpan.FromSeconds(4));
                Check(result!=null && Commands.Parse(Sample(),result.Text)[0].Id==2,"offline zh-CN synthesized speech -> action");
                Console.WriteLine("speech confidence "+result.Confidence);
                heard=result.Text;score=result.Confidence;
            }
        }
        static int Fixture(bool states) {
            var box=new StackPanel{Margin=new Thickness(16)};
            var t=new TextBox{Height=28};AutomationProperties.SetName(t,"新待办");
            var c=new CheckBox{Content="整理照片",Margin=new Thickness(0,6,0,6)};
            var b=new Button{Content="添加"};
            var unsafeButton=new Button{Content="删除"};
            var w=new Window{Width=294,Height=190,Left=8,Top=8,Content=box,Title="Desktop Assistant UIA fixture",
                ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,Opacity=0.03,Topmost=false};
            b.Click+=(s,e)=>{
                if(c.IsChecked==true && t.Text=="hello") {
                    box.Children.Add(new PasswordBox());
                    b.Content="Added";
                }
            };
            box.Children.Add(t);box.Children.Add(c);box.Children.Add(b);box.Children.Add(unsafeButton);
            if(states) {
                w.Height=310;w.Width=355;box.Children.Clear();
                var tabs=new TabControl{Height=90};
                tabs.Items.Add(new TabItem{Header="Summary",IsSelected=true});
                tabs.Items.Add(new TabItem{Header="Details"});
                box.Children.Add(tabs);
                var group=new Expander{Header="Filters",Content=new TextBlock{Text="Blue"}};
                AutomationProperties.SetName(group,"Filters");
                box.Children.Add(group);
            }
            w.ContentRendered+=(s,e)=>{Console.WriteLine(new WindowInteropHelper(w).Handle.ToInt64());Console.Out.Flush();};
            Task.Run(()=>{
                string line;
                while(states && !String.IsNullOrEmpty(line=Console.ReadLine())) {
                    if(line=="move")w.Dispatcher.Invoke(new Action(()=>w.Left+=25));
                    if(line=="title")w.Dispatcher.Invoke(new Action(()=>w.Title="Updated fixture"));
                    Console.WriteLine("ready");Console.Out.Flush();
                }
                if(!states)Console.ReadLine();
                w.Dispatcher.BeginInvoke(new Action(w.Close));
            });
            var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(35)};
            timer.Tick+=(s,e)=>w.Close();timer.Start();
            return new Application().Run(w);
        }
        static void CheckBrand(Shell s,string name) {
            var title=s.Find<TextBlock>("Brand");
            var locale=s.Find<Button>("Locale");
            Check(s.View.Title==name && title.Text==name && title.IsVisible,"localized AI name in title and header");
            var mode=s.Find<TextBlock>("Mode");
            var natural=new TextBlock{Text=name,FontFamily=title.FontFamily,FontSize=title.FontSize,FontWeight=title.FontWeight};
            System.Windows.Media.TextOptions.SetTextFormattingMode(natural,System.Windows.Media.TextFormattingMode.Display);
            natural.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            Check(title.ActualWidth+1>=natural.DesiredSize.Width &&
                title.TranslatePoint(new Point(title.ActualWidth,0),s.View).X<mode.TranslatePoint(new Point(),s.View).X &&
                locale.ActualWidth+locale.Margin.Left+locale.Margin.Right+1>=locale.DesiredSize.Width &&
                locale.TranslatePoint(new Point(locale.ActualWidth,0),s.View).X<s.View.ActualWidth,
                "compact header fits brand and language controls");
        }
        static void StateControls() {
            var info=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--fixture --states"){
                UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardInput=true,CreateNoWindow=true};
            using(var child=Process.Start(info)) {
                try {
                    var ready=child.StandardOutput.ReadLineAsync();
                    if(!ready.Wait(8000))throw new Exception("fixture timeout");
                    Thread.Sleep(200);
                    var t=Desktop.Inspect(new IntPtr(Int64.Parse(ready.Result)));
                    Check(t!=null && t.Pid==child.Id,"selection and expansion fixture bound");
                    var ct=CancellationToken.None;
                    foreach(var verb in new[]{"select","expand","collapse"}) {
                        var f=Desktop.Read(t,false,ct);
                        var item=f.Items.Single(i=>i.Label==(verb=="select"?"Details":"Filters") && i.Kind==verb);
                        var next=new Step(item,verb);
                        int countSent=0;
                        Desktop.Execute(t,next,ct,()=>countSent++);
                        var observed=Attempt.Observe(next,()=>Task.Run(()=>Desktop.Read(t,false,ct)),ct)
                            .GetAwaiter().GetResult();
                        Check(countSent==1 && Attempt.Matches(next,observed),"real UIA verified "+verb);
                        var guide=new ManualGuide(t,f,new List<Step>{next});
                        Check(guide.Inspect(t,observed)==Observation.Verified,"guide verifies real UIA "+verb);
                        if(verb=="select")Check(observed.Items.Any(i=>i.Label=="Summary" && i.Selected==false),"old tab deselected");
                        Reject(()=>Desktop.Execute(t,next,ct),"real UIA refuses stale "+verb);
                    }
                    var previous=Desktop.Read(t,false,ct);
                    child.StandardInput.WriteLine("move");
                    Check(child.StandardOutput.ReadLineAsync().Wait(3500)&&!Desktop.InPlace(t,previous),"motion invalidates guide and target area");
                    var fresh=Desktop.Read(t,false,ct);
                    var step=new Step(fresh.Items.Single(i=>i.Kind=="expand"),"expand");
                    child.StandardInput.WriteLine("title");
                    Check(child.StandardOutput.ReadLineAsync().Wait(3500),"target changed during review");
                    int sent=0;
                    Reject(()=>Desktop.Execute(t,step,ct,()=>sent++),"changed title refuses permission");
                    Check(sent==0,"target drift dispatch count is zero");
                } finally {
                    if(!child.HasExited){child.StandardInput.WriteLine();child.WaitForExit(2500);}
                }
            }
        }
        static void TestDesktop() {
            var start=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--fixture"){
                UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardInput=true,CreateNoWindow=true};
            using(var p=Process.Start(start)) {
                try {
                    var ready=p.StandardOutput.ReadLineAsync();
                    if(!ready.Wait(8000))throw new Exception("fixture timeout");
                    var h=new IntPtr(Int64.Parse(ready.Result));
                    Thread.Sleep(120);
                    var target=Desktop.Inspect(h);
                    Check(target!=null && target.Pid==p.Id,"own fixture bound");
                    var ct=CancellationToken.None;
                    var f=Desktop.Read(target,true,ct);
                    Check(f.Items.Count==3 && !f.Items.Any(i=>i.Label=="删除"),"only allowed controls exposed");
                    Check(f.Picture!=null && f.Picture.Length>100,"single window capture");
                    var write=Commands.Parse(f,"在新待办输入 hello")[0];
                    var check=Commands.Parse(f,"勾选 整理照片")[0];
                    var add=Commands.Parse(f,"点击 添加")[0];
                    using(var cancel=new CancellationTokenSource()) {
                        cancel.Cancel();
                        bool stopped=false;
                        try{Desktop.Execute(target,add,cancel.Token);}catch(OperationCanceledException){stopped=true;}
                        Check(stopped,"cancel before dispatch");
                    }
                    Desktop.Execute(target,write,ct);
                    var approved=new VoicePass(target,f,new[]{check,add});
                    Desktop.Execute(target,approved.Use(target,"勾选整理照片",0.97f),ct);
                    Check(SpinWait.SpinUntil(()=>Desktop.Read(target,false,ct).Items.Any(i=>i.Checked==true),2500),"real UIA toggle");
                    Reject(()=>Desktop.Execute(target,check,ct),"no double toggle");
                    if(heard!=null && score>=0.86f) {
                        Desktop.Execute(target,approved.Use(target,heard,score),ct);
                        Reject(()=>approved.Use(target,heard,score),"offline speech -> real button -> replay refused");
                    } else {Console.WriteLine("SKIP confidence gate for synthesized command");Desktop.Execute(target,add,ct);}
                    bool done=false;
                    var clock=Stopwatch.StartNew();
                    while(!done && clock.ElapsedMilliseconds<3500) {
                        Thread.Sleep(120);
                        done=Desktop.Read(target,false,ct).Items.Any(i=>i.Label=="Added");
                    }
                    Check(done,"real UIA input + invoke");
                    Reject(()=>Desktop.Read(target,true,ct),"password field prevents capture");
                    Reject(()=>Desktop.Execute(target,add,ct),"renamed button refused");
                    target.Started++;
                    Reject(()=>Desktop.Read(target,false,ct),"process replacement refused");
                } finally {
                    if(!p.HasExited) {p.StandardInput.WriteLine(); p.WaitForExit(2500);}
                }
            }
        }

        static void Pump(int ms) {
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
            timer.Tick+=(s,e)=>{timer.Stop();frame.Continue=false;};timer.Start();
            Dispatcher.PushFrame(frame);
        }
        static void Render(Shell s,string name) {
            s.View.UpdateLayout();
            var root=(FrameworkElement)s.View.Content;
            var img=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
            img.Render(root);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
            using(var output=File.Create(Path.Combine(Folder,name+".png")))encoder.Save(output);
        }
        static void Until(Func<bool> condition,string label) {
            var t=Stopwatch.StartNew();
            while(!condition() && t.ElapsedMilliseconds<6200) Pump(60);
            Check(condition(),label);
        }
        static void UiTarget(Shell s,Action<string> press) {
            var start=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--fixture"){
                UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardInput=true,CreateNoWindow=true};
            using(var p=Process.Start(start)) {
                try {
                    var ready=p.StandardOutput.ReadLineAsync();
                    if(!ready.Wait(8000))throw new Exception("fixture timeout");
                    var h=new IntPtr(Int64.Parse(ready.Result));Pump(175);
                    var t=Desktop.Inspect(h);
                    Check(t!=null && t.Pid==p.Id,"integrated fixture bound");
                    var picker=s.Find<ComboBox>("Windows");
                    var list=s.Find<ListBox>("Items");
                    var task=s.Find<TextBox>("Request");
                    picker.Items.Add(t);picker.SelectedItem=t;
                    Until(()=>picker.IsEnabled && list.Items.Count==3,"integrated window read");
                    var items=list.Items.Cast<Item>().ToList();
                    list.SelectedItems.Add(items.Single(i=>i.Kind=="check"));
                    list.SelectedItems.Add(items.Single(i=>i.Kind=="click"));
                    Check(s.Find<Button>("Arm").IsEnabled,"multi-select approval available");
                    Render(s,Ui.English?"en-window":"window");
                    press("Capture");
                    Until(()=>picker.IsEnabled && s.Find<Border>("Photo").IsVisible,"single-window preview");
                    press("Guide");
                    task.Text=Ui.Pick("整理照片在哪里？","Where is 整理照片?");
                    press("Preview");Pump(80);
                    var canvas=s.Find<Canvas>("ImageCanvas");
                    var box=canvas.Children.OfType<Border>().Single(i=>i.Child==null);
                    var area=list.Items.Cast<Item>().Single(i=>i.Kind=="check").Bounds;
                    foreach(double zoom in new[]{1.0,1.25,1.5}) {
                        Check(Math.Abs((Canvas.GetLeft(box)-area.X)*zoom)<0.5 && Math.Abs((Canvas.GetTop(box)-area.Y)*zoom)<0.5 &&
                            Math.Abs((box.Width-area.Width)*zoom)<0.5 && Math.Abs((box.Height-area.Height)*zoom)<0.5,
                            "overlay geometry at scale "+zoom);
                    }
                    Check(!s.Find<Button>("Run").IsVisible && !s.Find<Button>("Arm").IsEnabled,"external guide is read only");
                    Render(s,Ui.English?"marked-en":"marked-zh");
                    press("Guide");
                    Check(!s.Find<Border>("Photo").IsVisible,"exit clears guide capture");
                    press("Discard");
                    Check(!s.Find<Border>("Photo").IsVisible && s.Find<Canvas>("ImageCanvas").Children.Count==0,"discard screenshot");
                    task.Text=Ui.English?"Type into #1 hello then check #2":"在新待办输入 hello，然后勾选整理照片";
                    press("Preview");press("Run");
                    Until(()=>picker.IsEnabled && s.Find<Button>("Run").IsVisible,"next step waits");
                    Check(!list.Items.Cast<Item>().Any(i=>i.Checked==true),"no silent step two");
                    Check(s.Find<TextBlock>("Status").Text.Contains(Ui.Pick("待核对","Needs review")),"unreadable action stops sequence");
                    press("Run");
                    Until(()=>picker.IsEnabled && s.Find<Button>("Run").IsVisible,"fresh preview after human review");
                    Check(!list.Items.Cast<Item>().Any(i=>i.Checked==true),"review alone never dispatches");
                    press("Run");
                    Until(()=>picker.IsEnabled && list.Items.Cast<Item>().Any(i=>i.Checked==true),"confirmed step two");
                    task.Text="点击 添加";press("Preview");
                    task.Text="其他内容";
                    Check(!s.Find<Button>("Run").IsVisible,"editing invalidates approval");
                    picker.SelectedIndex=0;
                } finally {
                    if(!p.HasExited) {p.StandardInput.WriteLine();p.WaitForExit(2500);}
                }
            }
        }
        static void CheckConsent(Shell s) {
            var endpoint=new Service("https://example.invalid/plan","vision-demo","dummy",false);
            var w=s.ReviewRequest(endpoint,Sample(),"Sample task");
            var root=(DockPanel)w.Content;
            var buttons=(StackPanel)root.Children[0];
            var header=(StackPanel)root.Children[1];
            string copy=String.Join(" ",header.Children.Cast<TextBlock>().Select(i=>i.Text));
            Check(w.Title==(Ui.English?"Review request":"核对本次发送"),"localized consent title");
            Check((bool)((Button)buttons.Children[0]).IsDefault && ((Button)buttons.Children[1]).Content.ToString()==(Ui.English?"Send once":"仅发送这一次"),"localized one-time action, cancel by default");
            Check(copy.Contains("vision-demo") && copy.Contains(Ui.English?"No image":"不含截图") &&
                copy.Contains(Ui.English?"Configured key included":"附带所填密钥") && !copy.Contains("dummy"),"localized disclosure hides key");
            w.Close();
        }
        static void TestUi() {
            var app=new Application();
            app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            var s=new Shell(false);
            s.View.WindowStartupLocation=WindowStartupLocation.Manual;
            s.View.Left=-30000;s.View.Top=-30000;
            s.View.ShowActivated=false;s.View.ShowInTaskbar=false;s.View.Show();Pump(180);
            Action<string> press=name=>s.Find<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Render(s,"home");
            ToolsUi(s,press);
            CheckConsent(s);
            ModelUi(s);
            Check(s.Find<TextBlock>("Count").Text.EndsWith("0 / 3"),"startup");
            Check(Shell.Load("Settings.xml").FindName("Endpoint")!=null,"settings UI");
            press("Preview");Pump(80);Render(s,"preview");
            Check(s.Find<Button>("Run").IsVisible,"show plan");
            press("Run");Pump(510);Render(s,"result");
            Check(s.Find<TextBlock>("Count").Text.EndsWith("2 / 3"),"two steps");
            press("Sample2");press("Preview");press("Run");Pump(520);
            Check(s.Find<TextBlock>("Count").Text.EndsWith("2 / 4"),"practice add");
            press("Reset");s.Accepted("勾选整理照片",0.92f,false,true);
            Check(s.Find<TextBlock>("Count").Text.EndsWith("1 / 3"),"live confident toggle");
            s.Accepted("勾选校对字幕",0.33f,false,true);
            Check(s.Find<TextBlock>("Count").Text.EndsWith("1 / 3"),"low confidence does not act");
            press("Reset");press("Preview");
            s.View.Width=s.View.MinWidth;s.View.Height=s.View.MinHeight;Pump(130);
            Render(s,"compact");
            CheckBrand(s,"即象AI桌面助手");
            Check(s.Find<Button>("Run").ActualHeight>=35 && s.Find<Button>("Stop").ActualHeight>25,"compact controls");
            press("Run");press("Stop");Pump(450);
            Check(s.Find<TextBlock>("Count").Text.EndsWith("1 / 3"),"stop prevents next action");
            UiTarget(s,press);
            s.View.Width=1010;s.View.Height=694;
            press("Reset");press("Preview");s.Find<TextBox>("TaskInput").Text="Safe";press("Locale");Pump(220);
            s=Shell.Current;
            Scenario(15,!s.Find<Button>("Run").IsVisible && s.Find<TextBox>("TaskInput").Text=="Safe");
            s.Find<TextBox>("TaskInput").Clear();
            Check(Ui.English && s.View.Title=="Jixiang AI Desktop Assistant","switch to English");
            Check(s.Find<Button>("Preview").Content.ToString()=="Preview","English buttons");
            Check(s.Find<TextBox>("Request").Text=="Check Photos then check Subtitles","English example");
            Render(s,"en-home");
            ToolsUi(s,press);
            CheckConsent(s);
            ModelUi(s);
            press("Preview");Pump(120);Render(s,"en-preview");
            Check(s.Find<Button>("Run").Content.ToString()=="Run 2 steps","English approval");
            press("Run");Until(()=>s.Find<TextBlock>("Count").Text=="Done  2 / 3" && s.Find<Button>("Preview").IsEnabled,"English two steps");
            press("Sample2");press("Preview");press("Run");
            Until(()=>s.Find<TextBlock>("Count").Text=="Done  2 / 4" && s.Find<Button>("Preview").IsEnabled,"English fill and click");
            s.Find<TextBox>("Request").Text="click #99";press("Preview");
            Check(s.Find<TextBlock>("Status").Text.Contains("Refresh"),"English error message");
            var settings=Shell.Load("Settings.xml");
            Check(settings.Title=="Model settings" && ((Button)settings.FindName("Cancel")).Content.ToString()=="Cancel","English model settings");
            Check(s.ReviewVoice("sample").Title=="Review voice permissions","English voice confirmation");
            var eng=new Frame();
            eng.Add(new Item{Label="Sort photos",Kind="check",Key="t",Checked=false});
            eng.Add(new Item{Label="Task",Kind="write",Key="e"});
            Check(Commands.Parse(eng,"Type into #2 Hello")[0].Value=="Hello","English field number");
            eng.Add(new Item{Label="Add",Kind="click",Key="b"});
            Check(Commands.Parse(eng,"check one")[0].Id==1,"spoken cardinal");
            Check(Commands.Parse(eng,"click the first button")[0].Id==3,"spoken ordinal across types");
            eng.Add(new Item{Label="Open",Kind="click",Key="next"});
            Check(Commands.Parse(eng,"click the second button")[0].Id==4,"spoken second button");
            Check(Voice.Phrases(eng,false).Contains("click the first button"),"ordinal grammar");
            var named=Sample();
            named.Items[1].Label="One";
            Reject(()=>Commands.Parse(named,"click one"),"ambiguous number name");
            Check(Commands.Parse(named,"click #2")[0].Id==2,"explicit numbered target");
            Check(Voice.Phrases(eng,false).Contains("check Sort photos"),"English speech phrases");
            var pass=new VoicePass(new Target{Window=new IntPtr(9)},eng,Commands.Parse(eng,"Check 1"));
            Check(pass.Use(pass.Window,"Check Sort photos",0.98f).Verb=="check","English voice approval");
            Reject(()=>pass.Use(pass.Window,"Check Sort photos",0.98f),"English approval consumed");
            if(!SpeechRecognitionEngine.InstalledRecognizers().Any(r=>r.Culture.TwoLetterISOLanguageName=="en")) {
                try {using(Voice.Create(eng,false)) {Check(false,"unexpected language fallback");}}
                catch(Notice ex) {Check(ex.Message.Contains("English speech"),"missing English speech pack reported");}
                Console.WriteLine("SKIP en speech audio: recognition pack missing");
            } else {using(Voice.Create(eng,false))Check(true,"English speech grammar loaded");}
            UiTarget(s,press);
            s.View.Width=s.View.MinWidth;s.View.Height=s.View.MinHeight;
            press("Reset");press("Preview");Pump(100);Render(s,"en-compact");
            CheckBrand(s,"Jixiang AI Desktop Assistant");
            Check(s.Find<Button>("Run").ActualHeight>=35 && s.Find<Button>("Stop").ActualHeight>25,"compact English controls");
            s.Find<TextBox>("TaskInput").Text="Keep me";
            press("Locale");Pump(200);s=Shell.Current;
            Check(!Ui.English && s.View.Title=="即象AI桌面助手" && s.Find<TextBox>("TaskInput").Text=="Keep me","switch back, preserve draft");
            Scenario(15,!s.Find<Button>("Run").IsVisible && s.Find<TextBox>("TaskInput").Text=="Keep me");
            Check(!s.Find<Button>("Run").IsVisible,"switch invalidates previous plan");
            s.View.Close();app.Shutdown();
        }
    }
}
