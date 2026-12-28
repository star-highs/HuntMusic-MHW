using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

internal static class BootLuaEngineTests
{
    static void Require(bool ok, string name)
    {
        if (!ok) throw new Exception("LuaEngine test failed: " + name);
    }

    internal static void Run()
    {
        string root = Path.GetFullPath("LuaEngine-test-" + Guid.NewGuid().ToString("N"));
        string plugins = Path.Combine(root, @"nativePC\plugins");
        string script = Path.Combine(root, @"Lua\Engine.lua");
        string entry = Path.Combine(plugins, "luaENGINE.DLL");
        string backup = Path.Combine(plugins, "backup");
        var created = new List<string>();
        void Write(string file)
        {
            File.WriteAllText(file, "private-test-content");
            created.Add(file);
        }
        string Scan(bool warning)
        {
            var issues = new List<string>();
            var text = new StringBuilder();
            BootLuaEngine.Scan(root, issues, text);
            string output = text.ToString() + String.Join("", issues);
            Require(!output.Contains(root) && !output.Contains("private-test") && !output.Contains("LuaEngineUI"), "privacy");
            Require(issues.Count == (warning ? 1 : 0), "warning count");
            if (warning) Require(issues[0].Contains("可能") && issues[0].Contains("备份") &&
                issues[0].Contains("停用") && issues[0].Contains("依赖"), "reversible advice");
            foreach (var file in created)
                Require(File.ReadAllText(file) == "private-test-content", "read only");
            return output;
        }
        Directory.CreateDirectory(root);
        try
        {
            Scan(false);
            Directory.CreateDirectory(backup);
            Directory.CreateDirectory(Path.GetDirectoryName(script));
            Write(entry);
            Require(Scan(true).Contains(@"nativePC\plugins\LuaEngine.dll"), "entry alone");
            File.Delete(entry);
            created.Remove(entry);
            Write(Path.Combine(root, "LuaEngine.dll"));
            Write(Path.Combine(plugins, @"backup\LuaEngine.dll"));
            Write(Path.Combine(plugins, "LuaEngineUI.dll"));
            Write(Path.Combine(plugins, "LuaEngineHelper.dll"));
            Write(Path.Combine(plugins, "LuaEngine.private-test.dll"));
            Scan(false);
            Write(script);
            Require(Scan(false).Contains("仅凭脚本"), "scripts alone");
            Write(entry + ".disabled");
            Write(entry + ".bak");
            Require(Scan(false).Contains("停用或备份"), "inactive backups");
            Write(Path.Combine(plugins, "LuaEngine.bak.dll"));
            Require(Scan(true).Contains("以 .dll 结尾"), "backup with DLL extension");
            Write(entry);
            string mixed = Scan(true);
            Require(mixed.Contains("未确认实际加载") && mixed.Contains("同时加载"), "mixed case, duplicate");
            Console.WriteLine("PASS LuaEngine entry, scripts, disabled backups, duplicate DLL, lookalikes, privacy and read-only");
        }
        finally
        {
            foreach (string file in created) File.Delete(file);
            foreach (string folder in new[] { backup, plugins, Path.GetDirectoryName(plugins), Path.GetDirectoryName(script), root })
                if (Directory.Exists(folder)) Directory.Delete(folder);
        }
    }
}
