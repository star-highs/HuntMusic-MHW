using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;

class UpdateTests {
    const string Current="1.4.0-rc.2",Target="1.4.0";
    static readonly string[] Paths=UpdateInstall.Files;
    static readonly string[] Protected={
        "nativePC/plugins/CSharp/Loader/SharpPluginLoader.Core.dll","winmm.dll",
        "nativePC/plugins/OtherMod.dll","HuntMusicData/user/Hotkeys.ini","HuntMusicData/user/WebView/Cookies",
        "HuntMusicData/user/hud5.txt","HuntMusicData/user/lists.json",
        "HuntMusicData/user/smooth37.txt","nativePC/HuntMusicMod/quest-diagnostics.txt",
        "弦月听风-启动检查.exe","nativePC/plugins/CSharp/Loader/SharpPluginLoader.Bootstrapper.dll",
        "nativePC/plugins/CSharp/Loader/SharpPluginLoader.runtimeconfig.json",
        "nativePC/plugins/CSharp/Loader/Default.bin","nativePC/plugins/HuntMusicMain.dll"
    };
    static readonly string parent=Path.GetFullPath("test-"+Guid.NewGuid().ToString("N"));
    static string root;
    static string Work=>Path.Combine(root,".HuntMusicUpdates");
    static string FileAt(string f)=>Path.Combine(root,f);
    static void Check(bool ok,string what){
        if(!ok)throw new Exception(what);
        Console.WriteLine("PASS "+what);
    }
    static string Previous(string f)=>f==Paths[6]?Current:"original "+f;
    static bool Same(IEnumerable<string> files)=>files.All(f=>File.ReadAllText(FileAt(f))==Previous(f));
    static void Reset(){
        root=Path.Combine(parent,"游戏 目录 "+Guid.NewGuid().ToString("N"));
        foreach(var f in Paths.Concat(Protected)){
            Directory.CreateDirectory(Path.GetDirectoryName(FileAt(f)));
            File.WriteAllText(FileAt(f),Previous(f));
        }
    }
    static byte[] Zip(int index=-1,string badPath=null,string badValue=null){
        using(var stream=new MemoryStream()){
            using(var z=new ZipArchive(stream,ZipArchiveMode.Create,true)){
                for(int i=0;i<Paths.Length;i++){
                    var entry=z.CreateEntry(index==i&&badPath!=null?badPath:Paths[i]);
                    var data=index==i&&badValue!=null?Encoding.ASCII.GetBytes(badValue):
                        i==6?Encoding.ASCII.GetBytes(Target):i==1||i==2?Encoding.UTF8.GetBytes("新版说明"):
                        File.ReadAllBytes(Path.GetFileName(Paths[i]));
                    using(var dest=entry.Open())dest.Write(data,0,data.Length);
                }
            }
            return stream.ToArray();
        }
    }
    static void Fails(Action action,string what){
        try{action();}catch{Console.WriteLine("PASS rejected "+what);return;}
        throw new Exception("Not rejected "+what);
    }
    static void SetSource(byte[] zip,string hash=null){
        const string b="https://github.com/star-highs/HuntMusic-MHW/releases/";
        const string name="HuntMusic-MHW-v1.4.0-Update.zip";
        var meta=new {draft=false,prerelease=false,tag_name="v1.4.0",html_url=b+"tag/v1.4.0",
            assets=new[]{new {name,size=zip.Length,state="uploaded",digest="sha256:"+(hash??UpdateInstall.Hash(zip)),
                browser_download_url=b+"download/v1.4.0/"+name}}};
        var json=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(meta));
        UpdateSource.Fixture=req=>{
            byte[] bytes=req.RequestUri.Host=="api.github.com"?json:zip;
            return new UpdateSource.Reply{Status=200,Length=bytes.Length,Body=new MemoryStream(bytes,false)};
        };
    }
    static void Simulate(byte[] zip){
        var results=new List<string>();
        void Report(string state,string version,int percent){results.Add(state);}
        Reset();
        UpdateSource.Fixture=req=>new UpdateSource.Reply{Status=404};
        UpdateRunner.Run(root,null,true,Current,Report);
        Check(results.Last()=="private","private repository response");
        SetSource(zip);
        UpdateRunner.Run(root,null,false,Current,Report);
        Check(results.Last()=="available","manual check only");
        foreach(var current in new[]{Target,"1.4.1"}){
            UpdateRunner.Run(root,null,true,current,Report);
            Check(results.Last()=="latest","current and downgrade stay unchanged "+current);
        }
        SetSource(zip,new string('0',64));
        UpdateRunner.Run(root,null,true,Current,Report);
        Check(results.Last()=="invalid"&&Same(Paths),"corrupt download leaves old files");
        SetSource(zip);
        results.Clear();
        using(var game=Process.Start(new ProcessStartInfo(Path.GetFullPath("test-update.exe"),"wait"){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true
        }))
        using(var ready=new ManualResetEventSlim(false)){
            try{
                var worker=Task.Run(()=>UpdateRunner.Run(root,game,true,Current,(s,v,n)=>{
                    Report(s,v,n);if(s=="scheduled")ready.Set();
                }));
                Check(ready.Wait(15000)&&!worker.IsCompleted&&Same(Paths),"no replacement while process alive");
                string duplicate="";
                UpdateRunner.Run(root,game,true,Current,(s,v,n)=>duplicate=s);
                Check(duplicate=="busy","one pending installation");
                game.StandardInput.Close();
                Check(worker.Wait(15000)&&worker.Result==0&&results.Contains("verifying")&&results.Last()=="scheduled","download, verify and wait for real child exit");
            }finally{game.StandardInput.Close();}
        }
        using(var z=new ZipArchive(new MemoryStream(zip),ZipArchiveMode.Read)){
            foreach(var e in z.Entries){
                using(var data=new MemoryStream()){
                    using(var src=e.Open())src.CopyTo(data);
                    if(!data.ToArray().SequenceEqual(File.ReadAllBytes(FileAt(e.FullName))))throw new Exception(e.FullName);
                }
            }
        }
        string job=Directory.GetDirectories(Work).Single();
        Check(File.ReadAllText(Path.Combine(Work,"result.txt"))=="installed|"+Target&&
              !File.Exists(Path.Combine(Work,"pending.txt"))&&Same(Protected)&&
              Paths.All(f=>File.ReadAllText(Path.Combine(job,"backup",f))==Previous(f)),
              "all installed bytes, backup, version, accounts, shortcuts, playlist, shared loader and unrelated plugin");
    }
    static void Main(string[] args){
        if(args.Length>0&&args[0]=="wait"){Console.ReadLine();return;}
        SourceTests.Run();
        var zip=Zip();
        string hash=UpdateInstall.Hash(zip);
        UpdateInstall Stage(byte[] data){
            var t=new UpdateInstall(root,Target);
            t.Stage(data,UpdateInstall.Hash(data),Current);return t;
        }
        Reset();
        foreach(var bad in new[]{"../outside","/winmm.dll","nativePC\\plugins\\payload.dll",Paths[0],Protected[0],Protected[3],"nativePC/HuntMusicMod/version.txt:extra"})
            Fails(()=>Stage(Zip(1,bad)),bad);
        Fails(()=>Stage(Zip(6,null,"1.9.0")),"mismatched version");
        Fails(()=>Stage(Zip(4,null,"fake")),"invalid assembly");
        Fails(()=>new UpdateInstall(root,Target).Stage(zip,new string('0',64),Current),"untrusted archive");
        Fails(()=>new UpdateInstall(root,Target).Stage(zip,hash,"1.5.0"),"rollback attack");
        Check(Same(Paths)&&Same(Protected),"strict allowlist");
        Reset();
        var probe=Stage(zip);
        using(var locked=File.Open(FileAt(Paths[4]),FileMode.Open,FileAccess.Read,FileShare.None)){
            Fails(probe.Apply,"locked file");
        }
        Check(Same(Paths),"sharing violation does not partially install");
        Reset();probe=Stage(zip);
        File.AppendAllText(FileAt(Paths[1])," manager");
        Fails(probe.Apply,"redeployment while waiting");
        Check(File.ReadAllText(FileAt(Paths[1])).EndsWith(" manager")&&Same(Protected),"preserve new manager files");
        Reset();probe=Stage(zip);
        var staged=Path.Combine(Directory.GetDirectories(Work).Single(),"new",Paths[2]);
        File.AppendAllText(staged,"tamper");
        Fails(probe.Apply,"staged file changed");
        for(int fault=0;fault<7;fault++){
            Reset();probe=Stage(zip);
            probe.AfterReplace=i=>{if(i==fault)throw new IOException("fixture");};
            Fails(probe.Apply,"injected failure after "+(fault+1));
            Check(Same(Paths)&&Same(Protected)&&File.ReadAllText(Path.Combine(Work,"result.txt"))=="rollback|"+Target&&
                  !File.Exists(Path.Combine(Work,"pending.txt")),"reverse rollback "+(fault+1));
        }
        Reset();probe=Stage(zip);
        FileStream block=null;
        probe.AfterReplace=i=>{block=File.Open(FileAt(Paths[i]),FileMode.Open,FileAccess.Read,FileShare.None);throw new IOException();};
        try{Fails(probe.Apply,"locked rollback");}finally{block?.Dispose();}
        Check(File.Exists(Path.Combine(Work,"pending.txt"))&&File.ReadAllText(Path.Combine(Work,"result.txt"))=="recovery|"+Target&&Same(Protected),
              "incomplete recovery preserves journal and backup");
        Fails(()=>Stage(zip),"new write while recovery needed");
        Simulate(zip);
        if(args.Length>0&&!string.IsNullOrEmpty(args[0]))Simulate(File.ReadAllBytes(args[0]));
    }
}
