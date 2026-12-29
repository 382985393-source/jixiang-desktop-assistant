using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace Jixiang
{
    static partial class Tests
    {
        static string DemoKey {get {return "sample"+"-credential";}}
        static Profile CreateProfile(string name,Protocol mode) {
            return new Profile { Id=Guid.NewGuid().ToString("N"),Name=name,Mode=mode,
                Endpoint="http://127.0.0.1:12345",Model="fixture-model",Key=DemoKey };
        }
        static void ProfileChecks() {
            var path=Path.Combine(Folder,"test-"+Guid.NewGuid().ToString("N"));
            var file=Path.Combine(path,"private","profiles.bin");
            var vault=new Vault(path);
            var book=vault.Load();
            var text=CreateProfile("planning",Protocol.Responses);
            var vision=CreateProfile("vision",Protocol.Gemini);
            var audio=CreateProfile("transcribe",Protocol.Transcription);
            book.Items.AddRange(new[]{text,vision,audio});
            book.Planning=text.Id;book.Vision=vision.Id;book.Speech=audio.Id;
            book.Validate();vault.Apply(book);
            Check(!File.Exists(file),"session-only writes nothing");
            Check(book.Router(false).Mode==Protocol.Responses && book.Router(true).Mode==Protocol.Gemini &&
                book.Dictation().Mode==Protocol.Transcription,"independent role routing");
            var wrong=book.Copy();wrong.Vision=audio.Id;
            Reject(()=>wrong.Validate(),"reject speech as vision");
            wrong=book.Copy();wrong.Speech=vision.Id;
            Reject(()=>wrong.Validate(),"reject planner as speech");
            wrong=book.Copy();wrong.Items[2].Name="vision";
            Reject(()=>wrong.Validate(),"unique names");
            book.Remember=true;vault.Apply(book);
            byte[] disk=File.ReadAllBytes(file);
            Check(!Encoding.UTF8.GetString(disk).Contains(DemoKey) && !Encoding.UTF8.GetString(disk).Contains(text.Endpoint),"encrypted profile storage");
            var other=new Vault(path);var loaded=other.Load();
            Check(loaded.Items.Count==3 && loaded.Dictation().Key==DemoKey && loaded.Router(true).Model==vision.Model,
                "encrypted vault round-trip and roles");
            loaded.Remove(vision.Id);other.Apply(loaded);
            Check(new Vault(path).Load().Router(true)==null,"role cleared on removal");
            Reject(()=>vault.Apply(book),"stale window refused");
            loaded.Remember=false;other.Apply(loaded);
            Check(new Vault(path).Load().Items.Count==0,"clear persisted settings");
            var corruptPath=Path.Combine(path,"isolated");
            Directory.CreateDirectory(Path.Combine(corruptPath,"private"));
            var broken=Path.Combine(corruptPath,"private","profiles.bin");
            File.WriteAllBytes(broken,new byte[]{1,2,3});
            var corrupt=new Vault(corruptPath);
            Reject(()=>corrupt.Load(),"corrupt vault fails closed");
            Reject(()=>corrupt.Apply(book),"no overwrite on failed load");
            Check(File.ReadAllBytes(broken).SequenceEqual(new byte[]{1,2,3}),"damaged file retained");
            Reject(()=>new Service("https://example.invalid","bad/id","",Protocol.Gemini),"invalid Gemini path rejected");
            Reject(()=>new Service("https://example.invalid","m","",Protocol.Ollama),"local only for Ollama");
            Reject(()=>new Service("https://example.invalid","m","bad\nheader",Protocol.Chat),"header injection blocked");
            var baseChat=new Service("https://example.invalid/custom/v1/chat/completions","m",DemoKey,Protocol.Chat);
            Check(baseChat.Address.AbsolutePath=="/custom/v1/chat/completions" && baseChat.Catalog.AbsolutePath=="/custom/v1/models","custom service prefix");
            var rawGem=new Service("https://example.invalid/v1beta/models/old:generateContent","new","",Protocol.Gemini);
            Check(rawGem.Address.AbsolutePath=="/v1beta/models/new:generateContent","replace selected Gemini model");
            string next;
            Check(Transport.ReadCatalog(baseChat,"{\"data\":[{\"id\":\"a\"},{\"id\":\""+DemoKey+"\"},{\"id\":\"https://invalid\"}]}",out next).SequenceEqual(new[]{"a"}),"filter echoed key and unexpected model IDs");
            Reject(()=>Transport.ReadCatalog(baseChat,"{}",out next),"invalid catalog fails closed");
            Reject(()=>Transport.ReadCatalog(baseChat,"{\"error\":\"private\",\"data\":[]}",out next),"error mixed with catalog fails closed");
            Reject(()=>Planner.Decode("{\"status\":\"incomplete\",\"output\":[]}",Protocol.Responses,Sample()),"incomplete response");
            Reject(()=>Planner.Decode("{\"candidates\":[{\"finishReason\":\"SAFETY\"}]}",Protocol.Gemini,Sample()),"refused content");
            Reject(()=>Planner.Decode("{\"content\":[{\"type\":\"tool_use\"}]}",Protocol.Messages,Sample()),"tool block never executed");
            Reject(()=>AudioClip.Wave(new byte[30]),"reject short audio");
            Check(AudioClip.Wave(new byte[32000]).Length==32044,"bounded WAV");
        }
        static async Task<string> Respond(TcpListener server,string payload) {
            var conn=server.AcceptTcpClientAsync();
            if(await Task.WhenAny(conn,Task.Delay(4500))!=conn)throw new Exception("fixture timeout");
            using(var client=await conn)
            using(var stream=client.GetStream()) {
                client.ReceiveTimeout=2400;
                var reader=new StreamReader(stream,Encoding.ASCII,false,1024,true);
                int size=0;string line;var request=new StringBuilder();
                while(!String.IsNullOrWhiteSpace(line=reader.ReadLine())) {
                    request.AppendLine(line);
                    if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))size=Int32.Parse(line.Split(':')[1]);
                }
                if(size>0) {
                    var data=new char[size];if(reader.ReadBlock(data,0,size)!=size)throw new Exception();
                    request.Append(data);
                }
                byte[] response=Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: "+
                    Encoding.UTF8.GetByteCount(payload)+"\r\nConnection: close\r\n\r\n"+payload);
                await stream.WriteAsync(response,0,response.Length);
                return request.ToString();
            }
        }
        static async Task ProtocolChecks() {
            var j=new JavaScriptSerializer();
            foreach(Protocol mode in Enum.GetValues(typeof(Protocol))) {
                var server=new TcpListener(IPAddress.Loopback,0);server.Start();
                using(var timeout=new CancellationTokenSource(11000))try {
                    var service=new Service("http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port,
                        "fixture-model",DemoKey,mode);
                    var token=timeout.Token;
                    string list=mode==Protocol.Gemini?"{\"models\":[{\"name\":\"models/fixture-model\"}],\"nextPageToken\":\"two\"}":
                        mode==Protocol.Messages?"{\"data\":[{\"id\":\"fixture-model\"}],\"has_more\":true,\"last_id\":\"two\"}":
                        mode==Protocol.Ollama?"{\"models\":[{\"name\":\"fixture-model\"}]}":"{\"data\":[{\"id\":\"fixture-model\"}]}";
                    var listing=Transport.Models(service,token);
                    string get=await Respond(server,list);
                    if(mode==Protocol.Gemini || mode==Protocol.Messages) {
                        string page=await Respond(server,mode==Protocol.Gemini?"{\"models\":[]}":"{\"data\":[]}");
                        Check(page.Contains(mode==Protocol.Gemini?"pageToken=two":"after_id=two"),"pagination "+mode);
                    }
                    Check((await listing).Single()=="fixture-model" && get.StartsWith("GET "+service.Catalog.AbsolutePath+" "),"catalog "+mode);
                    string header="Authorization";
                    if(mode==Protocol.Gemini)header="x-goog-api-key";
                    if(mode==Protocol.Messages)header="x-api-key";
                    string expected=header+": "+(header=="Authorization"?"Bearer ":"")+DemoKey;
                    Func<string,bool> authenticated=packet=>packet.Split(new[]{"\r\n","\n"},StringSplitOptions.None)
                        .TakeWhile(line=>line.Length!=0).Count(line=>line.Equals(expected,StringComparison.OrdinalIgnoreCase))==1;
                    Check(authenticated(get) && !get.Contains("input_image") &&
                        !get.Contains("messages\""),"catalog credentials without task "+mode);
                    if(mode==Protocol.Transcription) {
                        var wave=AudioClip.Wave(new byte[32000]);
                        var task=Transcription.Send(service,wave,"en",token);
                        var post=await Respond(server,"{\"text\":\"click two\"}");
                        Check((await task)=="click two" && post.Contains("multipart/form-data") && post.Contains("dictation.wav") &&
                            post.Contains("RIFF") && post.Contains("fixture-model") && post.StartsWith("POST /v1/audio/transcriptions "),"speech to text only");
                        var refused=Transcription.Send(service,wave,"zh",token);
                        await Respond(server,"{\"text\":\""+DemoKey+"\"}");
                        try {await refused;Check(false,"bad transcript");} catch(Notice ex){Check(!ex.Message.Contains(DemoKey),"secret echo blocked for audio");}
                        continue;
                    }
                    var f=Sample();f.Picture=new byte[]{1,2,3};
                    string data="{\"steps\":[{\"op\":\"click\",\"id\":2}]}";
                    string reply;
                    switch(mode) {
                        case Protocol.Gemini:
                            reply=j.Serialize(new {candidates=new[]{new{finishReason="STOP",content=new{parts=new[]{new{text=data}}}}}});break;
                        case Protocol.Responses:
                            reply=j.Serialize(new {status="completed",output=new[]{new{type="message",content=new[]{new{type="output_text",text=data}}}}});break;
                        case Protocol.Messages:
                            reply=j.Serialize(new {content=new[]{new{type="text",text=data}}});break;
                        default:reply=Wrap(data,mode==Protocol.Ollama);break;
                    }
                    var query=Planner.Query(service,f,"test request",token);
                    string sent=await Respond(server,reply);
                    Check((await query).Steps.Single().Verb=="click" && sent.StartsWith("POST "+service.Address.AbsolutePath+" "),"HTTP plan "+mode);
                    string marker=mode==Protocol.Gemini?"inlineData":mode==Protocol.Responses?"input_image":mode==Protocol.Messages?"media_type":mode==Protocol.Ollama?"images":"image_url";
                    Check(sent.Contains(marker) && sent.Contains("AQID") && !sent.Contains(DemoKey+"?"),"image transport "+mode);
                    Check(authenticated(sent) &&
                        (mode!=Protocol.Messages || sent.Contains("anthropic-version")),"inference headers "+mode);
                    Check(!Planner.Payload(service,Sample(),"test").Contains(marker),"text-only "+mode);
                    if(mode==Protocol.Chat) {
                        var echoed=Planner.Query(service,f,"test request",token);
                        await Respond(server,Wrap("{\"answer\":\""+DemoKey+"\"}"));
                        try {await echoed;Check(false,"unsafe echo");} catch(Notice ex){Check(!ex.Message.Contains(DemoKey),"secret echo blocked for plan");}
                    }
                } finally {server.Stop();}
            }
        }

        static void ModelUi(Shell shell) {
            var path=Path.Combine(Folder,"ui-"+Guid.NewGuid().ToString("N"));
            var store=new Vault(path);var original=store.Load();
            var dialog=new ModelWindow(shell.View,original,store);
            var w=dialog.View;
            w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-30000;w.Top=-30000;
            w.ShowActivated=false;w.Show();Pump(100);
            Func<string,ComboBox> box=id=>(ComboBox)w.FindName(id);
            Action<string> click=id=>((Button)w.FindName(id)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var pass=(PasswordBox)w.FindName("Key");
            var address=(TextBox)w.FindName("Endpoint");
            var name=(TextBox)w.FindName("Name");
            Check(box("Protocol").Items.Count==6 && dialog.Book.Items.Count==1,"profile editor protocol list");
            name.Text=Ui.English?"Local planner":"本地规划";
            box("Model").Text="local-plan";
            click("New");
            pass.Password=DemoKey;
            box("Protocol").SelectedIndex=(int)Protocol.Responses;
            Check(pass.Password=="" && address.Text=="","protocol change clears key");
            name.Text=Ui.English?"Vision":"图像理解";pass.Password=DemoKey;
            address.Text="http://127.0.0.1:1234/v1";
            Check(pass.Password=="","URL change clears key");
            box("Model").Text="local-vision";
            box("Vision").SelectedIndex=2;
            click("New");
            name.Text=Ui.English?"Dictation":"语音听写";
            box("Protocol").SelectedIndex=(int)Protocol.Transcription;
            address.Text="http://127.0.0.1:8080/v1";box("Model").Text="local-speech";
            box("Speech").SelectedIndex=1;
            ((ListBox)w.FindName("Profiles")).SelectedIndex=1;
            Pump(100);
            Check(dialog.Book.Router(true).Model=="local-vision" && dialog.Book.Router(false).Model=="local-plan" &&
                dialog.Book.Dictation().Model=="local-speech","role editor saved profile data");
            Check(((TextBlock)w.FindName("EndpointNote")).Text.Contains("/v1/models"),"visible catalog endpoint");
            Check(shell.ReviewAudio(dialog.Book.Dictation(),5).Title==(Ui.English?"Review audio":"确认发送录音"),"localized audio confirmation");
            var root=(FrameworkElement)w.Content;
            var bitmap=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
            bitmap.Render(root);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
            using(var stream=File.Create(Path.Combine(Folder,Ui.English?"models-en.png":"models-zh.png")))png.Save(stream);
            var server=new TcpListener(IPAddress.Loopback,0);server.Start();
            try {
                address.Text="http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port+"/v1";
                pass.Password=DemoKey;
                var response=Respond(server,"{\"data\":[{\"id\":\"local-vision\"}]}");
                click("Probe");
                var save=(Button)w.FindName("Save");
                for(int i=0;i<100 && (!response.IsCompleted||!save.IsEnabled);i++)Pump(50);
                var info=(TextBlock)w.FindName("Warning");
                Check(response.IsCompleted && response.Result.StartsWith("GET /v1/models ") &&
                    save.IsEnabled && box("Model").Text=="local-vision" && box("Model").Items.Count==1 &&
                    info.Text.Contains(Ui.English?"Generation untested":"未测试生成"),"catalog-only probe in editor");
                pass.Password="";
                Check(box("Model").Items.Count==0 && box("Model").Text=="local-vision" && info.Text=="","changed key drops old catalog and result");
                address.Text="http://127.0.0.1:1234/v1";
            } finally {server.Stop();}
            w.Width=w.MinWidth;w.Height=w.MinHeight;Pump(100);
            Check(new[]{"Cancel","Save","Remember"}.All(id=>{
                var control=(FrameworkElement)w.FindName(id);
                var pos=control.TranslatePoint(new Point(0,0),root);
                return control.IsVisible && pos.X>=0 && pos.Y>=0 &&
                    pos.X+control.ActualWidth<=root.ActualWidth+1 && pos.Y+control.ActualHeight<=root.ActualHeight+1;
            }),"compact settings footer fully visible");
            var copy=dialog.Book.Copy();
            click("Forget");
            Check(dialog.Book.Items.Count==2 && dialog.Book.Vision==null && original.Items.Count==0,"remove staged profile, keep original until apply");
            w.Close();Pump(60);
            var apply=new ModelWindow(shell.View,copy,store).View;
            apply.WindowStartupLocation=WindowStartupLocation.Manual;apply.Left=-30000;apply.Top=-30000;
            apply.ShowActivated=false;
            apply.ContentRendered+=(sender,args)=>{
                ((CheckBox)apply.FindName("Remember")).IsChecked=true;
                ((Button)apply.FindName("Save")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(apply.IsVisible)apply.Close();
            };
            Check(apply.ShowDialog()==true,"apply settings in modal editor");
            var saved=new Vault(path).Load();
            Check(saved.Remember && saved.Router(true).Model=="local-vision" && saved.Router(false).Model=="local-plan" &&
                saved.Dictation().Model=="local-speech","reopen all role assignments");
        }
    }
}
