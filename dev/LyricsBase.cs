using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Permissions;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using ImGuiNET;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Entities;
using SharpPluginLoader.Core.Rendering;
using SharpPluginLoader.Core.View;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
[assembly: AssemblyVersion("0.0.0.0")]
[module: UnverifiableCode]

internal sealed class VerseChannel : IDisposable
{
	public struct Verse
	{
		public ushort[] beats;

		public string path;

		public int atlas;

		public int key;

		public int prior;

		public int fade;

		public int voice;

		public int accent;

		public string text;

		public string next;

		public long elapsed;

		public long duration;

		public long ticks;

		public bool play;
        public bool smooth;
        public bool range;
        public int nextAt;

		public bool ink;

		public bool classic;
	}

	private readonly MemoryMappedFile file;

	private readonly MemoryMappedViewAccessor data;

	private int published;

	private string oldPath;

	public static long Now => Stopwatch.GetTimestamp();

	public bool Ready
	{
		get
		{
			long num = Now - data.ReadInt64(0L);
			if (num >= 0)
			{
				return num < Stopwatch.Frequency * 2;
			}
			return false;
		}
	}

	public VerseChannel(int id)
	{
		file = MemoryMappedFile.CreateOrOpen("Local\\HuntMusic.World.18." + id, 4096L);
		data = file.CreateViewAccessor(0L, 4096L);
	}

	public void Dispose()
	{
		data.Dispose();
		file.Dispose();
	}

	public void Heartbeat()
	{
		data.Write(0L, Now);
	}

	public static string Letters(string s, string next)
	{
		HashSet<char> hashSet = new HashSet<char>();
		StringBuilder stringBuilder = new StringBuilder();
		string text = s + next + "…";
		foreach (char c in text)
		{
			if (!char.IsWhiteSpace(c) && !char.IsControl(c) && !char.IsSurrogate(c) && hashSet.Add(c) && stringBuilder.Length < 480)
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	public void Acknowledge(int id)
	{
		data.Write(3280L, id);
	}

	public bool Loaded(int id)
	{
		if (id != 0)
		{
			return data.ReadInt32(3280L) == id;
		}
		return false;
	}

	public void Publish(int key, string text, long elapsed, long duration, bool play, bool visible, ushort[] beats = null, bool ink = false, bool classic = false, string next = "", int prior = 0, int fade = 0, int voice = 0, int accent = 0, int atlas = 0, string path = "")
	{
		int num = (data.ReadInt32(8L) & -2) + 1;
		data.Write(8L, num);
		Thread.MemoryBarrier();
		if (key != published)
		{
			byte[] array = Encoding.UTF8.GetBytes(text);
			if (array.Length > 1152)
			{
				array = new byte[0];
			}
			int num2 = ((beats != null && beats.Length == text.Length && text.Length <= 240) ? beats.Length : 0);
			if (num2 > 0)
			{
				data.WriteArray(1280L, beats, 0, num2);
			}
			byte[] array2 = Encoding.UTF8.GetBytes(next ?? "");
			if (array2.Length > 1152)
			{
				array2 = new byte[0];
			}
			data.Write(52L, array2.Length);
			if (array2.Length != 0)
			{
				data.WriteArray(2048L, array2, 0, array2.Length);
			}
			data.Write(48L, num2);
			data.WriteArray(64L, array, 0, array.Length);
			data.Write(12L, array.Length);
			published = key;
		}
		if (oldPath != path)
		{
			byte[] array3 = Encoding.UTF8.GetBytes(path);
			if (array3.Length > 768)
			{
				array3 = new byte[0];
			}
			if (array3.Length != 0)
			{
				data.WriteArray(3300L, array3, 0, array3.Length);
			}
			data.Write(3288L, array3.Length);
			oldPath = path;
		}
		data.Write(3284L, atlas);
		data.Write(16L, key);
		data.Write(20L, (int)((visible ? 1u : 0u) | (uint)(play ? 2 : 0) | (uint)(ink ? 4 : 0) | (uint)(classic ? 8 : 0)) | ((accent & 3) << 4) | ((accent & 4) << 5));
		data.Write(3264L, prior);
		data.Write(3268L, fade);
		data.Write(3272L, voice);
		data.Write(24L, Now);
		data.Write(32L, elapsed);
		data.Write(40L, duration);
		Thread.MemoryBarrier();
		data.Write(8L, num + 1);
	}

	public bool Read(ref Verse last)
	{
		int num = data.ReadInt32(8L);
		if ((num & 1) != 0)
		{
			if (last.key != 0)
			{
				return Now - last.ticks < Stopwatch.Frequency / 10;
			}
			return false;
		}
		Thread.MemoryBarrier();
		int num2 = data.ReadInt32(20L);
		if ((num2 & 1) == 0)
		{
			return false;
		}
		Verse verse = new Verse
		{
			accent = ((num2 >> 4) & 3) | ((num2 >> 5) & 4),
			prior = data.ReadInt32(3264L),
			fade = data.ReadInt32(3268L),
			voice = data.ReadInt32(3272L),
			key = data.ReadInt32(16L),
			play = ((num2 & 2) != 0),
            smooth = (num2 & 64)!=0,
            range = (num2 & 0x100)!=0,
            nextAt = (num2 & 0x100)!=0 ? data.ReadInt32(3276L) : 0,
			ink = ((num2 & 4) != 0),
			classic = ((num2 & 8) != 0),
			ticks = data.ReadInt64(24L),
			elapsed = data.ReadInt64(32L),
			duration = data.ReadInt64(40L)
		};
        if ((uint)verse.nextAt > 62000u) verse.nextAt = 0;
		verse.atlas = data.ReadInt32(3284L);
		if (verse.atlas != 0)
		{
			if (last.atlas == verse.atlas)
			{
				verse.path = last.path;
			}
			else
			{
				int num3 = data.ReadInt32(3288L);
				if (num3 <= 0 || num3 > 768)
				{
					verse.atlas = 0;
				}
				else
				{
					byte[] array = new byte[num3];
					data.ReadArray(3300L, array, 0, num3);
					verse.path = Encoding.UTF8.GetString(array);
				}
			}
		}
		long num4 = Now - verse.ticks;
		if (verse.key == 0 || num4 < 0 || num4 > Stopwatch.Frequency || verse.elapsed < 0 || verse.duration <= 0 || verse.duration > 62000 || verse.elapsed >= verse.duration)
		{
			return false;
		}
		if (verse.key != last.key || last.text == null)
		{
			int num5 = data.ReadInt32(12L);
			if (num5 <= 0 || num5 > 1152)
			{
				return false;
			}
			byte[] array2 = new byte[num5];
			data.ReadArray(64L, array2, 0, num5);
			verse.text = Encoding.UTF8.GetString(array2);
			int num6 = data.ReadInt32(48L);
			int num7 = data.ReadInt32(52L);
			if (num7 < 0 || num7 > 1152)
			{
				return false;
			}
			verse.next = "";
			if (num7 > 0)
			{
				byte[] array3 = new byte[num7];
				data.ReadArray(2048L, array3, 0, num7);
				verse.next = Encoding.UTF8.GetString(array3);
			}
			if (num6 > 0 && num6 <= 240 && num6 == verse.text.Length)
			{
				verse.beats = new ushort[num6];
				data.ReadArray(1280L, verse.beats, 0, num6);
			}
		}
		else
		{
			verse.text = last.text;
			verse.next = last.next;
			verse.beats = last.beats;
		}
		Thread.MemoryBarrier();
		if (data.ReadInt32(8L) != num)
		{
			if (last.key != 0)
			{
				return Now - last.ticks < Stopwatch.Frequency / 10;
			}
			return false;
		}
		last = verse;
		return true;
	}
}
internal sealed partial class LineAnchor
{
	public readonly partial struct Plane
	{
		private readonly Vector4 p;

		private readonly Vector4 x;

		private readonly Vector4 y;

		private readonly Vector2 half;

		private readonly Vector2 offset;

		private readonly float natural;

		public Plane(LineAnchor anchor, Matrix4x4 matrix, Vector2 size, Vector2 offset = default(Vector2), float width = 0f)
		{
			this.offset = offset;
			half = size * 0.5f;
			p = Vector4.Transform(new Vector4(anchor.Point, 1f), matrix);
			x = Vector4.Transform(new Vector4(anchor.Right, 0f), matrix);
			y = Vector4.Transform(new Vector4(anchor.Down, 0f), matrix);
			natural = 0f;
			if (p.W > 1f && size.X > 0f && size.Y > 0f)
			{
				float num = Math.Min(size.Y, size.X * 0.64f);
				float val = ((width > 0f) ? width : anchor.FitWidth);
				float num2 = new Vector2((y.X - y.W * p.X / p.W) * half.X, (y.Y - y.W * p.Y / p.W) * half.Y).Length() / p.W;
				natural = num2 / num;
				if (float.IsFinite(num2) && num2 > 0.001f)
				{
					float num3 = Math.Min(0.0235f * num, size.X * 0.54f / Math.Max(1f, val));
					float num4 = num3 * 0.18f;
					float num5 = Math.Clamp((num2 - num3 + num4) / (2f * num4), 0f, 1f);
					float val2 = ((num2 < num3 + num4) ? (num3 + num4 * num5 * num5) : num2);
					float num6 = Math.Min(Math.Min(num * 0.046f, size.X * 0.62f / Math.Max(1f, val)), val2) / num2;
					// Scale the entire plane, including the placement and follow bounds. Keep an
					// indivisible timed word within the same width limit as a normal page.
					if (anchor.Scale != 1f)
					{
						num6 = Math.Min(num6 * anchor.Scale, size.X * 0.62f / Math.Max(1f, val) / num2);
					}
					x *= num6;
					y *= num6;
				}
			}
			if ((x.X * p.W - p.X * x.W) * (y.Y * p.W - p.Y * y.W) > (x.Y * p.W - p.Y * x.W) * (y.X * p.W - p.X * y.W))
			{
				x = -x;
			}
		}

		public Vector2 Map(float u, float v)
		{
			Vector4 vector = p + x * u + y * v;
			return offset + new Vector2(1f + vector.X / vector.W, 1f - vector.Y / vector.W) * half;
		}

		public Vector4 Bounds26(float width, Vector2 size)
		{
			Vector2 vector = new Vector2(float.PositiveInfinity);
			Vector2 value = -vector;
			for (int i = 0; i < 4; i++)
			{
				Vector2 value2 = Map((width * 0.5f + 1.38f) * (float)(((i & 1) != 0) ? 1 : (-1)), ((i & 2) == 0) ? (-1.72f) : 1.48f) / size;
				vector = Vector2.Min(vector, value2);
				value = Vector2.Max(value, value2);
			}
			return new Vector4(vector.X, vector.Y, value.X, value.Y);
		}

		public bool Fits(float width, bool lower = false)
		{
			for (int i = 0; i < 4; i++)
			{
				Vector4 vector = p + x * ((width * 0.5f + 1.15f) * (float)(((i & 1) != 0) ? 1 : (-1))) + y * (((i & 2) == 0) ? (-1.25f) : 1.25f);
				if (!(vector.W > 120f) || !(vector.Z >= 0f) || !(vector.Z <= vector.W) || !(Math.Abs(vector.X) < 0.86f * vector.W) || !(vector.Y < 0.76f * vector.W) || !(vector.Y > (lower ? (-0.695f) : (-0.47f)) * vector.W))
				{
					return false;
				}
			}
			return true;
		}

		public float Opacity(float width, out float em)
		{
			em = 0f;
			float num = Math.Abs(x.W) * (width * 0.5f + 1.15f) + Math.Abs(y.W) * 1.25f;
			if (!(p.W > num + 32f) || !(p.Z >= 0f) || !(p.Z <= p.W) || !(Math.Abs(p.X) < 1.8f * p.W) || !(Math.Abs(p.Y) < 1.28f * p.W))
			{
				return 0f;
			}
			Vector2 vector = Map(0f, 0f);
			Vector2 vector2 = Map(1f, 0f) - vector;
			Vector2 vector3 = Map(0f, 1f) - vector;
			em = vector3.Length();
			float num2 = vector2.X * vector3.Y - vector2.Y * vector3.X;
			if (!float.IsFinite(num2) || !float.IsFinite(em) || em < 3f || num2 <= 0f)
			{
				return 0f;
			}
			return Ease((p.W - num - 32f) / 85f) * Ease((natural - 0.0015f) / 0.0018f) * Ease((0.08f - natural) / 0.022f) * Ease((num2 / (em * em) - 0.13f) / 0.29f);
		}
	}

	public Vector3 Point;

	public Vector3 Right;

	public Vector3 Down;

	public int Key;

	public float Bow;

	public float FitWidth;

	internal float Scale = 1f;

	public int Theme;

	private static readonly uint session29 = (uint)Random.Shared.Next();

	public bool Low26;

	public static float Ease(float t)
	{
		t = Math.Clamp(t, 0f, 1f);
		return t * t * (3f - 2f * t);
	}

	public static bool Touch26(Vector4 a, Vector4 b)
	{
		if (b.Z > b.X && b.W > b.Y && a.X < b.Z + 0.014f && a.Z > b.X - 0.014f && a.Y < b.W + 0.016f)
		{
			return a.W > b.Y - 0.016f;
		}
		return false;
	}

	private bool following;
    private long motionAt;
    private Vector3 seedRight,seedDown,previousForward;
    private Vector2 seedPosition,seedHunter,display,velocity,drift,lean,leanRate;
    private float seedZ,seedDistance,depth,depthRate,baseLens,zoom,zoomRate;

    // Analytic critically damped step. The result is independent of the render frame rate.
    private static float Spring(float value,ref float speed,float target,float seconds,float dt)
    {
        float w=2f/seconds, d=value-target, j=speed+w*d, e=MathF.Exp(-w*dt);
        float step=(d+j*dt)*e;
        speed=(speed-w*j*dt)*e;
        if(d*step<0){speed=0;return target;}
        return target+step;
    }
    private static float Quiet(float x,float radius) => MathF.CopySign(Math.Max(0f,MathF.Abs(x)-radius),x);
    private static Vector2 Screen(Vector3 p,Matrix4x4 proj)
    {
        var v=Vector4.Transform(new Vector4(p,1),proj);
        return new Vector2(.5f+.5f*v.X/v.W,.5f-.5f*v.Y/v.W);
    }
    private static Vector3 AtDepth(Vector2 pos,float z,Matrix4x4 p)
    {
        float w=z*p.M34+p.M44;
        return new Vector3(((2*pos.X-1)*w-z*p.M31-p.M41)/p.M11,
            ((1-2*pos.Y)*w-z*p.M32-p.M42)/p.M22,z);
    }
    public bool Update37(int key, Vector3 hunter, Vector3 facing, Matrix4x4 view, Matrix4x4 proj,
        Vector2 size,float width,Vector4 avoid,bool follow,long stamp)
    {
        if(!float.IsFinite(hunter.LengthSquared())||size.X<250||size.Y<180)return false;
        if(Key!=key||key==0){
            if(!Place(key,hunter,facing,view,proj,size,width,avoid))return false;
            following=false;
        }
        if(!follow){following=false;return true;}
        if(!Matrix4x4.Invert(view,out var world)||Math.Abs(proj.M11)<.001f||Math.Abs(proj.M22)<.001f)return false;
        var chest=Vector3.Transform(hunter+110f*Vector3.UnitY,view);
        Vector2 hunterUV=chest.Z*proj.M34+proj.M44>40f?Screen(chest,proj):new Vector2(.5f,.6f);
        hunterUV=Vector2.Clamp(hunterUV,new Vector2(.12f),new Vector2(.88f));
        Vector3 forward=Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ,world));
        if(!float.IsFinite(forward.LengthSquared()+chest.LengthSquared()))return false;
        if(!following){
            var center=Vector3.Transform(Point,view);
            if(center.Z*proj.M34+proj.M44<115f){
                Key=0;if(!Place(key,hunter,facing,view,proj,size,width,avoid))return false;
                center=Vector3.Transform(Point,view);
            }
            seedZ=depth=center.Z;seedDistance=chest.Z;
            baseLens=MathF.Abs(proj.M22);zoom=1f;
            seedRight=Vector3.TransformNormal(Right,view);
            seedDown=Vector3.TransformNormal(Down,view);
            display=seedPosition=Screen(center,proj);
            seedHunter=hunterUV; motionAt=stamp; previousForward=forward;
            velocity=drift=lean=leanRate=Vector2.Zero;
            depthRate=zoomRate=0; following=true;
        }
        float dt=Math.Clamp((float)(stamp-motionAt)/Stopwatch.Frequency,0,.1f);
        bool snap=Vector3.Dot(previousForward,forward)<-.15f || stamp-motionAt>Stopwatch.Frequency/2;
        motionAt=stamp;
        // Small changes of heading cancel. Sustained pans carry a little parallax.
        Vector3 turn=Vector3.TransformNormal(previousForward,view);
        previousForward=forward;
        drift=snap?Vector2.Zero:Vector2.Clamp(drift*MathF.Exp(-dt/.20f)+new Vector2(turn.X,-turn.Y)*(.085f*MathF.Sign(proj.M34)),new Vector2(-.052f),new Vector2(.052f));
        var delta=hunterUV-seedHunter;
        var goal=seedPosition+new Vector2(Quiet(delta.X,.06f),Quiet(delta.Y,.04f))*.72f+drift;
        float err=Vector2.Distance(goal,display);
        float chase=Ease((err-.04f)/.12f);
        float timing=.30f-.18f*chase;
        if(snap){velocity=Vector2.Zero;drift=Vector2.Zero;timing=.12f;}
        display.X=Spring(display.X,ref velocity.X,goal.X,timing,dt);
        display.Y=Spring(display.Y,ref velocity.Y,goal.Y,timing,dt);
        float zGoal=seedZ+Math.Clamp(Quiet(chest.Z-seedDistance,16f)*.48f,-.16f*Math.Abs(seedZ),.16f*Math.Abs(seedZ));
        depth=Spring(depth,ref depthRate,zGoal,.20f,dt);
        zoom=Spring(zoom,ref zoomRate,Math.Clamp(MathF.Abs(proj.M22)/baseLens,.75f,1.25f),.20f,dt);
        lean.X=Spring(lean.X,ref leanRate.X,drift.X*2.0f,.45f,dt);
        lean.Y=Spring(lean.Y,ref leanRate.Y,drift.Y*1.4f,.45f,dt);
        // Preserve the per-line slope and perspective. Cancel only fast camera vibration.
        Matrix4x4 basis=Matrix4x4.CreateFromYawPitchRoll(lean.X,lean.Y,0)*world;
        float lens=zoom*baseLens/MathF.Abs(proj.M22);
        Right=Vector3.TransformNormal(seedRight,basis)*lens;
        Down=Vector3.TransformNormal(seedDown,basis)*lens;
        var vp=view*proj;
        Point=Vector3.Transform(AtDepth(display,depth,proj),world);
        // Keep the whole line in view. Push the existing plane inward, never roll a new position.
        for(int i=0;i<3;i++){
            var plane=new Plane(this,vp,size,default,width);
            var box=plane.Bounds26(width,size);
            if(!float.IsFinite(box.LengthSquared())){following=false;return false;}
            Vector2 shift=new Vector2(Math.Max(.081f-box.X,0)-Math.Max(box.Z-.919f,0),
                Math.Max(.122f-box.Y,0)-Math.Max(box.W-.839f,0));
            if(shift.LengthSquared()<1e-10f)break;
            if(shift.X*velocity.X<0)velocity.X=0;
            if(shift.Y*velocity.Y<0)velocity.Y=0;
            display+=shift;
            Point=Vector3.Transform(AtDepth(display,depth,proj),world);
        }
        return float.IsFinite(Point.LengthSquared());
    }

