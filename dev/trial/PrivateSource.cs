// Local rc.1 test overlay only. The regular builds use dev/UpdateSource.cs.
// This helper never accepts a URL, a command or an authentication parameter.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

internal sealed class UpdateSource {
    const string Current="1.4.0-rc.1",Target="1.4.0-rc.2",Tag="v"+Target;
    const string Repo="star-highs/HuntMusic-MHW";
    const string Endpoint="repos/"+Repo+"/releases/";
    const string Web="https://github.com/"+Repo+"/releases/";
    const string Filename="HuntMusic-MHW-"+Tag+"-Full.zip";
    const int MaxAsset=32*1024*1024,MaxMetadata=1024*1024;
    internal readonly string Version=Target,Sha256=TrialPins.Full;
    readonly string asset;
    readonly int size;

    UpdateSource(string asset,int size){this.asset=asset;this.size=size;}
    internal static bool Stable(string version)=>version==Target;
    internal static bool Newer(string remote,string current)=>remote==Target&&current==Current;
    internal sealed class RateLimited:WebException{}
    static void Require(bool ok){
        if(!ok)throw new InvalidDataException("Invalid trial release");
    }
    static string Digest(Stream input){
        using(var sha=SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
    }
    static object Field(Dictionary<string,object> map,string name){
        if(map==null||!map.TryGetValue(name,out var value))throw new InvalidDataException("Missing release field");
        return value;
    }
    static long Positive(object value){
        Require(value is long||value is int);
        long n=Convert.ToInt64(value);
        Require(n>0);return n;
    }
    internal static UpdateSource Latest(){
        var bytes=Read("tags/"+Tag,0,null);
        Dictionary<string,object> release;
        try{
            var parser=new JavaScriptSerializer{MaxJsonLength=MaxMetadata,RecursionLimit=32};
            release=parser.DeserializeObject(new UTF8Encoding(false,true).GetString(bytes)) as Dictionary<string,object>;
        }catch(Exception error)when(error is ArgumentException||error is InvalidOperationException||
                                     error is FormatException||error is OverflowException){
            throw new InvalidDataException("Invalid trial metadata");
        }
        Require(false.Equals(Field(release,"draft"))&&true.Equals(Field(release,"prerelease"))&&
                Field(release,"tag_name") as string==Tag&&Field(release,"html_url") as string==Web+"tag/"+Tag);
        var assets=Field(release,"assets") as object[];
        Require(assets!=null);
        UpdateSource chosen=null;
        foreach(var item in assets){
            var entry=item as Dictionary<string,object>;
            if(Field(entry,"name") as string!=Filename)continue;
            Require(chosen==null&&Field(entry,"state") as string=="uploaded");
            string asset="assets/"+Positive(Field(entry,"id")).ToString(CultureInfo.InvariantCulture);
            Require(Field(entry,"url") as string=="https://api.github.com/"+Endpoint+asset);
            Require(Field(entry,"browser_download_url") as string==Web+"download/"+Tag+"/"+Filename);
            Require(Field(entry,"digest") as string=="sha256:"+TrialPins.Full);
            long length=Positive(Field(entry,"size"));
            Require(length>=32&&length<=MaxAsset);
            chosen=new UpdateSource(asset,(int)length);
        }
        Require(chosen!=null);
        return chosen;
    }
    internal byte[] Download(Action<int> percent){
        byte[] bytes=Read(asset,size,percent);
        using(var input=new MemoryStream(bytes,false)){
            if(Digest(input)!=TrialPins.Full)throw new CryptographicException("Unexpected trial ZIP");
        }
        Require(bytes[0]=='P'&&bytes[1]=='K'&&bytes[2]==3&&bytes[3]==4);
        percent?.Invoke(100);
        return bytes;
    }

    static ProcessStartInfo Command(string cli,string endpoint,bool metadata){
        string accept=metadata?"application/vnd.github+json":"application/octet-stream";
        var info=new ProcessStartInfo(cli,"api --hostname github.com --method GET --header \"Accept: "+
            accept+"\" "+Endpoint+endpoint){
            WorkingDirectory=Environment.SystemDirectory,UseShellExecute=false,CreateNoWindow=true,
            WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=true,
            RedirectStandardOutput=true,RedirectStandardError=true
        };
        // Use the signed-in Windows profile. Ignore caller-supplied GH options,
        // custom CLI config paths, shell helpers and the game's search path.
        var env=info.EnvironmentVariables;
        env.Clear();
        foreach(string name in new[]{"SystemRoot","WINDIR","TEMP","TMP","HTTPS_PROXY","HTTP_PROXY","NO_PROXY"}){
            string value=Environment.GetEnvironmentVariable(name);
            if(!string.IsNullOrEmpty(value))env[name]=value;
        }
        env["USERPROFILE"]=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        env["APPDATA"]=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        env["LOCALAPPDATA"]=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        env["PATH"]=Environment.SystemDirectory;
        env["GH_HOST"]="github.com";
        env["GH_PROMPT_DISABLED"]="1";
        env["GH_NO_UPDATE_NOTIFIER"]="1";
        env["GH_NO_EXTENSION_UPDATE_NOTIFIER"]="1";
        env["GH_TELEMETRY"]="0";
        env["NO_COLOR"]="1";
        return info;
    }
    static byte[] Body(Stream output,int expected,Action<int> progress){
        int cap=expected==0?MaxMetadata:expected,used=0;
        var bytes=new byte[cap];
        while(used<cap){
            int count=output.Read(bytes,used,Math.Min(65536,cap-used));
            if(count==0)break;
            used+=count;
            progress?.Invoke((int)(99L*used/cap));
        }
        Require(used<cap||output.ReadByte()==-1);
        if(used<cap)Array.Resize(ref bytes,used);
        return bytes;
    }
    // Drain concurrently to prevent a pipe deadlock. Never copy stderr to
    // the game, logs or exception text, even on HTTP or authentication errors.
    static int ErrorStatus(Stream error){
        var prefix=new byte[4096];
        int used=0;
        while(used<prefix.Length){
            int count=error.Read(prefix,used,prefix.Length-used);
            if(count==0)break;
            used+=count;
        }
        if(used==prefix.Length)error.CopyTo(Stream.Null);
        string status=Encoding.ASCII.GetString(prefix,0,used);
        if(status.Contains("HTTP 429")||status.IndexOf("rate limit",StringComparison.OrdinalIgnoreCase)>=0)return 429;
        if(status.Contains("HTTP 404")||status.Contains("HTTP 401")||status.Contains("HTTP 403")||
            status.Contains("gh auth login"))return 404;
        return 0;
    }
    static byte[] Request(ProcessStartInfo info,int expected,Action<int> progress){
        int timeout=expected==0?20000:90000;
        var watch=Stopwatch.StartNew();
        int Left()=>Math.Max(0,timeout-(int)watch.ElapsedMilliseconds);
        using(var child=Process.Start(info)){
            try{
                child.StandardInput.Close();
                var output=child.StandardOutput.BaseStream;
                var error=child.StandardError.BaseStream;
                var stderr=Task.Run(()=>ErrorStatus(error));
                var stdout=Task.Run(()=>Body(output,expected,progress));
                if(Task.WaitAny(new Task[]{stdout},Left())<0)throw new WebException("GitHub CLI timeout",WebExceptionStatus.Timeout);
                var bytes=stdout.GetAwaiter().GetResult();
                if(!child.WaitForExit(Left())||Task.WaitAny(new Task[]{stderr},Left())<0)
                    throw new WebException("GitHub CLI timeout",WebExceptionStatus.Timeout);
                int code=stderr.GetAwaiter().GetResult();
                if(child.ExitCode!=0){
                    if(code==429)throw new RateLimited();
                    if(code==404)throw new FileNotFoundException("Private release unavailable");
                    throw new WebException("GitHub CLI request failed");
                }
                if(bytes.Length==0||bytes.Length<expected)throw new WebException("Incomplete GitHub response");
                Require(expected==0||bytes.Length==expected);
                return bytes;
            }finally{
                try{if(!child.HasExited){child.Kill();child.WaitForExit(3000);}}catch{}
            }
        }
    }
    static byte[] Read(string endpoint,int expected,Action<int> progress){
        string cli=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        Require(!string.IsNullOrEmpty(cli)&&Path.IsPathRooted(cli)&&!cli.StartsWith(@"\\",StringComparison.Ordinal));
        foreach(var segment in new[]{"Programs","GitHub CLI","bin","gh.exe"}){
            cli=Path.Combine(cli,segment);
            Require((File.GetAttributes(cli)&FileAttributes.ReparsePoint)==0);
        }
        // Hold a read-only share across verification and process creation.
        using(var exe=File.Open(cli,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(Digest(exe)!=TrialPins.Cli)throw new CryptographicException("Unexpected GitHub CLI");
            int last=-1;
            void Notify(int p){if(p>last){last=p;progress?.Invoke(p);}}
            for(int attempt=0;;attempt++){
                try{return Request(Command(cli,endpoint,expected==0),expected,Notify);}
                catch(WebException e)when(!(e is RateLimited)&&attempt<2){
                    Thread.Sleep(500*(attempt+1));
                }
            }
        }
    }
}
