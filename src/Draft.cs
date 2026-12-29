using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace Jixiang
{
    sealed class DraftText
    {
        public string Text {get;private set;}
        public string Original {get;private set;}
        public bool HasText {get{return !String.IsNullOrEmpty(Text);}}
        public void Clear(){Text=Original=null;}
        public void Set(Preferences options,string text) {Original=text;Text=options.Correct(text);}
        public void Edit(string text){Text=text;}
        public void Restore(){Text=Original;}
    }

    sealed class Candidates
    {
        readonly Item[] items;
        readonly Target original;
        readonly string verb;
        readonly DateTime expires;
        public Candidates(Target target,Ambiguous ex) {
            original=target;items=ex.Choices;verb=ex.Verb;
            expires=DateTime.UtcNow.AddSeconds(30);
        }
        public Step Select(Target target,Frame frame,int n) {
            if(target!=original || n<1 || n>items.Length || DateTime.UtcNow>expires || frame.Partial ||
                verb=="write" || !items.All(i=>i.Id>=1 && i.Id<=frame.Items.Count && frame.ById(i.Id).Identity==i.Identity &&
                frame.ById(i.Id).Checked==i.Checked && frame.ById(i.Id).Selected==i.Selected))return null;
            var item=frame.ById(items[n-1].Id);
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
            EndSpeech();ResetPlan();marked.Clear();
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
        internal Window DraftWindow() {
            var dialog=new Window{Title=Ui.Pick("本次听写草稿","Session draft"),Owner=View,
                Width=Math.Min(610,SystemParameters.WorkArea.Width-15),Height=Math.Min(410,SystemParameters.WorkArea.Height-15),
                WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=View.FontFamily,
                ShowInTaskbar=false,Background=ColorOf("#F4F7F7")};
            var layout=new DockPanel{Margin=new Thickness(22)};
            var root=new Grid{Background=dialog.Background};root.Children.Add(layout);dialog.Content=root;
            var heading=Note(Ui.Pick("听写草稿","Dictation draft"),"#103F40",21);DockPanel.SetDock(heading,Dock.Top);layout.Children.Add(heading);
            var caption=Note(Ui.Pick("只保留最近一份。新听写会替换它，退出时清除。","Only the last draft is kept. Another dictation replaces it. Closing the app clears it."),"#486461");
            DockPanel.SetDock(caption,Dock.Top);layout.Children.Add(caption);
            var buttons=new WrapPanel{Margin=new Thickness(0,10,0,0)};DockPanel.SetDock(buttons,Dock.Bottom);layout.Children.Add(buttons);
            var box=new TextBox{Text=draftText.Text??"",AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,
                Padding=new Thickness(11),FontSize=16,MaxLength=650,IsUndoEnabled=false,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            layout.Children.Add(box);
            Action<string,Action> add=(name,action)=>{
                var b=new Button{Content=name,FontSize=14,Height=36,Padding=new Thickness(10,3,10,3),Margin=new Thickness(0,3,7,0),
                    Background=ColorOf("#FFFFFF"),Foreground=ColorOf("#0B625B"),BorderBrush=ColorOf("#B7D4CF")};
                b.Click+=(s,e)=>action();buttons.Children.Add(b);
            };
            add(Ui.Pick("仅复制","Copy only"),()=>{
                if(!draftText.HasText)return;
                try {Clipboard.SetText(draftText.Text);caption.Text=Ui.Pick("已复制到系统剪贴板。","Copied to the system clipboard.");}
                catch(Exception){caption.Text=Ui.Pick("剪贴板忙，请重试。","Clipboard busy. Try again.");}
            });
            add(Ui.Pick("恢复原文","Restore"),()=>{if(draftText.Original!=null){draftText.Restore();box.Text=draftText.Text;}});
            add(Ui.Pick("移至指令框","Use as command"),()=>{
                if(!draftText.HasText || draftText.Text.Length>650)return;
                Input.Text=draftText.Text;ResetPlan();dialog.Close();Status(Ui.Pick("请核对后重新预览。","Review and preview the command."));
            });
            add(Ui.Pick("丢弃","Discard"),()=>{box.Clear();draftText.Clear();DraftStatus();dialog.Close();});
            add(Ui.Pick("完成","Done"),()=>dialog.Close());
            box.TextChanged+=(s,e)=>{draftText.Edit(box.Text);DraftStatus();};
            dialog.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)dialog.Close();};
            return dialog;
        }
    }
}