	public bool Place(int key, Vector3 origin, Vector3 facing, Matrix4x4 view, Matrix4x4 proj, Vector2 size, float width, Vector4 avoid = default(Vector4))
	{
		if (Key == key && key != 0)
		{
			return true;
		}
		if (size.X < 250f || size.Y < 180f || !float.IsFinite(origin.LengthSquared()) || Math.Abs(proj.M22) < 0.01f)
		{
			return false;
		}
		FitWidth = width;
		Matrix4x4 matrix = view * proj;
		if (!Matrix4x4.Invert(view, out var result) || !Matrix4x4.Invert(matrix, out var result2))
		{
			return false;
		}
		Vector3 vector = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, result));
		Vector3 vector2 = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, result));
		Vector3 vector3 = Vector3.Normalize(Vector3.TransformNormal((proj.M34 < 0f) ? (-Vector3.UnitZ) : Vector3.UnitZ, result));
		facing.Y = 0f;
		if (!float.IsFinite(facing.LengthSquared()) || facing.LengthSquared() < 1E-05f)
		{
			return false;
		}
		facing = Vector3.Normalize(facing);
		Vector3 vector4 = Vector3.Cross(Vector3.UnitY, facing);
		uint num = (uint)((key + (int)session29) * -1640531535);
		num ^= num >> 16;
		num *= 2246822519u;
		num ^= num >> 13;
		uint state = num | 1;
		Vector4 vector5 = Vector4.Transform(new Vector4(origin + Vector3.UnitY * 110f, 1f), matrix);
		float num2 = ((vector5.W > 80f) ? Math.Clamp(0.5f + 0.5f * vector5.X / vector5.W, 0.35f, 0.65f) : 0.5f);
		float num3 = ((vector5.W > 80f) ? Math.Clamp(0.5f - 0.5f * vector5.Y / vector5.W, 0.34f, 0.8f) : 0.6f);
		float num4 = Math.Clamp(vector5.W, 300f, 830f);
		float num5 = Math.Min(size.Y, size.X * 0.64f);
		Theme = (int)((uint)key % 3u);
		float num6 = ((!(Random() < 0.5f)) ? 1 : (-1));
		int num7 = (int)(Random() * 10f);
		float num8 = Random();
		for (int i = 0; i < 84; i++)
		{
			bool flag = i >= 48;
			int num9 = ((i < 5) ? num7 : (i % 10));
			bool flag2 = !flag && num9 < 4;
			bool flag3 = !flag && num9 >= 4 && num9 < 7;
			float num10 = ((i % 2 == 0) ? num6 : (0f - num6));
			float num11 = Math.Clamp(num4 + 90f + num8 * num8 * 420f + 85f * (Random() - 0.5f), 295f, 1230f);
			float value = num2 + num10 * (0.162f + 0.139f * Random());
			float num12 = (flag2 ? (0.605f + 0.155f * Random()) : (flag3 ? (0.365f + 0.201f * Random()) : (0.184f + 0.175f * Random())));
			if (!flag2 && !flag3)
			{
				value = 0.24f + 0.52f * Random();
			}
			if (flag)
			{
				value = ((i < 56) ? 0.5f : ((Vector3.Dot(vector, facing) > 0f) ? 0.745f : 0.255f));
				num12 = ((i - 48) % 8) switch
				{
					0 => 0.271f,
					1 => 0.398f,
					2 => 0.182f,
					3 => 0.515f,
					4 => 0.625f,
					5 => 0.341f,
					6 => 0.714f,
					_ => 0.453f,
				};
			}
			if (i >= 64)
			{
				value = ((Vector3.Dot(vector, facing) > 0f) ? 0.679f : 0.321f);
				num12 = 0.185f + 0.035f * (float)(i - 64);
			}
			if (i >= 80)
			{
				value = i>=82 ? 0.5f : ((Vector3.Dot(vector, facing) > 0f) ? 0.735f : 0.265f);
				num12 = ((i % 2 == 0) ? 0.28f : 0.535f);
			}
			float num13 = ((!flag) ? (flag2 ? 0.3f : (flag3 ? 0.33f : 0.54f)) : ((i >= 56 && i < 82) ? 0.305f : 0.53f));
			float val = Math.Clamp(19.7f * size.Y * 0.5f * Math.Abs(proj.M22) / num11, 0.028f * num5, 0.0365f * num5);
			val = Math.Min(val, size.X * num13 / Math.Max(width, 1f));
			if (!flag && val < 0.0258f * num5)
			{
				continue;
			}
			float val2 = (width * 0.5f + 1.46f) * val / size.X;
			value = Math.Clamp(value, 0.097f + Math.Min(0.38f, val2), 0.903f - Math.Min(0.38f, val2));
			if (!flag && i == 0 && num9 >= 7 && Random() < 0.45f)
			{
				Point = origin + facing * (95f + Random() * 330f) + Vector3.UnitY * (179f + Random() * 122f) + vector4 * (Random() - 0.5f) * 320f;
			}
			else
			{
				Vector4 vector6 = Vector4.Transform(new Vector4(result.Translation + vector3 * num11, 1f), matrix);
				vector6.X = (value * 2f - 1f) * vector6.W;
				vector6.Y = (1f - num12 * 2f) * vector6.W;
				Vector4 vector7 = Vector4.Transform(vector6, result2);
				if (Math.Abs(vector7.W) < 1E-07f)
				{
					continue;
				}
				Point = new Vector3(vector7.X, vector7.Y, vector7.Z) / vector7.W;
			}
			Vector4 vector8 = Vector4.Transform(new Vector4(Point, 1f), matrix);
			if (!(vector8.W > 95f) || !(vector8.Z >= 0f) || !(vector8.Z <= vector8.W))
			{
				continue;
			}
			float x = (flag ? 0f : ((Random() - 0.5f) * ((width > 14f) ? 0.18f : 0.32f)));
			float x2 = (flag ? 0f : ((Random() - 0.5f) * 0.46f));
			float x3 = (flag ? 0f : ((Random() - 0.5f) * 0.21f));
			Vector3 vector9 = vector * MathF.Cos(x) + vector2 * MathF.Sin(x);
			float num14 = val * vector8.W / (size.Y * 0.5f * Math.Abs(proj.M22));
			Right = (vector9 * MathF.Cos(x2) + vector3 * MathF.Sin(x2)) * num14;
			Down = ((vector * MathF.Sin(x) - vector2 * MathF.Cos(x)) * MathF.Cos(x3) + (vector3 * MathF.Cos(x2) - vector9 * MathF.Sin(x2)) * MathF.Sin(x3)) * num14;
			Bow = (flag ? 0.035f : ((Random() - 0.5f) * 0.36f));
			Vector3 translation = result.Translation;
			float num15 = Vector3.Dot(translation - origin, facing);
			float num16 = Vector3.Dot(Point - translation, facing) - Math.Abs(Vector3.Dot(Right, facing)) * (width * 0.5f + 1.45f) - Math.Abs(Vector3.Dot(Down, facing)) * 1.75f;
			float num17 = (flag ? 37f : (45f + num8 * 65f));
			if (i >= 64)
			{
				num17 = 8f;
			}
			if (i < 80 && num15 + num16 < num17)
			{
				if (Math.Abs(num16) < 0.001f)
				{
					continue;
				}
				float num18 = (num17 - num15) / num16;
				if (num18 <= 0f || num18 * vector8.W < 155f || num18 * vector8.W > 1370f)
				{
					continue;
				}
				if (num16 < 0f)
				{
					num18 *= 0.74f + 0.25f * Random();
				}
				if (num18 * vector8.W < 150f)
				{
					continue;
				}
				Point = translation + (Point - translation) * num18;
				Right *= num18;
				Down *= num18;
			}
			if (i < 80 && !(Vector3.Dot(Point - origin, facing) - Math.Abs(Vector3.Dot(Right, facing)) * (width * 0.5f + 1.45f) - Math.Abs(Vector3.Dot(Down, facing)) * 1.75f >= 7f))
			{
				continue;
			}
			Plane plane = new Plane(this, matrix, size, default(Vector2), width);
			if (!plane.Fits(width, lower: true) || plane.Opacity(width, out var em) < 0.93f)
			{
				continue;
			}
			Vector4 a = plane.Bounds26(width, size);
			if (a.X >= 0.078f && a.Z <= 0.922f && a.Y > 0.091f && a.W < 0.86f && (!(a.X < 0.204f) || !(a.W > 0.655f)) && (!(a.Z > 0.813f) || !(a.W > 0.685f)) && (!(a.X < 0.235f) || !(a.Y < 0.177f)) && (flag || !(a.X < num2 + 0.055f) || !(a.Z > num2 - 0.055f) || !(a.W > num3 - 0.14f)) && (!flag || i >= 52 || !(a.X < num2 + 0.055f) || !(a.Z > num2 - 0.055f) || !(a.W > num3 - 0.1f)) && (i >= 80 || !Touch26(a, avoid)))
			{
				float num19 = width * 0.5f;
				float num20 = Math.Min(Vector2.Distance(plane.Map(0f - num19, -0.5f), plane.Map(0f - num19, 0.5f)), Vector2.Distance(plane.Map(num19, -0.5f), plane.Map(num19, 0.5f)));
				if ((flag || !(num20 < 0.0245f * num5 * Math.Min(1f, Scale))) && float.IsFinite(em + num20))
				{
					Low26 = a.Y + a.W > 1.2f;
					Key = key;
					return true;
				}
			}
		}
		return false;
		float Random()
		{
			state = state * 1664525 + 1013904223;
			return (float)(state >> 8) / 16777216f;
		}
	}
}
internal struct Open29
{
	public float left;

	public float top;

	public float width;

	public float height;

	public float source;

	public float body;

	public float strip;

	public float radius;

	public static float Ease(double x)
	{
		float num = (float)Math.Max(0.0, Math.Min(1.0, x));
		return num * num * (3f - 2f * num);
	}

	internal static Open29 At(double seconds, float w, float h)
	{
		double num = Math.Max(0.0, seconds);
		float num2 = Ease(num / 0.34);
		float num3 = Ease((num - 0.32) / 0.71);
		float num4 = Ease((num - 0.85) / 1.04);
		float num5 = Ease((num - 0.36) / 0.48);
		float num6 = h * 0.078f * num2;
		float num7 = Math.Max(1f, num6 + (w - num6) * num3);
		float num8 = Math.Max(1f, num6 + (h * 0.128f - num6) * num5);
		float num9 = (h - h * 0.128f) * num4;
		float num10 = (h * 0.9157f - num6 * 0.5f) * (1f - num5) + h * 0.872f * num5;
		float num11 = Math.Min(num8 * 0.5f, h * (0.04f - 0.0145f * num3));
		return new Open29
		{
			left = (w - num7) * 0.5f,
			top = (h - num9 - num8) * 0.5f,
			width = num7,
			height = num9 + num8,
			source = num10,
			body = num9,
			strip = num8,
			radius = num11
		};
	}
}
internal struct Wind27
{
	public ImDrawListPtr d;

	public float x;

	public float y;

	public float w;

	public float h;

	public float alpha;

	public bool jade;

	public bool opening;

	private void Line(float a, float b, float c, float e, float r, float lum, bool cool)
	{
		int num = Math.Min(255, (int)(lum * alpha * 255f));
		if (num >= 1)
		{
			int num2 = ((!cool) ? 255 : (jade ? 117 : 166));
			int num3 = (cool ? 247 : 220);
			int num4 = (cool ? 242 : 154);
			if (opening && !jade && cool)
			{
				num2 = 198;
				num3 = 61;
				num4 = 95;
			}
			float num5 = x + a * w;
			float num6 = y + b * h;
			float num7 = x + c * w;
			float num8 = y + e * h;
			float num9 = Math.Max(0.44f, r * h);
			Vector2 vector = new Vector2(num5, num6);
			Vector2 vector2 = new Vector2(num7, num8);
			if (!((vector2 - vector).LengthSquared() < 1E-05f))
			{
				Vector2 vector3 = Vector2.Normalize(new Vector2(num6 - num8, num7 - num5)) * num9;
				d.AddQuadFilled(vector - vector3, vector + vector3, vector2 + vector3, vector2 - vector3, (uint)(num2 | (num3 << 8) | (num4 << 16) | (num << 24)));
			}
		}
	}

	private void Star30(float px, float py, float s, float amount)
	{
		Line(px - s * 1.2f, py, px + s * 1.2f, py, 0.55f, amount * 0.83f, cool: true);
		Line(px, py - 1.6f * s, px, py + 1.6f * s, 0.6f, amount, cool: true);
		Line(px - 0.4f, py, px + 0.4f, py, 1.4f, amount, cool: false);
	}

	public static float Reach31(float f)
	{
		return 1.205f * Open29.Ease((f - 0.045f) / 0.935f);
	}

	public static float Mist31(float f, float offset)
	{
		return Open29.Ease((Reach31(f) - Math.Abs(offset) + 0.052f) / 0.254f) * Open29.Ease(f / 0.54f);
	}

	public void Veil30(float f, bool closing)
	{
		float num = (closing ? (1f - f) : f);
		float num2 = Reach31(f);
		float num3 = Open29.Ease((double)f / 0.14) * (1f - Open29.Ease(((double)num2 - 0.935) / 0.24));
		if (num3 < 0.001f)
		{
			return;
		}
		float num4 = 596f * Open29.Ease((double)f / 0.22);
		float num5 = 6.28f * num;
		for (int i = -1; i <= 1; i += 2)
		{
			float a = 0f;
			float num6 = 0f;
			for (int j = 0; j <= 58; j++)
			{
				float num7 = (float)(j - 29) / 29f;
				float num8 = 1f - num7 * num7;
				float num9 = 620f + num4 * num7;
				float num10 = 408f + (float)i * (Math.Max(1f, num2 * 408f - 22f) + num8 * (float)Math.Sin(num5 + num7 * 7f + (float)i) * 11f);
				float num11 = num3 * (0.38f + 0.61f * num8);
				if (j > 0)
				{
					Line(a, num6, num9, num10, 8.5f, num11 * 0.087f, cool: true);
					Line(a, num6, num9, num10, 3.7f, num11 * 0.25f, cool: true);
					Line(a, num6, num9, num10, 1.15f, num11, cool: true);
					Line(a, num6 + (float)(i * 3), num9, num10 + (float)(i * 3), 0.6f, num11 * 0.9f, cool: false);
				}
				a = num9;
				num6 = num10;
			}
			for (int k = 0; k < 48; k++)
			{
				float num12 = (float)k * 0.618034f % 1f;
				float num13 = (num * 1.68f + num12 * 3.3f + (float)k * 0.19f) % 1f;
				float num14 = (float)Math.Sin((double)num13 * Math.PI) * num3;
				float num15 = 620f + (2f * num12 - 1f) * num4 + 8f * (float)Math.Cos((float)(k * 13) + num5);
				float num16 = (closing ? num13 : (1f - num13));
				float num17 = 408f + (float)i * (Math.Max(2f, num2 * 408f - 20f) + num16 * (43f + (float)(56 * (k % 6)) / 5f) - 15f);
				if (!(num17 < 4f) && !(num17 > 812f))
				{
					float num18 = num14 * (2.8f + (float)(k % 4));
					if (k % 4 == 0)
					{
						Star30(num15, num17, num18, num14);
						continue;
					}
					float num19 = (float)k * 4.18f + num5 * 1.25f;
					float num20 = (float)Math.Cos(num19) * num18;
					float num21 = (float)Math.Sin(num19) * num18;
					Line(num15 - num20, num17 - num21, num15 + num20, num17 + num21, num18 * 0.4f, num14 * 0.93f, k % 3 != 0);
					Line(num15 - num20, num17 - num21, num15 + num21 * 0.33f, num17 - num20 * 0.33f, num18 * 0.27f, num14 * 0.74f, cool: false);
				}
			}
		}
	}

	private void Trace30(float t, Open29 region)
	{
		_ = region.left / w;
		float num = region.top / h;
		float num2 = region.width / w * 0.5f;
		float num3 = num + 5f;
		float num4 = 816f - num3;
		float num5 = Open29.Ease((double)t / 0.17) * (1f - Open29.Ease((t - 1.53f) / 0.59f));
		if (num5 < 0.01f || num2 < 4f)
		{
			return;
		}
		float num6 = 1f - Open29.Ease(((double)t - 0.28) / 0.51);
		if (num6 > 0f)
		{
			for (int i = 0; i < 54; i++)
			{
				double num7 = (double)(t * 8f) - (double)i * 0.083;
				float num8 = Math.Min(num2 - 2f, 29f + 21f * t);
				float num9 = 620f + num8 * (float)Math.Cos(num7);
				float num10 = 408f + num8 * (float)Math.Sin(num7);
				float num11 = num6 * (float)(54 - i) / 54f;
				Line(num9, num10, 620f + num8 * (float)Math.Cos(num7 - 0.09), 408f + num8 * (float)Math.Sin(num7 - 0.09), 0.45f + 1.4f * num11, num11 * num5, i < 14);
				if (i == 0)
				{
					Star30(num9, num10, 4f, num5);
				}
			}
		}
		if (t < 0.31f)
		{
			return;
		}
		float num12 = Open29.Ease(((double)t - 0.32) / 0.62) * num5;
		for (int j = -1; j <= 1; j += 2)
		{
			float num13 = Math.Max(1f, num2 - 22f);
			float num14 = Open29.Ease(((double)t - 1.07) / 0.97);
			float num15 = 620f + (float)j * num13 * (1f - num14);
			float num16 = (float)j * Math.Min(88f, num13 * 0.9f);
			for (int k = 0; k < 20; k++)
			{
				float num17 = (float)k / 20f;
				float num18 = num15 - num16 * num17;
				float num19 = num12 * (1f - num17);
				Line(num18, num3, num18 - num16 * 0.053f, num3, 3.6f, num19 * 0.16f, cool: false);
				Line(num18, num3, num18 - num16 * 0.053f, num3, 1.1f, num19, cool: true);
				Line(num18, num4, num18 - num16 * 0.053f, num4, 0.9f, num19 * 0.78f, cool: false);
			}
			Star30(num15, num3, 5f, num12);
			Star30(num15, num4, 2.8f, num12);
			for (int l = 0; l < 16; l++)
			{
				float num20 = (t * 0.82f + (float)l * 0.618f) % 1f;
				float num21 = 620f + (float)j * num13 * (0.96f - num20 * 0.72f);
				float num22 = num3 + 9f + num20 * Math.Min(102f, num4 - num3 - 18f) * (float)(0.54 + 0.4 * Math.Sin((float)(l * 7) + t * 3f));
				float num23 = num12 * (float)Math.Sin(Math.PI * (double)num20);
				if (l % 4 == 0)
				{
					Star30(num21, num22, 2.8f * num23, num23);
				}
				else
				{
					Line(num21, num22, num21 + 3.6f * num23, num22 + (float)Math.Sin((float)l + t * 4f) * 3.2f, 1.35f * num23, num23 * 0.78f, l % 2 == 0);
				}
			}
		}
	}

	public void Unfold29(double elapsed, Open29 r)
	{
		float num = (float)elapsed;
		Trace30(num, r);
		float num2 = Open29.Ease((elapsed - 1.7) / 0.25);
		if (!(num2 <= 0f))
		{
			for (int i = 0; i < 61; i++)
			{
				float num3 = (float)(i - 30) / 30f;
				float num4 = (float)Math.Pow(Math.Max(0f, 1f - num3 * num3), 2.0);
				float num5 = (float)(1.9 + (double)num4 * (5.0 + 13.0 * (0.5 + 0.5 * Math.Cos((double)(9f * num3) - 3.7 * (double)num)) + 9.0 * (0.5 + 0.5 * Math.Sin((double)(43f * num3) + (double)num * 6.2))));
				float num6 = (float)((w / h > 1.35f) ? 701 : 724) + num3 * 230f;
				Line(num6, 590f - num5, num6, 590f + num5, 1.26f, num2 * (0.38f + 0.58f * num4), cool: true);
			}
			for (int j = 0; j < 14; j++)
			{
				float num7 = (float)(((double)num * 0.25 + (double)j * 0.617) % 1.0);
				float num8 = (float)((w / h > 1.35f) ? 701 : 724) + (float)Math.Cos((double)j * 2.4 + (double)num * 0.6) * (float)(147 + j * 8);
				float num9 = 562f - 115f * num7;
				float num10 = (float)Math.Sin(Math.PI * (double)num7);
				Line(num8, num9 - 3f * num10, num8, num9 + 3f * num10, 0.69f, num2 * num10, cool: true);
				Line(num8 - 2f * num10, num9, num8 + 2f * num10, num9, 0.65f, num2 * num10, cool: true);
			}
		}
	}

