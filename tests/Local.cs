using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Speech.AudioFormat;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text.RegularExpressions;
using System.Threading;

namespace Jixiang
{
    static partial class Tests
    {
        static string SpokenText(string value) {
            return Regex.Replace(value.ToLowerInvariant(),@"[\s\p{P}]","");
        }
        static void TestPacks() {
            Reject(()=>LocalSpeech.Recognize(1,"en",new byte[6550],CancellationToken.None),"invalid local audio is blocked");
            Reject(()=>LocalSpeech.Recognize(0,"zh",AudioClip.Wave(new byte[8800]),CancellationToken.None),"unknown local mode is blocked");
            var token=new CancellationToken(true);
            bool stopped=false;
            try{LocalSpeech.Recognize(1,"zh",AudioClip.Wave(new byte[9600]),token);}catch(OperationCanceledException){stopped=true;}
            Check(stopped,"cancel before loading offline engine");
            if(!LocalSpeech.Present(1) && !LocalSpeech.Present(2)) {
                Console.WriteLine("SKIP optional local speech packs");return;
            }
            foreach(string lang in new[]{"zh","en"})using(var synth=new SpeechSynthesizer()) {
                var voice=synth.GetInstalledVoices().FirstOrDefault(v=>v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName==lang);
                if(voice==null){Console.WriteLine("SKIP synthesis "+lang);continue;}
                synth.SelectVoice(voice.VoiceInfo.Name);
                bool installed=SpeechRecognitionEngine.InstalledRecognizers().Any(r=>r.Culture.TwoLetterISOLanguageName==lang);
                if(!installed)Console.WriteLine("SKIP system recognition "+lang);
                foreach(bool dictate in new[]{false,true})using(var audio=new MemoryStream()) {
                    string phrase=lang=="zh"?(dictate?"今天的天空是蓝色的":"点击添加"):(dictate?"The sky is blue today":"click add");
                    synth.SetOutputToAudioStream(audio,new SpeechAudioFormatInfo(16000,AudioBitsPerSample.Sixteen,AudioChannel.Mono));
                    synth.Speak(phrase);synth.SetOutputToNull();
                    var wav=AudioClip.Wave(audio.ToArray());
                    foreach(int k in new[]{0,1,2}) {
                        if(k==0?!installed:!LocalSpeech.Present(k))continue;
                        var elapsed=Stopwatch.StartNew();
                        string output="";
                        if(k>0)output=LocalSpeech.Recognize(k,lang,wav,CancellationToken.None);
                        else {
                            var f=Sample();if(lang=="en")f.Items[1].Label="add";
                            using(var engine=Voice.Create(f,dictate,new Preferences{Language=lang}))
                            using(var input=new MemoryStream(wav)) {
                                engine.SetInputToWaveStream(input);
                                var result=engine.Recognize(TimeSpan.FromSeconds(5));
                                if(result!=null)output=result.Text;
                            }
                        }
                        elapsed.Stop();
                        Console.WriteLine("ASR "+lang+" "+(dictate?"dictation":"command")+" "+k+" "+elapsed.ElapsedMilliseconds+"ms "+
                           Process.GetCurrentProcess().PeakWorkingSet64/1048576+"MiB "+
                            (SpokenText(output)==SpokenText(phrase)?"MATCH":"MISMATCH")+" "+output);
                        if(k>0)Check(output.Length>0 && output.Length<=650,"optional speech returns text "+k+" "+lang);
                    }
                }
            }
        }
    }
}
