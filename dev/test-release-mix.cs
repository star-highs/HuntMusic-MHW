// Load only the SHA-pinned, shipped v1.4.0 updater from a disposable copy.
// Byte-array load allows the real updater itself to be one of the seven targets.
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;

internal static class UpgradeProbe
{
    static void Main(string[] args)
    {
        if (Process.GetProcessesByName("MonsterHunterWorld").Length != 0)
            throw new Exception("Close the game before testing updates");
        string home=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string root=Path.Combine(home,"游戏 folder");
        if(!File.Exists(Path.Combine(root,"test-only.fixture")))throw new Exception("Disposable test only");
        string dir=Path.Combine(root,"nativePC","HuntMusicMod");
        var updater=File.ReadAllBytes(Path.Combine(dir,"HuntMusicUpdater.exe"));
        var package=File.ReadAllBytes(args[0]);
        var type=Assembly.Load(updater).GetType("UpdateInstall",true);
        const BindingFlags instance=BindingFlags.NonPublic|BindingFlags.Instance;
        var names=(string[])type.GetField("Files",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
        if(names.Length!=7)throw new Exception("Wrong updater");
        var target=Activator.CreateInstance(type,instance,null,new object[]{root,args[1]},null);
        string digest;
        using(var sha=SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(package)).Replace("-","").ToLowerInvariant();
        try
        {
            type.GetMethod("Stage",instance).Invoke(target,new object[]{package,digest,"1.4.0"});
        }
        catch(TargetInvocationException ex) when(ex.InnerException is InvalidDataException && args[2]=="reject")
        {
            Console.WriteLine("PASS packaged v1.4.0 updater rejected "+args[1]);
            return;
        }
        if(args[2]!="apply")throw new Exception("Unexpected acceptance");
        var before=names.Select(n=>File.ReadAllBytes(Path.Combine(root,n))).ToArray();
        type.GetMethod("Apply",instance).Invoke(target,null);
        var work=Path.Combine(root,".HuntMusicUpdates");
        var backup=Path.Combine(Directory.GetDirectories(work).Single(),"backup");
        for(int n=0;n<7;n++)
            if(!before[n].SequenceEqual(File.ReadAllBytes(Path.Combine(backup,names[n]))))
                throw new Exception("Missing backup "+names[n]);
        if(File.Exists(Path.Combine(work,"pending.txt"))||
            File.ReadAllText(Path.Combine(work,"result.txt"))!="installed|"+args[1])
            throw new Exception("Unfinished upgrade");
        Console.WriteLine("PASS packaged v1.4.0 updater installed offline "+args[1]+" fixture, seven original backups");
    }
}