	public void Paint(double elapsed)
	{
		float num = (float)elapsed;
		for (int i = 0; i < 7; i++)
		{
			float num2 = 635 + i * 11;
			float num3 = (float)(6.0 + (11.0 + Math.Cos((double)(i - 3) * 0.88) * 8.0) * (0.53 + 0.47 * Math.Sin((double)(6f * num) - 1.16 * (double)i)));
			Line(num2, 291f - num3, num2, 291f + num3, 5f, 0.24f, jade);
			Line(num2, 291f - num3, num2, 291f + num3, 2.8f, 1f, jade);
		}
		for (int j = 0; j < 5; j++)
		{
			float a = 0f;
			float b = 0f;
			for (int k = 0; k <= 60; k++)
			{
				float num4 = (float)k / 60f;
				float num5 = 1240f * num4;
				float num6 = 302f + (float)(102.0 * Math.Cos(((double)num4 - 0.5) * 9.5) + 14.0 * Math.Sin((double)(num4 * 15f) + (double)num * 1.9 + (double)j * 0.31) + 9.0 * Math.Cos((double)(5f * num4) + (double)num * 2.3)) + (float)(j * 5);
				float lum = (float)Math.Sin((double)num4 * Math.PI) * (0.12f + 0.46f * (float)Math.Pow(0.5 + 0.5 * Math.Cos((double)(11f * num4 - num * 3f) + (double)j * 0.44), 3.0));
				if (k > 0)
				{
					Line(a, b, num5, num6, (j == 2) ? 1.3f : 0.72f, lum, jade ? (j != 1) : (j % 2 == 1));
				}
				a = num5;
				b = num6;
			}
		}
		for (int l = 0; l < 35; l++)
		{
			float num7 = 46 + l * 137 % 1148;
			float num8 = (float)(55 + l * 167 % 326) - 6f * (float)Math.Sin((float)l + num);
			float num9 = 0.51f + 0.49f * (float)Math.Sin((double)(13 * l) + 2.35 * (double)num);
			float num10 = 1f + 4f * num9;
			Line(num7 - num10, num8, num7 + num10, num8, 0.7f, num9 * 0.8f, l % 2 == 0);
			Line(num7, num8 - num10 * 1.5f, num7, num8 + num10 * 1.5f, 0.8f, num9, l % 2 == 0);
		}
		for (int m = 0; m < 13; m++)
		{
			float num11 = 619f + 32f * (float)Math.Sin((double)(m * 8) + (double)num * 0.9);
			float num12 = 43f + 12f * (float)Math.Cos((float)m + num * 3f) - (float)(m * 2);
			Line(num11 - num12, 665 + m * 7, num11 + num12, 665 + m * 7, 0.7f, 0.16f + 0.12f * (float)Math.Sin((double)(num * 3f) - (double)m * 0.7), m % 2 == 0);
		}
	}
}
internal sealed class ScreenBus : IDisposable
{
	internal const int FrameRate = 90;

	internal const int Bars = 1952;

	internal const int BarsTime = 2040;

	private readonly MemoryMappedFile file;

	internal readonly MemoryMappedViewAccessor mem;

	internal static long Now => Stopwatch.GetTimestamp();

	internal ScreenBus()
	{
		file = MemoryMappedFile.CreateOrOpen("Local\\HuntMusic.Overlay22." + Process.GetCurrentProcess().Id, 2048L);
		mem = file.CreateViewAccessor(0L, 2048L);
	}

	public void Dispose()
	{
		mem.Dispose();
		file.Dispose();
	}

	internal bool Fresh(int offset)
	{
		long num = Now - mem.ReadInt64(offset);
		if (num >= 0)
		{
			return num < Stopwatch.Frequency * 2;
		}
		return false;
	}

	internal void Show(int id, string path, int width, int height, int alpha)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(path);
		if (bytes.Length >= 1900)
		{
			throw new IOException();
		}
		mem.Write(16L, 0);
		Thread.MemoryBarrier();
		mem.Write(32L, width);
		mem.Write(36L, height);
		mem.Write(40L, alpha);
		mem.Write(44L, bytes.Length);
		mem.WriteArray(48L, bytes, 0, bytes.Length);
		mem.Write(8L, Now);
		Thread.MemoryBarrier();
		mem.Write(16L, id);
	}

	internal string ReadPath(int id)
	{
		int num = mem.ReadInt32(44L);
		if (num <= 0 || num >= 1900)
		{
			return null;
		}
		byte[] array = new byte[num];
		mem.ReadArray(48L, array, 0, num);
		Thread.MemoryBarrier();
		if (mem.ReadInt32(16L) != id)
		{
			return null;
		}
		string text = Encoding.UTF8.GetString(array);
		if (!Path.IsPathRooted(text) || text.StartsWith("\\\\") || !Path.GetFileName(text).StartsWith("HMPanel22-") || !text.EndsWith(".jpg") || !File.Exists(text))
		{
			return null;
		}
		return text;
	}
}
internal static class Pulse
{
	internal sealed class Page
	{
		public int First;

		public int End;

		public int Begin;

		public int Until;

		public float Width;
	}

