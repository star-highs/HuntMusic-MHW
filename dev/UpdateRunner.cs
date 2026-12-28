using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;

internal static class UpdateRunner {
    static void Report(string state,string version="",int percent=0){
        Console.WriteLine(state+"|"+version+"|"+percent);
        Console.Out.Flush();
    }
    static int Main(string[] args){
        try{
            if(args.Length!=2||(args[0]!="check"&&args[0]!="install")||!int.TryParse(args[1],out var id))return 1;
            string root=Directory.GetCurrentDirectory();
            using(var game=Process.GetProcessById(id)){
                if(!string.Equals(game.MainModule.FileName,Path.Combine(root,"MonsterHunterWorld.exe"),StringComparison.OrdinalIgnoreCase))
                    return 1;
                return Run(root,game,args[0]=="install",ReleaseInfo.Current,Report);
            }
        }catch{return 1;}
    }
    internal static int Run(string root,Process game,bool install,string current,Action<string,string,int> post){
        string target="";
        int Fail(string state){post(state,target,0);return 1;}
        post("checking","",0);
        try{
            UpdateSource release=UpdateSource.Latest();
            target=release.Version;
            if(!UpdateSource.Newer(target,current)){post("latest",target,0);return 0;}
            if(!install){post("available",target,0);return 0;}
            string work=UpdateInstall.Under(root,".HuntMusicUpdates");
            Directory.CreateDirectory(work);
            FileStream guard;
            try{guard=File.Open(UpdateInstall.Under(work,"update.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
            catch(IOException){return Fail("busy");}
            using(guard){
                if(File.Exists(UpdateInstall.Under(work,"pending.txt")))return Fail("recovery");
                post("downloading",target,0);
                byte[] bytes;
                try{bytes=release.Download(p=>post("downloading",target,p));}
                catch(FileNotFoundException){return Fail("invalid");}
                catch(IOException){return Fail("network");}
                post("verifying",target,100);
                var plan=new UpdateInstall(root,target);
                plan.Stage(bytes,release.Sha256,current);
                UpdateInstall.Status(work,"scheduled",target);
                post("scheduled",target,100);
                // No output to the game's redirected pipe after this point.
                try{
                    UpdateInstall.WaitForGame(game);
                    if(UpdateInstall.Restarted()){
                        UpdateInstall.Status(work,"rollback",target);
                        return 1;
                    }
                    plan.Apply();return 0;
                }catch{return 1;}
            }
        }catch(FileNotFoundException){return Fail(target==""?"private":"error");}
        catch(UpdateSource.RateLimited){return Fail("limited");}
        catch(WebException){return Fail("network");}
        catch(Exception e)when(e is CryptographicException||e is BadImageFormatException||e is InvalidDataException){
            return Fail("invalid");
        }catch(IOException){return Fail(target==""?"network":"error");}
        catch{return Fail("error");}
    }
}
