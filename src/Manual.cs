using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace Jixiang
{
    enum Observation { Changed, Unknown, Already, Verified }
    sealed class ManualGuide
    {
        internal readonly Target Target;
        internal readonly Step[] Steps;
        readonly Frame baseline;
        internal int Index;
        internal bool Done {get{return Index==Steps.Length;}}
        public ManualGuide(Target t,Frame f,List<Step> steps) {Target=t;baseline=f;Steps=steps.ToArray();}
        internal static bool Same(Frame a,Frame b,bool state) {
            if(a==null || b==null || a.Partial || b.Partial || a.Area!=b.Area || a.Items.Count!=b.Items.Count)return false;
            return a.Items.All(i=>{
                var j=b.ById(i.Id);
                return i.Identity==j.Identity && i.Bounds==j.Bounds && i.Region==j.Region &&
                    (!state || (i.Checked==j.Checked && i.Selected==j.Selected && i.Kind==j.Kind));
            });
        }
        internal Observation Inspect(Target t,Frame now) {
            if(Done || Target!=t || baseline.Partial || now==null || now.Partial || baseline.Area!=now.Area ||
               Steps.Where((step,index)=>step.Id<1 || step.Id>now.Items.Count ||
                   !step.SameTarget(now.ById(step.Id),index<=Index)).Any())
                return Observation.Changed;
            var s=Steps[Index];
            if(!Attempt.Observable(s.Verb) || Steps.Take(Index).Any(previous=>!Attempt.Matches(previous,now)) || !Attempt.Matches(s,now))return Observation.Unknown;
            bool present=Attempt.Matches(s,baseline);
            Index++;
            return present?Observation.Already:Observation.Verified;
        }
        internal static IEnumerable<Item> Filter(IEnumerable<Item> items,string query) {
            string key=query.Trim();
            if(System.Text.RegularExpressions.Regex.IsMatch(key,@"\A#[0-9]+\z"))
                return items.Where(i=>"#"+i.Id==key);
            return items.Where(i=>i.Location.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0);
        }
    }
    sealed partial class Shell
    {
        ManualGuide manual;
        string[] notes;
        void ManualState(bool idle) {
            var check=Btn("CheckStep");var take=Btn("TakeOver");
            check.Content=Ui.Pick("检查这一步","Check step");
            take.Content=Ui.Pick("我来做","I'll do it");
            check.IsEnabled=idle && manual!=null && !manual.Done;
            Visible(check,manual!=null && !manual.Done);
            Visible(take,notes==null && (plan!=null || manual!=null || activePass!=null || speech!=null || nativeCapture || preparing));
            if(manual!=null || notes!=null || choices!=null)Btn("Stop").IsEnabled=true;
        }
        void TakeOver() {
            var lines=manual!=null?manual.Steps.Skip(manual.Index).Select(s=>s.Title).ToArray():
                plan!=null?plan.Skip(index).Select(s=>s.Title).ToArray():new string[0];
            Cancel(Ui.Pick("已接管 · 授权已撤销，请自行操作。","You’re in control. Permission revoked."));
            inverse=null;notes=lines;
            Text("PlanTitle").Text=Ui.Pick("自行操作","Your turn");
            Visible(Find<StackPanel>("Empty"),false);
            foreach(string line in lines)Steps.Children.Add(Note(line,"#355C5B"));
            if(lines.Length==0)Steps.Children.Add(Note(Ui.Pick("已停止收音","Microphone off"),"#355C5B"));
            State();
        }
        async void CheckStep() {
            var guide=manual;
            if(guide==null || guide.Done || busy || !guiding || preparing || speech!=null)return;
            var token=Begin();
            try {
                var fresh=target.Practice?PracticeFrame():await Limited(()=>Desktop.Read(guide.Target,false,token,true),running);
                token.ThrowIfCancellationRequested();
                if(manual!=guide)return;
                var verdict=guide.Inspect(target,fresh);
                if(verdict==Observation.Changed){ExpireFrame();return;}
                if(verdict==Observation.Unknown) {
                    Status(Ui.Pick("未证实这一步。请核对目标或重新读取。","Step unverified. Check the control or refresh."));return;
                }
                if(target.Practice)current=fresh;else SetFrame(fresh);
                string receipt=verdict==Observation.Already?Ui.Pick("原已满足","Already met"):Ui.Pick("已核对","Verified");
                var b=(Button)Steps.Children[guide.Index-1];
                b.Content=receipt+" · "+guide.Steps[guide.Index-1].Title;b.IsEnabled=false;
                Text("Progress").Text=guide.Index+" / "+guide.Steps.Length;
                if(!guide.Done){
                    Mark(new[]{fresh.ById(guide.Steps[guide.Index].Id)});
                    ((Button)Steps.Children[guide.Index]).BringIntoView();
                }
                Status(receipt+(guide.Done?Ui.Pick(" · 指引完成"," · Guide complete"):Ui.Pick(" · 请自行操作下一步"," · Do the next step manually")));
            } catch(OperationCanceledException){}catch(Exception){if(guide==manual)ExpireFrame();}
            finally{Finish();}
        }
        async void Highlight(Item item) {
            if(busy || preparing || speech!=null || !current.Items.Contains(item))return;
            var prior=current;var t=target;var ct=Begin();
            try {
                var fresh=t.Practice?PracticeFrame():await Limited(()=>Desktop.Read(t,false,ct,true),running);
                ct.ThrowIfCancellationRequested();
                if(t!=target || prior!=current || !ManualGuide.Same(prior,fresh,true)){ExpireFrame();return;}
                Mark(new[]{item});
                Status(Ui.Pick("仅标记 · ","Marked only · ")+item.Location);
            }catch(OperationCanceledException){}catch(Exception){ExpireFrame();}
            finally {Finish();}
        }
    }
}
