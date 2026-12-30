using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Jixiang
{
    enum ResultKind { Verified, Review, Blocked, Cancelled }

    // Conservative boundary: once the handoff starts we cannot guarantee cancellation.
    sealed class Attempt
    {
        int phase;
        public bool Sent {get {return Interlocked.CompareExchange(ref phase,0,0)==1;}}
        public void BeginDispatch() {
            if(Interlocked.CompareExchange(ref phase,1,0)!=0)throw new OperationCanceledException();
        }
        public void Stop() {Interlocked.CompareExchange(ref phase,2,0);}
        public ResultKind Failure(bool stopped) {
            Stop();
            return Sent?ResultKind.Review:stopped?ResultKind.Cancelled:ResultKind.Blocked;
        }
        public static bool Observable(string verb) {
            return verb=="check" || verb=="uncheck" || verb=="select" || verb=="expand" || verb=="collapse";
        }
        public static bool Matches(Step s,Frame view) {
            if(view==null || view.Partial || !Observable(s.Verb))return false;
            var same=view.Items.Where(i=>i.Identity==s.Identity).Take(2).ToArray();
            if(same.Length!=1 || !s.SameTarget(same[0],true))return false;
            Item item=same[0];
            switch(s.Verb) {
                case "check":return item.Checked==true;
                case "uncheck":return item.Checked==false;
                case "select":return item.Selected==true;
                case "expand":return item.Kind=="collapse";
                case "collapse":return item.Kind=="expand";
            }
            return false;
        }
        public static Step Inverse(Step s,Frame view) {
            if(!Matches(s,view) || s.Verb=="select")return null;
            var item=view.Items.Single(i=>i.Identity==s.Identity);
            if(item.Id!=s.Id)return null;
            string verb=s.Verb=="check"?"uncheck":s.Verb=="uncheck"?"check":s.Verb=="expand"?"collapse":"expand";
            return new Step(item,verb);
        }
        internal static async Task<Frame> Observe(Step step,Func<Task<Frame>> read,CancellationToken ct,int budget=1900) {
            var clock=Stopwatch.StartNew();
            Frame frame;
            do {
                await Task.Delay(120,ct);
                frame=await read();
                ct.ThrowIfCancellationRequested();
                if(!Observable(step.Verb)||Matches(step,frame))return frame;
            } while(clock.ElapsedMilliseconds<budget);
            return frame;
        }
    }
    sealed class Outcome
    {
        public ResultKind State;
        public Frame Frame;
        public long Milliseconds;
        public string Reason;
        public string Label {
            get {
                switch(State) {
                    case ResultKind.Verified:return Ui.Pick("已验证","Verified");
                    case ResultKind.Review:return Ui.Pick("待核对","Needs review");
                    case ResultKind.Cancelled:return Ui.Pick("已取消","Cancelled");
                    default:return Ui.Pick("已阻止","Blocked");
                }
            }
        }
        public string Receipt(Step step) {
            // No text field values, target names, recognized phrases or model responses.
            string evidence="";
            if(Attempt.Observable(step.Verb)) {
                var match=Frame==null || Frame.Partial?new Item[0]:Frame.Items.Where(i=>i.Identity==step.Identity).Take(2).ToArray();
                evidence="   ·   "+(match.Length==1 && step.SameTarget(match[0],true)?match[0].Caption:Ui.Pick("未读到状态","State unavailable"));
            }
            return "#"+step.Id+"  "+Ui.T(Rules.Chinese(step.Verb))+"   ·   "+Label+evidence+"   ·   "+Milliseconds+" ms";
        }
    }

    sealed partial class Shell
    {
        readonly Queue<string> receipts=new Queue<string>();
        Step inverse;
        bool needsReview;
        static readonly SemaphoreSlim workers=new SemaphoreSlim(2,2);
        internal async Task<Outcome> ApplyExternal(Target selected,Step step,CancellationTokenSource source) {
            var ticket=new Attempt();
            var token=source.Token;
            var watch=Stopwatch.StartNew();
            var result=new Outcome();
            using(token.Register(ticket.Stop)) {
                try {
                    if(guiding || target!=selected || selected.Practice || closed)
                        throw new Notice(Ui.Pick("当前模式不允许执行。","Cannot act in this mode."));
                    var snapshot=current;
                    await Limited(()=>{Desktop.Execute(selected,step,token,()=>{
                        if(!Desktop.InPlace(selected,snapshot))throw new Notice(Ui.Pick("窗口已变化，请重新读取。","Window changed. Refresh before acting."));
                        ticket.BeginDispatch();
                    });return true;},source);
                    token.ThrowIfCancellationRequested();
                    result.Frame=await Attempt.Observe(step,()=>Limited(()=>Desktop.Read(selected,false,token),source),token);
                    token.ThrowIfCancellationRequested();
                    result.State=result.Frame!=null && snapshot.Area==result.Frame.Area && Attempt.Matches(step,result.Frame)
                        ?ResultKind.Verified:ResultKind.Review;
                } catch(Exception ex) {
                    result.State=ticket.Failure(ex is OperationCanceledException);
                    if(result.State==ResultKind.Blocked && ex is Notice)result.Reason=ex.Message;
                }
            }
            result.Milliseconds=watch.ElapsedMilliseconds;
            return result;
        }
        readonly Recent recent=new Recent();
        void Record(Step step,Outcome result,bool undo) {
            recent.Record(target,step,result);
            if(receipts.Count==24)receipts.Dequeue();
            receipts.Enqueue(result.Receipt(step));
            inverse=undo && result.State==ResultKind.Verified?Attempt.Inverse(step,result.Frame):null;
        }
        void Report(Step step,Outcome result,List<Step> remaining) {
            ResetPlan();
            needsReview=result.State==ResultKind.Review && remaining!=null && remaining.Count>0 && result.Frame!=null;
            if(needsReview)plan=remaining;
            var note=result.State==ResultKind.Review?
                Ui.Pick("操作可能已生效。请核对目标窗口，不会自动重试。","The action may have taken effect. Check the target. No automatic retry."):
                result.Reason??Ui.Pick("没有发出操作。","No action was sent.");
            Text("PlanTitle").Text=Ui.T("执行记录");
            Visible(Find<StackPanel>("Empty"),false);
            Steps.Children.Add(Note(result.Receipt(step),"#93472F",15));
            Steps.Children.Add(Note(note,"#475F64"));
            if(needsReview)Btn("Run").Content=Ui.Pick("已核对，重新预览剩余步骤","Reviewed · Preview remaining steps");
            Status(result.Label+" · "+note,result.State!=ResultKind.Cancelled);
            State();
        }
        async void UndoPreview() {
            if(inverse==null||busy||guiding||speech!=null||preparing)return;
            var prior=inverse;inverse=null;ResetPlan();
            var token=Begin();
            try {
                var fresh=target.Practice?PracticeFrame():await Limited(()=>Desktop.Read(target,false,token),running);
                token.ThrowIfCancellationRequested();
                fresh.Resolve(prior);
                if(!target.Practice)SetFrame(fresh);else current=fresh;
                Input.Text=Ui.T(Rules.Chinese(prior.Verb))+" #"+prior.Id;
                Present(new List<Step>{prior});
                Status(Ui.Pick("还原预览 · 核对后再确认。","Undo preview · Confirm after review."));
            } catch(OperationCanceledException){} catch(Exception ex){Error(ex);}
            finally {Finish();}
        }
        async void Recheck() {
            var rest=plan;
            ResetPlan();
            var token=Begin();
            try {
                var frame=await Limited(()=>Desktop.Read(target,false,token),running);
                token.ThrowIfCancellationRequested();
                foreach(var step in rest)frame.Resolve(step);
                SetFrame(frame);
                Present(rest);
            } catch(OperationCanceledException) {} catch(Exception ex){Error(ex);}
            finally {Finish();}
        }
    }
}
