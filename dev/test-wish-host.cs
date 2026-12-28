// Compile with PlayerWishes.cs and System.Web.Extensions, without WebView2.
// Only the host shell and the two WebView endpoints are fakes. No browser,
// installed profile, audio engine or network client is created.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.WinForms;

// Mimic ask/got as two separate service-local mailboxes. The keys must survive
// the round trip and the escaped query must remain a single field.
sealed class FakeBridge {
    public const string CloudRow="[\"123\",\"歌名\",\"歌手\",\"3:45\",false,\"\",\"open\"]";
    public const string VideoRow="[\"BV1xx411c7mD\",\"映像\",\"投稿者\",\"4:56\",false,\"\",\"\",1]";
    public bool Video,Fail;
    public int Requests;
    public string Query,Key,Sample;
    public Task<string> Run(string command){
        var f=command.Split(':');
        if(f.Length==4&&f[0]=="ask"&&f[2]=="find"&&Key==null){
            Requests++;
            Key=f[1]; Query=Uri.UnescapeDataString(f[3]);
            return Task.FromResult("true");
        }
        if(f.Length!=2||f[0]!="got"||f[1]!=Key)throw new Exception("Unexpected bridge command: "+command);
        Key=null;
        return Task.FromResult(Fail?"{\"why\":\"slow\"}":"{\"rows\":["+(Video?VideoRow:Sample??CloudRow)+"]}");
    }
}

namespace Microsoft.Web.WebView2.WinForms {
    sealed class WebView2 {
        public readonly FakeBridge Bridge=new FakeBridge();
        public Uri Source;
        public bool IsDisposed,Loaded;
        public Task<string> ExecuteScriptAsync(string script){
            var js=new JavaScriptSerializer();
            var origin=Source.GetLeftPart(UriPartial.Authority);
            string init="location.origin==="+js.Serialize(origin)+"?(window.__huntRun8=";
            string call="location.origin==="+js.Serialize(origin)+"?(window.__huntRun8?window.__huntRun8(";
            bool cold=script.StartsWith(init);
            if(!cold&&!Loaded)return Task.FromResult("\"init8\"");
            string prefix=cold?init+(Bridge.Video?"bili":"bridge")+")(":call;
            string suffix=cold?"):null":"):'init8'):null";
            if(IsDisposed||!script.StartsWith(prefix)||!script.EndsWith(suffix))
                throw new Exception("Wrong service, origin or script");
            Loaded=true;
            return Bridge.Run(js.Deserialize<string>(script.Substring(prefix.Length,script.Length-prefix.Length-suffix.Length)));
        }
    }
}

internal partial class MusicSite {
    bool bili,desktopKeys5,online=true,navigated=true,leaving;
    bool CanUse10=>online&&!desktopKeys5;
    string bridge=>bili?"bili":"bridge";
    int liveSerial;
    MusicSite second;
    readonly WebView2 web=new WebView2();
    readonly JavaScriptSerializer js=new JavaScriptSerializer();
    readonly List<string> replies=new List<string>();
    MusicSite Service10(string name){
        if((name=="bi")==bili)return this;
        if(second==null)second=new MusicSite{bili=!bili};
        return second;
    }
    Task EnsureLibrary10(){
        web.Bridge.Video=bili;
        if(web.Source==null)web.Source=new Uri(bili?"https://www.bilibili.com/robots.txt":"https://music.163.com/");
        return Task.CompletedTask;
    }
    void Post(string data)=>replies.Add(data);
    static void Check(bool ok,string label){
        if(!ok)throw new Exception(label);
        Console.WriteLine("PASS wish host "+label);
    }
    const string Query="夜明けと蛍 n-buna : 100% + # & \" '";
    Task Ask(int n,string source="")=>RequestWish(js.Serialize(new {n,source,query=Query}));
    void Expect(int n,string rows,string failed=""){
        if(replies.Count!=1)throw new Exception("Expected exactly one response for "+n);
        var packet=(IDictionary)((IDictionary)js.DeserializeObject(replies[0]))["wish9"];
        Check((int)packet["n"]==n&&js.Serialize(packet["rows"])=="["+rows+"]"&&
              js.Serialize(packet["failed"])=="["+failed+"]"&&searches==0,
              (bili?"Bilibili":"Cloud")+" library, response "+n);
        replies.Clear();
    }
    async Task Test(bool video){
        bili=web.Bridge.Video=video;
        await Ask(1);
        Expect(1,FakeBridge.CloudRow+","+FakeBridge.VideoRow);
        var alt=second.web;
        var cloud=video?alt.Bridge:web.Bridge;
        var bv=video?web.Bridge:alt.Bridge;
        Check(cloud.Query==Query&&bv.Query==Query&&liveSerial==2,"both endpoints received the intact query");
        Check(alt!=web&&alt.Loaded&&web.Loaded,"one bridge per account profile");
        await Ask(2,"cloud");
        Expect(2,FakeBridge.CloudRow);
        await Ask(3,"bili");
        Expect(3,FakeBridge.VideoRow);
        Check(second.web==alt&&cloud.Requests==2&&bv.Requests==2,"explicit source and companion reuse");
        var cases=(IList)js.DeserializeObject(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","wish-samples.json")));
        foreach(int i in new[]{0,2,4}){
            var example=(IDictionary)cases[i];
            string query=(string)example["query"];
            var rows=js.Serialize(example["rows"]);
            cloud.Sample=rows.Substring(1,rows.Length-2);
            await RequestWish(js.Serialize(new {n=10+i,query,source=""}));
            Expect(10+i,cloud.Sample+","+FakeBridge.VideoRow);
            Check(cloud.Query==query&&bv.Query==query,"real request and nested metadata "+query);
        }
        cloud.Sample=null;
        alt.Bridge.Fail=true;
        await Ask(4);
        Expect(4,video?FakeBridge.VideoRow:FakeBridge.CloudRow,video?"\"网易云\"":"\"B 站\"");
        var pending=Ask(5);
        wishEpoch++;alt.IsDisposed=true;
        await pending;
        Check(replies.Count==0&&searches==0&&alt.IsDisposed,"stale response dropped after closing the view");
        int before=liveSerial;
        desktopKeys5=true; await Ask(6); desktopKeys5=false;
        online=false; await Ask(7); online=true;
        await Ask(8,"invalid");
        Check(replies.Count==0&&liveSerial==before,"desktop, offline and unknown sources stay out");
        alt.IsDisposed=false;alt.Source=new Uri("https://example.invalid/");
        Check(await SourceView(!video)==null,"foreign origin rejected");
    }
    static async Task Main(){
        await new MusicSite().Test(false);
        await new MusicSite().Test(true);
    }
}
