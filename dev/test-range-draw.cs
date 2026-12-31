using System;
using System.Diagnostics;
using System.Numerics;
using System.Reflection;
using ImGuiNET;

// Companion to test-lyric-compat.ps1. Use the packaged ImGui renderer
// bindings, a default font and synthetic Frames, without a game or a GPU.
static class TestRangeDraw
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    const string LongText = "Alpha Beta Gamma Delta";
    const string Han = "山川日月风云花草树木东南西北左右天地晨光";
    const string HanLong = "A山川日月风云花草树木";
    const int Frames = 240, Repeats = 5;
    static readonly Vector2 Size = new Vector2(1920,1080);
    static readonly Matrix4x4 Projection = Matrix4x4.CreatePerspectiveFieldOfView(.94f,16f/9,1f,50000f);
    static object Get(object item, string field) => item.GetType().GetField(field, All).GetValue(item);
    static void Set(object item, string field, object value) => item.GetType().GetField(field, All).SetValue(item, value);
    static void Check(bool condition, string text) { if (!condition) throw new Exception(text); }
    delegate float Update(int key, Vector3 hunter, Matrix4x4 view, Matrix4x4 projection,
                          Vector2 size, float width, Vector4 hud, long stamp, double elapsed, int nextAt);

    static void CameraGrid(Assembly world)
    {
        var type = world.GetType("LineAnchor", true);
        var anchor = Activator.CreateInstance(type);
        var step = (Update)type.GetMethod("Update39", All).CreateDelegate(typeof(Update), anchor);
        var hunter = new Vector3(5167,895,5177);
        int count = 0;
        foreach (int tilt in new[]{-85,-75,-64,-45,-20,0,20,45,64,75,85})
        foreach (float fov in new[]{.56f,.85f,1.12f})
        foreach (int shoulder in new[]{-110,0,110})
        foreach (int distance in new[]{240,450,660})
        foreach (float scale in new[]{.6f,1f,1.6f})
        foreach (int width in new[]{5,15,28})
        {
            Set(anchor, "Scale", scale);
            var projection = Matrix4x4.CreatePerspectiveFieldOfView(fov,16f/9,1,50000);
            float pitch = tilt * MathF.PI / 180;
            var target = hunter + new Vector3(shoulder,125,0);
            var eye = target + distance * new Vector3(0,MathF.Sin(pitch),MathF.Cos(pitch));
            var view = Matrix4x4.CreateLookAt(eye,target,Vector3.UnitY);
            for (int i = 0; i < 12; ++i)
            {
                ++count;
                float opacity = step(count,hunter,view,projection,Size,width,default,count*2L*Stopwatch.Frequency,500,2100);
                if (opacity <= 0) throw new Exception($"Camera rejected: pitch={tilt}, fov={fov}, shoulder={shoulder}, distance={distance}, scale={scale}, width={width}");
            }
        }
        Console.WriteLine($"PASS {count} camera samples, pitch -85..85, narrow/wide views, shoulder offsets and scale");
    }

    sealed class Scene : IDisposable
    {
        readonly Type layer, frame, verse;
        readonly MethodInfo draw, select;
        readonly object host;
        readonly int mode;
        readonly string label;
        readonly double[] costs = new double[8 * Frames * Repeats];
        int samples, over, visible, moves;
        public Scene(Assembly asm, int mode, string label)
        {
            this.mode = mode;
            this.label = label;
            var world = asm.GetType("HuntMusic.WorldLyrics", true);
            host = Activator.CreateInstance(world);
            layer = world.GetNestedType("Layer26",BindingFlags.NonPublic);
            frame = world.GetNestedType("Frame",BindingFlags.NonPublic);
            verse = asm.GetType("VerseChannel+Verse", true);
            draw = layer.GetMethod("Draw",All);
            select = world.GetMethod("SelectLayer39",All);
        }
        public void Dispose() => ((IDisposable)Get(host,"hud5")).Dispose();

        object Line(int key, int prior, string text, string next, int gap, int style)
        {
            var line = Activator.CreateInstance(verse);
            Set(line,"key",key); Set(line,"prior",prior); Set(line,"play",true); Set(line,"smooth",mode > 0);
            if (mode == 2) { Set(line,"range",true); Set(line,"nextAt",gap); }
            var beats = new ushort[text.Length];
            for (int j = 0; j < beats.Length; ++j) beats[j] = (ushort)(j * gap / (beats.Length + 1));
            Set(line,"beats",beats); Set(line,"text",text); Set(line,"next",next);
            Set(line,"duration",gap+815L); Set(line,"fade",gap+35); Set(line,"voice",gap);
            Set(line,"classic",style == 2); Set(line,"ink",style == 3); Set(line,"accent",Math.Max(0,style-3));
            return line;
        }

        object[] Frame(object current, object line, Vector3 hunter, long stamp, int elapsed, bool reverse)
        {
            Set(line,"ticks",stamp); Set(line,"elapsed",(long)elapsed); Set(current,"line",line);
            var eye = hunter + new Vector3(0,175,450);
            var target = hunter + new Vector3(0,130,0);
            var view = Matrix4x4.CreateLookAt(eye,reverse ? 2 * eye - target : target,Vector3.UnitY);
            var f = Activator.CreateInstance(frame,new object[]{0,line,Vector3.Zero,-Vector3.UnitZ,hunter,view,Projection});
            return new object[]{f,stamp,default(Vector4)};
        }

        // Confirm that the expected character really contributed to the
        // draw list. Decorations alone can also generate nonzero vertices.
        static int GlyphAlpha(char letter)
        {
            var glyph = ImGui.GetFont().FindGlyph(letter);
            var uv = new Vector2(glyph.U0,glyph.V0);
            var vertices = ImGui.GetBackgroundDrawList().VtxBuffer;
            int max = 0;
            for (int i = 0; i < vertices.Size; ++i)
                if (vertices[i].uv == uv) max = Math.Max(max, (int)(vertices[i].col >> 24));
            return max;
        }

        public void PhraseChecks(bool chinese = false)
        {
            int shortLines = 0, turns = 0, minimum = 255, key = 100, vector = 0;
            string bookend = chinese ? HanLong : LongText;
            foreach (int fps in new[]{30,60,144})
            for (int style = 1; style <= 8; ++style)
            {
                // Hand-drawn strokes do not contain font texture UVs. For
                // these three themes include a different ASCII witness next
                // to each Han character and check the actual stroke data too.
                bool withInk = chinese && style >= 3 && style <= 5;
                string Short(int i) => !chinese ? ((char)('A'+i)).ToString()
                    : withInk ? Han[i].ToString()+(char)('A'+i) : Han[i].ToString();
                int previous = -1, peak = 0;
                bool firstVisible = false, beforeTurn = false, hidden = false, returned = false;
                object current = null, line = null;
                Vector3 group = default, last = default;
                long origin = Stopwatch.GetTimestamp();
                for (int i = 0; ; i++)
                {
                    int ms = (int)Math.Round(1000.0 * i / fps);
                    if (ms >= 8300) break;
                    int row = ms < 2800 ? 0 : ms < 5000 ? 1 + (ms-2800)/110 : 21;
                    int begin = row == 0 ? 0 : 2800 + (row-1)*110;
                    int gap = row == 0 ? 2800 : row == 21 ? 3300 : 110;
                    long stamp = origin + ms * Stopwatch.Frequency / 1000;
                    bool incoming = row != previous;
                    if (incoming)
                    {
                        Check(row == previous+1, "Skipped a line");
                        if (previous >= 1)
                        {
                            Check(peak >= 64, $"Peak glyph alpha {peak} in row {previous}, style={style}, fps={fps}");
                            minimum = Math.Min(minimum,peak);
                            shortLines++;
                        }
                        peak = 0;
                        previous = row;
                        ++key;
                        string text = row == 0 || row == 21 ? bookend : Short(row-1);
                        string next = row < 20 ? Short(row) : row == 20 ? bookend : "";
                        line = Line(key,row == 0 ? 0 : key-1,text,next,gap,style);
                        select.Invoke(host,new object[]{line,stamp});
                        current = Get(host,"now26");
                        Check(Get(host,"old26") == null, "Overlapping old text");
                    }
                    bool reverse = ms >= 5800 && ms < 6400;
                    ImGui.NewFrame();
                    draw.Invoke(current,Frame(current,line,default,stamp,ms-begin,reverse));
                    var point = (Vector3)Get(Get(current,"anchor"),"Point");
                    int vertices = ImGui.GetBackgroundDrawList().VtxBuffer.Size;
                    Check((double)Get(current,"elapsed25") == ms-begin, "Phrase clock changed");
                    if (row == 0 && GlyphAlpha('A') >= 64) firstVisible = true;
                    if (row >= 1 && row <= 20)
                    {
                        if (row == 1 && incoming) group = point;
                        if (point != group)
                            throw new Exception($"Consecutive ultra-short phrases changed position style={style}, fps={fps}, row={row}, elapsed={ms-begin}, from={group}, to={point}, width={Get(current,"width")}");
                        if (incoming && withInk)
                        {
                            var slots = (Array)Get(current,"glyphs");
                            if (Get(slots.GetValue(0),"hand") != null) ++vector;
                        }
                        char expected = chinese && !withInk ? Han[row-1] : (char)('A'+row-1);
                        peak = Math.Max(peak, GlyphAlpha(expected));
                    }
                    if (row == 21)
                    {
                        if (incoming) last = point;
                        Check(point == last, "A turn moved the world point");
                        if (ms < 5800 && GlyphAlpha('A') >= 64) beforeTurn = true;
                        if (reverse) { Check(vertices == 0, "Behind-camera drawing"); hidden = true; }
                        if (ms >= 6400 && ms < 7100 && GlyphAlpha('A') >= 64) returned = true;
                    }
                    ImGui.EndFrame();
                }
                Check(firstVisible && beforeTurn && hidden && returned, "Long line visibility or camera return");
                turns++;
            }
            if (chinese)
            {
                Check(vector > 0, "No CJK stroke data selected");
                Console.WriteLine($"PASS {shortLines} CJK phrases, {vector} with stroke data, minimum peak character or ink-witness alpha {minimum}/255, {turns} camera returns");
            }
            else Console.WriteLine($"PASS {shortLines} ultra-short 110 ms phrases, minimum peak glyph alpha {minimum}/255, {turns} long/short/long runs with camera away and back");
        }

        public void Measure(int batch)
        {
            for (int style = 1; style <= 8; ++style)
            {
                var current = Activator.CreateInstance(layer,new object[]{host});
                var line = Line(style+100*(batch+5),0,LongText,"Next phrase",4000,style);
                long now = Stopwatch.GetTimestamp();
                Vector3 last = default;
                for (int j = 0; j < Frames; ++j)
                {
                    int ms = (int)Math.Round(j*1000.0/60);
                    var h = new Vector3(MathF.Sin(j*.02f)*12,0,ms*.258f);
                    var args = Frame(current,line,h,now+ms*Stopwatch.Frequency/1000,ms,false);
                    ImGui.NewFrame();
                    long t0 = Stopwatch.GetTimestamp();
                    draw.Invoke(current,args);
                    long ticks = Stopwatch.GetTimestamp()-t0;
                    if (batch >= 0)
                    {
                        double micros = ticks * 1e6 / Stopwatch.Frequency;
                        costs[samples++] = micros;
                        if (micros > 33333.3) ++over;
                        if (ImGui.GetBackgroundDrawList().VtxBuffer.Size > 0) ++visible;
                        if (mode == 2)
                        {
                            Vector3 p = (Vector3)Get(Get(current,"anchor"),"Point");
                            if (j > 0 && p != last) ++moves;
                            last = p;
                        }
                    }
                    ImGui.EndFrame();
                }
            }
        }
        public void Summary()
        {
            Array.Sort(costs);
            Console.WriteLine(FormattableString.Invariant($"{label},{samples},{visible},{moves},{costs[samples/2]:F3},{costs[(int)(.95*samples)]:F3},{costs[(int)(.99*samples)]:F3},{costs[samples-1]:F3},{over}"));
        }
    }

    public static unsafe void Chinese(Assembly world, string file)
    {
        // Build a small atlas from a local font in a separate context. The
        // file stays on this machine. No font data is packaged or exported.
        ushort[] intervals = new ushort[3+2*Han.Length];
        intervals[0] = 32; intervals[1] = 126;
        var sorted = Han.ToCharArray();
        Array.Sort(sorted);
        for (int i = 0; i < sorted.Length; ++i) intervals[2+2*i] = intervals[3+2*i] = sorted[i];
        fixed (ushort* ranges = intervals)
        {
            var ctx = ImGui.CreateContext();
            try
            {
                var io = ImGui.GetIO();
                io.NativePtr->IniFilename = null;
                var font = io.Fonts.AddFontFromFileTTF(file, 40, default, (IntPtr)ranges);
                Check(font.NativePtr != null && io.Fonts.Build(), "CJK font setup");
                foreach (char c in Han)
                    Check(font.FindGlyphNoFallback(c).NativePtr != null, "Missing glyph "+c);
                io.DisplaySize = Size;
                using var range = new Scene(world,2,"chinese");
                range.PhraseChecks(true);
            }
            finally { ImGui.DestroyContext(ctx); }
        }
    }

    public static unsafe void Run(Assembly oldWorld, Assembly world, bool measure)
    {
        CameraGrid(world);
        var ctx = ImGui.CreateContext();
        try
        {
            var io = ImGui.GetIO();
            io.NativePtr->IniFilename = null;
            io.Fonts.AddFontDefault();
            Check(io.Fonts.Build(), "Font setup");
            io.DisplaySize = Size;
            using var range = new Scene(world,2,"current-range");
            range.PhraseChecks();
            if (!measure) return;
            using var oldFixed = new Scene(oldWorld,0,"140-fixed");
            using var fixedPoint = new Scene(world,0,"current-fixed");
            using var oldSmooth = new Scene(oldWorld,1,"140-smooth");
            using var smooth = new Scene(world,1,"current-smooth");
            var variants = new[]{oldFixed,fixedPoint,oldSmooth,smooth,range};
            for (int trial = -2; trial < Repeats; ++trial)
                for (int i = 0; i < variants.Length; ++i)
                    variants[(i + trial + variants.Length) % variants.Length].Measure(trial);
            Console.WriteLine("variant,count,visible,range_moves,p50_us,p95_us,p99_us,max_us,over_33_3_ms");
            foreach (var variant in variants) variant.Summary();
        }
        finally { ImGui.DestroyContext(ctx); }
    }
}
