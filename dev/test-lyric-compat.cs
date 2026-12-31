using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;

// Load by bytes so both versions can coexist despite identical assembly
// identities. Nothing is copied into the installation or the build output.
static class TestLyricCompat
{
    const string Original140 = "804FDDE6D6A8B1F7655BE492E0D9E9516079769587FF4578E0C49BC5BACD4036";

    static Assembly Read(ZipArchive archive, string name)
    {
        using var source = archive.GetEntry(name).Open();
        using var bytes = new MemoryStream();
        source.CopyTo(bytes);
        return Assembly.Load(bytes.ToArray());
    }

    static IDisposable Channel(Type type) =>
        (IDisposable)Activator.CreateInstance(type, new object[]{Environment.ProcessId});

    static void Exchange(Type source, Type destination, bool newPlayer, bool newWorld, int mode, int accent, int key)
    {
        using var writer = Channel(source);
        using var reader = Channel(destination);
        int atlas = 800 + key;
        object[] fields = {
            key, "Wave", 120L, 1800L, true, true, new ushort[]{0,150,300,450},
            false, false, "Next", key-1, 1020, 900, accent, atlas, "Test.png", mode != 0
        };
        if (newPlayer)
        {
            Array.Resize(ref fields, 19);
            fields[17] = mode == 2;
            fields[18] = mode == 2 ? 1000 : 0;
        }
        void Check(bool valid, string name)
        {
            if (!valid) throw new Exception($"{name}, new Player={newPlayer}, new World={newWorld}, mode={mode}, accent={accent}");
        }
        source.GetMethod("Publish").Invoke(writer, fields);
        var verse = destination.GetNestedType("Verse");
        object[] input = {Activator.CreateInstance(verse)};
        Check((bool)destination.GetMethod("Read").Invoke(reader, input), "read");
        object Get(string field) => verse.GetField(field).GetValue(input[0]);
        Check((string)Get("text") == "Wave" && (string)Get("next") == "Next" &&
              (string)Get("path") == "Test.png" && (int)Get("atlas") == atlas, "text and font");
        Check((int)Get("prior") == key-1 && (int)Get("key") == key && (long)Get("elapsed") == 120 &&
              (long)Get("duration") == 1800 && (int)Get("voice") == 900 && (int)Get("fade") == 1020 &&
              (bool)Get("play") && ((ushort[])Get("beats"))[3] == 450, "timing");
        Check((int)Get("accent") == accent && (bool)Get("smooth") == (mode != 0), "theme and legacy follow");
        if (newWorld)
            Check((bool)Get("range") == (mode == 2) && (int)Get("nextAt") == (mode == 2 ? 1000 : 0), "range onset");
        bool loaded() => (bool)source.GetMethod("Loaded").Invoke(writer, new object[]{atlas});
        Check(!loaded(), "no stale acknowledgement");
        destination.GetMethod("Acknowledge").Invoke(reader, new object[]{atlas});
        Check(loaded(), "font acknowledgement");
    }

    static int Main(string[] args)
    {
        try { Run(args); return 0; }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.GetBaseException().Message);
            return 1;
        }
    }

    static void Run(string[] args)
    {
        if (args.Length < 3) throw new ArgumentException("Expected v1.4.0 Full, current Player and World");
        using var stream = File.OpenRead(args[0]);
        if (Convert.ToHexString(SHA256.HashData(stream)) != Original140)
            throw new InvalidDataException("Expected the original v1.4.0 Full ZIP. SHA-256 mismatch.");
        stream.Position = 0;
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var oldPlayer = Read(archive, "nativePC/HuntMusicMod/HuntMusicPlayer.dll");
        var oldWorld = Read(archive, "nativePC/plugins/CSharp/HuntMusicWorld.dll");
        var player = Assembly.Load(File.ReadAllBytes(args[1]));
        var world = Assembly.Load(File.ReadAllBytes(args[2]));
        Type Pipe(Assembly asm) => asm.GetType("VerseChannel", true);
        // Keep the mapping alive so an old writer can leave a previous range
        // packet's extra word in place. Its flags must make that word inert.
        using var keep = Channel(Pipe(world));
        int count = 0;
        foreach (var src in new[]{player,oldPlayer})
        foreach (var dst in new[]{oldWorld,world})
        for (int mode = 0; mode <= (src == player ? 2 : 1); ++mode)
        for (int accent = 0; accent < 6; ++accent)
            Exchange(Pipe(src), Pipe(dst), src == player, dst == world, mode, accent, 30 + ++count);
        Console.WriteLine($"PASS {count} real DLL exchanges, v1.4.0 Full and current build, all four reader/writer pairs");
        TestRangeDraw.Run(oldWorld, world, args.Length > 3 && args[3] == "--measure");
        int font = Array.IndexOf(args, "--cjk");
        if (font >= 3) TestRangeDraw.Chinese(world, args[font+1]);
    }
}
