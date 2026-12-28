using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using System.Security.Cryptography;

// GitHub authenticates the ZIP via the digest of the pinned repository asset.
// Read the seven known entries only. Never pass an archive path to the OS.
internal sealed class UpdateInstall {
    const string Mod="nativePC/HuntMusicMod/";
    internal static readonly string[] Files={
        Mod+"HuntMusicDesktop.exe",Mod+"README.txt",Mod+"联机说明.txt",
        "nativePC/plugins/CSharp/HuntMusicWorld.dll",Mod+"HuntMusicUpdater.exe",
        Mod+"HuntMusicPlayer.dll",Mod+"version.txt"
#if PRIVATE_TRIAL
        ,"nativePC/plugins/CSharp/Loader/SharpPluginLoader.runtimeconfig.json","弦月听风-启动检查.exe"
#endif
    };
#if PRIVATE_TRIAL
    // The one-time bridge accepts one exact, locally pinned 24-file Full ZIP.
    // No manually configured shared prerequisite can be overwritten.
    const int Config=7, Checker=8;
    const string OriginalConfig="39a02239b0a74d72dee75c2968e668605f316ad18a4d646143dd67dde8ac908c";
    static void Missing(string path){
        if(File.Exists(path)||Directory.Exists(path))throw new InvalidDataException();
    }
#endif
    internal static string Hash(byte[] bytes){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
    }
    static string Digest(string path){
        using(var sha=SHA256.Create())
        using(var file=File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant();
    }
    readonly string root,work,job,version;
    readonly string[] before=new string[Files.Length],after=new string[Files.Length];
    string Target(int i)=>Under(root,Files[i]);
    string New(int i)=>Under(job,"new/"+Files[i]);
    string Backup(int i)=>Under(job,"backup/"+Files[i]);
    string Journal=>Under(work,"pending.txt");
    internal static string Under(string root,string relative){
        string current=root;
        foreach(var part in relative.Split('/')){
            if(part==""||part=="."||part==".."||part.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                throw new InvalidDataException();
            current=Path.Combine(current,part);
            try{
                if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
        }
        return current;
    }
    static void Write(string path,byte[] bytes){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using(var dest=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
            dest.Write(bytes,0,bytes.Length);dest.Flush(true);
        }
    }
    internal static void Status(string work,string state,string version){
        var tmp=Under(work,Guid.NewGuid().ToString("N")+".tmp");
        Write(tmp,Encoding.ASCII.GetBytes(state+"|"+version));
        string dest=Under(work,"result.txt");
        if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
    }
    internal UpdateInstall(string directory,string target){
        root=Path.GetFullPath(directory);
        work=Under(root,".HuntMusicUpdates");
        job=Under(work,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));
        version=target;
    }
    internal void Stage(byte[] zip,string expected,string current){
        if(!UpdateSource.Newer(version,current)||
#if PRIVATE_TRIAL
           expected!=TrialPins.Full||
#else
           !UpdateSource.Stable(version)||
#endif
           zip==null||zip.Length>32*1024*1024||Hash(zip)!=expected)
            throw new InvalidDataException();
        if(File.Exists(Journal))throw new InvalidOperationException();
        if(File.ReadAllText(Target(6)).Trim()!=current)throw new InvalidDataException();
        var blobs=new byte[Files.Length][];
        long expanded=0;
        using(var archive=new ZipArchive(new MemoryStream(zip,false),ZipArchiveMode.Read)){
#if PRIVATE_TRIAL
            if(archive.Entries.Count!=24)throw new InvalidDataException();
#else
            if(archive.Entries.Count!=Files.Length)throw new InvalidDataException();
#endif
            foreach(var entry in archive.Entries){
                int i=Array.IndexOf(Files,entry.FullName);
#if PRIVATE_TRIAL
                // Other entries in the SHA-pinned archive are never extracted.
                if(i<0)continue;
#endif
                if(i<0||blobs[i]!=null||entry.Length<=0||entry.Length>16*1024*1024||
                   (expanded+=entry.Length)>40*1024*1024||((entry.ExternalAttributes>>16)&0xf000)==0xa000||
                   (entry.ExternalAttributes&0x400)!=0)throw new InvalidDataException();
                using(var input=entry.Open()){
                    var data=blobs[i]=new byte[(int)entry.Length];
                    for(int at=0;at<data.Length;){
                        int read=input.Read(data,at,data.Length-at);
                        if(read<=0)throw new InvalidDataException();
                        at+=read;
                    }
                    if(input.ReadByte()!=-1)throw new InvalidDataException();
                }
            }
        }
        if(Array.Exists(blobs,b=>b==null)||Encoding.ASCII.GetString(blobs[6]).Trim()!=version)throw new InvalidDataException();
#if PRIVATE_TRIAL
        Check(Target(Config),OriginalConfig);
        Missing(Target(Checker));
#endif
        for(int i=0;i<Files.Length;i++){
#if PRIVATE_TRIAL
            if(i!=Checker)
#endif
            before[i]=Digest(Target(i));
            after[i]=Hash(blobs[i]);
            string file=New(i);
            Write(file,blobs[i]);
#if PRIVATE_TRIAL
            if(i==Config)continue;
            if(i==Checker){
                if(FileVersionInfo.GetVersionInfo(file).ProductVersion!=version)throw new InvalidDataException();
                continue;
            }
#endif
            if(i==1||i==2||i==6)continue;
            if(AssemblyName.GetAssemblyName(file).Name!=Path.GetFileNameWithoutExtension(file))
                throw new InvalidDataException();
            if((i==4||i==5)&&FileVersionInfo.GetVersionInfo(file).ProductVersion!=version)
                throw new InvalidDataException();
        }
    }
    static void Check(string path,string expected){
        if(expected==null||Digest(path)!=expected)throw new InvalidDataException();
    }
    internal static void WaitForGame(Process game){
        game.WaitForExit();
    }
    static void Exclusive(string path){
        for(int attempt=0;;attempt++){
            try{
                using(File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                return;
            }catch(IOException e)when(attempt<20&&((e.HResult&65535)==32||(e.HResult&65535)==33)){
                Thread.Sleep(150);
            }
        }
    }
    internal static bool Restarted(){
        var matches=Process.GetProcessesByName("MonsterHunterWorld");
        foreach(var process in matches)process.Dispose();
        return matches.Length!=0;
    }
    internal void Apply(){
        int written=0;
        bool marked=false;
        try{
            // A mod manager may have redeployed the installation while we waited.
            // Abort before touching anything if a target changed or remains locked.
            for(int i=0;i<Files.Length;i++){
                Check(New(i),after[i]);
                string path=Target(i);
#if PRIVATE_TRIAL
                if(i==Checker){Missing(path);continue;}
#endif
                Exclusive(path);
                Check(path,before[i]);
                Write(Backup(i),File.ReadAllBytes(path));Check(Backup(i),before[i]);
            }
            var inventory=new StringBuilder();
            for(int i=0;i<Files.Length;i++)
                if(before[i]!=null)inventory.AppendLine(before[i]+"  "+Files[i]);
#if PRIVATE_TRIAL
            Write(Under(job,"added.sha256"),Encoding.UTF8.GetBytes(after[Checker]+"  "+Files[Checker]+"\r\n"));
#endif
            Write(Under(job,"backup.sha256"),Encoding.UTF8.GetBytes(inventory.ToString()));
            if(Restarted())throw new IOException("Game restarted");
            Write(Journal,Encoding.ASCII.GetBytes(Path.GetFileName(job)));
            marked=true;
            for(int i=0;i<Files.Length;i++){
                Check(New(i),after[i]);
#if PRIVATE_TRIAL
                if(i==Checker){
                    Missing(Target(i));
                    File.Move(New(i),Target(i));
                    written=i+1;
                }else
#endif
                {
                    Check(Target(i),before[i]);
                    written=i+1;
                    File.Replace(New(i),Target(i),null);
                }
                Check(Target(i),after[i]);
#if SOURCE_TEST
                AfterReplace?.Invoke(i);
#endif
            }
            for(int i=0;i<Files.Length;i++)Check(Target(i),after[i]);
            Status(work,"installed",version);
            File.Delete(Journal);marked=false;
        }catch{
            bool restored=true;
            for(int i=written-1;i>=0;i--){
                try{
                    string path=Target(i);
#if PRIVATE_TRIAL
                    if(i==Checker){
                        if(File.Exists(path)){Check(path,after[i]);File.Delete(path);}
                        Missing(path);continue;
                    }
#endif
                    if(File.Exists(path)){
                        if(Digest(path)==before[i])continue;
                        Check(path,after[i]);
                    }
                    Check(Backup(i),before[i]);
                    string restore=Under(job,"restore/"+Files[i]);
                    Write(restore,File.ReadAllBytes(Backup(i)));
                    if(File.Exists(path))File.Replace(restore,path,null);else File.Move(restore,path);
                    Check(path,before[i]);
                }catch{restored=false;}
            }
            if(marked&&restored){
                try{
                    for(int i=0;i<Files.Length;i++){
#if PRIVATE_TRIAL
                        if(i==Checker){Missing(Target(i));continue;}
#endif
                        Check(Target(i),before[i]);
                    }
                    File.Delete(Journal);
                }catch{restored=false;}
            }
            Status(work,restored?"rollback":"recovery",version);
            throw;
        }
    }
#if SOURCE_TEST
    internal Action<int> AfterReplace;
#endif
}
