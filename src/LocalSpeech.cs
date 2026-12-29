using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace Jixiang
{
    // Optional CPU pack. No PATH lookup, model downloads, plugin discovery or child processes.
    // ABI reference: sherpa-onnx 2.0.4, sherpa-onnx/c-api/c-api.h (Win64).
    static class LocalSpeech
    {
        static readonly string Folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"offline-speech");
        static readonly string[] Files={"onnxruntime.dll","sherpa-onnx-c-api.dll","model.int8.onnx","tokens.txt",
            "tiny-encoder.int8.onnx","tiny-decoder.int8.onnx","tiny-tokens.txt"};
        static readonly string[] Digests={
            "7F66F939A881BAF4F46A2216496798EDF4A1429878B646D12674AA62F27D8A25",
            "ED3560D8ABD22766F97C873C00E51701FA92BE2A2B9A20646E21A8CDE681FB6A",
            "C71F0CE00BEC95B07744E116345E33D8CBBE08CEF896382CF907BF4B51A2CD51",
            "F449EB28DC567533D7FA59BE34E2ABCA8784F771850C78A47FB731A31429A1DC",
            "D24FB083AE3B1041FC24E97971D60E280C9342201FBB67B0AB428A8B4A51A434",
            "D2FECE8DD42771F1DF975C6C0445770D0C292BF7547C2CAE04A6C0CC57540925",
            "B34B360DBB493E781E479794586D661700670D65564001F23024971D1F2FA126"};
        static string FileAt(int n) {return Path.Combine(Folder,Files[n]);}
        static int[] Required(int kind) {
            if(kind==1)return new[]{0,1,2,3};
            if(kind==2)return new[]{0,1,4,5,6};
            throw Missing();
        }
        public static bool Present(int kind) {
            return Required(kind).All(n=>File.Exists(FileAt(n)));
        }
        static Notice Missing() {
            return new Notice(Ui.Pick("离线语音包缺失、版本不符或无法加载。可切回 Windows 识别。","Offline pack missing, incompatible or unavailable. Switch to Windows recognition."));
        }
        // Keep verified data locked while the engine opens it. Never load an arbitrary DLL.
        static FileStream CheckFile(int i) {
            var path=FileAt(i);
            if(((File.GetAttributes(Folder)|File.GetAttributes(path))&FileAttributes.ReparsePoint)!=0)throw Missing();
            var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            try {
                using(var sha=SHA256.Create()) {
                    if(stream.Length>250000000 || BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=Digests[i])throw Missing();
                }
                return stream;
            } catch{stream.Dispose();throw;}
        }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr LoadLibraryEx(string path,IntPtr reserved,uint flags);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
        [DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Ansi)]
        static extern IntPtr GetProcAddress(IntPtr lib,string method);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate IntPtr Create(IntPtr input);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate void Free(IntPtr resource);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate void Accept(IntPtr stream,int rate,[In]float[] samples,int count);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate void Decode(IntPtr encoder,IntPtr stream);
        static IntPtr runtime,library;
        static readonly object gate=new object();
        static T Function<T>(string name) where T:class {
            var fn=GetProcAddress(library,"SherpaOnnx"+name);
            if(fn==IntPtr.Zero)throw Missing();
            return (T)(object)Marshal.GetDelegateForFunctionPointer(fn,typeof(T));
        }
        static void Load() {
            if(library!=IntPtr.Zero)return;
            // The only dependency besides system libraries is the hash-checked runtime.
            if(IntPtr.Size!=8 || GetModuleHandle(Files[1])!=IntPtr.Zero)throw Missing();
            if(runtime==IntPtr.Zero) {
                if(GetModuleHandle(Files[0])!=IntPtr.Zero)throw Missing();
                runtime=LoadLibraryEx(FileAt(0),IntPtr.Zero,0x800);
                if(runtime==IntPtr.Zero)throw Missing();
            }
            library=LoadLibraryEx(FileAt(1),IntPtr.Zero,0x800);
            if(library==IntPtr.Zero)throw Missing();
        }
        // Only fields used in the pinned C ABI. Remaining fields are zero-initialized.
        [StructLayout(LayoutKind.Explicit,Size=640)]
        struct Config {
            [FieldOffset(0)]public int Rate;
            [FieldOffset(4)]public int Features;
            [FieldOffset(48)]public IntPtr Encoder;
            [FieldOffset(56)]public IntPtr Decoder;
            [FieldOffset(64)]public IntPtr WhisperLanguage;
            [FieldOffset(72)]public IntPtr Task;
            [FieldOffset(104)]public IntPtr Tokens;
            [FieldOffset(112)]public int Threads;
            [FieldOffset(120)]public IntPtr Provider;
            [FieldOffset(160)]public IntPtr SenseModel;
            [FieldOffset(168)]public IntPtr SenseLanguage;
            [FieldOffset(176)]public int InverseNormalization;
            [FieldOffset(544)]public IntPtr Search;
        }
        static string ReadResult(IntPtr json) {
            int size=0;
            while(size<262144 && Marshal.ReadByte(json,size)!=0)size++;
            if(size==262144)throw new FormatException();
            var data=new byte[size];Marshal.Copy(json,data,0,data.Length);
            var parsed=(Dictionary<string,object>)new JavaScriptSerializer{MaxJsonLength=262144,RecursionLimit=12}
                .DeserializeObject(Encoding.UTF8.GetString(data));
            string value=((string)parsed["text"]).Trim();
            if(value.Length==0 || value.Length>650 || Regex.IsMatch(value,@"[\p{Cf}\p{Cc}]"))throw new Notice(
                Ui.Pick("未识别到有效语音，请重试。","No usable speech. Please try again."));
            return value;
        }
        internal static bool Reusable(long elapsed){return elapsed>=0 && elapsed<30000;}
        public static string Recognize(int kind,string language,byte[] wav,CancellationToken token,SpeechTime stats=null,int rounds=1,Action<int,string> observed=null) {
            if(rounds<1||rounds>6)throw new ArgumentOutOfRangeException();
            var clock=System.Diagnostics.Stopwatch.StartNew();
            if((language!="zh" && language!="en")||wav==null||wav.Length<6444||wav.Length>480044||(wav.Length&1)!=0||
                Encoding.ASCII.GetString(wav,0,4)!="RIFF"||Encoding.ASCII.GetString(wav,8,8)!="WAVEfmt "||
                BitConverter.ToInt32(wav,4)!=wav.Length-8||BitConverter.ToInt32(wav,16)!=16||BitConverter.ToInt16(wav,20)!=1||
                Encoding.ASCII.GetString(wav,36,4)!="data"||BitConverter.ToInt32(wav,40)!=wav.Length-44||
                BitConverter.ToInt32(wav,24)!=16000||BitConverter.ToInt16(wav,22)!=1||BitConverter.ToInt16(wav,34)!=16)
                throw new Notice(Ui.Pick("录音格式不支持。","Unsupported recording format."));
            var locks=new List<FileStream>();var memory=new List<IntPtr>();
            Func<string,IntPtr> utf8=value=>{
                var data=Encoding.UTF8.GetBytes(value+"\0");var p=Marshal.AllocHGlobal(data.Length);
                memory.Add(p);Marshal.Copy(data,0,p,data.Length);return p;
            };
            float[] samples=new float[(wav.Length-44)/2];
            lock(gate)try {
                foreach(int i in Required(kind)){token.ThrowIfCancellationRequested();locks.Add(CheckFile(i));}
                if(stats!=null)stats.Verify=clock.ElapsedMilliseconds;
                token.ThrowIfCancellationRequested();clock.Restart();
                Load();
                var conf=new Config{Rate=16000,Features=80,Threads=2,Provider=utf8("cpu"),Search=utf8("greedy_search")};
                if(kind==1) {
                    conf.SenseModel=utf8(FileAt(2));conf.SenseLanguage=utf8("auto");conf.InverseNormalization=1;
                    conf.Tokens=utf8(FileAt(3));
                }else{
                    conf.Encoder=utf8(FileAt(4));conf.Decoder=utf8(FileAt(5));conf.Tokens=utf8(FileAt(6));
                    conf.WhisperLanguage=utf8(language);conf.Task=utf8("transcribe");
                }
                IntPtr ptr=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Config)));memory.Add(ptr);
                Marshal.StructureToPtr(conf,ptr,false);
                for(int i=0;i<samples.Length;i++)samples[i]=BitConverter.ToInt16(wav,44+i*2)/32768f;
                token.ThrowIfCancellationRequested();
                var recognizer=Function<Create>("CreateOfflineRecognizer")(ptr);
                if(recognizer==IntPtr.Zero)throw Missing();
                try {
                    if(stats!=null)stats.Load=clock.ElapsedMilliseconds;
                    string result=null;var batch=System.Diagnostics.Stopwatch.StartNew();
                    for(int round=0;round<rounds;round++) {
                    if(!Reusable(batch.ElapsedMilliseconds))throw new OperationCanceledException();
                    token.ThrowIfCancellationRequested();clock.Restart();
                    var stream=Function<Create>("CreateOfflineStream")(recognizer);
                    if(stream==IntPtr.Zero)throw Missing();
                    try {
                        token.ThrowIfCancellationRequested();
                        Function<Accept>("AcceptWaveformOffline")(stream,16000,samples,samples.Length);
                        Function<Decode>("DecodeOfflineStream")(recognizer,stream);
                        token.ThrowIfCancellationRequested();
                        var json=Function<Create>("GetOfflineStreamResultAsJson")(stream);
                        if(json==IntPtr.Zero)throw Missing();
                        try{result=ReadResult(json);}
                        finally{Function<Free>("DestroyOfflineStreamResultJson")(json);}
                    }finally{Function<Free>("DestroyOfflineStream")(stream);}
                        if(stats!=null)stats.Sample(clock.ElapsedMilliseconds);
                        if(observed!=null)observed(round,result);
                        token.ThrowIfCancellationRequested();
                    }
                    return result;
                }finally{Function<Free>("DestroyOfflineRecognizer")(recognizer);}
            } catch(Notice){throw;}catch(OperationCanceledException){throw;}catch(Exception){throw Missing();}
            finally {
                foreach(var file in locks)file.Dispose();
                foreach(var p in memory)Marshal.FreeHGlobal(p);
                Array.Clear(samples,0,samples.Length);
            }
        }
    }
}
