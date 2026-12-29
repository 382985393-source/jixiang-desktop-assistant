using System;
using System.Linq;
using System.Collections.Generic;
using System.Speech.Recognition;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;

namespace Jixiang
{
    sealed partial class Workshop
    {
        internal readonly Window View;
        readonly Profiles book;
        readonly Preferences options;
        readonly Vault vault;
        readonly Target target;
        readonly Frame frame;
        readonly TextBlock status=Label("",13);
        readonly CheckBox remember=new CheckBox();
        internal readonly ComboBox Engine=new ComboBox{Height=36,VerticalContentAlignment=VerticalAlignment.Center};
        internal readonly ComboBox Language=new ComboBox{Height=36,VerticalContentAlignment=VerticalAlignment.Center};
        internal readonly CheckBox Hold=new CheckBox();
        internal readonly TextBox Words=Edit(2300,90),Exclusions=Edit(600,35),Name=Edit(36,35);
        internal readonly ListBox Saved=new ListBox{Height=116,Padding=new Thickness(6),BorderBrush=Paint("#C9DAD6")};
        internal readonly TabControl Tabs=new TabControl();
        internal Recipe Chosen;
        internal Func<CancellationTokenSource,Task<Frame>> ReadFresh;
        internal readonly TextBlock MatchResult=Label("",13);
        CancellationTokenSource matching;
        internal readonly ComboBox From=new ComboBox{Height=36,VerticalContentAlignment=VerticalAlignment.Center};
        readonly List<List<Step>> ranges=new List<List<Step>>();
        internal Profiles Updated {get{return book;}}
        static Brush Paint(string s) {return (Brush)new BrushConverter().ConvertFromString(s);}
        static string T(string zh,string en) {return Ui.Pick(zh,en);}
        static TextBlock Label(string s,int size=14) {
            return new TextBlock{Text=s,FontSize=size,TextWrapping=TextWrapping.Wrap,Foreground=Paint("#38575A"),
                Margin=new Thickness(0,7,0,6),FontWeight=size>14?FontWeights.SemiBold:FontWeights.Normal};
        }
        static TextBox Edit(int limit,int height) {
            return new TextBox{Height=height,MaxLength=limit,AcceptsReturn=height>40,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                Padding=new Thickness(8,5,8,5),TextWrapping=height>40?TextWrapping.Wrap:TextWrapping.NoWrap,BorderBrush=Paint("#C6D7D4")};
        }
        StackPanel Page(string title) {
            var page=new StackPanel{Margin=new Thickness(21,11,21,17)};
            Tabs.Items.Add(new TabItem{Header=title,Padding=new Thickness(9,8,9,8),
                Content=new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
            return page;
        }
        Button Button(string title,Action act,bool primary=false) {
            var b=new Button{Content=title,Height=36,Padding=new Thickness(13,3,13,3),Margin=new Thickness(0,0,7,0),
                Background=Paint(primary?"#086F63":"#FFFFFF"),Foreground=Paint(primary?"#FFFFFF":"#185C55"),
                BorderBrush=Paint(primary?"#086F63":"#BBD2CD"),Cursor=System.Windows.Input.Cursors.Hand};
            b.Click+=(s,e)=>{try{act();}catch(Exception err){status.Text=err is Notice?err.Message:Ui.T("请检查模型设置。");}};
            return b;
        }
        readonly int OriginalEngine;
        public Workshop(Window owner,Profiles original,Vault storage,Target window,Frame snapshot,List<Step> plan,string[] history,int page,Recent recent=null) {
            book=original.Copy();options=book.Options;OriginalEngine=options.Engine;vault=storage;target=window;frame=snapshot;var draft=plan;
            View=new Window{Owner=owner,Title=T("助手工具","Assistant tools"),Background=Paint("#F4F7F7"),
                FontFamily=owner.FontFamily,FontSize=14,Foreground=Paint("#17383D"),Width=Math.Min(700,SystemParameters.WorkArea.Width-16),
                Height=Math.Min(702,SystemParameters.WorkArea.Height-16),MinWidth=495,MinHeight=395,ShowInTaskbar=false,
                WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var root=new Grid{Background=View.Background};var body=new DockPanel{Margin=new Thickness(19,10,19,17)};
            root.Children.Add(body);View.Content=root;
            var heading=Label(View.Title,21);DockPanel.SetDock(heading,Dock.Top);body.Children.Add(heading);
            var footer=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
            DockPanel.SetDock(footer,Dock.Bottom);body.Children.Add(footer);
            var cancel=Button(Ui.T("取消"),()=>View.DialogResult=false);cancel.IsCancel=true;
            footer.Children.Add(cancel);footer.Children.Add(Button(Ui.T("应用"),Apply,true));
            status.Foreground=Paint("#964426");status.MinHeight=19;DockPanel.SetDock(status,Dock.Bottom);body.Children.Add(status);
            remember.IsChecked=book.Remember;
            remember.Content=T("在本机加密保存设置、流程、词表和模型密钥","Encrypt settings, routines, glossary and keys on this device");
            remember.Margin=new Thickness(0,13,0,0);DockPanel.SetDock(remember,Dock.Bottom);body.Children.Add(remember);
            remember.Unchecked+=(s,e)=>status.Text=T("应用后将清除已保存的整组配置。","Apply to clear all saved settings.");
            body.Children.Add(Tabs);Tabs.BorderBrush=Paint("#C9DAD6");
            var speech=Page(T("语音与设备","Speech & devices"));
            var pair=new Grid();
            pair.ColumnDefinitions.Add(new ColumnDefinition());pair.ColumnDefinitions.Add(new ColumnDefinition());
            var left=new StackPanel{Margin=new Thickness(0,0,10,0)};var right=new StackPanel();
            pair.Children.Add(left);pair.Children.Add(right);Grid.SetColumn(right,1);speech.Children.Add(pair);
            left.Children.Add(Label(T("识别语言","Recognition language"),16));
            Language.ItemsSource=new[]{T("跟随界面","Match interface"),"中文","English"};
            Language.SelectedIndex=options.Language=="auto"?0:options.Language=="zh"?1:2;
            left.Children.Add(Language);
            right.Children.Add(Label(T("本地语音引擎","Local speech engine"),16));
            Engine.ItemsSource=new[]{"Windows",PackName(1,"SenseVoice"),PackName(2,"Whisper tiny")};
            Engine.SelectedIndex=options.Engine;right.Children.Add(Engine);
            speech.Children.Add(Label(T("离线包只生成预览。实时授权使用 Windows，模型听写使用单独指定的服务。",
                "Offline packs only preview. Live permission uses Windows. AI dictation uses its assigned service."),13));
            Hold.Content=T("按住 F8 说指令，松开后预览","Hold F8 to speak, release to preview");
            Hold.IsChecked=options.Hold;Hold.Margin=new Thickness(0,13,0,5);speech.Children.Add(Hold);
            AddTrials(speech);
            var terms=Page(T("词表与排除","Glossary"));
            terms.Children.Add(Label(T("听写词表","Dictation glossary"),16));
            terms.Children.Add(Label(T("每行一组，例如「云衫=云杉」。不修改动作口令。","One pair per line, such as Mayple=Maple. Commands are unchanged."),13));
            Words.Text=options.Words;terms.Children.Add(Words);
            terms.Children.Add(Label(T("排除应用（进程名，以逗号分隔）","Exclude apps by process name, separated by commas"),14));
            Exclusions.Text=options.Exclusions;terms.Children.Add(Exclusions);
            var check=Button(T("检查语音与模型配置","Check speech and models"),Health);
            check.HorizontalAlignment=HorizontalAlignment.Left;check.Margin=new Thickness(0,12,0,0);
            terms.Children.Add(check);terms.Children.Add(health);
            var routines=Page(T("常用流程","Routines"));
            routines.Children.Add(Label(T("选择步骤","Choose steps"),16));
            ranges.Add(draft);
            if(recent!=null)ranges.AddRange(recent.Ranges(target));
            From.Items.Add(draft==null?T("暂无预览 · 可选下拉中的已验证步骤","No preview · Choose verified steps below"):
                T("预览 · ","Preview · ")+String.Join(" → ",draft.Select(x=>x.Title)));
            foreach(var run in ranges.Skip(1))From.Items.Add(T("已验证 · ","Verified · ")+String.Join(" → ",run.Select(x=>x.Title)));
            From.SelectedIndex=draft==null && From.Items.Count>1?1:0;
            routines.Children.Add(From);
            routines.Children.Add(Label(T("仅连续 2 至 4 个勾选、选择或展开收起动作。","Use 2–4 consecutive toggles, selections or expansions."),13));
            routines.Children.Add(Label(T("流程名","Routine name")));
            var addrow=new DockPanel();var add=Button(T("添加","Add"),Add);
            From.SelectionChanged+=(s,e)=>add.IsEnabled=From.SelectedIndex>=0 && ranges[From.SelectedIndex]!=null;
            add.IsEnabled=ranges[From.SelectedIndex]!=null;add.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(add,Dock.Right);
            addrow.Children.Add(add);addrow.Children.Add(Name);routines.Children.Add(addrow);
            routines.Children.Add(Label(T("已添加的流程","Your routines"),16));
            routines.Children.Add(Saved);Reload(0);
            var actions=new WrapPanel{Margin=new Thickness(0,9,0,0)};
            actions.Children.Add(Button(T("试匹配","Dry run"),DryRun));
            actions.Children.Add(Button(T("应用并预览","Apply and preview"),Preview,true));
            actions.Children.Add(Button(T("移除","Remove"),Remove));routines.Children.Add(actions);routines.Children.Add(MatchResult);
            Customize(routines);
            Saved.SelectionChanged+=(s,e)=>{if(matching!=null)matching.Cancel();MatchResult.Text="";SelectedRoutine();};
            View.Closing+=(s,e)=>{if(matching!=null)matching.Cancel();};
            routines.Children.Add(Label(T("也可以输入「流程 名称」。每次重新匹配当前窗口，不保存输入内容或授权。","You can type “routine name”. Rechecks the current window. No typed values or permissions are saved."),13));
            var activity=Page(T("执行记录","History"));
            activity.Children.Add(Label(T("当前窗口 · 最近 24 步","This window · Last 24 actions"),16));
            activity.Children.Add(Label(T("仅本次会话。待核对的操作可能已经生效，请先查看目标窗口。","Session only. If a result needs review, check the target before acting again.")));
            if(history.Length==0)activity.Children.Add(Label(T("暂无记录","No actions yet")));
            foreach(var row in history.Reverse())activity.Children.Add(Label(row));
            var termTab=Tabs.Items[1];Tabs.Items.RemoveAt(1);Tabs.Items.Add(termTab);
            Shortcuts(Page(T("快捷键","Shortcut")));
            Tabs.SelectedIndex=page;
        }
        readonly TextBlock health=Label("",13);
        static string PackName(int k,string name) {
            return name+(LocalSpeech.Present(k)?"":T(" · 缺少离线包"," · pack missing"));
        }
        void Health() {
            string local;
            try {
                var installed=SpeechRecognitionEngine.InstalledRecognizers().Select(r=>r.Culture.TwoLetterISOLanguageName).ToList();
                local="中文 "+(installed.Contains("zh")?"✓":"—")+"    English "+(installed.Contains("en")?"✓":"—");
            } catch(Exception){local=T("无法读取识别器","Recognizer check unavailable");}
            health.Text="Windows   "+local+"\n"+PackName(1,"SenseVoice")+"   "+PackName(2,"Whisper tiny")+"\n"+book.Items.Count+T(" 组模型配置。未打开麦克风，未联网。"," profiles. No microphone or network access used.");
        }
        void Reload(int i) {
            Saved.ItemsSource=null;Saved.ItemsSource=options.Routines;
            Saved.SelectedIndex=Math.Min(i,options.Routines.Count-1);
        }
        internal void Add() {
            var entry=Recipe.Create(Name.Text,target,frame,ranges[From.SelectedIndex],From.SelectedIndex!=0);
            options.Routines.Add(entry);
            try {options.Validate();}catch{options.Routines.Remove(entry);throw;}
            Name.Clear();Reload(options.Routines.Count-1);
            status.Text=T("已添加，点应用生效。","Added. Apply to keep it.");
        }
        internal void Remove() {
            var r=Saved.SelectedItem as Recipe;
            if(r==null)return;
            options.Routines.Remove(r);Reload(0);
            status.Text=T("应用后移除。","Apply to remove.");
        }
        internal async void DryRun() {
            var entry=Saved.SelectedItem as Recipe;
            if(entry==null){status.Text=T("请选择一个流程。","Select a routine.");return;}
            if(matching!=null)return;
            var source=new CancellationTokenSource();matching=source;var ct=source.Token;
            try {
                if(!target.Practice && (ReadFresh==null || new Preferences{Exclusions=Exclusions.Text}.Excludes(target.App)))throw Desktop.Changed();
                MatchResult.Text=T("正在读取…","Reading…");
                var fresh=ReadFresh==null?frame:await ReadFresh(source);
                ct.ThrowIfCancellationRequested();
                var failed=new List<int>();var lines=new List<string>();var steps=entry.Inspect(target,fresh,lines,failed);
                OfferRepair(fresh,failed);
                MatchResult.Text=String.Join("\n",lines);
                status.Text=steps==null?T("匹配被阻止，未执行。","Blocked. No actions sent."):
                    T("试匹配完成，未执行。","Dry run complete. No actions sent.");
                MatchResult.BringIntoView();
            }catch(OperationCanceledException){}catch(Exception ex){
                MatchResult.Text="";status.Text=ex is Notice?ex.Message:Desktop.Changed().Message;
            }finally{source.Dispose();matching=null;}
        }
        void Preview() {
            var r=Saved.SelectedItem as Recipe;
            if(r==null){status.Text=T("请选择一个流程。","Select a routine.");return;}
            Chosen=r;
            try {Apply();} catch {Chosen=null;throw;}
        }
        internal void Apply() {
            var selected=Saved.SelectedItem as Recipe;
            if(selected!=null && ((pin.IsChecked==true)!=selected.Pinned || (selected.Alias??"")!=alias.Text.Trim()))UpdateShortcut();
            options.Engine=Engine.SelectedIndex;
            if(options.Engine>0 && !LocalSpeech.Present(options.Engine) && options.Engine!=OriginalEngine)
                throw new Notice(T("未找到离线包，请安装或选择 Windows。","Install the offline pack or select Windows."));
            options.Language=new[]{"auto","zh","en"}[Language.SelectedIndex];
            options.Shortcut=keys.SelectedIndex;options.QuickMode=mode.SelectedIndex;
            options.Hold=Hold.IsChecked==true;options.Words=Words.Text.Trim();options.Exclusions=Exclusions.Text.Trim();
            book.Remember=remember.IsChecked==true;
            vault.Apply(book); View.DialogResult=true;
        }
    }

    sealed partial class Shell
    {
        void Studio(int page) {
            if(busy||speech!=null||preparing)return;
            var ui=new Workshop(View,profiles,vault,target,current,index==0 && !needsReview?plan:null,receipts.ToArray(),page,recent);
            var selected=target;
            ui.ReadFresh=c=>selected.Practice?Task.FromResult(PracticeFrame()):Limited(()=>Desktop.Read(selected,false,c.Token,true),c);
            if(ui.View.ShowDialog()!=true)return;
            profiles=ui.Updated;choices=null;bool active=ApplyKeys();
            ResetPlan();
            if(!target.Practice && profiles.Options.Excludes(target.App)) {
                Picker.SelectedItem=local;RefreshWindows();return;
            }
            if(ui.Chosen!=null)OpenRecipe(ui.Chosen);
            else if(active)Status(profiles.Remember?Ui.Pick("设置已加密保存。","Saved with Windows encryption."):Ui.Pick("已应用到本次会话。","Applied for this session."));
        }
        bool TryRoutine(string phrase) {
            var text=phrase.Trim();
            var alias=Aliases.Resolve(profiles.Options,text);
            if(alias!=null){EndSpeech();OpenRecipe(alias);return true;}
            if(!text.StartsWith("流程") && !text.StartsWith("routine ",StringComparison.OrdinalIgnoreCase))return false;
            string name=text.Substring(text.StartsWith("流程")?2:8).Trim();
            var r=profiles.Options.Routines.FirstOrDefault(e=>String.Equals(e.Name,name,StringComparison.OrdinalIgnoreCase));
            if(r==null)throw new Notice(Ui.Pick("未找到同名流程。","Routine not found."));
            OpenRecipe(r);return true;
        }
        internal async void OpenRecipe(Recipe entry) {
            if(busy||speech!=null||preparing)return;
            ResetPlan();Discard();var token=Begin();
            try {
                if(!target.Practice && profiles.Options.Excludes(target.App))throw Desktop.Changed();
                var fresh=target.Practice?PracticeFrame():await Limited(()=>Desktop.Read(target,false,token,true),running);
                token.ThrowIfCancellationRequested();
                if(target.Practice)current=fresh;else SetFrame(fresh);
                var detail=new List<string>();
                var steps=entry.Inspect(target,fresh,detail);
                if(steps==null) {
                    Text("PlanTitle").Text=Ui.Pick("流程试匹配","Routine dry run");
                    Visible(Find<StackPanel>("Empty"),false);
                    foreach(string row in detail)Steps.Children.Add(Note(row,"#265451"));
                    Status(Ui.Pick("匹配被阻止，未执行。","Blocked. No action sent."),true);
                    return;
                }
                Input.Text=Ui.Pick("流程 ","routine ")+entry.Name;
                if(steps.Count==0){Status(Ui.Pick("目标状态已满足，未执行。","Already satisfied. No action sent."));return;}
                Present(steps);
            } catch(OperationCanceledException){}catch(Exception e){Error(e);}
            finally{Finish();}
        }
    }
}
