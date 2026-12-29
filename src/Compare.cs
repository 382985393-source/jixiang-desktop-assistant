using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Jixiang
{
    sealed class Revision
    {
        public int Start;
        public string Before,After;
        public string Restore(string value) {return value.Remove(Start,After.Length).Insert(Start,Before);}
        public override string ToString(){return (Before==""?"∅":Before)+"  →  "+(After==""?"∅":After);}
        static string[] Split(string s) {
            return Regex.Matches(s,@"[a-zA-Z0-9]+(?:[.'’-][a-zA-Z0-9]+)*|不要|不准|不能|别|[\ud800-\udbff][\udc00-\udfff]|[\s\S]")
                .Cast<Match>().Select(m=>m.Value).ToArray();
        }
        public static string Important(string s) {
            return String.Join(" · ",Regex.Matches(s,@"(?i)\b(?:do not|not|no|never|don['’]t|without|cancel)\b|不要|不得|不准|不能|不|别|没|[零一二三四五六七八九十百千万]+|[a-z]*\d+(?:[.-]\d+)*|[a-z]+(?:-[a-z0-9]+)*")
                .Cast<Match>().Select(m=>m.Value));
        }
        public static List<Revision> Changes(string before,string after) {
            var list=new List<Revision>();
            if(before==null || after==null || before==after || before.Length>650 || after.Length>650)return list;
            var a=Split(before);var b=Split(after);
            var best=new int[a.Length+1,b.Length+1];
            for(int i=a.Length-1;i>=0;i--)for(int j=b.Length-1;j>=0;j--)
                best[i,j]=a[i]==b[j]?1+best[i+1,j+1]:Math.Max(best[i+1,j],best[i,j+1]);
            int left=0,right=0,offset=0;
            while(left<a.Length || right<b.Length) {
                if(left<a.Length && right<b.Length && a[left]==b[right]){offset+=b[right++].Length;left++;continue;}
                var change=new Revision{Start=offset,Before="",After=""};
                while((left<a.Length || right<b.Length) && (left==a.Length || right==b.Length || a[left]!=b[right])) {
                    if(right==b.Length || (left<a.Length && best[left+1,right]>=best[left,right+1]))change.Before+=a[left++];
                    else {offset+=b[right].Length;change.After+=b[right++];}
                }
                list.Add(change);
            }
            return list;
        }
        public static string SampleResult(string expected,string heard) {
            Func<string,string> norm=s=>Regex.Replace((s??"").ToLowerInvariant(),@"[\s\p{P}]","");
            string a=norm(expected),b=norm(heard);
            if(a.Length>0 && a==b)return Ui.Pick("样句匹配 · 未测麦克风","Sample matched · Mic untested");
            return Ui.Pick("样句不符 · 未测麦克风   ","Sample differs · Mic untested   ")+String.Join(" / ",Changes(a,b).Take(4));
        }
    }
    enum AccessKind { Blocked, Unknown, ReadOnly, Blank }
    static class Eligibility
    {
        internal static string Describe(AccessKind state) {
            switch(state) {
                case AccessKind.Blocked:return Ui.Pick("受保护或已排除。已停止。","Protected or excluded. Stopped.");
                case AccessKind.ReadOnly:return Ui.Pick("此处只读。可在助手中另开「只记文字」。","Read only here. Open Draft only in the assistant.");
                case AccessKind.Blank:return Ui.Pick("空白单行框 · 需单次确认","Blank field · Confirm once");
                default:return Ui.Pick("无法确认目标。已停止，请重新选择。","Cannot verify target. Stopped. Select it again.");
            }
        }
        internal static Notice Stop(AccessKind state){return new Notice(Describe(state));}
    }
}
