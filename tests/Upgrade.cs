using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Speech.Synthesis;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Jixiang
{
    static partial class Tests
    {
        static Frame StateFrame(bool tick=false,bool selected=false,bool expanded=false) {
            var f=new Frame();
            f.Add(new Item{Key="a",Label="Blue",Kind="check",Checked=tick});
            f.Add(new Item{Key="b",Label="Details",Kind="select",Selected=selected});
            f.Add(new Item{Key="c",Label="Filters",Kind=expanded?"collapse":"expand"});
            f.Add(new Item{Key="d",Label="Notes",Kind="write"});
            f.Add(new Item{Key="e",Label="Search",Kind="click"});
            return f;
        }
        static bool Blocked(Action test){try{test();return false;}catch(Notice){return true;}}
        static void Scenario(int id,bool success) {
            Check(success,"T"+id.ToString("00")+(Ui.English?"-en":"-zh-CN"));
        }
        static void Cases() {
            var f=StateFrame();var changed=StateFrame(true,true,true);
            var check=new Step(f.ById(1),"check");
            var select=new Step(f.ById(2),"select");
            var branch=new Step(f.ById(3),"expand");
            var write=new Step(f.ById(4),"write","private-draft");
            var click=new Step(f.ById(5),"click");
            Scenario(1,Attempt.Matches(check,changed)&&!Attempt.Matches(check,f)&&
                Attempt.Matches(new Step(changed.ById(1),"uncheck"),f));
            Scenario(2,!Attempt.Matches(select,f)&&Attempt.Matches(select,changed)&&
                Blocked(()=>new Step(changed.ById(2),"select")));
            Scenario(3,Attempt.Matches(branch,changed)&&!Attempt.Matches(branch,f)&&
                Attempt.Matches(new Step(changed.ById(3),"collapse"),f));
            var time=Stopwatch.StartNew();int reads=0;
            var delayed=Attempt.Observe(check,()=>{reads++;return Task.FromResult(time.ElapsedMilliseconds>=600?changed:f);},CancellationToken.None).GetAwaiter().GetResult();
            Scenario(4,reads>1 && Attempt.Matches(check,delayed));
            var attempt=new Attempt();attempt.BeginDispatch();
            var unknown=new Outcome{State=attempt.Failure(false)};
            Scenario(5,!Attempt.Matches(write,changed)&&unknown.State==ResultKind.Review&&
                !unknown.Receipt(write).Contains(write.Value));
            Scenario(6,!Attempt.Matches(click,changed) && !Attempt.Observable("click") && !Attempt.Observable("up"));
            var next=StateFrame(true);
            Scenario(7,Attempt.Matches(check,next)&&next.Resolve(select).Key=="b"&&Blocked(()=>changed.Resolve(select)));
            var timeout=Attempt.Observe(check,()=>Task.FromResult(f),CancellationToken.None,165).GetAwaiter().GetResult();
            Scenario(8,!Attempt.Matches(check,timeout)&&attempt.Failure(true)==ResultKind.Review);
            var dup=StateFrame();dup.Add(new Item{Key="new",Label="Blue",Kind="check",Checked=false});
            Scenario(9,Blocked(()=>Commands.Parse(dup,Ui.Pick("勾选 Blue","check Blue"))));
            var swapped=StateFrame();swapped.ById(1).Id=2;swapped.ById(2).Id=1;
            Scenario(10,Blocked(()=>swapped.Resolve(check)));
            var target=new Target{Window=new IntPtr(17),App="demo"};
            var pass=new VoicePass(target,f,new[]{check});
            Scenario(11,Blocked(()=>pass.Use(new Target{Window=new IntPtr(18)},Ui.Pick("勾选 Blue","check Blue"),1)));
            var partial=StateFrame(true);partial.Partial=true;
            Scenario(12,!Attempt.Matches(check,partial)&&Desktop.Excluded("sample",Ui.Pick("密码","Password")) &&
                Blocked(()=>new Step(new Item{Kind="click",Label="Pay now"},"click")));
            var before=new Attempt();before.Stop();bool stopped=false;
            try{before.BeginDispatch();}catch(OperationCanceledException){stopped=true;}
            Scenario(13,stopped && before.Failure(true)==ResultKind.Cancelled && attempt.Failure(true)==ResultKind.Review);
            var phrase=Ui.Pick("勾选 Blue","check Blue");
            pass.Use(target,phrase,1);
            var expired=new VoicePass(target,f,new[]{check});
            typeof(VoicePass).GetField("Until").SetValue(expired,DateTime.UtcNow.AddSeconds(-1));
            Scenario(14,Blocked(()=>pass.Use(target,phrase,1)) && Blocked(()=>expired.Use(target,phrase,1)));
            Scenario(16,Blocked(()=>Planner.Decode(Wrap("{\"steps\":[{\"id\":88,\"op\":\"click\"}]}"),false,f)) &&
                Blocked(()=>Planner.Decode(Wrap("{\"steps\":[{\"id\":5,\"op\":\"click\"}],\"extra\":1}"),false,f)) &&
                Planner.Decode(Wrap("{\"answer\":\"Done\"}"),false,f).Steps==null);
            Check(Attempt.Inverse(check,changed).Verb=="uncheck"&&Attempt.Inverse(select,changed)==null &&
                Attempt.Inverse(branch,changed).Verb=="collapse"&&Attempt.Inverse(click,f)==null,"only reversible evidence can be undone");
            Check(Blocked(()=>f.Resolve(Attempt.Inverse(check,changed))),"external change invalidates undo");
            var routine=Recipe.Create("Filters",target,f,new List<Step>{check,select,branch});
            Check(routine.Bind(target,f).Count==3 && routine.Bind(target,changed).Count==0 &&
                routine.Bind(target,next).Count==2,"semantic recipe skips satisfied state");
            Check(Blocked(()=>routine.Bind(target,swapped)) && Blocked(()=>routine.Bind(target,dup)) &&
                Blocked(()=>routine.Bind(target,partial)) && Blocked(()=>routine.Bind(new Target(),f)),"routine rejects stale and ambiguous structure");
            Check(Blocked(()=>Recipe.Create("Invalid",target,f,new List<Step>{check,write})) &&
                Blocked(()=>Recipe.Create("Invalid",target,f,new List<Step>{check,click})),"no inputs or generic actions in saved routine");
            var legacy=Path.Combine(Folder,Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(legacy,"private"));
            var payload=System.Text.Encoding.UTF8.GetBytes(@"{""Version"":1,""Items"":[],""Planning"":null,""Vision"":null,""Speech"":null,""Remember"":true}");
            var bytes=System.Security.Cryptography.ProtectedData.Protect(payload,null,System.Security.Cryptography.DataProtectionScope.CurrentUser);
            var legacyFile=Path.Combine(legacy,"private","profiles.bin");File.WriteAllBytes(legacyFile,bytes);
            var migrated=new Vault(legacy).Load();
            Check(migrated.Remember && migrated.Options.Engine==0 && migrated.Options.Routines.Count==0 &&
                migrated.Options.Language=="auto" && bytes.SequenceEqual(File.ReadAllBytes(legacyFile)),"read legacy v0.3 settings without writing");
            var vault=new Vault(Path.Combine(Folder,Guid.NewGuid().ToString("N")));
            var set=vault.Load();
            set.Options.Routines.Add(routine);
            set.Options.Language=Ui.English?"zh":"en";
            set.Options.Words="云衫=云杉\nsample=Maple";
            set.Options.Exclusions="example.exe,writer";
            set.Options.Engine=2;set.Options.Hold=true;set.Remember=true;vault.Apply(set);
            var restored=vault.Load().Options;
            Check(restored.Excludes("EXAMPLE") && restored.Excludes("writer") && !restored.Excludes("writer2") &&
                restored.Hold && restored.Engine==2 && restored.Recognition==(Ui.English?"zh":"en") && restored.Routines.Single().Bind(target,next).Count==2,
                "preferences plus routines in encrypted storage");
            Check(restored.Correct("云衫 sample example")=="云杉 Maple example","dictation only glossary");
            restored.Engine=3;Reject(restored.Validate,"invalid pack rejected");restored.Engine=0;
            restored.Words="不要=请";Reject(restored.Validate,"cannot replace negation");
            Check(SpeechCorrection.IsUncertain("不是这个，改成第二个")&&SpeechCorrection.IsUncertain("no, wait")&&
                !SpeechCorrection.IsUncertain("check Blue"),"pause on correction");
            Check(Commands.Parse(f,Ui.Pick("select Details","选择 Details")).Single().Id==2,"cross-language command");
        }

        static async Task DiagnosticsTests() {
            using(var timeout=new CancellationTokenSource(15000)){
                var token=timeout.Token;
                var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();
                try {
                    var url="http://127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port;
                    var chat=new Service(url,"demo",DemoKey,Protocol.Chat);
                    string cursor;
                    var claims=new Dictionary<string,string>();
                    Transport.ReadCatalog(chat,@"{""data"":[{""id"":""demo"",""capabilities"":{""vision"":true}}]}",out cursor,claims);
                    Check(claims.ContainsKey("demo"),"structured capability claim");
                    var plan=Challenge.Create(ProbeType.Planning,"en");
                    var task=plan.Run(chat,token);
                    var sent=await Respond(listener,Wrap("{\"steps\":[{\"op\":\"check\",\"id\":2}]}"));
                    Check(await task && sent.Contains("Indigo") && !sent.Contains("image_url"),"live protocol diagnostic sends only synthetic controls");
                    var vision=Challenge.Create(ProbeType.Vision,"zh");
                    var query=vision.Run(chat,token);
                    sent=await Respond(listener,Wrap("{\"answer\":\""+vision.Expected+"\"}"));
                    Check(await query && sent.Contains("data:image/png"),"image challenge verified");
                    var mismatch=vision.Run(chat,token);await Respond(listener,Wrap("{\"answer\":\"0\"}"));
                    Check(!await mismatch,"do not infer vision from a catalog");
                    foreach(string language in new[]{"zh","en"}){
                        var audio=Challenge.Create(ProbeType.Dictation,language);
                        using(var synth=new SpeechSynthesizer())
                        if(!synth.GetInstalledVoices().Any(v=>v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName==language)){
                            Console.WriteLine("SKIP speech probe "+language);continue;
                        }
                        var request=audio.Run(new Service(url,"demo",DemoKey,Protocol.Transcription),token);
                        sent=await Respond(listener,"{\"text\":\""+audio.Prompt+".\"}");
                        Check(await request && sent.Contains("RIFF"),"diagnostic synthetic audio "+language);
                    }
                }finally{listener.Stop();}
            }
        }
        static void RenderTool(Window w,string name) {
            w.UpdateLayout();var root=(FrameworkElement)w.Content;
            var image=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
            image.Render(root);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
            using(var output=File.Create(Path.Combine(Folder,name+".png")))encoder.Save(output);
        }
        static bool HasVoice(string lang) {
            using(var synth=new System.Speech.Synthesis.SpeechSynthesizer())
                return synth.GetInstalledVoices().Any(v=>v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName==lang);
        }
        static void ToolsUi(Shell s,Action<string> press) {
            RepairChecks(s,press);
            var suffix=Ui.English?"-en":"-zh";
            var draft=s.Find<TextBox>("Request");
            var run=s.Find<Button>("Run");
            press("Reset");press("Guide");press("Preview");Pump(70);
            Check(!run.IsVisible&&!run.IsEnabled && s.Find<StackPanel>("Steps").Children.Count==2,"read-only guidance shows two steps");
            press("Run");Pump(80);
            Check(s.Find<TextBlock>("Count").Text.EndsWith("0 / 3"),"guide rejects executor even on raised event");
            Render(s,"guide"+suffix);
            ManualChecks(s,press);
            draft.Text=Ui.Pick("整理照片在哪里？","Where is Photos?");press("Preview");
            Check(!run.IsVisible && s.Find<StackPanel>("Steps").Children.Count==1 &&
                s.Find<TextBlock>("Progress").Text==Ui.Pick("只读","Read only"),"local where-is lookup is read only");
            press("Sample");
            press("Guide");Check(!run.IsVisible,"exiting guide needs a new preview");
            press("Preview");press("Mini");Pump(120);
            Check(s.Find<Border>("Strip").IsVisible && !s.Find<Grid>("Full").IsVisible &&
                s.Find<Button>("StripStop").IsVisible,"compact bar with stop");
            Render(s,"bar"+suffix);press("ExpandBar");Pump(90);
            var prefs=new Profiles();var target=new Target();
            var store=new Vault(Path.Combine(Folder,"prefs-"+Guid.NewGuid().ToString("N")));
            store.Load();
            var f=StateFrame();var list=new List<Step>{new Step(f.ById(1),"check"),new Step(f.ById(2),"select")};
            WorkshopChecks(s,store,target,list,suffix);
            var window=new Workshop(s.View,prefs,store,target,f,list,new string[0],0);
            var w=window.View;w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-30000;w.Top=-30000;w.ShowActivated=false;
            w.Show();Pump(75);
            window.Words.Text="云衫=云杉";
            RenderTool(w,"speech"+suffix);
            if(LocalSpeech.Present(1) && HasVoice(Ui.English?"en":"zh")) {
                window.Engine.SelectedIndex=1;window.Trial(false);
                for(int turn=0;turn<240 && !window.TrialComplete;turn++)Pump(50);
                Check(window.TrialComplete,"synthetic trial shows a timed local preview "+suffix);
                RenderTool(w,"sample"+suffix);
                window.CancelTrial();Check(!window.TrialComplete,"trial cleared "+suffix);
            }
            window.Tabs.SelectedIndex=4;Pump(55);RenderTool(w,"shortcut"+suffix);
            ReleaseWindows(s,suffix);
            window.Tabs.SelectedIndex=1;window.Name.Text="Morning";window.Add();Pump(75);
            Check(window.Updated.Options.Routines.Count==1 && prefs.Options.Routines.Count==0,"edit a routine without modifying active settings");
            window.DryRun();Pump(60);
            Check(window.MatchResult.Text.Split('\n').Length==2 && window.Updated.Options.Routines.Count==1 && !run.IsVisible,"dry run preserves pending routine and cannot dispatch");
            RenderTool(w,"routines"+suffix);
            window.Remove();Check(window.Updated.Options.Routines.Count==0,"remove staged routine");w.Close();
            var apply=new Workshop(s.View,prefs,store,target,f,list,new string[0],0);
            w=apply.View;w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-30000;w.Top=-30000;w.ShowActivated=false;
            w.ContentRendered+=(sender,args)=>{
                if(LocalSpeech.Present(1))apply.Engine.SelectedIndex=1;
                apply.Words.Text="云衫=云杉";apply.Hold.IsChecked=true;apply.Language.SelectedIndex=1;apply.Apply();
            };
            Check(w.ShowDialog()==true && apply.Updated.Options.Language=="zh" && apply.Updated.Options.Hold,"apply independent speech language");
            Check(apply.Updated.Options.Engine==(LocalSpeech.Present(1)?1:0),"save selected local engine");
            var privateBook=(Profiles)typeof(Shell).GetField("profiles",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(s);
            privateBook.Options.Words="云衫=云杉";
            s.PreviewTranscript(Ui.Pick("勾选 #1。","Check #1."),false);
            Check(run.IsVisible && s.Find<TextBlock>("Count").Text.EndsWith("0 / 3"),"offline command previews only");
            s.PreviewTranscript(Ui.Pick("不要勾选 #1","do not check #1"),false);
            Check(!run.IsVisible && s.Find<TextBlock>("Count").Text.EndsWith("0 / 3"),"offline negation drops preview");
            s.PreviewTranscript("云衫",true);Check(s.draftText.Text=="云杉" && draft.Text!="云杉" && !run.IsVisible,"corrected dictation never executes");
            s.draftText.Restore();Check(s.draftText.Text=="云衫","restore raw transcript");
            press("Reset");
            var demo=new Frame();
            demo.Add(new Item{Label=Ui.T("整理照片"),Key="a",Kind="check",Checked=false});
            demo.Add(new Item{Label=Ui.T("校对字幕"),Key="b",Kind="check",Checked=false});
            privateBook.Options.Routines.Add(Recipe.Create("Demo",new Target(),demo,new List<Step>{new Step(demo.ById(1),"check"),new Step(demo.ById(2),"check")}));
            s.PreviewTranscript(Ui.Pick("流程 Demo。","Routine Demo."),false);
            Check(run.IsVisible && s.Find<StackPanel>("Steps").Children.Count==2 && s.Find<TextBlock>("Count").Text.EndsWith("0 / 3"),
                "offline routine matches fresh controls without dispatch");
            var alias=Ui.Pick("清晨计划","morning plan");
            privateBook.Options.Routines[0].Alias=alias;privateBook.Options.Routines[0].AliasLanguage=privateBook.Options.Recognition;
            s.Accepted(alias,0.4f,false,true);
            Check(!run.IsVisible,"low-confidence alias does not create a plan");
            s.Accepted(alias,0.99f,false,true);
            Check(run.IsVisible && s.Find<TextBlock>("Count").Text.EndsWith("0 / 3"),"confident alias previews without acting");
            privateBook.Options.Routines.Clear();
            press("Reset");draft.Text=Ui.Pick("勾选 #1","check #1");press("Preview");press("Run");
            Until(()=>s.Find<Button>("Revert").IsVisible,"verified single step offers undo");
            press("Revert");Check(run.IsVisible && s.Find<TextBlock>("Count").Text.EndsWith("1 / 3"),"undo is preview only");
            press("Run");Until(()=>!run.IsVisible&&s.Find<TextBlock>("Count").Text.EndsWith("0 / 3"),"confirmed undo");
            press("Reset");press("Preview");Pump(70);
            var recipe=Recipe.Create("Morning",target,
                (Frame)typeof(Shell).GetField("current",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(s),
                (List<Step>)typeof(Shell).GetField("plan",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(s));
            privateBook.Options.Routines.Add(recipe);
            draft.Text=Ui.Pick("流程 Morning","routine Morning");press("Preview");Pump(70);
            Check(run.IsVisible&&s.Find<TextBlock>("Count").Text.EndsWith("0 / 3"),"routine name resolves a preview only");
            press("Run");Until(()=>s.Find<TextBlock>("Count").Text.EndsWith("2 / 3")&&!run.IsVisible,"verified routine completed");
            press("Reset");
            var consent=Challenge.Create(ProbeType.Vision,"en").Confirm(s.View,new Service("https://example.invalid","demo",DemoKey,Protocol.Chat));
            var body=(DockPanel)consent.Content;
            Check(((Button)((StackPanel)body.Children[0]).Children[0]).IsCancel,"live probe defaults to cancel");
        }
    }
}
