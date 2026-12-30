using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace Jixiang
{
    // This path never falls back to focus changes, simulated keys or whole-field replacement.
    static partial class Desktop
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Gui {
            public int Size,Flags;
            public IntPtr Active,Focus,Capture,Menu,Move,Caret;
            public Box Bounds;
        }
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,int command);
        [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr window);
        [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref Gui info);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,int flags);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window,StringBuilder text,int count);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int Style(IntPtr window,int index);
        internal static Notice Changed() {return new Notice(Ui.Pick("窗口、焦点或控件已变化。请手动选择窗口。","Window, focus or control changed. Select a window manually."));}
        internal static void SendOnce(Attempt attempt,Func<string> value,Func<bool> bound,Action write,CancellationToken ct) {
            ct.ThrowIfCancellationRequested();
            if(!bound() || value()!="" || !bound())throw Changed();
            ct.ThrowIfCancellationRequested();attempt.BeginDispatch();ct.ThrowIfCancellationRequested();
            write();
        }
        internal static bool ConfirmRead(string expected,Func<string> read,CancellationToken token) {
            // A provider can signal completion before the first non-empty UIA value is visible.
            // Never retry the write. A partial or different value needs manual inspection.
            for(int i=0;i<5;i++){
                token.ThrowIfCancellationRequested();
                var value=read();
                token.ThrowIfCancellationRequested();
                if(value!="")return String.Equals(value,expected,StringComparison.Ordinal);
                if(i<4)token.WaitHandle.WaitOne(70);
            }
            return false;
        }
        internal static bool SingleLine(string name,int style) {
            return String.Equals(name,"Edit",StringComparison.OrdinalIgnoreCase) && style!=0 &&
                (style & (0x4|0x20|0x800|0x08000000))==0; // multiline, password, read-only, disabled
        }
        static string ClassName(IntPtr h) {
            var text=new StringBuilder(128);
            return GetClassName(h,text,text.Capacity)>0?text.ToString():"";
        }
        static IntPtr Focus(Target t) {
            var info=new Gui{Size=Marshal.SizeOf(typeof(Gui))};
            int pid;uint thread=GetWindowThreadProcessId(t.Window,out pid);
            if(thread==0 || pid!=t.Pid || GetForegroundWindow()!=t.Window ||
                GetWindow(t.Window,4)!=IntPtr.Zero || GetLastActivePopup(t.Window)!=t.Window || ClassName(t.Window)=="#32770" ||
                !GetGUIThreadInfo(thread,ref info) || (info.Flags&30)!=0 || info.Active!=t.Window ||
                info.Focus==IntPtr.Zero || GetAncestor(info.Focus,2)!=t.Window ||
                GetWindowThreadProcessId(info.Focus,out pid)==0 || pid!=t.Pid)throw Changed();
            return info.Focus;
        }
        static void SafeElement(Target t,AutomationElement e) {
            if(e==null || e.Current.IsPassword || e.Current.ProcessId!=t.Pid || !e.Current.IsEnabled ||
                !Automation.Compare(AutomationElement.FromHandle(t.Window),Root(e,t)))throw Changed();
        }
        internal static ValuePattern NativeField(Target t,Item item,IntPtr control) {
            var e=item.Element;
            SafeElement(t,e);
            if(control==IntPtr.Zero || item.Kind!="write" || String.IsNullOrWhiteSpace(e.Current.Name) ||
                new IntPtr(e.Current.NativeWindowHandle)!=control ||
                e.Current.ControlType!=ControlType.Edit || e.Current.IsOffscreen ||
                !SingleLine(ClassName(control),Style(control,-16)) || GetAncestor(control,2)!=t.Window ||
                !Automation.Compare(e,AutomationElement.FromHandle(control)))throw Changed();
            var last=Describe(e,item.Bounds);
            if(last==null || last.Identity!=item.Identity)throw Changed();
            var pattern=(ValuePattern)e.GetCurrentPattern(ValuePattern.Pattern);
            if(pattern.Current.IsReadOnly)throw Changed();
            return pattern;
        }
        internal sealed class Front
        {
            public readonly Target Target;
            readonly IntPtr focus;
            readonly uint dpi;
            readonly System.Windows.Rect area;
            public Frame Snapshot {get;private set;}
            public Item Field {get;private set;}
            public Front(Preferences prefs) {
                Target=Inspect(GetForegroundWindow(),true);
                if(Target==null)throw Eligibility.Stop(AccessKind.Unknown);
                if(prefs.Excludes(Target.App))throw Eligibility.Stop(AccessKind.Blocked);
                focus=Focus(Target);dpi=GetDpiForWindow(Target.Window);area=Area(Target);
                if(dpi==0 || area.Width<340 || area.Height<140 || area.Width*area.Height>18000000)throw Changed();
            }
            public bool Current() {
                try {
                    Verify(Target);
                    return Focus(Target)==focus && dpi==GetDpiForWindow(Target.Window) && area==Area(Target);
                } catch(Exception){return false;}
            }
            void Check() {if(!Current())throw Changed();}
            Frame Scan(CancellationToken ct) {
                ct.ThrowIfCancellationRequested();Check();
                var root=AutomationElement.FromHandle(Target.Window);
                var active=AutomationElement.FocusedElement;
                if(root.Current.IsPassword || (active!=null && active.Current.IsPassword))throw Eligibility.Stop(AccessKind.Blocked);
                SafeElement(Target,active);
                if(root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.IsPasswordProperty,true))!=null)throw Eligibility.Stop(AccessKind.Blocked);
                Check();var frame=Read(Target,false,ct,true);Check();
                if(frame.Area!=area)throw Changed();
                if(frame.Items.Count==0)throw Eligibility.Stop(AccessKind.ReadOnly);
                return frame;
            }
            public void Bind(bool draft,CancellationToken ct) {
                Snapshot=Scan(ct);
                if(!draft)return;
                var item=Snapshot.Items.SingleOrDefault(i=>i.Kind=="write" && new IntPtr(i.Element.Current.NativeWindowHandle)==focus);
                if(item==null || !SingleLine(ClassName(focus),Style(focus,-16)))throw Eligibility.Stop(AccessKind.ReadOnly);
                if(!item.Element.Current.HasKeyboardFocus || !Automation.Compare(item.Element,AutomationElement.FocusedElement))throw Changed();
                if(NativeField(Target,item,focus).Current.Value!="")throw Eligibility.Stop(AccessKind.ReadOnly);
                Check();Field=item;
            }
            public void Revalidate(CancellationToken ct) {
                var fresh=Scan(ct);
                if(!ManualGuide.Same(Snapshot,fresh,true))throw Changed();
            }
            public ValuePattern Match(CancellationToken ct) {
                var fresh=Scan(ct);
                var element=fresh.ById(Field.Id);
                if(element.Identity!=Field.Identity || element.Region!=Field.Region || element.Bounds!=Field.Bounds ||
                    !Automation.Compare(element.Element,Field.Element) || !element.Element.Current.HasKeyboardFocus ||
                    !Automation.Compare(element.Element,AutomationElement.FocusedElement))throw Changed();
                var pattern=NativeField(Target,element,focus);
                Check();ct.ThrowIfCancellationRequested();return pattern;
            }
            public void Write(string text,Attempt attempt,CancellationToken ct) {
                Rules.Allow(Field,"write",text);
                var pattern=Match(ct);
                SendOnce(attempt,()=>pattern.Current.Value,Current,()=>pattern.SetValue(text),ct);
            }
            public bool ReadBack(string text,CancellationToken ct) {
                return ConfirmRead(text,()=>{string value=Match(ct).Current.Value;Check();return value;},ct);
            }
        }
    }
}
