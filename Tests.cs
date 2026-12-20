using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
class Tests {
    static string root, dir, owner;
    static int me=Process.GetCurrentProcess().Id;
    static void Assert(bool ok,string name){
        if(!ok)throw new Exception(name);
        Console.WriteLine("OK "+name);
    }
    static string Make(int id){
        Directory.CreateDirectory(dir);
        string body="{\"pid\":"+id+",\"priority\":0,\"token\":\""+Guid.NewGuid()+"\"}";
        File.WriteAllText(owner,body);
        return body;
    }
    static int Main(string[] args) {
        if(args.Length==1) {Thread.Sleep(2000);return 0;}
        root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"TesteDitado-"+Guid.NewGuid().ToString("N"))).FullName;
        dir=Path.Combine(root,Guard.LockName);
        owner=Path.Combine(dir,"owner.json");
        var log=Path.Combine(root,"atividade.log");
        var g=new Guard(root,log);
        try {
            Assert(g.Check(null)==0 && !Directory.Exists(dir),"sem registro");
            Directory.CreateDirectory(dir);
            Assert(g.Check(null)==0 && Directory.Exists(dir),"criacao em andamento");
            File.WriteAllText(owner,"{");
            Assert(g.Check(null)==0 && File.Exists(owner),"JSON incompleto");
            File.WriteAllText(owner,"{\"pid\":987654321,\"priority\":0,\"token\":\"x\"}");
            Assert(g.Check(null)==0 && File.Exists(owner),"formato desconhecido");
            var kept=Make(me);
            Assert(g.Check(null)==me && File.ReadAllText(owner)==kept,"processo vivo preservado");
            int missing=123456789;
            Make(missing);
            string extra=Path.Combine(dir,"extra");
            File.WriteAllText(extra,"abc");
            Assert(g.Check(null)==0 && File.Exists(extra),"estrutura inesperada");
            File.Delete(extra);
            g.Check(delegate{kept=Make(me);});
            Assert(File.ReadAllText(owner)==kept,"novo dono durante a verificacao");
            Make(missing);
            g.Check(delegate{Make(missing);});
            Assert(File.Exists(owner),"troca do identificador com mesmo PID");
            string orphan=Make(missing);
            g.Check(null);
            Assert(!Directory.Exists(dir) && File.ReadAllText(Directory.GetFiles(root,"owner.json",SearchOption.AllDirectories)[0])==orphan,"PID ausente e arquivo recuperavel");
            Make(me);
            File.SetLastWriteTimeUtc(owner,Process.GetCurrentProcess().StartTime.ToUniversalTime().AddMinutes(-10));
            g.Check(null);
            Assert(!Directory.Exists(dir) && Directory.GetDirectories(root).Length==2,"PID reutilizado com processo vivo");
            var stop=new ManualResetEvent(false);
            var th=new Thread(new ThreadStart(delegate{g.Watch(stop);}));
            th.IsBackground=true;
            th.Start();
            Thread.Sleep(300);
            var start=new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,"curto");
            start.CreateNoWindow=true;start.UseShellExecute=false;
            using(var p=Process.Start(start)){
                var data=Make(p.Id);
                Thread.Sleep(900);
                Assert(!p.HasExited && File.ReadAllText(owner)==data,"observador preserva dono ativo");
                p.WaitForExit();
                Assert(SpinWait.SpinUntil(delegate{return !Directory.Exists(dir);},4000),"recuperacao por evento de saida");
                Assert(!File.ReadAllText(log).Contains(data.Split('"')[7]),"registro sem identificadores privados");
            }
            Make(missing);
            Assert(SpinWait.SpinUntil(delegate{return !Directory.Exists(dir);},4000),"nova criacao apos uma recuperacao");
            stop.Set();
            Assert(th.Join(2000),"parada limpa");
            return 0;
        } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
        finally { if(Path.GetDirectoryName(root).TrimEnd('\\')==Path.GetTempPath().TrimEnd('\\') && Path.GetFileName(root).StartsWith("TesteDitado-"))Directory.Delete(root,true); }
    }
}

