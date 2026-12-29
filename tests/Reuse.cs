using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Jixiang
{
    static partial class Tests
    {
        // Explicit synthetic benchmark only. Keep both arms identical up to stream creation.
        static void Paired() {
            foreach(string lang in new[]{"zh","en"})foreach(int kind in new[]{1,2}) {
                var audio=VoiceCheck.Sample(lang);
                var expected=SpokenText(lang=="zh"?"今天的天空是蓝色的":"The sky is blue today");
                var box=new TextBox{Width=300,Height=60};
                for(int i=1;i<=30;i++) {
                    var arms=new string[2];
                    foreach(int arm in new[]{i%2,1-i%2}) {
                        var stats=new SpeechTime();
                        if(arm==0)LocalSpeech.Recognize(kind,lang,audio,CancellationToken.None);
                        var result=LocalSpeech.Recognize(kind,lang,audio,CancellationToken.None,stats,arm+1);
                        box.Clear();var clock=Stopwatch.StartNew();box.Text=result;
                        box.Measure(new Size(300,60));box.Arrange(new Rect(0,0,300,60));
                        new RenderTargetBitmap(300,60,96,96,PixelFormats.Pbgra32).Render(box);
                        stats.Display=clock.ElapsedMilliseconds;
                        arms[arm]=(arm==0?stats.Verify:0)+" "+(arm==0?stats.Load:0)+" "+stats.Decode[arm]+" "+
                            stats.Display+" "+stats.Memory[arm]+" "+(SpokenText(result)==expected?1:0);
                    }
                    Console.WriteLine("PAIR "+lang+" "+kind+" "+i+" "+arms[0]+" "+arms[1]);Console.Out.Flush();
                }
                using(var stop=new CancellationTokenSource()) {
                    bool canceled=false;
                    try{LocalSpeech.Recognize(kind,lang,audio,stop.Token,null,2,(i,t)=>stop.Cancel());}
                    catch(OperationCanceledException){canceled=true;}
                    Check(canceled,"cancel between streams");
                }
                Array.Clear(audio,0,audio.Length);
            }
        }
    }
}
