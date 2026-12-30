using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Speech.Recognition;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: AssemblyTitle("Jixiang AI Desktop Assistant")]
[assembly: AssemblyProduct("Jixiang AI Desktop Assistant")]
[assembly: AssemblyVersion("1.0.0.5")]
[assembly: AssemblyInformationalVersion("1.0.0-rc.5")]

namespace Jixiang
{
    sealed partial class Shell
    {
        [STAThread]
        public static int Main() {
            Desktop.SetDpi();
            System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.SystemDefault;
            var app=new Application();
            try {
                var shell=new Shell();
                app.DispatcherUnhandledException+=(s,e)=>{
                    e.Handled=true;
                    (Current??shell).Cancel(Ui.T("操作未完成，请检查目标窗口后重试。"));
                };
                return app.Run(shell.View);
            } catch(Exception) {
                MessageBox.Show(Ui.T("启动失败，请检查 Windows 桌面组件和 .NET Framework 4.8。"),Ui.T("即象AI桌面助手"));
                return 1;
            }
        }

        internal static Window Load(string file) {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
                return Ui.WindowFrom(stream);
        }
        public readonly Window View=Load("Main.xml");
        internal T Find<T>(string name) where T:FrameworkElement {return (T)View.FindName(name);}
        Button Btn(string name) {return Find<Button>(name);}
        TextBlock Text(string name) {return Find<TextBlock>(name);}
        TextBox Input {get {return Find<TextBox>("Request");}}
        TextBox TaskBox {get {return Find<TextBox>("TaskInput");}}
        ComboBox Picker {get {return Find<ComboBox>("Windows");}}
        CheckBox Live {get {return Find<CheckBox>("Live");}}
        ListBox List {get {return Find<ListBox>("Items");}}
        StackPanel Steps {get {return Find<StackPanel>("Steps");}}
        static Brush ColorOf(string hex) {return (Brush)new BrushConverter().ConvertFromString(hex);}
        static Visibility Show(bool b) {return b?Visibility.Visible:Visibility.Collapsed;}
        static TextBlock Note(string text,string ink,double size=14) {
            return new TextBlock{Text=text,Foreground=ColorOf(ink),FontSize=size,TextWrapping=TextWrapping.Wrap,
                VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,4,5,5)};
        }
        static void Visible(FrameworkElement element,bool yes) {element.Visibility=Show(yes);}
        readonly Target local=new Target();
        Target target;
        Frame current=new Frame();
        List<Step> plan;
        int index;
        Profiles profiles=new Profiles();
        Vault vault=new Vault(AppDomain.CurrentDomain.BaseDirectory);
        CancellationTokenSource running;
        SpeechRecognitionEngine speech;
        bool busy,changing,closed,preparing;
        readonly List<CheckBox> checklist=new List<CheckBox>();
        internal static Shell Current;
        public Shell(bool loadSettings=true) {
            Current=this;
            var area=SystemParameters.WorkArea;
            double ratio=Math.Min(1,Math.Min((area.Width-10)/View.MinWidth,(area.Height-10)/View.MinHeight));
            if(ratio<1) {
                ((FrameworkElement)View.Content).LayoutTransform=new ScaleTransform(ratio,ratio);
                View.MinWidth*=ratio;View.MinHeight*=ratio;
            }
            View.Width=Math.Min(View.Width,area.Width-8);
            View.Height=Math.Min(View.Height,area.Height-8);
            View.SizeChanged+=(s,e)=>{Find<Border>("RequestBox").Height=e.NewSize.Height/ratio<650?53:83;};
            target=local;
            Picker.Items.Add(local); Picker.SelectedIndex=0;
            Picker.ToolTip=local.Display;
            Picker.DropDownOpened+=(s,e)=>RefreshWindows();
            Picker.SelectionChanged+=(s,e)=>{
                if(changing || Picker.SelectedItem==null || Picker.SelectedItem==target) return;
                Change((Target)Picker.SelectedItem);
            };
            Btn("Minimize").Click+=(s,e)=>View.WindowState=WindowState.Minimized;
            Btn("Maximize").Click+=(s,e)=>View.WindowState=View.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
            Btn("Close").Click+=(s,e)=>View.Close();
            View.StateChanged+=(s,e)=>{
                if(View.WindowState==WindowState.Minimized) Cancel(Ui.T("已暂停，恢复后请重新预览。"));
            };
            View.Deactivated+=(s,e)=>{if(speech!=null || preparing || recording!=null) Cancel(Ui.T("窗口失去焦点，已关闭麦克风。"));};
            View.Closing+=(s,e)=>{closed=true; ReleaseKeys();draftText.Clear(); Cancel(Ui.T("已停止"));profiles=new Profiles();};
            View.PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.Escape) {e.Handled=true;Cancel(Ui.T("已停止。已发出的操作无法撤回。"));}
                if(e.Key==Key.F8) {
                    e.Handled=true;
                    if(!e.IsRepeat)Listen(false,null,profiles.Options.Hold);
                }
            };
            View.PreviewKeyUp+=(s,e)=>{if(e.Key==Key.F8 && holding) {e.Handled=true;ReleaseF8();}};
            DraftStatus();Btn("Drafts").Click+=(s,e)=>OpenDraft();
            Input.TextChanged+=(s,e)=>{
                Visible(Btn("Sample"),true);Visible(Btn("Sample2"),target.Practice);
                Visible(Text("Hint"),Input.Text.Length==0);
                if(marked.Count>0 && !busy){ClearMarks();if(current.Picture!=null)Paint();}
                if(!busy && !preparing && speech==null && (plan!=null || Steps.Children.Count!=0)) ResetPlan();
            };
            Input.KeyDown+=(s,e)=>{if(e.Key==Key.Enter && !busy && speech==null) {e.Handled=true;Preview();}};
            TaskBox.TextChanged+=(s,e)=>Visible(Text("TaskHint"),TaskBox.Text.Length==0);
            TaskBox.KeyDown+=(s,e)=>{if(e.Key==Key.Enter) {e.Handled=true;AddManual();}};
            Btn("Add").Click+=(s,e)=>AddManual();
            Btn("Reset").Click+=(s,e)=>ResetTasks();
            Btn("Sample").Click+=(s,e)=>Sample(false);
            Btn("Sample2").Click+=(s,e)=>Sample(true);
            Btn("Read").Click+=(s,e)=>Read(false);
            Btn("Controls").Click+=(s,e)=>Photo(false);
            Btn("Capture").Click+=(s,e)=>Read(true);
            Btn("Discard").Click+=(s,e)=>{Discard();Status(Ui.T("已清除截图。"));};
            var filter=Find<TextBox>("FilterList");
            Text("FilterLabel").Text=Ui.Pick("筛选名称或区域","Filter name or section");
            System.Windows.Automation.AutomationProperties.SetName(filter,Text("FilterLabel").Text);
            filter.TextChanged+=(s,e)=>{
                if(busy || current==null || target.Practice || speech!=null || preparing)return;
                choices=null;ResetPlan();
                var matches=ManualGuide.Filter(current.Items,filter.Text).ToList();
                List.ItemsSource=matches;ClearMarks();
                if(matches.Count==1 && filter.Text.Trim()!="")Highlight(matches[0]);
                Text("Details").Text=matches.Count+" / "+current.Items.Count;
            };
            List.SelectionChanged+=(s,e)=>{
                if(!busy && speech==null && List.SelectedItem is Item) {
                    if(List.SelectedItems.Count==1) Suggest((Item)List.SelectedItem);
                    else {Input.Clear();Status(Ui.T("已选择 ")+List.SelectedItems.Count+Ui.T(" 项 · 最多授权 6 个非输入控件。"));}
                }
                State();
            };
            ConnectTools();InitKeys();
            Btn("TakeOver").Click+=(s,e)=>TakeOver();
            Btn("CheckStep").Click+=(s,e)=>CheckStep();
            Btn("Arm").Click+=(s,e)=>Arm();
            Btn("Locale").Content=Ui.English?"中文":"English";
            Btn("Locale").Click+=(s,e)=>SwitchLanguage();
            Btn("Settings").Click+=(s,e)=>Configure();
            Btn("Talk").Click+=(s,e)=>Listen(false);
            Btn("Dictate").Click+=(s,e)=>Dictate();
            Btn("Clear").Click+=(s,e)=>{Input.Clear();ResetPlan();Status(Ui.T("已清除指令与预览。"));};
            Btn("Preview").Click+=(s,e)=>Preview();
            Btn("Ask").Click+=(s,e)=>Ask();
            Btn("Stop").Click+=(s,e)=>Cancel(Ui.T("已停止。已发出的操作无法撤回。"));
            Btn("Run").Click+=(s,e)=>Execute();
            Live.IsChecked=true;
            ResetTasks();
            Sample(false);
            Status(Ui.T("练习窗口 · 未读取其他窗口，麦克风已关闭"));
            if(loadSettings)try {profiles=vault.Load();} catch(Notice e) {Error(e);}
            State();
        }
        void Status(string s,bool error=false) {
            var b=Text("Status");
            b.Text=s; b.ToolTip=s;Text("StripNext").Text=s;Text("StripNext").ToolTip=s; b.Foreground=ColorOf(error?"#A8422C":"#475F64");
        }
        void Error(Exception e) {
            Status(e is Notice ? e.Message : Ui.T("操作未完成，请检查窗口、权限或模型设置。"),true);
        }
        void State() {
            bool idle=!busy && speech==null && !preparing;
            Picker.IsEnabled=idle;
            foreach (var name in new[]{"Locale","Add","Reset","Read","Clear","Ask","Sample","Sample2","Settings","Preview","Capture","Discard","Run","Dictate"})
                Btn(name).IsEnabled=idle;
            Input.IsReadOnly=!idle;
            TaskBox.IsEnabled=idle;
            List.IsEnabled=Find<TextBox>("FilterList").IsEnabled=idle;
            Steps.IsEnabled=choices==null || idle;
            Live.IsEnabled=idle && profiles.Options.Engine==0 && !profiles.Options.Hold;
            Btn("Talk").IsEnabled=(!busy && !preparing) || nativeCapture;
            Text("TalkLabel").Text=nativeCapture || speech!=null?Ui.T("结束收音   F8"):preparing?Ui.T("准备中…"):Ui.T("说指令   F8");
            if(profiles.Options.Engine!=0 && !preparing && speech==null && !nativeCapture)
                Text("TalkLabel").Text=(profiles.Options.Engine==1?"SenseVoice":"Whisper")+"   F8";
            if(profiles.Options.Hold && !preparing && !nativeCapture && speech==null)Text("TalkLabel").Text=Ui.Pick("按住 F8 说话","Hold F8 to talk");
            Btn("Talk").Background=ColorOf(!nativeCapture && speech==null?"#086F63":"#A74534");
            Btn("Stop").IsEnabled=!idle||plan!=null;
            Visible(Btn("Run"),!guiding && plan!=null && index<plan.Count);
            Text("Mode").Text=profiles.Items.Count==0?Ui.T("本地指令"):Ui.T("模型已配置");
            Btn("Ask").Content=current.Picture==null?Ui.T("交给模型"):Ui.T("连同截图提问");
            Btn("Dictate").Content=recording!=null?Ui.Pick("结束录音","Finish audio"):
                guiding?Ui.Pick("本地听写","Local dictation"):profiles.Speech==null?Ui.T("自由听写"):Ui.Pick("模型听写","AI dictation");
            Btn("Dictate").IsEnabled=idle || (recording!=null && (!nativeCapture || nativeDictate));
            if(nativeCapture && !nativeDictate)Btn("Dictate").Content=Ui.Pick("听写","Dictate");
            Visible(Btn("Discard"),current.Picture!=null);
            Visible(Live,target.Practice && profiles.Options.Engine==0 && !profiles.Options.Hold);
            Visible(Btn("Arm"),!target.Practice);
            Btn("Arm").IsEnabled=idle && !guiding && !current.Partial && current.Picture==null && List.SelectedItems.Count>0 &&
                List.SelectedItems.Count<=6 && List.SelectedItems.Cast<Item>().All(i=>i.Kind!="write");
            Btn("Sample").Content=target.Practice?Ui.T("试试两步指令"):Ui.T("选取首个控件");
            Visible(Btn("Sample2"),target.Practice);
            Btn("Drafts").IsEnabled=idle;
            Visible(Btn("Reset"),target.Practice);
            Visible(Find<Border>("Practice"),target.Practice);
            Visible(Find<Grid>("External"),!target.Practice);
            foreach(var cb in checklist) cb.IsEnabled=idle && (!guiding || notes!=null || (manual!=null && !manual.Done));
            ManualState(idle);
            ToolbarState(idle);
        }
        void Cancel(string message) {
            if(quick!=null){EndQuick(message);return;}
            recent.Clear();choices=null;ClearMarks();
            if(running!=null) running.Cancel();
            CancelRecording();
            EndSpeech();
            ResetPlan();
            if(!target.Practice) Discard();
            Status(message);
        }
        void ResetPlan(bool keepCandidates=false) {
            if(!keepCandidates)choices=null;
            manual=null;notes=null;needsReview=false;plan=null; index=0; Steps.Children.Clear();
            Visible(Find<StackPanel>("Empty"),true);
            Text("Progress").Text="";
            Text("PlanTitle").Text=Ui.T("操作预览");
            State();
        }
        void DrawSteps() {
            bool complete=index>=plan.Count;
            Steps.Children.Clear();
            Visible(Find<StackPanel>("Empty"),false);
            Text("Progress").Text=Ui.English ?
                (complete?"Done / "+index:"Step "+(index+1)+" of "+plan.Count) :
                complete?"已执行 "+index+" 步":"第 "+(index+1)+" 步 / 共 "+plan.Count+" 步";
            Text("PlanTitle").Text=complete?Ui.T("执行记录"):Ui.T("操作预览");
            FrameworkElement focus=null;
            for(int j=0;j<plan.Count;j++) {
                var step=plan[j];
                var stack=new StackPanel();
                stack.Children.Add(Note((j<index?"✓   ": (j+1)+"   ")+step.Title,j==index?"#075F56":"#516B6B"));
                if (step.Verb=="write" && j>=index) stack.Children.Add(Note(step.Detail,"#3D5658",13));
                var row=new Border{Padding=new Thickness(10,3,5,3),CornerRadius=new CornerRadius(7),
                    Background=ColorOf(j==index?"#E8F5F1":"#FFFFFF"),Child=stack};
                Steps.Children.Add(row); if(j==index)focus=row;
            }
            if(focus!=null) {Steps.UpdateLayout();focus.BringIntoView();}
            if(!complete) Btn("Run").Content=Ui.English ?
                (target.Practice?(plan.Count==1?"Run 1 step":"Run "+plan.Count+" steps"):"Confirm step "+(index+1)) :
                target.Practice?"确认执行 "+plan.Count+" 步":"确认第 "+(index+1)+" 步";
            if(complete) plan=null;
            State();
        }
        void Present(List<Step> steps) {
            if(current.Partial)throw new Notice(Ui.Pick("控件读取不全，请缩小范围后重新读取。","Incomplete control list. Narrow the view and refresh."));
            if(guiding){Explain(steps);return;}
            plan=steps;index=0;DrawSteps();
            if(mini){ToolbarState(true);return;}
            Status(target.Practice?Ui.T("只操作练习清单。"):Ui.T("请核对窗口和控件。填写将替换原内容，每次只执行一步。"));
        }
        void Preview() {
            ResetPlan();
            try {
                if(target.Practice) current=PracticeFrame();
                if(!target.Practice && current.Area.Width>0 && !Desktop.InPlace(target,current)){ExpireFrame();return;}
                if(!TrySpecial(Input.Text))Present(Commands.Parse(current,Input.Text,guiding));
            } catch(Ambiguous ex) {ShowChoices(ex);} catch(Exception ex) {Error(ex);}
        }
        void Sample(bool add) {
            if(!target.Practice) { if(current.Items.Count!=0) Suggest(current.Items[0]);return;}
            if(add) Input.Text=Ui.T("在新待办输入 整理书架，然后点击 添加");
            else Input.Text=ChecklistCommand();
        }
        string ChecklistCommand() {
            var text=String.Join(Ui.T("，然后"),checklist.Take(2).Select(c=>
                (c.IsChecked==true?Ui.T("取消勾选 "):Ui.T("勾选 "))+(string)c.Content));
            return Ui.English && text.Length>0 ? Char.ToUpperInvariant(text[0])+text.Substring(1):text;
        }
        static string DefaultVerb(Item i) {
            return i.Kind=="scroll"?"down":i.Kind=="check" && i.Checked==true?"uncheck":i.Kind;
        }
        void Suggest(Item i) {
            string op=DefaultVerb(i);
            Input.Text=op=="write"?(Ui.English?"Type into #"+i.Id+" ":"在 #"+i.Id+" 输入 "):Ui.T(Rules.Chinese(op))+" #"+i.Id;
            Input.CaretIndex=Input.Text.Length;
            Status(i.Caption+" · "+i.Label);
        }
        void ResetTasks() {
            recent.Clear();choices=null;
            checklist.Clear();Find<StackPanel>("Tasks").Children.Clear();
            AddTask(Ui.T("整理照片"));AddTask(Ui.T("校对字幕"));AddTask(Ui.T("准备周报"));
            TaskBox.Clear();current=PracticeFrame();ResetPlan();Sample(false);
            Status(Ui.T("已恢复练习清单。"));
        }
        void AddTask(string name) {
            name=name.Trim();
            if (name.Length>48 || Rules.Protected(name)) throw new Notice(Ui.T("请填写 1 至 48 个普通字符，不含敏感内容。"));
            if (checklist.Count>=18 || checklist.Any(c=>(string)c.Content==name)) throw new Notice(Ui.T("清单已满或名称重复，请更换待办。"));
            var check=new CheckBox {Content=name,FontSize=15,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,2,0,2)};
            checklist.Add(check);
            var row=new DockPanel();
            var n=Note(checklist.Count.ToString("00"),"#678886",13);n.FontFamily=new FontFamily("Consolas");
            DockPanel.SetDock(n,Dock.Right);
            row.Children.Add(n);row.Children.Add(check);
            var b=new Border {BorderBrush=ColorOf("#E7EEED"),BorderThickness=new Thickness(0,0,0,1),Child=row,MinHeight=46,Padding=new Thickness(3,0,5,0)};
            Find<StackPanel>("Tasks").Children.Add(b);
            check.Checked+=TaskChanged; check.Unchecked+=TaskChanged;
            Count();
        }
        void TaskChanged(object source,RoutedEventArgs args) {
            var c=(CheckBox)source;c.Foreground=ColorOf(c.IsChecked==true?"#5E8581":"#223D43");
            Count();
            if(!busy && speech==null && !preparing) {recent.Clear();current=PracticeFrame();if(manual==null && notes==null)ResetPlan();}
        }
        void Count() {
            Text("Count").Text=Ui.T("已完成  ")+checklist.Count(c=>c.IsChecked==true)+" / "+checklist.Count;
        }
        void AddManual() {
            recent.Clear();
            try {AddTask(TaskBox.Text);TaskBox.Clear();current=PracticeFrame();ResetPlan();Status(Ui.T("已添加待办。"));}
            catch(Exception ex) {Error(ex);}
        }
        Frame PracticeFrame() {
            var f=new Frame();
            foreach(var c in checklist) f.Add(new Item{Label=(string)c.Content,Key="task-"+checklist.IndexOf(c),Kind="check",Checked=c.IsChecked});
            f.Add(new Item{Label=Ui.T("新待办"),Key="new",Kind="write"});
            f.Add(new Item{Label=Ui.T("添加"),Key="add",Kind="click"});
            return f;
        }
        void PracticeStep(Step step) {
            var i=PracticeFrame().Resolve(step);
            if(guiding)throw new Notice(Ui.Pick("指引模式仅供查看。","Guide mode is read-only."));
            if(i.Key=="add") {AddTask(TaskBox.Text);TaskBox.Clear();}
            else if(i.Key=="new") {
                if(step.Value.Length>48)throw new Notice(Ui.T("待办最多 48 个字符。"));
                TaskBox.Text=step.Value;
            } else checklist[i.Id-1].IsChecked=step.Verb=="check";
            current=PracticeFrame();
        }

        void SwitchLanguage() {
            if(busy || preparing || speech!=null)return;
            if(mini)Compact(false);
            var typed=Input.Text;
            bool example=typed==Ui.T("在新待办输入 整理书架，然后点击 添加") ||
                typed==ChecklistCommand();
            Ui.English=!Ui.English;
            if(checklist.Skip(3).Any(c=>new[]{Ui.T("整理照片"),Ui.T("校对字幕"),Ui.T("准备周报")}.Contains((string)c.Content))) {
                Ui.English=!Ui.English;
                Status(Ui.English?"A task matches a translated example. Reset your practice list first.":"自建待办与译名重复，请先重置练习清单。",true);
                return;
            }
            var next=new Shell(false);
            next.profiles=profiles;next.vault=vault;
            next.draftText=draftText;draftText=new DraftText();next.DraftStatus();
            next.Live.IsChecked=Live.IsChecked;
            for(int i=0;i<checklist.Count;i++) {
                if(i>=3)next.AddTask((string)checklist[i].Content);
                next.checklist[i].IsChecked=checklist[i].IsChecked;
            }
            next.TaskBox.Text=TaskBox.Text;
            next.current=next.PracticeFrame();
            if(example || String.IsNullOrEmpty(typed))next.Sample(false);
            else next.Input.Text=typed;
            next.View.WindowStartupLocation=WindowStartupLocation.Manual;
            next.View.ShowInTaskbar=View.ShowInTaskbar;
            next.View.ShowActivated=View.ShowActivated;
            next.View.Left=View.Left;next.View.Top=View.Top;
            next.View.Width=View.Width;next.View.Height=View.Height;
            next.View.WindowState=View.WindowState;
            next.State();next.Status(Ui.T("已切换到中文，目标已重置。"));
            Application.Current.MainWindow=next.View;
            ReleaseKeys();next.View.Show();
            View.Close();
        }
        void RefreshWindows() {
            changing=true;
            try {
                Picker.Items.Clear();Picker.Items.Add(local);
                if (!target.Practice) Picker.Items.Add(target);
                foreach(var t in Desktop.List()) if(t.Window!=target.Window && !profiles.Options.Excludes(t.App)) Picker.Items.Add(t);
                Picker.SelectedItem=target;
            } finally {changing=false;}
        }
        void Change(Target t) {
            Cancel(Ui.T("已切换窗口。"));
            inverse=null;receipts.Clear();ClearMarks();target=t;Picker.ToolTip=t.Display;Input.Clear();
            current=new Frame();List.ItemsSource=null;
            if (t.Practice) {current=PracticeFrame();Sample(false);}
            Read(false);
        }
        void Discard() {
            ClearMarks();current.Picture=null;
            if(!target.Practice) Text("Details").Text=current.Items.Count+Ui.T(" 个控件")+(current.Partial?Ui.T(" · 部分读取"):"")+Ui.T(" · 不含截图");
            Find<Canvas>("ImageCanvas").Children.Clear();Photo(false);State();
        }
        void Photo(bool on) {
            Visible(Find<Border>("Photo"),on); Visible(List,!on);
            Btn("Controls").Foreground=ColorOf(on?"#556C72":"#087463");
            Btn("Capture").Foreground=ColorOf(!on?"#556C72":"#087463");
        }
        void Paint() {
            var canvas=Find<Canvas>("ImageCanvas");
            canvas.Children.Clear(); canvas.Width=current.Width; canvas.Height=current.Height;
            var bmp=new BitmapImage();
            using (var s=new MemoryStream(current.Picture)) {
                bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.StreamSource=s;bmp.EndInit();bmp.Freeze();
            }
            canvas.Children.Add(new Image{Source=bmp,Width=current.Width,Height=current.Height,Stretch=Stretch.Fill});
            double font=Math.Max(12,Math.Max(current.Width,current.Height)/46.0);
            if(Hints.Crowded(current.Items,current.Width,current.Height,font*2.5,font*1.6)) {
                Photo(false);Text("Details").Text=Ui.Pick("编号重叠 · 已切列表","Overlap · List view");return;
            }
            foreach(var i in current.Items) {
                if(marked.Contains(i.Id)) {
                    var edge=new Border{Width=i.Bounds.Width,Height=i.Bounds.Height,BorderBrush=ColorOf("#DF8300"),BorderThickness=new Thickness(Math.Max(3,font/5)),Background=ColorOf("#30FFA400"),CornerRadius=new CornerRadius(4)};
                    Canvas.SetLeft(edge,i.Bounds.X);Canvas.SetTop(edge,i.Bounds.Y);canvas.Children.Add(edge);
                }
                var n=Note(i.Id.ToString(),"#FFFFFF",font);
                n.Margin=new Thickness(4,1,4,1);
                var badge=new Border{CornerRadius=new CornerRadius(5),Background=ColorOf(marked.Contains(i.Id)?"#A85400":"#09695F"),Child=n,ToolTip=i.Label};
                Canvas.SetLeft(badge,Math.Max(0,Math.Min(i.Bounds.X,current.Width-font*2.5)));
                Canvas.SetTop(badge,Math.Max(0,Math.Min(i.Bounds.Y,current.Height-font*1.6)));
                badge.Cursor=Cursors.Hand;
                badge.MouseLeftButtonUp+=(s,e)=>{
                    if(busy||speech!=null||preparing||!current.Items.Contains(i))return;
                    if(!Desktop.InPlace(target,current)){ExpireFrame();return;}
                    if(guiding){Locate(i);return;}
                    Suggest(i);Mark(new[]{i});
                };
                canvas.Children.Add(badge);
            }
            Photo(true);
        }
        void SetFrame(Frame f) {
            choices=null;ClearMarks();current=f;Find<TextBox>("FilterList").Clear();List.ItemsSource=f.Items;
            if(f.Picture==null)Find<Canvas>("ImageCanvas").Children.Clear();
            if(f.Picture!=null) Paint();else Photo(false);
            Text("Details").Text=f.Items.Count+Ui.T(" 个控件")+(f.Partial?Ui.T(" · 部分读取"):"")+(f.Picture==null?Ui.T(" · 不含截图"):Ui.T(" · 含截图"));
            State();
        }
        CancellationToken Begin() {
            running=new CancellationTokenSource();
            busy=true;State();return running.Token;
        }
        void Finish() {
            if(running!=null) running.Dispose();
            running=null;busy=false;State();
        }
        // A hung provider must not block the UI. Late work cannot update or execute a plan.
        static async Task<T> Limited<T>(Func<T> fn,CancellationTokenSource source) {
            if(!workers.Wait(0))throw new Notice(Ui.Pick("仍在等待窗口响应，请稍后再试。","A window is still busy. Try later."));
            var token=source.Token;
            var job=Task.Run(()=>{try{token.ThrowIfCancellationRequested();return fn();}finally{workers.Release();}});
            var delay=Task.Delay(9500,source.Token);
            if(await Task.WhenAny(job,delay)==job) return await job;
            Observe(job);
            source.Token.ThrowIfCancellationRequested();
            source.Cancel();
            throw new Notice(Ui.T("窗口响应超时，请核对操作结果。未自动重试。"));
        }
        static async void Observe(Task task) { try { await task; } catch(Exception) {} }
        async void Read(bool picture) {
            if(busy || (guiding && picture)) return;
            ResetPlan();Discard();
            if(target.Practice) {
                current=PracticeFrame();Text("Details").Text=Ui.T("仅在本次会话保留");
                Status(Ui.T("已读取练习清单。"));return;
            }
            var t=target;
            var token=Begin();
            SetFrame(new Frame());
            Status(picture?Ui.T("正在读取所选窗口与截图…"):Ui.T("正在读取所选窗口的可用控件…"));
            try {
                var frame=await Limited(()=>Desktop.Read(t,picture,token),running);
                token.ThrowIfCancellationRequested();
                SetFrame(frame);
                Status(picture?Ui.T("截图仅保存在内存，清除后不随请求发送。"):
                    frame.Items.Count>0?Ui.T("点选控件后按 Enter 预览。按住 Ctrl 可多选后授权语音。"):Ui.T("没有可用控件。可尝试窗口截图或更换应用。"));
            } catch(OperationCanceledException) {} catch(Exception ex) { Error(ex); }
            finally {Finish();}
        }
        async void Execute() {
            if(plan==null || busy || index>=plan.Count || speech!=null || preparing || guiding)return;
            if(needsReview){Recheck();return;}
            if(!target.Practice && !Desktop.InPlace(target,current)){ExpireFrame();return;}
            var t=target;var token=Begin();var pending=plan;
            string first=Input.Text;
            inverse=null;
            try {
                Discard();
                if(t.Practice) {
                    while(index<pending.Count) {
                        token.ThrowIfCancellationRequested();
                        if(plan!=pending || Input.Text!=first)throw new Notice(Ui.T("指令已变化，请重新预览。"));
                        var step=pending[index++];
                        PracticeStep(step);
                        Record(step,new Outcome{State=ResultKind.Verified,Frame=current},pending.Count==1);
                        await Task.Delay(150,token);
                    }
                    DrawSteps();
                    Status(Ui.Pick("练习清单已更新。","Practice list updated."));
                    return;
                }
                var action=pending[index];
                Status(Ui.T("正在执行第 ")+(index+1)+Ui.T(" 步…"));
                var result=await ApplyExternal(t,action,running);
                if(closed || t!=target)return;
                if(token.IsCancellationRequested && notes!=null){Status(result.Receipt(action));return;}
                SetFrame(result.Frame??new Frame());
                Record(action,result,pending.Count==1);
                if(result.State!=ResultKind.Verified) {
                    Report(action,result,token.IsCancellationRequested?null:pending.Skip(index+1).ToList());
                    return;
                }
                if(token.IsCancellationRequested || plan!=pending)return;
                index++;
                if(index<pending.Count)current.Resolve(pending[index]);
                DrawSteps();
                Status(result.Receipt(action)+(plan==null?"":Ui.Pick(" · 请核对下一步。"," · Review the next step.")));
            } catch(OperationCanceledException) {} catch(Exception ex) {ResetPlan();Error(ex);}
            finally {Finish();}
        }
    }
}
