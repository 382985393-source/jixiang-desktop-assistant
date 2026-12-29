using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Jixiang
{
    sealed class Profile
    {
        public string Id {get;set;}
        public string Name {get;set;}
        public string Endpoint {get;set;}
        public string Model {get;set;}
        public string Key {get;set;}
        public Protocol Mode {get;set;}
        public Profile Copy() {return (Profile)MemberwiseClone();}
        public Service Resolve() {return new Service(Endpoint,Model,Key,Mode);}
        public override string ToString() {return Name;}
    }

    sealed class Profiles
    {
        public int Version {get;set;}
        public List<Profile> Items {get;set;}
        public string Planning {get;set;}
        public string Vision {get;set;}
        public string Speech {get;set;}
        public bool Remember {get;set;}
        public Preferences Options {get;set;}
        public Profiles() {Options=new Preferences();Items=new List<Profile>();Version=1;}
        public Profiles Copy() {
            var b=(Profiles)MemberwiseClone();
            b.Options=Options.Copy();
            b.Items=Items.Select(p=>p.Copy()).ToList();
            return b;
        }
        public Profile Find(string id) {return Items.FirstOrDefault(p=>p.Id==id);}
        public Service Router(bool image) {
            var p=Find(image?Vision:Planning);
            return p==null?null:p.Resolve();
        }
        public Service Dictation() {
            var p=Find(Speech);return p==null?null:p.Resolve();
        }
        public void Remove(string id) {
            Items.RemoveAll(p=>p.Id==id);
            if(Planning==id)Planning=null;
            if(Vision==id)Vision=null;
            if(Speech==id)Speech=null;
        }
        public void Validate() {
            if(Version!=1 || Items==null || Items.Count>32)
                throw new Notice(Ui.Pick("配置不可用或超过 32 组。","Invalid settings or more than 32 profiles."));
            if(Options==null)throw new Notice(Ui.T("请检查模型设置。"));
            Options.Validate();
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ids=new HashSet<string>();
            foreach(var p in Items) {
                if(p==null || !Regex.IsMatch(p.Id??"","^[a-f0-9]{32}$") || !ids.Add(p.Id) ||
                   String.IsNullOrWhiteSpace(p.Name) || p.Name.Length>46 || Regex.IsMatch(p.Name,@"[\p{Cf}\p{Cc}]") ||
                   !names.Add(p.Name)) throw new Notice(Ui.Pick("请使用不重复的配置名称。","Use a unique profile name."));
                p.Resolve();
            }
            foreach(var id in new []{Planning,Vision}) {
                if(id!=null && (Find(id)==null||Find(id).Mode==Protocol.Transcription))
                    throw new Notice(Ui.Pick("请重新指定规划和视觉模型。","Check planning and vision assignments."));
            }
            if(Speech!=null && (Find(Speech)==null||Find(Speech).Mode!=Protocol.Transcription))
                throw new Notice(Ui.Pick("请重新指定语音听写。","Check the dictation assignment."));
        }
    }

    // No data is written until the user explicitly applies a persistent profile.
    // A second running copy must not overwrite a more recent revision.
    sealed class Vault
    {
        readonly string location;
        byte[] original;
        bool loaded;
        public Vault(string directory) {location=Path.Combine(directory,"private","profiles.bin");}
        static JavaScriptSerializer Json() {return new JavaScriptSerializer{MaxJsonLength=256000,RecursionLimit=10};}
        static Notice Unavailable() {return new Notice(Ui.Pick(
            "无法读取本机配置。请使用保存时的 Windows 账户，检查文件后重启。原文件未覆盖。",
            "Cannot read saved settings. Use the original Windows account and check the file. It was not overwritten."));}
        byte[] ReadBytes() {
            string dir=Path.GetDirectoryName(location);
            if(Directory.Exists(dir) && (File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw Unavailable();
            if(!File.Exists(location))return null;
            var file=new FileInfo(location);
            if(file.Length>524288 || file.Length==0 || (file.Attributes&FileAttributes.ReparsePoint)!=0)throw Unavailable();
            return File.ReadAllBytes(location);
        }
        public Profiles Load() {
            loaded=false;
            try {
                original=ReadBytes();
                var result=new Profiles();
                if(original!=null) {
                    byte[] plain=ProtectedData.Unprotect(original,null,DataProtectionScope.CurrentUser);
                    try {result=Json().Deserialize<Profiles>(Encoding.UTF8.GetString(plain));}
                    finally {Array.Clear(plain,0,plain.Length);}
                    result.Validate();
                    if(!result.Remember)result=new Profiles();
                }
                loaded=true;return result;
            } catch(Exception){throw Unavailable();}
        }
        public void Apply(Profiles book) {
            book.Validate();
            if(!book.Remember && (original==null||!loaded))return;
            if(!loaded)throw Unavailable();
            bool held=false;
            using(var mutex=new System.Threading.Mutex(false,@"Local\JixiangDesktopProfileWrite")) {
                try {
                    try {held=mutex.WaitOne(1500);} catch(System.Threading.AbandonedMutexException){held=true;}
                    if(!held)throw new IOException();
                    var now=ReadBytes();
                    if(!(now??new byte[0]).SequenceEqual(original??new byte[0]))
                        throw new Notice(Ui.Pick("另一窗口已修改配置。请重启后再编辑。","Settings changed in another window. Reopen the app before editing."));
                    byte[] clear=Encoding.UTF8.GetBytes(Json().Serialize(book.Remember?book:new Profiles()));
                    byte[] encrypted;
                    try {encrypted=ProtectedData.Protect(clear,null,DataProtectionScope.CurrentUser);}
                    finally {Array.Clear(clear,0,clear.Length);}
                    Directory.CreateDirectory(Path.GetDirectoryName(location));
                    string temp=location+"."+Guid.NewGuid().ToString("N")+".tmp";
                    using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                        file.Write(encrypted,0,encrypted.Length);file.Flush(true);
                    }
                    if(now==null)File.Move(temp,location);
                    else File.Replace(temp,location,null);
                    original=encrypted;
                } catch(Notice){throw;} catch(Exception) {
                    throw new Notice(Ui.Pick("未能保存配置，请检查程序目录的写入权限。","Settings not saved. Check write access to the app folder."));
                } finally {if(held)mutex.ReleaseMutex();}
            }
        }
    }
}
