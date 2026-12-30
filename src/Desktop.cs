using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;
using Rect = System.Windows.Rect;

namespace Jixiang
{
    sealed class Target
    {
        public IntPtr Window;
        public int Pid;
        public long Started;
        public string Title, App;
        public bool Practice { get { return Window==IntPtr.Zero; } }
        public string Display { get {return Practice ? Ui.T("练习窗口 · 今日清单") : App+"  /  "+Title;} }
        public override string ToString() {return Display;}
    }

    static partial class Desktop
    {
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
        internal static void SetDpi() { SetProcessDpiAwarenessContext(new IntPtr(-4)); }
        [StructLayout(LayoutKind.Sequential)]
        struct Box { public int Left, Top, Right, Bottom; }
        delegate bool Enumerator(IntPtr h,IntPtr param);
        [DllImport("user32.dll")] static extern bool EnumWindows(Enumerator cb,IntPtr param);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Box b);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
        static readonly int Self = Process.GetCurrentProcess().Id;
        static readonly Regex PrivateApp=new Regex(
            @"password|1pass|keepass|bitwarden|dashlane|credential|lastpass|enpass|nordpass|authenticator|logonui|consent|terminal|conhost|powershell|^pwsh$|^cmd$|^regedit$|taskmgr|applicationframehost|^mstsc$|^mmc$|^runas$|^shellexperiencehost$|^startmenuexperiencehost$|^textinputhost$",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex PrivateTitle=new Regex(
            @"密码|密钥|验证码|身份验证|凭据|登录|支付|转账|银行卡|付款|命令提示|终端|用户账户控制|任务管理器|注册表编辑器|远程桌面|password|sign in|log in|passkey|wallet|payment|credential|two.factor|administrator:|管理[员員][:：]|command prompt|developer tools|devtools|private browsing|inprivate|无痕|隐私浏览",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        public static bool Excluded(string app,string title) {
            return PrivateApp.IsMatch(app)||PrivateTitle.IsMatch(title)||String.IsNullOrWhiteSpace(title)||
                Regex.IsMatch(title,@"[\p{Cc}\p{Cf}]")||title.Length>360;
        }
        public static Target Inspect(IntPtr h,bool reportBlock=false) {
            int pid,cloaked;
            if(h==IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h) || !IsWindowEnabled(h) ||
               GetWindowThreadProcessId(h,out pid)==0 || pid<=0 || pid==Self ||
               DwmGetWindowAttribute(h,14,out cloaked,4)!=0 || cloaked!=0) return null;
            var name=new StringBuilder(400);
            if (GetWindowText(h,name,name.Capacity)<1 || name.ToString()=="Program Manager") return null;
            using (var p=Process.GetProcessById(pid)) {
                if(p.HasExited)return null;
                if(Excluded(p.ProcessName,name.ToString())){
                    if(reportBlock && (PrivateApp.IsMatch(p.ProcessName)||PrivateTitle.IsMatch(name.ToString())))throw Eligibility.Stop(AccessKind.Blocked);
                    return null;
                }
                return new Target{Window=h,Pid=pid,Title=name.ToString(),App=p.ProcessName,Started=p.StartTime.ToFileTimeUtc()};
            }
        }
        public static List<Target> List() {
            var list=new List<Target>();
            EnumWindows(delegate(IntPtr h,IntPtr _) {
                try { var t=Inspect(h); if(t!=null) list.Add(t); } catch (Exception) { /* inaccessible window */ }
                return list.Count<120;
            },IntPtr.Zero);
            return list;
        }
        public static void Verify(Target t) {
            var now=Inspect(t.Window);
            if (now==null || t.Pid!=now.Pid || t.Started!=now.Started || t.Title!=now.Title || t.App!=now.App)
                throw new Notice(Ui.T("窗口已改变、最小化或不可用。请重新选择。"));
        }
        static bool Has(AutomationElement e,AutomationPattern p) {
            object value;
            return e.TryGetCurrentPattern(p,out value);
        }
        internal static Item Describe(AutomationElement e,Rect rect) {
            var a=e.Current;
            string kind=null;
            bool? tick=null,selected=null;
            var c=a.ControlType;
            object obj;
            if(c==ControlType.Edit || c==ControlType.Document) {
                if (e.TryGetCurrentPattern(ValuePattern.Pattern,out obj) && !((ValuePattern)obj).Current.IsReadOnly)
                    kind="write";
            } else if (c==ControlType.CheckBox && e.TryGetCurrentPattern(TogglePattern.Pattern,out obj)) {
                var state=((TogglePattern)obj).Current.ToggleState;
                if(state!=ToggleState.Indeterminate) {kind="check";tick=state==ToggleState.On;}
            } else if ((c==ControlType.Button || c==ControlType.Hyperlink || c==ControlType.MenuItem) &&
                      Has(e,InvokePattern.Pattern)) kind="click";
            else if ((c==ControlType.TabItem || c==ControlType.RadioButton || c==ControlType.ListItem || c==ControlType.TreeItem) &&
                      e.TryGetCurrentPattern(SelectionItemPattern.Pattern,out obj)) {
                kind="select";selected=((SelectionItemPattern)obj).Current.IsSelected;
            }
            else if (e.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out obj)) {
                var state=((ExpandCollapsePattern)obj).Current.ExpandCollapseState;
                if(state==ExpandCollapseState.Collapsed) kind="expand";
                if(state==ExpandCollapseState.Expanded) kind="collapse";
            }
            if (kind==null && e.TryGetCurrentPattern(ScrollPattern.Pattern,out obj) &&
                ((ScrollPattern)obj).Current.VerticallyScrollable) kind="scroll";
            if (kind==null) return null;
            string label=(a.Name??"").Trim();
            if (label=="" && kind=="write") label=Ui.T("输入框");
            if (label=="" && kind=="scroll") label=Ui.T("滚动区");
            if (Rules.Protected(label)) return null;
            int[] runtime=e.GetRuntimeId();
            if (runtime==null || runtime.Length==0) return null;
            string key=String.Join(".",runtime)+"|"+a.AutomationId+"|"+c.Id;
            return new Item{Key=key,Label=label,Kind=kind,Checked=tick,Selected=selected,Bounds=rect,Element=e};
        }
        sealed class Scan
        {
            readonly TreeWalker walker=TreeWalker.ControlViewWalker;
            readonly Stopwatch clock=Stopwatch.StartNew();
            readonly CancellationToken cancel;
            readonly Target target;
            readonly Rect window;
            int visited;
            public readonly Frame Frame=new Frame();
            public bool Sensitive;
            public Scan(Target t,Rect box,CancellationToken token) {
                target=t;window=box;cancel=token;
                Frame.Area=box;Frame.Width=(int)box.Width; Frame.Height=(int)box.Height;
            }
            public void Walk(AutomationElement parent,int depth,string region=null) {
                if (depth>28) {Frame.Partial=true;return;}
                cancel.ThrowIfCancellationRequested();
                for (var e=walker.GetFirstChild(parent);e!=null;e=walker.GetNextSibling(e)) {
                    cancel.ThrowIfCancellationRequested();
                    if (Frame.Partial) return;
                    if (++visited>450 || Frame.Items.Count>=100 || clock.ElapsedMilliseconds>4200) {
                        Frame.Partial=true; return;
                    }
                    var a=e.Current;
                    if (a.IsPassword || a.ProcessId!=target.Pid) { Sensitive=true; continue; }
                    if (a.IsOffscreen) continue;
                    if (a.ControlType==ControlType.TitleBar || a.ControlType==ControlType.MenuBar) continue;
                    Rect b=a.BoundingRectangle;
                    if (a.IsEnabled && !b.IsEmpty && b.Width>0 && b.Height>0 && window.IntersectsWith(b)) {
                        b.Intersect(window);
                        b.Offset(-window.Left,-window.Top);
                        var item=Describe(e,b);
                        if(item!=null){item.Region=region;Frame.Add(item);}
                        if ((a.ControlType==ControlType.Edit || a.ControlType==ControlType.Document) &&
                            !String.IsNullOrWhiteSpace(a.Name) && Rules.Protected(a.Name)) Sensitive=true;
                    }
                    var section=region;
                    if(a.ControlType==ControlType.Group || a.ControlType==ControlType.ToolBar || a.ControlType==ControlType.TabItem) {
                        string title=a.Name;
                        if(!String.IsNullOrWhiteSpace(title) && title.Length<=32 && !Rules.Protected(title) &&
                           Regex.IsMatch(title,@"\A[\p{L} _-]+\z"))section=title.Trim();
                    }
                    Walk(e,depth+1,section);
                }
            }
        }
        static Rect Area(Target t) {
            Box b;
            if (!GetWindowRect(t.Window,out b) || b.Right<=b.Left || b.Bottom<=b.Top)
                throw new Notice(Ui.T("无法读取窗口大小。"));
            return new Rect(b.Left,b.Top,b.Right-b.Left,b.Bottom-b.Top);
        }
        public static bool InPlace(Target t,Frame f) {
            if(t.Practice || f.Area.IsEmpty || f.Area.Width<=0)return false;
            try { Verify(t);return f.Area==Area(t); } catch(Exception){return false;}
        }
        public static Frame Read(Target t,bool image,CancellationToken token,bool strict=false) {
            token.ThrowIfCancellationRequested();
            Verify(t);
            var box=Area(t);
            var root=AutomationElement.FromHandle(t.Window);
            if (root.Current.ProcessId!=t.Pid || root.Current.IsPassword) throw new Notice(Ui.T("窗口不支持安全读取。"));
            var scan=new Scan(t,box,token);
            scan.Walk(root,0);
            token.ThrowIfCancellationRequested();
            Verify(t);
            if(strict && (image || scan.Sensitive || scan.Frame.Partial || Area(t)!=box))throw Changed();
            if(image) {
                if (scan.Sensitive || scan.Frame.Partial)
                    throw new Notice(Ui.T("窗口含受保护内容或读取不全，已阻止截图。可仅使用控件。"));
                scan.Frame.Picture=Capture(t,box);
                Verify(t);
                if (Area(t)!=box) throw new Notice(Ui.T("窗口已移动，请重新截图。"));
            }
            token.ThrowIfCancellationRequested();
            return scan.Frame;
        }

