// Compile only with /define:SOURCE_TEST. No HTTP call uses a network connection.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

internal static class SourceTests {
    const string API="https://api.github.com/repos/star-highs/HuntMusic-MHW/releases/latest";
    const string Base="https://github.com/star-highs/HuntMusic-MHW/releases/";
    const string Name="HuntMusic-MHW-v1.4.0-Update.zip";
    const string Asset=Base+"download/v1.4.0/"+Name;
    const string CDN="https://release-assets.githubusercontent.com/github-production-release-asset/321/abc-def?sig=test";
    static int checks;
    static void Check(bool ok,string what){
        if(!ok)throw new Exception("Update source test failed "+what);
        checks++;
    }
    static void Reject<T>(Action run,string what)where T:Exception{
        try{run();}
        catch(T){checks++;return;}
        throw new Exception("Unexpected success "+what);
    }
    sealed class Broken:MemoryStream {
        public override int Read(byte[] data,int off,int length){throw new IOException("interrupted");}
    }
    static UpdateSource.Reply Data(byte[] bytes)=>new UpdateSource.Reply{
        Status=200,Length=bytes.Length,Body=new MemoryStream(bytes)
    };
    static UpdateSource.Reply Redirect(string url)=>new UpdateSource.Reply{Status=302,Location=url};
    static void Anonymous(HttpWebRequest req,string url){
        Check(req.RequestUri.AbsoluteUri==url&&!req.AllowAutoRedirect&&!req.UseDefaultCredentials&&
              req.Credentials==null&&req.CookieContainer==null&&req.Headers[HttpRequestHeader.Authorization]==null&&
              req.Timeout>0&&req.ReadWriteTimeout>0&&req.UserAgent!=null,"anonymous fixed request");
    }
    internal static void Run(){
        checks=0;
        try{
            Check(UpdateSource.Stable("1.4.0")&&UpdateSource.Newer("1.4.0","1.4.0-rc.1")&&
                  UpdateSource.Newer("1.10.0","1.9.9"),"numeric stable ordering");
            Check(!UpdateSource.Newer("1.4.0","1.4.0")&&!UpdateSource.Newer("1.3.11","1.4.0-rc.1")&&
                  !UpdateSource.Newer("1.4.0","1.4.1")&&!UpdateSource.Newer("1.4.0-rc.5","1.4.0-rc.1"),
                  "current, downgrade, prerelease");
            foreach(var bad in new[]{null,"","v1.4.0","1.2","1.4.0.0","1.4.0-beta","1.4.0+meta","1.04.0",
                                     "1.4.0\n","-1.4.0","1.4./x","1.4.０","1.4.1234567890123"})
                Check(!UpdateSource.Stable(bad)&&!UpdateSource.Newer("9.9.9",bad),"invalid version");
            var bytes=new byte[210000];
            bytes[0]=80;bytes[1]=75;bytes[2]=3;bytes[3]=4;
            string Hash(){
                using(var sha=SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
            }
            var asset=new Dictionary<string,object>{
                {"name",Name},{"state","uploaded"},{"browser_download_url",Asset},{"size",bytes.Length},{"digest","sha256:"+Hash()}
            };
            var release=new Dictionary<string,object>{
                {"tag_name","v1.4.0"},{"draft",false},{"prerelease",false},{"html_url",Base+"tag/v1.4.0"},
                {"assets",new object[]{new {name="Full.zip"},asset}}
            };
            void Api(){
                UpdateSource.Fixture=req=>{
                    Anonymous(req,API);
                    return Data(Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(release)));
                };
            }
            Api();
            var source=UpdateSource.Latest();
            Check(source.Version=="1.4.0"&&source.Sha256==Hash(),"exact update selected");
            void Invalid(Dictionary<string,object> map,string key,object value){
                var old=map[key];map[key]=value;
                Reject<InvalidDataException>(()=>UpdateSource.Latest(),key);
                map[key]=old;
            }
            Invalid(release,"draft",true);Invalid(release,"prerelease",true);Invalid(release,"draft","false");
            Invalid(release,"tag_name","v1.4.0-rc.1");Invalid(release,"html_url",Base.Replace("star-highs","other")+"tag/v1.4.0");
            Invalid(release,"assets",new object[]{asset,asset});Invalid(release,"assets",new object[]{});
            Invalid(asset,"state","starter");Invalid(asset,"size",0);Invalid(asset,"size","210000");
            Invalid(asset,"size",33554433);Invalid(asset,"digest",null);Invalid(asset,"digest","sha256:"+Hash()+"a");
            Invalid(asset,"digest","sha1:"+Hash());Invalid(asset,"name","HuntMusic-MHW-v1.4.0.zip");
            Invalid(asset,"browser_download_url",Asset.Replace("star-highs","other"));
            Invalid(asset,"browser_download_url",Asset+"?query=1");
            Invalid(asset,"browser_download_url",Asset.Replace("/v1.4.0/","/v1.5.0/"));
            UpdateSource.Fixture=req=>new UpdateSource.Reply{Status=404};
            Reject<FileNotFoundException>(()=>UpdateSource.Latest(),"private or no stable release");
            Reject<FileNotFoundException>(()=>source.Download(null),"missing asset");
            UpdateSource.Fixture=req=>new UpdateSource.Reply{Status=403};
            Reject<WebException>(()=>UpdateSource.Latest(),"forbidden");
            UpdateSource.Fixture=req=>new UpdateSource.Reply{Status=403,Exhausted=true};
            Reject<UpdateSource.RateLimited>(()=>UpdateSource.Latest(),"anonymous quota exhausted");
            UpdateSource.Fixture=req=>new UpdateSource.Reply{Status=429};
            Reject<UpdateSource.RateLimited>(()=>UpdateSource.Latest(),"rate limit");
            UpdateSource.Fixture=req=>throw new WebException("timeout",WebExceptionStatus.Timeout);
            Reject<WebException>(()=>UpdateSource.Latest(),"timeout");
            UpdateSource.Fixture=req=>Data(Encoding.UTF8.GetBytes("{broken"));
            Reject<InvalidDataException>(()=>UpdateSource.Latest(),"malformed JSON");
            UpdateSource.Fixture=req=>Data(new byte[1024*1024+1]);
            Reject<InvalidDataException>(()=>UpdateSource.Latest(),"oversized API body");
            UpdateSource.Fixture=req=>Redirect(CDN);
            Reject<InvalidDataException>(()=>UpdateSource.Latest(),"moved repository");
            Reject<InvalidDataException>(()=>source.Download(null),"redirect loop");
            foreach(var url in new[]{null,"/relative",API,Asset,CDN.Replace("https:","http:"),
                CDN.Replace("com/","com.evil.invalid/"),CDN.Replace("com/","com:8080/"),
                CDN.Replace("com/","com@evil.invalid/"),CDN.Replace("asset/","asset/../"),CDN+"#frag"}){
                UpdateSource.Fixture=req=>{Anonymous(req,Asset);return Redirect(url);};
                Reject<InvalidDataException>(()=>source.Download(null),"forbidden download redirect");
            }
            int step=0;
            UpdateSource.Fixture=req=>{
                if(step++==0){Anonymous(req,Asset);return Redirect(CDN);}
                Anonymous(req,CDN);
                return Data(bytes);
            };
            var progress=new List<int>();
            Check(source.Download(progress.Add).Length==bytes.Length&&progress.Count>=3&&
                  progress[progress.Count-1]==100&&step==2,"verified CDN download");
            for(int i=1;i<progress.Count;i++)Check(progress[i]>progress[i-1],"monotonic progress");
            UpdateSource.Fixture=req=>new UpdateSource.Reply{Status=200,Length=-1,Body=new Broken()};
            Reject<IOException>(()=>source.Download(null),"network interrupted");
            foreach(int length in new[]{bytes.Length-1,bytes.Length+1}){
                UpdateSource.Fixture=req=>new UpdateSource.Reply{Status=200,Length=-1,Body=new MemoryStream(new byte[length])};
                Reject<InvalidDataException>(()=>source.Download(null),"chunked size mismatch");
            }
            bytes[123]^=1;
            UpdateSource.Fixture=req=>Data(bytes);
            progress.Clear();
            Reject<CryptographicException>(()=>source.Download(progress.Add),"bad SHA-256");
            Check(!progress.Contains(100),"no success on corruption");
            bytes[0]=0;
            asset["digest"]="sha256:"+Hash();
            Api();
            source=UpdateSource.Latest();
            UpdateSource.Fixture=req=>Data(bytes);
            Reject<InvalidDataException>(()=>source.Download(null),"non-ZIP despite matching digest");
            Console.WriteLine("PASS release source, versions, redirects, interruptions and SHA-256 ("+checks+" checks)");
        }finally{UpdateSource.Fixture=null;}
    }
}
