using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Jixiang
{
    sealed partial class Shell
    {
        Shortcut shortcut;
        Desktop.Front front;
        Overlay overlay;
        AudioClip quickMic;
        Attempt writing;
        bool armed,checkingHints;
        DateTime nextCheck;
        async void MonitorHints() {
            if(quick==null || checkingHints || front==null || overlay==null || DateTime.UtcNow<nextCheck ||
               profiles.Options.QuickMode>1)return;
            checkingHints=true;var source=quick;var active=front;var ct=source.Token;
            try {await Limited(()=>{active.Revalidate(ct);return true;},source);}
            catch(Exception){if(quick==source)EndQuick(Desktop.Changed().Message);}
            finally {checkingHints=false;nextCheck=DateTime.UtcNow.AddMilliseconds(1100);}
        }
        CancellationTokenSource quick;
        DateTime deadline;
        readonly DispatcherTimer guard=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
        static string Q(string zh,string en){return Ui.Pick(zh,en);}
        static string Fallback {get{return Q("快捷键被占用。请在窗口按 F8，或到语音与设备更换组合键。","Shortcut busy. Use F8 in this window or change the shortcut in Speech & devices.");}}
        void InitKeys() {
            View.SourceInitialized+=(s,e)=>{
                shortcut=new Shortcut(View,InvokeQuick);ApplyKeys();
            };
            View.Activated+=(s,e)=>{if(quick!=null)EndQuick(null);};
            guard.Tick+=(s,e)=>{
                if(quick==null)return;
                if(front==null || !front.Current()){EndQuick(Desktop.Changed().Message);return;}
                MonitorHints();
                if(DateTime.UtcNow>=deadline) {
                    if(quickMic!=null)FinishQuick();else EndQuick(null);
                }
            };
        }
        bool ApplyKeys() {
            if(shortcut==null || shortcut.Set(profiles.Options.Shortcut))return true;
            Status(Fallback,true);return false;
        }
        void ReleaseKeys() {
            EndQuick(null);
            if(shortcut!=null){shortcut.Dispose();shortcut=null;}
        }
        static string CheckWrite {get{return Q("待核对 · 可能已写入。请检查原框，不会补写。","Review the original field. A write may have occurred. No retry.");}}
        void EndQuick(string message) {
            if(quick==null)return;
            var stop=quick;quick=null;guard.Stop();
            if(writing!=null){writing.Stop();if(writing.Sent){message=CheckWrite;draftText.State=DraftState.Review;}}
            stop.Cancel();stop.Dispose();
            if(shortcut!=null)shortcut.Disarm();
            armed=false;front=null;writing=null;
            if(quickMic!=null){quickMic.Dispose();quickMic=null;}
            if(overlay!=null){overlay.Dispose();overlay=null;}
            busy=false;State();
            Status(message??Q("快捷模式已结束。","Shortcut session ended."),message!=null);
        }
        void ShowQuick(string prompt,IEnumerable<Item> items,int seconds) {
            if(!front.Current() || !overlay.Draw(front.Target.App+"   ·   "+prompt,items))throw Desktop.Changed();
            deadline=DateTime.UtcNow.AddSeconds(seconds);
        }
        async void InvokeQuick(bool confirm) {
            if(quick!=null) {
                if(confirm && armed)ConfirmDraft();
                else if(!confirm && quickMic!=null)FinishQuick();
                else if(!confirm)EndQuick(null);
                return;
            }
            if(confirm || draftOpen || closed || busy || preparing || speech!=null || !View.IsEnabled || View.IsActive)return;
            var prefs=profiles.Options;
            int mode=prefs.QuickMode;
            if(mode==3 && !draftText.HasText){Status(Q("请先在「草稿」中输入文字。","Enter text in Draft first."));return;}
            if(guiding && mode>=2){Status(Q("请先退出只读指引。","Exit read-only guidance first."));return;}
            choices=null;recent.Clear();ResetPlan();Discard();
            var source=new CancellationTokenSource();quick=source;var ct=source.Token;busy=true;State();
            try {
                var active=new Desktop.Front(prefs);front=active;
                deadline=DateTime.UtcNow.AddSeconds(12);guard.Start();
                await Limited(()=>{active.Bind(mode>=2,ct);return true;},source);
                ct.ThrowIfCancellationRequested();
                if(!active.Current())throw Desktop.Changed();
                if(mode>=2 && !await Limited(()=>active.Match(ct).Current.Value=="",source))throw Desktop.Changed();
                ct.ThrowIfCancellationRequested();
                if(!active.Current())throw Desktop.Changed();
                var frame=active.Snapshot;
                overlay=new Overlay(frame.Area);
                if(mode==3){OfferDraft();return;}
                bool ready=VoiceCheck.Present(prefs.Engine,prefs.Recognition);
                string tips=ready?Hints.Examples(frame,prefs.Recognition=="zh"):"";
                if(mode==0) {
                    ShowQuick(Q("只读 · 再按关闭","Read only · Press again to close")+
                        (tips==""?"":"\n"+tips),frame.Items,14);
                    return;
                }
                if(!ready)throw new Notice(VoiceCheck.Readiness(prefs.Engine,prefs.Recognition,false));
                ShowQuick((mode==2?Eligibility.Describe(AccessKind.Blank)+"\n":"")+Q("本地收音 · 再按结束，切窗取消","Listening locally · Press again to finish, switch windows to cancel")+
                    (mode==1 && tips!=""?"\n"+tips:""),mode==1?frame.Items.AsEnumerable():new[]{active.Field},10);
                if(!active.Current())throw Desktop.Changed();
                quickMic=new AudioClip(10);
            } catch(Exception ex){if(quick==source)EndQuick(ex is Notice?ex.Message:Desktop.Changed().Message);}
        }
        async void FinishQuick() {
            var source=quick;var ct=source.Token;var active=front;
            var prefs=profiles.Options;var frame=active.Snapshot;
            byte[] audio=null;
            try {
                using(var mic=quickMic){quickMic=null;audio=mic.Finish();}
                ShowQuick(Q("正在本机识别 · 再按取消","Recognizing locally · Press again to cancel"),new Item[0],18);
                int engine=prefs.Engine;string language=prefs.Recognition;
                var result=await Task.Run(()=>VoiceCheck.Decode(engine,language,audio,ct,new SpeechTime(),prefs.QuickMode==1?frame:null),ct);
                ct.ThrowIfCancellationRequested();if(!active.Current())throw Desktop.Changed();
                if(prefs.QuickMode==1) {
                    await Limited(()=>{active.Revalidate(ct);return true;},source);ct.ThrowIfCancellationRequested();
                    var matches=Hints.Locate(frame,result);
                    if(matches.Length==0){EndQuick(Q("已停止或没有匹配项。","Stopped or no matching control."));return;}
                    var title=matches.Length==1?"#"+matches[0].Id+"   "+matches[0].Label:Q("多个候选，请按编号自行选择","Several matches. Choose by number manually.");
                    ShowQuick(Q("只读 · ","Read only · ")+title,matches,12);
                } else {
                    draftText.Set(prefs,result);DraftStatus();
                    if(!await Limited(()=>active.Match(ct).Current.Value=="",source))throw Desktop.Changed();
                    ct.ThrowIfCancellationRequested();OfferDraft();
                }
            }catch(Exception ex){if(quick==source)EndQuick(ex is Notice?ex.Message:Desktop.Changed().Message);}
            finally{if(audio!=null)Array.Clear(audio,0,audio.Length);}
        }
        void OfferDraft() {
            string text=draftText.Text;
            Rules.Allow(front.Field,"write",text);
            if(text.Length>120)throw new Notice(Q("超过 120 个字符，请从草稿中手动复制。","Over 120 characters. Copy manually from Draft."));
            ShowQuick(Eligibility.Describe(AccessKind.Blank)+"\n"+front.Field.Label+"   #"+front.Field.Id+"\n“"+text+"”\n"+
                Q("Ctrl + Alt + Enter 写入一次 · 切窗取消","Ctrl + Alt + Enter to write once · Switch windows to cancel"),
                new[]{front.Field},20);
            if(!shortcut.Arm())throw new Notice(Q("确认键被占用，草稿已保留。","Confirmation shortcut busy. Draft retained."));
            armed=true;
        }
        async void ConfirmDraft() {
            armed=false;shortcut.Disarm();
            var source=quick;var ct=source.Token;var active=front;var ticket=new Attempt();writing=ticket;
            string text=draftText.Text;
            try {
                ShowQuick(Q("正在核对原框","Checking original field"),new[]{active.Field},12);
                bool exact=await Limited(()=>{
                    active.Write(text,ticket,ct);
                    return active.ReadBack(text,ct);
                },source);
                ct.ThrowIfCancellationRequested();
                if(!exact || !active.Current())throw Desktop.Changed();
                writing=null;
                var result=Q("已写入 · 原框文字一致","Written · Original field matches");draftText.State=DraftState.Written;
                Status(result);
                ShowQuick(result,new[]{active.Field},3);
            } catch(Exception){if(quick==source)EndQuick(ticket.Sent?CheckWrite:Q("未写入，草稿已保留。","No write sent. Draft retained."));}
        }
    }
}
