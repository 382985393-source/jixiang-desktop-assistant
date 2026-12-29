using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace Jixiang
{
    enum Protocol { Ollama,Chat,Responses,Messages,Gemini,Transcription }

    sealed class Service
    {
        public readonly Uri Address, Catalog;
        public readonly string Model, Key;
        public readonly Protocol Mode;
        internal bool Same(Service other) {
            return other!=null && other.Address.AbsoluteUri==Address.AbsoluteUri && other.Mode==Mode &&
                other.Model==Model && other.Key==Key;
        }
        public bool Native {get{return Mode==Protocol.Ollama;}}
        public Service(string endpoint,string model,string key,bool native)
            :this(endpoint,model,key,native?Protocol.Ollama:Protocol.Chat,false,false) {}
        public static bool ValidId(string id) {
            return !String.IsNullOrEmpty(id) && id.Length<=150 && !id.Contains("..") &&
                Regex.IsMatch(id,@"\A[a-zA-Z0-9][\w./:+@-]*\z") && !id.Contains("//");
        }
        public Service(string endpoint,string model,string key,Protocol mode,bool listing=false,bool infer=true) {
            Uri u;
            if(String.IsNullOrEmpty(endpoint) || endpoint.Length>512 ||
                !Uri.TryCreate(endpoint,UriKind.Absolute,out u) || !String.IsNullOrEmpty(u.UserInfo) ||
                !String.IsNullOrEmpty(u.Query) || !String.IsNullOrEmpty(u.Fragment) ||
                endpoint.Contains("\\") || endpoint.Any(ch=>Char.IsWhiteSpace(ch)||Char.IsControl(ch)) ||
                Regex.IsMatch(endpoint,@"[\p{Cf}]|%0[ad]",RegexOptions.IgnoreCase) ||
                (u.Scheme!="https" && !(u.Scheme=="http" && (u.Host=="127.0.0.1" || u.Host=="[::1]"))))
                throw new Notice(Ui.T("请输入完整 HTTPS 地址。本机 HTTP 仅支持 127.0.0.1 和 [::1]。"));
            if(!Enum.IsDefined(typeof(Protocol),mode))throw new Notice(Ui.Pick("协议不可用。","Unsupported protocol."));
            if(mode==Protocol.Ollama && u.Host!="127.0.0.1" && u.Host!="[::1]")
                throw new Notice(Ui.T("原生协议只允许本机地址。"));
            if(!listing && !ValidId(model))throw new Notice(Ui.Pick("请输入有效模型名，不含空格。","Enter a model ID without spaces."));
            if(key==null || key.Length>1024 || key.Any(ch=>ch<'!' || ch>'~'))
                throw new Notice(Ui.T("请检查密钥是否含空格或特殊字符。"));
            Mode=mode;Key=key;Model=listing?"":model;
            string version=Native?"api":mode==Protocol.Gemini?"v1beta":"v1";
            string path=u.AbsolutePath.TrimEnd('/');
            string origin=u.GetLeftPart(UriPartial.Authority);
            if(path.Length==0)path="/"+version;
            string suffix=mode==Protocol.Responses?"/responses":mode==Protocol.Messages?"/messages":
                mode==Protocol.Chat?"/chat/completions":mode==Protocol.Transcription?"/audio/transcriptions":"/chat";
            bool full=false;
            if(mode==Protocol.Gemini) {
                if(!listing && (!Regex.IsMatch(Model,@"\A[A-Za-z0-9][A-Za-z0-9_.-]*\z")))
                    throw new Notice(Ui.Pick("请填写模型短名，去掉 models/ 前缀。","Use the model ID without the models/ prefix."));
                path=Regex.Replace(path,@"/models(?:/[^/]+:generateContent)?$","");
                suffix="/models/"+(listing?"model":Model)+":generateContent";
            } else if(path.EndsWith(suffix,StringComparison.Ordinal))path=path.Substring(0,path.Length-suffix.Length);
            else if(!Regex.IsMatch(path,@"/(?:api|v\d+(?:beta\d*)?)$") && !u.AbsolutePath.EndsWith("/"))full=true;
            if(full)path=path.Substring(0,path.LastIndexOf('/'));
            Address=(!infer||full)?u:new Uri(origin+path+suffix);
            Catalog=new Uri(origin+path+(Native?"/tags":"/models"));
            if(Address.Authority!=u.Authority || Catalog.Authority!=u.Authority)
                throw new Notice(Ui.Pick("请求地址不一致。","The request destination changed."));
        }
        public void Authenticate(HttpRequestMessage request) {
            if(Mode==Protocol.Messages)request.Headers.Add("anthropic-version","2023-06-01");
            if(Key.Length==0)return;
            if(Mode==Protocol.Messages)request.Headers.Add("x-api-key",Key);
            else if(Mode==Protocol.Gemini)request.Headers.Add("x-goog-api-key",Key);
            else request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",Key);
        }
        public bool EchoesKey(string text) {
            return Key.Length>=6 && text.IndexOf(Key,StringComparison.Ordinal)>=0;
        }
    }

    static class Transport
    {
        public static async Task<string> Send(Service service,Uri url,HttpContent body,
                                             CancellationToken token,int timeoutMs=35000,int max=65536) {
            if(url.Scheme!=service.Address.Scheme || url.Authority!=service.Address.Authority)
                throw new Notice(Ui.Pick("拒绝向其他地址发送。","Refused a different destination."));
            using(var h=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false,UseDefaultCredentials=false})
            using(var client=new HttpClient(h))
            using(var msg=new HttpRequestMessage(body==null?HttpMethod.Get:HttpMethod.Post,url))
            using(var limit=CancellationTokenSource.CreateLinkedTokenSource(token)) {
                msg.Content=body;
                limit.CancelAfter(timeoutMs);
                var ct=limit.Token;
                try {
                    ct.ThrowIfCancellationRequested();
                    service.Authenticate(msg);
                    msg.Headers.ExpectContinue=false;
                    using(var response=await client.SendAsync(msg,HttpCompletionOption.ResponseHeadersRead,ct).ConfigureAwait(false)) {
                        if((int)response.StatusCode==429)throw new Notice(Ui.T("请求过于频繁，请稍后再试。"));
                        if(response.StatusCode==HttpStatusCode.Unauthorized || response.StatusCode==HttpStatusCode.Forbidden)
                            throw new Notice(Ui.T("请求未获许可，请检查模型设置。"));
                        if(!response.IsSuccessStatusCode)throw new Notice(Ui.T("模型请求失败，请检查服务和配置。"));
                        using(ct.Register(response.Dispose))
                        using(var stream=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using(var buffer=new MemoryStream()) {
                            var block=new byte[4096]; int len;
                            while((len=await stream.ReadAsync(block,0,block.Length,ct).ConfigureAwait(false))!=0) {
                                if(buffer.Length+len>max)throw new Notice(Ui.Pick("响应过大，已停止。","Response too large."));
                                buffer.Write(block,0,len);
                            }
                            ct.ThrowIfCancellationRequested();
                            return Encoding.UTF8.GetString(buffer.ToArray());
                        }
                    }
                } catch(Notice){throw;} catch(Exception) {
                    token.ThrowIfCancellationRequested();
                    throw new Notice(ct.IsCancellationRequested?Ui.T("等待超时，未自动重试。"):Ui.T("连接中断，请检查模型服务。"));
                }
            }
        }
        public static List<string> ReadCatalog(Service service,string json,out string cursor,Dictionary<string,string> claims=null) {
            try {
                var root=(Map)new JavaScriptSerializer{MaxJsonLength=2097152,RecursionLimit=20}.DeserializeObject(json);
                if(root.ContainsKey("error") && root["error"]!=null)throw new FormatException();
                bool gem=service.Mode==Protocol.Gemini;
                var rows=(object[])root[gem||service.Native?"models":"data"];
                var ids=new List<string>();
                foreach(object value in rows) {
                    var row=value as Map;
                    object field;
                    if(row==null || !row.TryGetValue(gem||service.Native?"name":"id",out field))continue;
                    string id=field as string;
                    if(gem && id!=null && id.StartsWith("models/"))id=id.Substring(7);
                    if(gem && row.ContainsKey("supportedGenerationMethods") &&
                       !((object[])row["supportedGenerationMethods"]).Contains("generateContent"))continue;
                    if(Service.ValidId(id) && !service.EchoesKey(id) && !Regex.IsMatch(id,@"(?i)^(sk-|ghp_|github_pat_|AIza)|@|(?:\d{1,3}\.){3}\d{1,3}")) {
                        ids.Add(id);
                        if(claims!=null && row.TryGetValue("capabilities",out field)) {
                            var flags=field as Map;var tags=field as object[];
                            object v;
                            if(tags!=null && tags.Contains("vision"))claims[id]=Ui.Pick("支持图像","vision");
                            else if(flags!=null && flags.TryGetValue("vision",out v) && v is bool)
                                claims[id]=(bool)v?Ui.Pick("支持图像","vision"):Ui.Pick("不支持图像","no vision");
                        }
                    }
                }
                cursor=null;
                if(gem && root.ContainsKey("nextPageToken"))cursor=root["nextPageToken"] as string;
                if(service.Mode==Protocol.Messages && root.ContainsKey("has_more") && true.Equals(root["has_more"]))
                    cursor=root["last_id"] as string;
                if(cursor!=null && cursor.Length>1024)throw new FormatException();
                return ids;
            } catch(Exception) {throw new Notice(Ui.Pick("模型列表格式不匹配，请核对协议或手填模型。","Unexpected model list. Check the protocol or type an ID."));}
        }
        public static async Task<string[]> Models(Service service,CancellationToken token,Dictionary<string,string> claims=null) {
            var ids=new HashSet<string>(StringComparer.Ordinal);
            string cursor=null;
            var seen=new HashSet<string>();
            for(int page=0;page<6;page++) {
                var url=service.Catalog;
                if(!String.IsNullOrEmpty(cursor))url=new Uri(url.AbsoluteUri+
                    (service.Mode==Protocol.Gemini?"?pageToken=":"?after_id=")+Uri.EscapeDataString(cursor));
                string raw=await Send(service,url,null,token,12000,2097152).ConfigureAwait(false);
                ids.UnionWith(ReadCatalog(service,raw,out cursor,claims));
                if(String.IsNullOrEmpty(cursor)||!seen.Add(cursor)||ids.Count>=1500)break;
            }
            return ids.OrderBy(v=>v,StringComparer.OrdinalIgnoreCase).Take(1500).ToArray();
        }
    }
}
