using System;
using System.IO;
using System.Linq;
using System.Speech.Recognition;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Jixiang
{
    sealed partial class Shell
    {
        void Configure() {
            var w=Load("Settings.xml");w.Owner=View;
            var mode=(ComboBox)w.FindName("Protocol");
            var address=(TextBox)w.FindName("Endpoint");
            var key=(PasswordBox)w.FindName("Key");
            var model=(TextBox)w.FindName("Model");
            var warning=(TextBlock)w.FindName("Warning");
            const string localAddress="http://127.0.0.1:11434/api/chat";
            const string compatible="http://127.0.0.1:1234/v1/chat/completions";
            mode.SelectedIndex=service==null || service.Native?0:1;
            address.Text=service==null?localAddress:service.Address.AbsoluteUri;
            if(service!=null) {model.Text=service.Model;key.Password=service.Key;}
            address.TextChanged+=(s,e)=>key.Clear();
            mode.SelectionChanged+=(s,e)=>{
                address.Text=mode.SelectedIndex==0?localAddress:compatible;
                key.Clear();model.Clear();
            };
            ((Button)w.FindName("Save")).Click+=(s,e)=>{
                try {
                    var next=new Service(address.Text.Trim(),model.Text.Trim(),key.Password,mode.SelectedIndex==0);
                    if(next.Native && next.Address.Host!="127.0.0.1" && next.Address.Host!="[::1]")
                        throw new Notice("原生协议只允许本机地址。");
                    service=next;w.DialogResult=true;
                }catch(Exception ex) {warning.Text=ex is Notice?ex.Message:"请检查模型设置。";}
            };
            ((Button)w.FindName("Forget")).Click+=(s,e)=>{service=null;w.DialogResult=true;};
            if(w.ShowDialog()==true) {
                ResetPlan();
                Status(service==null?"已清除模型设置。":"已应用本次设置，尚未连接。");
            }
            key.Clear();
        }
        bool Confirm(Service config,Frame f,string request) {
            var w=new Window{Owner=View,Title="核对本次发送",Width=552,Height=Math.Min(624,SystemParameters.WorkArea.Height-24),
                FontFamily=View.FontFamily,FontSize=14,WindowStartupLocation=WindowStartupLocation.CenterOwner,
                MinWidth=400,MinHeight=340,ShowInTaskbar=false};
            var body=new DockPanel{Margin=new Thickness(22)};
            w.Content=body;
            var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
            var no=new Button{Content="取消",IsCancel=true,IsDefault=true,Padding=new Thickness(18,7,18,7)};
            var yes=new Button{Content="仅发送这一次",Padding=new Thickness(17,7,17,7),Margin=new Thickness(10,0,0,0)};
            buttons.Children.Add(no);buttons.Children.Add(yes);
            yes.Click+=(s,e)=>w.DialogResult=true;
            DockPanel.SetDock(buttons,Dock.Bottom);body.Children.Add(buttons);
            var header=new StackPanel();
            header.Children.Add(Note("接收地址和模型","#133C41",17));
            header.Children.Add(Note(config.Address.AbsoluteUri+"\n"+config.Model,"#086F63"));
            header.Children.Add(Note((f.Picture==null?"不含截图":"包含下方整张截图及控件位置")+" · "+f.Items.Count+" 个控件 · "+
                (config.Key.Length==0?"未填密钥":"附带所填密钥")+"\n核对隐私后再发送。服务可能保存内容或收费。","#994223",13));
            DockPanel.SetDock(header,Dock.Top);body.Children.Add(header);
            var content=new StackPanel();
            if(f.Picture!=null) {
                using(var stream=new MemoryStream(f.Picture)) {
                    var image=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                    content.Children.Add(new Image{Source=image,MaxHeight=350});
                }
            }
            content.Children.Add(Note("任务","#163A40",15));
            content.Children.Add(Note(request,"#36565B"));
            content.Children.Add(Note("控件名称、类型与状态","#163A40",15));
            foreach(var i in f.Items) content.Children.Add(Note(i.Id+"   "+i.Caption+"   "+i.Label,"#455F64",13));
            body.Children.Add(new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            return w.ShowDialog()==true;
        }
        async void Ask() {
            if (service==null) {Configure();return;}
            string request=Input.Text.Trim();
            if(request.Length==0) {Status("请先输入任务或问题。",true);return;}
            if (target.Practice) current=PracticeFrame();
            if (current.Picture==null && current.Items.Count==0) {Status("请先读取窗口或截图。",true);return;}
            var f=current;
            var config=service;
            if (!Confirm(config,f,request)) {Status("已取消，未发送。");return;}
            ResetPlan();var token=Begin();
            Status("正在等待模型，按 Esc 取消…");
            try {
                var result=await Planner.Query(config,f,request,token);
                token.ThrowIfCancellationRequested();
                if (result.Answer!=null) {
                    Text("PlanTitle").Text="模型回答";
                    Steps.Children.Add(Note(result.Answer,"#294A4F"));
                    Visible(Find<StackPanel>("Empty"),false);Status("已收到回答。没有执行操作。");
                } else Present(result.Steps);
            } catch(OperationCanceledException) {} catch(Exception ex) {Error(ex);}
            finally {Discard();Finish();}
        }
        readonly DispatcherTimer timer=new DispatcherTimer();
        int session;
        void EndSpeech() {
            ++session;preparing=false;timer.Stop();timer.Tick-=TimedOut;
            var old=speech;speech=null;
            if(old!=null) {
                try {old.RecognizeAsyncCancel();} catch (InvalidOperationException) {}
                try {old.Dispose();} catch (Exception) {}
            }
            State();
        }
        void TimedOut(object s,EventArgs e) {if(busy) Cancel("收音已结束，请核对实际结果。");else { EndSpeech();Status("收音已结束。"); }}
        void OnUI(int id,Action action) {
            View.Dispatcher.BeginInvoke(new Action(()=>{if(!closed && session==id && speech!=null) action();}));
        }
        void Arm() {
            var item=List.SelectedItem as Item;
            if (target.Practice || busy || speech!=null || preparing || item==null ||
                item.Kind=="write" || current.Picture!=null) return;
            try {
                var selected=List.SelectedItems.Cast<Item>().ToList();
                var steps=selected.Count==1 ? Commands.Parse(current,Input.Text) :
                    selected.Select(i=>new Step(i,DefaultVerb(i))).ToList();
                if(steps.Count!=selected.Count || steps.Any(s=>!selected.Any(i=>i.Identity==s.Identity)))
                    throw new Notice("请选择控件并保留所选项的指令。");
                Commands.CheckPlan(steps);
                string prompt=target.Display+"\n\n"+String.Join("\n",steps.Select(s=>s.Title))+
                    "\n\n接下来 30 秒内，每说一项立即执行一次，每项限一次。请核对实际后果，旁人说话也可能触发。按 Esc 停止。";
                if(MessageBox.Show(View,prompt,"核对此次语音授权",MessageBoxButton.OKCancel,
                    MessageBoxImage.Question,MessageBoxResult.Cancel)==MessageBoxResult.OK)
                    Listen(false,new VoicePass(target,current,steps));
            } catch(Exception ex) {Error(ex);}
        }
        async void Listen(bool dictate,VoicePass permit=null) {
            if(speech!=null || preparing) {EndSpeech();Status("已停止收音。");return;}
            if(busy || !View.IsActive) return;
            ResetPlan();
            if(target.Practice) current=PracticeFrame();
            if(!dictate && current.Items.Count==0) {Status("没有可用控件，可改用自由听写。");return;}
            bool live=permit!=null || (target.Practice && !dictate && Live.IsChecked==true);
            int id=++session;
            var frame=current;
            preparing=true;State();Status("正在准备本机语音识别…");
            try {
                var engine=await Task.Run(()=>Voice.Create(frame,dictate));
                if (closed || session!=id || !View.IsActive) {
                    engine.Dispose();if(id==session) EndSpeech();return;
                }
                speech=engine;preparing=false;
                engine.SpeechHypothesized+=(s,e)=>OnUI(id,()=>Status("正在听  ·  "+e.Result.Text));
                engine.SpeechRecognitionRejected+=(s,e)=>OnUI(id,()=>Status("没有听清，请再说一次。"));
                engine.SpeechRecognized+=(s,e)=>{
                    string text=e.Result.Text;float score=e.Result.Confidence;
                    OnUI(id,()=>Accepted(text,score,dictate,live,permit));
                };
                engine.RecognizeCompleted+=(s,e)=>OnUI(id,()=>{EndSpeech();Status("收音结束，未执行操作。");});
                engine.SetInputToDefaultAudioDevice();
                timer.Interval=TimeSpan.FromSeconds(live?30:15);
                timer.Tick+=TimedOut;timer.Start();
                engine.RecognizeAsync(live?RecognizeMode.Multiple:RecognizeMode.Single);
                State();
                Status(permit!=null?"正在收音 · 已授权 "+permit.Count+" 项，每项限一次，最长 30 秒。":live?"正在收音 · 练习勾选会立即生效，30 秒后停止。":"正在收音 · 说完自动停止，最长 15 秒。");
            } catch(Exception ex) {
                if(session!=id)return;
                EndSpeech();
                Status(ex is Notice?ex.Message:"语音不可用，请检查麦克风权限和 Windows 语音包。",true);
            }
        }
        async void DispatchVoice(VoicePass permit,string phrase,float score) {
            Step step;
            try {step=permit.Use(target,phrase,score);}
            catch(Exception e) {Error(e);return;}
            var token=Begin();
            int id=session;
            try {
                Input.Text=phrase;
                var left=permit.Until-DateTime.UtcNow;
                if(left.TotalMilliseconds<=0) throw new Notice("本次授权已过期。");
                running.CancelAfter(left);
                Status("正在执行 · "+step.Title);
                await Limited(()=>{Desktop.Execute(permit.Window,step,token);return true;},running);
                var frame=await After(permit.Window,step,running,token);
                token.ThrowIfCancellationRequested();
                if(session!=id)return;
                SetFrame(frame);
                plan=new System.Collections.Generic.List<Step>{step};index=1;DrawSteps();
                if(permit.Count==0) {EndSpeech();Status("本次语音授权已用完，麦克风已关闭。");}
                else if(!permit.StillMatches(frame)) {EndSpeech();Status("剩余控件已变化，本次语音授权已结束。");}
                else Status("已发出 · "+step.Title+"，剩余 "+permit.Count+" 项。");
            } catch(OperationCanceledException) {
                if(id==session) Cancel("授权已到期，请核对窗口。");
            } catch(Exception ex) {
                EndSpeech();ResetPlan();SetFrame(new Frame());Error(ex);
            } finally {Finish();}
        }
        internal void Accepted(string phrase,float confidence,bool dictate,bool live,VoicePass permit=null) {
            if(Voice.StopWord(phrase)) {Cancel("已停止收音。");return;}
            if(permit!=null) {
                if(!busy) DispatchVoice(permit,phrase,confidence);
                else Status("正在执行上一步，请稍后再说。");
                return;
            }
            if(!live) EndSpeech();
            Input.Text=phrase;
            if(dictate || confidence<0.62f) {Status("已转成文字，请核对后预览。");return;}
            try {
                var result=Commands.Parse(current,phrase);
                if(live && target.Practice && confidence>=0.80f && result.Count==1 &&
                   (result[0].Verb=="check"||result[0].Verb=="uncheck")) {
                    PracticeStep(result[0]);
                    plan=result;index=1;DrawSteps();Status("已"+result[0].Title+"，可以继续说。");
                } else {
                    if(live) EndSpeech();
                    Present(result);
                }
            } catch(Exception ex) {Error(ex);}
        }
    }
}