	internal static bool Western(char c)
	{
		if (char.IsLetterOrDigit(c))
		{
			if (c >= '\u0530')
			{
				if (c >= 'Ḁ')
				{
					return c < '\u2000';
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private static bool Join(char c)
	{
		if (char.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
		{
			return char.IsLowSurrogate(c);
		}
		return true;
	}

	public static int[] Starts(string text, ushort[] beats, long duration)
	{
		int[] array = new int[text.Length];
		bool flag = beats != null && beats.Length == text.Length && text.Length > 0 && beats[^1] < duration;
		if (flag)
		{
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = beats[i];
				if (i > 0 && array[i] < array[i - 1])
				{
					flag = false;
				}
			}
		}
		int num = 0;
		int num2 = 0;
		if (!flag)
		{
			for (int j = 0; j < text.Length; j++)
			{
				char c = text[j];
				if (Join(c) || char.IsWhiteSpace(c) || char.IsPunctuation(c))
				{
					array[j] = num2;
					if (!Join(c))
					{
						num += (char.IsWhiteSpace(c) ? 2 : 3);
					}
				}
				else
				{
					num2 = (array[j] = num);
					num += (Western(c) ? 4 : 10);
				}
			}
			float val = Math.Max(0f, Math.Min((float)duration * 0.84f, duration - 195));
			val = Math.Min(val, Math.Max(550, num * 43));
			if (num2 > 0)
			{
				for (int k = 0; k < array.Length; k++)
				{
					array[k] = (int)Math.Round((float)array[k] * val / (float)num2);
				}
			}
		}
		int num3 = 0;
		while (num3 < array.Length)
		{
			int l;
			for (l = num3 + 1; l < array.Length && array[l] == array[num3]; l++)
			{
			}
			int num4 = 0;
			for (int m = num3; m < l; m++)
			{
				if (Western(text[m]))
				{
					num4++;
				}
			}
			if (num4 > 1)
			{
				int num5 = (int)Math.Min(num4 * 125, Math.Max(0L, ((l < array.Length) ? array[l] : (duration - 145)) - array[num3]));
				int num6 = array[num3];
				int num7 = 0;
				for (int n = num3; n < l; n++)
				{
					if (Western(text[n]))
					{
						array[n] = num6 + num7 * num5 / num4;
						num7++;
					}
					else if (n > num3)
					{
						array[n] = array[n - 1];
					}
				}
			}
			num3 = l;
		}
		return array;
	}

	public static void Motion(float ms, out float lift, out float zoom, out float alpha, out float flash)
	{
		float num = Math.Clamp(ms / 210f, 0f, 1f);
		alpha = LineAnchor.Ease(ms / 78f);
		float num2 = LineAnchor.Ease(num / 0.43f);
		float num3 = LineAnchor.Ease((num - 0.43f) / 0.57f);
		lift = -0.135f + 0.201f * num2 - 0.066f * num3;
		zoom = 0.89f + 0.15f * num2 - 0.04f * num3;
		flash = 1f - LineAnchor.Ease(ms / 365f);
	}

	public static List<Page> Pages(string text, int[] starts, float[] widths, int duration, out float max, float limit = 19.8f)
	{
		List<Page> list = new List<Page>();
		max = 0f;
		int num = 0;
		while (num < text.Length)
		{
			int num2 = num;
			float num3 = 0f;
			while (num2 < text.Length)
			{
				int i;
				for (i = num2 + 1; i < text.Length && (starts[i] == starts[num2] || (Western(text[i - 1]) && Western(text[i]) && i - num2 < 26) || char.IsWhiteSpace(text[i]) || char.IsPunctuation(text[i])); i++)
				{
				}
				float num4 = 0f;
				for (int j = num2; j < i; j++)
				{
					num4 += widths[j];
				}
				if (num2 > num && num3 + num4 > limit && starts[num2] - starts[num] > 195 && duration - starts[num2] > 190)
				{
					break;
				}
				num3 += num4;
				num2 = i;
			}
			max = Math.Max(max, num3);
			list.Add(new Page
			{
				First = num,
				End = num2,
				Begin = starts[num],
				Until = ((num2 == text.Length) ? duration : starts[num2]),
				Width = num3
			});
			num = num2;
		}
		return list;
	}
}
namespace HuntMusic {

public sealed class WorldLyrics : IPlugin
{
	private sealed record Frame(int Epoch, VerseChannel.Verse Line, Vector3 Origin, Vector3 Facing, Vector3 Hunter, Matrix4x4 View, Matrix4x4 Projection);

	private sealed class Sheet30
	{
		public TextureHandle texture;

		public string letters;

		public int columns;

		public int rows;

		public int used;
	}

	private sealed class Layer26
	{
		private struct Glyph
		{
			public float Center;

			public float Advance;

			public Hand27 hand;

			public bool smooth;

			private Vector2 pixel25;

			public Sheet30 sheet;

			public int cell;

			public ImFontPtr family;

			public string Text;

			private void Stamp30(ImDrawListPtr d, ImFontPtr f, float size, Vector2 p, uint color, string text)
			{
				if (sheet == null || cell < 0)
				{
					d.AddText(f, size, p, color, text);
					return;
				}
				int num = cell % sheet.columns;
				int num2 = cell / sheet.columns;
				Vector2 vector = new Vector2(1f / (float)sheet.columns, 1f / (float)sheet.rows);
				Vector2 vector2 = new Vector2(num, num2) * vector;
				Vector2 vector3 = p + new Vector2(Advance, 1f) * size * 0.5f;
				Vector2 vector4 = new Vector2(0.70588f * size);
				d.AddImageRounded(sheet.texture, vector3 - vector4, vector3 + vector4, vector2, vector2 + vector, color, 0f);
			}

			public void Paint(ImDrawListPtr d, ImFontPtr font, LineAnchor.Plane plane, float u, float v, float zoom, float px, uint ink, uint edge, uint shade, float fraction = 0f, uint sung = 0u, uint light = 0u, float glint = -3f)
			{
				font = family;
				Vector2 vector = plane.Map(u, v);
				float val = Vector2.Distance(plane.Map(u, v - 0.5f), plane.Map(u, v + 0.5f));
				float num = Vector2.Distance(plane.Map(u - 0.5f, v), plane.Map(u + 0.5f, v));
				float num2 = Math.Min(val, num * 1.06f) * zoom;
				if (!float.IsFinite(num2) || num2 < 3f || num2 > 512f || !float.IsFinite(vector.LengthSquared()))
				{
					return;
				}
				Vector2 vector2 = vector - new Vector2(Advance, 1f) * (0.5f * num2);
				if (MathF.Abs(vector2.X - pixel25.X) > 0.72f)
				{
					pixel25.X = MathF.Round(vector2.X);
				}
				if (MathF.Abs(vector2.Y - pixel25.Y) > 0.72f)
				{
					pixel25.Y = MathF.Round(vector2.Y);
				}
				vector2 = pixel25;
				float num3 = Math.Max(1.5f, MathF.Round(px));
				Vector2 vector3 = new Vector2(num3, 0f);
				Vector2 vector4 = new Vector2(0f, num3);
				if (light != 0)
				{
					float num4 = (float)(light >> 24) / 255f;
					int num5 = (int)(light & 0xFF);
					int num6 = (int)((light >> 8) & 0xFF);
					int num7 = (int)((light >> 16) & 0xFF);
					Halo(d, vector, num2 * 0.73f, num4 * (smooth ? 0.74f : 1.12f), num5, num6, num7);
					float num8 = MathF.Max(2f, MathF.Round(px * 2.68f));
					Vector2 vector5 = new Vector2(num8, 0f);
					Vector2 vector6 = new Vector2(0f, num8);
					uint color = Color(num4 * 0.39f, num5, num6, num7);
					Stamp30(d, font, num2, vector2 + vector5, color, Text);
					Stamp30(d, font, num2, vector2 - vector5, color, Text);
					Stamp30(d, font, num2, vector2 + vector6, color, Text);
					Stamp30(d, font, num2, vector2 - vector6, color, Text);
					float num9 = MathF.Max(2f, MathF.Round(px * 1.46f));
					Vector2 vector7 = new Vector2(num9, num9);
					Vector2 vector8 = new Vector2(num9, 0f - num9);
					Stamp30(d, font, num2, vector2 + vector7, light, Text);
					Stamp30(d, font, num2, vector2 - vector7, light, Text);
					Stamp30(d, font, num2, vector2 + vector8, light, Text);
					Stamp30(d, font, num2, vector2 - vector8, light, Text);
				}
				Stamp30(d, font, num2, vector2 + vector4 * 1.7f, shade, Text);
				Stamp30(d, font, num2, vector2 + (vector3 + vector4) * 0.72f, edge, Text);
				Stamp30(d, font, num2, vector2 - (vector3 + vector4) * 0.72f, edge, Text);
				Stamp30(d, font, num2, vector2 + (vector3 - vector4) * 0.72f, edge, Text);
				Stamp30(d, font, num2, vector2 - (vector3 - vector4) * 0.72f, edge, Text);
				Stamp30(d, font, num2, vector2 + vector3, edge, Text);
				Stamp30(d, font, num2, vector2 - vector3, edge, Text);
				Stamp30(d, font, num2, vector2 + vector4, edge, Text);
				Stamp30(d, font, num2, vector2 - vector4, edge, Text);
				Stamp30(d, font, num2, vector2, (fraction >= 1f) ? sung : ink, Text);
				if (fraction > 0f && fraction < 1f)
				{
					Vector2 clip_rect_max = vector2 + new Vector2(Advance * num2 * fraction, num2 * 1.3f);
					d.PushClipRect(vector2 - new Vector2(num2 * 0.24f), clip_rect_max, intersect_with_current_clip_rect: true);
					try
					{
						Stamp30(d, font, num2, vector2, sung, Text);
					}
					finally
					{
						d.PopClipRect();
					}
				}
				if (!(glint > -0.15f) || !(glint < 1.15f))
				{
					return;
				}
				Vector2 vector9 = vector2 + new Vector2(glint * Advance * num2, 0f);
				d.PushClipRect(vector9 - new Vector2(0.11f, 0.18f) * num2, vector9 + new Vector2(0.11f, 1.27f) * num2, intersect_with_current_clip_rect: true);
				try
				{
					Stamp30(d, font, num2, vector2, (ink & 0xFF000000u) | 0xFFFFFF, Text);
				}
				finally
				{
					d.PopClipRect();
				}
			}
		}

		private sealed class Hand27
		{
			private struct Dot
			{
				public Vector2 pos;

				public Vector2 norm;

				public float r;

				public float t;

				public bool lift;
			}

			private static readonly int[] index;

			private static readonly byte[] data;

			private readonly Dot[] path;

			private readonly float total;

			public Vector2 First => path[0].pos;

			static Hand27()
			{
				index = new int[65536];
				try
				{
					using Stream stream = typeof(Hand27).Assembly.GetManifestResourceStream("ink27");
					using MemoryStream memoryStream = new MemoryStream();
					stream.CopyTo(memoryStream);
					data = memoryStream.ToArray();
					int num = Array.IndexOf(data, (byte)10) + 1;
					while (num > 0 && num < data.Length)
					{
						int num2 = data[num] + 256 * data[num + 1];
						num += 2;
						index[num2] = num;
						int num3 = data[num++];
						for (int i = 0; i < num3; i++)
						{
							num += 1 + 3 * data[num];
						}
					}
				}
				catch
				{
					Array.Clear(index, 0, index.Length);
				}
			}

			public static Hand27 Find(char ch)
			{
				if (index[(uint)ch] <= 0)
				{
					return null;
				}
				return new Hand27(index[(uint)ch]);
			}

			private Hand27(int p)
			{
				int num = data[p++];
				int num2 = p;
				int num3 = 0;
				for (int i = 0; i < num; i++)
				{
					int num4 = data[num2++];
					num3 += num4;
					num2 += 3 * num4;
				}
				path = new Dot[num3];
				int num5 = 0;
				float num6 = 0f;
				for (int j = 0; j < num; j++)
				{
					int num7 = data[p++];
					for (int k = 0; k < num7; k++)
					{
						float num8 = (float)(data[p++] - 128) / 243f;
						float num9 = (float)(data[p++] - 128) / 243f;
						Vector2 vector = new Vector2(num8 - num9 * 0.062f, num9);
						float r = (float)(data[p++] + 3) / 995f;
						bool flag = k == 0;
						if (num5 > 0)
						{
							num6 += (flag ? 0.085f : Math.Max(0.024f, Vector2.Distance(path[num5 - 1].pos, vector)));
						}
						path[num5++] = new Dot
						{
							pos = vector,
							r = r,
							t = num6,
							lift = flag
						};
					}
					for (int l = num5 - num7; l < num5; l++)
					{
						Vector2 vector2 = path[Math.Min(num5 - 1, l + 1)].pos - path[Math.Max(num5 - num7, l - 1)].pos;
						path[l].norm = ((vector2.LengthSquared() < 1E-05f) ? Vector2.UnitX : Vector2.Normalize(new Vector2(0f - vector2.Y, vector2.X)));
					}
				}
				total = num6;
			}

			public Vector2 Write(ImDrawListPtr d, Vector2 c, Vector2 x, Vector2 y, float fraction, float opacity, float shine, int style = 0, float near = 0f, float split = 0f, float sweep = 1f)
			{
				float num = total * fraction;
				Vector2 vector = First;
				for (int num2 = ((opacity < 0.06f) ? 1 : 3) - 1; num2 >= 0; num2--)
				{
					float num3 = num2 switch
					{
						1 => 0.031f,
						2 => 0.054f + near * 0.012f,
						_ => 0f,
					};
					uint num4 = Color(opacity * 0.88f, 243, 245, 232);
					uint num5 = Color(opacity * 0.108f, 197, 218, 215);
					if (style == 0)
					{
						num3 = num2 switch
						{
							1 => 0.03f,
							2 => 0.076f + near * 0.012f,
							_ => 0f,
						};
					}
					if (style == 1)
					{
						num5 = Color(opacity * (0.19f + 0.1f * near), 46, 194, 255);
						num4 = Color(opacity * 0.99f, 4, 23, 62);
					}
					if (style == 2)
					{
						num5 = Color(opacity * (0.17f + 0.1f * near), 255, 182, 48);
						num4 = Color(opacity * 0.99f, 26, 28, 10);
					}
					for (int i = 1; i < path.Length; i++)
					{
						ref Dot reference = ref path[i - 1];
						ref Dot reference2 = ref path[i];
						float num6 = Math.Clamp((num - reference.t) / (reference2.t - reference.t), 0f, 1f);
						vector = Vector2.Lerp(reference.pos, reference2.pos, num6);
						if (reference2.lift)
						{
							vector.Y -= 0.085f * MathF.Sin(num6 * MathF.PI);
						}
						else if (num6 > 0f)
						{
							float num7 = reference.r + num3;
							float num8 = reference2.r + num3;
							if (style == 0)
							{
								float num9 = ((i == path.Length - 1 || path[i + 1].lift) ? 0.78f : 1f);
								num7 = reference.r * 1.15f + 0.004f + num3;
								num8 = (reference2.r * 1.13f + 0.004f) * num9 + num3;
							}
							else if (style == 1)
							{
								num7 = (num8 = 0.035f + num3);
							}
							else if (style == 2)
							{
								num7 += 0.003f;
								num8 += 0.003f;
							}
							Vector2 vector2 = reference.norm * num7;
							Vector2 value = reference2.norm * num8;
							Vector2 vector3 = (reference2.pos - reference.pos) * Math.Min(0.3f, num3 * 1.55f / (reference2.t - reference.t));
							float num10 = Math.Max(0f, 1f - Math.Abs(shine - 0.5f - reference.pos.X) * 4f);
							int num11 = (int)(8f + Math.Clamp(0.042f - reference.r, 0f, 0.035f) * 590f + (float)(3 * (i % 4)));
							uint num12 = Color(opacity, num11 - 3, num11 + 4, num11 + 6);
							if (style == 1)
							{
								num12 = Color(opacity, (int)Math.Clamp(197f - 96f * reference.pos.Y + num10 * 55f, 148f, 255f), 246, 255);
							}
							else if (style == 2)
							{
								num12 = Color(opacity, 255, 244, (int)Math.Clamp(166f - 100f * reference.pos.Y + num10 * 70f, 110f, 255f));
							}
							uint num13 = num2 switch
							{
								1 => num4,
								2 => num5,
								_ => num12,
							};
							Vector2 vector4 = reference.pos - vector3;
							Vector2 vector5 = vector + vector3 * num6;
							if (style == 1 && split > 0f)
							{
								float x2 = (float)(i % 7) * 0.8976f;
								Vector2 vector6 = new Vector2(MathF.Cos(x2), MathF.Sin(x2)) * (split * (0.36f + (float)(i % 5) * 0.074f));
								vector4 += vector6;
								vector5 += vector6;
							}
							if (style == 2 && sweep < 1f)
							{
								float num14 = LineAnchor.Ease((sweep * 1.35f - 0.31f - (reference.pos.X - 0.53f)) / 0.32f);
								num13 = (num13 & 0xFFFFFF) | ((uint)((float)(num13 >> 24) * (0.12f + 0.88f * num14)) << 24);
							}
							Vector2 vector7 = Vector2.Lerp(vector2, value, num6);
							d.AddQuadFilled(Map(vector4 + vector2), Map(vector4 - vector2), Map(vector5 - vector7), Map(vector5 + vector7), num13);
							if (style == 0 && num2 == 0)
							{
								if (reference.lift)
								{
									d.AddCircleFilled(Map(vector4), x.Length() * num7 * 0.91f, num13, 9);
								}
								if ((i % 3 != 0 || reference.lift) && num7 > 0.027f)
								{
									Vector2 vector8 = Vector2.Lerp(vector4, vector5, 0.09f) + vector2 * 0.38f;
									Vector2 vector9 = Vector2.Lerp(vector4, vector5, 0.92f) + vector7 * 0.27f;
									uint col = Color(opacity * (0.24f + 0.1f * (float)(i % 3)), 213, 222, 216);
									d.AddQuadFilled(Map(vector8 + vector2 * 0.13f), Map(vector8 - vector2 * 0.13f), Map(vector9 - vector7 * 0.035f), Map(vector9 + vector7 * 0.035f), col);
								}
							}
							else if (style == 1 && num2 == 0)
							{
								d.AddQuadFilled(Map(vector4 + vector2), Map(vector4 + vector2 * 0.6f), Map(vector5 + vector7 * 0.6f), Map(vector5 + vector7), Color(opacity * 0.88f, 89, 187, 255));
							}
							else if (style == 2 && num2 < 2)
							{
								if (reference.lift)
								{
									d.AddCircleFilled(Map(vector4), x.Length() * num7, num13, 7);
								}
								if (i == path.Length - 1 || path[i + 1].lift)
								{
									d.AddCircleFilled(Map(vector5), x.Length() * num8, num13, 7);
								}
							}
						}
						if (num6 < 1f)
						{
							break;
						}
					}
				}
				return vector;
				Vector2 Map(Vector2 uv)
				{
					return c + x * (uv.X + ((style == 1) ? (0.062f * uv.Y) : 0f)) + y * uv.Y;
				}
			}
		}

		public Sheet30 sheet;

		private Sheet30 previousSheet;

		private bool custom;

		private bool brush;

		private bool intl;

		private bool kr;

		private bool ice28;

		private bool fire28;

		private bool layoutInk;

		private bool layoutClassic;

		private Glyph[] preview = Array.Empty<Glyph>();

		private readonly LineAnchor anchor;

		private readonly WorldHud hud;

		public VerseChannel.Verse line;

		private long leaving;

		private float releaseMs;

		private float hold26;

		private int layoutKey;

		private int face28;

		private int[] starts;

		private Glyph[] glyphs;

		private List<Pulse.Page> pages;

		private float width;

		private float near28;

		private float burst28;

		private float contact28;

		private bool seen28;

		private bool armed28;

		private long last28;

		private int shownKey25;

		private double elapsed25;

		public Layer26(WorldLyrics host) : this(host, null) {}

		internal Layer26(WorldLyrics host, LineAnchor continued)
		{
			anchor = continued ?? new LineAnchor();
			hud = host.hud5;
			custom = host.custom;
			brush = host.brush;
			intl = host.intl;
			kr = host.kr;
			ice28 = host.ice28;
			fire28 = host.fire28;
		}

		public void Retire(long time)
		{
			leaving = time;
			long num = line.fade - line.elapsed;
			bool flag = line.voice > 0 && line.fade == line.voice + 35;
			hold26 = (flag ? Math.Clamp(num, 0L, 2600L) : ((num <= 380) ? Math.Max(0L, num) : 0));
			releaseMs = (flag ? (hold26 + 780f) : ((float)((line.fade > 0 && num <= 380) ? Math.Clamp(line.duration - line.elapsed, 250L, 1160L) : 680)));
		}

		// Only a contiguous range phrase can inherit the world point. Layout,
		// timing, glyphs and effects always belong to the incoming layer.
		internal LineAnchor Continue(VerseChannel.Verse next) =>
			line.range && next.range && next.prior == line.key && anchor.Key == line.key
				? anchor : null;

		public bool Alive(long stamp)
		{
			return (double)(stamp - leaving) < (double)(releaseMs * (float)Stopwatch.Frequency) / 1000.0;
		}

		public Vector4 Box(Frame f)
		{
			if (anchor.Key == 0)
			{
				return default(Vector4);
			}
			Vector2 size = Viewport31(ImGui.GetMainViewport().Size, f.Projection);
			LineAnchor.Plane plane = new LineAnchor.Plane(anchor, f.View * f.Projection, size, Vector2.Zero, width);
			if (plane.Opacity(width, out var _) < 0.05f)
			{
				return default(Vector4);
			}
			return plane.Bounds26(width, size);
		}

		private static uint Color(float opacity, int red, int green, int blue)
		{
			return (uint)(red | (green << 8) | (blue << 16)) | ((uint)(255f * Math.Clamp(opacity, 0f, 1f)) << 24);
		}

		private static void Halo(ImDrawListPtr d, Vector2 p, float radius, float alpha, int r, int g, int b)
		{
			if (alpha < 0.015f || radius < 1f || !float.IsFinite(radius) || radius > 580f || !float.IsFinite(p.LengthSquared()))
			{
				return;
			}
			for (int num = 7; num >= 1; num--)
			{
				float num2 = (float)num / 7f;
				float num3 = alpha * (0.03f + 0.19f * (1f - num2) * (1f - num2));
				if (num3 > 0.004f)
				{
					d.AddCircleFilled(p, radius * num2, Color(num3, r, g, b), 18);
				}
			}
		}

		private static float Breath(float ms, float phase = 0f)
		{
			return 0.5f + 0.5f * MathF.Sin(ms * 0.0031f + phase);
		}

		private static void Spark(ImDrawListPtr d, Vector2 p, float radius, uint color)
		{
			Vector2 vector = new Vector2(radius * 0.64f, 0f);
			Vector2 vector2 = new Vector2(0f, radius);
			d.AddQuadFilled(p - vector2, p + vector * 0.37f, p + vector2, p - vector * 0.37f, color);
			d.AddQuadFilled(p - vector, p - vector2 * 0.24f, p + vector, p + vector2 * 0.24f, color);
		}

		private static void Paw(ImDrawListPtr d, Vector2 p, float em, uint color)
		{
			d.AddCircleFilled(p + new Vector2(0f, 0.052f) * em, em * 0.108f, color, 14);
			for (int i = 0; i < 4; i++)
			{
				float x = ((float)i - 1.5f) * 0.108f;
				d.AddCircleFilled(p + new Vector2(x, (i == 1 || i == 2) ? (-0.128f) : (-0.052f)) * em, em * 0.048f, color, 9);
			}
		}

		private static float Shine(float ms, float width, Glyph g)
		{
			return (ms % 2380f / 2380f * (width + 1f) - 0.5f - width * 0.5f - g.Center) / g.Advance + 0.5f;
		}

		private static uint Accent(int theme, float a)
		{
			return theme switch
			{
				0 => Color(a, 255, 171, 153),
				1 => Color(a, 153, 235, 217),
				_ => Color(a, 225, 183, 255),
			};
		}

		private unsafe Glyph Measure(ImFontPtr font, char ch)
		{
			string text = ((kr && ((ch >= '가' && ch <= '힣') || (ch >= '\u3130' && ch <= '\u318f') || (ch >= 'ᄀ' && ch <= 'ᇿ'))) ? "HuntMusic21-KR" : ((intl && (Pulse.Western(ch) || (ch > '\u007f' && ch < '\u0530') || (ch >= 'Ḁ' && ch <= '\u206f'))) ? "HuntMusic21-Intl" : null));
			if (ch >= ' ' && ch < '\u007f' && line.accent != 0)
			{
				if (line.accent == 1 && ice28)
				{
					text = "Ice28";
				}
				if (line.accent == 2 && fire28)
				{
					text = "Ember28";
				}
			}
			if (text != null)
			{
				ImFontPtr font2 = Renderer.GetFont(text);
				if (font2.NativePtr != null)
				{
					font = font2;
				}
			}
			if (char.IsLowSurrogate(ch) || char.IsControl(ch))
			{
				return default(Glyph);
			}
			string text2 = (char.IsHighSurrogate(ch) ? "·" : ch.ToString());
			float num = font.CalcTextSizeA(64f, float.MaxValue, 0f, text2).X / 64f;
			if (!float.IsFinite(num) || num < 0.02f)
			{
				num = 0.5f;
			}
			return new Glyph
			{
				sheet = sheet,
				cell = (sheet?.letters.IndexOf(ch) ?? (-1)),
				family = font,
				smooth = Pulse.Western(ch),
				Text = (char.IsWhiteSpace(ch) ? null : text2),
				Advance = num
			};
		}

		private void NextLine(ImFontPtr font, string text)
		{
			preview = Array.Empty<Glyph>();
			if (string.IsNullOrWhiteSpace(text))
			{
				return;
			}
			List<Glyph> list = new List<Glyph>();
			float num = 0f;
			foreach (char ch in text)
			{
				Glyph item = Measure(font, ch);
				if (!(item.Advance <= 0f))
				{
					bool num2 = num + item.Advance > 22.5f / Math.Max(1f, anchor.Scale);
					if (num2)
					{
						item = Measure(font, '…');
					}
					float num3 = item.Advance + 0.115f;
					item.Center = num + num3 * 0.5f;
					list.Add(item);
					num += num3;
					if (num2)
					{
						break;
					}
				}
			}
			preview = list.ToArray();
			for (int j = 0; j < preview.Length; j++)
			{
				preview[j].Center -= num * 0.5f;
			}
			width = Math.Max(width, num * 0.76f);
		}

		private void Layout(VerseChannel.Verse line, ImFontPtr font)
		{
			string text = line.text;
			starts = Pulse.Starts(text, line.beats, (line.voice > 0) ? line.voice : line.duration);
			glyphs = new Glyph[text.Length];
			float[] array = new float[text.Length];
			for (int i = 0; i < text.Length; i++)
			{
				glyphs[i] = Measure(font, text[i]);
				if (sheet == null && (line.ink || line.accent == 1 || line.accent == 2))
				{
					glyphs[i].hand = Hand27.Find(text[i]);
					if (glyphs[i].hand != null)
					{
						glyphs[i].Advance = 1f;
					}
				}
				if (glyphs[i].Advance > 0f)
				{
					array[i] = glyphs[i].Advance + (glyphs[i].smooth ? 0.022f : (line.ink ? 0.145f : 0.125f));
				}
			}
			pages = Pulse.Pages(text, starts, array, (int)line.duration, out width, 19.8f / Math.Max(1f, anchor.Scale));
			foreach (Pulse.Page page in pages)
			{
				float num = (0f - page.Width) * 0.5f;
				for (int j = page.First; j < page.End; j++)
				{
					glyphs[j].Center = num + array[j] * 0.5f;
					num += array[j];
				}
			}
			if (line.classic)
			{
				NextLine(font, line.next);
			}
			previousSheet = sheet;
			face28 = line.accent;
			layoutKey = line.key;
			layoutInk = line.ink;
			layoutClassic = line.classic;
		}

		private static void Ribbon31(ImDrawListPtr d, Vector2 p, Vector2 q, float thick, uint c)
		{
			Vector2 vector = q - p;
			if (!(vector.LengthSquared() < 0.0001f))
			{
				Vector2 vector2 = Vector2.Normalize(new Vector2(0f - vector.Y, vector.X)) * thick;
				d.AddQuadFilled(p - vector2, p + vector2, q + vector2, q - vector2, c);
			}
		}

		private static void Kitten31(ImDrawListPtr d, LineAnchor.Plane pl, float u, float v, int sign, float ms, float em, float alpha)
		{
			if (!(ms >= 530f))
			{
				float num = LineAnchor.Ease(ms / 180f);
				float num2 = ms / 530f;
				float opacity = alpha * LineAnchor.Ease(ms / 82f) * (1f - LineAnchor.Ease((ms - 240f) / 290f));
				Vector2 vector = pl.Map(u + 0.17f * (float)sign * (1f - num), v - 0.39f - 0.115f * MathF.Sin(num * 3.14f));
				Vector2 vector2 = new Vector2(em, 0f);
				Vector2 vector3 = new Vector2(0f, em);
				for (int i = -1; i <= 1; i += 2)
				{
					Vector2 vector4 = vector2 * i;
					float num3 = 0.065f * MathF.Sin(ms * 0.027f + (float)i);
					d.AddTriangleFilled(vector + vector4 * 0.085f, vector + vector4 * (0.35f + num3) - vector3 * (0.22f * num), vector + vector4 * 0.37f + vector3 * 0.1f, Color(opacity, 98, 32, 69));
					d.AddTriangleFilled(vector + vector4 * 0.14f, vector + vector4 * (0.325f + num3) - vector3 * (0.175f * num), vector + vector4 * 0.332f + vector3 * 0.067f, Color(opacity, 255, 157, 194));
				}
				float num4 = LineAnchor.Ease((ms - 68f) / 450f);
				Vector2 p = pl.Map(u + (float)sign * (0.24f + 0.21f * num4), v - 0.54f - 0.39f * num4);
				if (num2 > 0.14f)
				{
					Heart(d, p, em * 0.125f * MathF.Sin(3.14f * (num2 - 0.14f) / 0.86f), Color(opacity, 255, 173, 207));
				}
			}
		}

		private static void Tide31(ImDrawListPtr d, LineAnchor.Plane pl, float width, float baseline, float em, float t, float a)
		{
			if (t >= 1f || t <= 0f)
			{
				return;
			}
			float num = width * (t - 0.5f);
			float num2 = MathF.Sin(t * MathF.PI) * a;
			Vector2 vector = pl.Map(num, baseline + 0.4f);
			Spark(d, vector, em * 0.16f, Color(num2, 209, 255, 243));
			for (int i = 0; i < 2; i++)
			{
				Vector2 p = vector;
				for (int j = 1; j <= 24; j++)
				{
					float num3 = (float)j / 24f;
					float num4 = num3 * Math.Min(3.9f, width * t);
					float num5 = 0.41f + (0.065f + (float)i * 0.042f) * MathF.Sin(num4 * 5f - t * 8f + (float)(i * 2)) * num3;
					Vector2 vector2 = pl.Map(num - num4, baseline + num5);
					Ribbon31(d, p, vector2, Math.Max(0.48f, em * 0.024f) * (1f - num3 * 0.7f), Color(num2 * (1f - num3), 109 + i * 95, 254, 231));
					p = vector2;
				}
			}
		}

		private static void Splash31(ImDrawListPtr d, LineAnchor.Plane pl, float x, float y, float ms, float em, float a, int seed)
		{
			if (ms >= 430f || ms < 0f)
			{
				return;
			}
			float num = ms / 430f;
			float num2 = 1f - (1f - num) * (1f - num);
			float num3 = a * (1f - LineAnchor.Ease(num));
			Vector2 vector = pl.Map(x, y);
			for (int i = 0; i < 2; i++)
			{
				float num4 = em * (0.09f + (0.49f - 0.12f * (float)i) * num2);
				Vector2 vector2 = default(Vector2);
				for (int j = 0; j <= 18; j++)
				{
					float num5 = (float)j * MathF.PI / 9f;
					float num6 = num4 * (1f + 0.105f * MathF.Sin(num5 * 5f + (float)seed) + 0.06f * MathF.Sin(num5 * 3f + (float)i));
					Vector2 vector3 = vector + new Vector2(MathF.Cos(num5), MathF.Sin(num5) * 0.76f) * num6;
					if (j > 0)
					{
						d.AddTriangleFilled(vector, vector2, vector3, Color(num3 * (0.08f + 0.035f * (float)i), 25, 46, 46));
						if ((j + seed + i) % 6 != 1)
						{
							Ribbon31(d, vector2, vector3, em * 0.021f, Color(num3 * 0.33f, 31, 54, 56));
						}
					}
					vector2 = vector3;
				}
			}
			for (int k = 0; k < 7; k++)
			{
				float x2 = (float)k * 2.4f + (float)seed * 1.29f;
				float num7 = (0.61f + 0.17f * MathF.Sin((float)seed + (float)k * 2.1f)) * num2;
				float num8 = num7 * MathF.Cos(x2);
				float num9 = num7 * MathF.Sin(x2) + num * num * 0.27f;
				Vector2 vector4 = pl.Map(x + num8, y + num9);
				Vector2 p = pl.Map(x + num8 * 0.74f, y + num9 * 0.74f);
				uint num10 = Color(num3, 10, 19, 21);
				float num11 = Math.Max(0.51f, em * (0.044f + 0.018f * MathF.Cos(x2)) * (1f - num));
				d.AddCircleFilled(vector4, num11 * 1.9f, Color(num3 * 0.64f, 222, 232, 224), 8);
				Ribbon31(d, p, vector4, num11 * 0.6f, num10);
				d.AddCircleFilled(vector4, num11 * 1.35f, num10, 8);
				d.AddCircleFilled(vector4, num11 * 0.7f, Color(num3, 7, 15, 18), 8);
			}
		}

		private static void Seal31(ImDrawListPtr d, Vector2 center, float em, float ms, float a)
		{
			if (!(ms <= 0f))
			{
				float num = LineAnchor.Ease(ms / 198f);
				float num2 = MathF.Sin(num * MathF.PI);
				Vector2 vector = center + new Vector2(0.11f, -0.54f) * (1f - num) * em;
				Vector2 vector2 = new Vector2(1f, 0.1f) * em * (0.198f + 0.19f * (1f - num));
				Vector2 vector3 = new Vector2(0f - vector2.Y, vector2.X);
				Halo(d, vector, em * (0.44f + num2 * 0.18f), a * (0.42f + num2 * 0.31f), 245, 237, 218);
				uint num3 = Color(num * a, 255, 233, 173);
				d.AddQuadFilled(vector - vector2 - vector3, vector + vector2 - vector3, vector + vector2 + vector3, vector - vector2 + vector3, num3);
				vector2 *= 0.88f;
				vector3 *= 0.88f;
				d.AddQuadFilled(vector - vector2 - vector3, vector + vector2 - vector3, vector + vector2 + vector3, vector - vector2 + vector3, Color(num * a, 178, 31, 22));
				Ribbon31(d, vector - vector3 * 0.64f, vector + vector3 * 0.5f, em * 0.019f, num3);
				Ribbon31(d, vector - vector2 * 0.57f - vector3 * 0.24f, vector - vector2 * 0.57f + vector3 * 0.49f, em * 0.019f, num3);
				Ribbon31(d, vector + vector2 * 0.57f - vector3 * 0.24f, vector + vector2 * 0.57f + vector3 * 0.49f, em * 0.019f, num3);
				Ribbon31(d, vector - vector2 * 0.64f + vector3 * 0.49f, vector + vector2 * 0.64f + vector3 * 0.49f, em * 0.019f, num3);
			}
		}

		private void Classic(ImDrawListPtr d, ImFontPtr font, LineAnchor.Plane plane, int pageIndex, float ms, float alpha, float stroke)
		{
			Pulse.Page page = pages[pageIndex];
			bool flag = pageIndex + 1 < pages.Count;
			bool flag2 = flag || preview.Length != 0;
			float num = (flag2 ? (-0.38f) : 0f);
			float num2 = (0f - page.Width) * 0.5f - 0.43f;
			float num3 = Vector2.Distance(plane.Map(num2, num - 0.5f), plane.Map(num2, num + 0.5f));
			float num4 = ms - (float)page.Begin;
			float num5 = Math.Clamp((float)(page.Until - page.Begin) * 0.26f, 150f, 575f);
			float num6 = Math.Clamp(num4 / num5, 0f, 1f);
			float num7 = 1f - LineAnchor.Ease(num4 / 330f);
			Vector2 p = plane.Map(num2, num + num7 * 0.42f);
			Tide31(d, plane, page.Width, num, num3, num6, alpha);
			float num8 = Breath(ms);
			Halo(d, p, num3 * (0.68f + 0.12f * num8), alpha * (0.62f + 0.23f * num8), 108, 234, 238);
			Moon(d, p, num3 * (1f - 0.37f * num7), alpha);
			for (int i = 0; i < 3; i++)
			{
				float num9 = 0.055f * MathF.Sin(ms * 0.003f + (float)i * 1.84f);
				Vector2 vector = plane.Map(num2 + num9, num + 0.38f + 0.083f * (float)i);
				Vector2 vector2 = plane.Map(num2 + num9 + 0.19f - 0.045f * (float)i, num + 0.38f + 0.083f * (float)i) - vector;
				Vector2 vector3 = new Vector2(0f, Math.Max(0.52f, num3 * 0.019f));
				d.AddQuadFilled(vector - vector2, vector - vector3, vector + vector2, vector + vector3, Color(alpha * (0.66f - 0.14f * (float)i), 163, 248, 233));
			}
			Color(alpha, 2, 12, 35);
			uint num10 = Color(alpha * 0.5f, 6, 13, 22);
			Color(alpha, 255, 253, 248);
			Color(alpha, 74, 255, 229);
			int num11 = page.First;
			while (num11 < page.End)
			{
				int j;
				for (j = num11 + 1; j < page.End && starts[j] == starts[num11]; j++)
				{
				}
				float num12 = ((j != page.End) ? starts[j] : ((line.voice > 0) ? Math.Min(page.Until, line.voice) : page.Until));
				float num13 = Math.Clamp((ms - (float)starts[num11]) / Math.Max(1f, num12 - (float)starts[num11]), 0f, 1f);
				float num14 = glyphs[num11].Center - glyphs[num11].Advance * 0.5f;
				float num15 = glyphs[j - 1].Center + glyphs[j - 1].Advance * 0.5f;
				float num16 = num14 + (num15 - num14) * num13;
				if (ms >= (float)starts[num11] && ms < num12)
				{
					Vector2 vector4 = plane.Map(num16, num + 0.425f);
					Halo(d, vector4, num3 * 0.41f, alpha * 0.83f, 70, 254, 218);
					Vector2 vector5 = plane.Map(num16 + 0.22f, num + 0.425f) - vector4;
					Vector2 vector6 = new Vector2(0f, Math.Max(0.8f, num3 * 0.035f));
					d.AddQuadFilled(vector4 - vector5, vector4 - vector6, vector4 + vector5, vector4 + vector6, Color(0.91f * alpha, 159, 255, 236));
					d.AddCircleFilled(vector4, num3 * 0.044f, Color(alpha, 236, 255, 246), 10);
				}
				for (int k = num11; k < j; k++)
				{
					ref Glyph reference = ref glyphs[k];
					if (reference.Text != null)
					{
						float fraction = ((num13 <= 0f) ? 0f : ((num13 >= 1f) ? 1f : Math.Clamp((num16 - reference.Center) / reference.Advance + 0.5f, 0f, 1f)));
						float num17 = 0.5f + reference.Center / Math.Max(0.01f, page.Width);
						float num18 = LineAnchor.Ease((num6 - num17 * 0.76f + 0.022f) / 0.25f);
						if (ms >= (float)starts[k])
						{
							num18 = Math.Max(num18, LineAnchor.Ease((ms - (float)starts[k] + 65f) / 124f));
						}
						if (!(num18 <= 0.001f))
						{
							float num19 = num18 * alpha;
							float v = num + (1f - num18) * (0.4f + 0.085f * MathF.Sin((float)k * 1.7f));
							reference.Paint(d, font, plane, reference.Center, v, 1f, stroke, Color(num19, 255, 253, 248), Color(num19, 2, 12, 35), Color(0.5f * num19, 6, 13, 22), fraction, Color(num19, 74, 255, 229), Color(num19 * (0.52f + 0.38f * (1f - num18)), 41, 244, 255), Shine(ms, page.Width, reference));
						}
					}
				}
				num11 = j;
			}
			if (!flag2 || leaving != 0L || num6 < 0.4f)
			{
				return;
			}
			alpha *= LineAnchor.Ease((num6 - 0.4f) / 0.6f);
			num10 = Color(alpha * 0.5f, 6, 13, 22);
			Glyph[] array = (flag ? glyphs : preview);
			int num20 = (flag ? pages[pageIndex + 1].First : 0);
			int num21 = (flag ? pages[pageIndex + 1].End : preview.Length);
			for (int l = num20; l < num21; l++)
			{
				ref Glyph reference2 = ref array[l];
				if (reference2.Text != null)
				{
					reference2.Paint(d, font, plane, reference2.Center * 0.76f, 0.71f, 0.76f, stroke * 0.88f, Color(alpha * 0.96f, 222, 252, 255), Color(alpha * 0.96f, 2, 10, 33), num10, 0f, 0u, Color(alpha * 0.27f, 110, 232, 255));
				}
			}
		}

		private static void Bell(ImDrawListPtr d, Vector2 p, float em, float a, int theme)
		{
			Vector2 vector = new Vector2(em, 0f);
			Vector2 vector2 = new Vector2(0f, em);
			uint col = Color(0.91f * a, 103, 58, 58);
			uint col2 = Color(a, 255, 203, 113);
			d.AddCircleFilled(p - vector2 * 0.21f, em * 0.075f, col2, 10);
			d.AddCircleFilled(p, em * 0.235f, col, 18);
			d.AddCircleFilled(p, em * 0.202f, col2, 18);
			d.AddQuadFilled(p - vector * 0.24f - vector2 * 0.08f, p + vector * 0.24f - vector2 * 0.08f, p + vector * 0.24f - vector2 * 0.015f, p - vector * 0.24f - vector2 * 0.015f, Accent(theme, a));
			d.AddCircleFilled(p + vector2 * 0.069f, em * 0.05f, col, 10);
			d.AddQuadFilled(p - vector * 0.019f + vector2 * 0.08f, p + vector * 0.019f + vector2 * 0.08f, p + vector * 0.019f + vector2 * 0.21f, p - vector * 0.019f + vector2 * 0.21f, col);
			Spark(d, p - vector * 0.11f - vector2 * 0.13f, em * 0.101f, Color(a, 255, 255, 221));
		}

		private static void Moon(ImDrawListPtr d, Vector2 p, float em, float a)
		{
			Vector2 vector = new Vector2(0.91f, -0.41f) * em * 0.279f;
			Vector2 vector2 = new Vector2(0.41f, 0.91f) * em * 0.279f;
			Vector2 vector3 = p - vector2;
			Vector2 vector4 = vector3;
			for (int i = 1; i <= 14; i++)
			{
				float x = (float)i * MathF.PI / 14f;
				Vector2 vector5 = p - vector2 * MathF.Cos(x);
				Vector2 vector6 = vector * MathF.Sin(x);
				Vector2 vector7 = vector5 - vector6;
				Vector2 vector8 = vector5 - 0.24f * vector6;
				switch (i)
				{
				case 1:
					d.AddTriangleFilled(vector4, vector8, vector7, Color(a, 201, 255, 236));
					break;
				case 14:
					d.AddTriangleFilled(vector3, vector4, vector5, Color(a, 201, 255, 236));
					break;
				default:
					d.AddQuadFilled(vector3, vector4, vector8, vector7, Color(a, 201, 255, 236));
					break;
				}
				vector3 = vector7;
				vector4 = vector8;
			}
			Spark(d, p + vector * 0.5f - vector2 * 0.29f, em * 0.125f, Color(a, 255, 245, 194));
		}

		private static void Pen(ImDrawListPtr d, Vector2 tip, float em, float a, float t)
		{
			float pressure = MathF.Sin(MathF.PI * t);
			Vector2 y = Vector2.Normalize(new Vector2(0.47f + 0.13f * MathF.Sin(5.7f * t), -1f)) * em;
			Vector2 x = new Vector2(0f - y.Y, y.X);
			uint num = Color(a, 31, 20, 28);
			uint c = Color(a, 255, 217, 132);
			uint c2 = Color(a, 187, 118, 55);
			Halo(d, tip, em * 0.38f, a * 0.77f, 217, 233, 222);
			Strip(-0.088f, 0.088f, 0.38f, 1.74f, num);
			Strip(-0.069f, 0.073f, 0.48f, 1.68f, Color(a, 123, 52, 21));
			Strip(-0.058f, 0.037f, 0.49f, 1.66f, Color(a, 201, 113, 45));
			Strip(-0.043f, -0.012f, 0.5f, 1.66f, Color(a, 252, 193, 103));
			Strip(0.01f, 0.021f, 0.53f, 1.63f, Color(a, 161, 74, 27));
			for (int i = 0; i < 3; i++)
			{
				float num2 = i switch
				{
					1 => 1.17f,
					0 => 0.58f,
					_ => 1.62f,
				};
				Strip(-0.087f, 0.087f, num2, num2 + 0.049f, num);
				Strip(-0.081f, 0.078f, num2 + 0.014f, num2 + 0.034f, c2);
				Strip(-0.05f, -0.006f, num2 + 0.014f, num2 + 0.034f, c);
			}
			Strip(-0.104f, 0.104f, 0.392f, 0.556f, num);
			Strip(-0.078f, 0.06f, 0.398f, 0.545f, Color(a, 36, 77, 76));
			Strip(-0.052f, -0.024f, 0.405f, 0.535f, Color(a, 93, 167, 147));
			Strip(-0.103f, 0.103f, 0.389f, 0.416f, c);
			Strip(-0.099f, 0.099f, 0.535f, 0.562f, c);
			Strip(-0.096f, 0.096f, 1.695f, 1.734f, c);
			d.AddCircleFilled(P(0f, 1.795f), em * 0.08f, num, 12);
			d.AddCircleFilled(P(-0.008f, 1.8f), em * 0.052f, Color(a, 109, 218, 184), 10);
			d.AddCircleFilled(P(-0.025f, 1.819f), em * 0.018f, Color(a, 255, 249, 206), 8);
			for (int j = 0; j < 9; j++)
			{
				float num3 = -1f + (float)j * 2f / 9f;
				float pos = num3 + 2f / 9f;
				float num4 = 0.29f + 0.055f * (float)(j % 3) + pressure * 0.095f;
				for (int k = 0; k < 5; k++)
				{
					float k2 = k switch
					{
						3 => 0.78f,
						2 => 0.61f,
						1 => num4,
						0 => 0f,
						_ => 0.91f,
					};
					float k3 = k switch
					{
						3 => 0.91f,
						2 => 0.78f,
						1 => 0.61f,
						0 => num4,
						_ => 1f,
					};
					int num5 = (int)(MathF.Abs(num3 + 0.32f) * 65f) + j % 3 * 8;
					uint col = k switch
					{
						1 => Color(a, 122 - num5 / 2, 98 - num5 / 2, 82 - num5 / 3),
						0 => Color(a, 12 + j, 19 + j * 2, 28 + j * 2),
						_ => Color(a, 255 - num5, 239 - num5, 202 - num5),
					};
					d.AddQuadFilled(Hair(num3, k2), Hair(num3, k3), Hair(pos, k3), Hair(pos, k2), col);
				}
			}
			d.AddCircleFilled(tip, em * 0.043f, Color(a, 8, 17, 18), 8);
			for (int l = 0; l < 3; l++)
			{
				float num6 = (t + (float)l * 0.34f) % 1f;
				d.AddCircleFilled(tip + new Vector2(-0.32f * num6, 0.32f * num6 * num6 - 0.1f * (float)l) * em, em * 0.035f * (1f - num6), Color(a * (1f - num6), 12, 26, 27), 8);
			}
			Vector2 Hair(float num10, float num8)
			{
				float num7 = (0.072f + 0.034f * pressure) * MathF.Pow(Math.Max(0.0001f, num8), 0.65f) * (1f + 0.45f * MathF.Sin(num8 * MathF.PI));
				float num9 = (0.048f + pressure * 0.036f) * MathF.Sin(MathF.PI * num8);
				return P(num7 * num10 + num9, 0.397f * num8);
			}
			Vector2 P(float u, float v)
			{
				return tip + x * u + y * v;
			}
			void Strip(float u, float r, float low, float high, uint col2)
			{
				d.AddQuadFilled(P(u, low), P(u, high), P(r, high), P(r, low), col2);
			}
		}

		private static void Heart(ImDrawListPtr d, Vector2 p, float r, uint c)
		{
			Vector2 vector = new Vector2(r * 0.42f, 0f);
			Vector2 vector2 = new Vector2(0f, r * 0.32f);
			d.AddCircleFilled(p - vector - vector2, 0.55f * r, c, 12);
			d.AddCircleFilled(p + vector - vector2, 0.55f * r, c, 12);
			d.AddTriangleFilled(p - vector * 2.16f - vector2 * 0.4f, p + vector * 2.16f - vector2 * 0.4f, p + vector2 * 3.12f, c);
		}

		private static float Wave(float x, float half, float bow)
		{
			float num = x / Math.Max(0.01f, half);
			return bow * num * num;
		}

		private static void Facet28(ImDrawListPtr d, Vector2 p, float r, uint hi, uint lo)
		{
			Vector2 vector = new Vector2(0f, r);
			Vector2 vector2 = new Vector2(r * 0.49f, r * 0.1f);
			d.AddTriangleFilled(p - vector, p + vector2, p + vector, lo);
			d.AddTriangleFilled(p - vector, p + vector, p - vector2, hi);
		}

		private void React28(ImDrawListPtr d, LineAnchor.Plane plane, Frame f, long stamp, float age, float em, float span, float a)
		{
			float num = ((last28 == 0L) ? 0f : Math.Clamp((float)(stamp - last28) / (float)Stopwatch.Frequency, 0f, 0.1f));
			last28 = stamp;
			Vector3 vector = f.Hunter - anchor.Point;
			Vector3 right = anchor.Right;
			right.Y = 0f;
			vector.Y = 0f;
			float num2 = Math.Clamp(Vector3.Dot(vector, right) / Math.Max(0.01f, right.LengthSquared()), -0.5f * span, 0.5f * span);
			float num3 = (vector - num2 * right).Length();
			float num4 = Math.Abs(f.Hunter.Y + 110f - anchor.Point.Y);
			float num5 = LineAnchor.Ease((235f - num3) / 175f) * LineAnchor.Ease((315f - num4) / 155f);
			if (!float.IsFinite(num5))
			{
				return;
			}
			near28 += (num5 - near28) * (1f - MathF.Exp((0f - num) * 9f));
			burst28 = Math.Max(0f, burst28 - num / 1.15f);
			if (leaving == 0L)
			{
				if (num3 > 128f)
				{
					armed28 = true;
				}
				if (seen28 && armed28 && num3 < 84f && num4 < 240f)
				{
					contact28 = num2;
					armed28 = false;
					burst28 = 1f;
				}
			}
			seen28 = true;
			bool flag = line.accent == 1;
			bool flag2 = line.accent == 2;
			if (near28 < 0.02f && burst28 <= 0f && !flag && !flag2)
			{
				return;
			}
			int num6 = (line.ink ? 203 : (flag ? 124 : (line.classic ? 96 : 255)));
			int num7 = (line.ink ? 224 : (flag2 ? 206 : ((flag || line.classic) ? 243 : 160)));
			int num8 = (line.ink ? 217 : (flag ? 255 : (line.classic ? 215 : (flag2 ? 87 : 210))));
			float num9 = a * LineAnchor.Ease(age / 210f);
			float num10 = (line.classic ? 1.39f : 0.78f);
			for (int i = 0; i < 10; i++)
			{
				float num11 = age * 0.001f * (flag2 ? 1.8f : 1.24f) + (float)i * 4.17f;
				float num12 = (((float)i + 0.5f) / 10f - 0.5f) * (span + 1.35f) + MathF.Sin(num11) * (flag2 ? 0.37f : 0.15f);
				float num13 = Wave(num12, span * 0.5f, anchor.Bow) + ((i % 2 == 0) ? num10 : (-0.78f)) + 0.13f * MathF.Cos(num11);
				if (flag)
				{
					num13 += (age * 0.00049f + (float)i * 0.714f) % 1f * 0.44f - 0.22f;
				}
				else if (flag2)
				{
					num13 += 0.21f * MathF.Sin(num11 * 1.37f);
				}
				Vector2 vector2 = plane.Map(num12, num13);
				float num14 = num9 * (0.58f + 0.36f * MathF.Sin(num11 * 1.4f)) * Math.Min(1f, near28 * 1.14f + ((flag || flag2) ? 0.64f : 0f));
				if (!(num14 < 0.025f))
				{
					if (flag2 || i % 3 == 0)
					{
						Halo(d, vector2, em * (0.18f + 0.15f * near28), num14 * 0.75f, num6, num7, num8);
					}
					if (flag)
					{
						Facet28(d, vector2, em * (0.083f + 0.05f * near28), Color(num14, 236, 255, 255), Color(num14, 82, 174, 255));
					}
					else if (flag2)
					{
						d.AddCircleFilled(vector2, 0.046f * em, Color(num14, 255, 255, 184), 8);
					}
					else if (line.ink)
					{
						d.AddCircleFilled(vector2, 0.057f * em, Color(num14 * 0.7f, 229, 235, 222), 9);
						d.AddCircleFilled(vector2, 0.041f * em, Color(num14, 9, 22, 24), 9);
					}
					else
					{
						Spark(d, vector2, 0.084f * em, Color(num14, num6, num7, num8));
					}
				}
			}
			if (burst28 <= 0f)
			{
				return;
			}
			float num15 = 1f - burst28;
			for (int j = 0; j < 12; j++)
			{
				float num16 = (((j & 1) == 0) ? 1 : (-1));
				float num17 = Math.Clamp(contact28 + num16 * (0.12f + (1f - MathF.Pow(1f - num15, 2f)) * (0.56f + (float)(j % 7) * 0.54f)), (0f - span) * 0.5f - 1f, span * 0.5f + 1f);
				float num18 = Wave(num17, span * 0.5f, anchor.Bow) + (float)((j % 4 >= 2) ? 1 : (-1)) * (0.75f + num15 * (0.6f + 0.16f * (float)(j * 3 % 11)));
				if (line.classic && num18 > 0f)
				{
					num18 += 0.62f;
				}
				Vector2 vector3 = plane.Map(num17, num18);
				float num19 = num9 * burst28;
				Halo(d, vector3, em * 0.21f, num19 * 0.48f, num6, num7, num8);
				if (flag)
				{
					Facet28(d, vector3, em * 0.12f, Color(num19, 224, 255, 255), Color(num19, 109, 208, 255));
				}
				else if (line.ink)
				{
					d.AddCircleFilled(vector3, em * (0.024f + 0.046f * burst28), Color(num19, 12, 26, 28), 10);
				}
				else if (!line.classic && !flag2 && j % 3 == 1)
				{
					Heart(d, vector3, em * 0.087f, Color(num19, 255, 152, 194));
				}
				else
				{
					Spark(d, vector3, em * 0.11f, Color(num19, 255, 255, 198));
				}
			}
		}

		private static void Ray29(ImDrawListPtr d, Vector2 p, Vector2 q, float w, uint c)
		{
			Vector2 vector = q - p;
			if (!(vector.LengthSquared() < 0.001f))
			{
				Vector2 vector2 = Vector2.Normalize(new Vector2(0f - vector.Y, vector.X)) * w;
				d.AddQuadFilled(p + vector2, p - vector2, q - vector2 * 0.45f, q + vector2 * 0.45f, c);
			}
		}

		private static void Prism29(ImDrawListPtr d, Vector2 p, float size, float theta, float a)
		{
			Vector2 vector = new Vector2(MathF.Cos(theta), MathF.Sin(theta)) * size;
			Vector2 vector2 = new Vector2(0f - vector.Y, vector.X) * 0.38f;
			d.AddTriangleFilled(p - vector, p + vector2, p + vector, Color(a, 117, 202, 255));
			d.AddTriangleFilled(p - vector, p + vector, p - vector2, Color(a, 233, 255, 255));
			d.AddTriangleFilled(p - vector2, p + vector2, p + vector * 0.34f, Color(a * 0.83f, 57, 164, 252));
		}

		private void Aurora38(ImDrawListPtr d,ImFontPtr font,LineAnchor.Plane pl,Pulse.Page page,
            float ms,float age,float a,float em,float stroke)
        {
            bool petal=line.accent==3, gold=line.accent==4;
            float half=page.Width*.5f;
            float open=LineAnchor.Ease(age/280f);
            float travel=LineAnchor.Ease(age/Math.Max(350f,page.Until-page.Begin));
            float front=-half;
            uint edge=petal?Color(a,86,21,55):gold?Color(a,53,20,11):Color(a,22,22,75);
            uint shade=Color(.52f*a,13,8,32);
            uint accent=petal?Color(a,255,153,193):gold?Color(a,255,174,65):Color(a,138,239,255);
            uint paper=petal?Color(a,255,243,246):gold?Color(a,255,242,189):Color(a,246,239,255);
            for(int i=page.First;i<page.End;i++){
                ref Glyph g=ref glyphs[i];
                float t=ms-starts[i];
                if(t<0)break;
                if(g.Text==null)continue;
                float u=g.Center;
                float v=Wave(u,half,anchor.Bow);
                float duration=Math.Clamp(i+1<page.End?starts[i+1]-starts[i]:page.Until-starts[i],90,680);
                float f=LineAnchor.Ease(t/duration);
                float intro=LineAnchor.Ease(t/(g.smooth?100f:205f));
                front=u+(f-.5f)*g.Advance;
                float raise=(1-intro)*(g.smooth?.025f:petal?-.23f:gold?.095f:.15f);
                uint light=petal?Color(a*(.18f+.32f*(1-f)),255,84,151):gold?Color(a*(.16f+.46f*(1-f)),255,105,13):Color(a*(.25f+.22f*Breath(age,i)),110,69,244);
                g.Paint(d,font,pl,u,v+raise,1f,stroke,paper,edge,shade,f,accent,light,Shine(age,page.Width,g));
                if(t<380 && !g.smooth){
                    Vector2 p=pl.Map(front,v+.55f);
                    if(gold){
                        for(int k=0;k<3;k++){
                            var dir=new Vector2(.82f-.23f*k,-.56f-.24f*k);
                            Vector2 q=p+dir*em*(t/430f);
                            Ray29(d,q,q+dir*em*.19f,.023f*em,Color(a*(1-t/380f),255,186,68));
                        }
                    }else if(!petal)Spark(d,p,em*.135f*(1-t/380f),paper);
                }
            }
            if(petal){
                // Petals have different trajectories but keep deterministic phases within a line.
                for(int i=0;i<10;i++){
                    float t=(age*.00039f+i*.317f)%1f;
                    float phase=i*2.4f+t*6.28f;
                    float x=(-.92f+1.84f*((i*.618f)%1f))*half+.32f*MathF.Sin(phase);
                    float y=-1.24f+2.38f*t;
                    if(Math.Abs(y)<.50f && i%2==0)continue;
                    Vector2 p=pl.Map(x,y), axis=new Vector2(MathF.Cos(phase),MathF.Sin(phase))*em*(.083f+.018f*(i%3));
                    Vector2 side=new Vector2(-axis.Y,axis.X)*(.45f+.24f*MathF.Sin(phase*1.4f));
                    float alpha=a*open*MathF.Sin(t*MathF.PI);
                    d.AddQuadFilled(p-axis,p+side,p+axis,p-side,Color(alpha,255,141,189));
                    d.AddTriangleFilled(p-axis,p+side,p+axis*.5f,Color(alpha,255,235,238));
                }
            }else if(gold){
                var start=pl.Map(-half-.28f,.81f);
                var end=pl.Map(front+.12f,.61f);
                Ray29(d,start,end,em*.028f,Color(open*a,255,170,55));
                Ray29(d,end,end+new Vector2(.45f,-.28f)*em,.055f*em,paper);
                Halo(d,end,em*.31f,a*.82f,255,117,18);
            }else{
                Vector2 last=default;
                for(int j=0;j<=26;j++){
                    float t=j/26f;
                    Vector2 q=pl.Map((2*t-1)*(half+.27f),.69f+.105f*MathF.Sin(6.28f*t+age*.0016f));
                    if(j>0)d.AddLine(last,q,Color(open*a*(t<travel?.74f:.26f),157,178,255),Math.Max(1f,em*.026f));
                    if(j%5==0)Spark(d,q,em*(.065f+.065f*Breath(age,j)),paper);
                    last=q;
                }
                var comet=pl.Map((2*travel-1)*(half+.27f),.69f+.105f*MathF.Sin(6.28f*travel+age*.0016f));
                Halo(d,comet,.39f*em,a,90,198,255);Spark(d,comet,.23f*em,paper);
            }
        }


        private void Frost29(ImDrawListPtr d, ImFontPtr font, LineAnchor.Plane plane, Pulse.Page page, float ms, float age, float a, float em, float stroke, float release)
		{
			float num = page.Width * 0.5f;
			float num2 = a * LineAnchor.Ease(age / 155f);
			Vector2 p = plane.Map(0f - num - 0.49f, anchor.Bow);
			Halo(d, p, em * 0.48f, num2 * 0.62f, 72, 190, 255);
			for (int i = 0; i < 3; i++)
			{
				Prism29(d, p, em * (0.235f + 0.052f * MathF.Sin(age * 0.003f)), age * 0.00068f + (float)i * 1.0472f, num2);
			}
			float num3 = LineAnchor.Ease((0.72f - release) / 0.72f);
			for (int j = page.First; j < page.End; j++)
			{
				ref Glyph reference = ref glyphs[j];
				float num4 = ms - (float)starts[j];
				if (num4 < 0f)
				{
					break;
				}
				if (reference.Text == null)
				{
					continue;
				}
				float center = reference.Center;
				float num5 = Wave(center, num, anchor.Bow);
				Vector2 vector = plane.Map(center, num5);
				float num6 = LineAnchor.Ease((num4 + 12f) / (float)(reference.smooth ? 130 : 215));
				float num7 = 1f - num6;
				float num8 = Shine(age * 1.63f, page.Width, reference);
				float num9 = a * LineAnchor.Ease((num4 + 5f) / 100f);
				float num10 = num7 * 0.73f + num3 * 0.9f;
				if ((num4 < 305f || num3 > 0f) && !reference.smooth)
				{
					for (int k = 0; k < 5; k++)
					{
						float num11 = (float)j * 2.21f + (float)k * 1.257f;
						Vector2 vector2 = new Vector2(MathF.Cos(num11), MathF.Sin(num11));
						float num12 = LineAnchor.Ease(num4 / 290f);
						float num13 = ((num3 > 0f) ? (0.37f + num3 * (0.47f + 0.08f * (float)k)) : (0.21f + (1f - num12) * (0.6f + 0.06f * (float)k)));
						Vector2 vector3 = vector + vector2 * num13 * em;
						float num14 = num2 * ((num3 > 0f) ? 1f : (1f - num12));
						Prism29(d, vector3, em * (0.094f + 0.048f * (float)(k % 3)), num11 + num10 * 1.92f, num14);
						Ray29(d, vector3, vector3 + vector2 * em * 0.29f, em * 0.017f, Color(num14 * 0.55f, 136, 225, 255));
					}
				}
				if (reference.hand != null)
				{
					Vector2 x = (plane.Map(center + 0.5f, num5) - plane.Map(center - 0.5f, num5)) * 1.025f;
					Vector2 y = (plane.Map(center, num5 + 0.5f) - plane.Map(center, num5 - 0.5f)) * 1.04f;
					reference.hand.Write(d, vector, x, y, 1f, num9, num8, 1, near28, num10);
				}
				else
				{
					reference.Paint(d, font, plane, center, num5, 1.02f, stroke, Color(num9, 227, 252, 255), Color(num9, 5, 24, 58), Color(num9 * 0.5f, 4, 10, 18), 0f, 0u, Color(num9 * (0.47f + near28 * 0.22f), 68, 203, 255), num8);
				}
				if (num4 < 405f && !reference.smooth && num3 == 0f)
				{
					float num15 = Math.Max(0f, 1f - Math.Abs(num4 - 196f) / 174f);
					Vector2 vector4 = plane.Map(center, num5 + 0.57f);
					Halo(d, vector4, 0.32f * em, num15 * a * 0.87f, 82, 211, 255);
					for (int l = -1; l <= 1; l++)
					{
						Ray29(d, vector4, vector4 + em * new Vector2((float)l * 0.24f, 0.11f + 0.11f * (float)(1 - Math.Abs(l))), em * 0.019f, Color(num15 * a, 201, 246, 255));
					}
				}
			}
		}

		private void Lantern29(ImDrawListPtr d, ImFontPtr font, LineAnchor.Plane plane, Pulse.Page page, float ms, float age, float a, float em, float stroke, float release)
		{
			float num = page.Width * 0.5f;
			float num2 = a * LineAnchor.Ease(age / 160f);
			float num3 = LineAnchor.Ease((0.8f - release) / 0.8f);
			float num4 = 0f - num - 0.32f;
			for (int i = page.First; i < page.End; i++)
			{
				ref Glyph reference = ref glyphs[i];
				float num5 = ms - (float)starts[i];
				if (num5 < 0f)
				{
					break;
				}
				if (reference.Text != null)
				{
					float num6 = ((i + 1 < page.End) ? starts[i + 1] : Math.Min(page.Until, (line.voice > starts[i]) ? line.voice : page.Until)) - starts[i];
					float num7 = Math.Clamp(num6 * 0.79f, reference.smooth ? 65 : 100, reference.smooth ? 145 : 410);
					float num8 = LineAnchor.Ease((num5 + 22f) / num7);
					float center = reference.Center;
					float num9 = Wave(center, num, anchor.Bow);
					float num10 = a * LineAnchor.Ease((num5 + 25f) / 120f);
					float num11 = num3 * (0.21f + 0.13f * MathF.Sin((float)i * 1.77f));
					num4 = center + reference.Advance * (num8 - 0.5f);
					if (i + 1 < page.End && num5 > num7)
					{
						num4 += (glyphs[i + 1].Center - glyphs[i + 1].Advance * 0.5f - num4) * LineAnchor.Ease((num5 - num7) / Math.Max(1f, num6 - num7));
					}
					if (reference.hand != null)
					{
						Vector2 vector = plane.Map(center + 0.5f, num9) - plane.Map(center - 0.5f, num9);
						Vector2 vector2 = plane.Map(center, num9 + 0.5f) - plane.Map(center, num9 - 0.5f);
						vector2 = vector2 * 1.04f - vector * 0.105f;
						vector += vector2 * (0.055f * MathF.Sin((float)i * 3.74f) - 0.067f);
						reference.hand.Write(d, plane.Map(center, num9 - num11), vector, vector2, 1f, num10, (num8 < 1f) ? num8 : (-1f), 2, near28, 0f, num8);
					}
					else
					{
						reference.Paint(d, font, plane, center, num9 - num11, 1.02f, stroke, Color(num10, 255, 218, 111), Color(num10, 27, 25, 13), Color(num10 * 0.5f, 4, 10, 18), num8, Color(num10, 255, 247, 188), Color(num10 * 0.51f, 255, 169, 32));
					}
					if (num3 > 0.001f)
					{
						float num12 = num3 * (0.92f + (float)(i % 4) * 0.19f);
						Vector2 vector3 = plane.Map(center + MathF.Sin(age * 0.005f + (float)i * 2.7f) * num12 * 0.32f, num9 - 0.1f - num12);
						Halo(d, vector3, em * 0.31f, a * 0.89f, 255, 181, 36);
						d.AddCircleFilled(vector3, em * 0.052f, Color(a, 255, 255, 174), 9);
					}
				}
			}
			for (int num13 = 13; num13 >= 0; num13--)
			{
				float num14 = num4 - (float)num13 * 0.066f + num3 * 0.38f;
				float v = Wave(num14, num, anchor.Bow) + 0.64f + 0.118f * MathF.Sin(num14 * 3.7f + age * 0.005f - (float)num13 * 0.077f) - num3 * 1.52f;
				Vector2 vector4 = plane.Map(num14, v);
				float num15 = num2 * (1f - (float)num13 / 14f);
				if (num13 != 0)
				{
					d.AddCircleFilled(vector4, em * (0.009f + 0.026f * num15), Color(num15 * 0.85f, 255, 205, 67), 7);
				}
				else
				{
					Halo(d, vector4, em * 0.48f, num15 * 0.96f, 255, 158, 19);
					float num16 = 0.055f + 0.078f * Math.Abs(MathF.Cos(age * 0.021f));
					for (int j = -1; j <= 1; j += 2)
					{
						Vector2 center2 = vector4 + new Vector2((float)j * num16, -0.085f) * em;
						d.AddCircleFilled(center2, 0.066f * em, Color(num15 * 0.87f, 180, 255, 177), 10);
					}
					d.AddCircleFilled(vector4, 0.086f * em, Color(num15, 255, 252, 170), 12);
				}
			}
		}

		public unsafe void Draw(Frame frame, long stamp, Vector4 avoid)
		{
			double num = 1000.0 * (double)(stamp - line.ticks) / (double)Stopwatch.Frequency;
			if (num < 0.0 || num > (double)((leaving != 0L) ? 4000 : 1900))
			{
				return;
			}
			double num2 = (double)line.elapsed + (line.play ? num : 0.0);
			if (shownKey25 == line.key && elapsed25 > num2 && elapsed25 - num2 < 450.0)
			{
				num2 = elapsed25;
			}
			elapsed25 = num2;
			shownKey25 = line.key;
			if (num2 >= (double)line.duration)
			{
				return;
			}
			ImGuiViewportPtr mainViewport = ImGui.GetMainViewport();
			Vector2 vector = Viewport31(mainViewport.Size, frame.Projection);
			Matrix4x4 view = frame.View;
			Matrix4x4 projection = frame.Projection;
			ImFontPtr font = ((line.ink && brush) ? Renderer.GetFont("HuntMusic21-Kai") : (custom ? Renderer.GetFont("HuntMusic21-CJK") : ImGui.GetFont()));
			if (font.NativePtr == null)
			{
				font = ImGui.GetFont();
			}
			if (font.NativePtr == null)
			{
				return;
			}
			if (anchor.Scale != hud.LyricScale || previousSheet != sheet || face28 != line.accent || layoutKey != line.key || layoutInk != line.ink || layoutClassic != line.classic)
			{
				if (anchor.Scale != hud.LyricScale)
				{
					anchor.Scale = hud.LyricScale;
					if (!line.range) anchor.Key = 0;
				}
				Layout(line, font);
			}
			float positionAlpha = 1f;
			if (line.range)
			{
				positionAlpha = anchor.Update39(line.key, frame.Hunter, view, projection, vector, width, hud.Bounds, stamp, num2, line.nextAt);
				if (positionAlpha <= 0f) return;
			}
			else if (!anchor.Update37(line.key, frame.Hunter, frame.Facing, view, projection, vector, width, avoid, frame.Line.smooth, stamp))
			{
				return;
			}
			LineAnchor.Plane plane = new LineAnchor.Plane(anchor, view * projection, vector, mainViewport.Pos + (mainViewport.Size - vector) * 0.5f, width);
			float num3 = plane.Opacity(width, out var em);
			if (line.range) num3 *= positionAlpha * plane.Edge39(width, vector);
			if (num3 <= 0.01f)
			{
				return;
			}
			int i;
			for (i = 0; i + 1 < pages.Count && num2 >= (double)pages[i + 1].Begin; i++)
			{
			}
			Pulse.Page page = pages[i];
			float num4 = (float)num2 - (float)page.Begin;
			float num5 = (float)page.Until - (float)num2;
			float num6 = ((i + 1 < pages.Count) ? Math.Clamp((float)(page.Until - starts[page.End - 1]) * 0.25f, 20f, 110f) : ((float)((line.fade > 0) ? Math.Max(1L, line.duration - line.fade) : 380)));
			float num7 = LineAnchor.Ease(num5 / num6);
			if (leaving != 0L)
			{
				float num8 = (float)((double)(stamp - leaving) * 1000.0 / (double)Stopwatch.Frequency);
				float num9 = hold26;
				num7 = Math.Min(num7, 1f - LineAnchor.Ease((num8 - num9) / Math.Max(1f, releaseMs - num9)));
			}
			num3 *= num7;
			if (num3 <= 0.01f || hud.LyricOpacity <= 0f)
			{
				return;
			}
			num3 *= hud.LyricOpacity;
			ImDrawListPtr backgroundDrawList = ImGui.GetBackgroundDrawList();
			using var clip = new RangeClip39(backgroundDrawList, line.range, mainViewport.Pos, mainViewport.Size, vector);
			React28(backgroundDrawList, plane, frame, stamp, num4, em, page.Width, num3);
			float num10 = Math.Clamp(em * (0.053f + 0.005f * near28), 1.45f, 3.45f);
			if(line.accent>=3 && line.accent<=5){
                Aurora38(backgroundDrawList,font,plane,page,(float)num2,num4,num3,em,num10);
                return;
            }
            if (line.accent == 1)
            {
				Frost29(backgroundDrawList, font, plane, page, (float)num2, num4, num3, em, num10, num7);
				return;
			}
			if (line.accent == 2)
			{
				Lantern29(backgroundDrawList, font, plane, page, (float)num2, num4, num3, em, num10, num7);
				return;
			}
			if (line.classic)
			{
				Classic(backgroundDrawList, font, plane, i, (float)num2, num3 * LineAnchor.Ease((num4 + 22f) / 125f), num10);
				return;
			}
			int theme = anchor.Theme;
			float num11 = page.Width * 0.5f;
			float num12 = LineAnchor.Ease(num4 / 125f);
			Vector2 p = plane.Map(0f - num11 - 0.43f, anchor.Bow);
			if (!line.ink)
			{
				float num13 = Breath(num4);
				Halo(backgroundDrawList, p, em * (0.52f + num13 * 0.12f), num3 * num12 * (0.48f + 0.25f * num13), 255, 144, 178);
				if (theme == 2)
				{
					Heart(backgroundDrawList, p, em * 0.168f, Accent(theme, num3 * num12));
				}
				else
				{
					Paw(backgroundDrawList, p, em * 1.08f, Accent(theme, num3 * num12));
				}
			}
			float num14 = 0f;
			float num15 = 0f;
			float num16 = -1f;
			float num17 = 0f;
			for (int j = page.First; j < page.End; j++)
			{
				float num18 = (float)num2 - (float)starts[j];
				if (num18 < 0f)
				{
					break;
				}
				ref Glyph reference = ref glyphs[j];
				if (reference.Text == null)
				{
					continue;
				}
				Pulse.Motion(num18, out var lift, out var zoom, out var alpha, out var flash);
				if (reference.smooth)
				{
					float num19 = LineAnchor.Ease(num18 / 170f);
					lift = -0.047f * (1f - num19);
					zoom = 0.989f + 0.011f * num19;
					alpha = LineAnchor.Ease(num18 / 137f);
					flash = 1f - num19;
				}
				if (line.ink)
				{
					float num20 = LineAnchor.Ease(num18 / 164f);
					zoom = 1f + 0.045f * (1f - num20);
					lift = 0.046f * (1f - num20);
					alpha = LineAnchor.Ease(num18 / 106f);
					flash = 1f - num20;
				}
				float num21 = reference.Center;
				float num22 = num21 / Math.Max(0.01f, num11);
				if (!line.ink && !reference.smooth)
				{
					int num23 = j % 2 * 2 - 1;
					float num24 = LineAnchor.Ease(num18 / 182f);
					float num25 = LineAnchor.Ease((num18 - 182f) / 163f);
					lift = -0.3f * (1f - num24) + 0.21f * MathF.Sin(num24 * MathF.PI) - 0.065f * MathF.Sin(num25 * MathF.PI);
					num21 += (float)num23 * 0.19f * (1f - num24);
					zoom = 0.64f + 0.46f * num24 - 0.1f * num25;
					alpha = LineAnchor.Ease((num18 + 16f) / 99f);
					Kitten31(backgroundDrawList, plane, num21, anchor.Bow * num22 * num22 - lift, num23, num18, em, num3);
				}
				float num26 = anchor.Bow * num22 * num22 - lift;
				float num27 = num3 * alpha;
				uint ink = Color(num27, 255, 242 - (int)(flash * 54f), 255);
				if (line.ink)
				{
					if (!reference.smooth || j == page.First)
					{
						Splash31(backgroundDrawList, plane, num21 - 0.19f, num26 - 0.16f, num18, em, num3, j);
					}
					uint ink2 = Color(num27, 9, 20, 23);
					float num28 = Math.Max(24, ((j + 1 < page.End) ? starts[j + 1] : ((line.voice > starts[j]) ? Math.Min(page.Until, line.voice) : page.Until)) - starts[j]);
					float num29 = Math.Clamp(num28 * 0.88f, 24f, 820f);
					num17 = Math.Clamp(num18 / num29, 0f, 1f);
					if (reference.hand != null)
					{
						float center = reference.Center;
						float num30 = anchor.Bow * num22 * num22;
						Vector2 c = plane.Map(center, num30);
						Vector2 x = plane.Map(center + 0.5f, num30) - plane.Map(center - 0.5f, num30);
						Vector2 y = plane.Map(center, num30 + 0.5f) - plane.Map(center, num30 - 0.5f);
						Vector2 vector2 = reference.hand.Write(backgroundDrawList, c, x, y, num17, num3 * LineAnchor.Ease((num18 + 34f) / 85f), -1f, 0, near28);
						num14 = center + vector2.X;
						num15 = num30 + vector2.Y;
						if (j + 1 < page.End && glyphs[j + 1].hand != null && num18 >= num29)
						{
							float num31 = LineAnchor.Ease((num18 - Math.Max(num29, num28 - 120f)) / Math.Max(1f, Math.Min(num28 - num29, 120f)));
							ref Glyph reference2 = ref glyphs[j + 1];
							Vector2 first = reference2.hand.First;
							num14 += (reference2.Center + first.X - num14) * num31;
							num15 += (Wave(reference2.Center, num11, anchor.Bow) + first.Y - num15) * num31 - 0.22f * MathF.Sin(MathF.PI * num31);
						}
					}
					else
					{
						float num32 = num21 + reference.Advance * (num17 - 0.5f);
						Vector2 vector3 = plane.Map(num32, num26);
						if (num17 < 1f)
						{
							backgroundDrawList.PushClipRect(vector3 - new Vector2(em * 2f, em * 2f), vector3 + new Vector2(0f, em * 2f), intersect_with_current_clip_rect: true);
						}
						try
						{
							reference.Paint(backgroundDrawList, font, plane, num21, num26, zoom, num10 * 1.04f, ink2, Color(num27 * 0.93f, 243, 245, 232), Color(num27 * 0.4f, 10, 22, 24), 0f, 0u, Color(num27 * 0.31f, 197, 218, 215));
						}
						finally
						{
							if (num17 < 1f)
							{
								backgroundDrawList.PopClipRect();
							}
						}
						num14 = num32;
						num15 = num26 - 0.24f * MathF.Sin(num17 * 6.28f + (float)j * 1.1f);
					}
				}
				else
				{
					reference.Paint(backgroundDrawList, font, plane, num21, num26, zoom, num10, ink, Color(num27 * 0.99f, 21, 6, 41), Color(num27 * 0.38f, 25, 16, 30), 0f, 0u, Color(num27 * (0.56f + 0.23f * near28), 255, 83, 176), Shine(num4, page.Width, reference));
				}
				num16 = num18;
				if (!line.ink)
				{
					num14 = num21;
					num15 = num26;
				}
			}
			if (line.ink)
			{
				float num33 = Math.Min(page.Until, (line.voice > starts[page.End - 1]) ? line.voice : page.Until);
				float num34 = (float)starts[page.End - 1] + Math.Clamp((num33 - (float)starts[page.End - 1]) * 0.88f, 24f, 820f);
				float num35 = (float)num2 - num34;
				float num36 = LineAnchor.Ease(num35 / 215f);
				if (num16 >= 0f && leaving == 0L && num36 < 1f)
				{
					Pen(backgroundDrawList, plane.Map(num14 + num36 * 0.26f, num15 - num36 * 0.42f), em, num3 * (1f - num36) * LineAnchor.Ease((num4 + 34f) / 120f), num17);
				}
				Seal31(backgroundDrawList, plane.Map(num11 + 0.37f, anchor.Bow + 0.18f), em, num35, num3);
				return;
			}
			if (!line.ink && num16 >= 0f && num16 < 335f && !glyphs[page.First].smooth)
			{
				float num37 = num16 / 335f;
				float num38 = num3 * MathF.Sin(MathF.PI * num37);
				Halo(backgroundDrawList, plane.Map(num14 + 0.16f + 0.19f * num37, num15 - 0.39f - 0.31f * num37), em * 0.44f, num38, 255, 175, 91);
				Spark(backgroundDrawList, plane.Map(num14 + 0.16f + 0.19f * num37, num15 - 0.39f - 0.31f * num37), em * 0.143f, Color(num38, 255, 226, 139));
				backgroundDrawList.AddCircleFilled(plane.Map(num14 - 0.12f - 0.18f * num37, num15 - 0.37f - 0.21f * num37), em * 0.044f, Accent(theme, num38), 9);
			}
			float num39 = LineAnchor.Ease(((float)num2 - (float)starts[page.End - 1]) / 132f);
			if (num39 > 0f)
			{
				float num40 = Math.Max(0f, (float)num2 - (float)starts[page.End - 1]) * 0.001f;
				float num41 = 0.25f * MathF.Sin(num40 * 15f) * MathF.Exp((0f - num40) * 2.6f);
				Vector2 p2 = plane.Map(num11 + 0.43f + num41, anchor.Bow - 0.09f - MathF.Abs(num41) * 0.35f);
				float num42 = Breath(num4, 1.2f);
				Halo(backgroundDrawList, p2, em * (0.6f + 0.14f * num42), num3 * num39 * (0.73f + 0.25f * num42), 255, 173, 80);
				Vector2 p3 = plane.Map(num11 + 0.28f, anchor.Bow - 0.51f);
				Spark(backgroundDrawList, p3, em * (0.085f + 0.078f * num42), Color(num3 * num39 * (0.52f + 0.47f * num42), 255, 240, 177));
				Bell(backgroundDrawList, p2, em * (0.8f + 0.2f * num39), num3 * num39, theme);
				Spark(backgroundDrawList, plane.Map(num11 + 0.65f, anchor.Bow + 0.14f), em * 0.124f * num39, Accent(theme, num3 * num39));
			}
		}
	}

	private const string Face = "HuntMusic21-CJK";

	private const string Brush = "HuntMusic21-Kai";

	private bool custom;

	private bool brush;

	private const string Latin = "HuntMusic21-Intl";

	private const string Korean = "HuntMusic21-KR";

	private bool intl;

	private bool kr;

	private bool ice28;

	private bool fire28;

	private static readonly List<GCHandle> ranges = new List<GCHandle>();

	private const float PreviewScale = 0.76f;

	private VerseChannel pipe;

	private VerseChannel.Verse last;

	private volatile Frame active;

	private int sampled;

	private long freshAfter;

	private Vector3 origin;

	private Vector3 facing;

	private Vector3 hunter28;

	private long next28;

	private Screen22 screen;

	private readonly WorldHud hud5 = new WorldHud();
	private readonly WorldStartup startup = new WorldStartup();
	private readonly QuestTrace trace = new QuestTrace();
	private volatile bool stopped;
	private bool Invalid(int generation) => stopped || generation != epoch || Waiting;
	private long resume;

	private volatile int epoch;

	private int observed;

	private int frame30;

	private readonly Dictionary<int, Sheet30> sheets = new Dictionary<int, Sheet30>();

	private readonly List<int> unused = new List<int>();

	private Layer26 now26;

	private Layer26 old26;

	private int renderEpoch26;

	public string Name => "弦月听风";

	public string Author => "HuntMusic";

	private bool Waiting => VerseChannel.Now < Interlocked.Read(in resume);

	private static bool AddFace(string dir, string id, string[] options, ushort[] spans, float px)
	{
		foreach (string path in options)
		{
			string path2 = Path.Combine(dir, path);
			if (File.Exists(path2))
			{
				GCHandle item = GCHandle.Alloc(spans, GCHandleType.Pinned);
				ranges.Add(item);
				Renderer.RegisterFont(id, path2, px, item.AddrOfPinnedObject(), merge: false, 1, 1);
				return true;
			}
		}
		return false;
	}

	// Compile the managed draw paths during plug-in loading, before the first
	// visible line. Do not invoke them, create an ImGui context, load a texture
	// or start a background worker. Unsupported JITs can use normal lazy JIT.
	private static void PrepareLyrics142()
	{
		const BindingFlags local = BindingFlags.DeclaredOnly | BindingFlags.Instance |
			BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
		static void Prepare(Type type)
		{
			foreach (var method in type.GetMethods(local))
			{
				if (method.ContainsGenericParameters || method.IsAbstract) continue;
				RuntimeHelpers.PrepareMethod(method.MethodHandle);
			}
		}
		try
		{
			Prepare(typeof(Layer26));
			Prepare(typeof(LineAnchor));
			Prepare(typeof(LineAnchor.Plane));
			Prepare(typeof(Pulse));
			foreach (var part in typeof(Layer26).GetNestedTypes(BindingFlags.NonPublic))
				if (part.IsValueType) Prepare(part);
			foreach (var target in new[] { typeof(WorldHud), typeof(Screen22) })
				RuntimeHelpers.PrepareMethod(target.GetMethod("Draw", local).MethodHandle);
		}
		catch (Exception) { }
	}

	public void OnLoad()
	{
		try
		{
			screen = new Screen22();
		}
		catch
		{
		}
		pipe = new VerseChannel(Environment.ProcessId);
		PrepareLyrics142();
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
		intl = AddFace(folderPath, "HuntMusic21-Intl", new string[3] { "segoeuib.ttf", "arialbd.ttf", "segoeui.ttf" }, new ushort[9] { 32, 591, 768, 1327, 7680, 8191, 8192, 8303, 0 }, 34f);
		ice28 = AddFace(folderPath, "Ice28", new string[2] { "bahnschrift.ttf", "arialbd.ttf" }, new ushort[3] { 32, 126, 0 }, 38f);
		fire28 = AddFace(folderPath, "Ember28", new string[3] { "segoeprb.ttf", "mvboli.ttf", "comicbd.ttf" }, new ushort[3] { 32, 126, 0 }, 38f);
		kr = AddFace(folderPath, "HuntMusic21-KR", new string[3] { "malgunbd.ttf", "malgun.ttf", "gulim.ttc" }, new ushort[9] { 32, 126, 4352, 4607, 12592, 12687, 44032, 55203, 0 }, 25f);
		string[] array = new string[7] { "msyhbd.ttc", "msyh.ttc", "simhei.ttf", "simsun.ttc", "msjh.ttc", "YuGothM.ttc", "msgothic.ttc" };
		foreach (string path in array)
		{
			string path2 = Path.Combine(folderPath, path);
			if (File.Exists(path2))
			{
				Renderer.RegisterFont("HuntMusic21-CJK", path2, 33f, Renderer.GetGlyphRanges(GlyphRanges.ChineseFull), merge: false, 1, 1);
				custom = true;
				break;
			}
		}
		array = new string[3] { "simkai.ttf", "STKAITI.TTF", "simfang.ttf" };
		foreach (string path3 in array)
		{
			string path4 = Path.Combine(folderPath, path3);
			if (File.Exists(path4))
			{
				Renderer.RegisterFont("HuntMusic21-Kai", path4, 30f, Renderer.GetGlyphRanges(GlyphRanges.ChineseFull), merge: false, 1, 1);
				brush = true;
				break;
			}
		}
	}

	public void OnUnload()
	{
		stopped = true;
		trace.Mark(14, epoch, "unload");
		try
		{
			using EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting("Local\\HuntMusic.GameEnd33." + Environment.ProcessId);
			eventWaitHandle.Set();
		}
		catch
		{
		}
		foreach (Sheet30 value in sheets.Values)
		{
			if (value.texture != TextureHandle.Invalid)
			{
				value.texture.Dispose();
			}
		}
		sheets.Clear();
		hud5.Dispose();
		screen?.Dispose();
		screen = null;
		active = null;
		pipe?.Dispose();
		pipe = null;
	}

	private static bool ArrivalMonitored => AppContext.TryGetSwitch("HuntMusic.AutoReadyArrival", out bool enabled) && enabled;

	private void Transition(int seconds, string stage)
	{
		long start = VerseChannel.Now;
		Interlocked.Exchange(ref resume, seconds < 0 ? long.MaxValue : start + seconds * Stopwatch.Frequency);
		Interlocked.Exchange(ref freshAfter, start);
		int generation = Interlocked.Increment(ref epoch);
		active = null;
		trace.Mark(0, generation, stage);
	}

	public void OnQuestAccept(int questId)
	{
		Transition(2, nameof(OnQuestAccept));
	}

	public void OnQuestCancel(int questId)
	{
		Transition(3, nameof(OnQuestCancel));
	}

	public void OnQuestDepart(int questId)
	{
		// In AR2 a long load must not release the guard before the player exists.
		Transition(ArrivalMonitored ? -1 : 60, nameof(OnQuestDepart));
	}

	public void OnQuestEnter(int questId)
	{
		Transition(ArrivalMonitored ? 1 : 3, nameof(OnQuestEnter));
	}

	public void OnQuestLeave(int questId)
	{
		Transition(12, nameof(OnQuestLeave));
	}

	public void OnQuestComplete(int questId)
	{
		Transition(4, nameof(OnQuestComplete));
	}

	public void OnQuestReturn(int questId)
	{
		Transition(12, nameof(OnQuestReturn));
	}

	public void OnQuestAbandon(int questId)
	{
		Transition(12, nameof(OnQuestAbandon));
	}

	public void OnQuestFail(int questId)
	{
		Transition(8, nameof(OnQuestFail));
	}

	private bool ReadFreshLine(int generation)
	{
		if (!pipe.Read(ref last))
		{
			trace.Mark(11, generation, "await-verse");
			return false;
		}
		if (last.ticks < Interlocked.Read(ref freshAfter) || Invalid(generation))
		{
			trace.Mark(15, generation, "stale-verse");
			return false;
		}
		return true;
	}

	public void OnUpdate(float deltaTime)
	{
		try
		{
			int num = epoch;
			if (observed != num)
			{
				// A lyric token may span a scene change. Invalidate the pose, not the token.
				sampled = 0;
				next28 = 0;
				last = default;
				observed = num;
				active = null;
			}
			trace.Mark(1, num, "update");
			if (Invalid(num) || pipe == null) return;
			if (!startup.Entered)
			{
				startup.Poll();
				if (!startup.Entered) return;
				trace.Mark(17, num, "stage-ready");
			}
			if (trace.SkipSample || Invalid(num)) return;
			if (!ReadFreshLine(num))
			{
				active = null;
				return;
			}
			trace.Mark(2, num, "camera");
			if (Invalid(num)) return;
			Viewport mainViewport = CameraSystem.MainViewport;
			if (mainViewport == null || Invalid(num))
			{
				active = null;
				return;
			}
			Matrix4x4 viewMatrix = mainViewport.ViewMatrix;
			Matrix4x4 projectionMatrix = mainViewport.ProjectionMatrix;
			if (sampled != last.key || VerseChannel.Now >= next28)
			{
				trace.Mark(3, num, "player");
				if (Invalid(num))
				{
					return;
				}
				Player mainPlayer = Player.MainPlayer;
				if (mainPlayer == null || Invalid(num))
				{
					active = null;
					return;
				}
				Vector3 position = mainPlayer.Position;
				if (!float.IsFinite(position.LengthSquared()))
				{
					active = null;
					return;
				}
				hunter28 = position;
				long now = VerseChannel.Now;
				long num2 = Stopwatch.Frequency / 90;
				next28 = ((sampled != last.key || now - next28 >= num2) ? (now + num2) : (next28 + num2));
				if (sampled != last.key)
				{
					origin = position;
					if (Invalid(num)) return;
					facing = mainPlayer.Forward;
					sampled = last.key;
				}
			}
			if (!Invalid(num))
			{
				active = new Frame(num, last, origin, facing, hunter28, viewMatrix, projectionMatrix);
				trace.Done(true);
				trace.Mark(4, num, "sample-ok");
			}
		}
		catch
		{
			active = null;
			trace.Mark(12, epoch, "update-error");
		}
	}

	private void Collect30()
	{
		frame30++;
		if (sheets.Count == 0)
		{
			return;
		}
		unused.Clear();
		foreach (KeyValuePair<int, Sheet30> sheet in sheets)
		{
			if (frame30 - sheet.Value.used > 16)
			{
				unused.Add(sheet.Key);
			}
		}
		foreach (int item in unused)
		{
			TextureHandle texture = sheets[item].texture;
			sheets.Remove(item);
			if (texture != TextureHandle.Invalid)
			{
				texture.Dispose();
			}
		}
	}

	private Sheet30 Pick30(VerseChannel.Verse line)
	{
		if (line.atlas == 0)
		{
			return null;
		}
		if (!sheets.TryGetValue(line.atlas, out var value))
		{
			Dictionary<int, Sheet30> dictionary = sheets;
			int atlas = line.atlas;
			Sheet30 obj = new Sheet30
			{
				texture = TextureHandle.Invalid,
				used = frame30
			};
			value = obj;
			dictionary[atlas] = obj;
			string path = line.path;
			if (path == null || !Path.IsPathFullyQualified(path) || path.StartsWith("\\\\") || !Regex.IsMatch(Path.GetFileName(path), "^HMType30-[a-f0-9]{32}\\.png$") || !File.Exists(path))
			{
				return null;
			}
			value.letters = VerseChannel.Letters(line.text, line.next);
			value.columns = Math.Min(16, value.letters.Length);
			value.rows = (value.letters.Length + value.columns - 1) / value.columns;
			uint width;
			uint height;
			TextureHandle textureHandle = Renderer.LoadTexture(path, out width, out height);
			if (textureHandle == TextureHandle.Invalid)
			{
				return null;
			}
			if (width != 96 * value.columns || height != 96 * value.rows)
			{
				textureHandle.Dispose();
				return null;
			}
			value.texture = textureHandle;
			pipe.Acknowledge(line.atlas);
		}
		value.used = frame30;
		if (!(value.texture == TextureHandle.Invalid))
		{
			return value;
		}
		return null;
	}

	private void RendererReset()
	{
		// Handles belong to the previous SPL backend. Neither submit them
		// nor call UnloadTexture on them through the replacement backend.
		now26 = old26 = null;
		sheets.Clear();
		hud5.RendererReset();
		screen?.RendererReset();
	}

	public void OnImGuiFreeRender()
	{
		try
		{
			int generation = epoch;
			if (stopped || pipe == null) return;
			if (renderEpoch26 != generation)
			{
				now26 = old26 = null;
				renderEpoch26 = generation;
			}
			// Shared memory only. Keep the player connected while game objects are unavailable.
			pipe.Heartbeat();
			if (Invalid(generation))
			{
				trace.Mark(5, generation, "waiting");
				return;
			}
			// Keep the overlay heartbeat OFF too. The player then stays visible
			// in its own window and does not send JPEG frames during startup.
			if (!startup.Entered)
			{
				trace.Mark(16, generation, "startup-local");
				return;
			}
			WorldStartup.State state = startup.CheckRenderer();
			if (state == WorldStartup.State.Reset)
			{
				RendererReset();
				trace.Mark(18, generation, "renderer-reset");
			}
			if (state != WorldStartup.State.Ready) return;
			trace.Mark(6, generation, "render-resume");
			if (Invalid(generation)) return;
			// Draw the panel above the HUD when the two overlap.
			if (!trace.SkipHud)
			{
				trace.Mark(8, generation, "hud");
				if (!Invalid(generation)) hud5.Draw(custom);
			}
			if (!trace.SkipScreen)
			{
				trace.Mark(7, generation, "screen");
				if (Invalid(generation)) return;
				screen?.Draw();
			}
			trace.Done(false);
			Frame frame = active;
			if (Invalid(generation) || trace.SkipLyrics) return;
			Collect30();
			if (frame == null || frame.Epoch != generation || Invalid(generation))
			{
				now26 = old26 = null;
				return;
			}
			trace.Mark(9, generation, "lyrics");
			if (Invalid(generation)) return;
			long now = VerseChannel.Now;
			VerseChannel.Verse line = frame.Line;
			SelectLayer39(line, now);
			now26.sheet = Pick30(line);
			now26.line = line;
			if (old26?.sheet != null)
			{
				old26.sheet.used = frame30;
			}
			if (old26 != null && !old26.Alive(now))
			{
				old26 = null;
			}
			Vector4 vector = ((old26 == null) ? default(Vector4) : old26.Box(frame));
			if (Invalid(generation)) return;
			now26.Draw(frame, now, vector);
			trace.Mark(10, generation, "lyrics-ok");
			if (old26 != null)
			{
				if (LineAnchor.Touch26(now26.Box(frame), vector))
				{
					old26 = null;
				}
				else
				{
					if (!Invalid(generation)) old26.Draw(frame, now, default(Vector4));
				}
			}
		}
		catch
		{
			now26 = (old26 = null);
			trace.Mark(13, epoch, "render-error");
		}
	}

	private void SelectLayer39(VerseChannel.Verse line, long now)
	{
		if (now26 != null && now26.line.key == line.key && now26.line.range == line.range) return;
		// Range fades the previous phrase before its real boundary. A live
		// phrase with no timestamp cuts straight to the new layer. In both
		// cases the previous text can no longer draw on top of the new one.
		old26 = !line.range && now26 != null && !now26.line.range && line.prior == now26.line.key ? now26 : null;
		old26?.Retire(now);
		now26 = new Layer26(this, now26?.Continue(line));
	}

	internal static Vector2 Viewport31(Vector2 full, Matrix4x4 projection)
	{
		float num = Math.Abs(projection.M22 / projection.M11);
		if (!float.IsFinite(num) || Math.Abs(num / 1.7777778f - 1f) > 0.055f || Math.Abs(full.X / (full.Y * num) - 1f) < 0.045f)
		{
			return full;
		}
		return new Vector2(Math.Min(full.X, full.Y * num), Math.Min(full.Y, full.X / num));
	}
}
internal sealed class Screen22 : IDisposable
{
	private readonly struct Rail36
	{
		public readonly float left;

		public readonly float right;

		public readonly float y;

		public readonly float r;

		public readonly float value;

		public Rail36(Vector2 p, Vector2 scale, float[] a, int at, float value)
		{
			left = p.X + a[at] * scale.X;
			right = left + a[at + 2] * scale.X;
			y = p.Y + a[at + 1] * scale.Y;
			r = scale.Y;
			this.value = Math.Clamp(value, 0f, 1f);
		}

		public bool Fits(Vector2 start, Vector2 end)
		{
			if (left >= start.X + 2f && right < end.X - 2f && right - left > 16f * r && y > start.Y + 12f * r)
			{
				return y < end.Y - 11f * r;
			}
			return false;
		}
	}

	private readonly ScreenBus bus = new ScreenBus();

	private TextureHandle current;

	private int id;

	private int frame;

	private int wait;

	private int blocked;

	private uint width;

	private uint height;

	private readonly Queue<(int expire, TextureHandle tex)> old = new Queue<(int, TextureHandle)>();

	private readonly float[] controls36 = new float[11];

	internal void RendererReset()
	{
		current = TextureHandle.Invalid;
		id = blocked = wait = 0;
		old.Clear();
		bus.mem.Write(0L, 0L);
		bus.mem.Write(20L, 0);
		bus.mem.Write(24L, 0L);
	}

	private void Retire()
	{
		if (current != TextureHandle.Invalid)
		{
			old.Enqueue((frame + 12, current));
		}
		current = TextureHandle.Invalid;
		id = 0;
	}

	private bool Controls36(long now, Vector2 p, Vector2 end, uint color, float radius)
	{
		MemoryMappedViewAccessor mem = bus.mem;
		int num = 1952;
		int num2 = mem.ReadInt32(num);
		if (num2 == 0 || (num2 & 1) != 0)
		{
			return false;
		}
		Thread.MemoryBarrier();
		float[] array = controls36;
		mem.ReadArray(num + 4, array, 0, array.Length);
		float num3 = (float)((double)(now - mem.ReadInt64(2040L)) / (double)Stopwatch.Frequency);
		Thread.MemoryBarrier();
		if (num2 != mem.ReadInt32(num) || num3 < -0.05f || num3 > 0.85f)
		{
			return false;
		}
		float[] array2 = array;
		foreach (float num4 in array2)
		{
			if (!float.IsFinite(num4) || num4 < 0f || num4 > 16384f)
			{
				return false;
			}
		}
		if (array[0] < 300f || array[1] < 150f || array[8] > 1f || array[9] > 1f || array[10] > 1f)
		{
			return false;
		}
		Vector2 scale = (end - p) / new Vector2(array[0], array[1]);
		if (Math.Abs(scale.X - scale.Y) > 0.025f * scale.Y || scale.Y < 0.2f || scale.Y > 6f)
		{
			return false;
		}
		Rail36 b = new Rail36(p, scale, array, 2, array[8] + array[9] * Math.Clamp(num3, 0f, 0.24f));
		Rail36 b2 = new Rail36(p, scale, array, 5, array[10]);
		if (!b.Fits(p, end) || !b2.Fits(p, end) || b.right + 3f >= b2.left)
		{
			return false;
		}
		ImDrawListPtr dl = ImGui.GetBackgroundDrawList();
		bool flag = mem.ReadInt32(2024L) != 0;
		uint hot = Tint(flag ? 12840288u : 5975500u);
		uint rim = Tint(flag ? 3615504u : 15988479u);
		uint rail = (flag ? Tint(14671254u, 66) : Tint(7492789u, 43));
		Section(p.X, p.Y, MathF.Floor(b.left - b.r), end.Y);
		Section(MathF.Ceiling(b.right + b.r), p.Y, MathF.Floor(b2.left - b2.r), end.Y);
		Section(MathF.Ceiling(b2.right + b2.r), p.Y, end.X, end.Y);
		Control(b);
		Control(b2);
		return true;
		void Control(Rail36 rail2)
		{
			float r = rail2.r;
			float num5 = MathF.Floor(rail2.y - 8.5f * r);
			float num6 = MathF.Ceiling(rail2.y + 8.5f * r);
			float num7 = MathF.Floor(rail2.left - r);
			float num8 = MathF.Ceiling(rail2.right + r);
			Section(num7, p.Y, num8, num5);
			Section(num7, num6, num8, end.Y);
			float y = (rail2.y - 10.5f * r - p.Y) / (end.Y - p.Y);
			dl.AddImage(current, new Vector2(num7, num5), new Vector2(num8, num6), new Vector2((num7 - p.X) / (end.X - p.X), y), new Vector2((num8 - p.X) / (end.X - p.X), y), color);
			float h = r * 2.5f;
			float num9 = rail2.left + 6.5f * r + (rail2.right - rail2.left - 13f * r) * rail2.value;
			Strip(rail2.left + h, num9, hot);
			Strip(num9, rail2.right - h, rail);
			dl.AddCircleFilled(new Vector2(rail2.left + h, rail2.y), h, hot, 16);
			dl.AddCircleFilled(new Vector2(rail2.right - h, rail2.y), h, rail, 16);
			Vector2 center = new Vector2(num9, rail2.y);
			dl.AddCircleFilled(center, r * 7.5f, rail, 28);
			dl.AddCircleFilled(center, r * 6.5f, rim, 28);
			dl.AddCircleFilled(center, r * 4.5f, hot, 24);
			void Strip(float l, float num10, uint col)
			{
				if (!(num10 <= l))
				{
					dl.AddQuadFilled(new Vector2(l, rail2.y - h), new Vector2(num10, rail2.y - h), new Vector2(num10, rail2.y + h), new Vector2(l, rail2.y + h), col);
				}
			}
		}
		void Section(float l, float t, float r, float num5)
		{
			if (r <= l || num5 <= t)
			{
				return;
			}
			dl.PushClipRect(new Vector2(l, t), new Vector2(r, num5), intersect_with_current_clip_rect: true);
			try
			{
				dl.AddImageRounded(current, p, end, Vector2.Zero, Vector2.One, color, radius);
			}
			finally
			{
				dl.PopClipRect();
			}
		}
		uint Tint(uint rgb, int amount = 255)
		{
			return rgb | ((uint)((int)(color >> 24) * amount) / 255u << 24);
		}
	}

	public void Draw()
	{
		try
		{
			frame++;
			long now = ScreenBus.Now;
			MemoryMappedViewAccessor mem = bus.mem;
			mem.Write(0L, now);
			while (old.Count > 0 && old.Peek().expire <= frame)
			{
				old.Dequeue().tex.Dispose();
			}
			int num = mem.ReadInt32(16L);
			if (num == 0 || !bus.Fresh(8))
			{
				if (++wait > 8)
				{
					Retire();
				}
				mem.Write(20L, 0);
				return;
			}
			wait = 0;
			if (num != id && num != blocked)
			{
				string text = bus.ReadPath(num);
				if (text == null)
				{
					return;
				}
				uint num2;
				uint num3;
				TextureHandle textureHandle = Renderer.LoadTexture(text, out num2, out num3);
				if (textureHandle == TextureHandle.Invalid || num2 < 200 || num3 < 120 || num2 > 4096 || num3 > 4096)
				{
					if (textureHandle != TextureHandle.Invalid)
					{
						textureHandle.Dispose();
					}
					blocked = num;
					mem.Write(20L, -1);
					return;
				}
				Retire();
				current = textureHandle;
				id = num;
				width = num2;
				height = num3;
			}
			if (current == TextureHandle.Invalid || num != id || num != mem.ReadInt32(16L))
			{
				return;
			}
			ImGuiViewportPtr mainViewport = ImGui.GetMainViewport();
			Vector2 size = mainViewport.Size;
			int num4 = mem.ReadInt32(32L);
			int num5 = mem.ReadInt32(36L);
			int num6 = Math.Clamp(mem.ReadInt32(40L), 45, 100);
			int num7 = num6;
			int num8 = mem.ReadInt32(2000L);
			if (num8 > 0)
			{
				num6 = num6 * Math.Clamp(num8 - 1, 0, 1000) / 1000;
			}
			if (num4 < 600 || num5 < 250)
			{
				return;
			}
			float num9 = Math.Min(size.X / (float)num4, size.Y / (float)num5);
			long num10 = mem.ReadInt64(2008L);
			Vector2 vector = ((num10 != 0L) ? new Vector2(mem.ReadInt32(2016L), mem.ReadInt32(2020L)) : new Vector2(width, height)) * (0.5f * num9);
			Vector2 vector2 = mainViewport.Pos + size * 0.5f;
			if (num10 != 0L && mem.ReadInt32(2028L) == 1)
			{
				double num11 = (double)Math.Max(0L, now - num10) / (double)Stopwatch.Frequency;
				float num12 = 2f * vector.X;
				float num13 = 2f * vector.Y;
				Open29 r = Open29.At(num11, num12, num13);
				Vector2 vector3 = vector2 - vector;
				ImDrawListPtr backgroundDrawList = ImGui.GetBackgroundDrawList();
				uint col = (uint)(0xFFFFFF | (num6 * 255 / 100 << 24));
				float num14 = vector3.X + r.left;
				float num15 = vector3.Y + r.top;
				float num16 = num15 + r.body;
				float num17 = r.left / num12;
				if (r.body > 1f)
				{
					backgroundDrawList.PushClipRect(new Vector2(num14, num15), new Vector2(num14 + r.width, num16), intersect_with_current_clip_rect: true);
					try
					{
						backgroundDrawList.AddImageRounded(current, new Vector2(num14, num15), new Vector2(num14 + r.width, num15 + r.height), new Vector2(num17, 0f), new Vector2(1f - num17, r.height / num13), col, r.radius);
					}
					finally
					{
						backgroundDrawList.PopClipRect();
					}
				}
				float num18 = Math.Min(r.body, r.radius * 2f);
				backgroundDrawList.PushClipRect(new Vector2(num14, num16), new Vector2(num14 + r.width, num16 + r.strip), intersect_with_current_clip_rect: true);
				try
				{
					backgroundDrawList.AddImageRounded(current, new Vector2(num14, num16 - num18), new Vector2(num14 + r.width, num16 + r.strip), new Vector2(num17, (r.source - num18) / num13), new Vector2(1f - num17, (r.source + r.strip) / num13), col, r.radius);
				}
				finally
				{
					backgroundDrawList.PopClipRect();
				}
				Wind27 wind = default(Wind27);
				wind.d = backgroundDrawList;
				wind.x = vector3.X;
				wind.y = vector3.Y;
				wind.w = num12 / 1240f;
				wind.h = num13 / 816f;
				wind.alpha = (float)num6 * 0.01f;
				wind.jade = mem.ReadInt32(2024L) != 0;
				wind.opening = true;
				wind.Unfold29(num11, r);
				mem.Write(20L, id);
				mem.Write(24L, ScreenBus.Now);
				return;
			}
			if (num10 == 0L && num8 > 1 && num8 < 1001)
			{
				ImDrawListPtr backgroundDrawList2 = ImGui.GetBackgroundDrawList();
				float f = (float)(num8 - 1) * 0.001f;
				Vector2 p_min = vector2 - vector;
				float num19 = Math.Clamp(vector.Y * 0.051f, 10f, 36f);
				int num20 = 138;
				float num21 = p_min.Y + vector.Y * 2f;
				float num22 = (vector.Y - num19) / (float)num20;
				float num23 = p_min.Y;
				for (int i = -1; i <= 2 * num20; i++)
				{
					float num24 = ((i < 0) ? (p_min.Y + num19) : ((i == 2 * num20) ? num21 : (p_min.Y + num19 + (float)(i + 1) * num22)));
					float offset = ((num23 + num24) * 0.5f - vector2.Y) / vector.Y;
					float num25 = Wind27.Mist31(f, offset);
					uint num26 = 0xFFFFFF | ((uint)(num25 * (float)num7 * 2.55f + 0.5f) << 24);
					if (num26 >> 24 != 0)
					{
						Vector2 vector4 = new Vector2(p_min.X, num23);
						Vector2 vector5 = new Vector2(p_min.X + 2f * vector.X, num24);
						if (i < 0 || i == 2 * num20)
						{
							backgroundDrawList2.PushClipRect(vector4, vector5, intersect_with_current_clip_rect: true);
							try
							{
								backgroundDrawList2.AddImageRounded(current, p_min, vector2 + vector, Vector2.Zero, Vector2.One, num26, num19);
							}
							finally
							{
								backgroundDrawList2.PopClipRect();
							}
						}
						else
						{
							backgroundDrawList2.AddImage(current, vector4, vector5, new Vector2(0f, (num23 - p_min.Y) / (vector.Y * 2f)), new Vector2(1f, (num24 - p_min.Y) / (vector.Y * 2f)), num26);
						}
					}
					num23 = num24;
				}
				bool jade = mem.ReadInt32(2024L) != 0;
				Wind27 wind = default(Wind27);
				wind.d = backgroundDrawList2;
				wind.x = p_min.X;
				wind.y = p_min.Y;
				wind.w = vector.X * 2f / 1240f;
				wind.h = vector.Y * 2f / 816f;
				wind.alpha = (float)num7 * 0.01f;
				wind.jade = jade;
				wind.opening = true;
				wind.Veil30(f, mem.ReadInt32(2032L) != 0);
			}
			else
			{
				uint num27 = (uint)(0xFFFFFF | (num6 * 255 / 100 << 24));
				float num28 = Math.Clamp(vector.Y * 0.051f, 10f, 36f);
				if (num10 != 0L || num8 < 1001 || !Controls36(now, vector2 - vector, vector2 + vector, num27, num28))
				{
					ImGui.GetBackgroundDrawList().AddImageRounded(current, vector2 - vector, vector2 + vector, Vector2.Zero, Vector2.One, num27, num28);
				}
			}
			if (num10 != 0L)
			{
				Vector2 vector6 = vector2 - vector;
				Wind27 wind = default(Wind27);
				wind.d = ImGui.GetBackgroundDrawList();
				wind.x = vector6.X;
				wind.y = vector6.Y;
				wind.w = vector.X * 2f / 1240f;
				wind.h = vector.Y * 2f / 816f;
				wind.alpha = (float)num6 * 0.01f;
				wind.jade = mem.ReadInt32(2024L) != 0;
				wind.Paint((double)Math.Max(0L, now - num10) / (double)Stopwatch.Frequency);
			}
			mem.Write(20L, id);
			mem.Write(24L, ScreenBus.Now);
		}
		catch
		{
			try
			{
				bus.mem.Write(20L, -1);
			}
			catch
			{
			}
		}
	}

	public void Dispose()
	{
		bus.mem.Write(0L, 0L);
		bus.Dispose();
	}
}

}
