using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Jixiang
{
    // Only messages written by us are safe for the status bar.
    class Notice : Exception { public Notice(string message) : base(message) {} }

    sealed class Ambiguous : Notice {
        public readonly Item[] Choices;
        public readonly string Verb;
        public Ambiguous(Item[] choices,string verb=null):base(Ui.T("有多个匹配项，请指定编号。")) {Choices=choices;Verb=verb;}
    }

    sealed class Item : System.ComponentModel.INotifyPropertyChanged
    {
        public int Id;
        public string Key, Label, Kind;
        internal string Region;
        bool highlighted;
        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        public bool Highlighted {
            get{return highlighted;}
            internal set{
                if(highlighted==value)return;
                highlighted=value;
                var notify=PropertyChanged;
                if(notify!=null)notify(this,new System.ComponentModel.PropertyChangedEventArgs("Highlighted"));
            }
        }
        public string Location {get{return "#"+Id+"  "+Label+" · "+Caption+(String.IsNullOrEmpty(Region)?"":" · "+Region);}}
        public bool? Checked, Selected;
        public string Role {get{return Kind=="expand" || Kind=="collapse"?"branch":Kind;}}
        public System.Windows.Rect Bounds;
        public System.Windows.Automation.AutomationElement Element;
        public string Actions {
            get { return Kind == "check" ? "check|uncheck" : Kind == "scroll" ? "up|down" : Kind; }
        }
        public string Caption {
            get { return Kind=="check" ? (Checked==true?Ui.T("已勾选"):Ui.T("未勾选")) :
                         Kind=="write"?Ui.T("输入框"):Kind=="select"?(Selected==true?Ui.Pick("已选中","Selected"):Ui.T("选项")):Kind=="scroll"?Ui.T("滚动区"):
                         Kind=="expand"?Ui.T("可展开"):Kind=="collapse"?Ui.T("可收起"):Ui.T("按钮"); }
        }
        public string Identity { get { return Role+"\n"+Key+"\n"+Label; } }
        public string Number { get {return Id.ToString("00",CultureInfo.InvariantCulture);} }
        public string Name { get { return String.IsNullOrEmpty(Region)?Label:Label+" · "+Region; } }
        public string Type { get { return Caption; } }
    }

    sealed class Frame
    {
        public readonly List<Item> Items = new List<Item>();
        public bool Partial;
        public byte[] Picture;
        public int Width, Height;
        public System.Windows.Rect Area;
        public void Add(Item i) { i.Id=Items.Count+1; Items.Add(i); }
        public Item ById(int id) {
            if (id < 1 || id > Items.Count) throw new Notice(Ui.T("编号已失效，请重新读取窗口。"));
            return Items[id-1];
        }
        public Item Resolve(Step step,bool observing=false) {
            var same=Items.Where(i=>i.Identity==step.Identity).ToList();
            if (Partial || same.Count!=1 || !step.SameTarget(same[0]) || same[0].Selected!=step.WasSelected || same[0].Checked!=step.WasChecked)
                throw new Notice(Ui.T("目标或勾选状态已变化。请检查窗口后重新预览。"));
            Rules.Allow(same[0],step.Verb,step.Value,observing);
            return same[0];
        }
    }

    sealed class Step
    {
        public readonly string Verb, Value, Identity, Label;
        public readonly bool? WasChecked, WasSelected;
        public readonly string Role;
        public readonly int Id;
        internal readonly System.Windows.Rect Bounds;
        internal readonly string Region;
        internal bool SameTarget(Item i,bool readback=false) {
            if(i==null || i.Id!=Id || i.Identity!=Identity || i.Region!=Region)return false;
            if(i.Bounds==Bounds)return true;
            // A selected tab can grow a border. An expanded group can change height.
            if(!readback || Bounds.IsEmpty || i.Bounds.IsEmpty || !Bounds.IntersectsWith(i.Bounds))return false;
            if(Role=="branch")return i.Bounds.TopLeft==Bounds.TopLeft && i.Bounds.Width==Bounds.Width;
            return Role=="select" && Math.Abs(i.Bounds.Left-Bounds.Left)<=8 && Math.Abs(i.Bounds.Top-Bounds.Top)<=8 &&
                Math.Abs(i.Bounds.Right-Bounds.Right)<=8 && Math.Abs(i.Bounds.Bottom-Bounds.Bottom)<=8;
        }
        public Step(Item item,string verb,string value="",bool observing=false) {
            Rules.Allow(item,verb,value,observing);
            Verb=verb; Value=value; Identity=item.Identity; Label=item.Label;
            WasChecked=item.Checked; WasSelected=item.Selected; Role=item.Role; Id=item.Id;
            Bounds=item.Bounds;Region=item.Region;
        }
        public string Title { get {
            string op=Ui.T(Rules.Chinese(Verb));
            return op+"  "+Label+"  ·  #"+Id;
        } }
        public string Detail { get { return Verb=="write"?(Ui.English?"Replace with “"+Value+"”":"替换为「"+Value+"」"):""; } }
    }

    static class Rules
    {
        static readonly Regex Dangerous = new Regex(
            "密码|口令|密钥|验证码|验证代码|动态码|信用卡|银行卡|安全码|助记词|私钥|支付|付款|购买|下单|结算|转[帐账]|汇款|提现|扣款|删除|清空|移除|永久|卸载|发送|发出|提交|发布|共享|分享|授权|同意|允许|签署|签名|登录|登出|注销|退出|关机|重启|格式化|执行命令|运行脚本|安装|确认交易|关闭|覆盖|批准|拨打|上传|订阅|注册|粘贴并转到|地址和搜索栏|地址栏|命令行|终端|控制台|开发者工具|"+
            @"pass(word|code)|pwd|secret|token|api\s*key|credit\s*card|one.time|sign\s*(in|up|out)|log\s*(in|out|off)|checkout|purchase|delete|remove|erase|uninstall|submit|publish|restart|shutdown|shut\s*down|consent|authorize|upload|address\s*(bar|and)|omnibox|terminal|powershell|command\s*(line|prompt)|developer\s*tools|\b(pin|otp|cvv|cvc|pay\w*|buy|sell|transfer|wire|send\w*|post|share|install|confirm|sign|accept|allow|approve|close|exit|quit|reset|trash|discard|run)\b",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex BadText = new Regex(@"[\p{Cc}\p{Cf}\p{Cs}\p{Zl}\p{Zp}]");
        public static bool Protected(string s) {
            if (String.IsNullOrWhiteSpace(s) || s.Length>120 || BadText.IsMatch(s)) return true;
            string n=s.Normalize(NormalizationForm.FormKC).Replace("&","").ToLowerInvariant();
            string joined=Regex.Replace(n,@"[\s_\-·•.]+","");
            return Dangerous.IsMatch(n) || Dangerous.IsMatch(joined) ||
                Regex.IsMatch(joined,@"\d{12,}|https?:|file:|@|^javascript:");
        }
        public static void Allow(Item item,string op,string text,bool observing=false) {
            if (Protected(item.Label)) throw new Notice(Ui.T("此控件可能涉及敏感操作，请手动处理。"));
            if(observing && text=="" && item.Role=="branch" && (op=="expand" || op=="collapse"))return;
            if (!item.Actions.Split('|').Contains(op) || String.IsNullOrEmpty(op))
                throw new Notice(Ui.T("控件不支持这项操作。"));
            if (op=="write") {
                if (String.IsNullOrWhiteSpace(text) || text.Length>320 || BadText.IsMatch(text) ||
                    Regex.IsMatch(text,@"(?i)^\s*(javascript:|data:|file:|ms-[a-z]+:)|密码|验证码|私钥|password|otp\b|api[_ -]?key|\d{12,}"))
                    throw new Notice(Ui.T("请使用 1 至 320 个普通字符，敏感内容请手动输入。"));
            } else if (text!="") throw new Notice(Ui.T("操作包含多余参数，已拦截。"));
            if(observing)return;
            if ((op=="select" && item.Selected==true) || (op=="check" && item.Checked==true) || (op=="uncheck" && item.Checked==false))
                throw new Notice(Ui.T("目标已是指定状态，无需切换。"));
        }
        public static string Chinese(string op) {
            switch (op) {
                case "click":return "点击";
                case "check":return "勾选";
                case "uncheck":return "取消勾选";
                case "select":return "选择";
                case "write":return "填写";
                case "up":return "向上滚动";
                case "down":return "向下滚动";
                case "expand":return "展开";
                case "collapse":return "收起";
                default:throw new Notice(Ui.T("不支持此动作。"));
            }
        }
    }

    static class Commands
    {
        static readonly Regex Action = new Regex(
            @"^(?:请|帮我|请帮我)?\s*(取消勾选|取消选中|去掉勾选|勾选|勾上|选中|点一下|点击|按下|点开|点|选择|展开|收起|向上滚动|向下滚动|往上滚|往下滚|上翻|下翻|上滚|下滚|click\b|uncheck\b|check\b|select\b|expand\b|collapse\b|scroll up\b|scroll down\b)\s*(.*)$",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex Input = new Regex(
            @"^(?:请|帮我|请帮我)?\s*(?:(?:在|向|给)\s*(.+?)\s*(?:里面|中|里)?\s*(?:输入|填写|写入)|(?:输入|写入|填写))\s*(.+)$");
        static string Norm(string s) {
            return Regex.Replace(s.Normalize(NormalizationForm.FormKC),@"[\s&]","").ToLowerInvariant();
        }
        static int Number(string s) {
            int n;
            if (Int32.TryParse(s,out n)) return n;
            const string nums="零一二三四五六七八九";
            if (s=="十") return 10;
            if(!Regex.IsMatch(s,@"\A(?:[一二三四五六七八九]?十[一二三四五六七八九]?|[一二三四五六七八九])\z"))return -1;
            if (s.Length==1) return nums.IndexOf(s);
            if (s.Length==2 && s[0]=='十') return 10+nums.IndexOf(s[1]);
            if (s.Length==2 && s[1]=='十') return 10*nums.IndexOf(s[0]);
            if (s.Length==3 && s[1]=='十') return 10*nums.IndexOf(s[0])+nums.IndexOf(s[2]);
            return -1;
        }
        static readonly string[] Cardinal={"one","two","three","four","five","six","seven","eight","nine","ten"};
        static readonly string[] Ordinal={"first","second","third","fourth","fifth","sixth","seventh","eighth","ninth","tenth"};
        internal static string SpokenNumber(int id,bool ordinal) {return (ordinal?Ordinal:Cardinal)[id-1];}
        static Item Find(Frame f,string target,string op,bool observing=false) {
            string key=Norm(target.Trim(' ','“','”','「','」','"'));
            var m=Regex.Match(key,@"^(?:第|编号|#)?([0-9一二三四五六七八九十]{1,3})(?:号|个)?$");
            if (m.Success) {
                int id=Number(m.Groups[1].Value);
                if(!key.StartsWith("#") && f.Items.Any(i=>i.Id!=id && Norm(i.Label)==key))
                    throw new Notice(Ui.English?"A name looks like a number. Use # and its position.":"名称与编号冲突，请用 # 加编号。");
                return f.ById(id);
            }
            if(Regex.IsMatch(target,@"^[A-Za-z ]+$")) {
                string phrase=Regex.Replace(target.Trim().ToLowerInvariant(),@"\s+"," ");
                int j=Array.IndexOf(Cardinal,phrase);
                if(j<0)j=Array.IndexOf(Ordinal,Regex.Replace(Regex.Replace(phrase,@"^the ",""),@" (button|item|checkbox)$",""));
                if(j>=0) {
                    if(f.Items.Any(i=>i.Id!=j+1 && Norm(i.Label)==key))
                        throw new Notice(Ui.English?"Name and number conflict. Use # and a number.":"名称与编号冲突，请用 # 加编号。");
                    if(phrase.EndsWith(" button") || phrase.EndsWith(" checkbox")) {
                        string kind=phrase.EndsWith(" button")?"click":"check";
                        var match=f.Items.Where(i=>i.Kind==kind).Skip(j).FirstOrDefault();
                        if(match==null)throw new Notice(Ui.English?"No control at that position.":"没有匹配的控件。");
                        return match;
                    }
                    return f.ById(j+1);
                }
            }
            var opts=f.Items.Where(i=>(i.Actions.Split('|').Contains(op) || (observing && i.Role=="branch" && (op=="expand" || op=="collapse"))) && (key=="" || Norm(i.Label)==key)).ToArray();
            if (opts.Length>1) throw new Ambiguous(opts,op);
            if (opts.Length!=1) throw new Notice(Ui.T("没有匹配控件，请核对名称、编号和动作。"));
            return opts[0];
        }
        static Step ParseOne(Frame f,string line,bool observing) {
            line=line.Trim().TrimEnd('。','！').Trim();
            var m=Input.Match(line);
            if (m.Success) return new Step(Find(f,m.Groups[1].Value,"write"),"write",m.Groups[2].Value.Trim());
            m=Regex.Match(line,@"^(?:type|write)\s+into\s+(#\d+)\s+(.+)$",RegexOptions.IgnoreCase);
            if(m.Success)return new Step(Find(f,m.Groups[1].Value,"write"),"write",m.Groups[2].Value.Trim());
            if(Regex.IsMatch(line,@"^(?:type|write)\s+into\b",RegexOptions.IgnoreCase))
                throw new Notice(Ui.English?"Add text after the field number.":"请在编号后填写内容。");
            m=Regex.Match(line,@"^(?:type|write)\s+(.+?)(?:\s+into\s+(.+))?$",RegexOptions.IgnoreCase);
            if (m.Success) return new Step(Find(f,m.Groups[2].Value,"write"),"write",m.Groups[1].Value);
            m=Action.Match(line);
            if (!m.Success) throw new Notice(Ui.T("请用“点击 名称”“勾选 编号”或“输入 内容”。复杂任务可用模型。"));
            string op;
            switch (m.Groups[1].Value.ToLowerInvariant()) {
                case "check":case "勾选":case "选中":case "勾上":op="check";break;
                case "uncheck":case "取消勾选":case "去掉勾选":case "取消选中":op="uncheck";break;
                case "选择":case "select":op="select";break;
                case "展开":case "expand":op="expand";break;
                case "收起":case "collapse":op="collapse";break;
                case "上滚":case "向上滚动":case "上翻":case "往上滚":case "scroll up":op="up";break;
                case "下滚":case "向下滚动":case "下翻":case "往下滚":case "scroll down":op="down";break;
                default:op="click";break;
            }
            string arg=m.Groups[2].Value;
            if (arg=="" && op!="up" && op!="down") throw new Notice(Ui.T("请指定名称或编号。"));
            return new Step(Find(f,arg,op,observing),op,"",observing);
        }
        public static List<Step> Parse(Frame f,string text,bool observing=false) {
            if (String.IsNullOrWhiteSpace(text)||text.Length>650) throw new Notice(Ui.T("指令长度为 1 至 650 个字符。"));
            string[] lines=Regex.Split(text,@"\s*(?:[；;\r\n]+|[，,]?\s*然后(?:再)?|[，,]再|\s+then\s+)\s*", RegexOptions.IgnoreCase);
            if (lines.Length>6) throw new Notice(Ui.T("一次最多执行 6 步。"));
            var result=lines.Select(line=>ParseOne(f,line,observing)).ToList();
            CheckPlan(result);
            return result;
        }
        public static void CheckPlan(List<Step> steps) {
            if(steps.Count<1 || steps.Count>6) throw new Notice(Ui.T("需要 1 至 6 步操作。"));
            if(steps.Select(s=>s.Identity).Distinct().Count()!=steps.Count)
                throw new Notice(Ui.T("同一控件请分次操作，避免重复执行。"));
        }
    }
}
