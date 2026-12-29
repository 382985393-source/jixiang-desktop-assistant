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

[assembly: AssemblyTitle("Jixiang Desktop Assistant")]
[assembly: AssemblyProduct("Jixiang Desktop Assistant")]
[assembly: AssemblyVersion("0.1.0.0")]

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
                    shell.Cancel("操作未完成，请检查目标窗口后重试。");
                };
                return app.Run(shell.View);
            } catch(Exception) {
                MessageBox.Show("启动失败，请检查 Windows 桌面组件和 .NET Framework 4.8。","即象");
                return 1;
            }
        }

        internal static Window Load(string file) {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
                return (Window)XamlReader.Load(stream);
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
        Service service;
        CancellationTokenSource running;
        SpeechRecognitionEngine speech;
        bool busy,changing,closed,preparing;
        readonly List<CheckBox> checklist=new List<CheckBox>();
        public Shell() {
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
                if(View.WindowState==WindowState.Minimized) Cancel("已暂停，恢复后请重新预览。");
            };
            View.Deactivated+=(s,e)=>{if(speech!=null || preparing) Cancel("窗口失去焦点，已关闭麦克风。");};
            View.Closing+=(s,e)=>{closed=true; Cancel("已停止");service=null;};
            View.PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.Escape) {e.Handled=true;Cancel("已停止。已发出的操作无法撤回。");}
                if(e.Key==Key.F8 && !e.IsRepeat) {e.Handled=true;Listen(false);}
            };
            Input.TextChanged+=(s,e)=>{
                Visible(Text("Hint"),Input.Text.Length==0);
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
            Btn("Discard").Click+=(s,e)=>{Discard();Status("已清除截图。");};
            List.SelectionChanged+=(s,e)=>{
                if(!busy && speech==null && List.SelectedItem is Item) {
                    if(List.SelectedItems.Count==1) Suggest((Item)List.SelectedItem);
                    else {Input.Clear();Status("已选择 "+List.SelectedItems.Count+" 项 · 最多授权 6 个非输入控件。");}
                }
                State();
            };
            Btn("Arm").Click+=(s,e)=>Arm();
            Btn("Settings").Click+=(s,e)=>Configure();
            Btn("Talk").Click+=(s,e)=>Listen(false);
            Btn("Dictate").Click+=(s,e)=>Listen(true);
            Btn("Clear").Click+=(s,e)=>{Input.Clear();ResetPlan();Status("已清除指令与预览。");};
            Btn("Preview").Click+=(s,e)=>Preview();
            Btn("Ask").Click+=(s,e)=>Ask();
            Btn("Stop").Click+=(s,e)=>Cancel("已停止。已发出的操作无法撤回。");
            Btn("Run").Click+=(s,e)=>Execute();
            Live.IsChecked=true;
            ResetTasks();
            Sample(false);
            Status("练习窗口 · 未读取其他窗口，麦克风已关闭");
            State();
        }
        void Status(string s,bool error=false) {
            var b=Text("Status");
            b.Text=s; b.ToolTip=s; b.Foreground=ColorOf(error?"#A8422C":"#475F64");
        }
        void Error(Exception e) {
            Status(e is Notice ? e.Message : "操作未完成，请检查窗口、权限或模型设置。",true);
        }
        void State() {
            bool idle=!busy && speech==null && !preparing;
            Picker.IsEnabled=idle;
            foreach (var name in new[]{"Add","Reset","Read","Clear","Ask","Sample","Sample2","Settings","Preview","Capture","Discard","Run","Dictate"})
                Btn(name).IsEnabled=idle;
            Input.IsReadOnly=!idle;
            TaskBox.IsEnabled=idle;
            List.IsEnabled=idle;
            Live.IsEnabled=idle;
            Btn("Talk").IsEnabled=!busy && !preparing;
            Text("TalkLabel").Text=speech!=null?"结束收音   F8":preparing?"准备中…":"说指令   F8";
            Btn("Talk").Background=ColorOf(speech==null?"#086F63":"#A74534");
            Btn("Stop").IsEnabled=!idle||plan!=null;
            Visible(Btn("Run"),plan!=null && index<plan.Count);
            Text("Mode").Text=service==null?"本地指令":"模型已配置";
            Btn("Ask").Content=service==null?"交给模型":current.Picture==null?"交给模型":"连同截图提问";
            Visible(Btn("Discard"),current.Picture!=null);
            Visible(Live,target.Practice);
            Visible(Btn("Arm"),!target.Practice);
            Btn("Arm").IsEnabled=idle && current.Picture==null && List.SelectedItems.Count>0 &&
                List.SelectedItems.Count<=6 && List.SelectedItems.Cast<Item>().All(i=>i.Kind!="write");
            Btn("Sample").Content=target.Practice?"试试两步指令":"选取首个控件";
            Visible(Btn("Sample2"),target.Practice);
            Visible(Btn("Reset"),target.Practice);
            Visible(Find<Border>("Practice"),target.Practice);
            Visible(Find<Grid>("External"),!target.Practice);
            foreach(var cb in checklist) cb.IsEnabled=idle;
        }
        void Cancel(string message) {
            if(running!=null) running.Cancel();
            EndSpeech();
            ResetPlan();
            if(!target.Practice) Discard();
            Status(message);
        }
        void ResetPlan() {
            plan=null; index=0; Steps.Children.Clear();
            Visible(Find<StackPanel>("Empty"),true);
            Text("Progress").Text="";
            Text("PlanTitle").Text="操作预览";
            State();
        }
        void DrawSteps() {
            bool complete=index>=plan.Count;
            Steps.Children.Clear();
            Visible(Find<StackPanel>("Empty"),false);
            Text("Progress").Text=complete?"已执行 "+index+" 步":"第 "+(index+1)+" 步 / 共 "+plan.Count+" 步";
            Text("PlanTitle").Text=complete?"执行记录":"操作预览";
            FrameworkElement focus=null;
            for(int j=0;j<plan.Count;j++) {
                var step=plan[j];
                var stack=new StackPanel();
                stack.Children.Add(Note((j<index?"✓   ": (j+1)+"   ")+step.Title,j==index?"#075F56":"#516B6B"));
                if (step.Verb=="write") stack.Children.Add(Note(step.Detail,"#3D5658",13));
                var row=new Border{Padding=new Thickness(10,3,5,3),CornerRadius=new CornerRadius(7),
                    Background=ColorOf(j==index?"#E8F5F1":"#FFFFFF"),Child=stack};
                Steps.Children.Add(row); if(j==index)focus=row;
            }
            if(focus!=null) {Steps.UpdateLayout();focus.BringIntoView();}
            if(!complete) Btn("Run").Content=target.Practice?"确认执行 "+plan.Count+" 步":"确认第 "+(index+1)+" 步";
            if(complete) plan=null;
            State();
        }
        void Present(List<Step> steps) {
            plan=steps;index=0;DrawSteps();
            Status(target.Practice?"只操作练习清单。":"请核对窗口和控件。填写将替换原内容，每次只执行一步。");
        }
        void Preview() {
            ResetPlan();
            try {
                if(target.Practice) current=PracticeFrame();
                Present(Commands.Parse(current,Input.Text));
            } catch(Exception ex) {Error(ex);}
        }
        void Sample(bool add) {
            if(!target.Practice) { if(current.Items.Count!=0) Suggest(current.Items[0]);return;}
            if(add) Input.Text="在新待办输入 整理书架，然后点击 添加";
            else Input.Text=String.Join("，然后",checklist.Take(2).Select(c=>
                (c.IsChecked==true?"取消勾选 ":"勾选 ")+(string)c.Content));
        }
        static string DefaultVerb(Item i) {
            return i.Kind=="scroll"?"down":i.Kind=="check" && i.Checked==true?"uncheck":i.Kind;
        }
        void Suggest(Item i) {
            string op=DefaultVerb(i);
            Input.Text=op=="write"?"在 #"+i.Id+" 输入 ":Rules.Chinese(op)+" #"+i.Id;
            Input.CaretIndex=Input.Text.Length;
            Status(i.Caption+" · "+i.Label);
        }
        void ResetTasks() {
            checklist.Clear();Find<StackPanel>("Tasks").Children.Clear();
            AddTask("整理照片");AddTask("校对字幕");AddTask("准备周报");
            TaskBox.Clear();current=PracticeFrame();ResetPlan();Sample(false);
            Status("已恢复练习清单。");
        }
        void AddTask(string name) {
            name=name.Trim();
            if (name.Length>48 || Rules.Protected(name)) throw new Notice("请填写 1 至 48 个普通字符，不含敏感内容。");
            if (checklist.Count>=18 || checklist.Any(c=>(string)c.Content==name)) throw new Notice("清单已满或名称重复，请更换待办。");
            var check=new CheckBox {Content=name,FontSize=15,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,2,0,2)};
            checklist.Add(check);
            var row=new DockPanel();
            var n=Note(checklist.Count.ToString("00"),"#678886",13);n.FontFamily=new FontFamily("Consolas");
            DockPanel.SetDock(n,Dock.Right);
            row.Children.Add(n);row.Children.Add(check);
            var b=new Border {BorderBrush=ColorOf("#E7EEED"),BorderThickness=new Thickness(0,0,0,1),Child=row,MinHeight=49,Padding=new Thickness(3,0,5,0)};
            Find<StackPanel>("Tasks").Children.Add(b);
            check.Checked+=TaskChanged; check.Unchecked+=TaskChanged;
            Count();
        }
        void TaskChanged(object source,RoutedEventArgs args) {
            var c=(CheckBox)source;c.Foreground=ColorOf(c.IsChecked==true?"#5E8581":"#223D43");
            Count();
            if(!busy && speech==null && !preparing) {current=PracticeFrame();ResetPlan();}
        }
        void Count() {
            Text("Count").Text="已完成  "+checklist.Count(c=>c.IsChecked==true)+" / "+checklist.Count;
        }
        void AddManual() {
            try {AddTask(TaskBox.Text);TaskBox.Clear();current=PracticeFrame();ResetPlan();Status("已添加待办。");}
            catch(Exception ex) {Error(ex);}
        }
        Frame PracticeFrame() {
            var f=new Frame();
            foreach(var c in checklist) f.Add(new Item{Label=(string)c.Content,Key="task-"+checklist.IndexOf(c),Kind="check",Checked=c.IsChecked});
            f.Add(new Item{Label="新待办",Key="new",Kind="write"});
            f.Add(new Item{Label="添加",Key="add",Kind="click"});
            return f;
        }
        void PracticeStep(Step step) {
            var i=PracticeFrame().Resolve(step);
            if(i.Key=="add") {AddTask(TaskBox.Text);TaskBox.Clear();}
            else if(i.Key=="new") {
                if(step.Value.Length>48)throw new Notice("待办最多 48 个字符。");
                TaskBox.Text=step.Value;
            } else checklist[i.Id-1].IsChecked=step.Verb=="check";
            current=PracticeFrame();
        }

        void RefreshWindows() {
            changing=true;
            try {
                Picker.Items.Clear();Picker.Items.Add(local);
                if (!target.Practice) Picker.Items.Add(target);
                foreach(var t in Desktop.List()) if(t.Window!=target.Window) Picker.Items.Add(t);
                Picker.SelectedItem=target;
            } finally {changing=false;}
        }
        void Change(Target t) {
            Cancel("已切换窗口。");
            target=t;Picker.ToolTip=t.Display;Input.Clear();
            current=new Frame();List.ItemsSource=null;
            if (t.Practice) {current=PracticeFrame();Sample(false);}
            Read(false);
        }
        void Discard() {
            current.Picture=null;
            if(!target.Practice) Text("Details").Text=current.Items.Count+" 个控件"+(current.Partial?" · 部分读取":"")+" · 不含截图";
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
            foreach(var i in current.Items) {
                var n=Note(i.Id.ToString(),"#FFFFFF",font);
                n.Margin=new Thickness(4,1,4,1);
                var badge=new Border{CornerRadius=new CornerRadius(5),Background=ColorOf("#09695F"),Child=n,ToolTip=i.Label};
                Canvas.SetLeft(badge,Math.Max(0,Math.Min(i.Bounds.X,current.Width-font*2.5)));
                Canvas.SetTop(badge,Math.Max(0,Math.Min(i.Bounds.Y,current.Height-font*1.6)));
                canvas.Children.Add(badge);
            }
            Photo(true);
        }
        void SetFrame(Frame f) {
            current=f;List.ItemsSource=f.Items;
            if(f.Picture!=null) Paint();else Photo(false);
            Text("Details").Text=f.Items.Count+" 个控件"+(f.Partial?" · 部分读取":"")+(f.Picture==null?" · 不含截图":" · 含截图");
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
            var job=Task.Run(fn,source.Token);
            var delay=Task.Delay(9500,source.Token);
            if(await Task.WhenAny(job,delay)==job) return await job;
            Observe(job);
            source.Token.ThrowIfCancellationRequested();
            source.Cancel();
            throw new Notice("窗口响应超时，请核对操作结果。未自动重试。");
        }
        static async void Observe(Task task) { try { await task; } catch(Exception) {} }
        async void Read(bool picture) {
            if(busy) return;
            ResetPlan();Discard();
            if(target.Practice) {
                current=PracticeFrame();Text("Details").Text="仅在本次会话保留";
                Status("已读取练习清单。");return;
            }
            var t=target;
            var token=Begin();
            SetFrame(new Frame());
            Status(picture?"正在读取所选窗口与截图…":"正在读取所选窗口的可用控件…");
            try {
                var frame=await Limited(()=>Desktop.Read(t,picture,token),running);
                token.ThrowIfCancellationRequested();
                SetFrame(frame);
                Status(picture?"截图仅保存在内存，清除后不随请求发送。":
                    frame.Items.Count>0?"点选控件后按 Enter 预览。按住 Ctrl 可多选后授权语音。":"没有可用控件。可尝试窗口截图或更换应用。");
            } catch(OperationCanceledException) {} catch(Exception ex) { Error(ex); }
            finally {Finish();}
        }
        // Check state changes without redispatching. Some UIA providers return before updating.
        static async Task<Frame> After(Target t,Step step,CancellationTokenSource source,CancellationToken token) {
            var clock=Stopwatch.StartNew();
            do {
                await Task.Delay(200,token);
                var frame=await Limited(()=>Desktop.Read(t,false,token),source);
                token.ThrowIfCancellationRequested();
                if(step.Verb!="check" && step.Verb!="uncheck")return frame;
                var item=frame.Items.SingleOrDefault(i=>i.Identity==step.Identity);
                if(item!=null && item.Checked==(step.Verb=="check"))return frame;
            } while(clock.ElapsedMilliseconds<1500);
            throw new Notice("无法验证勾选结果，请检查窗口。未自动重试。");
        }
        async void Execute() {
            if (plan==null || busy || index>=plan.Count) return;
            var t=target;var token=Begin();var pending=plan;
            string first=Input.Text;
            try {
                int end=t.Practice?pending.Count:index+1;
                Discard();
                while(index<end) {
                    token.ThrowIfCancellationRequested();
                    if (plan!=pending || Input.Text!=first) throw new Notice("指令已变化，请重新预览。");
                    var action=pending[index];
                    Status("正在执行第 "+(index+1)+" 步…");
                    if(t.Practice) {PracticeStep(action);await Task.Delay(150,token);}
                    else {
                        await Limited(()=>{Desktop.Execute(t,action,token);return true;},running);
                        token.ThrowIfCancellationRequested();
                    }
                    index++;
                }
                if(!t.Practice) {
                    SetFrame(new Frame());
                    var frame=await After(t,pending[index-1],running,token);
                    token.ThrowIfCancellationRequested();
                    SetFrame(frame);
                    if(index<pending.Count) frame.Resolve(pending[index]);
                }
                DrawSteps();
                Status(t.Practice?"已完成 "+index+" 步，清单已更新。":
                    plan==null?"操作已发出，已重新读取窗口。请核对实际结果。":"上一步已发出，请核对下一项。");
            } catch(OperationCanceledException) {} catch(Exception ex) {
                int n=index;ResetPlan();
                if(!t.Practice) {SetFrame(new Frame());Status("在第 "+Math.Min(n+1,pending.Count)+" 步附近停止，请核对结果。"+(ex is Notice?ex.Message:""),true);}
                else Error(ex);
            } finally {Finish();}
        }
    }
}
