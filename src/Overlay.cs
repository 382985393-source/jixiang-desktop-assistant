using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace Jixiang
{
    sealed class Shortcut : IDisposable
    {
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,int flags,int key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
        const int MainId=0x4451,ConfirmId=0x4452;
        internal const int Flags=0x4003; // MOD_NOREPEAT, Ctrl and Alt
        readonly HwndSource source;
        readonly Action<bool> invoke;
        int key;
        bool confirm;
        public Shortcut(Window owner,Action<bool> call) {
            source=HwndSource.FromHwnd(new WindowInteropHelper(owner).Handle);
            invoke=call;source.AddHook(Message);
        }
        public bool Set(int index) {
            Disarm();
            if(key!=0)UnregisterHotKey(source.Handle,MainId);
            key=0;
            if(index==0)return true;
            if(index<1 || index>3 || !RegisterHotKey(source.Handle,MainId,Flags,73+index))return false;
            key=73+index;return true;
        }
        public bool Arm() {
            Disarm();confirm=key!=0 && RegisterHotKey(source.Handle,ConfirmId,Flags,13);
            return confirm;
        }
        public void Disarm() {
            if(confirm){UnregisterHotKey(source.Handle,ConfirmId);confirm=false;}
        }
        IntPtr Message(IntPtr h,int code,IntPtr id,IntPtr data,ref bool used) {
            if(code!=0x312 || key==0 || (data.ToInt64()&15)!=3)return IntPtr.Zero;
            int pressed=(int)(data.ToInt64()>>16);
            bool accept=id.ToInt32()==ConfirmId && confirm && pressed==13;
            if(accept || (id.ToInt32()==MainId && pressed==key)) {
                used=true;if(accept)Disarm();
                invoke(accept);
            }
            return IntPtr.Zero;
        }
        public void Dispose() {Set(0);source.RemoveHook(Message);}
    }

    static class Hints
    {
        internal static IEnumerable<string> FindPhrases(Frame frame,bool zh) {
            foreach(var label in frame.Items.Take(50).Select(i=>i.Label).Distinct())
                if(label.Length<=24 && label.All(c=>Char.IsLetterOrDigit(c)||c==' ') && !Rules.Protected(label))
                    yield return zh?label+"在哪里":"where is "+label;
        }
        internal static string Examples(Frame frame,bool zh) {
            return String.Join("   ·   ",FindPhrases(frame,zh).Concat(Voice.Phrases(frame,zh).Where(s=>{
                try {return Commands.Parse(frame,s).Count==1;}catch(Notice){return false;}
            })).Distinct().Take(3));
        }
        internal static Item[] Locate(Frame frame,string input) {
            string s=input.Trim().TrimEnd('。','.','!','！','?','？');
            if(Voice.StopWord(s) || SpeechCorrection.IsUncertain(s))return new Item[0];
            if(s=="显示编号" || s.Equals("show numbers",StringComparison.OrdinalIgnoreCase))return frame.Items.Take(50).ToArray();
            var find=Regex.Match(s,@"^(?:where is\s+(.+)|(.+?)\s*(?:在哪里|在哪))$",RegexOptions.IgnoreCase);
            if(find.Success) {
                string label=(find.Groups[1].Value+find.Groups[2].Value).Trim();
                return frame.Items.Where(i=>String.Equals(i.Label,label,StringComparison.OrdinalIgnoreCase)).ToArray();
            }
            try {
                var steps=Commands.Parse(frame,s);
                if(steps.Count!=1 || steps[0].Verb=="write")return new Item[0];
                return new[]{frame.Resolve(steps[0])};
            } catch(Ambiguous e){return e.Choices;}
        }
        internal static bool Crowded(IEnumerable<Item> items,double w,double h,double width=46,double height=25) {
            var used=new List<Rect>();
            foreach(var item in items) {
                var p=Pin(item.Bounds,w,h);var badge=new Rect(p.X,p.Y,width,height);
                if(used.Count>=50 || used.Any(r=>r.IntersectsWith(badge)))return true;
                used.Add(badge);
            }
            return false;
        }
        internal static Point Pin(Rect bounds,double width,double height) {
            return new Point(Math.Max(0,Math.Min(bounds.Left,width-38)),Math.Max(0,Math.Min(bounds.Top,height-24)));
        }
    }

    sealed class Overlay : IDisposable
    {
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr h,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetStyle(IntPtr h,int index,int value);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,int flags);
        internal const int Ignore=0x080000A0; // NOACTIVATE, TOOLWINDOW, TRANSPARENT
        readonly Window window=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
            ShowActivated=false,ShowInTaskbar=false,Focusable=false,IsHitTestVisible=false,Topmost=true,
            AllowsTransparency=true,Background=Brushes.Transparent,WindowStartupLocation=WindowStartupLocation.Manual};
        readonly Canvas canvas=new Canvas{ClipToBounds=true};
        internal readonly IntPtr Handle;
        internal bool Passive {get{return (GetStyle(Handle,-20)&Ignore)==Ignore && !window.ShowActivated && !window.IsHitTestVisible;}}
        static Brush Ink(string code){return (Brush)new BrushConverter().ConvertFromString(code);}
        public Overlay(Rect area) {
            canvas.Width=area.Width;canvas.Height=area.Height;
            window.Content=new Viewbox{Stretch=Stretch.Fill,Child=canvas};
            window.Width=area.Width;window.Height=area.Height;
            window.Left=area.Left;window.Top=area.Top;
            try {
                Handle=new WindowInteropHelper(window).EnsureHandle();
                SetStyle(Handle,-20,GetStyle(Handle,-20)|Ignore);
                if(!Passive)throw Desktop.Changed();
                window.Show();
                if(!SetWindowPos(Handle,new IntPtr(-1),(int)area.Left,(int)area.Top,(int)area.Width,(int)area.Height,0x10) || !Passive)
                    throw Desktop.Changed();
            } catch{window.Close();throw;}
        }
        internal bool Draw(string caption,IEnumerable<Item> items) {
            canvas.Children.Clear();
            var data=items.ToList();
            if(Hints.Crowded(data,canvas.Width,canvas.Height)) {
                string hint=Ui.Pick("编号密集 · 在助手中查看列表","Crowded · Open the controls list");
                caption+="\n"+hint;
                if(canvas.Height>=320)caption+="\n"+String.Join("\n",data.Take(3).Select(i=>i.Location.Substring(0,Math.Min(i.Location.Length,34))));
                data.Clear();
            }
            foreach(var item in data) {
                var badge=new Border{Background=Ink("#076D62"),CornerRadius=new CornerRadius(5),BorderBrush=Brushes.White,
                    BorderThickness=new Thickness(1),Padding=new Thickness(5,1,5,1),
                    Child=new TextBlock{Text="#"+item.Id,FontSize=14,Foreground=Brushes.White,FontWeight=FontWeights.SemiBold}};
                var p=Hints.Pin(item.Bounds,canvas.Width,canvas.Height);
                Canvas.SetLeft(badge,p.X);Canvas.SetTop(badge,p.Y);canvas.Children.Add(badge);
            }
            var card=new Border{MaxWidth=Math.Min(850,canvas.Width-32),Background=Ink("#FA103F40"),
                Padding=new Thickness(16,10,16,10),CornerRadius=new CornerRadius(10),Child=new TextBlock{Text=caption,
                    Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,FontSize=16,FontWeight=FontWeights.Medium}};
            card.Measure(new Size(card.MaxWidth,Double.PositiveInfinity));
            if(card.DesiredSize.Height>canvas.Height-28)return false;
            bool top=data.Count(i=>i.Bounds.Top<canvas.Height*0.5)<data.Count/2.0;
            Canvas.SetLeft(card,(canvas.Width-card.DesiredSize.Width)/2);
            Canvas.SetTop(card,top?12:canvas.Height-card.DesiredSize.Height-12);
            canvas.Children.Add(card);canvas.UpdateLayout();return true;
        }
        public void Dispose(){window.Close();}
    }
}
