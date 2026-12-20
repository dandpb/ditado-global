using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Runtime.InteropServices;
using System.Threading;

[assembly:System.Reflection.AssemblyTitle("Recuperacao do ditado global")]
[assembly:System.Reflection.AssemblyDescription("Recuperacao local do ditado do ChatGPT")]
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]

[DataContract]
sealed class Owner {
    [DataMember(Name="pid",IsRequired=true)] public int Id {get;set;}
    [DataMember(Name="token",IsRequired=true)] public string Token {get;set;}
    [DataMember(Name="priority",IsRequired=true)] public int Priority {get;set;}
    public DateTime Written,Created;
    public string Raw;
}

sealed class Guard {
    internal const string LockName="codex-global-dictation-window.lock";
    readonly string root, folder, log;
    readonly AutoResetEvent change=new AutoResetEvent(false);
    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    internal Guard(string parent,string logFile) {
        root=parent;
        folder=Path.Combine(root,LockName);
        log=logFile;
    }
    internal void Record(string message) {
        try {
            if(File.Exists(log) && new FileInfo(log).Length>65536)
                File.WriteAllText(log,"");
            File.AppendAllText(log,DateTimeOffset.Now.ToString("o")+" "+message+Environment.NewLine);
        } catch(IOException){} catch(UnauthorizedAccessException){}
    }
    Owner Read(){
        if(!Directory.Exists(folder))return null;
        var dir=new DirectoryInfo(folder);
        if((dir.Attributes&FileAttributes.ReparsePoint)!=0)return null;
        var entries=dir.GetFileSystemInfos();
        if(entries.Length!=1 || entries[0].Name!="owner.json" ||
            (entries[0].Attributes & (FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)return null;
        var file=(FileInfo)entries[0];
        if(file.Length<20 || file.Length>4096)return null;
        using(var fs=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.Read)) {
            if(fs.Length!=file.Length)return null;
            byte[] bytes=new BinaryReader(fs).ReadBytes((int)fs.Length);
            Owner o;
            try {
                using(var ms=new MemoryStream(bytes))
                    o=(Owner)new DataContractJsonSerializer(typeof(Owner)).ReadObject(ms);
            } catch(SerializationException){return null;} catch(System.Xml.XmlException){return null;}
            Guid id;
            if(o==null || o.Id<=4 || !Guid.TryParseExact(o.Token,"D",out id) || id==Guid.Empty)return null;
            o.Written=file.LastWriteTimeUtc;
            o.Created=dir.CreationTimeUtc;
            o.Raw=Convert.ToBase64String(bytes);
            return o;
        }
    }
    static string Obsolete(Owner o) {
        // Preserve even an unfamiliar executable if its lifetime could include the lock.
        if(o.Written>DateTime.UtcNow)return null;
        try {
            using(Process p=Process.GetProcessById(o.Id)){
                if(p.StartTime.ToUniversalTime()>o.Written.AddSeconds(1))return "PID reutilizado";
                if(p.HasExited)return "processo encerrado";
            }
        } catch(ArgumentException){return "PID ausente";}
          catch(InvalidOperationException){return null;}
          catch(System.ComponentModel.Win32Exception) {
            // Windows may hide the start time of a protected service.
            if((DateTime.UtcNow-o.Written).TotalMilliseconds>GetTickCount64()+120000.0)
                return "anterior ao inicio do Windows";
          }
        return null;
    }
    static bool Same(Owner x,Owner y){
        return x!=null && y!=null && x.Created==y.Created && x.Written==y.Written && x.Raw==y.Raw;
    }
    internal int Check(Action beforeConfirm){
        Owner o=Read();
        if(o==null)return 0;
        string reason=Obsolete(o);
        if(reason==null)return o.Id;
        if(beforeConfirm!=null)beforeConfirm();
        Thread.Sleep(220);
        if(Obsolete(o)==null)return -1;
        string dest=folder+".old-"+o.Id+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
        if(!Same(o,Read()))return -1;
        Directory.Move(folder,dest);
        Record("Registro arquivado: "+reason+" | "+Path.GetFileName(dest));
        return -1;
    }
    void Signal(object sender,EventArgs e){change.Set();}
    internal void Watch(WaitHandle stop){
        using(var watcher=new FileSystemWatcher(root,LockName)){
            watcher.NotifyFilter=NotifyFilters.DirectoryName;
            watcher.Created+=Signal;
            watcher.Deleted+=Signal;
            watcher.Renamed+=Signal;
            watcher.Error+=Signal;
            watcher.EnableRaisingEvents=true;
            Record("Iniciado");
            WaitHandle[] signals={stop,change};
            bool retry=true;
            while(!stop.WaitOne(0)){
                Process app=null;
                int ms=60000;
                try {
                    int id=Check(null);
                    if(id>0) {
                        app=Process.GetProcessById(id);
                        app.Exited+=Signal;
                        app.EnableRaisingEvents=true;
                        if(app.HasExited)ms=250;
                    } else if(id<0)ms=350;
                    else if(retry && Directory.Exists(folder))ms=800;
                } catch(IOException){ms=3000;}
                  catch(UnauthorizedAccessException){ms=10000;}
                  catch(ArgumentException){ms=1000;}
                  catch(InvalidOperationException){ms=1000;}
                  catch(System.ComponentModel.Win32Exception){ms=10000;}
                int result=WaitHandle.WaitAny(signals,ms);
                if(app!=null)app.Dispose();
                if(result==0)break;
                retry=result==1;
                if(retry)Thread.Sleep(90);
            }
        }
    }
    internal static int Main(string[] args){
        if(args.Length!=0)return 2;
        var guard=new Guard(Path.GetTempPath(),Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"atividade.log"));
        bool created;
        using(var single=new Mutex(true,@"Local\Daniel.DitadoGlobal.ChatGPT.v1",out created))
        using(var stop=new ManualResetEvent(false)){
            if(!created)return 0;
            try { guard.Watch(stop);return 0; }
            catch(Exception ex){guard.Record("Falha: "+ex.GetType().Name);return 1;}
        }
    }
}

