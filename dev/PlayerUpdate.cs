using System;
using System.Diagnostics;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

internal partial class MusicSite {
    static readonly string updateMod=Path.GetDirectoryName(typeof(MusicSite).Assembly.Location);
    static readonly string updateRoot=Path.GetFullPath(Path.Combine(updateMod,@"..\.."));
    static readonly string updateWork=Path.Combine(updateRoot,".HuntMusicUpdates");
    static readonly object updateLock=new object();
    static bool updatePending;
    static string updateLine;
    static readonly Regex statusPattern=new Regex(@"\A(checking|downloading|verifying|scheduled|latest|available|error|private|busy|invalid|network|limited|recovery)\|([0-9.]{0,32}(?:-rc\.[0-9]{1,9})?)\|([0-9]{1,3})\z");
    static string PreviousUpdate(){
        try{
            if(File.Exists(Path.Combine(updateWork,"pending.txt")))return "recovery||0";
            var path=Path.Combine(updateWork,"result.txt");
            if(!File.Exists(path)||new FileInfo(path).Length>100)return "idle||0";
            var record=File.ReadAllText(path).Split('|');
            if(record.Length!=2||!Regex.IsMatch(record[1],@"\A[0-9.]{5,32}(?:-rc\.[0-9]{1,9})?\z"))return "idle||0";
            if(record[0]=="installed"){
                if(record[1]==ReleaseInfo.Current&&File.ReadAllText(Path.Combine(updateMod,"version.txt")).Trim()==record[1])
                    return "installed|"+record[1]+"|100";
                return "invalid|"+record[1]+"|0";
            }
            if(record[0]=="rollback"||record[0]=="recovery")return record[0]+"|"+record[1]+"|0";
            if(record[0]=="scheduled")return "error|"+record[1]+"|0";
        }catch{}
        return "idle||0";
    }
    void PostUpdate(string line){
        if(shutting33||IsDisposed||!html27)return;
        var bits=line.Split('|');
        SendPacket10(js.Serialize(new {update13=new {state=bits[0],version=bits[1],percent=int.Parse(bits[2])}}));
    }
    void UpdateCommand(string command){
        if(bindings==null||!bindings.Dialog||bindings.First||shutting33||IsDisposed)return;
        lock(updateLock){
            if(updateLine==null||!updatePending&&updateLine.StartsWith("busy|"))updateLine=PreviousUpdate();
            if(command=="update13:status"||updatePending||updateLine.StartsWith("scheduled|")||updateLine.StartsWith("recovery|")){
                PostUpdate(updateLine);return;
            }
            if(command!="update13:check"&&command!="update13:install")return;
            updatePending=true;updateLine="checking||0";
            PostUpdate(updateLine);
        }
        _=Task.Run(()=>StartUpdate(command=="update13:check"?"check":"install"));
    }
    void PublishUpdate(string line){
        lock(updateLock)updateLine=line;
        try{BeginInvoke((Action)(()=>PostUpdate(line)));}catch(InvalidOperationException){}
    }
    void StartUpdate(string verb){
        bool final=false;
        try{
            // The process started from the copy can upgrade its own installed executable.
            var file=Path.Combine(updateMod,"HuntMusicUpdater.exe");
            var cache=Path.Combine(Paths16.Base,"Updater");
            Directory.CreateDirectory(cache);
            if((File.GetAttributes(cache)&FileAttributes.ReparsePoint)!=0)throw new IOException();
            string helper=Path.Combine(cache,"HuntMusicUpdater-"+ReleaseInfo.HelperSha+".exe");
            if(File.Exists(helper)){
                if((File.GetAttributes(helper)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                using(var sha=SHA256.Create())
                using(var stream=File.OpenRead(helper)){
                    if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=ReleaseInfo.HelperSha)
                        helper=Path.Combine(cache,"HuntMusicUpdater-"+Guid.NewGuid().ToString("N")+".exe");
                }
            }
            if(!File.Exists(helper))File.Copy(file,helper);
            using(var stream=File.Open(helper,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var sha=SHA256.Create()){
                if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=ReleaseInfo.HelperSha){
                    PublishUpdate("invalid||0");final=true;return;
                }
                var info=new ProcessStartInfo(helper,verb+" "+Process.GetCurrentProcess().Id){
                    WorkingDirectory=updateRoot,UseShellExecute=false,CreateNoWindow=true,
                    RedirectStandardOutput=true,StandardOutputEncoding=Encoding.ASCII
                };
                using(var child=Process.Start(info)){
                    string line;
                    while((line=child.StandardOutput.ReadLine())!=null){
                        var m=statusPattern.Match(line);
                        if(!m.Success||int.Parse(m.Groups[3].Value)>100)break;
                        PublishUpdate(line);
                        string state=m.Groups[1].Value;
                        if(state!="checking"&&state!="downloading"&&state!="verifying"){final=true;break;}
                    }
                }
            }
        }catch{}
        finally{
            if(!final)PublishUpdate("error||0");
            lock(updateLock)updatePending=false;
        }
    }
}
