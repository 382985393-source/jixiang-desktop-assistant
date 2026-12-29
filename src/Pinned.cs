using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace Jixiang
{
    static class Aliases
    {
        static Notice Conflict(){return new Notice(Ui.Pick("口令与编号、保留词或名称冲突。换一个短语，或手选流程。",
            "Phrase conflicts with numbers, reserved words or a name. Rename or choose manually."));}
        // Conservative, finite list of common command homophones. No phonetic model.
        static readonly Regex Reserved=new Regex(@"(?ix)
            停|亭|婷止|庭止|挺直|取消|取销|取笑|等|换|别|不|没|否|编号|号|显示|流程|点击|勾|选|收起|展开|滚动|填写|输入|查找|在哪|第|零|〇|一|二|两|三|四|五|六|七|八|九|十|百|千|万|
            \b(stop|stopp|cancel|council|halt|wait|weight|pause|paws|end|no|know|not|knot|never|don|change|instead|correction|routine|click|press|check|uncheck|select|expand|collapse|scroll|type|write|show|numbers?|where|find|choose|use|switch|zero|one|won|two|too|to|three|four|for|fore|five|six|seven|eight|ate|nine|ten|first|second|third|fourth|fifth|sixth|seventh|eighth|ninth|tenth|hundred|thousand)\b",RegexOptions.CultureInvariant);
        internal static string Key(string s){return Regex.Replace((s??"").Trim().ToLowerInvariant(),@"\s+","");}
        internal static void Check(string s,string lang) {
            if(s==null || s.Length>28 || s.Length<2 || lang!="zh" && lang!="en" ||
               !Regex.IsMatch(s,lang=="en"?@"\A[a-zA-Z]+(?: [a-zA-Z]+)*\z":@"\A[\u4e00-\u9fff]{2,12}\z") ||
               Reserved.IsMatch(s) || Voice.StopWord(s) || Rules.Protected(s) || SpeechCorrection.IsUncertain(s))throw Conflict();
        }
        internal static void Validate(List<Recipe> recipes) {
            var taken=new HashSet<string>(recipes.Select(r=>Key(r.Name)));
            foreach(var r in recipes.Where(r=>!String.IsNullOrEmpty(r.Alias)))if(!taken.Add(Key(r.Alias)))throw Conflict();
        }
        internal static Recipe Resolve(Preferences p,string phrase) {
            return p.Routines.SingleOrDefault(r=>r.AliasLanguage==p.Recognition && !String.IsNullOrEmpty(r.Alias) &&
                String.Equals(r.Alias,phrase.Trim(),StringComparison.OrdinalIgnoreCase));
        }
    }
    sealed partial class Workshop
    {
        internal readonly TextBox alias=Edit(28,35),copyName=Edit(36,35);
        internal readonly CheckBox pin=new CheckBox{Margin=new Thickness(0,8,0,6)};
        internal readonly ComboBox failedStep=new ComboBox{Height=34},replacement=new ComboBox{Height=34};
        readonly StackPanel repair=new StackPanel();
        readonly TextBlock languageHint=Label("",13);
        Frame repairFrame;
        void Customize(StackPanel page) {
            repair.Children.Add(Label(T("修复失效步骤 · 选择替代控件","Repair a failed step · Choose a replacement"),15));
            repair.Children.Add(failedStep);repair.Children.Add(replacement);
            repair.Children.Add(Label(T("副本名称","Copy name")));repair.Children.Add(copyName);
            repair.Children.Add(Button(T("重新核对并保存副本","Recheck and save copy"),Repair));
            page.Children.Add(repair);
            pin.Content=T("固定到悬浮条 · 仅限已验证片段","Pin to mini bar · Verified sequences only");
            page.Children.Add(pin);
            page.Children.Add(Label(T("个人口令 · 仅打开预览","Personal phrase · Preview only"),15));
            page.Children.Add(languageHint);page.Children.Add(alias);
            page.Children.Add(Button(T("更新此流程","Update routine"),UpdateShortcut));
            failedStep.SelectionChanged+=(s,e)=>{
                var r=Saved.SelectedItem as Recipe;
                replacement.ItemsSource=null;
                if(r==null || repairFrame==null || failedStep.SelectedItem==null)return;
                var role=r.Parts[(int)failedStep.SelectedItem-1].Role;
                replacement.DisplayMemberPath="Location";
                replacement.ItemsSource=repairFrame.Items.Where(i=>i.Role==role && !Rules.Protected(i.Label)).ToArray();
            };
            Language.SelectionChanged+=(s,e)=>LanguageHint();
            SelectedRoutine();
        }
        void LanguageHint(){
            languageHint.Text=T("新口令使用当前识别语言 · ","New phrase uses recognition language · ")+(LanguageCode=="zh"?"中文":"English");
        }
        void SelectedRoutine() {
            var r=Saved.SelectedItem as Recipe;
            pin.IsEnabled=r!=null && r.VerifiedSource;pin.IsChecked=r!=null && r.Pinned;
            alias.Text=r==null?"":r.Alias??"";alias.IsEnabled=r!=null;
            LanguageHint();
            if(r!=null && !String.IsNullOrEmpty(r.Alias))languageHint.Text+=T("   已保存 · ","   Saved · ")+(r.AliasLanguage=="zh"?"中文":"English");
            repairFrame=null;repair.Visibility=Visibility.Collapsed;
        }
        internal void UpdateShortcut() {
            var r=Saved.SelectedItem as Recipe;
            if(r==null)throw new Notice(T("请选择一个流程。","Select a routine."));
            var edit=r.Copy();edit.Pinned=pin.IsChecked==true;
            string phrase=alias.Text.Trim();
            if(phrase!=(edit.Alias??"")) {edit.Alias=phrase;edit.AliasLanguage=phrase==""?null:LanguageCode;}
            var index=Saved.SelectedIndex;options.Routines[index]=edit;
            try{options.Validate();}catch{options.Routines[index]=r;throw;}
            Reload(index);status.Text=T("已更新，点应用生效。","Updated. Choose Apply to keep it.");
        }
        void OfferRepair(Frame fresh,List<int> failed) {
            repairFrame=fresh;
            failedStep.ItemsSource=failed.Select(i=>i+1).ToArray();
            if(failed.Count>0)failedStep.SelectedIndex=0;
            copyName.Text="";
            repair.Visibility=failed.Count==0?Visibility.Collapsed:Visibility.Visible;
        }
        internal async void Repair() {
            var r=Saved.SelectedItem as Recipe;var item=replacement.SelectedItem as Item;
            if(matching!=null || r==null || item==null || failedStep.SelectedItem==null) {
                status.Text=T("请指定失效步骤及替代控件。","Choose a failed step and replacement.");return;
            }
            int step=(int)failedStep.SelectedItem-1;string name=copyName.Text;
            var reference=repairFrame;
            var source=new CancellationTokenSource();matching=source;
            try {
                if(!target.Practice && (ReadFresh==null || new Preferences{Exclusions=Exclusions.Text}.Excludes(target.App)))throw Desktop.Changed();
                var fresh=ReadFresh==null?frame:await ReadFresh(source);
                source.Token.ThrowIfCancellationRequested();
                if(reference!=repairFrame || item!=replacement.SelectedItem || name!=copyName.Text ||
                    !ManualGuide.Same(reference,fresh,true) || new Preferences{Exclusions=Exclusions.Text}.Excludes(target.App))throw Desktop.Changed();
                var copy=r.Repair(name,target,fresh,step,fresh.ById(item.Id));
                options.Routines.Add(copy);
                try{options.Validate();}catch{options.Routines.Remove(copy);throw;}
                Reload(options.Routines.Count-1);status.Text=T("副本已匹配，点应用保存。","Copy matched. Choose Apply to save.");
            }catch(OperationCanceledException){}catch(Exception ex){status.Text=ex is Notice?ex.Message:Desktop.Changed().Message;}
            finally{source.Dispose();matching=null;}
        }
    }
    sealed partial class Shell
    {
        void PinnedMenu() {
            if(busy || preparing || speech!=null)return;
            var menu=new ContextMenu{PlacementTarget=Btn("StripPinned")};
            foreach(var r in profiles.Options.Routines.Where(x=>x.Pinned && x.VerifiedSource)) {
                var option=new MenuItem{Header=r.Name};
                option.Click+=(s,e)=>{
                    if(busy || preparing || speech!=null || !profiles.Options.Routines.Contains(r))return;
                    Cancel(Ui.Pick("重新试匹配","Checking again"));guiding=true;Compact(false);OpenRecipe(r);
                };
                menu.Items.Add(option);
            }
            if(menu.Items.Count>0)menu.IsOpen=true;
        }
    }
}
