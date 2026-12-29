using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

namespace Jixiang
{
    sealed class RecipePart
    {
        public string Role {get;set;}
        public string Match {get;set;}
        public string Action {get;set;}
        public int Direction {get;set;}
    }

    // Only capability, relative order and fingerprints are retained. A preview always rebinds.
    sealed class Recipe
    {
        public string Name {get;set;}
        public string Application {get;set;}
        public List<RecipePart> Parts {get;set;}
        public override string ToString(){return Name;}
        static string Fingerprint(string value) {
            using(var hash=SHA256.Create())
                return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(value.Normalize())));
        }
        static string App(Target t){return Fingerprint(t.Practice?"practice":"app:"+t.App);}
        static string Match(Target t,Item item) {
            string label=item.Label;
            if(t.Practice && item.Kind=="check") {
                switch(label) {
                    case "整理照片":case "Photos":label="~photos";break;
                    case "校对字幕":case "Subtitles":label="~subtitles";break;
                    case "准备周报":case "Weekly plan":label="~weekly";break;
                }
            }
            return Fingerprint(item.Role+"\n"+label);
        }
        static Notice Bad() {return new Notice(Ui.Pick(
            "流程需要 2 至 4 个唯一的勾选、选择或展开收起目标。请检查名称和窗口。",
            "Use 2–4 unique toggles, selections or expansions. Check names and window."));}
        public void Validate() {
            if(String.IsNullOrWhiteSpace(Name)||Name.Length>36||Rules.Protected(Name)||Voice.StopWord(Name)
                || Application==null||Application.Length!=44 || Parts==null|| Parts.Count<2||Parts.Count>4)throw Bad();
            if(Parts.Any(p=>p==null || p.Match==null || p.Match.Length!=44 || !Attempt.Observable(p.Action) ||
                p.Role!=(p.Action=="select"?"select":p.Action=="check"||p.Action=="uncheck"?"check":"branch")) ||
                Parts.Select(p=>p.Match).Distinct().Count()!=Parts.Count || Parts[0].Direction!=0 ||
                Parts.Skip(1).Any(p=>p.Direction!=1 && p.Direction!=-1))throw Bad();
        }
        public static Recipe Create(string name,Target t,Frame frame,List<Step> steps) {
            if(steps==null||frame.Partial||steps.Count<2||steps.Count>4)throw Bad();
            Commands.CheckPlan(steps);
            var r=new Recipe{Name=name.Trim(),Application=App(t),Parts=new List<RecipePart>()};
            int previous=0;
            foreach(var step in steps) {
                if(!Attempt.Observable(step.Verb))throw Bad();
                var i=frame.Resolve(step);
                string key=Match(t,i);
                if(frame.Items.Count(x=>Match(t,x)==key)!=1)throw Bad();
                r.Parts.Add(new RecipePart{Role=i.Role,Match=key,Action=step.Verb,
                    Direction=previous==0?0:Math.Sign(i.Id-previous)});
                previous=i.Id;
            }
            r.Validate();return r;
        }
        public List<Step> Bind(Target t,Frame frame) {
            Validate();
            var failed=new Notice(Ui.Pick("窗口、目标或顺序不匹配。请重新选择并读取。","Window, targets or order changed. Select the target and refresh."));
            if(App(t)!=Application || frame.Partial)throw failed;
            var result=new List<Step>();int previous=0;
            foreach(var p in Parts) {
                var found=frame.Items.Where(i=>i.Role==p.Role && Match(t,i)==p.Match).ToArray();
                if(found.Length!=1 || (previous!=0 && p.Direction!=Math.Sign(found[0].Id-previous)))throw failed;
                var item=found[0];previous=item.Id;
                if(Rules.Protected(item.Label))throw failed;
                if((p.Action=="check" && item.Checked==true) || (p.Action=="uncheck" && item.Checked==false) ||
                   (p.Action=="select" && item.Selected==true) || (p.Action=="expand" && item.Kind=="collapse") ||
                   (p.Action=="collapse" && item.Kind=="expand"))continue;
                result.Add(new Step(item,p.Action));
            }
            if(result.Count!=0)Commands.CheckPlan(result);
            return result;
        }
    }
    sealed class Preferences
    {
        public string Language {get;set;}
        public bool Hold {get;set;}
        public int Engine {get;set;}
        public string Words {get;set;}
        public string Exclusions {get;set;}
        public List<Recipe> Routines {get;set;}
        public Preferences() {Language="auto";Words="";Exclusions="";Routines=new List<Recipe>();}
        public string Recognition {get{return Language=="auto"?(Ui.English?"en":"zh"):Language;}}
        public Preferences Copy() {
            var p=(Preferences)MemberwiseClone();p.Routines=Routines.ToList();return p;
        }
        public bool Excludes(string app) {
            return Exclusions.Split(new[]{',','\r','\n','，'},StringSplitOptions.RemoveEmptyEntries)
                .Any(s=>String.Equals(Regex.Replace(s.Trim(),@"(?i)\.exe$",""),app,StringComparison.OrdinalIgnoreCase));
        }
        public void Validate() {
            if(Engine<0 || Engine>2)throw new Notice(Ui.Pick("请重新选择语音引擎。","Choose a speech engine."));
            if(Language!="auto" && Language!="zh" && Language!="en" || Routines==null || Routines.Count>20 ||
                Routines.Any(r=>r==null) || Routines.Select(r=>r.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=Routines.Count)
                throw new Notice(Ui.Pick("最多 20 个流程，名称不可重复。","Up to 20 routines with unique names."));
            foreach(var r in Routines)r.Validate();
            if(Exclusions==null||Exclusions.Length>600 || Regex.IsMatch(Exclusions,@"[\\/:*?\p{Cf}]"))
                throw new Notice(Ui.Pick("仅填应用程序名，用逗号分隔。","Enter app names separated by commas."));
            Dictionary();
        }
        Dictionary<string,string> Dictionary() {
            var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var bad=new Notice(Ui.Pick("每行写一组「原词=新词」。只用普通词语，最多 40 组。","One original=replacement per line. Use ordinary words, up to 40 pairs."));
            if(Words==null || Words.Length>2300)throw bad;
            foreach(string row in Words.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)) {
                if(String.IsNullOrWhiteSpace(row))continue;
                string[] parts=row.Split('=').Select(v=>v.Trim()).ToArray();
                if(parts.Length!=2 || map.Count>=40 || map.ContainsKey(parts[0]) || parts.Any(w=>
                    !Regex.IsMatch(w,@"\A[\p{L}][\p{L} .-]{0,23}\z") || Rules.Protected(w) ||
                    Regex.IsMatch(w,@"(?i)不|别|没|取消|停止|编号|[一二三四五六七八九十百千万元]|(?:^|\W)(?:no|not|never|stop|cancel|one|two|three|four|five|six|seven|eight|nine|ten)(?:$|\W)")))throw bad;
                map.Add(parts[0],parts[1]);
            }
            return map;
        }
        public string Correct(string text) {
            var map=Dictionary();if(map.Count==0)return text;
            string pattern=String.Join("|",map.Keys.OrderByDescending(w=>w.Length).Select(Regex.Escape));
            var corrected=Regex.Replace(text,@"(?<![a-z0-9])(?:"+pattern+@")(?![a-z0-9])",
                m=>map[m.Value],RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            return corrected.Length>650?text:corrected;
        }
    }
}
