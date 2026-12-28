using System;
using System.IO;
using System.Numerics;

internal static class WorldAspect13
{
    // Seed the layout once, while loading the plug-in. Use the native game's
    // directory even when the CLR's base directory is the loader's folder.
    internal static volatile float Ratio;
    internal static void Load()
    {
        Ratio = 0;
        try
        {
            string root = Path.GetDirectoryName(Environment.ProcessPath);
            string ini = Path.Combine(root, "graphics_option.ini");
            if (File.Exists(ini) && new FileInfo(ini).Length <= 65536)
                Ratio = Preference(File.ReadAllLines(ini));
        }
        catch (IOException) {}
        catch (UnauthorizedAccessException) {}
        catch (ArgumentException) {}
    }

    internal static float Preference(string[] lines)
    {
        bool graphics = false;
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.StartsWith("[", StringComparison.Ordinal))
            {
                graphics = line.Equals("[GraphicsOption]", StringComparison.OrdinalIgnoreCase);
                continue;
            }
            int split = line.IndexOf('=');
            if (!graphics || split < 0 ||
                !line.Substring(0, split).Trim().Equals("Aspect Ratio", StringComparison.OrdinalIgnoreCase)) continue;
            string value = line.Substring(split + 1).Trim();
            if (value.Equals("On", StringComparison.OrdinalIgnoreCase) || value == "21:9") return Aspect13.Wide;
            if (value.Equals("Off", StringComparison.OrdinalIgnoreCase) || value == "16:9") return Aspect13.Standard;
        }
        return 0;
    }

    // Reuse only the camera sample already accepted by WorldLyrics.OnUpdate.
    // No new camera reads while loading, during a quest reset or without lyrics.
    internal static void Observe(Matrix4x4 projection)
    {
        float ratio = Math.Abs(projection.M22 / projection.M11);
        if (Aspect13.Mode(ratio) != 0) Ratio = ratio;
    }

    internal static Vector2 Visible(Vector2 full, float ratio)
    {
        Aspect13.Fit(full.X, full.Y, ratio, out float w, out float h);
        return new Vector2(w, h);
    }
}
