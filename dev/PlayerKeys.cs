using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Diagnostics;

// The panel timer runs on the same STA as the local WebView. Never register
// global shortcuts. Keep the previous physical state when focus changes.
internal sealed class PlayerKeys {
    internal static readonly string[] Names={"Menu","Previous","Next","VolumeUp","VolumeDown"};
    internal static readonly string[] Defaults={"Home","Ctrl+Alt+Left","Ctrl+Alt+Right","Ctrl+Alt+Up","Ctrl+Alt+Down"};
    static readonly Dictionary<string,int> Codes=BuildCodes();
    static Dictionary<string,int> BuildCodes(){
        var map=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        foreach(var key in new[]{"Home","End","PageUp","PageDown","Insert","Delete","Left","Right","Up","Down","Space","Back","Pause","Scroll","NumLock","Apps","Add","Subtract","Multiply","Divide","Decimal"})
            map.Add(key,(int)Enum.Parse(typeof(Keys),key));
        map.Add("Comma",188);map.Add("Period",190);map.Add("Backquote",192);
        map.Add("Minus",189);map.Add("Equal",187);map.Add("BracketLeft",219);map.Add("BracketRight",221);
        for(int i=0;i<26;i++)map.Add(((char)('A'+i)).ToString(),65+i);
        for(int i=0;i<10;i++){map.Add(i.ToString(),48+i);map.Add("NumPad"+i,96+i);}
        // VK_F8 belongs to the game's view mode. Never poll it, even in chords.
        for(int i=0;i<24;i++)if(i!=7)map.Add("F"+(i+1),112+i);
        return map;
    }
    internal readonly string[] Labels=new string[5];
    readonly int[] masks=new int[5],codes=new int[5];
    readonly bool[] held=new bool[5];
    internal bool First=true,Dialog,Typing;
    internal string Error="";
    internal bool Opened;
    readonly string path;
    internal PlayerKeys(){
        Configure(Defaults);
        try{
            path=Path.Combine(Paths16.Base,"Hotkeys.ini");
            if(!File.Exists(path))return;
            if(new FileInfo(path).Length>8192)throw new FormatException();
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var values=(string[])Defaults.Clone();
            foreach(var row in File.ReadAllLines(path)){
                string line=row.Trim();
                if(line==""||line.StartsWith("#")||line.StartsWith(";"))continue;
                int at=line.IndexOf('=');
                if(at<1)throw new FormatException();
                string name=line.Substring(0,at).Trim();
                int index=Array.FindIndex(Names,k=>k.Equals(name,StringComparison.OrdinalIgnoreCase));
                if(index<0||!seen.Add(name))throw new FormatException();
                values[index]=line.Substring(at+1).Trim();
            }
            if(!seen.Contains("Menu"))throw new FormatException();
            Configure(values);First=false;
        }catch{Error="Hotkeys.ini 无效或无法读取，已临时恢复默认键。保存后重写。";}
    }
    static int ParseKey(string value,out int mask,out string label){
        string[] parts=value.Split('+');
        mask=0;
        for(int j=0;j<parts.Length-1;j++){
            var m=parts[j].Trim().ToUpperInvariant();
            int bit=m=="CTRL"?1:m=="ALT"?2:m=="SHIFT"?4:0;
            if(bit==0||(mask&bit)!=0)throw new FormatException();
            mask|=bit;
        }
        string name=parts[parts.Length-1].Trim();
        if(!Codes.TryGetValue(name,out var code)||(mask==3&&(code==72||code==188||code==190||code==46))
           ||((mask&2)!=0&&code==115))throw new FormatException();
        label=((mask&1)!=0?"Ctrl+":"")+((mask&2)!=0?"Alt+":"")+((mask&4)!=0?"Shift+":"")+name;
        return code;
    }
    void Configure(string[] values,bool save=false){
        if(values.Length!=5)throw new FormatException();
        int[] vk=new int[5],mods=new int[5];
        var labels=new string[5];
        var seen=new HashSet<int>();
        for(int i=0;i<5;i++){
            vk[i]=ParseKey(values[i],out mods[i],out labels[i]);
            if(!seen.Add(vk[i]+mods[i]*256))throw new FormatException();
        }
        if(save){
            var file=new StringBuilder("# MHW · 退出游戏后编辑，重启生效。删除此文件可重新选择快捷键。\r\n"+
                "# Ctrl / Alt / Shift + F1-F7、F9-F24、A-Z、0-9、Home、End、Insert、Delete、PageUp、PageDown、Left、Right、Up、Down、NumPad0-9 等\r\n"+
                "# F8 留给游戏观赏模式，不接受含 F8 的组合。\r\n"+
                "# 保留 Ctrl+Alt+H、Ctrl+Alt+Comma 和 Ctrl+Alt+Period。组合键不能重复。\r\n");
            for(int i=0;i<5;i++)file.AppendLine(Names[i]+"="+labels[i]);
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(temp,file.ToString(),new UTF8Encoding(true));
                if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
            }finally{if(File.Exists(temp))File.Delete(temp);}
            First=false;Error="";
            for(int i=0;i<5;i++)held[i]=true;
        }
        Array.Copy(vk,codes,5);Array.Copy(mods,masks,5);Array.Copy(labels,Labels,5);
    }
    internal string Save(string value){
        if(value.Length>160)return "快捷键过长";
        try{Configure(value.Split('|'),true);return "";}
        catch(FormatException){return "请检查重复、保留或不支持的按键";}
        catch{return "未能写入 Hotkeys.ini，原设置仍然有效";}
    }
    internal bool ShouldOpen(bool focus,bool ready,bool visible){
        if(!First||Opened||!focus||!ready||visible)return false;
        Opened=true;return true;
    }
    internal string Poll(ControlKeys hot,Func<int,bool> down,bool focus,int mask,long ms){
        bool enabled=focus&&!Dialog&&!Typing;
        int bits=0;
        for(int i=0;i<5;i++){
            bool physical=down(codes[i]);
            if(!physical)held[i]=false;
            else if(!enabled||mask!=masks[i]||i>0&&hot.Desktop)held[i]=true;
            else if(!held[i])bits|=1<<i;
        }
        return hot.Step(enabled,(bits&1)!=0,true,(bits&2)!=0,(bits&4)!=0,(bits&8)!=0,(bits&16)!=0,ms);
    }
}

internal partial class MusicSite {
    internal PlayerKeys bindings;
    bool deferLogin13;
    internal void KeyMessage(string cmd){
        if(bindings==null)return;
        if(cmd=="keys:typing"){bindings.Typing=true;return;}
        if(cmd=="keys:end"){bindings.Typing=false;return;}
        if(cmd=="keys:close"){
            bindings.Dialog=false;bindings.Typing=false;
            if(deferLogin13){deferLogin13=false;Catalog10.View(true);}
            return;
        }
        if(cmd=="keys:open")bindings.Dialog=true;
        string problem=bindings.Error;
        bool saved=false;
        if(cmd.StartsWith("keys:save:")&&bindings.Dialog){
            problem=bindings.Save(cmd.Substring(10));
            saved=problem=="";
        }
        SendPacket10(js.Serialize(new {keys13=new {first=bindings.First,values=bindings.Labels,defaults=PlayerKeys.Defaults,problem,saved}}));
    }
}
