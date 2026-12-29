using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace Jixiang
{
    static partial class Tests
    {
        static void NewCase(int n,bool value) {Check(value,"N"+n.ToString("00")+(Ui.English?"-en":"-zh-CN"));}
        // N10–N15 require separate desktop and browser fixtures or participants.
        static void RoundThree(){
            var t=new Target();var f=StateFrame();var after=StateFrame(true,true);
            var p=new Preferences{Words="云衫=云杉\nMayple=Maple"};
            NewCase(1,new[]{AccessKind.Unknown,AccessKind.ReadOnly,AccessKind.Blocked,AccessKind.Blank}
                .Select(Eligibility.Describe).Distinct().Count()==4 && Desktop.Inspect(IntPtr.Zero,true)==null &&
                !Desktop.SingleLine("RichEdit",4) && new Preferences{Exclusions="Test.exe"}.Excludes("Test"));
            var draft=new DraftText();var phrase=Ui.Pick("点击发送","click send");
            draft.Set(p,phrase);draft.Edit("First");
            draft.Set(p,"  ");NewCase(2,draft.Text=="First" && draft.Original==phrase && !draft.Previous);
            string clipboard=null;
            draft.Copy(x=>clipboard=x);Check(clipboard=="First" && draft.State==DraftState.Copied,"explicit copy with memory clipboard");
            draft.Edit("First!");Check(draft.State==DraftState.Local,"editing clears copy receipt");
            draft.Edit("First");draft.Set(p,"Mayple");draft.Edit("Second");draft.Swap();
            bool restored=draft.Original==phrase && draft.Text=="First";draft.Swap();
            restored=restored && draft.Original=="Mayple" && draft.Text=="Second";
            draft.State=DraftState.Review;draft.Discard();restored=restored && draft.Text=="First" && !draft.Previous;
            draft.Clear();NewCase(3,restored && draft.Original==null && !draft.HasText && !draft.Previous);
            int calls=0;
            Check(Desktop.ConfirmRead("value",()=>++calls==1?"":"value",CancellationToken.None) && calls==2,"delayed readback without a second write");
            calls=0;
            Check(!Desktop.ConfirmRead("value",()=>++calls==1?"val":"value",CancellationToken.None) && calls==1,"partial readback never retried");
            var names=new Frame();
            for(int i=0;i<51;i++)names.Add(new Item{Key="key"+i,Kind="click",Label="Filter",Region=i==1?"Right":null});
            NewCase(4,ManualGuide.Filter(names.Items,"right").Single().Id==2 && Hints.Crowded(names.Items,820,650) &&
                Hints.Crowded(names.Items.Take(2),820,650) && !ManualGuide.Same(f,after,true) &&
                Commands.Parse(names,Ui.Pick("点击第二个","click two")).Single().Id==2);
            var plan=new List<Step>{new Step(f.ById(1),"check"),new Step(f.ById(2),"select")};
            var guide=new ManualGuide(t,f,plan);
            var already=new ManualGuide(t,after,Commands.Parse(after,"check #1",true));
            var unknown=new ManualGuide(t,f,Commands.Parse(f,"click #5",true));
            NewCase(5,guide.Inspect(t,StateFrame(false,true))==Observation.Unknown && guide.Index==0 &&
                guide.Inspect(t,StateFrame(true))==Observation.Verified && guide.Inspect(t,after)==Observation.Verified &&
                guide.Done && already.Inspect(t,after)==Observation.Already && unknown.Inspect(t,after)==Observation.Unknown &&
                Blocked(()=>Commands.Parse(after,"check #1")));
            var other=new ManualGuide(t,f,plan);
            var altered=StateFrame(true);altered.ById(1).Region="Moved";
            NewCase(6,other.Inspect(new Target(),after)==Observation.Changed && other.Inspect(t,altered)==Observation.Changed &&
                other.Index==0 && new Attempt().Failure(true)==ResultKind.Cancelled);
            string sample=VoiceCheck.Phrase(p.Recognition);
            string hit=Revision.SampleResult(sample,sample);
            NewCase(7,hit==Revision.SampleResult(sample,sample.ToUpperInvariant()+"!") &&
                hit!=Revision.SampleResult(sample,"") && hit!=Revision.SampleResult(sample,"Blue") &&
                Revision.SampleResult("蓝","藍")!=Revision.SampleResult("蓝","蓝"));
            string orig="不要发送 Q4 12.50 A-17 Mayple 云衫",edited=p.Correct(orig);
            var changes=Revision.Changes(orig,edited);
            var dest=new Service("http://127.0.0.1:1234","demo","",false);
            NewCase(8,changes.Count==2 && changes[0].Restore(edited).EndsWith("Mayple 云杉") &&
                changes[1].Restore(edited).EndsWith("Maple 云衫") && Revision.Important(orig)!=Revision.Important(orig.Substring(2)) &&
                Revision.Important(orig)!=Revision.Important(orig.Replace("12.50","12.05")) &&
                dest.Same(dest) && !dest.Same(new Service("http://127.0.0.1:1235","demo","",false)) &&
                !dest.Same(new Service("http://127.0.0.1:1234","different","",false)));
            bool cutoff=false;
            try{LocalSpeech.Recognize(1,"zh",null,CancellationToken.None,null,7);}
            catch(ArgumentOutOfRangeException){cutoff=true;}
            NewCase(9,cutoff && !LocalSpeech.Reusable(30000) && LocalSpeech.Reusable(29999));
            var r=Recipe.Create("Daily",t,after,plan,true);
            r.Pinned=true;p.Routines.Add(r);p.Validate();
            var fork=p.Copy();fork.Routines[0].Pinned=false;
            var preview=Recipe.Create("Preview",t,f,plan);preview.Pinned=true;
            NewCase(16,r.Pinned && r.VerifiedSource && Blocked(preview.Validate) &&
                Blocked(()=>Recipe.Create("Other",t,f,plan,true)));
            var renamed=StateFrame();renamed.ById(2).Label="Later";
            var copy=r.Repair("Copy",t,renamed,1,renamed.ById(2));
            NewCase(17,copy.Bind(t,renamed).Count==2 && !copy.Pinned && !copy.VerifiedSource &&
                copy.Alias==null && r.Parts[1].Match!=copy.Parts[1].Match && Blocked(()=>r.Bind(t,renamed)) &&
                r.Bind(t,after).Count==0 && Blocked(()=>r.Repair("Other",t,renamed,1,renamed.ById(4))) &&
                Blocked(()=>r.Repair("Other",new Target{App="Test",Window=new IntPtr(7)},renamed,1,renamed.ById(2))));
            r.Alias=Ui.Pick("清晨计划","morning plan");r.AliasLanguage=p.Recognition;p.Validate();
            bool bound=Aliases.Resolve(p,r.Alias)==r;p.Language=Ui.Pick("en","zh");
            copy.Alias=r.Alias;copy.AliasLanguage=r.AliasLanguage;p.Routines.Add(copy);
            NewCase(18,bound && Aliases.Resolve(p,r.Alias)==null && Blocked(p.Validate) &&
                new[]{"stop","weight","four","click this","do not","one","A2","计划 plan"}.All(a=>Blocked(()=>Aliases.Check(a,"en"))) &&
                new[]{"亭止","停止","第二个","点击页面","不要","计划 plan"}.All(a=>Blocked(()=>Aliases.Check(a,"zh"))));
        }
        static void ManualChecks(Shell s,Action<string> press) {
            var tasks=s.Find<StackPanel>("Tasks").Children.OfType<Border>().Select(b=>((DockPanel)b.Child).Children.OfType<CheckBox>().Single()).ToArray();
            tasks[2].IsChecked=true;press("CheckStep");
            Check(s.Find<TextBlock>("Progress").Text==Ui.Pick("只读","Read only"),"wrong neighbor cannot advance");
            tasks[0].IsChecked=true;press("CheckStep");
            Check(s.Find<TextBlock>("Progress").Text=="1 / 2","verified first manual step");
            tasks[1].IsChecked=true;press("CheckStep");
            Check(s.Find<TextBlock>("Progress").Text=="2 / 2" && !s.Find<Button>("Run").IsVisible,"manual guide completed without Run");
            press("TakeOver");
            Check(!s.Find<Button>("Run").IsVisible && !s.Find<Button>("CheckStep").IsVisible && s.Find<Button>("Stop").IsEnabled,"takeover clears confirmation");
            press("Stop");press("Guide");press("Reset");press("Guide");
        }
        static void WorkshopChecks(Shell s,Vault storage,Target t,List<Step> plan,string suffix) {
            var after=StateFrame(true,true);
            var recent=new Recent();
            foreach(var step in plan)recent.Record(t,step,new Outcome{State=ResultKind.Verified,Frame=after});
            var ui=new Workshop(s.View,new Profiles(),storage,t,after,null,new string[0],1,recent);
            var w=ui.View;w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-30000;w.Top=-30000;w.ShowActivated=false;
            w.Show();Pump(50);
            ui.Name.Text="Verified list";ui.Add();ui.pin.IsChecked=true;ui.alias.Text=Ui.Pick("清晨计划","morning plan");
            ui.UpdateShortcut();
            var r=ui.Updated.Options.Routines.Single();
            Check(r.VerifiedSource && r.Pinned && r.AliasLanguage==ui.Updated.Options.Recognition,"pin only a verified source and bind language");
            var renamed=StateFrame();renamed.ById(2).Label="New menu";
            ui.ReadFresh=ct=>System.Threading.Tasks.Task.FromResult(renamed);
            ui.DryRun();Pump(60);
            Check(ui.failedStep.Items.Count==1 && (int)ui.failedStep.SelectedItem==2 && ui.replacement.Items.Count==1,"repair UI offers failed step only");
            ui.replacement.SelectedIndex=0;ui.copyName.Text="Copy";ui.copyName.BringIntoView();Pump(60);
            RenderTool(w,"repair"+suffix);ui.Repair();
            Check(ui.Updated.Options.Routines.Count==2 && ui.Updated.Options.Routines[0]==r &&
                !ui.Updated.Options.Routines[1].Pinned && ui.Updated.Options.Routines[1].Bind(t,renamed).Count==2,
                "repaired copy passes full bind and original is untouched");
            w.Close();
        }
        static void IdleCheck() {
            string pack=Path.Combine(Folder,"offline-speech");
            Action free=()=>{
                foreach(var name in Directory.GetFiles(pack,"*.onnx"))
                    using(var stream=new FileStream(name,FileMode.Open,FileAccess.Read,FileShare.None))Check(stream.Length>0,"model lock released");
            };
            foreach(int kind in new[]{1,2}){
                var input=VoiceCheck.Sample("en");
                using(var stop=new CancellationTokenSource()){
                    bool cancelled=false;
                    try {LocalSpeech.Recognize(kind,"en",input,stop.Token,null,2,(n,v)=>stop.Cancel());}
                    catch(OperationCanceledException){cancelled=true;}
                    Check(cancelled,"batch cancelled after stream one");
                }
                free();LocalSpeech.Recognize(kind,"en",input,CancellationToken.None,null,2);free();
            }
            Thread.Sleep(30000);free();Console.WriteLine("OK idle");
        }
    }
}
