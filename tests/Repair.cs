using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace Jixiang
{
    static partial class Tests
    {
        static T ShellField<T>(Shell s,string name) {
            return (T)typeof(Shell).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(s);
        }
        static void RepairChecks(Shell s,Action<string> press) {
            var rows=new Frame();
            for(int j=0;j<12;j++)rows.Add(new Item{Key="choice"+j,Kind="click",Label="Filter"});
            Check(ManualGuide.Filter(rows.Items," #1 ").SequenceEqual(rows.Items.Take(1)),"exact desktop filter excludes 10 through 12");
            Check(!ManualGuide.Filter(rows.Items,"#0").Any(),"invalid number leaves no matches");
            var prior=new Frame{Area=new Rect(10,20,400,300)};
            prior.Add(new Item{Key="c",Kind="check",Label="Books",Checked=false});
            var grant=new VoicePass(new Target{Window=new IntPtr(82)},prior,new[]{new Step(prior.ById(1),"check")});
            var next=new Frame{Area=new Rect(15,20,400,300)};
            next.Add(new Item{Key="c",Kind="check",Label="Books",Checked=false});
            Check(!grant.StillMatches(next),"window drift expires pending voice permissions");
            var tab=new Item{Id=1,Key="t",Kind="select",Label="Tab",Selected=false,Bounds=new Rect(65,10,90,34)};
            var selectTab=new Step(tab,"select");
            tab.Bounds=new Rect(61,6,98,38);
            Check(!selectTab.SameTarget(tab) && selectTab.SameTarget(tab,true),"tab border tolerance only on readback");
            tab.Bounds=new Rect(115,6,98,38);
            Check(!selectTab.SameTarget(tab,true),"moving a tab cannot verify an older selection");
            press("Reset");
            var input=s.Find<TextBox>("Request");
            string replace=Ui.Pick("等一下，第二个","wait, the second one");
            var f=ShellField<Frame>(s,"current");
            var items=f.Items.Take(2).ToArray();
            s.ShowChoices(new Ambiguous(items,"check"));
            var search=(TextBox)s.Find<StackPanel>("Steps").Children[0];search.Text=items[0].Label;
            Check(items[0].Highlighted && !items[1].Highlighted,"highlight only the filtered item");
            s.Accepted(replace,0.95f,false,true);
            Check(!items[0].Highlighted && !items[1].Highlighted,"rejected correction clears outdated highlights");
            Check(!input.Text.EndsWith("#2"),"filter excludes hidden second item");
            s.ShowChoices(new Ambiguous(items,"check"));
            search=(TextBox)s.Find<StackPanel>("Steps").Children[0];search.Text=items[1].Label;
            s.Accepted(Ui.Pick("等一下，第一个","wait, the first one"),0.99f,false,true);
            Check(input.Text.EndsWith("#2") && items[1].Checked!=true,"filtered ordinal retains its original number without executing");
            s.ShowChoices(new Ambiguous(items,"check"));input.Text="Other";s.Accepted(replace,0.99f,false,true);
            Check(!input.Text.EndsWith("#2"),"editing expires candidates");
            press("Reset");press("Guide");press("Preview");press("TakeOver");
            Check(ShellField<List<CheckBox>>(s,"checklist")[0].IsEnabled,"manual takeover leaves practice accessible");
            Check(!s.Find<Button>("Run").IsVisible,"no resume on takeover");
            press("Stop");press("Guide");press("Reset");
            var settings=ShellField<Profiles>(s,"profiles");
            var speech=CreateProfile("Synthetic",Protocol.Transcription);
            string oldSpeech=settings.Speech;
            settings.Items.Add(speech);settings.Speech=speech.Id;
            press("Guide");
            Check(!s.Find<Button>("Dictate").IsEnabled || s.Find<Button>("Dictate").Content.ToString()!=Ui.Pick("模型听写","AI dictation"),"read-only guide has no model dictation path");
            settings.Items.Remove(speech);settings.Speech=oldSpeech;
            press("Guide");press("Reset");
            f=ShellField<Frame>(s,"current");
            var t=new Target{Window=new IntPtr(53)};
            var step=new Step(f.ById(1),"check");
            var pass=new VoicePass(t,f,new[]{step});
            s.Accepted(Ui.Pick("停止！","Stop!"),0.99f,false,true,pass);
            Check(pass.Count==0,"punctuated stop revokes permission");
            pass=new VoicePass(t,f,new[]{step});f.Partial=true;
            Check(!pass.StillMatches(f),"partial read cannot retain a grant");
            bool refused=false;try{f.Resolve(step);}catch(Notice){refused=true;}
            Check(refused,"partial frame cannot resolve action");
            f.Partial=false;f.ById(1).Region="Other";
            refused=false;try{f.Resolve(step);}catch(Notice){refused=true;}
            Check(refused,"region change invalidates old action");
            Check(!pass.StillMatches(f),"region change expires remaining voice permissions");
            f.ById(1).Region=step.Region;f.ById(1).Bounds=new Rect(9,10,90,19);
            refused=false;try{f.Resolve(step);}catch(Notice){refused=true;}
            Check(refused,"relocated control invalidates old action");
            var d=new Frame();for(int i=0;i<30;i++)d.Add(new Item{Label="button"+i,Kind="click",Key="b"+i});
            refused=false;try{Commands.Parse(d,"点击第十十个");}catch(Notice){refused=true;}
            Check(refused,"malformed spoken number is rejected");
            var before=new Frame();before.Add(new Item{Key="n",Label="label",Kind="check",Checked=false});
            var old=new Step(before.ById(1),"check");
            var moved=new Frame();moved.Add(new Item{Key="a",Label="a",Kind="click"});moved.Add(new Item{Key="n",Label="label",Kind="check",Checked=true});
            Check(!Attempt.Matches(old,moved),"renumbered readback cannot report original row verified");
            var original=new DraftText();original.Set(new Preferences(),"draft");original.Edit("edited");original.Set(new Preferences(),"second");original.Swap();
            Check(original.Text=="edited" && original.Original=="draft","restore prior edit and raw transcript");
            press("Reset");
        }
    }
}
