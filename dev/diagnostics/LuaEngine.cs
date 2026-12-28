using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

// LuaEngine's installation instructions identify nativePC\plugins\LuaEngine.dll
// as the entry point. Lua\Engine.lua and Lua\modules alone are not a plugin.
// https://www.nexusmods.com/monsterhunterworld/mods/6934
// https://github.com/HalcyonAlcedo/LuaEngine
internal static class BootLuaEngine
{
    const string Plugins = @"nativePC\plugins";
    const string Entry = "LuaEngine.dll";
    static readonly string[] BackupSuffixes = { ".bak", ".old", ".disabled", ".off", ".backup", ".disable" };

    // Inspect names only. Never load a plugin, open scripts or list unrelated mods
    // in the report. A file on disk cannot establish what ran during a crash.
    internal static void Scan(string root, List<string> issues, StringBuilder text)
    {
        bool entry = false, backup = false, renamedDll = false;
        try
        {
            foreach (var path in Directory.EnumerateFiles(Path.Combine(root, Plugins), "LuaEngine*", SearchOption.TopDirectoryOnly))
            {
                string name = Path.GetFileName(path);
                if (name.Equals(Entry, StringComparison.OrdinalIgnoreCase)) entry = true;
                foreach (string suffix in BackupSuffixes)
                {
                    if (name.Equals(Entry + suffix, StringComparison.OrdinalIgnoreCase)) backup = true;
                    if (name.Equals("LuaEngine" + suffix + ".dll", StringComparison.OrdinalIgnoreCase)) renamedDll = true;
                }
            }
        }
        catch (DirectoryNotFoundException) {}
        catch (Exception e) when (e is UnauthorizedAccessException || e is IOException || e is System.Security.SecurityException)
        {
            text.AppendLine(@"LuaEngine  无法完整检查 nativePC\plugins，请手动核对 LuaEngine.dll。");
            if (!entry && !renamedDll) return;
        }

        if (entry || renamedDll)
        {
            var found = entry ? @"发现 nativePC\plugins\LuaEngine.dll" : @"nativePC\plugins 中有疑似 LuaEngine 备份仍以 .dll 结尾";
            text.AppendLine("LuaEngine  " + found + "（按文件名识别，未确认实际加载）。");
            if (entry && renamedDll) text.AppendLine("  另有疑似 LuaEngine 备份仍以 .dll 结尾，可能被同时加载。");
            issues.Add(found + "，存在启动冲突的可能。退出游戏，备份后用管理器暂时停用 LuaEngine 及依赖它的模组，再启动对照。手动安装时可将相关插件移到游戏目录外保留，勿删除脚本。");
        }
        else if (backup)
            text.AppendLine("LuaEngine  仅发现停用或备份文件，未见标准入口 DLL。");
        else if (File.Exists(Path.Combine(root, @"Lua\Engine.lua")))
            text.AppendLine(@"LuaEngine  发现 Lua\Engine.lua，未见标准入口 DLL，仅凭脚本无法判断启用状态。");
        else
            text.AppendLine(@"LuaEngine  未见标准入口 nativePC\plugins\LuaEngine.dll。");
    }
}
