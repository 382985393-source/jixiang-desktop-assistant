using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace Jixiang
{
    enum DraftState { Local, Copied, Written, Review }
    sealed class DraftText
    {
        public string Text {get;private set;}
        public string Original {get;private set;}
        string last,raw;
        public DraftState State;
        public bool HasText {get{return !String.IsNullOrEmpty(Text);}}
        public bool Previous {get{return !String.IsNullOrEmpty(last);}}
        public void Clear(){Text=Original=last=raw=null;State=DraftState.Local;}
        public void Set(Preferences options,string text) {
            if(String.IsNullOrWhiteSpace(text) || text.Length>650)return;
            var corrected=options.Correct(text);
            if(HasText){last=Text;raw=Original;}
            Original=text;Text=corrected;State=DraftState.Local;
        }
        public void Copy(Action<string> send){
            if(!HasText)return;
            send(Text);State=DraftState.Copied;
        }
        public void Swap(){
            if(!Previous)return;
            var t=Text;var o=Original;Text=last;Original=raw;last=t;raw=o;State=DraftState.Local;
        }
        public void Discard(){Text=Original=null;State=DraftState.Local;Swap();}
        public void Edit(string text){if(Text!=text)State=DraftState.Local;Text=text;}
        public void Restore(){Edit(Original);}
        public string Receipt {
            get{
                switch(State) {
                    case DraftState.Copied:return Ui.Pick("已复制到系统剪贴板","Copied to clipboard");
                    case DraftState.Written:return Ui.Pick("已写入并核对","Written and verified");
                    case DraftState.Review:return Ui.Pick("待核对 · 请查看原框，不会重试","Review the original field · No retry");
                    default:return Ui.Pick("只生成草稿","Draft only");
                }
            }
        }
    }

    sealed class Candidates
    {
        readonly Item[] items;
        Item[] visible;
        readonly Target original;
        readonly string verb;
        readonly DateTime expires;
        public Candidates(Target target,Ambiguous ex) {
            original=target;visible=items=ex.Choices;verb=ex.Verb;
            expires=DateTime.UtcNow.AddSeconds(30);
        }
        public System.Collections.Generic.List<Item> Filter(string query) {
            visible=ManualGuide.Filter(items,query).ToArray();
            return visible.ToList();
        }
        public Step Select(Target target,Frame frame,int n) {
            if(target!=original || n<1 || n>visible.Length || DateTime.UtcNow>expires || frame.Partial ||
                verb=="write" || !items.All(i=>i.Id>=1 && i.Id<=frame.Items.Count && frame.ById(i.Id).Identity==i.Identity &&
                frame.ById(i.Id).Region==i.Region && frame.ById(i.Id).Bounds==i.Bounds && frame.ById(i.Id).Kind==i.Kind &&
                frame.ById(i.Id).Checked==i.Checked && frame.ById(i.Id).Selected==i.Selected))return null;
            var item=frame.ById(visible[n-1].Id);
            if(item.Kind=="write")return null;
            return new Step(item,verb??(item.Kind=="check" && item.Checked==true?"uncheck":item.Kind=="scroll"?"down":item.Kind));
        }
        internal static int Number(string text) {
            var s=text.Trim().TrimEnd('。','.','！','!').Trim().ToLowerInvariant();
            for(int n=1;n<=4;n++) {
                if(Regex.IsMatch(s,@"^(?:(?:等一下|等等|不对)[，, ]*)?(?:换成|换|选)?第"+"一二三四"[n-1]+"个$") ||
                   Regex.IsMatch(s,@"^(?:wait[, ]+)?(?:(?:use|choose|switch to) )?(?:the )?"+Commands.SpokenNumber(n,true)+@" one$"))return n;
            }
            return 0;
        }
    }

    sealed partial class Shell
    {
        internal DraftText draftText=new DraftText();
        Candidates choices;
        internal bool CorrectChoice(string command) {
            int n=Candidates.Number(command);
            if(n==0){choices=null;return false;}
            var previous=choices;choices=null;
            if(!target.Practice && !Desktop.InPlace(target,current))previous=null;
            if(busy){Cancel(Ui.Pick("已停止。请核对已发出的操作。","Stopped. Review any action already sent."));return true;}
            EndSpeech();ResetPlan();ClearMarks();
            try {
                if(previous!=null && (target.Practice || Desktop.InPlace(target,current))) {
                    var step=previous.Select(target,current,n);
                    if(step!=null) {
                        var item=current.ById(step.Id);
                        if(guiding){Locate(item);return true;}
                        Input.Text=Ui.T(Rules.Chinese(step.Verb))+" #"+item.Id;
                        Mark(new[]{item});
                        Status(Ui.Pick("已改选。请重新预览并确认。","Choice changed. Preview again and confirm."));
                        return true;
                    }
                }
            } catch(Notice){}
            Input.Clear();Status(Ui.Pick("没有本轮候选。请先指定控件。","No current choices. Name the control first."));
            return true;
        }
        void DraftStatus() {
            Btn("Drafts").Content=Ui.Pick("草稿","Draft")+(draftText.HasText?" •":"");
        }
        bool draftOpen;
        void OpenDraft() {
            if(draftOpen || busy || speech!=null || preparing || quick!=null)return;
            draftOpen=true;
            try {
                Cancel(Ui.Pick("只记文字 · 已结束之前的操作","Draft only · Previous session ended"));
                DraftWindow().ShowDialog();
            } finally {draftOpen=false;DraftStatus();Status(draftText.Receipt);}
        }
        internal Window DraftWindow() {
            var dialog=new Window{Title=Ui.Pick("本次听写草稿","Session draft"),Owner=View,
                Width=Math.Min(665,SystemParameters.WorkArea.Width-15),Height=Math.Min(495,SystemParameters.WorkArea.Height-15),
                WindowStartupLocation=WindowStartupLocation.CenterScreen,FontFamily=View.FontFamily,
                MinWidth=390,MinHeight=385,ShowInTaskbar=false,Background=ColorOf("#F4F7F7")};
            var layout=new DockPanel{Margin=new Thickness(20)};
            var root=new Grid{Background=dialog.Background};root.Children.Add(layout);dialog.Content=root;
            var heading=Note(Ui.Pick("本次听写草稿","Session draft"),"#103F40",21);DockPanel.SetDock(heading,Dock.Top);layout.Children.Add(heading);
            var caption=Note("","#086F63");DockPanel.SetDock(caption,Dock.Top);layout.Children.Add(caption);
            var buttons=new WrapPanel{Margin=new Thickness(0,10,0,0)};DockPanel.SetDock(buttons,Dock.Bottom);layout.Children.Add(buttons);
            var panel=new StackPanel();layout.Children.Add(new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            panel.Children.Add(Note(Ui.Pick("仅本机 · 不读取其他窗口。保留两份草稿，退出清空。","Local only · No window access. Both drafts clear on exit."),"#486461",13));
            var original=Note("","#425F62",14);panel.Children.Add(original);
            var box=new TextBox{Text=draftText.Text??"",AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,
                Padding=new Thickness(11),FontSize=16,Height=122,MaxLength=650,IsUndoEnabled=false,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            panel.Children.Add(box);
            var caution=Note("","#994223",13);panel.Children.Add(caution);
            var changes=new WrapPanel();panel.Children.Add(changes);
            Func<WrapPanel,string,Action,Button> button=(row,name,action)=>{
                var b=new Button{Content=name,FontSize=14,Height=36,Padding=new Thickness(10,3,10,3),Margin=new Thickness(0,3,7,0),
                    Background=ColorOf("#FFFFFF"),Foreground=ColorOf("#0B625B"),BorderBrush=ColorOf("#B7D4CF")};
                b.Click+=(s,e)=>action();row.Children.Add(b);return b;
            };
            var prefs=profiles.Options.Copy();
            CancellationTokenSource session=null;AudioClip clip=null;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(10)};
            Button record=null,previous=null,stop=null;
            string start=Ui.Pick("本地听写 10 秒","Dictate · 10 s");
            Action refresh=()=>{
                previous.IsEnabled=draftText.Previous;
                caption.Text=draftText.Receipt;
                string raw=draftText.Original;
                original.Text=raw==null?"":Ui.Pick("原文   ","Original   ")+raw;
                changes.Children.Clear();
                var diff=Revision.Changes(raw,box.Text);
                caution.Text=diff.Count==0?"":(Revision.Important(raw)!=Revision.Important(box.Text)?
                    Ui.Pick("请核对数字、专名和否定词。点一处还原。","Check numbers, names and negations. Select a change to undo."):
                    Ui.Pick("请核对变更，点一处还原。","Review changes. Select one to undo."));
                foreach(var d in diff.Take(12)) {
                    string current=box.Text;
                    var undo=button(changes,d.ToString(),()=>{
                        if(box.Text!=current || session!=null)return;
                        var value=d.Restore(current);
                        if(value.Length<=650)box.Text=value;
                        else caption.Text=Ui.Pick("最多 650 个字符。","Limit 650 characters.");
                    });
                    undo.MaxWidth=310;undo.ToolTip=d.ToString();
                }
            };
            Action clean=()=>{
                timer.Stop();
                if(session!=null){session.Cancel();session.Dispose();session=null;}
                if(clip!=null){clip.Dispose();clip=null;}
                record.Content=start;box.IsReadOnly=false;changes.IsEnabled=true;
                foreach(Button b in buttons.Children)b.IsEnabled=true;
                stop.IsEnabled=false;refresh();
            };
            Action finish=async ()=>{
                if(clip==null)return;
                timer.Stop();var owner=session;var ct=owner.Token;byte[] bytes=null;
                string message=null;
                try {
                    using(var mic=clip){clip=null;bytes=mic.Finish();}
                    record.IsEnabled=false;caption.Text=Ui.Pick("麦克风已关 · 正在本机识别","Mic off · Processing locally");
                    var result=await Task.Run(()=>VoiceCheck.Decode(prefs.Engine,prefs.Recognition,bytes,ct,new SpeechTime()),ct);
                    ct.ThrowIfCancellationRequested();
                    if(session!=owner || !dialog.IsActive)return;
                    draftText.Set(prefs,result);box.Text=draftText.Text;DraftStatus();
                } catch(Exception ex){message=ex is Notice?ex.Message:VoiceCheck.Failed;}
                finally {
                    if(bytes!=null)Array.Clear(bytes,0,bytes.Length);
                    if(session==owner){clean();if(message!=null)caption.Text=message;}
                }
            };
            timer.Tick+=(s,e)=>finish();
            record=button(buttons,start,()=>{
                if(clip!=null){finish();return;}
                if(session!=null || !dialog.IsActive)return;
                try {
                    if(!VoiceCheck.Present(prefs.Engine,prefs.Recognition)){caption.Text=VoiceCheck.Readiness(prefs.Engine,prefs.Recognition,false);return;}
                    clip=new AudioClip(10);session=new CancellationTokenSource();
                    foreach(Button b in buttons.Children)b.IsEnabled=b==record || b==stop;
                    box.IsReadOnly=true;changes.IsEnabled=false;
                    caption.Text=Ui.Pick("本地收音 · 切窗取消","Listening locally · Switch windows to cancel");
                    record.Content=Ui.Pick("结束听写","Finish");timer.Start();
                }catch(Exception ex){clean();caption.Text=ex is Notice?ex.Message:VoiceCheck.Failed;}
            });
            record.Background=ColorOf("#086F63");record.Foreground=ColorOf("#FFFFFF");
            stop=button(buttons,Ui.Pick("取消收音","Cancel mic"),clean);stop.IsEnabled=false;
            previous=button(buttons,Ui.Pick("上一份","Previous"),()=>{draftText.Swap();box.Text=draftText.Text??"";refresh();});
            button(buttons,Ui.Pick("仅复制","Copy only"),()=>{
                if(!draftText.HasText)return;
                try {draftText.Copy(Clipboard.SetText);refresh();}
                catch(Exception){caption.Text=Ui.Pick("剪贴板忙，请重试。","Clipboard busy. Try again.");}
            });
            button(buttons,Ui.Pick("恢复原文","Restore"),()=>{if(draftText.Original!=null){draftText.Restore();box.Text=draftText.Text;}});
            button(buttons,Ui.Pick("移至指令框","Use as command"),()=>{
                if(!draftText.HasText || draftText.Text.Length>650)return;
                Input.Text=draftText.Text;ResetPlan();dialog.Close();
            });
            button(buttons,Ui.Pick("丢弃","Discard"),()=>{draftText.Discard();box.Text=draftText.Text??"";refresh();DraftStatus();});
            button(buttons,Ui.Pick("完成","Done"),()=>dialog.Close());
            box.TextChanged+=(s,e)=>{draftText.Edit(box.Text);DraftStatus();refresh();};
            dialog.Deactivated+=(s,e)=>{if(session!=null)clean();};
            dialog.Closing+=(s,e)=>clean();
            dialog.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;if(session!=null)clean();else dialog.Close();}};
            refresh();return dialog;
        }
    }
}
