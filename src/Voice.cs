using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Speech.Recognition;

namespace Jixiang
{
    // The list is frozen before listening. An id is consumed before dispatch, never after.
    sealed class VoicePass
    {
        public readonly Frame Original;
        public readonly Target Window;
        public readonly DateTime Until;
        readonly List<Step> pending;
        public int Count { get {return pending.Count;} }
        public VoicePass(Target window,Frame frame,IEnumerable<Step> approved) {
            Window=window; Original=frame;
            pending=approved.ToList();
            Commands.CheckPlan(pending);
            if(window.Practice || pending.Any(s=>s.Verb=="write")) throw new Notice(Ui.T("语音授权不支持填写。"));
            foreach(var step in pending) frame.Resolve(step);
            Until=DateTime.UtcNow.AddSeconds(30);
        }
        public void Revoke(){pending.Clear();}
        public bool StillMatches(Frame fresh) {
            return fresh!=null && !fresh.Partial && fresh.Area==Original.Area && pending.All(s=>fresh.Items.Count>=s.Id &&
                s.SameTarget(fresh.ById(s.Id)) && fresh.Items.Count(i=>i.Identity==s.Identity)==1 &&
                fresh.ById(s.Id).Checked==s.WasChecked && fresh.ById(s.Id).Selected==s.WasSelected &&
                fresh.ById(s.Id).Actions.Split('|').Contains(s.Verb));
        }
        public Step Use(Target window,string text,float score) {
            if(DateTime.UtcNow>=Until || window!=Window) throw new Notice(Ui.T("本次语音授权已结束。"));
            if(Voice.StopWord(text) || SpeechCorrection.IsUncertain(text) || !StillMatches(Original)){
                Revoke();throw new Notice(Ui.T("本次语音授权已结束。"));
            }
            var result=Commands.Parse(Original,text);
            if(result.Count!=1) throw new Notice(Ui.T("每次只说一项操作。"));
            var step=pending.FirstOrDefault(s=>Voice.MatchesPermission(s,result[0],score));
            if(step==null) throw new Notice(Ui.T("未匹配到剩余授权或置信度不足，未执行。"));
            pending.Remove(step);
            return step;
        }
    }

    // Desktop SAPI only. No microphone is opened while a grammar is being prepared.
    static class Voice
    {
        public static IEnumerable<string> Phrases(Frame frame,bool chinese) {
            yield return chinese?"停止":"stop";
            yield return chinese?"取消":"cancel";
            yield return chinese?"显示编号":"show numbers";
            yield return chinese?"等一下":"wait";
            for(int n=1;n<=4;n++) {
                yield return chinese?"等一下第"+"一二三四"[n-1]+"个":"wait the "+Commands.SpokenNumber(n,true)+" one";
                yield return chinese?"换第"+"一二三四"[n-1]+"个":"use the "+Commands.SpokenNumber(n,true)+" one";
            }
            foreach (var item in frame.Items.Take(50)) {
                foreach (var op in item.Actions.Split('|')) {
                    if (op=="write") continue;
                    string action=chinese ? Rules.Chinese(op) : op=="down"?"scroll down":op=="up"?"scroll up":op;
                    if ((op=="down"||op=="up") && frame.Items.Count(i=>i.Kind=="scroll")==1) yield return action;
                    string name=item.Label;
                    if(name.Length<=24 && name.All(c=>Char.IsLetterOrDigit(c)||c==' '))
                        yield return action+(chinese?"":" ")+name;
                    if (item.Id<=10 && chinese) yield return action+"第"+"一二三四五六七八九十"[item.Id-1]+"个";
                    if (!chinese) {
                        yield return action+" "+item.Id;
                        if(item.Id<=10) {
                            yield return action+" "+Commands.SpokenNumber(item.Id,false);
                            int ordinal=op=="click" || item.Kind=="check" ?
                                frame.Items.Count(i=>i.Id<=item.Id && i.Kind==item.Kind):item.Id;
                            yield return action+" the "+Commands.SpokenNumber(ordinal,true)+
                                (op=="click"?" button":item.Kind=="check"?" checkbox":" item");
                        }
                    }
                }
            }
        }
        public static SpeechRecognitionEngine Create(Frame frame,bool dictate,Preferences prefs=null) {
            string lang=(prefs??new Preferences()).Recognition;
            var r=SpeechRecognitionEngine.InstalledRecognizers()
                .OrderByDescending(p=>p.Culture.Name=="zh-CN")
                .FirstOrDefault(p=>p.Culture.TwoLetterISOLanguageName==lang);
            if (r==null) throw new Notice(lang=="zh"?Ui.Pick("缺少中文语音识别器，可改用文字。","Chinese recognition missing. Type instead."):
                Ui.Pick("缺少英文语音识别器，可改用文字。","English speech recognition is missing. Type instead."));
            var engine=new SpeechRecognitionEngine(r);
            try {
                if(dictate) engine.LoadGrammar(new DictationGrammar());
                else {
                    var names=prefs==null?Enumerable.Empty<string>():prefs.Routines
                        .Where(recipe=>recipe.Name.All(c=>Char.IsLetterOrDigit(c)||c==' '))
                        .Select(recipe=>(lang=="zh"?"流程":"routine ")+recipe.Name);
                    var phrases=Phrases(frame,lang=="zh").Concat(Hints.FindPhrases(frame,lang=="zh")).Concat(names)
                        .Concat(prefs==null?Enumerable.Empty<string>():prefs.Routines.Where(x=>x.AliasLanguage==lang && !String.IsNullOrEmpty(x.Alias)).Select(x=>x.Alias)).Distinct().ToArray();
                    var grammar=new GrammarBuilder{Culture=r.Culture};
                    grammar.Append(new Choices(phrases));
                    engine.LoadGrammar(new Grammar(grammar));
                }
                engine.InitialSilenceTimeout=TimeSpan.FromSeconds(8);
                engine.EndSilenceTimeout=TimeSpan.FromMilliseconds(320);
                engine.EndSilenceTimeoutAmbiguous=TimeSpan.FromMilliseconds(680);
                return engine;
            } catch {engine.Dispose(); throw;}
        }
        public static bool MatchesPermission(Step permission,Step next,float score) {
            return permission!=null && next!=null && score>=0.86f && permission.Verb!="write" &&
                next.Identity==permission.Identity && next.Verb==permission.Verb &&
                next.Region==permission.Region && next.Bounds==permission.Bounds &&
                next.WasSelected==permission.WasSelected && next.WasChecked==permission.WasChecked && next.Id==permission.Id;
        }
        public static bool StopWord(string text) {
            return new[]{"停止","取消","等一下","wait","stop","cancel"}.Contains(text.Trim().TrimEnd('。','.','！','!','？','?',',','，',' ','、').ToLowerInvariant());
        }
    }
}
