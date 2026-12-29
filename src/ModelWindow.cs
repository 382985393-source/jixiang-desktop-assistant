using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Jixiang
{
    sealed partial class ModelWindow
    {
        internal readonly Window View=Shell.Load("Settings.xml");
        internal readonly Profiles Book;
        readonly Vault vault;
        readonly ListBox profiles;
        readonly TextBox name,address;
        readonly PasswordBox password;
        readonly ComboBox mode,model;
        readonly CheckBox remember;
        Profile editing;
        bool updating,closed;
        CancellationTokenSource pending;
        T Get<T>(string id) where T:FrameworkElement {return (T)View.FindName(id);}
        Button Btn(string id) {return Get<Button>(id);}
        ComboBox Box(string id) {return Get<ComboBox>(id);}
        static string Label(Protocol p) {
            switch(p) {
                case Protocol.Ollama:return Ui.T("本机 Ollama · 原生协议");
                case Protocol.Chat:return "Chat Completions";
                case Protocol.Responses:return "Responses";
                case Protocol.Messages:return "Claude Messages";
                case Protocol.Gemini:return "Gemini";
                default:return Ui.Pick("语音转写 · Transcriptions","Audio transcriptions");
            }
        }

        public ModelWindow(Window owner,Profiles original,Vault storage) {
            vault=storage;Book=original.Copy();
            View.Owner=owner;
            View.Height=Math.Min(View.Height,SystemParameters.WorkArea.Height-12);
            profiles=Get<ListBox>("Profiles");name=Get<TextBox>("Name");
            address=Get<TextBox>("Endpoint"); password=Get<PasswordBox>("Key");
            mode=Box("Protocol");model=Box("Model");
            remember=Get<CheckBox>("Remember"); remember.IsChecked=Book.Remember;
            ConnectDiagnostics();
            foreach(Protocol p in Enum.GetValues(typeof(Protocol)))mode.Items.Add(Label(p));
            profiles.SelectionChanged+=(s,e)=>{
                if(updating)return;
                CommitEditor();Select(profiles.SelectedItem as Profile);
            };
            name.LostFocus+=(s,e)=>{if(!updating)CommitEditor();};
            mode.SelectionChanged+=(s,e)=>{
                if(updating||editing==null||mode.SelectedIndex<0)return;
                var p=(Protocol)mode.SelectedIndex;
                var old=editing.Mode;
                editing.Mode=p;password.Clear();
                address.Text=p==Protocol.Ollama?"http://127.0.0.1:11434":
                    p==Protocol.Chat?"http://127.0.0.1:1234":"";
                model.ItemsSource=null;model.Text="";
                if(p==Protocol.Transcription) {
                    if(Book.Planning==editing.Id)Book.Planning=null;
                    if(Book.Vision==editing.Id)Book.Vision=null;
                } else {
                    if(Book.Speech==editing.Id)Book.Speech=null;
                    if(old==Protocol.Transcription && Book.Items.Count==1)Book.Planning=Book.Vision=editing.Id;
                }
                RefreshRoles();Destination();
            };
            address.TextChanged+=(s,e)=>{
                if(updating)return;
                password.Clear();model.ItemsSource=null;Destination();
            };
            password.PasswordChanged+=(s,e)=>{
                if(updating)return;
                string id=model.Text;model.ItemsSource=null;model.Text=id;
                advertised=null;ClearTests();
                Info("");
            };
            model.AddHandler(TextBox.TextChangedEvent,new TextChangedEventHandler((s,e)=>{
                if(!updating && pending==null){Info("");ClearTests();}
            }));
            foreach(var role in new[]{"Planning","Vision","Speech"}) {
                var b=Box(role);
                b.SelectionChanged+=(s,e)=>{
                    if(updating)return;
                    var chosen=b.SelectedItem as Profile;string id=chosen==null?null:chosen.Id;
                    if(b==Box("Planning"))Book.Planning=id;
                    if(b==Box("Vision"))Book.Vision=id;
                    if(b==Box("Speech"))Book.Speech=id;
                    ClearTests();
                };
            }
            Btn("New").Click+=(s,e)=>Add();
            Btn("Forget").Click+=(s,e)=>{
                if(editing==null)return;
                Book.Remove(editing.Id);Reload(Book.Items.FirstOrDefault());
                Info(Ui.Pick("应用后移除此配置。取消可恢复。","Apply to remove this profile. Cancel to restore it."));
            };
            Btn("Fetch").Click+=(s,e)=>Discover(true);
            Btn("Probe").Click+=(s,e)=>Discover(false);
            Btn("Save").Click+=(s,e)=>Save();
            remember.Unchecked+=(s,e)=>Info(Ui.Pick("应用后将清除已保存的设置、流程和密钥。","Apply to clear saved settings, routines and keys."));
            remember.Checked+=(s,e)=>Info(Ui.Pick("应用后仅当前 Windows 账户可读取。","After applying, only this Windows account can read the file."));
            View.Closed+=(s,e)=>{closed=true;if(pending!=null)pending.Cancel();updating=true;password.Clear();};
            if(Book.Items.Count==0)Add();else Reload(Book.Items.First());
            Info(Book.Remember?Ui.Pick("已载入本机加密配置。","Loaded encrypted settings."):
                Ui.Pick("默认只保留到本次退出。","Session only unless you enable encrypted storage."));
        }

        void Add() {
            CommitEditor();
            if(Book.Items.Count>=32){Info(Ui.Pick("最多保存 32 组配置。","Up to 32 profiles."),true);return;}
            int num=1;string title;
            do{title=Ui.Pick("配置 ","Profile ")+(num++);}while(Book.Items.Any(x=>x.Name==title));
            var p=new Profile {Name=title,Id=Guid.NewGuid().ToString("N"),Mode=Protocol.Ollama,Key="",Model="",
                Endpoint="http://127.0.0.1:11434"};
            Book.Items.Add(p);
            if(Book.Items.Count==1)Book.Planning=Book.Vision=p.Id;
            Reload(p);Info("");
            if(View.IsVisible)name.Focus();
        }
        void CommitEditor() {
            if(editing==null || updating)return;
            var title=name.Text.Trim();
            bool changed=editing.Name!=title;
            editing.Name=title;editing.Model=model.Text.Trim();
            editing.Key=password.Password;editing.Endpoint=address.Text.Trim();
            if(changed){updating=true;profiles.Items.Refresh();updating=false;RefreshRoles();}
        }
        void Reload(Profile p) {
            updating=true;profiles.ItemsSource=null;profiles.ItemsSource=Book.Items;
            profiles.SelectedItem=p;
            if(p!=null)profiles.ScrollIntoView(p);
            updating=false;Select(p);
        }
        void Select(Profile p) {
            updating=true;editing=p;
            Get<StackPanel>("Editor").IsEnabled=p!=null;Btn("Forget").IsEnabled=p!=null;
            mode.SelectedIndex=p==null?-1:(int)p.Mode;
            name.Text=p==null?"":p.Name;address.Text=p==null?"":p.Endpoint;
            password.Password=p==null?"":p.Key;
            model.ItemsSource=null;model.Text=p==null?"":p.Model;
            updating=false;RefreshRoles();Destination();
        }
        void RefreshRoles() {
            updating=true;
            foreach(string role in new[]{"Planning","Vision","Speech"}) {
                bool speech=role=="Speech";var box=Box(role);
                var chosen=Book.Find(speech?Book.Speech:role=="Vision"?Book.Vision:Book.Planning);
                box.Items.Clear();
                box.Items.Add(speech?Ui.Pick("Windows 本机识别","Windows speech"):Ui.Pick("未分配","Unassigned"));
                foreach(var item in Book.Items.Where(i=>(i.Mode==Protocol.Transcription)==speech))box.Items.Add(item);
                if(chosen!=null && box.Items.Contains(chosen))box.SelectedItem=chosen;
                else box.SelectedIndex=0;
            }
            updating=false;
        }
        void Destination() {
            var note=Get<TextBlock>("EndpointNote");string value="";
            if(editing!=null)try {
                value=new Service(address.Text.Trim(),"","",editing.Mode,true).Catalog.AbsoluteUri;
            } catch(Notice) {}
            note.Text=value==""?Ui.Pick("请填写有效地址。","Enter a valid URL."):Ui.Pick("模型列表  ","Catalog  ")+value;
            note.ToolTip=note.Text;
            Btn("Probe").IsEnabled=Btn("Fetch").IsEnabled=value!="";
            advertised=null;ClearTests();
            Info("");
        }
        void Info(string message,bool error=false) {
            var note=Get<TextBlock>("Warning");
            note.Text=message;note.Foreground=error?Brushes.Firebrick:Brushes.Teal;note.ToolTip=message;
        }
        async void Discover(bool choose) {
            if(pending!=null || editing==null)return;
            CommitEditor();
            var enabled=Get<StackPanel>("Fields");
            bool openList=false;
            var cts=pending=new CancellationTokenSource();
            cts.CancelAfter(18000);
            try {
                var dest=new Service(editing.Endpoint,"",editing.Key,editing.Mode,true);
                enabled.IsEnabled=remember.IsEnabled=Btn("Save").IsEnabled=false;
                Info(Ui.Pick("正在请求模型列表…","Reading the model catalog…"));
                var claims=new Dictionary<string,string>(StringComparer.Ordinal);
                var list=await Transport.Models(dest,cts.Token,claims);
                if(closed)return;
                cts.Token.ThrowIfCancellationRequested();
                string selected=model.Text;
                model.ItemsSource=list;model.Text=selected;advertised=claims;RefreshTests();
                bool match=list.Contains(selected);
                string status=Ui.English?"Catalog reachable · "+list.Length+" IDs. ":"模型列表可访问 · "+list.Length+" 项。";
                if(selected.Length>0)status+=match?Ui.Pick("已找到所选模型。","Selected ID found. "):Ui.Pick("返回列表内未找到所选模型。","Selected ID not listed. ");
                Info(status+Ui.Pick("未测试生成。","Generation untested."));
                openList=choose && list.Length>0;
            } catch(Exception e) {
                if(!closed)Info(e is Notice?e.Message:e is OperationCanceledException?Ui.T("等待超时，未自动重试。"):
                    Ui.Pick("无法获取列表，可手填模型名。","Unable to fetch the catalog. Enter the model ID manually."),true);
            } finally {
                pending=null;cts.Dispose();
                if(!closed) {
                    enabled.IsEnabled=remember.IsEnabled=Btn("Save").IsEnabled=true;
                    if(openList){model.Focus();model.IsDropDownOpen=true;}
                }
            }
        }
        void Save() {
            if(pending!=null)return;
            try {
                CommitEditor();
                foreach(var p in Book.Items) {
                    try {p.Resolve();}
                    catch(Notice) {Reload(p);throw;}
                }
                Book.Remember=remember.IsChecked==true;
                vault.Apply(Book);View.DialogResult=true;
            } catch(Exception e){Info(e is Notice?e.Message:Ui.T("请检查模型设置。"),true);}
        }
    }
}
