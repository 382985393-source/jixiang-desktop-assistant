using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Jixiang
{
    static partial class Tests
    {
        static string Wrap(string value,bool native=false) {
            var msg=new{role="assistant",content=value};
            var json=new JavaScriptSerializer();
            return native?json.Serialize(new{message=msg}):json.Serialize(new{choices=new[]{new{message=msg}}});
        }
        static async Task Network() {
            foreach(int code in new[]{200,302,429,403,500,0,-1,-2}) {
                var server=new TcpListener(IPAddress.Loopback,0); server.Start();
                var config=new Service("http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port+"/chat","m","",false);
                using (var cancel=new CancellationTokenSource(5000)) {
                    try {
                        var query=Planner.Query(config,Sample(),"test",cancel.Token,code==-2?250:35000);
                        var connected=server.AcceptTcpClientAsync();
                        if(await Task.WhenAny(connected,Task.Delay(4000))!=connected)throw new Exception("mock connection timeout");
                        using(var conn=await connected)
                        using(var stream=conn.GetStream()) {
                            conn.ReceiveTimeout=2000;
                            var reader=new StreamReader(stream,Encoding.ASCII,false,1024,true);
                            int n=0; string line;
                            while(!String.IsNullOrWhiteSpace(line=reader.ReadLine())) {
                                if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase)) n=Int32.Parse(line.Split(':')[1]);
                            }
                            var buffer=new char[n];
                            if(n<1 || reader.ReadBlock(buffer,0,n)!=n)throw new Exception("mock body");
                            if(code==-2) await Task.Delay(500);
                            else if(code==-1) cancel.Cancel();
                            else if(code!=0) {
                                string payload=code==200?Wrap(@"{""steps"":[{""id"":2,""op"":""click""}]}"):"private-failure-info";
                                string text="HTTP/1.1 "+code+" Mock\r\nContent-Length: "+payload.Length+"\r\nConnection: close\r\n"+
                                    (code==302?"Location: /blocked\r\n":"")+"\r\n"+payload;
                                byte[] bytes=Encoding.ASCII.GetBytes(text);
                                await stream.WriteAsync(bytes,0,bytes.Length);
                            }
                        }
                        try {var plan=await query;Check(code==200 && plan.Steps.Single().Id==2,"mock HTTP plan");}
                        catch(Notice ex) {if(code==-2) Check(ex.Message.Contains(Ui.English?"timed out":"超时"),"timeout message");Check(code!=200 && code!=-1 && !ex.Message.Contains("private-") && (Ui.English ? ex.Message.All(c=>c<128):ex.Message.Any(c=>c>127)),"safe HTTP error "+code);}
                        catch(OperationCanceledException){Check(code==-1,"cancel HTTP");}
                        Check(!server.Pending(),"no redirect or retry");
                    } finally {server.Stop();}
                }
            }
        }
    }
}