        // Never fall back to a desktop capture, even if this window is blank.
        static byte[] Capture(Target t,Rect box) {
            int w=(int)box.Width,h=(int)box.Height;
            if (w<10 || h<10 || w>8000 || h>8000 || (long)w*h>18000000)
                throw new Notice(Ui.T("窗口尺寸不适合截图，请调整大小。"));
            using (var image=new Bitmap(w,h,PixelFormat.Format24bppRgb)) {
                using (var g=Graphics.FromImage(image)) {
                    var dc=g.GetHdc();
                    try {
                        if (!PrintWindow(t.Window,dc,2)) throw new Notice(Ui.T("此窗口不支持截图。"));
                    } finally { g.ReleaseHdc(dc); }
                }
                double scale=Math.Min(1,1440.0/Math.Max(w,h));
                using(var small=new Bitmap(image,Math.Max(1,(int)(w*scale)),Math.Max(1,(int)(h*scale))))
                using(var buffer=new MemoryStream()) {
                    bool varied=false;
                    var first=small.GetPixel(0,0);
                    for(int y=0;y<small.Height&&!varied;y+=9) for(int x=0;x<small.Width;x+=9)
                        if (small.GetPixel(x,y)!=first) {varied=true;break;}
                    if(!varied) throw new Notice(Ui.T("截图空白，请改用控件列表。"));
                    small.Save(buffer,ImageFormat.Png);
                    if (buffer.Length>4000000) throw new Notice(Ui.T("截图太大，请缩小窗口。"));
                    return buffer.ToArray();
                }
            }
        }
        public static void Execute(Target t,Step step,CancellationToken token,Action dispatch=null) {
            var fresh=Read(t,false,token);
            Item i=fresh.Resolve(step);
            var e=i.Element;
            if (e.Current.ProcessId!=t.Pid || e.Current.IsPassword || !e.Current.IsEnabled ||
                e.Current.IsOffscreen || !Automation.Compare(AutomationElement.FromHandle(t.Window),Root(e,t)))
                throw new Notice(Ui.T("目标不可用，请重新读取。"));
            var last=Describe(e,i.Bounds);
            if (last==null || last.Identity!=step.Identity || last.Checked!=step.WasChecked || last.Selected!=step.WasSelected || last.Kind!=i.Kind)
                throw new Notice(Ui.T("控件已变化，请重新预览。"));
            Action send;
            switch(step.Verb) {
                case "click":send=Pattern<InvokePattern>(e,InvokePattern.Pattern,token).Invoke;break;
                case "write":var field=Pattern<ValuePattern>(e,ValuePattern.Pattern,token);send=()=>field.SetValue(step.Value);break;
                case "check":case "uncheck":
                    var toggle=Pattern<TogglePattern>(e,TogglePattern.Pattern,token);
                    if(toggle.Current.ToggleState!=(step.Verb=="check"?ToggleState.Off:ToggleState.On))
                        throw new Notice(Ui.T("勾选状态已变化，已停止。"));
                    token.ThrowIfCancellationRequested();
                    send=toggle.Toggle;break;
                case "select":send=Pattern<SelectionItemPattern>(e,SelectionItemPattern.Pattern,token).Select;break;
                case "up":case "down":
                    var scroll=Pattern<ScrollPattern>(e,ScrollPattern.Pattern,token);
                    send=()=>scroll.Scroll(ScrollAmount.NoAmount,
                        step.Verb=="up"?ScrollAmount.LargeDecrement:ScrollAmount.LargeIncrement);break;
                case "expand":send=Pattern<ExpandCollapsePattern>(e,ExpandCollapsePattern.Pattern,token).Expand;break;
                case "collapse":send=Pattern<ExpandCollapsePattern>(e,ExpandCollapsePattern.Pattern,token).Collapse;break;
                default: throw new Notice(Ui.T("操作已阻止。"));
            }
            Verify(t);
            var bounds=e.Current.BoundingRectangle;
            if(Area(t)!=fresh.Area || !fresh.Area.IntersectsWith(bounds))throw Changed();
            bounds.Intersect(fresh.Area);
            bounds.Offset(-fresh.Area.Left,-fresh.Area.Top);
            if(bounds!=step.Bounds)throw Changed();
            token.ThrowIfCancellationRequested();
            if(dispatch!=null)dispatch();
            token.ThrowIfCancellationRequested();
            send();
        }
        static AutomationElement Root(AutomationElement e,Target t) {
            var walk=TreeWalker.ControlViewWalker;
            for (int n=0;e!=null && n<32;n++) {
                if (e.Current.ProcessId!=t.Pid || e.Current.IsPassword) break;
                if (new IntPtr(e.Current.NativeWindowHandle)==t.Window) return e;
                e=walk.GetParent(e);
            }
            throw new Notice(Ui.T("控件不属于此窗口。"));
        }
        static T Pattern<T>(AutomationElement e,AutomationPattern p,CancellationToken token) {
            T value=(T)e.GetCurrentPattern(p);
            token.ThrowIfCancellationRequested();
            return value;
        }
    }
}
