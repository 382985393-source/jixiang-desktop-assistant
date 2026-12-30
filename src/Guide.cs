using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Jixiang
{
    sealed partial class Shell
    {
        bool guiding,mini;
        Rect normal;
        double minW,minH;
        bool maximized;
        readonly HashSet<int> marked=new HashSet<int>();
        readonly DispatcherTimer positionWatch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(380)};
        void ConnectTools() {
            Btn("Routines").Content=Ui.Pick("常用流程","Routines");
            Btn("Speaking").Content=Ui.Pick("语音与设备","Speech & devices");
            Btn("History").Content=Ui.Pick("执行记录","History");
            Btn("Mini").Content=Ui.Pick("悬浮条","Mini bar");
            Btn("Revert").Content=Ui.Pick("还原预览","Undo preview");
            Btn("ExpandBar").Content=Ui.Pick("展开","Expand");
            Btn("StripStop").Content=Ui.Pick("停止","Stop");
            Btn("Mini").Click+=(s,e)=>Compact(true);
            Btn("ExpandBar").Click+=(s,e)=>Compact(false);
            Btn("StripPinned").Content=Ui.Pick("已固定","Pinned");
            Btn("StripPinned").Click+=(s,e)=>PinnedMenu();
            Btn("StripDraft").Content=Ui.Pick("只记文字","Draft only");
            Btn("StripDraft").Click+=(s,e)=>OpenDraft();
            Btn("StripTalk").Click+=(s,e)=>Listen(false);
            Btn("StripStop").Click+=(s,e)=>Cancel(Ui.T("已停止。已发出的操作无法撤回。"));
            Btn("Revert").Click+=(s,e)=>UndoPreview();
            Btn("Speaking").Click+=(s,e)=>Studio(0);
            Btn("Routines").Click+=(s,e)=>Studio(1);
            Btn("History").Click+=(s,e)=>Studio(2);
            Btn("Guide").Click+=(s,e)=>{
                if(busy || speech!=null || preparing)return;
                choices=null;guiding=!guiding;ResetPlan();ClearMarks();
                if(current.Picture!=null){if(guiding)Paint();else Discard();}
                Status(guiding?Ui.Pick("只读指引 · 输入动作或选择控件，再查看指引。","Guide only · Enter a command or select a control, then preview."):
                    Ui.Pick("已退出指引，请重新预览并确认。","Guide closed. Preview and confirm again."));
            };
            positionWatch.Tick+=(s,e)=>{
                if(!draftOpen && !busy && !closed && !target.Practice && current!=null && current.Area.Width>0 && !Desktop.InPlace(target,current))
                    ExpireFrame();
            };
            View.Loaded+=(s,e)=>positionWatch.Start();
            View.Closed+=(s,e)=>positionWatch.Stop();
        }
        void ExpireFrame() {
            inverse=null;Cancel(Ui.T("窗口已移动，请重新截图。"));
            SetFrame(new Frame());
            Status(Ui.Pick("窗口已变化，旧编号失效。请重新读取。","Window changed. Refresh before using numbers."),true);
        }
        void ToolbarState(bool idle) {
            foreach(string name in new[]{"Guide","Routines","Speaking","History","Revert","StripDraft","StripPinned"})Btn(name).IsEnabled=idle;
            Visible(Btn("StripPinned"),profiles.Options.Routines.Any(r=>r.Pinned && r.VerifiedSource));
            Btn("Guide").Content=guiding?Ui.Pick("退出指引","Exit guide"):Ui.Pick("教我做","Guide me");
            Btn("Guide").Background=ColorOf(guiding?"#DDF3ED":"#FFFFFF");
            Text("Route").Text=guiding?Ui.Pick("只读 · 不执行","Read only"):
                current.Picture!=null?Ui.Pick("提问将附图","Image attached"):
                Ui.Pick("预览在本机完成","Local preview");
            Btn("Preview").Content=guiding?Ui.Pick("查看指引","Show steps"):Ui.T("预览步骤");
            Visible(Btn("Revert"),!guiding && inverse!=null && plan==null);
            if(guiding) {
                Btn("Run").IsEnabled=false;
                Btn("Ask").IsEnabled=Btn("Capture").IsEnabled=false;
                Live.IsEnabled=Btn("Reset").IsEnabled=Btn("Add").IsEnabled=TaskBox.IsEnabled=false;
            }
            Text("StripWindow").Text=(guiding?Ui.Pick("指引 · ","Guide · "):"")+target.Display;
            Text("StripWindow").ToolTip=Text("StripWindow").Text;
            Btn("StripStop").IsEnabled=Btn("Stop").IsEnabled;
            Btn("StripTalk").IsEnabled=Btn("Talk").IsEnabled;
            Btn("StripTalk").Content=nativeCapture?Ui.Pick("结束","Finish"):speech!=null?Ui.Pick("静音","Mute"):preparing?Ui.Pick("准备中","Starting"):Ui.Pick("说话 F8","Talk F8");
            if(mini && plan!=null && index<plan.Count && !needsReview && idle)
                Text("StripNext").Text=Ui.Pick("展开核对 · ","Expand to review · ")+plan[index].Title;
        }
        void Compact(bool on) {
            if(on==mini)return;
            mini=on;
            if(on) {
                maximized=View.WindowState==WindowState.Maximized;
                if(maximized)View.WindowState=WindowState.Normal;
                normal=new Rect(View.Left,View.Top,View.Width,View.Height);
                minW=View.MinWidth;minH=View.MinHeight;
                View.MinWidth=525;View.MinHeight=79;View.Width=Math.Min(735,SystemParameters.WorkArea.Width-8);View.Height=83;
                View.ResizeMode=ResizeMode.NoResize;View.Topmost=true;
                Text("StripNext").Text=Text("Status").Text;
            } else {
                View.Topmost=false;View.ResizeMode=ResizeMode.CanResize;View.MinWidth=minW;View.MinHeight=minH;
                View.Left=normal.Left;View.Top=normal.Top;View.Width=normal.Width;View.Height=normal.Height;
                if(maximized)View.WindowState=WindowState.Maximized;
            }
            Visible(Find<Grid>("Full"),!mini);Visible(Find<Border>("Strip"),mini);State();
        }
        void ClearMarks() {
            marked.Clear();
            foreach(var item in current.Items)item.Highlighted=false;
        }
        void Mark(IEnumerable<Item> choices) {
            ClearMarks();
            foreach(var i in choices){marked.Add(i.Id);i.Highlighted=true;}
            if(current.Picture!=null){Photo(true);Paint();}
            else if(!target.Practice && marked.Count!=0)List.ScrollIntoView(current.ById(marked.First()));
        }
        internal void ShowChoices(Ambiguous ex) {
            ResetPlan();
            choices=new Candidates(target,ex);
            Mark(ex.Choices);
            Text("PlanTitle").Text=Ui.Pick("请选择编号","Choose a number");
            Visible(Find<StackPanel>("Empty"),false);
            var active=choices;
            var search=new TextBox{MaxLength=64,Height=32,Padding=new Thickness(7,4,7,4),Margin=new Thickness(0,0,0,4)};
            System.Windows.Automation.AutomationProperties.SetName(search,Ui.Pick("筛选名称或区域","Filter name or section"));
            Steps.Children.Add(search);
            Action filter=()=>{
                while(Steps.Children.Count>1)Steps.Children.RemoveAt(1);
                if(choices!=active)return;
                var matches=active.Filter(search.Text);
                Text("Progress").Text=matches.Count+" / "+ex.Choices.Length;
                foreach(var match in matches) {
                    var b=new Button{Content=match.Location,HorizontalContentAlignment=HorizontalAlignment.Left,
                        Margin=new Thickness(0,3,0,3),ToolTip=match.Location};
                    b.Click+=(s,e)=>{if(choices==active && Steps.Children.Contains(b))Highlight(match);};
                    Steps.Children.Add(b);
                }
                if(matches.Count==1)Highlight(matches[0]);else Mark(matches);
            };
            search.TextChanged+=(s,e)=>filter();filter();State();
            Text("PlanTitle").Text=Ui.Pick("筛选名称或区域","Filter name or section");
            Status(ex.Message);
        }
        void Explain(List<Step> steps) {
            ResetPlan();
            if(!target.Practice && !Desktop.InPlace(target,current)){ExpireFrame();return;}
            if(mini)Compact(false);
            var choices=steps.Select(s=>current.Resolve(s,true)).ToList();
            if(current.Picture!=null)Discard();
            manual=new ManualGuide(target,current,steps);State();
            Mark(choices);
            Text("PlanTitle").Text=Ui.Pick("操作指引","Guide");
            Text("Progress").Text=Ui.Pick("只读","Read only");
            Visible(Find<StackPanel>("Empty"),false);
            foreach(var i in steps) {
                var b=new Button{Content=i.Title,ToolTip=i.Title,Margin=new Thickness(0,3,0,3),Foreground=ColorOf("#086F63")};
                b.Click+=(s,e)=>{if(!busy && guiding && manual!=null)Highlight(current.ById(i.Id));};
                Steps.Children.Add(b);
            }
            Status(Ui.Pick("自行操作后点「检查这一步」。","Perform the step yourself, then choose Check step."));
        }
        void Locate(Item match) {
            if(!guiding || (!target.Practice && !Desktop.InPlace(target,current))){ExpireFrame();return;}
            ResetPlan();if(mini)Compact(false);
            Text("PlanTitle").Text=Ui.Pick("操作指引","Guide");
            Text("Progress").Text=Ui.Pick("只读","Read only");
            Visible(Find<StackPanel>("Empty"),false);
            Steps.Children.Add(Note("#"+match.Id+"   "+match.Label+" · "+match.Caption,"#075F56"));
            Mark(new[]{match});
            Status(Ui.Pick("已标记控件。请自行操作。","Control marked. Use it manually."));
        }
        bool TrySpecial(string phrase) {
            if(CorrectChoice(phrase))return true;
            string command=phrase.Trim().TrimEnd('.','。').ToLowerInvariant();
            if(command=="显示编号" || command=="show numbers") {
                if(current.Picture!=null)Paint();else Photo(false);
                Status(Ui.Pick("当前列表已标号。可手动截取窗口查看位置。","Numbers shown. Capture the window to see positions."));
                return true;
            }
            if(guiding) {
                var find=System.Text.RegularExpressions.Regex.Match(command.TrimEnd('?','？'),
                    @"^(?:(?:where is\s+|find\s+|找到|查找)\s*(.+)|(.+?)\s*(?:在哪里|在哪))$");
                if(find.Success) {
                    string label=(find.Groups[1].Value+find.Groups[2].Value).Trim();
                    var matches=current.Items.Where(c=>String.Equals(label,c.Label,StringComparison.OrdinalIgnoreCase)).ToArray();
                    if(matches.Length==0)throw new Notice(Ui.Pick("未找到同名控件，请刷新或核对名称。","No control with this name. Refresh or check its label."));
                    if(matches.Length>1)throw new Ambiguous(matches);
                    Locate(matches[0]);return true;
                }
            }
            return TryRoutine(phrase);
        }
    }
}
