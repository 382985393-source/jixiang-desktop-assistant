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
            var win=new ModelWindow(View,profiles,vault);
            if(win.View.ShowDialog()!=true)return;
            profiles=win.Book;ResetPlan();
            Status(profiles.Remember?Ui.Pick("配置已加密保存。","Settings saved with Windows encryption."):
                Ui.Pick("已应用，仅本次运行有效。","Applied for this session."));
        }
        internal Window ReviewRequest(Service config,Frame f,string request) {
            var w=new Window{Owner=View,Title=Ui.T("核对本次发送"),Width=552,Height=Math.Min(624,SystemParameters.WorkArea.Height-24),
                FontFamily=View.FontFamily,FontSize=14,WindowStartupLocation=WindowStartupLocation.CenterOwner,
                MinWidth=400,MinHeight=340,ShowInTaskbar=false};
            var body=new DockPanel{Margin=new Thickness(22)};
            w.Content=body;
            var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
            var no=new Button{Content=Ui.T("取消"),IsCancel=true,IsDefault=true,Padding=new Thickness(18,7,18,7)};
            var yes=new Button{Content=Ui.T("仅发送这一次"),Padding=new Thickness(17,7,17,7),Margin=new Thickness(10,0,0,0)};
            buttons.Children.Add(no);buttons.Children.Add(yes);
            yes.Click+=(s,e)=>w.DialogResult=true;
            DockPanel.SetDock(buttons,Dock.Bottom);body.Children.Add(buttons);
            var header=new StackPanel();
            header.Children.Add(Note(Ui.T("接收地址和模型"),"#133C41",17));
            header.Children.Add(Note(config.Address.AbsoluteUri+"\n"+config.Model,"#086F63"));
            header.Children.Add(Note((f.Picture==null?Ui.T("不含截图"):Ui.T("包含下方整张截图及控件位置"))+" · "+f.Items.Count+Ui.T(" 个控件 · ")+
                (config.Key.Length==0?Ui.T("未填密钥"):Ui.T("附带所填密钥"))+Ui.T("\n核对隐私后再发送。服务可能保存内容或收费。"),"#994223",13));
            DockPanel.SetDock(header,Dock.Top);body.Children.Add(header);
            var content=new StackPanel();
            if(f.Picture!=null) {
                using(var stream=new MemoryStream(f.Picture)) {
                    var image=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                    content.Children.Add(new Image{Source=image,MaxHeight=350});
                }
            }
            content.Children.Add(Note(Ui.T("任务"),"#163A40",15));
            content.Children.Add(Note(request,"#36565B"));
            content.Children.Add(Note(Ui.T("控件名称、类型与状态"),"#163A40",15));
            foreach(var i in f.Items) content.Children.Add(Note(i.Id+"   "+i.Caption+"   "+i.Label,"#455F64",13));
            body.Children.Add(new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            return w;
        }
        async void Ask() {
            if(guiding || busy || preparing || speech!=null)return;
            var config=profiles.Router(current.Picture!=null);
            if(config==null) {
                Configure();
                if(profiles.Router(current.Picture!=null)==null)Status(current.Picture==null?
                    Ui.Pick("请分配操作规划模型。","Assign a planning model."):
                    Ui.Pick("请分配视觉模型，或清除截图。","Assign a vision model or clear the image."),true);
                return;
            }
            string request=Input.Text.Trim();
            if(request.Length==0) {Status(Ui.T("请先输入任务或问题。"),true);return;}
            if (target.Practice) current=PracticeFrame();
            if (current.Picture==null && current.Items.Count==0) {Status(Ui.T("请先读取窗口或截图。"),true);return;}
            var f=current;
            var book=profiles;var lang=profiles.Options.Recognition;bool image=f.Picture!=null;
            if (ReviewRequest(config,f,request).ShowDialog()!=true) {Status(Ui.T("已取消，未发送。"));return;}
            if(book!=profiles || f!=current || image!=(f.Picture!=null) || request!=Input.Text.Trim() ||
                lang!=profiles.Options.Recognition || !config.Same(profiles.Router(image))) {
                Status(Ui.Pick("配置或任务已改变，请重新核对。","Task or settings changed. Review again."));return;
            }
            ResetPlan();var token=Begin();
            Status(Ui.T("正在等待模型，按 Esc 取消…"));
            try {
                var result=await Planner.Query(config,f,request,token);
                token.ThrowIfCancellationRequested();
                if (result.Answer!=null) {
                    Text("PlanTitle").Text=Ui.T("模型回答");
                    Steps.Children.Add(Note(result.Answer,"#294A4F"));
                    Visible(Find<StackPanel>("Empty"),false);Status(Ui.T("已收到回答。没有执行操作。"));
                } else Present(result.Steps);
            } catch(OperationCanceledException) {} catch(Exception ex) {Error(ex);}
            finally {if(!guiding || closed)Discard();Finish();}
        }
        readonly DispatcherTimer timer=new DispatcherTimer();
        int session;
        VoicePass activePass;
        void EndSpeech() {
            if(activePass!=null){activePass.Revoke();activePass=null;}
            ++session;holding=false;heldFinal=null;preparing=false;timer.Stop();timer.Tick-=TimedOut;
            var old=speech;speech=null;
            if(old!=null) {
                try {old.RecognizeAsyncCancel();} catch (InvalidOperationException) {}
                try {old.Dispose();} catch (Exception) {}
            }
            State();
        }
        void TimedOut(object s,EventArgs e) {if(busy) Cancel(Ui.T("收音已结束，请核对实际结果。"));else { EndSpeech();Status(Ui.T("收音已结束。")); }}
        void OnUI(int id,Action action) {
            View.Dispatcher.BeginInvoke(new Action(()=>{if(!closed && session==id && speech!=null) action();}));
        }
        internal Window ReviewVoice(string prompt,string title=null,string approve=null) {
            var w=new Window{Owner=View,Title=title??Ui.T("核对此次语音授权"),FontFamily=View.FontFamily,
                FontSize=14,Width=480,Height=Math.Min(406,SystemParameters.WorkArea.Height-15),MinHeight=250,
                MinWidth=385,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
            var panel=new DockPanel{Margin=new Thickness(20)};
            var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
            var no=new Button{Content=Ui.T("取消"),IsCancel=true,IsDefault=true,Padding=new Thickness(16,8,16,8)};
            var yes=new Button{Content=approve??Ui.T("确认授权"),Padding=new Thickness(16,8,16,8),Margin=new Thickness(10,0,0,0)};
            yes.Click+=(s,e)=>w.DialogResult=true;
            row.Children.Add(no);row.Children.Add(yes);
            DockPanel.SetDock(row,Dock.Bottom);panel.Children.Add(row);
            panel.Children.Add(new ScrollViewer{Content=Note(prompt,"#184548"),VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            w.Content=panel;
            return w;
        }
        void Arm() {
            var item=List.SelectedItem as Item;
            if (guiding || target.Practice || busy || speech!=null || preparing || item==null ||
                item.Kind=="write" || current.Picture!=null) return;
            try {
                var selected=List.SelectedItems.Cast<Item>().ToList();
                var steps=selected.Count==1 ? Commands.Parse(current,Input.Text) :
                    selected.Select(i=>new Step(i,DefaultVerb(i))).ToList();
                if(steps.Count!=selected.Count || steps.Any(s=>!selected.Any(i=>i.Identity==s.Identity)))
                    throw new Notice(Ui.T("请选择控件并保留所选项的指令。"));
                Commands.CheckPlan(steps);
                string prompt="Windows · "+target.Display+"\n\n"+String.Join("\n",steps.Select(s=>s.Title))+
                    Ui.T("\n\n接下来 30 秒内，每说一项立即执行一次，每项限一次。请核对实际后果，旁人说话也可能触发。按 Esc 停止。");
                if(ReviewVoice(prompt).ShowDialog()==true)
                {
                    if(!Desktop.InPlace(target,current)){ExpireFrame();return;}
                    Listen(false,new VoicePass(target,current,steps));
                }
            } catch(Exception ex) {Error(ex);}
        }
        async void Listen(bool dictate,VoicePass permit=null,bool hold=false) {
            if(nativeCapture){FinishNative();return;}
            if(speech!=null || preparing) {EndSpeech();Status(Ui.T("已停止收音。"));return;}
            if(busy || !View.IsActive) return;
            ResetPlan();
            if(target.Practice) current=PracticeFrame();
            if(dictate || permit!=null)choices=null;
            if(!dictate && current.Items.Count==0) {Status(Ui.T("没有可用控件，可改用自由听写。"));return;}
            if(permit==null && profiles.Options.Engine>0){StartNative(dictate,hold);return;}
            activePass=permit;holding=hold;heldFinal=null;
            bool live=!hold && !guiding && (permit!=null || (!profiles.Options.Hold && target.Practice && !dictate && Live.IsChecked==true));
            int id=++session;
            var frame=current;
            preparing=true;State();Status(Ui.T("正在准备本机语音识别…"));
            try {
                var engine=await Task.Run(()=>Voice.Create(frame,dictate,profiles.Options));
                if (closed || session!=id || !View.IsActive) {
                    engine.Dispose();if(id==session) EndSpeech();return;
                }
                speech=engine;preparing=false;
                engine.SpeechHypothesized+=(s,e)=>OnUI(id,()=>{if(hold)heldFinal=null;Status(Ui.T("正在听  ·  ")+e.Result.Text);});
                engine.SpeechRecognitionRejected+=(s,e)=>OnUI(id,()=>{if(hold)heldFinal=null;Status(Ui.T("没有听清，请再说一次。"));});
                engine.SpeechRecognized+=(s,e)=>{
                    string text=e.Result.Text;float score=e.Result.Confidence;
                    OnUI(id,()=>{
                        if(!hold || Voice.StopWord(text))Accepted(text,score,dictate,live,permit);
                        else {heldFinal=text;heldScore=score;Status(Ui.Pick("松开预览 · ","Release to preview · ")+text);}
                    });
                };
                engine.RecognizeCompleted+=(s,e)=>OnUI(id,()=>{
                    if(hold && !holding && heldFinal!=null){Accepted(heldFinal,heldScore,false,false);return;}
                    EndSpeech();Status(Ui.T("收音结束，未执行操作。"));
                });
                engine.SetInputToDefaultAudioDevice();
                timer.Interval=TimeSpan.FromSeconds(live?30:15);
                timer.Tick+=TimedOut;timer.Start();
                engine.RecognizeAsync((live||hold)?RecognizeMode.Multiple:RecognizeMode.Single);
                State();
                Status(hold?Ui.Pick("按住说话，松开预览。","Speak now. Release to preview."):permit!=null?Ui.T("正在收音 · 已授权 ")+permit.Count+Ui.T(" 项，每项限一次，最长 30 秒。"):live?Ui.T("正在收音 · 练习勾选会立即生效，30 秒后停止。"):Ui.T("正在收音 · 说完自动停止，最长 15 秒。"));
            } catch(Exception ex) {
                if(session!=id)return;
                EndSpeech();
                if(ex is Notice && permit==null && LocalSpeech.Present(1)) {
                    Status(Ui.Pick("Windows 语音不可用，可在语音与设备选择 SenseVoice。","Windows speech unavailable. Choose SenseVoice in Speech & devices."),true);return;
                }
                Status(ex is Notice?ex.Message:Ui.T("语音不可用，请检查麦克风权限和 Windows 语音包。"),true);
            }
        }
        async void DispatchVoice(VoicePass permit,string phrase,float score) {
            if(guiding)return;
            Step step;
            if(!Desktop.InPlace(target,current)){ExpireFrame();return;}
            try {step=permit.Use(target,phrase,score);}
            catch(Exception e) {Error(e);return;}
            var token=Begin();
            int id=session;
            try {
                Input.Text=phrase;
                var left=permit.Until-DateTime.UtcNow;
                if(left.TotalMilliseconds<=0) throw new Notice(Ui.T("本次授权已过期。"));
                running.CancelAfter(left);
                Status(Ui.T("正在执行 · ")+step.Title);
                var outcome=await ApplyExternal(permit.Window,step,running);
                if(closed || target!=permit.Window)return;
                if(notes!=null && (session!=id || token.IsCancellationRequested)){Status(outcome.Receipt(step));return;}
                Record(step,outcome,false);
                SetFrame(outcome.Frame??new Frame());
                if(outcome.State!=ResultKind.Verified) {
                    EndSpeech();Report(step,outcome,null);return;
                }
                if(session!=id || token.IsCancellationRequested)return;
                var frame=outcome.Frame;
                plan=new System.Collections.Generic.List<Step>{step};index=1;DrawSteps();
                if(permit.Count==0) {EndSpeech();Status(Ui.T("本次语音授权已用完，麦克风已关闭。"));}
                else if(!permit.StillMatches(frame)) {EndSpeech();Status(Ui.T("剩余控件已变化，本次语音授权已结束。"));}
                else Status(Ui.T("已发出 · ")+step.Title+Ui.T("，剩余 ")+permit.Count+Ui.T(" 项。"));
            } catch(OperationCanceledException) {
                if(id==session) Cancel(Ui.T("授权已到期，请核对窗口。"));
            } catch(Exception ex) {
                EndSpeech();ResetPlan();SetFrame(new Frame());Error(ex);
            } finally {Finish();}
        }
        internal void Accepted(string phrase,float confidence,bool dictate,bool live,VoicePass permit=null) {
            if(!dictate && Candidates.Number(phrase)>0) {
                if(permit!=null)permit.Revoke();
                if(confidence>=0.62f)CorrectChoice(phrase);
                else Cancel(Ui.Pick("改口不清，请重新选择。","Unclear correction. Select again."));
                return;
            }
            choices=null;
            if(!dictate && (Voice.StopWord(phrase)||SpeechCorrection.IsUncertain(phrase)) && permit!=null)permit.Revoke();
            if(!dictate && Voice.StopWord(phrase)) {Cancel(Ui.T("已停止收音。"));return;}
            if(!dictate && SpeechCorrection.IsUncertain(phrase)) {
                Cancel(Ui.Pick("检测到否定或改口，请重新说完整口令。","Correction or negation detected. Repeat the complete command."));
                return;
            }
            if(!dictate && Aliases.Resolve(profiles.Options,phrase)!=null) {
                if(permit!=null)permit.Revoke();
                EndSpeech();ResetPlan();
                if(confidence<0.80f || busy){Status(Ui.Pick("口令不清，请手选流程。","Unclear shortcut. Choose a routine."));return;}
                TryRoutine(phrase);return;
            }
            if(permit!=null) {
                if(!busy) DispatchVoice(permit,phrase,confidence);
                else Status(Ui.T("正在执行上一步，请稍后再说。"));
                return;
            }
            if(!live) EndSpeech();
            if(dictate){PutDictation(phrase);return;}
            Input.Text=phrase;
            if(confidence<0.62f) {Status(Ui.T("已转成文字，请核对后预览。"));return;}
            try {
                if(live && (phrase.StartsWith("流程")||phrase.StartsWith("routine ",StringComparison.OrdinalIgnoreCase)))EndSpeech();
                if(TrySpecial(phrase))return;
                var result=Commands.Parse(current,phrase,guiding);
                if(!guiding && live && target.Practice && confidence>=0.80f && result.Count==1 &&
                   (result[0].Verb=="check"||result[0].Verb=="uncheck")) {
                    PracticeStep(result[0]);
                    Record(result[0],new Outcome{State=ResultKind.Verified,Frame=current},true);
                    plan=result;index=1;DrawSteps();Status(Ui.T("已")+result[0].Title+Ui.T("，可以继续说。"));
                } else {
                    if(live) EndSpeech();
                    Present(result);
                }
            } catch(Ambiguous ex) {if(live)EndSpeech();ShowChoices(ex);} catch(Exception ex) {Error(ex);}
        }
    }
}
