using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.IO.MemoryMappedFiles;
using System.Net;
using System.Net.WebSockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Permissions;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.CodeAnalysis;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
[assembly: AssemblyVersion("0.0.0.0")]
[module: UnverifiableCode]
[module: System.Runtime.CompilerServices.RefSafetyRules(11)]
namespace Microsoft.CodeAnalysis
{
	[CompilerGenerated]
	[Microsoft.CodeAnalysis.Embedded]
	internal sealed class EmbeddedAttribute : Attribute
	{
	}
}
namespace System.Runtime.CompilerServices
{
	[CompilerGenerated]
	[Microsoft.CodeAnalysis.Embedded]
	[AttributeUsage(AttributeTargets.Module, AllowMultiple = false, Inherited = false)]
	internal sealed class RefSafetyRulesAttribute : Attribute
	{
		public readonly int Version;

		public RefSafetyRulesAttribute(int P_0)
		{
			Version = P_0;
		}
	}
}
internal class PanelMusic : Form
{
	private bool wanted;

	private readonly ControlKeys hot = new ControlKeys();

	private int self = Process.GetCurrentProcess().Id;

	private System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

	private MusicSite site;

	private IntPtr game;

	private Stopwatch clock = Stopwatch.StartNew();

	private long nextAlign;

	private EventWaitHandle end33;

	private volatile int generation27;

	private volatile bool frames27;

	private int queued27;

	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
	private static extern IntPtr BindOwner(IntPtr h, int index, IntPtr owner);

	[DllImport("user32.dll")]
	private static extern bool GetClientRect(IntPtr h, out Rectangle rect);

	[DllImport("user32.dll")]
	private static extern bool ClientToScreen(IntPtr h, ref Point pt);

	private static Size PanelSize28(Rectangle r)
	{
		int num = Math.Max(1, Math.Min(120, Math.Min((int)((double)r.Width * 0.845 / 16.0), (int)((double)r.Height * 0.845 / 9.0))));
		return new Size(num * 16, num * 9);
	}

	private void Reveal26()
	{
		wanted = true;
		site.closing31 = false;
		site.Fade26(1.0);
		site.Show();
		site.Activate();
		site.Paint22(game, show: true);
		Drive27();
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
	private static extern IntPtr GetModuleHandleW(string n);

	internal static string Older()
	{
		List<string> list = new List<string>();
		string[] array = new string[9] { "HuntMusic", "HM051", "HM060", "HM070", "HM080", "HM090", "HM100", "HM110", "HM120" };
		foreach (string text in array)
		{
			if (GetModuleHandleW(text + ".dll") != IntPtr.Zero)
			{
				list.Add(text + ".dll");
			}
		}
		return string.Join("、", list.ToArray());
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out int id);

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int key);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr h);

	public PanelMusic()
	{
		Watch33();
		timer.Interval = 16;
		System.Windows.Forms.Timer obj = timer;
		EventHandler value = delegate
		{
			Tick();
		};
		obj.Tick += value;
		timer.Start();
	}

	private void Reopen(bool qq)
	{
		MusicSite musicSite = site;
		if (musicSite == null || musicSite.IsDisposed || Ended33())
		{
			return;
		}
		try
		{
			MusicSite musicSite2 = new MusicSite(Dismiss);
			musicSite2.qq = qq;
			musicSite2.bili = !qq && (musicSite.goal ?? musicSite.Platform) == "bili";
			musicSite2.Restart = Reopen;
			musicSite2.retried26 = musicSite.retried26 && musicSite.Platform == musicSite2.Platform;
			musicSite2.Bounds = musicSite.Bounds;
			BindOwner(musicSite2.Handle, -8, game);
			musicSite.StopSite();
			site = musicSite2;
			try
			{
				File.WriteAllText(MusicSite.Pick, musicSite2.Platform);
			}
			catch
			{
			}
			if (wanted)
			{
				Reveal26();
			}
		}
		catch
		{
			Dismiss();
		}
	}

	private void Dismiss()
	{
		if (wanted && site != null && !site.IsDisposed)
		{
			wanted = false;
			GetWindowThreadProcessId(GetForegroundWindow(), out var id);
			site.closing31 = true;
			site.Paint22(game, show: false);
			site.Hide();
			site.Finish27();
			if (game != IntPtr.Zero && id == self)
			{
				SetForegroundWindow(game);
			}
		}
	}

	private static bool Pressed(int key)
	{
		return (GetAsyncKeyState(key) & 0x8000) != 0;
	}

	private bool PollKeys(bool foreground)
	{
		bool flag = foreground && (Pressed(162) || Pressed(163)) && (Pressed(164) || Pressed(165));
		string text = hot.Step(foreground, Pressed(36), flag, flag && Pressed(37), flag && Pressed(39), flag && Pressed(38), flag && Pressed(40), clock.ElapsedMilliseconds);
		if (text == "home")
		{
			return true;
		}
		if (text != null && site != null && !site.IsDisposed)
		{
			site.MediaKey(text);
		}
		return false;
	}

	private bool NeedsFrames36()
	{
		if (site != null && !site.IsDisposed)
		{
			if (!wanted && !site.Covering27)
			{
				return site.Lyrics.Active36;
			}
			return true;
		}
		return false;
	}

	private void Render36()
	{
		MusicSite musicSite = site;
		if (musicSite == null || musicSite.IsDisposed)
		{
			return;
		}
		musicSite.Frame27();
		if (!(game == IntPtr.Zero))
		{
			musicSite.Lyrics.Tick(game, allow: true);
			if (wanted)
			{
				musicSite.Paint22(game, show: true);
			}
		}
	}

	private void Tick()
	{
		if (Ended33())
		{
			Shutdown33();
			return;
		}
		if (!frames27)
		{
			if (NeedsFrames36())
			{
				Drive27();
			}
			else if (site != null && !site.IsDisposed)
			{
				site.Lyrics.Tick(game, allow: true);
			}
		}
		IntPtr foregroundWindow = GetForegroundWindow();
		GetWindowThreadProcessId(foregroundWindow, out var id);
		if (site != null && !site.IsDisposed && wanted && id == self && clock.ElapsedMilliseconds >= nextAlign)
		{
			nextAlign = clock.ElapsedMilliseconds + 350;
			Point pt = Point.Empty;
			if (GetClientRect(game, out var rect) && rect.Width >= 600 && rect.Height > 350 && ClientToScreen(game, ref pt) && pt.X > -30000 && pt.Y > -30000)
			{
				Size size = PanelSize28(rect);
				int num = size.Width;
				int num2 = size.Height;
				Rectangle rectangle = new Rectangle(pt.X + (rect.Width - num) / 2, pt.Y + (rect.Height - num2) / 2, num, num2);
				if (site.Bounds != rectangle)
				{
					site.Bounds = rectangle;
				}
			}
		}
		if (!PollKeys(id == self))
		{
			return;
		}
		if (wanted)
		{
			Dismiss();
			return;
		}
		string text = Older();
		if (text != "")
		{
			MessageBox.Show("检测到旧版插件 " + text + "。请停用旧版并完全退出游戏，等待旧文件清理完毕，再启动游戏。若仍提示冲突，请检查旧版插件是否彻底停用。", "弦月听风 · 多个版本同时启用", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return;
		}
		Point pt2 = Point.Empty;
		if (!GetClientRect(foregroundWindow, out var rect2) || rect2.Width < 600 || !ClientToScreen(foregroundWindow, ref pt2))
		{
			return;
		}
		game = foregroundWindow;
		if (site == null || site.IsDisposed)
		{
			try
			{
				if (end33 != null)
				{
					end33.Reset();
				}
				site = new MusicSite(Dismiss);
				site.Restart = Reopen;
			}
			catch (Exception ex)
			{
				MessageBox.Show("启动准备失败  0x" + ex.HResult.ToString("X8") + "\n请确认已完整安装 MOD，且当前用户能写入播放器数据目录。", "弦月听风 v1.1");
				return;
			}
		}
		BindOwner(site.Handle, -8, foregroundWindow);
		Size size2 = PanelSize28(rect2);
		int num3 = size2.Width;
		int num4 = size2.Height;
		site.SetBounds(pt2.X + (rect2.Width - num3) / 2, pt2.Y + (rect2.Height - num4) / 2, num3, num4);
		Reveal26();
	}

	private void Watch33()
	{
		try
		{
			end33 = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "Local\\HuntMusic.GameEnd33." + self);
		}
		catch
		{
		}
	}

	private bool Ended33()
	{
		if (site == null)
		{
			return false;
		}
		if (end33 == null || !end33.WaitOne(0))
		{
			if (game != IntPtr.Zero)
			{
				if (GetWindowThreadProcessId(game, out var id) != 0)
				{
					return id != self;
				}
				return true;
			}
			return false;
		}
		return true;
	}

	private void Shutdown33()
	{
		MusicSite musicSite = site;
		site = null;
		game = IntPtr.Zero;
		wanted = (frames27 = false);
		generation27++;
		musicSite?.StopSite();
	}

	public void Finish33()
	{
		timer.Stop();
		Shutdown33();
		if (end33 != null)
		{
			end33.Dispose();
			end33 = null;
		}
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr CreateWaitableTimerEx(IntPtr attr, string name, uint flags, uint rights);

	[DllImport("kernel32.dll")]
	private static extern bool SetWaitableTimer(IntPtr timer, ref long due, int period, IntPtr routine, IntPtr data, bool resume);

	[DllImport("kernel32.dll")]
	private static extern uint WaitForSingleObject(IntPtr handle, uint ms);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr handle);

	private void Drive27()
	{
		if (frames27)
		{
			return;
		}
		frames27 = true;
		int generation = ++generation27;
		Thread thread = new Thread((ThreadStart)delegate
		{
			IntPtr intPtr = IntPtr.Zero;
			try
			{
				try
				{
					intPtr = CreateWaitableTimerEx(IntPtr.Zero, null, 2u, 1048578u);
				}
				catch
				{
				}
				long now = ScreenBus.Now;
				long num = 0L;
				Action method = delegate
				{
					try
					{
						if (generation == generation27 && frames27)
						{
							if (Ended33())
							{
								Shutdown33();
							}
							else
							{
								Render36();
								if (!NeedsFrames36())
								{
									frames27 = false;
								}
							}
						}
					}
					catch
					{
						if (site != null && !site.IsDisposed)
						{
							site.Finish27();
						}
						frames27 = false;
					}
					finally
					{
						Interlocked.Exchange(ref queued27, 0);
					}
				};
				while (frames27 && generation27 == generation)
				{
					long num2 = now + ++num * Stopwatch.Frequency / 90;
					long num3 = num2 - ScreenBus.Now;
					if (num3 > 0)
					{
						long due = -Math.Max(1L, num3 * 10000000 / Stopwatch.Frequency);
						if (intPtr != IntPtr.Zero && SetWaitableTimer(intPtr, ref due, 0, IntPtr.Zero, IntPtr.Zero, resume: false))
						{
							WaitForSingleObject(intPtr, 32u);
						}
						else
						{
							Thread.Sleep(Math.Max(1, (int)(-due / 10000)));
						}
					}
					if (!frames27 || generation27 != generation)
					{
						break;
					}
					if (Interlocked.Exchange(ref queued27, 1) == 0)
					{
						BeginInvoke(method);
					}
					if (ScreenBus.Now - num2 > Stopwatch.Frequency / 90)
					{
						num = (ScreenBus.Now - now) * 90 / Stopwatch.Frequency;
					}
				}
			}
			catch
			{
				if (generation27 == generation)
				{
					frames27 = false;
					Interlocked.Exchange(ref queued27, 0);
				}
			}
			finally
			{
				if (intPtr != IntPtr.Zero)
				{
					CloseHandle(intPtr);
				}
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}
}
internal static class Bili
{
	public class Reply
	{
		public string[] urls { get; set; }

		public object[][] parts { get; set; }

		public object[][] lines { get; set; }

		public string why { get; set; }

		public string note { get; set; }
	}

	private sealed class Track
	{
		public string[] urls;

		public int turn;

		public int at;
	}

	public sealed class Miss : Exception
	{
		public readonly string why;

		public bool Final
		{
			get
			{
				if (!(why == "gone") && !(why == "pay"))
				{
					return why == "mute";
				}
				return true;
			}
		}

		public Miss(string reason)
		{
			why = reason ?? "slow";
		}
	}

	public const string Home = "https://www.bilibili.com/robots.txt";

	public const string AnySong = "^(\\d{1,15}|BV[A-Za-z0-9]{10}(p[1-9]\\d{0,3})?)$";

	private const string Referer = "https://www.bilibili.com/";

	private const string Agent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

	private const uint Fresh = 2700000u;

	private static readonly Regex Song;

	private static readonly JavaScriptSerializer js;

	private static readonly Dictionary<string, Track> tracks;

	private static readonly Dictionary<string, Task<Track>> loading;

	private static readonly Dictionary<string, KeyValuePair<string, int>> missing;

	private static string failedId;

	private static int failedAt;

	private static int fails;

	public static MusicSite Site;

	private static readonly string[] Dressing;

	private static readonly HashSet<string> barren;

	private static bool logged;

	static Bili()
	{
		Song = new Regex("^(BV[A-Za-z0-9]{10})(?:p([1-9]\\d{0,3}))?$");
		js = new JavaScriptSerializer
		{
			MaxJsonLength = 8388608
		};
		tracks = new Dictionary<string, Track>();
		loading = new Dictionary<string, Task<Track>>();
		missing = new Dictionary<string, KeyValuePair<string, int>>();
		failedId = "";
		Dressing = new string[54]
		{
			"if(!QQ)cards([[", "if(false)cards([[", "(QQ?/^[a-zA-Z0-9]{5,32}$/:/^\\d+$/)", "(/^BV[A-Za-z0-9]{10}(p\\d+)?$/)", "search:.+|list:\\d+)$/", "search:.+|list:\\w+)$/", "用网易云音乐 App 扫码，确认后自动进入", "用哔哩哔哩 App 扫码，确认后自动进入", "登录网易云音乐，听你的歌单和日推", "登录哔哩哔哩，听你的收藏夹",
			"正在连接账号音源…", "正在重新连接…", "当前列表只加载了部分歌曲，播放范围为已加载的曲目。请检查日推授权。", "当前列表只加载了部分视频，播放范围为已加载的部分。", "当前账号 · 今日推荐", "音乐区推荐", "' 首 · 可以开始播放'", "' 个 · 可以开始播放'", "\" 首\"", "\" 个视频\"",
			"queue.length+' 首'", "queue.length+' 个'", "点歌曲旁的 ＋ 添加歌曲", "点视频旁的 ＋ 添加", "搜索歌曲、歌手", "搜索视频、UP 主", "已浏览歌曲 · 正在查询在线结果", "已浏览的视频 · 正在查询在线结果", "以下来自已浏览歌曲", "以下来自已浏览的视频",
			"请登录后访问个人歌单", "请登录后查看收藏夹", "我的歌单", "我的收藏夹", "推荐歌单", "音乐分区", "'歌单歌曲'", "'收藏夹'", "歌单播放完毕", "列表播放完毕",
			"在当前播放歌单内随机播放", "在当前播放列表内随机播放", "加载更多歌曲", "加载更多", "当前歌曲不可用", "这个视频无法播放", "请先选择一首歌", "请先选择一个视频", "✦ VIP 会员", "✦ 大会员",
			"网易云音乐", "哔哩哔哩", "网易云", "哔哩哔哩"
		};
		barren = new HashSet<string>();
		try
		{
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		}
		catch
		{
		}
	}

	public static string Dress(string page)
	{
		for (int i = 0; i < Dressing.Length; i += 2)
		{
			page = page.Replace(Dressing[i], Dressing[i + 1]);
		}
		return page.Replace("img-src ", "img-src https://*.hdslb.com https://*.biliimg.com ");
	}

	public static string Allow(string page)
	{
		return page.Replace("media-src ", "media-src https://*.bilivideo.com https://*.akamaized.net https://*.bilivideo.cn:* ");
	}

	public static bool IsSong(string id)
	{
		return Song.IsMatch(id);
	}

	public static bool Official(string url)
	{
		if (Uri.TryCreate(url, UriKind.Absolute, out var result) && result.Scheme == "https" && result.IsDefaultPort)
		{
			if (!(result.Host == "bilibili.com"))
			{
				return result.Host.EndsWith(".bilibili.com");
			}
			return true;
		}
		return false;
	}

	public static bool Media(Uri u)
	{
		if (u.Scheme == "https" && u.UserInfo.Length == 0)
		{
			if (!u.Host.EndsWith(".bilivideo.com") && !u.Host.EndsWith(".bilivideo.cn"))
			{
				return u.Host.EndsWith(".akamaized.net");
			}
			return true;
		}
		return false;
	}

	private static uint Age(int at)
	{
		return (uint)(Environment.TickCount - at);
	}

	public static async Task<string> Audio(MusicSite site, string id)
	{
		if (!tracks.TryGetValue(id, out var value) || Age(value.at) > 2700000)
		{
			if (missing.TryGetValue(id, out var value2) && Age(value2.Value) < 30000)
			{
				throw new Miss(value2.Key);
			}
			if (!loading.TryGetValue(id, out var value3))
			{
				value3 = (loading[id] = Load(site, id));
			}
			try
			{
				value = await value3;
			}
			catch (Miss miss)
			{
				if (miss.Final)
				{
					missing[id] = new KeyValuePair<string, int>(miss.why, Environment.TickCount);
				}
				throw;
			}
			finally
			{
				loading.Remove(id);
			}
			if (tracks.Count > 300)
			{
				tracks.Clear();
			}
			tracks[id] = value;
		}
		return value.urls[value.turn % value.urls.Length];
	}

	private static async Task<Track> Load(MusicSite site, string id)
	{
		Reply reply = null;
		if (site.bili)
		{
			reply = await site.BiliAsk("audio:" + id, 11000);
		}
		if (reply == null)
		{
			reply = await Public(id);
		}
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		string[] array = reply.urls ?? new string[0];
		foreach (string text in array)
		{
			if (Uri.TryCreate(text.StartsWith("http:") ? ("https:" + text.Substring(5)) : text, UriKind.Absolute, out var result) && Media(result))
			{
				((!result.IsDefaultPort) ? list3 : (result.Host.EndsWith(".akamaized.net") ? list2 : list)).Add(result.AbsoluteUri);
			}
		}
		list.AddRange(list2);
		list.AddRange(list3);
		if (list.Count == 0)
		{
			throw new Miss(reply.why ?? "gone");
		}
		if (reply.parts != null && site.bili)
		{
			site.Tell(js.Serialize(new
			{
				bili = new
				{
					id = id.Substring(0, 12),
					parts = reply.parts
				}
			}));
		}
		return new Track
		{
			urls = list.ToArray(),
			at = Environment.TickCount
		};
	}

	private static async Task<Reply> Public(string id)
	{
		Match m = Song.Match(id);
		int n = ((!m.Groups[2].Success) ? 1 : int.Parse(m.Groups[2].Value));
		try
		{
			object[] array = (object[])(await Fetch("https://api.bilibili.com/x/player/pagelist?bvid=" + m.Groups[1].Value));
			if (n > array.Length)
			{
				return new Reply
				{
					why = "gone"
				};
			}
			object obj = ((Dictionary<string, object>)array[n - 1])["cid"];
			Dictionary<string, object> dictionary = (Dictionary<string, object>)(await Fetch("https://api.bilibili.com/x/player/playurl?bvid=" + m.Groups[1].Value + "&cid=" + obj?.ToString() + "&fnval=16&fnver=0&fourk=0"));
			if (!dictionary.TryGetValue("dash", out var value) || value == null)
			{
				return new Reply
				{
					why = (dictionary.ContainsKey("v_voucher") ? "busy" : "gone")
				};
			}
			((Dictionary<string, object>)value).TryGetValue("audio", out var value2);
			Dictionary<string, object> dictionary2 = null;
			object[] array2 = (value2 as object[]) ?? new object[0];
			for (int i = 0; i < array2.Length; i++)
			{
				Dictionary<string, object> dictionary3 = (Dictionary<string, object>)array2[i];
				if (Convert.ToString(dictionary3["codecs"]).StartsWith("mp4a") && (dictionary2 == null || Convert.ToInt64(dictionary3["bandwidth"]) > Convert.ToInt64(dictionary2["bandwidth"])))
				{
					dictionary2 = dictionary3;
				}
			}
			if (dictionary2 == null)
			{
				return new Reply
				{
					why = "mute"
				};
			}
			List<string> list = new List<string> { Convert.ToString(dictionary2["baseUrl"]) };
			if (dictionary2.TryGetValue("backupUrl", out var value3) && value3 is object[])
			{
				array2 = (object[])value3;
				foreach (object obj2 in array2)
				{
					list.Add(Convert.ToString(obj2));
				}
			}
			return new Reply
			{
				urls = list.ToArray()
			};
		}
		catch (Miss miss)
		{
			return new Reply
			{
				why = miss.why
			};
		}
		catch
		{
			return new Reply
			{
				why = "slow"
			};
		}
	}

	private static async Task<object> Fetch(string url)
	{
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
		httpWebRequest.AllowAutoRedirect = false;
		httpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
		httpWebRequest.Referer = "https://www.bilibili.com/";
		httpWebRequest.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
		using CancellationTokenSource timer = new CancellationTokenSource(6500);
		using (timer.Token.Register(httpWebRequest.Abort))
		{
			_ = 1;
			string input;
			try
			{
				using WebResponse resp = await httpWebRequest.GetResponseAsync();
				using StreamReader r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8);
				input = await r.ReadToEndAsync();
			}
			catch (WebException ex)
			{
				throw new Miss((ex.Response is HttpWebResponse { StatusCode: HttpStatusCode.PreconditionFailed }) ? "busy" : "slow");
			}
			Dictionary<string, object> obj = (Dictionary<string, object>)js.DeserializeObject(input);
			int num = Convert.ToInt32(obj["code"]);
			if (num != 0)
			{
				throw new Miss((num == 87007 || num == 87008 || num == -10403) ? "pay" : ((num == -412 || num == -352) ? "busy" : ((num == -404 || num == -400 || num == -403 || num / 1000 == 62) ? "gone" : "slow")));
			}
			return obj["data"];
		}
	}

	public static void Next(string id)
	{
		if (tracks.TryGetValue(id, out var value) && ++value.turn >= value.urls.Length)
		{
			tracks.Remove(id);
		}
	}

	private static string Reason(string why)
	{
		return why switch
		{
			"gone" => "视频已失效或没有权限播放", 
			"pay" => "需要购买或充电后才能播放", 
			"mute" => "这个视频没有声音", 
			"busy" => "请求太频繁，请稍后再试", 
			_ => "网络超时，请重试", 
		};
	}

	public static async Task Again(MusicSite site, string cmd)
	{
		string[] array = cmd.Split(':');
		if (array.Length != 5 || !int.TryParse(array[1], out var token) || !Song.IsMatch(array[4]))
		{
			return;
		}
		string text = array[4];
		string why = "slow";
		bool gone = false;
		if (text != failedId || Age(failedAt) > 90000)
		{
			fails = 0;
		}
		failedId = text;
		failedAt = Environment.TickCount;
		if (++fails <= 3)
		{
			Next(text);
			try
			{
				await Audio(site, text);
				site.Tell("{\"bili\":{\"again\":" + token + "}}");
				return;
			}
			catch (Miss miss)
			{
				why = miss.why;
				gone = miss.Final;
			}
		}
		fails = 0;
		site.Tell(js.Serialize(new
		{
			fail20 = token,
			gone = gone,
			notice = Reason(why)
		}));
	}

	public static async Task<List<SongLyrics.Line>> Words(string id)
	{
		if (Site == null || !Site.bili)
		{
			return new List<SongLyrics.Line>();
		}
		Reply reply = await Ask("words:" + id).ConfigureAwait(continueOnCapturedContext: false);
		if (reply == null || reply.lines == null)
		{
			throw new IOException();
		}
		return Lines(reply);
	}

	public static async Task<List<SongLyrics.Line>> Make(string id, Func<bool> still, Action<string> tell)
	{
		List<SongLyrics.Line> none = new List<SongLyrics.Line>();
		if (Site == null || !Site.bili || barren.Contains(id))
		{
			return none;
		}
		bool queued = false;
		int slow = 0;
		for (int i = 0; i < 20; i++)
		{
			if (!still())
			{
				break;
			}
			Reply reply = await Ask("make:" + id);
			if (reply != null && reply.lines != null && reply.lines.Length != 0)
			{
				return Lines(reply);
			}
			string text = ((reply == null) ? "slow" : reply.why);
			if (text == "none")
			{
				List<SongLyrics.Line> list = ((!queued) ? none : (await Words(id)));
				if (list.Count == 0)
				{
					barren.Add(id);
				}
				return list;
			}
			if (text == "slow")
			{
				int num = slow + 1;
				slow = num;
				if (num >= 3)
				{
					return none;
				}
			}
			if (text == "queue" && !queued)
			{
				queued = true;
				if (still())
				{
					tell("正在生成字幕…");
				}
			}
			int n = ((i < 6) ? 5 : 12);
			while (n > 0 && still())
			{
				await Task.Delay(1000);
				n--;
			}
		}
		return none;
	}

	private static void Log(string text)
	{
		try
		{
			string path = Path.Combine(Paths16.Base, "bili.log");
			string contents = DateTime.Now.ToString("HH:mm:ss ") + text + "\r\n";
			if (logged)
			{
				File.AppendAllText(path, contents);
				return;
			}
			logged = true;
			File.WriteAllText(path, contents);
		}
		catch
		{
		}
	}

	private static async Task<Reply> Ask(string what)
	{
		MusicSite site = Site;
		TaskCompletionSource<Reply> done = new TaskCompletionSource<Reply>();
		site.BeginInvoke((Action)async delegate
		{
			try
			{
				Reply reply = await site.BiliAsk(what, 14000);
				Log(what + "  " + ((reply == null) ? "没有回答" : (reply.note + ((reply.lines == null) ? "" : ("，" + reply.lines.Length + " 句")))));
				done.TrySetResult(reply);
			}
			catch
			{
				done.TrySetResult(null);
			}
		});
		return await done.Task;
	}

	private static List<SongLyrics.Line> Lines(Reply reply)
	{
		List<SongLyrics.Line> list = new List<SongLyrics.Line>();
		long num = -1L;
		object[][] lines = reply.lines;
		foreach (object[] obj in lines)
		{
			long num2 = (long)(Convert.ToDouble(obj[0]) * 1000.0);
			long num3 = (long)(Convert.ToDouble(obj[1]) * 1000.0);
			string text = Convert.ToString(obj[2]);
			if (num2 > num && text.Length != 0)
			{
				num = num2;
				list.Add(new SongLyrics.Line(num2, (text.Length > 240) ? text.Substring(0, 240) : text)
				{
					length = (int)Math.Max(300L, Math.Min(30000L, num3 - num2))
				});
			}
		}
		return list;
	}
}
internal static class Console27
{
	[DllImport("kernel32.dll")]
	private static extern IntPtr GetConsoleWindow();

	[DllImport("kernel32.dll")]
	private static extern uint GetConsoleProcessList([Out] uint[] ids, uint capacity);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(IntPtr window, StringBuilder text, int capacity);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr window);

	[DllImport("user32.dll")]
	private static extern bool ShowWindowAsync(IntPtr window, int command);

	public static bool Own(string exe, string kind, int pid, uint[] owners, uint count)
	{
		if (string.Equals(exe, "MonsterHunterWorld", StringComparison.OrdinalIgnoreCase) && kind == "ConsoleWindowClass" && count == 1)
		{
			return owners[0] == pid;
		}
		return false;
	}

	public static void Start()
	{
		try
		{
			using Process process = Process.GetCurrentProcess();
			string name = process.ProcessName;
			int pid = process.Id;
			if (!string.Equals(name, "MonsterHunterWorld", StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				try
				{
					uint[] array = new uint[2];
					StringBuilder stringBuilder = new StringBuilder(128);
					for (int i = 0; i < 75; i++)
					{
						IntPtr consoleWindow = GetConsoleWindow();
						if (consoleWindow != IntPtr.Zero && IsWindowVisible(consoleWindow))
						{
							GetClassName(consoleWindow, stringBuilder, stringBuilder.Capacity);
							if (Own(name, stringBuilder.ToString(), pid, array, GetConsoleProcessList(array, 2u)) && consoleWindow == GetConsoleWindow())
							{
								ShowWindowAsync(consoleWindow, 0);
								break;
							}
						}
						Thread.Sleep(160);
					}
				}
				catch
				{
				}
			});
		}
		catch
		{
		}
	}
}
internal sealed class ControlKeys
{
	private bool homeHeld;

	private int horizontal;

	private int vertical;

	private long repeatAt;

	internal string Step(bool focused, bool home, bool chord, bool left, bool right, bool up, bool down, long ms)
	{
		bool flag = focused && home && !homeHeld;
		homeHeld = home;
		int num = ((chord && left != right) ? ((!left) ? 1 : (-1)) : 0);
		int num2 = ((chord && up != down) ? (up ? 1 : (-1)) : 0);
		bool flag2 = num != horizontal;
		bool flag3 = num2 != vertical;
		horizontal = num;
		vertical = num2;
		if (!focused || !chord)
		{
			horizontal = (vertical = 0);
			if (!flag)
			{
				return null;
			}
			return "home";
		}
		if (flag)
		{
			return "home";
		}
		if (num != 0 && flag2)
		{
			if (num >= 0)
			{
				return "next";
			}
			return "prev";
		}
		if (num2 != 0 && (flag3 || ms >= repeatAt))
		{
			repeatAt = ms + (flag3 ? 320 : 100);
			if (num2 <= 0)
			{
				return "down";
			}
			return "up";
		}
		return null;
	}
}
internal static class Coop
{
	private const string Dll = "HuntMusicLink.dll";

	private const int MaxPacket = 8192;

	private static readonly JavaScriptSerializer js = new JavaScriptSerializer();

	private static readonly byte[] packet = new byte[8192];

	private static readonly float[] pose = new float[6];

	private static readonly ulong[] ids = new ulong[256];

	private static System.Windows.Forms.Timer timer;

	private static MusicSite site;

	private static bool ready;

	private static bool failed;

	private static bool begun;

	private static int mode;

	private static int beat;

	private static string prefs;

	private static string PrefFile => Path.Combine(Paths16.Base, "coop.json");

	public static bool Echo => mode == 2;

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr LoadLibraryW(string path);

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
	private static extern int HL_Start(string log);

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int HL_State();

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern ulong HL_Self();

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int HL_Others();

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int HL_Peers([Out] ulong[] ids, int max);

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int HL_Name(ulong id, byte[] name, int cap);

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int HL_Send(ulong to, byte[] body, int n, int reliable);

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int HL_Recv(out ulong from, byte[] body, int cap);

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int HL_Pose(float[] pose);

	[DllImport("HuntMusicLink.dll", CallingConvention = CallingConvention.Cdecl)]
	private static extern int HL_Quest();

	public static void Begin()
	{
		if (begun)
		{
			return;
		}
		begun = true;
		try
		{
			failed = LoadLibraryW(Path.Combine(Path.GetDirectoryName(typeof(Coop).Assembly.Location), "HuntMusicLink.dll")) == IntPtr.Zero;
			if (!failed)
			{
				HL_Start(Path.Combine(Paths16.Base, "coop.log"));
			}
		}
		catch
		{
			failed = true;
		}
	}

	public static void Attach(MusicSite target)
	{
		site = target;
		if (timer == null)
		{
			Begin();
			try
			{
				prefs = File.ReadAllText(PrefFile);
				js.DeserializeObject(prefs);
			}
			catch
			{
				prefs = "{}";
			}
			timer = new System.Windows.Forms.Timer
			{
				Interval = 50
			};
			timer.Tick += delegate
			{
				Tick();
			};
			timer.Start();
		}
	}

	public static void Detach(MusicSite target)
	{
		if (site == target)
		{
			site = null;
			ready = false;
			WebSong.Close();
		}
	}

	private static void Tick()
	{
		MusicSite musicSite = site;
		if (musicSite == null)
		{
			return;
		}
		try
		{
			List<object> list = null;
			int state = (failed ? (-1) : HL_State());
			if (!failed)
			{
				for (int i = 0; i < 128; i++)
				{
					ulong from;
					int num = HL_Recv(out from, packet, packet.Length);
					if (num < 0)
					{
						break;
					}
					if (num > 0 && ready)
					{
						(list ?? (list = new List<object>())).Add(new string[2]
						{
							from.ToString(),
							Encoding.UTF8.GetString(packet, 0, num)
						});
					}
				}
			}
			if (!ready)
			{
				return;
			}
			beat++;
			bool flag = beat % ((mode == 2) ? 2 : ((mode == 1) ? 4 : 10)) == 0;
			if (flag || list != null)
			{
				float[] array = null;
				int quest = 0;
				if (flag && mode == 2 && HL_Pose(pose) == 1)
				{
					array = pose;
					quest = HL_Quest();
				}
				List<string[]> list2 = new List<string[]>();
				int num2 = ((!failed) ? HL_Peers(ids, ids.Length) : 0);
				for (int j = 0; j < num2; j++)
				{
					list2.Add(new string[2]
					{
						ids[j].ToString(),
						Name(ids[j])
					});
				}
				musicSite.Tell(js.Serialize(new
				{
					coop = new
					{
						tick = flag,
						state = state,
						self = (failed ? "0" : HL_Self().ToString()),
						others = ((!failed) ? HL_Others() : 0),
						mode = mode,
						peers = list2,
						pose = array,
						quest = quest,
						rx = list
					}
				}));
			}
		}
		catch
		{
		}
	}

	public static void AudioFailed(MusicSite from, string id, bool none)
	{
		if (from == site && ready && Echo)
		{
			from.Tell("{\"coop\":{\"lost\":" + js.Serialize(new
			{
				id = id,
				why = (none ? "none" : "slow")
			}) + "}}");
		}
	}

	private static string Name(ulong id)
	{
		byte[] array = new byte[160];
		int num = HL_Name(id, array, array.Length);
		if (num <= 0)
		{
			return "";
		}
		return Encoding.UTF8.GetString(array, 0, num).TrimEnd('\ufffd');
	}

	public static void Message(MusicSite from, string cmd)
	{
		if (from != site)
		{
			return;
		}
		try
		{
			if (cmd == "coop:ready")
			{
				ready = true;
				from.Tell("{\"coop\":{\"prefs\":" + prefs + "}}");
			}
			else if (cmd.StartsWith("coop:mode:", StringComparison.Ordinal))
			{
				int.TryParse(cmd.Substring(10), out var result);
				mode = ((result >= 0 && result <= 2) ? result : 0);
				if (mode != 2)
				{
					WebSong.Close();
				}
				from.CoopMute();
			}
			else if (cmd.StartsWith("coop:take:", StringComparison.Ordinal))
			{
				WebSong.Ask(from, cmd.Substring(10));
			}
			else if (cmd.StartsWith("coop:next:", StringComparison.Ordinal))
			{
				Bili.Next(cmd.Substring(10));
			}
			else if (cmd.StartsWith("coop:note:", StringComparison.Ordinal) && cmd.Length < 600)
			{
				WebSong.Note(cmd.Substring(10));
			}
			else if (cmd.StartsWith("coop:prefs:", StringComparison.Ordinal) && cmd.Length < 65536)
			{
				string text = cmd.Substring(11);
				js.DeserializeObject(text);
				prefs = text;
				File.WriteAllText(PrefFile, text);
			}
			else
			{
				if (!cmd.StartsWith("coop:send:", StringComparison.Ordinal) || failed)
				{
					return;
				}
				string[] array = cmd.Split(new char[1] { ':' }, 5);
				if (array.Length != 5)
				{
					return;
				}
				byte[] bytes = Encoding.UTF8.GetBytes(array[4]);
				if (bytes.Length > 8192)
				{
					return;
				}
				string[] array2 = array[3].Split(',');
				for (int i = 0; i < array2.Length; i++)
				{
					if (ulong.TryParse(array2[i], out var result2))
					{
						HL_Send(result2, bytes, bytes.Length, (array[2] == "1") ? 1 : 0);
					}
				}
			}
		}
		catch
		{
		}
	}
}
internal sealed class Fonts30
{
	private static readonly Lazy<string[]> catalog = new Lazy<string[]>(List);

	private readonly string pref;

	private readonly Action<string> send;

	private string face = "";

	private string last = "";

	private string pending = "";

	private string file = "";

	private int revision;

	private bool busy;

	public int id;

	public string path = "";

	private static int counter = Environment.TickCount & 0x3FFFFFFF;

	private static string[] List()
	{
		SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
		try
		{
			using InstalledFontCollection installedFontCollection = new InstalledFontCollection();
			FontFamily[] families = installedFontCollection.Families;
			foreach (FontFamily fontFamily in families)
			{
				using (fontFamily)
				{
					try
					{
						if (fontFamily.Name.Length > 0 && !fontFamily.Name.StartsWith("@") && (fontFamily.IsStyleAvailable(FontStyle.Regular) || fontFamily.IsStyleAvailable(FontStyle.Bold) || fontFamily.IsStyleAvailable(FontStyle.Italic)))
						{
							sortedSet.Add(fontFamily.Name);
						}
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
		string[] array = new string[sortedSet.Count];
		sortedSet.CopyTo(array);
		return array;
	}

	public Fonts30(string dir, Action<string> post)
	{
		send = post;
		pref = Path.Combine(dir ?? "", "lyricFont30.txt");
		try
		{
			string value = File.ReadAllText(pref);
			if (Array.IndexOf(catalog.Value, value) >= 0)
			{
				face = value;
			}
		}
		catch
		{
		}
	}

	public async void Menu(string cmd)
	{
		string[] array = await Task.Run(() => catalog.Value);
		if (cmd.StartsWith("font30:"))
		{
			string text = cmd.Substring(7);
			if (text != "" && Array.IndexOf(array, text) < 0)
			{
				return;
			}
			if (face != text)
			{
				face = text;
				Clear();
				try
				{
					File.WriteAllText(pref, face);
				}
				catch
				{
					send("{\"notice\":\"字体仅在本次生效，无法写入设置\"}");
				}
			}
		}
		send(new JavaScriptSerializer().Serialize(new
		{
			fonts30 = array,
			face30 = face
		}));
	}

	public void Clear()
	{
		revision++;
		last = (pending = "");
		id = 0;
		path = "";
		Erase();
	}

	private void Erase()
	{
		if (file != "")
		{
			try
			{
				File.Delete(file);
				file = "";
			}
			catch
			{
			}
		}
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern uint GetShortPathName(string path, StringBuilder result, int capacity);

	public void Update(VerseChannel channel, string text, string next)
	{
		if (!(face == ""))
		{
			if (channel.Loaded(id))
			{
				Erase();
			}
			if (!busy && (!(text == last) || !(next == pending)))
			{
				Clear();
				last = text;
				pending = next;
				Build(VerseChannel.Letters(text, next), face, revision);
			}
		}
	}

	private async void Build(string chars, string name, int ticket)
	{
		busy = true;
		string dest = "";
		try
		{
			dest = Path.Combine(Path.GetDirectoryName(pref), "HMType30-" + Guid.NewGuid().ToString("N") + ".png");
			await Task.Run(delegate
			{
				Render(dest, chars, name);
			});
			if (ticket == revision)
			{
				StringBuilder stringBuilder = new StringBuilder(1024);
				uint shortPathName = GetShortPathName(dest, stringBuilder, stringBuilder.Capacity);
				file = dest;
				path = ((shortPathName != 0 && shortPathName < stringBuilder.Capacity && stringBuilder.ToString().EndsWith(Path.GetFileName(dest), StringComparison.OrdinalIgnoreCase)) ? stringBuilder.ToString() : dest);
				shortPathName = GetShortPathName(Path.GetDirectoryName(dest), stringBuilder, stringBuilder.Capacity);
				if (shortPathName != 0 && shortPathName < stringBuilder.Capacity)
				{
					path = Path.Combine(stringBuilder.ToString(), Path.GetFileName(dest));
				}
				dest = "";
				id = Interlocked.Increment(ref counter);
				if (id == 0)
				{
					id = Interlocked.Increment(ref counter);
				}
			}
		}
		catch
		{
			if (ticket == revision)
			{
				send("{\"notice\":\"此字体暂不可用，已使用原字形\"}");
			}
		}
		finally
		{
			busy = false;
			if (dest != "")
			{
				try
				{
					File.Delete(dest);
				}
				catch
				{
				}
			}
		}
	}

	public static void Render(string output, string chars, string name)
	{
		int num = Math.Min(16, chars.Length);
		int num2 = (chars.Length + num - 1) / num;
		using Bitmap bitmap = new Bitmap(96 * num, 96 * num2, PixelFormat.Format32bppArgb);
		using Graphics graphics = Graphics.FromImage(bitmap);
		using FontFamily fontFamily = new FontFamily(name);
		using Font font = new Font(fontFamily, 68f, (!fontFamily.IsStyleAvailable(FontStyle.Regular)) ? (fontFamily.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Italic) : FontStyle.Regular, GraphicsUnit.Pixel);
		using StringFormat stringFormat = StringFormat.GenericTypographic;
		StringAlignment stringAlignment = (stringFormat.LineAlignment = StringAlignment.Center);
		StringAlignment alignment = stringAlignment;
		stringFormat.Alignment = alignment;
		stringFormat.FormatFlags |= StringFormatFlags.NoWrap;
		graphics.Clear(Color.Transparent);
		graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
		for (int i = 0; i < chars.Length; i++)
		{
			RectangleF rectangleF = new RectangleF(96 * (i % num), 96 * (i / num), 96f, 96f);
			graphics.SetClip(rectangleF);
			graphics.DrawString(chars[i].ToString(), font, Brushes.White, rectangleF, stringFormat);
		}
		graphics.ResetClip();
		bitmap.Save(output, ImageFormat.Png);
	}
}
public class HuntEntry
{
	private static int started;

	public static int Boot(string unused)
	{
		if (Interlocked.Exchange(ref started, 1) != 0)
		{
			return 0;
		}
		try
		{
			Thread thread = new Thread((ThreadStart)delegate
			{
				try
				{
					Console27.Start();
					Migration.Start();
					Coop.Begin();
					PanelMusic panelMusic = new PanelMusic();
					_ = panelMusic.Handle;
					try
					{
						Application.Run();
					}
					finally
					{
						panelMusic.Finish33();
					}
					GC.KeepAlive(panelMusic);
				}
				catch (Exception)
				{
				}
			});
			thread.IsBackground = true;
			thread.SetApartmentState(ApartmentState.STA);
			thread.Start();
			return 0;
		}
		catch
		{
			return 1;
		}
	}
}
internal static class LevelBar
{
	private static MemoryMappedFile file;

	private static MemoryMappedViewAccessor mem;

	private static int keyAt;

	private static bool armed;

	public static void Key(string key)
	{
		if (key == "up" || key == "down")
		{
			armed = true;
			keyAt = Environment.TickCount;
		}
	}

	public static void Show(bool panel, int level)
	{
		if (panel || !armed || (uint)(Environment.TickCount - keyAt) > 1500u)
		{
			return;
		}
		armed = false;
		try
		{
			if (mem == null)
			{
				file = MemoryMappedFile.CreateOrOpen("Local\\HuntMusic.Level." + Process.GetCurrentProcess().Id, 32L);
				mem = file.CreateViewAccessor(0L, 32L);
			}
			mem.Write(4L, level);
			mem.Write(8L, Stopwatch.GetTimestamp());
		}
		catch
		{
		}
	}
}
internal static class Live
{
	private sealed class Ask
	{
		public int n;

		public string by;

		public string key;

		public string text;

		public int at;
	}

	private const string Agent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

	private static readonly Regex Wish = new Regex("^\\s*点歌[\\s\u3000:：,，]+(\\S.{0,59})$");

	private static readonly int[] Order = new int[32]
	{
		46, 47, 18, 2, 53, 8, 23, 32, 15, 50,
		10, 31, 58, 3, 45, 35, 27, 43, 5, 49,
		33, 9, 42, 19, 29, 28, 14, 39, 12, 38,
		41, 13
	};

	private static readonly JavaScriptSerializer js = new JavaScriptSerializer
	{
		MaxJsonLength = 8388608
	};

	private static readonly ConcurrentQueue<Ask> asks = new ConcurrentQueue<Ask>();

	private static readonly Dictionary<string, int> lately = new Dictionary<string, int>();

	private static readonly object gate = new object();

	private static System.Windows.Forms.Timer timer;

	private static CancellationTokenSource stop;

	private static MusicSite site;

	private static string room = "";

	private static bool on;

	private static volatile string phase = "off";

	private static volatile string title = "";

	private static volatile bool airing;

	private static string told = "";

	private static int serial;

	private static int beat;

	private static bool finding;

	private static bool used;

	private static bool heardAny;

	private static int odd;

	private static string PrefFile => Path.Combine(Paths16.Base, "live.json");

	private static string LogFile => Path.Combine(Paths16.Base, "live.log");

	private static void Log(string text)
	{
		try
		{
			lock (gate)
			{
				if (File.Exists(LogFile) && new FileInfo(LogFile).Length > 262144)
				{
					File.Delete(LogFile);
				}
				File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + "\r\n", Encoding.UTF8);
			}
		}
		catch
		{
		}
	}

	public static async void Message(MusicSite from, string cmd)
	{
		try
		{
			if (cmd == "live:ready")
			{
				site = from;
				told = "";
				if (timer != null)
				{
					return;
				}
				try
				{
					Dictionary<string, object> dictionary = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(PrefFile));
					room = Regex.Match((dictionary["room"] as string) ?? "", "^\\d{0,12}").Value;
					object obj = dictionary["on"];
					bool flag = default(bool);
					int num;
					if (obj is bool)
					{
						flag = (bool)obj;
						num = 1;
					}
					else
					{
						num = 0;
					}
					on = ((uint)num & (flag ? 1u : 0u)) != 0 && room != "";
				}
				catch
				{
				}
				timer = new System.Windows.Forms.Timer
				{
					Interval = 200
				};
				timer.Tick += delegate
				{
					Tick();
				};
				timer.Start();
				if (on)
				{
					Start();
				}
			}
			else if (cmd == "live:off")
			{
				on = false;
				Ask result;
				while (asks.TryDequeue(out result))
				{
				}
				Stop();
				phase = "off";
				Save();
			}
			else if (cmd.StartsWith("live:on:", StringComparison.Ordinal))
			{
				string value = Regex.Match(cmd.Substring(8), "^\\d{1,12}$").Value;
				if (!(value == ""))
				{
					room = value;
					on = true;
					Save();
					Start();
				}
			}
			else
			{
				if (!cmd.StartsWith("live:mine:", StringComparison.Ordinal))
				{
					return;
				}
				string value2 = Regex.Match(cmd.Substring(10), "^\\d{1,20}$").Value;
				if (!(value2 == "") && !(room != ""))
				{
					string text = Convert.ToString(Data(await Get("https://api.live.bilibili.com/room/v1/Room/getRoomInfoOld?mid=" + value2, null))?["roomid"]);
					if (room == "" && Regex.IsMatch(text ?? "", "^[1-9]\\d*$"))
					{
						from.Tell(js.Serialize(new
						{
							live = new
							{
								own = text
							}
						}));
					}
				}
			}
		}
		catch
		{
		}
	}

	public static void Detach(MusicSite from)
	{
		if (site == from)
		{
			site = null;
			finding = false;
		}
	}

	private static void Save()
	{
		try
		{
			File.WriteAllText(PrefFile, js.Serialize(new { room, on }));
		}
		catch
		{
		}
	}

	private static async void Tick()
	{
		MusicSite target = site;
		if (target == null)
		{
			return;
		}
		string text = js.Serialize(new { room, on, phase, title, airing });
		if (text != told)
		{
			told = text;
			target.Tell("{\"live\":{\"state\":" + text + "}}");
		}
		else if ((used |= on) && ++beat % 5 == 0)
		{
			target.Tell("{\"live\":{\"tick\":true}}");
		}
		if (finding || asks.IsEmpty || !target.Ready || !asks.TryDequeue(out var ask) || (uint)(Environment.TickCount - ask.at) > 300000u)
		{
			return;
		}
		finding = true;
		object rows = null;
		try
		{
			rows = await target.LiveFind(ask.text);
		}
		catch
		{
		}
		if (site == target)
		{
			finding = false;
			if (on)
			{
				Log("点歌结果 " + ask.text + "：" + Found(rows));
				target.Tell(js.Serialize(new
				{
					live = new
					{
						song = new { ask.n, ask.by, ask.key, ask.text, rows }
					}
				}));
			}
		}
	}

	private static string Found(object rows)
	{
		if (!(rows is IList list))
		{
			return "搜索失败";
		}
		if (list.Count != 0)
		{
			return list.Count + " 首，第一首 " + Convert.ToString((list[0] as IList)?[1]);
		}
		return "没有找到";
	}

	private static void Said(IList info)
	{
		if (!on)
		{
			return;
		}
		string text = info[1] as string;
		Match match = Wish.Match(text ?? "");
		if (!match.Success)
		{
			return;
		}
		IList obj = info[2] as IList;
		string text2 = Convert.ToString(obj?[0]);
		string key = ((text2 != "" && text2 != "0") ? text2 : Convert.ToString((info[0] as IList)?[7]));
		string text3 = Convert.ToString(obj?[1]);
		int tickCount = Environment.TickCount;
		lock (lately)
		{
			if (lately.TryGetValue(key, out var value) && (uint)(tickCount - value) < 3000u)
			{
				return;
			}
			if (lately.Count > 2000)
			{
				lately.Clear();
			}
			lately[key] = tickCount;
		}
		if (asks.Count < 40)
		{
			string text4 = Regex.Replace(match.Groups[1].Value, "\\s+", " ").Trim();
			Log("点歌 " + text4);
			asks.Enqueue(new Ask
			{
				n = Interlocked.Increment(ref serial),
				by = ((text3.Length > 24) ? text3.Substring(0, 24) : text3),
				key = key,
				text = text4,
				at = tickCount
			});
		}
	}

	private static void Stop()
	{
		CancellationTokenSource cancellationTokenSource = stop;
		stop = null;
		cancellationTokenSource?.Cancel();
	}

	private static void Start()
	{
		Stop();
		CancellationTokenSource mine = (stop = new CancellationTokenSource());
		string id = room;
		phase = "wait";
		title = "";
		Task.Run(() => Loop(id, mine.Token));
	}

	private static async Task Loop(string id, CancellationToken quit)
	{
		int fails = 0;
		while (!quit.IsCancellationRequested)
		{
			long began = Environment.TickCount;
			string why = "断开";
			try
			{
				if (!(await Once(id, quit)))
				{
					if (!quit.IsCancellationRequested)
					{
						on = false;
						phase = "none";
						Save();
						Log("没有直播间 " + id);
					}
					break;
				}
			}
			catch (Exception ex)
			{
				why = ex.GetBaseException().Message;
			}
			if (quit.IsCancellationRequested)
			{
				break;
			}
			fails = (((uint)(Environment.TickCount - began) <= 60000) ? (fails + 1) : 0);
			if (!quit.IsCancellationRequested)
			{
				phase = "again";
			}
			Log("连接中断：" + why);
			try
			{
				await Task.Delay(Math.Min(30000, 2000 * (1 << Math.Min(fails, 4))), quit);
			}
			catch (OperationCanceledException)
			{
				break;
			}
		}
	}

	private static async Task<bool> Once(string id, CancellationToken quit)
	{
		string input = await Get("https://api.live.bilibili.com/room/v1/Room/get_info?room_id=" + id, null);
		IDictionary dictionary = js.DeserializeObject(input) as IDictionary;
		IDictionary dictionary2 = dictionary?["data"] as IDictionary;
		string real = Convert.ToString(dictionary2?["room_id"]);
		if (Convert.ToString(dictionary?["code"]) != "0" || !Regex.IsMatch(real ?? "", "^[1-9]\\d*$"))
		{
			if (Convert.ToString(dictionary?["code"]) == "1" || Convert.ToString(dictionary?["code"]) == "0")
			{
				return false;
			}
			throw new Exception("直播间信息 " + dictionary?["code"]);
		}
		title = Convert.ToString(dictionary2["title"]);
		airing = Convert.ToString(dictionary2["live_status"]) == "1";
		string buvid = "";
		try
		{
			buvid = Convert.ToString(Data(await Get("https://api.bilibili.com/x/frontend/finger/spi", null))?["b_3"]);
		}
		catch
		{
		}
		string keys = await Keys();
		input = await Get("https://api.live.bilibili.com/xlive/web-room/v1/index/getDanmuInfo?" + Sign(new SortedDictionary<string, string>(StringComparer.Ordinal)
		{
			["id"] = real,
			["type"] = "0",
			["web_location"] = "444.8"
		}, keys), buvid);
		IDictionary dictionary3 = js.DeserializeObject(input) as IDictionary;
		IDictionary data = dictionary3?["data"] as IDictionary;
		if (!(data?["host_list"] is IList { Count: not 0 } list))
		{
			throw new Exception("弹幕服务器 " + dictionary3?["code"]);
		}
		Exception ex = null;
		foreach (IDictionary item in list)
		{
			string text = Convert.ToString(item["host"]);
			if (!Regex.IsMatch(text ?? "", "^[A-Za-z0-9.-]+\\.(chat\\.bilibili\\.com|bilibili\\.com)$"))
			{
				continue;
			}
			using ClientWebSocket ws = new ClientWebSocket();
			try
			{
				using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(quit);
				limit.CancelAfter(10000);
				await ws.ConnectAsync(new Uri("wss://" + text + ":" + Convert.ToInt32(item["wss_port"]) + "/sub"), limit.Token);
			}
			catch (Exception ex2) when (!quit.IsCancellationRequested)
			{
				ex = ex2;
				goto end_IL_0481;
			}
			await Listen(ws, js.Serialize(new
			{
				uid = 0,
				roomid = long.Parse(real),
				protover = 0,
				platform = "web",
				type = 2,
				buvid = buvid,
				key = Convert.ToString(data["token"])
			}), quit);
			return true;
			end_IL_0481:;
		}
		throw ex ?? new Exception("没有可用的弹幕服务器");
	}

	private static byte[] Pack(int kind, string body)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(body);
		byte[] array = new byte[16 + bytes.Length];
		Put(array, 0, array.Length);
		array[5] = 16;
		array[7] = 1;
		Put(array, 8, kind);
		Put(array, 12, 1);
		Buffer.BlockCopy(bytes, 0, array, 16, bytes.Length);
		return array;
	}

	private static void Put(byte[] p, int at, int v)
	{
		p[at] = (byte)(v >> 24);
		p[at + 1] = (byte)(v >> 16);
		p[at + 2] = (byte)(v >> 8);
		p[at + 3] = (byte)v;
	}

	private static int Num(byte[] p, int at)
	{
		return (p[at] << 24) | (p[at + 1] << 16) | (p[at + 2] << 8) | p[at + 3];
	}

	private static List<KeyValuePair<int, string>> Unpack(byte[] all)
	{
		List<KeyValuePair<int, string>> list = new List<KeyValuePair<int, string>>();
		Unpack(all, list, 0);
		return list;
	}

	private static void Unpack(byte[] all, List<KeyValuePair<int, string>> got, int depth)
	{
		int num;
		for (int i = 0; i + 16 <= all.Length; i += num)
		{
			num = Num(all, i);
			int num2 = (all[i + 4] << 8) | all[i + 5];
			int num3 = (all[i + 6] << 8) | all[i + 7];
			int num4 = Num(all, i + 8);
			if (num2 < 16 || num < num2 || num > all.Length - i)
			{
				break;
			}
			if (num4 == 5 && num3 >= 2)
			{
				if (num3 == 2 && depth < 2 && num - num2 > 2)
				{
					Unpack(Inflate(all, i + num2, num - num2), got, depth + 1);
				}
				else if (odd++ == 0)
				{
					Log("弹幕格式未知：" + num3);
				}
			}
			else if (num4 == 5 || num4 == 8)
			{
				got.Add(new KeyValuePair<int, string>(num4, Encoding.UTF8.GetString(all, i + num2, num - num2)));
			}
		}
	}

	private static byte[] Inflate(byte[] all, int at, int count)
	{
		using MemoryStream stream = new MemoryStream(all, at + 2, count - 2);
		using DeflateStream deflateStream = new DeflateStream(stream, CompressionMode.Decompress);
		using MemoryStream memoryStream = new MemoryStream();
		byte[] array = new byte[16384];
		int count2;
		while ((count2 = deflateStream.Read(array, 0, array.Length)) > 0)
		{
			memoryStream.Write(array, 0, count2);
			if (memoryStream.Length > 33554432)
			{
				throw new InvalidDataException("消息过长");
			}
		}
		return memoryStream.ToArray();
	}

	private static async Task Listen(ClientWebSocket ws, string hello, CancellationToken quit)
	{
		CancellationTokenSource end = CancellationTokenSource.CreateLinkedTokenSource(quit);
		try
		{
			await ws.SendAsync(new ArraySegment<byte>(Pack(7, hello)), WebSocketMessageType.Binary, endOfMessage: true, end.Token);
			Task pulse = null;
			int heard = Environment.TickCount;
			byte[] part = new byte[16384];
			MemoryStream whole = new MemoryStream();
			try
			{
				while (true)
				{
					WebSocketReceiveResult webSocketReceiveResult = await ws.ReceiveAsync(new ArraySegment<byte>(part), end.Token);
					if (webSocketReceiveResult.MessageType == WebSocketMessageType.Close)
					{
						throw new Exception("服务器关闭了连接");
					}
					whole.Write(part, 0, webSocketReceiveResult.Count);
					if (whole.Length > 8388608)
					{
						break;
					}
					if (!webSocketReceiveResult.EndOfMessage)
					{
						continue;
					}
					heard = Environment.TickCount;
					byte[] all = whole.ToArray();
					whole.SetLength(0L);
					foreach (KeyValuePair<int, string> item in Unpack(all))
					{
						int key = item.Key;
						string value = item.Value;
						switch (key)
						{
						case 8:
							if (!value.Replace(" ", "").Contains("\"code\":0"))
							{
								throw new Exception("没有通过认证");
							}
							phase = "ok";
							heardAny = false;
							Log("已连接");
							pulse = pulse ?? Task.Run(async delegate
							{
								while (!end.IsCancellationRequested)
								{
									await ws.SendAsync(new ArraySegment<byte>(Pack(2, "")), WebSocketMessageType.Binary, endOfMessage: true, end.Token);
									await Task.Delay(30000, end.Token);
									if ((uint)(Environment.TickCount - heard) > 70000u)
									{
										end.Cancel();
									}
								}
							});
							break;
						case 5:
							Read(value);
							break;
						}
					}
				}
				throw new Exception("消息过长");
			}
			finally
			{
				end.Cancel();
				try
				{
					if (pulse != null)
					{
						await pulse;
					}
				}
				catch
				{
				}
			}
		}
		finally
		{
			if (end != null)
			{
				((IDisposable)end).Dispose();
			}
		}
	}

	private static void Read(string body)
	{
		try
		{
			if (!body.Contains("DANMU_MSG") && !body.Contains("\"LIVE\"") && !body.Contains("\"PREPARING\"") && !body.Contains("ROOM_CHANGE"))
			{
				return;
			}
			IDictionary dictionary = js.DeserializeObject(body) as IDictionary;
			string text = Convert.ToString(dictionary?["cmd"]);
			if (text.StartsWith("DANMU_MSG", StringComparison.Ordinal))
			{
				if (!heardAny)
				{
					heardAny = true;
					Log("开始收到弹幕");
				}
				Said((IList)dictionary["info"]);
				return;
			}
			switch (text)
			{
			case "LIVE":
				airing = true;
				break;
			case "PREPARING":
				airing = false;
				break;
			case "ROOM_CHANGE":
				title = Convert.ToString((dictionary["data"] as IDictionary)?["title"]) ?? title;
				break;
			}
		}
		catch
		{
		}
	}

	private static IDictionary Data(string text)
	{
		return (js.DeserializeObject(text) as IDictionary)?["data"] as IDictionary;
	}

	internal static async Task<string> Get(string url, string buvid, string referer = "https://live.bilibili.com/")
	{
		ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
		req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
		req.Referer = referer;
		req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
		req.AllowAutoRedirect = false;
		if (!string.IsNullOrEmpty(buvid))
		{
			req.Headers["Cookie"] = "buvid3=" + buvid;
		}
		Task<WebResponse> task = req.GetResponseAsync();
		if (await Task.WhenAny(task, Task.Delay(8000)).ConfigureAwait(continueOnCapturedContext: false) != task)
		{
			req.Abort();
			task.ContinueWith((Task<WebResponse> t) => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
			throw new Exception("超时");
		}
		using WebResponse resp = await task.ConfigureAwait(continueOnCapturedContext: false);
		using StreamReader reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8);
		return await reader.ReadToEndAsync().ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<string> Keys()
	{
		IDictionary dictionary = Data(await Get("https://api.bilibili.com/x/web-interface/nav", null))?["wbi_img"] as IDictionary;
		string text = Path.GetFileNameWithoutExtension(Convert.ToString(dictionary?["img_url"])) + Path.GetFileNameWithoutExtension(Convert.ToString(dictionary?["sub_url"]));
		if (text.Length < 64)
		{
			throw new Exception("没有拿到签名用的串");
		}
		StringBuilder stringBuilder = new StringBuilder();
		int[] order = Order;
		foreach (int index in order)
		{
			stringBuilder.Append(text[index]);
		}
		return stringBuilder.ToString();
	}

	private static string Sign(SortedDictionary<string, string> query, string keys)
	{
		query["wts"] = ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds).ToString();
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, string> item in query)
		{
			list.Add(item.Key + "=" + Uri.EscapeDataString(item.Value));
		}
		string text = string.Join("&", list);
		using MD5 mD = MD5.Create();
		return text + "&w_rid=" + BitConverter.ToString(mD.ComputeHash(Encoding.UTF8.GetBytes(text + keys))).Replace("-", "").ToLowerInvariant();
	}

	internal static async Task<object> QQ(string word)
	{
		IDictionary obj = Data(await Get("https://c.y.qq.com/splcloud/fcgi-bin/smartbox_new.fcg?format=json&key=" + Uri.EscapeDataString(word), null, "https://y.qq.com/"))?["song"] as IDictionary;
		List<object[]> list = new List<object[]>();
		if (obj?["itemlist"] is IList list2)
		{
			foreach (IDictionary item in list2)
			{
				string text = Convert.ToString(item["mid"]);
				string text2 = Convert.ToString(item["name"]);
				if (Regex.IsMatch(text ?? "", "^[A-Za-z0-9]{5,32}$") && !string.IsNullOrWhiteSpace(text2))
				{
					list.Add(new object[7]
					{
						text,
						text2,
						Convert.ToString(item["singer"]),
						"",
						false,
						"",
						""
					});
				}
			}
		}
		return list;
	}
}
internal static class Migration
{
	private const string Support = "HuntMusicMod";

	private static string Backup => Path.Combine(Paths16.Base, "LegacyBackup");

	private static string Location => Path.GetDirectoryName(typeof(Migration).Assembly.Location);

	private static bool Safe(string p)
	{
		for (DirectoryInfo directoryInfo = new DirectoryInfo(Path.GetFullPath(p)); directoryInfo != null; directoryInfo = directoryInfo.Parent)
		{
			if ((File.Exists(directoryInfo.FullName) || Directory.Exists(directoryInfo.FullName)) && (File.GetAttributes(directoryInfo.FullName) & FileAttributes.ReparsePoint) != 0)
			{
				return false;
			}
		}
		return true;
	}

	private static string Native()
	{
		string location = Location;
		string directoryName = Path.GetDirectoryName(location);
		if (!string.Equals(Path.GetFileName(location), "HuntMusicMod", StringComparison.OrdinalIgnoreCase) || !string.Equals(Path.GetFileName(directoryName), "nativePC", StringComparison.OrdinalIgnoreCase) || !Safe(location))
		{
			return null;
		}
		if (!File.Exists(Path.Combine(Path.GetDirectoryName(directoryName), "MonsterHunterWorld.exe")) || !File.Exists(Path.Combine(directoryName, "plugins\\HuntMusicMain.dll")))
		{
			return null;
		}
		return directoryName;
	}

	private static Dictionary<string, List<string>> Manifest()
	{
		Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
		using StreamReader streamReader = new StreamReader(typeof(Migration).Assembly.GetManifestResourceStream("legacy13"));
		string text;
		while ((text = streamReader.ReadLine()) != null)
		{
			string[] array = text.Split('|');
			if (array.Length != 2 || array[0].Contains("..") || Path.IsPathRooted(array[0]) || array[0].Contains(":"))
			{
				throw new InvalidDataException();
			}
			if (!dictionary.ContainsKey(array[0]))
			{
				dictionary[array[0]] = new List<string>();
			}
			dictionary[array[0]].Add(array[1]);
		}
		return dictionary;
	}

	private static string Hash(Stream stream)
	{
		stream.Position = 0L;
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(stream)).Replace("-", "");
	}

	private static string HashFile(string path)
	{
		using FileStream stream = File.OpenRead(path);
		return Hash(stream);
	}

	private static void Log(string dir, string message)
	{
		File.AppendAllText(Path.Combine(dir, "记录.txt"), DateTime.Now.ToString("s") + "  " + message + Environment.NewLine, Encoding.UTF8);
	}

	internal static bool Sweep(string root, string archive, bool waitForExit)
	{
		root = Path.GetFullPath(root);
		archive = Path.GetFullPath(archive);
		if (!Safe(root) || !Safe(archive))
		{
			return false;
		}
		Dictionary<string, List<string>> dictionary = Manifest();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		List<string> list = new List<string>(dictionary.Keys);
		list.Sort(delegate(string x, string y)
		{
			int num3 = ((!x.StartsWith("plugins\\")) ? 1 : 0);
			int num4 = ((!y.StartsWith("plugins\\")) ? 1 : 0);
			return (num3 != num4) ? (num3 - num4) : string.CompareOrdinal(x, y);
		});
		string text = Path.Combine(archive, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		bool result = false;
		int num = 0;
		foreach (string item2 in list)
		{
			string text2 = Path.Combine(root, item2);
			bool flag = item2.StartsWith("plugins\\");
			bool flag2 = flag && item2.EndsWith(".dll");
			string item = (flag ? Path.GetFileNameWithoutExtension(item2) : item2.Split('\\')[0]);
			if (!flag)
			{
				hashSet.Add(item);
			}
			if (hashSet2.Contains(item) || !File.Exists(text2))
			{
				continue;
			}
			if (!text2.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase) || !Safe(text2))
			{
				if (flag2)
				{
					hashSet2.Add(item);
				}
				continue;
			}
			try
			{
				if (waitForExit && flag2)
				{
					result = true;
					hashSet2.Add(item);
					continue;
				}
				if (!Directory.Exists(text))
				{
					Directory.CreateDirectory(text);
					Log(text, "猎场音乐旧版文件备份，原目录 " + root);
				}
				string text3 = Path.Combine(text, item2);
				using FileStream fileStream = new FileStream(text2, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
				string text4 = Hash(fileStream);
				if (!dictionary[item2].Contains(text4))
				{
					if (flag2)
					{
						hashSet2.Add(item);
					}
					Log(text, "保留，文件内容不同 " + item2);
					continue;
				}
				Directory.CreateDirectory(Path.GetDirectoryName(text3));
				if (!Safe(text3))
				{
					throw new IOException();
				}
				using (FileStream fileStream2 = new FileStream(text3, FileMode.CreateNew, FileAccess.Write, FileShare.None))
				{
					fileStream.Position = 0L;
					fileStream.CopyTo(fileStream2);
					fileStream2.Flush(flushToDisk: true);
				}
				if (HashFile(text3) != text4 || !Safe(text2) || HashFile(text2) != text4)
				{
					throw new IOException("文件校验失败");
				}
				File.Delete(text2);
				num++;
				Log(text, "已备份并清理 " + item2);
			}
			catch (Exception ex)
			{
				if (flag2)
				{
					hashSet2.Add(item);
				}
				result = true;
				if (Directory.Exists(text))
				{
					Log(text, "保留或待重试 " + item2 + " " + ex.Message);
				}
			}
		}
		foreach (string item3 in hashSet)
		{
			if (hashSet2.Contains(item3))
			{
				continue;
			}
			string path = Path.Combine(root, item3);
			string[] array = new string[4] { "runtimes\\win-x64\\native", "runtimes\\win-x64", "runtimes", "" };
			foreach (string path2 in array)
			{
				string text5 = Path.Combine(path, path2);
				try
				{
					if (Directory.Exists(text5) && Safe(text5) && Directory.GetFileSystemEntries(text5).Length == 0)
					{
						Directory.Delete(text5, recursive: false);
					}
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
		}
		if (Directory.Exists(text))
		{
			Log(text, "清理文件数 " + num);
		}
		return result;
	}

	public static void Start()
	{
		try
		{
			string text = Native();
			if (text == null)
			{
				return;
			}
			using Process process = Process.GetCurrentProcess();
			if (!string.Equals(process.MainModule.FileName, Path.Combine(Path.GetDirectoryName(text), "MonsterHunterWorld.exe"), StringComparison.OrdinalIgnoreCase) || !Sweep(text, Backup, waitForExit: true))
			{
				return;
			}
			string text2 = Path.Combine(Location, "HuntMusicCleanup.exe");
			if (!Safe(text2) || HashFile(text2) != "BA058C9934DA0C9ABC21DE36E7871BD698517146473C328AFAA62B70E6337401")
			{
				return;
			}
			using (Process.Start(new ProcessStartInfo(text2, process.Id + " " + process.StartTime.ToUniversalTime().Ticks)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				WindowStyle = ProcessWindowStyle.Hidden,
				WorkingDirectory = Location
			}))
			{
			}
		}
		catch
		{
		}
	}
}
public sealed class Mix22
{
	[StructLayout(LayoutKind.Sequential, Pack = 2)]
	public struct Format
	{
		public short tag;

		public short channels;

		public int rate;

		public int bps;

		public short align;

		public short bits;

		public short cb;
	}

	public struct Prop
	{
		public long variant;

		public int size;

		public IntPtr ptr;
	}

	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[ComVisible(true)]
	[Guid("41D949AB-9862-444A-80F6-C261334DA5EB")]
	public interface Done
	{
		[PreserveSig]
		int ActivateCompleted(Op task);
	}

	[ComImport]
	[Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	public interface Op
	{
		void GetActivateResult(out int error, [MarshalAs(UnmanagedType.IUnknown)] out object client);
	}

	[ComVisible(true)]
	[Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	public interface Agile
	{
	}

	[ComVisible(true)]
	[ClassInterface(ClassInterfaceType.None)]
	public class Handler : Done, Agile
	{
		public Exception error;

		public Client result;

		public ManualResetEvent ready = new ManualResetEvent(initialState: false);

		public int ActivateCompleted(Op task)
		{
			try
			{
				task.GetActivateResult(out var errorCode, out var client);
				Marshal.ThrowExceptionForHR(errorCode);
				result = (Client)client;
			}
			catch (Exception ex)
			{
				error = ex;
			}
			finally
			{
				ready.Set();
			}
			return 0;
		}
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2")]
	public interface Client
	{
		void Init(int mode, uint flags, long length, long interval, ref Format format, IntPtr session);

		void Buffer(out int frames);

		void Latency(out long t);

		void Padding(out int p);

		void IsSupported();

		void MixFormat();

		void Period();

		void Start();

		void Stop();

		void Reset();

		void Event(IntPtr handle);

		void Service(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317")]
	public interface Capture
	{
		void Buffer(out IntPtr data, out int count, out int flags, IntPtr dev, IntPtr stamp);

		void Release(int frames);

		void Next(out int n);
	}

	[ComImport]
	[Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
	private class DeviceList
	{
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
	private interface Devices
	{
		void Enum();

		void Default(int flow, int role, out Device dev);
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
	private interface Device
	{
		void Activate(ref Guid iid, int ctx, IntPtr prop, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
	}

	[ComImport]
	[Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface Render
	{
		void Buffer(int n, out IntPtr ptr);

		void Release(int n, int flags);
	}

	[ComImport]
	[Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface Volume
	{
		void Set(float val, IntPtr e);

		void Get(out float val);

		void Mute(int m, IntPtr e);

		void IsMuted(out int m);
	}

	public sealed class Sink : IDisposable
	{
		private Client client;

		private Render render;

		private Volume gain;

		private int max;

		private bool started;

		public Sink()
		{
			Guid iid = typeof(Client).GUID;
			Devices obj = (Devices)new DeviceList();
			obj.Default(0, 1, out var dev);
			dev.Activate(ref iid, 23, IntPtr.Zero, out var obj2);
			client = (Client)obj2;
			Marshal.ReleaseComObject(dev);
			Marshal.ReleaseComObject(obj);
			IntPtr intPtr = Marshal.AllocHGlobal(16);
			try
			{
				Marshal.Copy(Guid.NewGuid().ToByteArray(), 0, intPtr, 16);
				Format format = PCM();
				client.Init(0, 2282225664u, 1400000L, 0L, ref format, intPtr);
				client.Buffer(out max);
				iid = typeof(Render).GUID;
				client.Service(ref iid, out obj2);
				render = (Render)obj2;
				iid = typeof(Volume).GUID;
				client.Service(ref iid, out obj2);
				gain = (Volume)obj2;
			}
			finally
			{
				Marshal.FreeHGlobal(intPtr);
			}
		}

		public void Silence(bool mute)
		{
			gain.Mute(mute ? 1 : 0, IntPtr.Zero);
		}

		public bool Write(float[] buffer, int len)
		{
			client.Padding(out var p);
			int num = len / 2;
			if (num <= 0 || num > max - p)
			{
				return false;
			}
			render.Buffer(num, out var ptr);
			try
			{
				Marshal.Copy(buffer, 0, ptr, num * 2);
			}
			finally
			{
				render.Release(num, 0);
			}
			if (!started && p + num >= 1440)
			{
				client.Start();
				started = true;
			}
			return started;
		}

		public void Dispose()
		{
			if (started)
			{
				try
				{
					client.Stop();
				}
				catch
				{
				}
			}
			Marshal.ReleaseComObject(gain);
			Marshal.ReleaseComObject(render);
			Marshal.ReleaseComObject(client);
		}
	}

	public static Format PCM()
	{
		return new Format
		{
			tag = 3,
			channels = 2,
			rate = 48000,
			bps = 384000,
			align = 8,
			bits = 32
		};
	}

	[DllImport("Mmdevapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
	private static extern int ActivateAudioInterfaceAsync(string path, ref Guid iid, ref Prop prop, Done handler, out Op task);

	public static Client Open(int pid)
	{
		if (pid <= 0)
		{
			throw new ArgumentException();
		}
		Handler handler = new Handler();
		IntPtr intPtr = Marshal.AllocHGlobal(12);
		try
		{
			Marshal.Copy(new int[3] { 1, pid, 0 }, 0, intPtr, 3);
			Prop prop = new Prop
			{
				variant = 65L,
				size = 12,
				ptr = intPtr
			};
			Guid iid = typeof(Client).GUID;
			Marshal.ThrowExceptionForHR(ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref iid, ref prop, handler, out var task));
			if (!handler.ready.WaitOne(4000))
			{
				throw new TimeoutException();
			}
			GC.KeepAlive(task);
			if (handler.error != null)
			{
				throw handler.error;
			}
			return handler.result;
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
	}

	public static void Loop(int pid, Func<bool> active, Action<float[], int> accept, WaitHandle halt = null)
	{
		Client client = Open(pid);
		object obj = null;
		bool flag = false;
		using AutoResetEvent autoResetEvent = new AutoResetEvent(initialState: false);
		try
		{
			Format format = PCM();
			client.Init(0, 2147876864u, 0L, 0L, ref format, IntPtr.Zero);
			Guid iid = typeof(Capture).GUID;
			client.Service(ref iid, out obj);
			Capture capture = (Capture)obj;
			client.Event(autoResetEvent.SafeWaitHandle.DangerousGetHandle());
			client.Start();
			flag = true;
			float[] array = new float[48000];
			WaitHandle[] array2 = ((halt == null) ? null : new WaitHandle[2] { halt, autoResetEvent });
			while (active())
			{
				if (array2 != null)
				{
					switch (WaitHandle.WaitAny(array2, 60))
					{
					case 0:
						return;
					case 258:
						continue;
					}
				}
				else if (!autoResetEvent.WaitOne(60))
				{
					continue;
				}
				while (active())
				{
					capture.Next(out var n);
					if (n <= 0)
					{
						break;
					}
					capture.Buffer(out var data, out n, out var flags, IntPtr.Zero, IntPtr.Zero);
					try
					{
						if (n > 0 && n <= array.Length / 2)
						{
							if ((flags & 2) != 0 || data == IntPtr.Zero)
							{
								Array.Clear(array, 0, n * 2);
							}
							else
							{
								Marshal.Copy(data, array, 0, n * 2);
							}
							accept(array, n * 2);
						}
					}
					finally
					{
						capture.Release(n);
					}
				}
			}
		}
		finally
		{
			if (flag)
			{
				try
				{
					client.Stop();
				}
				catch
				{
				}
			}
			if (obj != null)
			{
				Marshal.ReleaseComObject(obj);
			}
			Marshal.ReleaseComObject(client);
		}
	}
}
internal sealed class Moon27 : Form
{
	internal readonly long origin = ScreenBus.Now;

	internal bool jade;

	internal bool mirrored;

	internal bool first;

	internal long end;

	internal double amount;

	internal int frames;

	private int lastX = -1;

	private int lastY = -1;

	private int lastW;

	private int lastH;

	private Bitmap scene;

	public double Age => (double)(ScreenBus.Now - origin) / (double)Stopwatch.Frequency;

	public double Fade
	{
		get
		{
			if (end != 0L)
			{
				return Math.Min(1.0, (double)(ScreenBus.Now - end) / ((first ? 0.49 : 0.32) * (double)Stopwatch.Frequency));
			}
			return 0.0;
		}
	}

	protected override bool ShowWithoutActivation => true;

	internal Stream ImageData()
	{
		return typeof(Moon27).Assembly.GetManifestResourceStream((!first) ? "moon27" : (jade ? "ocean29" : "petal29"));
	}

	internal void Shape29()
	{
		if (!first)
		{
			return;
		}
		Open29 open = Open29.At(Age, base.Width, base.Height);
		int num = (int)Math.Round(open.left);
		int num2 = (int)Math.Round(open.top);
		if (num == lastX && num2 == lastY && base.Width == lastW && base.Height == lastH)
		{
			return;
		}
		lastX = num;
		lastY = num2;
		lastW = base.Width;
		lastH = base.Height;
		float num3 = Math.Max(1f, 2f * open.radius);
		using GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddArc(open.left, open.top, num3, num3, 180f, 90f);
		graphicsPath.AddArc(open.left + open.width - num3, open.top, num3, num3, 270f, 90f);
		graphicsPath.AddArc(open.left + open.width - num3, open.top + open.height - num3, num3, num3, 0f, 90f);
		graphicsPath.AddArc(open.left, open.top + open.height - num3, num3, num3, 90f, 90f);
		graphicsPath.CloseFigure();
		base.Region = new Region(graphicsPath);
	}

	internal void PaintFirst29(Graphics g, double age)
	{
		Open29 r = Open29.At(age, base.Width, base.Height);
		int num = (int)Math.Round(r.top + r.body);
		GraphicsState gstate = g.Save();
		g.SetClip(Rectangle.FromLTRB(0, 0, base.Width, num));
		if ((double)r.body > 0.01)
		{
			g.DrawImageUnscaled(scene, 0, (int)Math.Round(r.top));
		}
		g.Restore(gstate);
		gstate = g.Save();
		g.SetClip(Rectangle.FromLTRB(0, num, base.Width, base.Height));
		g.DrawImageUnscaled(scene, 0, num - (int)Math.Round(r.source));
		g.Restore(gstate);
		using Pen pen = new Pen(Color.White);
		LineCap lineCap = (pen.EndCap = LineCap.Round);
		LineCap startCap = lineCap;
		pen.StartCap = startCap;
		Wind27 wind = default(Wind27);
		wind.g = g;
		wind.pen = pen;
		wind.w = (float)base.Width / 1240f;
		wind.h = (float)base.Height / 816f;
		wind.alpha = 1f;
		wind.jade = jade;
		wind.opening = true;
		wind.Unfold29(age, r);
	}

	protected override void Dispose(bool closing)
	{
		if (closing && scene != null)
		{
			scene.Dispose();
			scene = null;
		}
		base.Dispose(closing);
	}

	internal Moon27(bool platform, bool initial)
	{
		jade = platform;
		first = initial;
		base.StartPosition = FormStartPosition.Manual;
		base.FormBorderStyle = FormBorderStyle.None;
		base.ShowInTaskbar = false;
		DoubleBuffered = true;
		base.AutoScaleMode = AutoScaleMode.None;
		base.ResizeRedraw = true;
		BackColor = Color.FromArgb(22, 34, 58);
		base.Opacity = 0.004;
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		if (base.Width < 1 || base.Height < 1)
		{
			return;
		}
		if (scene == null || scene.Size != base.ClientSize)
		{
			if (scene != null)
			{
				scene.Dispose();
			}
			scene = new Bitmap(base.Width, base.Height, PixelFormat.Format32bppPArgb);
			using Stream stream = ImageData();
			using Image image = Image.FromStream(stream);
			using Graphics graphics = Graphics.FromImage(scene);
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			graphics.DrawImage(image, base.ClientRectangle);
		}
		Graphics graphics2 = e.Graphics;
		frames++;
		if (first)
		{
			graphics2.SmoothingMode = SmoothingMode.AntiAlias;
			PaintFirst29(graphics2, Age);
			return;
		}
		graphics2.DrawImageUnscaled(scene, 0, 0);
		graphics2.SmoothingMode = SmoothingMode.AntiAlias;
		using Pen pen = new Pen(Color.White);
		LineCap lineCap = (pen.EndCap = LineCap.Round);
		LineCap startCap = lineCap;
		pen.StartCap = startCap;
		Wind27 wind = default(Wind27);
		wind.x = 0f;
		wind.y = 0f;
		wind.g = graphics2;
		wind.pen = pen;
		wind.w = (float)base.Width / 1240f;
		wind.h = (float)base.Height / 816f;
		wind.alpha = 1f;
		wind.jade = jade;
		wind.Paint(Age);
	}
}
internal class MusicSite : Form
{
	private sealed class State
	{
		public bool live;

		public bool playing;

		public bool stalled;

		public bool finished;

		public bool mismatch;

		public bool needsLogin;

		public bool precise;

		public int row;

		public double at;

		public string words;

		public string upcoming;
	}

	public class QItem
	{
		public string songMid;

		public string songName;

		public string singerName;
	}

	public class QReply
	{
		public string dissName;

		public QItem[] songlist;

		public QItem[] trackList;

		public QItem[] songs;

		public bool hasMore;

		public long totalNum;

		public long dissId;
	}

	public class Results
	{
		public Songs result { get; set; }
	}

	public class Songs
	{
		public Song[] songs { get; set; }
	}

	public class Song
	{
		public int? fee { get; set; }

		public long id { get; set; }

		public string name { get; set; }

		public Artist[] artists { get; set; }

		public int duration { get; set; }

		public Album album { get; set; }
	}

	public class Artist
	{
		public string name { get; set; }
	}

	public class Album
	{
		public string picUrl { get; set; }
	}

	public class Fees24
	{
		public Entry24[] songs { get; set; }
	}

	public class Entry24
	{
		public long id { get; set; }

		public int? fee { get; set; }
	}

	private sealed class Source37
	{
		public long id { get; set; }

		public string url { get; set; }

		public int br { get; set; }

		public long time { get; set; }

		public int code { get; set; }

		public object freeTrialInfo { get; set; }
	}

	public bool bili;

	public string goal;

	private int biliSerial;

	private bool biliMore;

	private int liveSerial;

	private const string QRoot = "https://y.qq.com/n/ryqq_v2/";

	private const string dailyMissing = "QQ 音乐已登录。个人日推还需腾讯单独授权，普通歌单可直接打开。";

	public static readonly string Pick = Path.Combine(Paths16.Base, "platform.txt");

	public bool qq;

	public Action<bool> Restart;

	private bool reopening;

	private bool matched;

	private WebView2 player;

	private int key;

	private string mid = "";

	private string playBridge;

	private readonly JavaScriptSerializer js = new JavaScriptSerializer();

	private readonly Panel audioHost34 = new Panel
	{
		TabStop = false,
		Width = 1180,
		Height = 680
	};

	private Task<WebView2> preparing23;

	private WebView2 spare23;

	private string warmed23 = "";

	private bool primed34;

	private bool fast34;

	private int warmRun23;

	private bool hadAudio;

	private int stalledTicks;

	private WebView2 accountPage;

	private Task<bool> accountLoad;

	private bool privateDisplay;

	private int acEpoch;

	private int scan23;

	private string library23;

	private bool loading23;

	private string owner21 = "";

	private string portrait21 = "";

	private string apiKey = "";

	private string playingRoute23 = "";

	private WebView2 ui;

	private WebView2 web;

	private Label info;

	private System.Windows.Forms.Timer pump = new System.Windows.Forms.Timer();

	private bool busy;

	private bool online;

	private string bridge;

	private int alpha = 82;

	private string pending = "";

	private bool signing;

	private readonly string Pref = Path.Combine(Paths16.Base, "opacity.txt");

	public readonly SongLyrics Lyrics;

	private bool failed;

	public bool retried26;

	private readonly Stopwatch startup26 = Stopwatch.StartNew();

	private bool webSelected;

	private int level;

	private int savedVolume;

	private readonly string volumeFile = Path.Combine(Paths16.Base, "volume.txt");

	private bool leaving;

	private int songSerial;

	private int request;

	private string access = "checking";

	private bool navigated;

	private int waiting;

	private int guest;

	private int memberPulse24;

	private static readonly object loaderLock = new object();

	private static bool configured;

	private bool starting;

	private string step;

	private bool shutting33;

	private Moon27 moon;

	private bool done27;

	private bool html27;

	private bool login27;

	private bool once27;

	private long ready27;

	private ScreenBus bus;

	private MemoryStream capture33;

	private MemoryStream shown33;

	private int snapshot = Environment.TickCount & 0x3FFFFFFF;

	private int screenEpoch;

	private long due;

	private long cacheAt;

	public double fraction26 = 1.0;

	public bool closing31;

	private bool clipped31;

	private int prevClip31 = -1;

	private readonly float[] bars36 = new float[11];

	private bool saving;

	private bool backed;

	private bool off;

	private bool dirty = true;

	private string lastPath;

	private volatile int relayId;

	private volatile bool relay;

	private volatile float relayVolume;

	private volatile float limiter23;

	private volatile int heard23;

	private string meter23 = "";

	private bool connecting23;

	private ManualResetEvent halt33;

	private bool querying24;

	public string Platform
	{
		get
		{
			if (!bili)
			{
				if (!qq)
				{
					return "netease";
				}
				return "qq";
			}
			return "bili";
		}
	}

	internal bool Ready
	{
		get
		{
			if (online && access == "ready" && !leaving && !shutting33 && !reopening)
			{
				return !base.IsDisposed;
			}
			return false;
		}
	}

	private string KeyFile => Path.Combine(Paths16.Base, "qq-daily.dat");

	private string Home
	{
		get
		{
			if (bili)
			{
				return "https://www.bilibili.com/robots.txt";
			}
			if (!qq)
			{
				return "https://music.163.com/";
			}
			return "https://y.qq.com/n/ryqq_v2/";
		}
	}

	public bool Covering27 => moon != null;

	private string RelayFile23 => Path.Combine(Paths16.Base, "gameAudio37.txt");

	private int WebLevel
	{
		get
		{
			if (!relay || level <= 0)
			{
				return level;
			}
			return -1;
		}
	}

	private int QQLevel => WebLevel;

	private string TimePref24 => Path.Combine(Paths16.Base, qq ? "timingQQ24.txt" : (bili ? "timingBili24.txt" : "timingCloud24.txt"));

	private static void BiliMedia(CoreWebView2 local)
	{
		string[] array = new string[3] { "bilivideo.com", "bilivideo.cn", "akamaized.net" };
		foreach (string text in array)
		{
			local.AddWebResourceRequestedFilter("https://*." + text + "/*", CoreWebView2WebResourceContext.All);
		}
		local.AddWebResourceRequestedFilter("https://*.bilivideo.cn:*/*", CoreWebView2WebResourceContext.All);
		local.WebResourceRequested += delegate(object o, CoreWebView2WebResourceRequestedEventArgs e)
		{
			try
			{
				if (Bili.Media(new Uri(e.Request.Uri)))
				{
					e.Request.Headers.SetHeader("Referer", "https://www.bilibili.com/");
				}
			}
			catch
			{
			}
		};
	}

	internal async Task<Bili.Reply> BiliAsk(string what, int ms)
	{
		if (!bili || shutting33 || base.IsDisposed || !online || access != "ready")
		{
			return null;
		}
		int n = ++biliSerial;
		if (await Run("ask:" + n + ":" + what) != "true")
		{
			return null;
		}
		Stopwatch clock = Stopwatch.StartNew();
		while (clock.ElapsedMilliseconds < ms)
		{
			await Task.Delay((clock.ElapsedMilliseconds < 1500) ? 45 : 120);
			if (shutting33 || base.IsDisposed)
			{
				return null;
			}
			string text = await Run("got:" + n);
			if (text != null && text.StartsWith("{"))
			{
				return js.Deserialize<Bili.Reply>(text);
			}
		}
		return null;
	}

	private async Task<bool> BiliCommand(string cmd, int serial)
	{
		if (cmd.StartsWith("bind:"))
		{
			await Bili.Again(this, cmd);
			return true;
		}
		if (cmd == "pauseweb" || cmd == "play" || cmd.StartsWith("fees24:") || cmd.StartsWith("mode:") || cmd.StartsWith("seek:"))
		{
			return true;
		}
		if (cmd == "home" || cmd == "charts" || cmd.StartsWith("search:") || cmd.StartsWith("list:"))
		{
			View(open: false);
			if (await Run(cmd) != "true" && serial == request)
			{
				PageError(cmd, "连接中断，请点刷新重试");
			}
			Sync();
			return true;
		}
		if (cmd != "logout" && cmd != "switch")
		{
			return false;
		}
		if (leaving)
		{
			return true;
		}
		leaving = true;
		request++;
		Lyrics.Message("lystop:" + Lyrics.generation);
		try
		{
			web.CoreWebView2.Stop();
			await web.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllSite);
			if (base.IsDisposed || shutting33)
			{
				return true;
			}
			Post("{\"resetAccount\":true,\"notice\":\"已退出登录\"}");
			View(open: false);
			if (cmd == "switch")
			{
				BeginCheck();
			}
			else
			{
				Gate("out");
			}
		}
		finally
		{
			leaving = false;
		}
		return true;
	}

	private async Task<bool> Full(string route, int serial)
	{
		string id = (route.StartsWith("list:") ? route.Substring(5) : route);
		bool any = false;
		Stopwatch clock = Stopwatch.StartNew();
		while (clock.ElapsedMilliseconds < 90000)
		{
			if (!online || leaving || (serial != request && (!any || !(playingRoute23 == route))))
			{
				return true;
			}
			string text = await Run("full:" + id);
			if (text == null || !text.StartsWith("{") || text.StartsWith("{\"failed\""))
			{
				return any;
			}
			if (text.StartsWith("{\"page\""))
			{
				any = true;
				Post(text);
				if (!text.Contains("\"partial23\":true"))
				{
					return true;
				}
			}
			await Task.Delay(any ? 200 : 90);
		}
		return any;
	}

	internal async Task<object> LiveFind(string word)
	{
		if (!bili && Regex.IsMatch(word, "^\\s*(?i:bv)1[0-9A-Za-z]{9}\\s*$"))
		{
			return new object[0];
		}
		if (qq)
		{
			return await Live.QQ(word);
		}
		string n = "L" + ++liveSerial;
		int i = 0;
		while (await Run("ask:" + n + ":find:" + Uri.EscapeDataString(word)) != "true")
		{
			if (i >= 20 || !Ready)
			{
				return null;
			}
			await Task.Delay(500);
			i++;
		}
		Stopwatch clock = Stopwatch.StartNew();
		while (clock.ElapsedMilliseconds < 20000)
		{
			await Task.Delay(120);
			if (!Ready)
			{
				return null;
			}
			string text = await Run("got:" + n);
			if (text != null && text.StartsWith("{"))
			{
				return ((IDictionary)js.DeserializeObject(text))["rows"];
			}
		}
		return null;
	}

	private string Interface()
	{
		string obj = Bili.Allow(bili ? Bili.Dress(Interface36()) : Interface36());
		int length = obj.LastIndexOf("</html>", StringComparison.Ordinal);
		return obj.Substring(0, length) + Read("coop").Replace("INIT_BILI", bili ? "true" : "false") + "</html>";
	}

	private string Interface36()
	{
		Lyrics.advance24 = LoadOffset24();
		string text = WithLevel("ui").Replace("INIT_SMOOTH37", Lyrics.smooth37 ? "true" : "false").Replace("INIT_OFFSET24", Lyrics.advance24.ToString()).Replace("INIT_QQ", qq ? "true" : "false");
		if (!qq)
		{
			return text;
		}
		return text.Replace("用网易云音乐 App 扫码，确认后自动进入", "请在下方选择 QQ 或微信登录").Replace("网易云音乐", "QQ 音乐").Replace("网易云", "QQ 音乐")
			.Replace("搜索歌曲、歌手", "搜索 QQ 歌曲、歌手");
	}

	private void StopQQ()
	{
		songSerial++;
		webSelected = false;
		matched = false;
		mid = "";
		CancelWarm23();
		preparing23 = null;
		WebView2 webView = player;
		player = null;
		if (webView != null)
		{
			try
			{
				webView.Dispose();
			}
			catch
			{
			}
		}
		if (!base.IsDisposed && !failed)
		{
			ApplyMute();
		}
	}

	private Task<string> PlayerRun(string cmd)
	{
		return RunPage34(player, cmd);
	}

	private async Task<string> RunPage34(WebView2 p, string cmd)
	{
		if (p == null || p.IsDisposed || p.Source == null || p.Source.Host != "y.qq.com")
		{
			return "null";
		}
		string text = js.Serialize(cmd);
		Task<string> call = p.ExecuteScriptAsync("(window.__hmAction20||(window.__hmAction20=" + playBridge + "))(" + text + ")");
		Task task = p.Tag as Task;
		bool flag = task != null;
		if (flag)
		{
			flag = await Task.WhenAny(call, task) != call;
		}
		if (flag)
		{
			return "null";
		}
		return await call;
	}

	private async Task<WebView2> InitPlayer23(bool spare = false)
	{
		_ = 3;
		try
		{
			_ = audioHost34.Handle;
			WebView2 p = new WebView2
			{
				TabStop = false,
				Width = 1180,
				Height = 680
			};
			if (spare)
			{
				spare23 = p;
			}
			else
			{
				player = p;
			}
			audioHost34.Controls.Add(p);
			_ = p.Handle;
			TaskCompletionSource<bool> gone = new TaskCompletionSource<bool>();
			p.Tag = gone.Task;
			p.Disposed += delegate
			{
				gone.TrySetResult(result: true);
			};
			Task init = p.EnsureCoreWebView2Async(web.CoreWebView2.Environment);
			if (await Task.WhenAny(init, gone.Task) != init)
			{
				return null;
			}
			await init;
			if ((p != player && p != spare23) || base.IsDisposed)
			{
				return null;
			}
			CoreWebView2 coreWebView = p.CoreWebView2;
			coreWebView.IsMuted = true;
			coreWebView.ProcessFailed += delegate(object o, CoreWebView2ProcessFailedEventArgs e)
			{
				if (!base.IsDisposed && e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited)
				{
					if (p == spare23)
					{
						try
						{
							BeginInvoke((Action)delegate
							{
								if (p == spare23)
								{
									CancelWarm23();
								}
							});
							return;
						}
						catch
						{
							return;
						}
					}
					if (p == player)
					{
						try
						{
							BeginInvoke((Action)delegate
							{
								if (p == player && !base.IsDisposed && matched)
								{
									QError("播放页面已退出，请重新选歌");
								}
							});
						}
						catch (InvalidOperationException)
						{
						}
					}
				}
			};
			coreWebView.Settings.IsWebMessageEnabled = false;
			coreWebView.Settings.AreDevToolsEnabled = false;
			coreWebView.Settings.IsPasswordAutosaveEnabled = false;
			coreWebView.Settings.IsGeneralAutofillEnabled = false;
			coreWebView.NavigationStarting += delegate(object o, CoreWebView2NavigationStartingEventArgs e)
			{
				if (!Official(e.Uri))
				{
					e.Cancel = true;
				}
			};
			coreWebView.NewWindowRequested += delegate(object o, CoreWebView2NewWindowRequestedEventArgs e)
			{
				e.Handled = true;
			};
			coreWebView.PermissionRequested += delegate(object o, CoreWebView2PermissionRequestedEventArgs e)
			{
				e.State = CoreWebView2PermissionState.Deny;
			};
			coreWebView.DownloadStarting += delegate(object o, CoreWebView2DownloadStartingEventArgs e)
			{
				e.Cancel = true;
			};
			Task<string> script = coreWebView.AddScriptToExecuteOnDocumentCreatedAsync(WithLevel("qqmedia").Replace("INIT_PARK34", spare ? "true" : "false"));
			if (await Task.WhenAny(script, gone.Task) != script)
			{
				return null;
			}
			await script;
			if ((p != player && p != spare23) || base.IsDisposed)
			{
				return null;
			}
			return p;
		}
		catch
		{
			return null;
		}
	}

	private async Task<WebView2> ReadyPlayer23()
	{
		if (preparing23 == null)
		{
			preparing23 = InitPlayer23();
		}
		Task<WebView2> task = preparing23;
		WebView2 webView = await task;
		if (task != preparing23)
		{
			return null;
		}
		if (webView == null || webView.IsDisposed)
		{
			preparing23 = null;
			WebView2 webView2 = player;
			player = null;
			if (webView2 != null)
			{
				try
				{
					webView2.Dispose();
				}
				catch
				{
				}
			}
			return null;
		}
		return webView;
	}

	private async void WarmPlayer23()
	{
		try
		{
			await ReadyPlayer23();
		}
		catch
		{
		}
	}

	private void CancelWarm23()
	{
		warmRun23++;
		warmed23 = "";
		primed34 = false;
		WebView2 webView = spare23;
		spare23 = null;
		if (webView != null)
		{
			try
			{
				webView.Dispose();
			}
			catch
			{
			}
		}
	}

	private async Task Next34(string cmd)
	{
		string[] array = cmd.Split(':');
		if (array.Length == 3 && int.TryParse(array[1], out var result) && result == key && matched && !shutting33 && !leaving)
		{
			if (array[2] == "" || array[2] == mid)
			{
				CancelWarm23();
			}
			else
			{
				await Preview23(array[2]);
			}
		}
	}

	private async Task Preview23(string id)
	{
		if (!Regex.IsMatch(id, "^[A-Za-z0-9]{5,32}$") || warmed23 == id || (!matched && mid != ""))
		{
			return;
		}
		int ticket = songSerial;
		CancelWarm23();
		int epoch = warmRun23;
		try
		{
			bool spare = matched;
			WebView2 webView = (spare ? (await InitPlayer23(spare: true)) : (await ReadyPlayer23()));
			WebView2 webView2 = webView;
			WebView2 p = webView2;
			if (ticket != songSerial || epoch != warmRun23 || access != "ready")
			{
				return;
			}
			if (p == null || p.IsDisposed)
			{
				CancelWarm23();
				return;
			}
			p.CoreWebView2.IsMuted = true;
			p.CoreWebView2.Navigate("https://y.qq.com/n/ryqq_v2/songDetail/" + id);
			warmed23 = id;
			Lyrics.PrimeQQ(id);
			if (!spare)
			{
				return;
			}
			if (playBridge == null)
			{
				playBridge = Read("qqplay");
			}
			Stopwatch clock = Stopwatch.StartNew();
			while (clock.ElapsedMilliseconds < 15500)
			{
				await Task.Delay((clock.ElapsedMilliseconds < 2500) ? 120 : 280);
				if (epoch != warmRun23 || ticket != songSerial || p != spare23 || p.IsDisposed || shutting33 || !matched)
				{
					return;
				}
				string text;
				try
				{
					text = await RunPage34(p, "start:" + id);
				}
				catch
				{
					continue;
				}
				if (epoch != warmRun23 || ticket != songSerial || p != spare23 || p.IsDisposed || shutting33 || !matched)
				{
					return;
				}
				if (text == "true")
				{
					primed34 = true;
					return;
				}
				if (text == "\"login\"")
				{
					break;
				}
			}
			if (epoch == warmRun23)
			{
				CancelWarm23();
			}
		}
		catch
		{
			if (epoch == warmRun23)
			{
				CancelWarm23();
			}
		}
	}

	private void Idle23()
	{
		webSelected = false;
		matched = false;
		if (player != null && !player.IsDisposed && player.CoreWebView2 != null)
		{
			player.CoreWebView2.IsMuted = true;
		}
	}

	private void Stage23(string phase)
	{
		Post(js.Serialize(new
		{
			stage23 = key,
			phase23 = phase
		}));
		dirty = true;
	}

	private async Task QPlay(string cmd)
	{
		string[] array = cmd.Split(':');
		if (array.Length != 5 || !int.TryParse(array[1], out var result) || !int.TryParse(array[2], out var result2) || !Regex.IsMatch(array[4], "^[A-Za-z0-9]{5,32}$"))
		{
			return;
		}
		bool same = mid == array[4] && player != null && !player.IsDisposed && hadAudio;
		int ticket = ++songSerial;
		key = result;
		mid = array[4];
		Lyrics.StartQQ(key, mid);
		fast34 = false;
		stalledTicks = 0;
		hadAudio = false;
		try
		{
			Idle23();
			SetVolume(result2);
			if (playBridge == null)
			{
				playBridge = Read("qqplay");
			}
			bool prepared = warmed23 == mid;
			bool warm = prepared && spare23 != null && !spare23.IsDisposed;
			bool primed = warm && primed34;
			if (warm)
			{
				WebView2 webView = player;
				player = spare23;
				spare23 = null;
				preparing23 = Task.FromResult(player);
				if (webView != null)
				{
					try
					{
						webView.Dispose();
					}
					catch
					{
					}
				}
			}
			CancelWarm23();
			WebView2 p = await ReadyPlayer23();
			if (ticket != songSerial || base.IsDisposed)
			{
				return;
			}
			if (p == null)
			{
				QError("QQ 音乐播放组件未就绪，请重新点歌");
				return;
			}
			CoreWebView2 c = p.CoreWebView2;
			if (same && !prepared)
			{
				bool replay = false;
				try
				{
					bool flag = await PlayerRun("replay34:" + mid + ":" + QQLevel + ":" + key) == "true";
					replay = flag;
				}
				catch
				{
				}
				if (ticket != songSerial || base.IsDisposed)
				{
					return;
				}
				if (replay)
				{
					fast34 = true;
					webSelected = true;
					matched = true;
					ApplyMute();
					await QPulse();
					return;
				}
			}
			if (!prepared && p.Source != null && p.Source.Host == "y.qq.com")
			{
				try
				{
					await PlayerRun("leave23");
				}
				catch
				{
				}
			}
			if (ticket != songSerial)
			{
				return;
			}
			for (int pass = 0; pass < 2; pass++)
			{
				if (!primed || pass > 0)
				{
					Stage23((pass == 0) ? "正在读取歌曲详情…" : "正在重新加载歌曲详情…");
				}
				if (pass > 0 || !prepared)
				{
					c.Navigate("https://y.qq.com/n/ryqq_v2/songDetail/" + mid);
				}
				Stopwatch until = Stopwatch.StartNew();
				bool replay = false;
				bool arrived = false;
				long deadline = ((pass != 0) ? 7400 : (primed ? 1600 : 8000));
				bool first = true;
				while (until.ElapsedMilliseconds < deadline)
				{
					if (!first || !prepared || pass > 0)
					{
						await Task.Delay((until.ElapsedMilliseconds < 2200) ? 75 : 160);
					}
					first = false;
					if (ticket != songSerial)
					{
						return;
					}
					string text;
					try
					{
						text = await PlayerRun("start:" + mid);
					}
					catch
					{
						continue;
					}
					if (ticket != songSerial)
					{
						return;
					}
					if (text == "\"login\"")
					{
						QError("QQ 音乐需要重新确认登录");
						return;
					}
					if (text != "true")
					{
						long elapsedMilliseconds = until.ElapsedMilliseconds;
						if (!replay && (text == "\"detailVip\"" || text == "\"detailPaid\""))
						{
							Post(js.Serialize(new
							{
								rights24 = new Dictionary<string, string> { 
								{
									mid,
									(text == "\"detailVip\"") ? "vip" : "paid"
								} }
							}));
							text = "\"detail\"";
						}
						if (!replay && text == "\"detail\"")
						{
							Stage23("详情已加载，正在连接播放页…");
							replay = true;
							deadline = Math.Min(11000L, Math.Max(deadline, elapsedMilliseconds + 4400));
						}
						if (primed && pass == 0 && text == "\"other\"")
						{
							break;
						}
						if (!arrived && (text == "\"player\"" || text == "\"other\""))
						{
							Stage23("正在核对播放页歌曲…");
							arrived = true;
							deadline = Math.Min(12500L, Math.Max(deadline, elapsedMilliseconds + 4300));
						}
						continue;
					}
					bool ready = false;
					try
					{
						bool flag2 = await PlayerRun("go34:" + mid + ":" + QQLevel + ":" + key) == "true";
						ready = flag2;
					}
					catch
					{
					}
					if (ticket != songSerial || base.IsDisposed)
					{
						return;
					}
					if (!ready)
					{
						if (!primed || pass != 0)
						{
							continue;
						}
						break;
					}
					fast34 = warm && pass == 0;
					Stage23("已匹配，等待 QQ 音乐出声…");
					webSelected = true;
					matched = true;
					ApplyMute();
					await QPulse();
					return;
				}
				if (ticket != songSerial)
				{
					return;
				}
				if (pass == 0)
				{
					Post(js.Serialize(new
					{
						notice = "正在重连 QQ 音乐…"
					}));
				}
			}
			if (ticket == songSerial)
			{
				QError("未能载入所选歌曲，请重试或在平台页确认");
			}
		}
		catch
		{
			if (ticket == songSerial)
			{
				QError("QQ 音乐播放组件未能加载");
			}
		}
	}

	private void QError(string reason)
	{
		StopQQ();
		Lyrics.Message("lystop:" + key);
		Post(js.Serialize(new
		{
			fail20 = key,
			notice = reason
		}));
	}

	private async Task Retry34()
	{
		string cmd = "bind:" + key + ":" + level + ":order:" + mid;
		StopQQ();
		await QPlay(cmd);
	}

	private async Task QPulse()
	{
		int ticket = songSerial;
		string text = await PlayerRun("pulse:" + key + ":" + mid);
		if (ticket != songSerial)
		{
			return;
		}
		if (text == null || !text.StartsWith("{"))
		{
			if (++stalledTicks >= 20 && fast34)
			{
				await Retry34();
			}
			else if (stalledTicks > 40)
			{
				QError("QQ 音乐播放页未就绪，请重新点歌");
			}
			return;
		}
		State data = js.Deserialize<State>(text);
		if (data.finished)
		{
			Idle23();
			songSerial++;
			Lyrics.Message("lystop:" + key);
			Post(text);
		}
		else if (data.mismatch)
		{
			if (fast34 && !hadAudio)
			{
				await Retry34();
				return;
			}
			if (!hadAudio)
			{
				QError("歌曲尚未就绪，请重新选歌");
				return;
			}
			Idle23();
			songSerial++;
			Lyrics.Message("lystop:" + key);
			Post(js.Serialize(new
			{
				seq = key,
				pulse = true,
				finished = true
			}));
		}
		else if (fast34 && data.live && data.stalled && data.playing && data.at < 0.05)
		{
			if (++stalledTicks >= 23)
			{
				await Retry34();
			}
		}
		else if (!data.live)
		{
			stalledTicks++;
			if ((stalledTicks == (fast34 ? 2 : 4) || (fast34 && stalledTicks == 11)) && !data.needsLogin)
			{
				await PlayerRun("resume34");
			}
			if (ticket == songSerial && fast34 && stalledTicks >= 22 && !data.needsLogin)
			{
				await Retry34();
			}
			else if (ticket == songSerial && (data.needsLogin || stalledTicks > 43))
			{
				QError(data.needsLogin ? "QQ 音乐需要重新确认登录" : "QQ 音乐未开始播放，请检查当前账号权限");
			}
		}
		else
		{
			stalledTicks = 0;
			hadAudio = true;
			fast34 = false;
			Lyrics.External(key, data.row, data.words, data.upcoming, (long)(1000.0 * data.at), data.playing && !data.stalled, data.precise);
			Post(text);
		}
	}

	private async Task QPage(string cmd, int serial)
	{
		View(open: false);
		string route = ((cmd == "login") ? "mine" : cmd);
		if (route == "mine")
		{
			await Library22(serial);
			return;
		}
		bool flag = route.StartsWith("list:") || route == "charts";
		if (flag)
		{
			flag = await Full(route, serial);
		}
		if (flag)
		{
			return;
		}
		if (route == "daily" || route.StartsWith("list:") || route.StartsWith("search:"))
		{
			if (route == "daily" || (route.StartsWith("list:") && File.Exists(KeyFile)) || (accountLoad != null && accountLoad.IsCompleted))
			{
				await EnsureAccount();
			}
			bool flag2 = serial != request;
			if (!flag2)
			{
				flag2 = await Personal(route, serial);
			}
			if (flag2 || serial != request)
			{
				return;
			}
		}
		if (route == "daily")
		{
			if (owner21 == "")
			{
				PageError(route, "个人主页尚未连接。请刷新我的歌单，再打开日推。");
			}
			else if (apiKey != "")
			{
				PageError(route, "账号校验未完成，请重新连接个人主页。");
				ReleaseAccount();
			}
			else
			{
				PageError(route, "QQ 音乐已登录。个人日推还需腾讯单独授权，普通歌单可直接打开。");
			}
			return;
		}
		bool search = route.StartsWith("search:");
		bool typed = false;
		string part = ((route == "mine") ? "profile" : ((route == "charts") ? "toplist/4" : (route.StartsWith("list:") ? ("playlist/" + route.Substring(5)) : "")));
		if (search || web.Source == null || web.Source.AbsolutePath != "/n/ryqq_v2/" + part || web.Source.Host != "y.qq.com" || route == "mine")
		{
			navigated = false;
			web.CoreWebView2.Navigate("https://y.qq.com/n/ryqq_v2/" + part);
		}
		for (int n = 0; n < 55; n++)
		{
			await Task.Delay((n < 18) ? 150 : 310);
			if (serial != request || !online)
			{
				return;
			}
			if (n == 35 && !navigated)
			{
				web.CoreWebView2.Navigate("https://y.qq.com/n/ryqq_v2/" + part);
			}
			if (!navigated || web.Source == null || web.Source.AbsolutePath.TrimEnd('/') != ("/n/ryqq_v2/" + part).TrimEnd('/'))
			{
				continue;
			}
			if (search && !typed)
			{
				bool flag3 = await Run("type:" + route.Substring(7)) == "true";
				typed = flag3;
				continue;
			}
			string result = await Run("page:" + route);
			if (serial != request)
			{
				return;
			}
			if (result == null || !result.StartsWith("{"))
			{
				continue;
			}
			if (!search)
			{
				Post(result);
				await Task.Delay(320);
				if (serial != request)
				{
					return;
				}
				string text = await Run("page:" + route);
				if (text == null || text == result || !text.StartsWith("{"))
				{
					return;
				}
				result = text;
			}
			if (serial == request)
			{
				Post(result);
			}
			return;
		}
		if (serial == request)
		{
			Post(js.Serialize(new
			{
				page = new
				{
					route = route,
					rows = new object[0],
					cards = new object[0],
					error = ((route == "daily") ? "QQ 音乐已登录。个人日推还需腾讯单独授权，普通歌单可直接打开。" : (search ? "QQ 音乐暂无匹配建议" : "暂无可读取的内容，可在平台页面确认"))
				}
			}));
		}
	}

	private async Task<bool> QQCommand(string cmd, int serial)
	{
		if (cmd.StartsWith("qnext34:"))
		{
			await Next34(cmd);
			return true;
		}
		if (cmd.StartsWith("qwarm23:"))
		{
			await Preview23(cmd.Substring(8));
			return true;
		}
		if (cmd.StartsWith("qroute23:"))
		{
			playingRoute23 = cmd.Substring(9);
			return true;
		}
		switch (cmd)
		{
		case "back":
			View(open: false);
			if (web.Source != null && web.Source.AbsolutePath.Contains("qqmusic_skills"))
			{
				navigated = false;
				web.CoreWebView2.Navigate("https://y.qq.com/n/ryqq_v2/profile");
			}
			return true;
		case "getKey22":
			View(open: true);
			web.CoreWebView2.Navigate("https://y.qq.com/n/ryqq_v2/qqmusic_skills");
			return true;
		case "link21":
			if (privateDisplay)
			{
				return true;
			}
			privateDisplay = true;
			Clear22();
			try
			{
				await Link();
			}
			finally
			{
				privateDisplay = false;
			}
			return true;
		case "qqPage":
			View(open: true);
			return true;
		case "logout":
		case "switch":
			if (leaving)
			{
				return true;
			}
			leaving = true;
			ForgetKey();
			ReleaseAccount();
			StopQQ();
			Lyrics.Message("lystop:" + key);
			request++;
			try
			{
				web.CoreWebView2.Stop();
				await web.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllSite);
				if (base.IsDisposed)
				{
					return true;
				}
				Post("{\"resetAccount\":true}");
				View(open: false);
				if (cmd == "switch")
				{
					BeginCheck();
				}
				else
				{
					Gate("out");
				}
			}
			finally
			{
				leaving = false;
			}
			return true;
		default:
			if (cmd.StartsWith("bind:"))
			{
				await QPlay(cmd);
				return true;
			}
			if (cmd == "pauseweb")
			{
				StopQQ();
				return true;
			}
			if (cmd.StartsWith("vol:"))
			{
				if (int.TryParse(cmd.Substring(4), out var result))
				{
					SetVolume(result);
					if (matched)
					{
						await PlayerRun("vol:" + QQLevel);
					}
				}
				return true;
			}
			if (cmd == "play")
			{
				if (matched)
				{
					await PlayerRun(cmd);
				}
				return true;
			}
			if (cmd.StartsWith("seek:"))
			{
				string[] array = cmd.Split(':');
				if (!matched || array.Length != 3 || !int.TryParse(array[2], out var result2) || result2 != key || !int.TryParse(array[1], out var result3) || result3 < 0 || result3 > 1000)
				{
					return true;
				}
				Lyrics.Seek21();
				await PlayerRun(cmd);
				return true;
			}
			if (cmd.StartsWith("mode:"))
			{
				if (matched)
				{
					CancelWarm23();
				}
				return true;
			}
			switch (cmd)
			{
			default:
				if (!cmd.StartsWith("search:") && !Regex.IsMatch(cmd, "^list:\\d+$"))
				{
					return !cmd.StartsWith("alpha:") && !cmd.StartsWith("lystyle:") && !cmd.StartsWith("lystop:");
				}
				break;
			case "home":
			case "daily":
			case "mine":
			case "charts":
			case "login":
				break;
			}
			await QPage(cmd, serial);
			return true;
		}
	}

	private void ReleaseAccount()
	{
		playingRoute23 = "";
		scan23++;
		library23 = null;
		loading23 = false;
		acEpoch++;
		accountLoad = null;
		apiKey = (owner21 = (portrait21 = ""));
		WebView2 webView = accountPage;
		accountPage = null;
		if (webView != null)
		{
			try
			{
				webView.Dispose();
			}
			catch
			{
			}
		}
	}

	private async Task<bool> SetupAccount(int epoch)
	{
		_ = 4;
		try
		{
			if (!online || !qq || base.IsDisposed)
			{
				return false;
			}
			WebView2 p = (accountPage = new WebView2
			{
				Visible = false,
				Width = 1160,
				Height = 680
			});
			base.Controls.Add(p);
			_ = p.Handle;
			await p.EnsureCoreWebView2Async(web.CoreWebView2.Environment);
			if (epoch != acEpoch || base.IsDisposed)
			{
				return false;
			}
			CoreWebView2 c = p.CoreWebView2;
			c.IsMuted = true;
			c.Settings.IsWebMessageEnabled = false;
			c.Settings.AreDevToolsEnabled = false;
			c.Settings.IsPasswordAutosaveEnabled = false;
			c.Settings.IsGeneralAutofillEnabled = false;
			c.NewWindowRequested += delegate(object o, CoreWebView2NewWindowRequestedEventArgs e)
			{
				e.Handled = true;
			};
			c.NavigationStarting += delegate(object o, CoreWebView2NavigationStartingEventArgs e)
			{
				if (!Official(e.Uri))
				{
					e.Cancel = true;
				}
			};
			c.DownloadStarting += delegate(object o, CoreWebView2DownloadStartingEventArgs e)
			{
				e.Cancel = true;
			};
			c.PermissionRequested += delegate(object o, CoreWebView2PermissionRequestedEventArgs e)
			{
				e.State = CoreWebView2PermissionState.Deny;
			};
			c.Navigate("https://y.qq.com/n/ryqq_v2/profile");
			for (int i = 0; i < 54; i++)
			{
				await Task.Delay(255);
				if (epoch != acEpoch || !online || base.IsDisposed)
				{
					return false;
				}
				if (i == 30)
				{
					c.Navigate("https://y.qq.com/n/ryqq_v2/profile");
				}
				string text = await AccountRun("identity");
				if (text == null || !(text != "null") || !(text != "\"\""))
				{
					continue;
				}
				await Identify();
				if (epoch == acEpoch && !(owner21 == ""))
				{
					string text2 = await AccountRun("sync");
					if (epoch == acEpoch && text2 != null && text2.StartsWith("{"))
					{
						Post(text2);
					}
					ScanLibrary23();
					RefreshMember24(epoch);
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private async void RefreshMember24(int epoch)
	{
		_ = 1;
		try
		{
			int pass = 0;
			while (epoch == acEpoch && online)
			{
				await Task.Delay(pass switch
				{
					1 => 4500, 
					0 => 1400, 
					_ => 120000, 
				});
				if (epoch == acEpoch && online && !(access != "ready"))
				{
					string text = await AccountRun("sync");
					if (epoch == acEpoch && text != null && text.StartsWith("{") && !text.Contains("guest17"))
					{
						Post(text);
					}
					pass++;
					continue;
				}
				break;
			}
		}
		catch
		{
		}
	}

	private async Task<bool> EnsureAccount()
	{
		if (accountLoad == null)
		{
			accountLoad = SetupAccount(acEpoch);
		}
		Task<bool> task = accountLoad;
		bool num = await task;
		if (!num && accountLoad == task)
		{
			ReleaseAccount();
		}
		return num && task == accountLoad;
	}

	private async Task<string> AccountRun(string cmd)
	{
		WebView2 webView = accountPage;
		if (webView == null || webView.IsDisposed || webView.Source == null || webView.Source.Host != "y.qq.com")
		{
			return "null";
		}
		try
		{
			return await webView.ExecuteScriptAsync("(window.__hmProfile22||(window.__hmProfile22=" + bridge + "))(" + js.Serialize(cmd) + ")");
		}
		catch
		{
			return "null";
		}
	}

	private void PageError(string route, string message)
	{
		Post(js.Serialize(new
		{
			page = new
			{
				route = route,
				rows = new object[0],
				cards = new object[0],
				error = message
			}
		}));
	}

	private async void ScanLibrary23()
	{
		if (loading23 || accountPage == null)
		{
			return;
		}
		loading23 = true;
		int run = ++scan23;
		try
		{
			await AccountRun("reloadMine");
			for (int i = 0; i < 74; i++)
			{
				if (run != scan23)
				{
					break;
				}
				string text = await AccountRun("page:mine");
				if (run != scan23 || !online)
				{
					break;
				}
				if (text != null && text.StartsWith("{"))
				{
					library23 = text;
					if (!text.Contains("\"partial23\":true"))
					{
						break;
					}
				}
				await Task.Delay((i < 12) ? 105 : 210);
			}
		}
		catch
		{
		}
		finally
		{
			if (run == scan23)
			{
				loading23 = false;
			}
		}
	}

	private async Task Library22(int serial)
	{
		if (!(await EnsureAccount()) || serial != request)
		{
			if (serial == request)
			{
				PageError("mine", "个人主页连接超时，请点刷新重试。");
			}
			return;
		}
		if (!loading23)
		{
			ScanLibrary23();
		}
		string sent = null;
		while (true)
		{
			if (serial != request || !online)
			{
				return;
			}
			if (library23 != null && sent != library23)
			{
				sent = library23;
				Post(sent);
			}
			if (!loading23)
			{
				break;
			}
			await Task.Delay(90);
		}
		if (serial == request && sent == null)
		{
			ReleaseAccount();
			PageError("mine", "QQ 音乐未返回歌单，请点刷新重新连接。");
		}
	}

	private byte[] Entropy()
	{
		return Encoding.UTF8.GetBytes("HuntMusic/QQ/" + owner21);
	}

	private async Task Identify()
	{
		string text = await AccountRun("identity");
		if (text == "null" || text == "\"\"")
		{
			return;
		}
		string text2 = js.Deserialize<string>(text);
		if (string.IsNullOrEmpty(text2) || text2.EndsWith("|"))
		{
			return;
		}
		owner21 = text2;
		portrait21 = text2.Substring(text2.LastIndexOf('|') + 1);
		apiKey = "";
		try
		{
			if (File.Exists(KeyFile))
			{
				apiKey = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(KeyFile), Entropy(), DataProtectionScope.CurrentUser));
			}
		}
		catch
		{
		}
	}

	private void ForgetKey()
	{
		apiKey = "";
		request++;
		try
		{
			if (File.Exists(KeyFile))
			{
				File.Delete(KeyFile);
			}
		}
		catch
		{
		}
	}

	private async Task<bool> CurrentAccount()
	{
		bool flag = !online || access != "ready" || leaving || !qq;
		if (!flag)
		{
			flag = !(await EnsureAccount());
		}
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await AccountRun("state") != "true";
		}
		if (flag2)
		{
			return false;
		}
		if (owner21 == "")
		{
			await Identify();
		}
		if (owner21 == "")
		{
			return false;
		}
		string text = await AccountRun("portrait");
		return !string.IsNullOrEmpty(text) && js.Deserialize<string>(text) == portrait21;
	}

	private async Task<QReply> QRequest(string endpoint, object args, string token)
	{
		HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://a.y.qq.com" + endpoint);
		req.AllowAutoRedirect = false;
		req.Method = "POST";
		req.ContentType = "application/json";
		req.Headers[HttpRequestHeader.Authorization] = "Bearer " + token;
		req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
		byte[] bytes = Encoding.UTF8.GetBytes(js.Serialize(new
		{
			@params = args,
			comm = new
			{
				skill_version = "0.0.4"
			}
		}));
		req.ContentLength = bytes.Length;
		using CancellationTokenSource timer = new CancellationTokenSource(9500);
		using (timer.Token.Register(req.Abort))
		{
			using (Stream stream = await req.GetRequestStreamAsync())
			{
				await stream.WriteAsync(bytes, 0, bytes.Length);
			}
			using WebResponse r = await req.GetResponseAsync();
			using StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8);
			JavaScriptSerializer javaScriptSerializer = js;
			JavaScriptSerializer javaScriptSerializer2 = javaScriptSerializer;
			return javaScriptSerializer2.Deserialize<QReply>(await sr.ReadToEndAsync());
		}
	}

	private static void AddRows(List<object[]> rows, QItem[] data)
	{
		if (data == null)
		{
			return;
		}
		foreach (QItem qItem in data)
		{
			if (qItem != null && !string.IsNullOrWhiteSpace(qItem.songName) && Regex.IsMatch(qItem.songMid ?? "", "^[A-Za-z0-9]{5,32}$"))
			{
				rows.Add(new object[6]
				{
					qItem.songMid,
					qItem.songName,
					qItem.singerName ?? "",
					"",
					false,
					""
				});
			}
		}
	}

	private async Task<bool> Personal(string route, int serial)
	{
		if (apiKey == "" || (!(route == "daily") && !route.StartsWith("list:") && !route.StartsWith("search:")))
		{
			return false;
		}
		if (!(await CurrentAccount()) || serial != request)
		{
			return false;
		}
		string token = apiKey;
		string title = "";
		int epoch = acEpoch;
		Func<bool> active = () => online && epoch == acEpoch && apiKey == token && (serial == request || (route.StartsWith("list:") && playingRoute23 == route));
		List<object[]> rows = new List<object[]>();
		bool partialList = false;
		try
		{
			if (route == "daily")
			{
				List<object[]> rows2 = rows;
				AddRows(rows2, (await QRequest("/discover/daily-mix", new { }, token)).songlist);
			}
			else if (route.StartsWith("search:"))
			{
				List<object[]> rows2 = rows;
				AddRows(rows2, (await QRequest("/discover/search", new
				{
					keyword = route.Substring(7),
					type = "0",
					page = 0
				}, token)).songs);
			}
			else
			{
				if (!long.TryParse(route.Substring(5), out var id))
				{
					return false;
				}
				int page = 0;
				while (true)
				{
					if (page > 0)
					{
						await Task.Delay(1050);
					}
					if (!active())
					{
						return true;
					}
					QReply qReply = await QRequest("/playlists/detail", new
					{
						dissId = id,
						page = page
					}, token);
					if (qReply == null || (qReply.dissId != 0L && qReply.dissId != id))
					{
						throw new Exception();
					}
					title = qReply.dissName ?? title;
					int count = rows.Count;
					AddRows(rows, qReply.trackList);
					if (rows.Count == count)
					{
						partialList = true;
						break;
					}
					if (!qReply.hasMore || (qReply.totalNum > 0 && rows.Count >= qReply.totalNum))
					{
						partialList = qReply.totalNum > rows.Count;
						break;
					}
					if (page >= 99)
					{
						partialList = true;
						break;
					}
					if (active())
					{
						Post(js.Serialize(new
						{
							page = new
							{
								route = route,
								rows = rows,
								cards = new string[0],
								title = title,
								total = qReply.totalNum,
								partial23 = true
							}
						}));
					}
					page++;
				}
			}
		}
		catch
		{
			partialList = true;
		}
		if (!active())
		{
			return true;
		}
		if (rows.Count == 0 && route != "daily")
		{
			return false;
		}
		if (!(await CurrentAccount()) || !active())
		{
			if (serial == request)
			{
				PageError(route, "账号状态已变化，请重新打开我的歌单。");
			}
			return true;
		}
		Post(js.Serialize(new
		{
			page = new
			{
				route = route,
				rows = rows,
				cards = new string[0],
				title = title,
				limited = partialList,
				error = ((rows.Count == 0) ? "个人日推暂时不可用，请检查网络或重新授权。" : "")
			}
		}));
		return true;
	}

	private async Task Link()
	{
		if (!(await CurrentAccount()))
		{
			ReleaseAccount();
			if (!(await CurrentAccount()))
			{
				PageError("daily", "账号资料未就绪，请点刷新后重试。");
				Post("{\"notice\":\"请重试连接个人主页\"}");
				return;
			}
		}
		using Form f = new Form
		{
			Text = "QQ 音乐 · 个人推荐授权",
			ClientSize = new Size(480, 198),
			StartPosition = FormStartPosition.CenterParent,
			ShowInTaskbar = false,
			MaximizeBox = false,
			MinimizeBox = false,
			FormBorderStyle = FormBorderStyle.FixedDialog,
			BackColor = Color.FromArgb(37, 32, 50),
			ForeColor = Color.White,
			Font = new Font("Microsoft YaHei UI", 10f)
		};
		Label label = new Label
		{
			Text = "请只填写当前 QQ 音乐账号的官方 API Key。用于个人日推、歌单和搜索。仅发往 a.y.qq.com，使用 Windows 用户加密保存。",
			Left = 18,
			Top = 15,
			Width = 450,
			Height = 60
		};
		TextBox textBox = new TextBox
		{
			Left = 18,
			Top = 80,
			Width = 440,
			UseSystemPasswordChar = true
		};
		Button button = new Button
		{
			Left = 18,
			Width = 126,
			Top = 137,
			Height = 36,
			Text = "前往官方获取",
			DialogResult = DialogResult.Retry
		};
		Button button2 = new Button
		{
			Left = 154,
			Width = 110,
			Top = 137,
			Height = 36,
			Text = "解除授权",
			Enabled = (apiKey != ""),
			DialogResult = DialogResult.No
		};
		Button button3 = new Button
		{
			Left = 338,
			Width = 120,
			Top = 137,
			Height = 36,
			Text = "验证并保存",
			DialogResult = DialogResult.OK
		};
		Button[] array = new Button[3] { button, button2, button3 };
		foreach (Button obj in array)
		{
			obj.FlatStyle = FlatStyle.Flat;
			obj.ForeColor = Color.Bisque;
		}
		f.Controls.AddRange(new Control[5] { label, textBox, button, button2, button3 });
		switch (f.ShowDialog(this))
		{
		case DialogResult.Retry:
			web.CoreWebView2.Navigate("https://y.qq.com/n/ryqq_v2/qqmusic_skills");
			View(open: true);
			break;
		case DialogResult.No:
			ForgetKey();
			Post("{\"unlinked\":true,\"notice\":\"已解除授权\"}");
			break;
		case DialogResult.OK:
		{
			string t = textBox.Text.Trim();
			textBox.Clear();
			if (!Regex.IsMatch(t, "^qmk-[A-Za-z0-9_.-]{5,500}$"))
			{
				Post("{\"notice\":\"请核对 API Key 格式\"}");
				break;
			}
			int serial = ++request;
			try
			{
				QReply data = await QRequest("/discover/daily-mix", new { }, t);
				bool flag = serial != request;
				if (!flag)
				{
					flag = !(await CurrentAccount());
				}
				if (flag || serial != request)
				{
					break;
				}
				if (data.songlist == null || data.songlist.Length == 0)
				{
					throw new Exception();
				}
				File.WriteAllBytes(KeyFile, ProtectedData.Protect(Encoding.UTF8.GetBytes(t), Entropy(), DataProtectionScope.CurrentUser));
				apiKey = t;
				List<object[]> list = new List<object[]>();
				AddRows(list, data.songlist);
				Post(js.Serialize(new
				{
					linked21 = list,
					notice = "日推授权成功"
				}));
				break;
			}
			catch
			{
				Post("{\"notice\":\"日推验证失败，请检查授权和网络\"}");
				break;
			}
		}
		}
	}

	private static string Read(string id)
	{
		using StreamReader streamReader = new StreamReader(typeof(MusicSite).Assembly.GetManifestResourceStream(id));
		return streamReader.ReadToEnd();
	}

	public MusicSite(Action dismiss)
	{
		MusicSite musicSite = this;
		try
		{
			string text = File.ReadAllText(Pick).Trim();
			qq = text == "qq";
			bili = text == "bili";
		}
		catch
		{
		}
		level = (savedVolume = LoadVolume());
		Lyrics = new SongLyrics(Post, Path.Combine(Path.GetDirectoryName(Pref), "lyricMode.txt"));
		try
		{
			if (int.TryParse(File.ReadAllText(Pref), out var result) && result >= 45 && result <= 100)
			{
				alpha = result;
			}
		}
		catch
		{
		}
		base.Opacity = (double)alpha / 100.0;
		Text = "弦月听风";
		base.FormBorderStyle = FormBorderStyle.None;
		base.StartPosition = FormStartPosition.Manual;
		base.ShowInTaskbar = false;
		BackColor = Color.FromArgb(27, 24, 40);
		ForeColor = Color.White;
		info = new Label
		{
			Dock = DockStyle.Fill,
			TextAlign = ContentAlignment.MiddleCenter,
			Text = "正在加载音乐播放器…"
		};
		base.Controls.Add(info);
		base.Shown += delegate
		{
			musicSite.BeginInvoke((Action)delegate
			{
				if (!musicSite.IsDisposed)
				{
					musicSite.Init(dismiss);
				}
			});
		};
		info.Click += delegate
		{
			if (musicSite.failed && musicSite.Restart != null)
			{
				musicSite.BeginInvoke((Action)delegate
				{
					if (!musicSite.IsDisposed)
					{
						musicSite.Restart(musicSite.qq);
					}
				});
			}
			else if (!musicSite.online && !musicSite.starting)
			{
				musicSite.Init(dismiss);
			}
		};
		base.FormClosing += delegate(object o, FormClosingEventArgs e)
		{
			if (e.CloseReason == CloseReason.UserClosing)
			{
				e.Cancel = true;
				dismiss();
			}
		};
		base.Resize += delegate
		{
			Fit();
			Round28();
		};
	}

	public static void Clip28(Form target)
	{
		int num = target.Width;
		int num2 = target.Height;
		if (num < 100 || num2 < 100)
		{
			return;
		}
		int num3 = (int)Math.Round(0.051 * (double)num2);
		using GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddArc(0, 0, num3, num3, 180f, 90f);
		graphicsPath.AddArc(num - num3, 0, num3, num3, 270f, 90f);
		graphicsPath.AddArc(num - num3, num2 - num3, num3, num3, 0f, 90f);
		graphicsPath.AddArc(0, num2 - num3, num3, num3, 90f, 90f);
		graphicsPath.CloseFigure();
		target.Region = new Region(graphicsPath);
	}

	private void Round28()
	{
		Clip28(this);
	}

	private void Fit()
	{
		if (!failed && ui != null && !ui.IsDisposed && ui.CoreWebView2 != null)
		{
			ui.ZoomFactor = Math.Max(0.38, Math.Min(1.64, (double)base.Height / 762.0 / DeviceScale()));
			if (web != null && web.CoreWebView2 != null)
			{
				int num = (int)Math.Round(60.0 * ui.ZoomFactor * DeviceScale());
				web.SetBounds(0, num, base.Width, base.Height - num);
				web.ZoomFactor = Math.Max(0.4, Math.Min(1.0, (double)base.Width / 1110.0 / DeviceScale()));
			}
		}
	}

	private double DeviceScale()
	{
		using Graphics graphics = CreateGraphics();
		return (double)graphics.DpiX / 96.0;
	}

	public void MediaKey(string value)
	{
		LevelBar.Key(value);
		if (online && access == "ready" && !shutting33 && !reopening && !leaving)
		{
			Post(js.Serialize(new
			{
				mediaKey = value
			}));
		}
	}

	private void Post(string json)
	{
		try
		{
			if (!base.IsDisposed && ui != null && !ui.IsDisposed && ui.CoreWebView2 != null)
			{
				ui.CoreWebView2.PostWebMessageAsJson(json);
			}
		}
		catch (InvalidOperationException)
		{
		}
		catch (COMException)
		{
		}
	}

	internal void Tell(string json)
	{
		if (!shutting33 && html27)
		{
			Post(json);
		}
	}

	internal async Task<WebView2> CoopPage(string script)
	{
		if (qq || bili || shutting33 || base.IsDisposed || web == null || web.CoreWebView2 == null)
		{
			return null;
		}
		WebView2 p = new WebView2
		{
			Visible = false,
			Width = 1160,
			Height = 680
		};
		base.Controls.Add(p);
		_ = p.Handle;
		await p.EnsureCoreWebView2Async(web.CoreWebView2.Environment);
		if (shutting33 || base.IsDisposed)
		{
			return null;
		}
		CoreWebView2 coreWebView = p.CoreWebView2;
		coreWebView.IsMuted = true;
		coreWebView.Settings.IsWebMessageEnabled = false;
		coreWebView.Settings.AreDevToolsEnabled = false;
		coreWebView.Settings.IsPasswordAutosaveEnabled = false;
		coreWebView.Settings.IsGeneralAutofillEnabled = false;
		coreWebView.NewWindowRequested += delegate(object o, CoreWebView2NewWindowRequestedEventArgs e)
		{
			e.Handled = true;
		};
		coreWebView.NavigationStarting += delegate(object o, CoreWebView2NavigationStartingEventArgs e)
		{
			if (!Official(e.Uri))
			{
				e.Cancel = true;
			}
		};
		coreWebView.DownloadStarting += delegate(object o, CoreWebView2DownloadStartingEventArgs e)
		{
			e.Cancel = true;
		};
		coreWebView.PermissionRequested += delegate(object o, CoreWebView2PermissionRequestedEventArgs e)
		{
			e.State = CoreWebView2PermissionState.Deny;
		};
		await coreWebView.AddScriptToExecuteOnDocumentCreatedAsync(script);
		return p;
	}

	internal void CoopMute()
	{
		ApplyMute();
	}

	private async void BrowserStopped26()
	{
		if (base.IsDisposed || reopening || leaving)
		{
			return;
		}
		bool flag = !retried26 && base.Visible && (access == "checking" || (access == "ready" && !webSelected && songSerial == 0 && !signing && !privateDisplay)) && startup26.ElapsedMilliseconds < 12000 && Restart != null;
		songSerial++;
		request++;
		pump.Stop();
		End22();
		Lyrics.Finish();
		webSelected = false;
		try
		{
			ResetViews();
		}
		catch
		{
		}
		info.BringToFront();
		if (flag)
		{
			retried26 = true;
			info.Text = "弦月听风正在重新连接…";
			await Task.Delay(850);
			if (base.IsDisposed || leaving || reopening)
			{
				return;
			}
			if (base.Visible)
			{
				Restart(qq);
				return;
			}
		}
		info.Text = "网页播放组件已退出。点击这里重新连接，或按 Home 收起。";
		info.Cursor = Cursors.Hand;
		Reached27();
	}

	private void MonitorBrowser(CoreWebView2 core)
	{
		core.ProcessFailed += delegate(object o, CoreWebView2ProcessFailedEventArgs e)
		{
			if (base.IsDisposed || failed || reopening || !online || (e.ProcessFailedKind != CoreWebView2ProcessFailedKind.BrowserProcessExited && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessExited))
			{
				return;
			}
			failed = true;
			try
			{
				BeginInvoke(new Action(BrowserStopped26));
			}
			catch (InvalidOperationException)
			{
			}
		};
	}

	private void View(bool open)
	{
		if (open && !Covering27)
		{
			Clear22();
		}
		base.Opacity = (Covering27 ? 0.004 : (open ? Math.Max(0.001, fraction26) : PanelOpacity23()));
		web.Visible = open;
		if (open)
		{
			web.BringToFront();
			web.Focus();
		}
		else
		{
			ui.Focus();
		}
		Post(open ? "{\"panel\":true}" : "{\"panel\":false}");
	}

	private async Task<string> Run(string cmd)
	{
		if (base.IsDisposed || web == null)
		{
			return "null";
		}
		if (qq && (web.Source == null || web.Source.Host != "y.qq.com"))
		{
			return "null";
		}
		string arg = js.Serialize(cmd);
		string text = await web.ExecuteScriptAsync("typeof window.__huntRun8==='function'?window.__huntRun8(" + arg + "):'init8'");
		if (text == "\"init8\"")
		{
			return await web.ExecuteScriptAsync("window.__huntRun8=" + bridge + ";window.__huntRun8(" + arg + ")");
		}
		return text;
	}

	internal static Uri ValidateSource37(string id, string json)
	{
		if (string.IsNullOrEmpty(json) || json.Length > 16384)
		{
			return null;
		}
		Source37 source = new JavaScriptSerializer().Deserialize<Source37>(json);
		if (source == null || source.id.ToString(CultureInfo.InvariantCulture) != id || source.code != 200 || source.freeTrialInfo != null || source.br != 320000 || source.time <= 0)
		{
			return null;
		}
		if (!Uri.TryCreate(source.url, UriKind.Absolute, out var result) || (result.Scheme != "http" && result.Scheme != "https") || !result.IsDefaultPort || !string.IsNullOrEmpty(result.UserInfo) || !result.Host.EndsWith(".music.126.net", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		return new UriBuilder(result)
		{
			Scheme = "https",
			Port = -1
		}.Uri;
	}

	private async Task<Uri> TryHigh37(string id)
	{
		if (qq || bili || web == null || web.IsDisposed || !online || access != "ready" || !Regex.IsMatch(id, "^[0-9]{1,15}$"))
		{
			return null;
		}
		string tag = "__hm37_" + Guid.NewGuid().ToString("N");
		WebView2 tab = web;
		try
		{
			string script = "(()=>{\n          if(location.origin!=='https://music.163.com')return false;\n          const k='" + tag + "', abort=new AbortController();\n          const timer=setTimeout(()=>{abort.abort();delete window[k]},3500);\n          window[k]='pending';\n          fetch('/api/song/enhance/player/url/v1?ids=%5B" + id + "%5D&level=exhigh&encodeType=mp3',\n            {credentials:'same-origin',mode:'same-origin',redirect:'error',cache:'no-store',signal:abort.signal})\n           .then(r=>r.ok?r.json():null).then(r=>{\n             if(k in window)window[k]=r?.data?.[0]||null;\n           }).catch(()=>{if(k in window)window[k]=null});\n          return true\n        })()";
			if (await tab.ExecuteScriptAsync(script) != "true")
			{
				return null;
			}
			Stopwatch watch = Stopwatch.StartNew();
			string probe = "(()=>{const k='" + tag + "',v=window[k];if(v!=='pending')delete window[k];return v})()";
			while (watch.ElapsedMilliseconds < 1800 && !tab.IsDisposed && tab == web && !shutting33 && access == "ready")
			{
				await Task.Delay((watch.ElapsedMilliseconds < 300) ? 45 : 105);
				string text = await tab.ExecuteScriptAsync(probe);
				if (text != "\"pending\"")
				{
					return ValidateSource37(id, text);
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private async void AudioRequest(object sender, CoreWebView2WebResourceRequestedEventArgs e)
	{
		Uri uri = new Uri(e.Request.Uri);
		if (uri.Host != "audio.huntmusic.invalid")
		{
			return;
		}
		CoreWebView2Deferral hold = e.GetDeferral();
		CoreWebView2Environment env = ui.CoreWebView2.Environment;
		bool none = false;
		try
		{
			_ = 2;
			try
			{
				string id = uri.AbsolutePath.Trim('/');
				if (Bili.IsSong(id))
				{
					try
					{
						CoreWebView2Environment coreWebView2Environment = env;
						e.Response = coreWebView2Environment.CreateWebResourceResponse(null, 302, "Found", "Access-Control-Allow-Origin: *\r\nCache-Control: no-store\r\nLocation: " + await Bili.Audio(this, id));
						return;
					}
					catch (Bili.Miss miss)
					{
						none = miss.Final;
						throw;
					}
				}
				if (!Regex.IsMatch(id, "^\\d{1,15}$"))
				{
					throw new Exception();
				}
				Uri uri2 = ((uri.Query == "?standard") ? null : (await TryHigh37(id)));
				Uri uri3 = uri2;
				if (uri3 != null)
				{
					Post(js.Serialize(new
					{
						high37 = id
					}));
					e.Response = env.CreateWebResourceResponse(null, 302, "Found", "Access-Control-Allow-Origin: *\r\nCache-Control: no-store\r\nLocation: " + uri3.AbsoluteUri);
					return;
				}
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://music.163.com/song/media/outer/url?id=" + id + ".mp3");
				httpWebRequest.UserAgent = "HuntMusic/0.10";
				httpWebRequest.AllowAutoRedirect = false;
				using CancellationTokenSource ct = new CancellationTokenSource(5500);
				using (ct.Token.Register(httpWebRequest.Abort))
				{
					using WebResponse webResponse = await httpWebRequest.GetResponseAsync();
					if (!Uri.TryCreate(webResponse.Headers["Location"], UriKind.Absolute, out var result) || !result.Host.EndsWith(".music.126.net") || !result.IsDefaultPort || result.UserInfo.Length != 0)
					{
						none = true;
						throw new Exception();
					}
					Post(js.Serialize(new
					{
						standard37 = id
					}));
					UriBuilder uriBuilder = new UriBuilder(result)
					{
						Scheme = "https",
						Port = -1
					};
					e.Response = env.CreateWebResourceResponse(null, 302, "Found", "Access-Control-Allow-Origin: *\r\nCache-Control: no-store\r\nLocation: " + uriBuilder.Uri.AbsoluteUri);
				}
			}
			catch
			{
				Coop.AudioFailed(this, uri.AbsolutePath.Trim('/'), none);
				e.Response = env.CreateWebResourceResponse(null, 404, "Unavailable", "Cache-Control: no-store");
			}
		}
		finally
		{
			hold.Complete();
		}
	}

	private int LoadVolume()
	{
		try
		{
			if (int.TryParse(File.ReadAllText(volumeFile), out var result) && result >= 0 && result <= 100)
			{
				return result;
			}
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
		return 70;
	}

	private string WithLevel(string resource)
	{
		return Read(resource).Replace("INIT_VOLUME", level.ToString(CultureInfo.InvariantCulture));
	}

	private void SetVolume(int value)
	{
		level = Math.Max(0, Math.Min(100, value));
		LevelBar.Show(base.Visible, level);
		if (relay)
		{
			RelayGain();
		}
		ApplyMute();
		if (savedVolume == level)
		{
			return;
		}
		string text = volumeFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			File.WriteAllText(text, level.ToString(CultureInfo.InvariantCulture));
			if (File.Exists(volumeFile))
			{
				File.Replace(text, volumeFile, null);
			}
			else
			{
				File.Move(text, volumeFile);
			}
			savedVolume = level;
		}
		catch (Exception)
		{
			try
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
			catch
			{
			}
			Post("{\"notice\":\"本次音量已调整，未能保存\"}");
		}
	}

	private void ApplyMute()
	{
		if (!shutting33)
		{
			if (ui != null && ui.CoreWebView2 != null)
			{
				ui.CoreWebView2.IsMuted = level == 0 || (webSelected && !Coop.Echo);
			}
			if (web != null && web.CoreWebView2 != null)
			{
				web.CoreWebView2.IsMuted = qq || level == 0 || !webSelected;
			}
			if (qq && player != null && player.CoreWebView2 != null)
			{
				player.CoreWebView2.IsMuted = level == 0 || !webSelected || !matched;
			}
		}
	}

	private async Task BeginOfficial(string cmd)
	{
		string[] f = cmd.Split(':');
		if (f.Length != 5 || !int.TryParse(f[1], out var result) || !int.TryParse(f[2], out var result2) || !Regex.IsMatch(f[4], "^[0-9]{1,15}$"))
		{
			return;
		}
		int ticket = ++songSerial;
		webSelected = true;
		SetVolume(result2);
		if (await Run("prepare:" + result + ":" + WebLevel + ":" + ((f[3] == "one") ? "one" : "order")) != "true")
		{
			Post("{\"notice\":\"账号播放器暂未就绪\"}");
		}
		else
		{
			if (ticket != songSerial)
			{
				return;
			}
			string song = "song:" + f[4];
			string result3 = await Run(song);
			if (result3 == "\"wait\"")
			{
				for (int j = 0; j < 32; j++)
				{
					await Task.Delay(240);
					bool flag = ticket != songSerial;
					if (!flag)
					{
						flag = await Run("check" + song) == "true";
					}
					if (flag)
					{
						return;
					}
				}
			}
			if (ticket == songSerial && result3 != "true")
			{
				Post("{\"notice\":\"账号音源暂时不可用\"}");
			}
		}
	}

	private async Task AccountAction(bool change)
	{
		if (leaving || !online)
		{
			return;
		}
		leaving = true;
		songSerial++;
		signing = false;
		pending = "";
		request++;
		try
		{
			string state = await Run("state");
			if (state == "true")
			{
				Post("{\"notice\":\"正在退出当前账号…\"}");
				if (await Run("logout") != "true")
				{
					Post("{\"notice\":\"暂时无法退出，请重试\"}");
					return;
				}
				state = "null";
				for (int j = 0; j < 32; j++)
				{
					await Task.Delay(400);
					try
					{
						state = await Run("state");
					}
					catch
					{
						continue;
					}
					if (state == "false")
					{
						await Task.Delay(350);
						try
						{
							state = await Run("state");
						}
						catch
						{
							state = "null";
						}
						if (state == "false")
						{
							break;
						}
					}
					if (j == 5)
					{
						View(open: true);
					}
				}
			}
			if (state != "false")
			{
				Post("{\"notice\":\"未确认退出，请检查账号状态\"}");
				return;
			}
			View(open: false);
			Post("{\"resetAccount\":true,\"notice\":\"已退出登录\"}");
			if (change)
			{
				signing = true;
				Gate("login");
				View(open: true);
				await Run("login");
			}
			else
			{
				Gate("out");
			}
		}
		catch
		{
			Post("{\"notice\":\"退出未确认，请重试\"}");
		}
		finally
		{
			leaving = false;
		}
	}

	private async Task<bool> SearchOnline(string cmd, int serial)
	{
		try
		{
			HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://music.163.com/api/search/suggest/web?s=" + Uri.EscapeDataString(cmd.Substring(7)));
			req.UserAgent = "HuntMusic/0.8";
			req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
			req.AllowAutoRedirect = false;
			Task<WebResponse> task = req.GetResponseAsync();
			if (await Task.WhenAny(task, Task.Delay(5500)) != task)
			{
				req.Abort();
				return false;
			}
			using WebResponse resp = await task;
			using StreamReader sr = new StreamReader(resp.GetResponseStream());
			string data = await sr.ReadToEndAsync();
			string text = await Task.Run(delegate
			{
				JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer
				{
					MaxJsonLength = 4194304
				};
				Results results = javaScriptSerializer.Deserialize<Results>(data);
				List<object[]> list = new List<object[]>();
				Song[] songs = results.result.songs;
				foreach (Song song in songs)
				{
					if (song.id > 0 && song.name != null)
					{
						string[] value = Array.ConvertAll(song.artists, (Artist x) => x.name);
						int num = song.duration / 1000;
						list.Add(new object[7]
						{
							song.id.ToString(),
							song.name,
							string.Join(" / ", value),
							num / 60 + ":" + (num % 60).ToString("00"),
							false,
							(song.album == null) ? "" : song.album.picUrl,
							Cost24(song.fee)
						});
					}
				}
				return (list.Count == 0) ? null : javaScriptSerializer.Serialize(new
				{
					page = new
					{
						route = cmd,
						rows = list,
						cards = new string[0]
					}
				});
			});
			if (text == null)
			{
				return false;
			}
			if (serial == request)
			{
				Post(text);
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private async void Command(string cmd, Action dismiss)
	{
		int songTicket = ((cmd == "pauseweb" || cmd.StartsWith("song:")) ? (++songSerial) : songSerial);
		int num;
		switch (cmd)
		{
		default:
			if (!cmd.StartsWith("search:") && !cmd.StartsWith("list:") && !(cmd == "back"))
			{
				num = request;
				break;
			}
			goto case "home";
		case "home":
		case "login":
		case "mine":
		case "daily":
		case "charts":
			num = ++request;
			break;
		}
		int serial = num;
		try
		{
			if (base.IsDisposed || reopening)
			{
				return;
			}
			switch (cmd)
			{
			case "platform:qq":
			case "platform:netease":
			case "platform:bili":
				if (!online || leaving || cmd == "platform:" + Platform || Restart == null)
				{
					return;
				}
				goal = cmd.Substring(9);
				reopening = true;
				BeginInvoke((Action)delegate
				{
					if (!shutting33 && Restart != null)
					{
						Restart(goal == "qq");
					}
				});
				return;
			}
			if (cmd.StartsWith("coop:", StringComparison.Ordinal))
			{
				Coop.Message(this, cmd);
				return;
			}
			if (cmd.StartsWith("live:", StringComparison.Ordinal))
			{
				Live.Message(this, cmd);
				return;
			}
			if (cmd.StartsWith("bars36:", StringComparison.Ordinal))
			{
				Bars36(cmd);
				return;
			}
			switch (cmd)
			{
			case "move23":
				Move23();
				return;
			case "paint22":
				dirty = true;
				return;
			case "hide":
				dismiss();
				return;
			}
			if (access != "ready")
			{
				if (cmd == "qqLogin" && qq && access == "login")
				{
					waiting = 0;
					if (await Run("login") == "true")
					{
						waiting = 85;
					}
					return;
				}
				if (cmd == "connect17" && online && (access == "out" || access == "retry"))
				{
					BeginCheck();
				}
				if (cmd == "back" && access == "login")
				{
					signing = false;
					View(open: false);
					Gate("out");
				}
				return;
			}
			if (cmd.StartsWith("fees24:"))
			{
				await Badges24(cmd.Substring(7));
				return;
			}
			if (cmd.StartsWith("align24:"))
			{
				AdjustTime24(cmd.Substring(8));
				return;
			}
			bool flag;
			if (!qq && (cmd.StartsWith("likes38:") || cmd.StartsWith("like38:")))
			{
				flag = online && web?.Source?.Host == "music.163.com" && web.Source.Scheme == "https" && Regex.IsMatch(cmd, "^(likes38:[0-9]{1,16}|like38:[0-9]{1,16}:[0-9]{1,15}:(add|del))$");
				if (flag)
				{
					flag = await Run(cmd) != "true";
				}
				if (flag)
				{
					Post("{\"heartUnavailable38\":true}");
				}
				return;
			}
			switch (cmd)
			{
			case "relay22":
				await Switch23(!relay, save: true);
				return;
			case "smooth37:1":
			case "smooth37:0":
				Lyrics.SetSmooth(cmd == "smooth37:1");
				dirty = true;
				return;
			}
			if (cmd.StartsWith("font30:"))
			{
				Lyrics.fonts.Menu(cmd);
				return;
			}
			bool flag2 = qq;
			if (flag2)
			{
				flag2 = await QQCommand(cmd, serial);
			}
			if (flag2)
			{
				return;
			}
			flag = bili;
			if (flag)
			{
				flag = await BiliCommand(cmd, serial);
			}
			if (flag)
			{
				return;
			}
			if (cmd.StartsWith("ly", StringComparison.Ordinal))
			{
				Lyrics.Message(cmd);
				return;
			}
			if (cmd.StartsWith("vol:"))
			{
				if (int.TryParse(cmd.Substring(4), out var result))
				{
					SetVolume(result);
					if (online)
					{
						await Run("vol:" + WebLevel);
					}
				}
				return;
			}
			if (cmd.StartsWith("bind:") && online)
			{
				await BeginOfficial(cmd);
				return;
			}
			switch (cmd)
			{
			case "pauseweb":
			case "logout":
			case "switch":
				webSelected = false;
				ApplyMute();
				if (cmd == "pauseweb")
				{
					if (online)
					{
						await Run(cmd);
					}
					return;
				}
				break;
			}
			if (cmd == "switch" || cmd == "logout")
			{
				await AccountAction(cmd == "switch");
				return;
			}
			if (cmd.StartsWith("alpha:"))
			{
				if (!int.TryParse(cmd.Substring(6), out var result2) || result2 < 45 || result2 > 100)
				{
					return;
				}
				alpha = result2;
				dirty = true;
				if (!backed)
				{
					base.Opacity = PanelOpacity23();
				}
				try
				{
					File.WriteAllText(Pref, result2.ToString());
					return;
				}
				catch
				{
					return;
				}
			}
			if (!online)
			{
				return;
			}
			switch (cmd)
			{
			case "mine":
			case "daily":
			case "login":
			{
				for (int j = 0; j < ((cmd == "login") ? 6 : 24); j++)
				{
					string text = await Run("state");
					if (text == "true" || text == "false")
					{
						break;
					}
					Post("{\"note\":\"正在确认登录状态…\"}");
					await Task.Delay(400);
					if (serial != request)
					{
						return;
					}
				}
				if (serial != request)
				{
					return;
				}
				break;
			}
			}
			switch (cmd)
			{
			case "back":
				signing = false;
				pending = "";
				View(open: false);
				return;
			case "login":
			case "mine":
			case "daily":
			{
				string text2 = await Run("state");
				if (serial != request)
				{
					return;
				}
				if (text2 == "false")
				{
					pending = ((cmd == "login") ? "mine" : cmd);
					signing = true;
					View(open: true);
					await Run("login");
					return;
				}
				if (text2 != "true")
				{
					if (cmd == "login")
					{
						signing = true;
						pending = "mine";
						View(open: true);
						await Run("login");
					}
					else
					{
						Post("{\"notice\":\"暂时无法连接，请稍后重试\"}");
					}
					return;
				}
				if (cmd == "login")
				{
					cmd = "mine";
				}
				break;
			}
			}
			View(open: false);
			if (serial != request)
			{
				return;
			}
			string text3 = await Run(cmd);
			flag = cmd.StartsWith("search:") && text3 != "true";
			if (flag)
			{
				flag = await SearchOnline(cmd, serial);
			}
			if (flag)
			{
				return;
			}
			if (text3 == "false" || text3 == "null")
			{
				Post("{\"notice\":\"操作暂不可用，请刷新或换一首\"}");
				return;
			}
			if (cmd.StartsWith("song:") && text3 == "\"wait\"")
			{
				for (int j = 0; j < 24; j++)
				{
					await Task.Delay(400);
					if (songTicket != songSerial)
					{
						return;
					}
					if (await Run("check" + cmd) == "true")
					{
						Post("{\"webStarted\":true}");
						return;
					}
				}
				Post("{\"notice\":\"暂时无法播放此歌曲\"}");
			}
			Sync();
		}
		catch
		{
			Post("{\"notice\":\"连接中断，请重试\"}");
		}
	}

	private void SendGate()
	{
		Post("{\"access17\":\"" + access + "\"}");
	}

	private void Gate(string mode)
	{
		if (access == "ready" && mode != "ready")
		{
			Lyrics.Message("lystop:" + Lyrics.generation);
		}
		access = mode;
		waiting = 0;
		guest = 0;
		SendGate();
	}

	private void BeginCheck()
	{
		signing = false;
		pending = "";
		View(open: false);
		Gate("checking");
		navigated = false;
		web.CoreWebView2.Navigate(qq ? "https://y.qq.com/n/ryqq_v2/profile" : Home);
	}

	private async void WarmAccount22()
	{
		try
		{
			await EnsureAccount();
		}
		catch
		{
		}
	}

	private async Task GateTick()
	{
		if (access == "retry" || access == "out")
		{
			return;
		}
		string before = access;
		if (access == "checking" && ++waiting > (qq ? 155 : 32))
		{
			Gate("retry");
		}
		else
		{
			if (!navigated && access == "checking" && waiting < 2)
			{
				return;
			}
			string text = await Run("state");
			if (before != access || leaving)
			{
				return;
			}
			if (qq && access == "checking" && text == "null" && (waiting == 36 || waiting == 92))
			{
				navigated = false;
				web.CoreWebView2.Navigate("https://y.qq.com/n/ryqq_v2/profile");
			}
			else if (text == "true")
			{
				if (qq)
				{
					ReleaseAccount();
					if (before != access || leaving || base.IsDisposed)
					{
						return;
					}
				}
				signing = false;
				View(open: false);
				Gate("ready");
				if (qq)
				{
					WarmAccount22();
					WarmPlayer23();
				}
				AutoRelay23();
				string text2 = pending;
				pending = "";
				if (text2 != "")
				{
					Command(text2, delegate
					{
					});
				}
			}
			else if (access == "login" && !login27)
			{
				bool flag = ++waiting % 5 == 0;
				if (flag)
				{
					flag = await Run("login") == "true";
				}
				if (flag)
				{
					login27 = true;
				}
				if (waiting >= 24)
				{
					login27 = true;
				}
			}
			else
			{
				if (access != "checking")
				{
					return;
				}
				if (text != "false")
				{
					guest = 0;
				}
				else
				{
					if (++guest < (qq ? 5 : 2))
					{
						return;
					}
					signing = true;
					Gate("login");
					View(open: true);
					try
					{
						login27 = await Run("login") == "true";
						if (qq && login27)
						{
							waiting = 85;
						}
					}
					catch
					{
						View(open: false);
						signing = false;
						Gate("retry");
					}
				}
			}
		}
	}

	private async void Sync()
	{
		if (leaving || !online || busy || (!base.Visible && !webSelected && !biliMore))
		{
			return;
		}
		busy = true;
		try
		{
			if (access != "ready")
			{
				await GateTick();
				return;
			}
			if (signing)
			{
				if (await Run("state") == "true")
				{
					signing = false;
					View(open: false);
					string text = pending;
					pending = "";
					if (text != "")
					{
						Command(text, delegate
						{
						});
					}
				}
				return;
			}
			Meter23();
			if (qq && webSelected)
			{
				await QPulse();
			}
			if (web.Visible || (qq && !base.Visible) || (qq && ++memberPulse24 % 3 != 0))
			{
				return;
			}
			string text2 = await Run((base.Visible || bili || biliMore) ? "sync" : "pulse");
			biliMore = text2?.Contains("\"more\":true") ?? false;
			if (leaving || access != "ready" || text2 == null || !text2.StartsWith("{"))
			{
				return;
			}
			if (text2.StartsWith("{\"guest17\":true,"))
			{
				if (++guest >= (qq ? 12 : 4))
				{
					if (qq)
					{
						StopQQ();
						ReleaseAccount();
					}
					songSerial++;
					request++;
					webSelected = false;
					ApplyMute();
					Post("{\"resetAccount\":true}");
					Gate("checking");
				}
			}
			else
			{
				guest = 0;
				if (!qq || owner21 == "")
				{
					Post(text2);
				}
			}
		}
		catch
		{
		}
		finally
		{
			busy = false;
		}
	}

	private static void ConfigureWeb(string root)
	{
		lock (loaderLock)
		{
			if (!configured)
			{
				try
				{
					CoreWebView2Environment.SetLoaderDllFolderPath(Path.Combine(root, "runtimes\\win-x64\\native"));
				}
				catch (InvalidOperationException)
				{
				}
				configured = true;
			}
		}
	}

	private void ResetViews()
	{
		online = false;
		access = "checking";
		navigated = false;
		pump.Stop();
		busy = false;
		signing = false;
		if (qq)
		{
			try
			{
				StopQQ();
			}
			catch
			{
			}
		}
		WebView2 webView = ui;
		WebView2 webView2 = web;
		ui = null;
		web = null;
		if (webView2 != null)
		{
			try
			{
				webView2.Dispose();
			}
			catch
			{
			}
		}
		if (webView != null)
		{
			try
			{
				webView.Dispose();
			}
			catch
			{
			}
		}
		info.BringToFront();
	}

	private async void Init(Action dismiss)
	{
		if (shutting33 || starting || online || base.IsDisposed)
		{
			return;
		}
		starting = true;
		info.Cursor = Cursors.Default;
		string pick = Path.Combine(Paths16.Base, qq ? "profile-qq.txt" : (bili ? "profile-bili.txt" : "profile.txt"));
		string first = "WebView";
		bool established = File.Exists(pick);
		try
		{
			if (File.ReadAllText(pick).Trim() == "WebView-2")
			{
				first = "WebView-2";
			}
		}
		catch
		{
		}
		try
		{
			string prior = "";
			for (int attempt = 0; attempt < 2; attempt++)
			{
				if (attempt > 0)
				{
					await Task.Delay(550);
					if (base.IsDisposed)
					{
						break;
					}
				}
				string selected = ((attempt == 0 || established) ? first : ((first == "WebView") ? "WebView-2" : "WebView"));
				try
				{
					info.Text = "正在加载音乐播放器…";
					html27 = false;
					login27 = false;
					step = "准备数据目录";
					string text = Path.Combine(Paths16.Base, qq ? ("QQ-" + selected) : (bili ? ("BILI-" + selected) : selected));
					Directory.CreateDirectory(text);
					await Prepare(dismiss, text);
					if (!shutting33 && !base.IsDisposed)
					{
						try
						{
							File.WriteAllText(pick, selected);
						}
						catch
						{
						}
					}
				}
				catch (Exception ex)
				{
					if (!base.IsDisposed)
					{
						Exception baseException = ex.GetBaseException();
						string text2 = step + "  0x" + baseException.HResult.ToString("X8");
						ResetViews();
						bool flag = baseException is WebView2RuntimeNotFoundException || baseException is DllNotFoundException || baseException is BadImageFormatException || baseException is FileNotFoundException;
						if (!flag && attempt == 0 && (step == "创建 WebView2 环境" || step == "加载播放器" || step == "加载登录页" || step == "准备数据目录"))
						{
							prior = text2 + "\n";
							continue;
						}
						string text3 = (flag ? "请检查 WebView2 运行时和 MOD 文件是否完整。" : "请检查当前用户的数据目录权限，或修复 WebView2 运行时。");
						info.Text = "弦月听风 v1.1  ·  启动失败\n\n" + prior + text2 + "\n" + text3 + "\n\n点击此处重试，或按 Home 收起。";
						info.Cursor = Cursors.Hand;
						Reached27();
					}
				}
				break;
			}
		}
		finally
		{
			starting = false;
		}
	}

	private async Task Prepare(Action dismiss, string profile)
	{
		step = "准备 WebView2 加载器";
		bridge = Read(qq ? "qq20" : (bili ? "bili" : "bridge"));
		ConfigureWeb(Path.GetDirectoryName(typeof(MusicSite).Assembly.Location));
		step = "创建 WebView2 环境";
		CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, profile, new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
		if (shutting33 || base.IsDisposed)
		{
			return;
		}
		step = "加载播放器";
		ui = new WebView2
		{
			Dock = DockStyle.Fill
		};
		base.Controls.Add(ui);
		ui.BringToFront();
		await ui.EnsureCoreWebView2Async(env);
		if (shutting33 || base.IsDisposed)
		{
			return;
		}
		Coop.Attach(this);
		Bili.Site = this;
		CoreWebView2 coreWebView = ui.CoreWebView2;
		BiliMedia(coreWebView);
		MonitorBrowser(coreWebView);
		coreWebView.Settings.AreDevToolsEnabled = false;
		coreWebView.Settings.AreDefaultContextMenusEnabled = false;
		coreWebView.AddWebResourceRequestedFilter("https://audio.huntmusic.invalid/*", CoreWebView2WebResourceContext.All);
		coreWebView.WebResourceRequested += AudioRequest;
		coreWebView.NavigationStarting += delegate(object o, CoreWebView2NavigationStartingEventArgs e)
		{
			if (e.Uri != "about:blank" && !e.Uri.StartsWith("data:text/html"))
			{
				e.Cancel = true;
			}
		};
		coreWebView.NewWindowRequested += delegate(object o, CoreWebView2NewWindowRequestedEventArgs e)
		{
			e.Handled = true;
		};
		coreWebView.WebMessageReceived += delegate(object o, CoreWebView2WebMessageReceivedEventArgs e)
		{
			try
			{
				Command(e.TryGetWebMessageAsString(), dismiss);
			}
			catch
			{
			}
		};
		coreWebView.NavigationCompleted += delegate(object o, CoreWebView2NavigationCompletedEventArgs e)
		{
			html27 = e.IsSuccess;
			Lyrics.RefreshStatus();
			SendGate();
			Lyrics.fonts.Menu("list");
		};
		ui.NavigateToString(Interface().Replace("INIT_ALPHA", alpha.ToString()).Replace("LYRICMODE11", Lyrics.style.ToString()));
		step = "加载登录页";
		web = new WebView2
		{
			Visible = false
		};
		base.Controls.Add(web);
		_ = web.Handle;
		await web.EnsureCoreWebView2Async(env);
		if (shutting33 || base.IsDisposed)
		{
			return;
		}
		step = "配置登录页";
		CoreWebView2 core = web.CoreWebView2;
		MonitorBrowser(core);
		core.DOMContentLoaded += delegate
		{
			if (web != null && core == web.CoreWebView2)
			{
				navigated = true;
			}
		};
		core.NavigationCompleted += delegate(object o, CoreWebView2NavigationCompletedEventArgs e)
		{
			if (web != null && core == web.CoreWebView2)
			{
				navigated = e.IsSuccess;
			}
		};
		core.Settings.AreDevToolsEnabled = false;
		core.Settings.AreDefaultContextMenusEnabled = false;
		core.Settings.IsWebMessageEnabled = false;
		core.Settings.IsPasswordAutosaveEnabled = false;
		core.Settings.IsGeneralAutofillEnabled = false;
		core.NewWindowRequested += delegate(object o, CoreWebView2NewWindowRequestedEventArgs e)
		{
			e.Handled = true;
			if ((signing || (qq && web.Visible)) && Official(e.Uri))
			{
				core.Navigate(e.Uri);
			}
		};
		core.NavigationStarting += delegate(object o, CoreWebView2NavigationStartingEventArgs e)
		{
			if (!Official(e.Uri))
			{
				e.Cancel = true;
			}
		};
		core.PermissionRequested += delegate(object o, CoreWebView2PermissionRequestedEventArgs e)
		{
			e.State = CoreWebView2PermissionState.Deny;
		};
		core.DownloadStarting += delegate(object o, CoreWebView2DownloadStartingEventArgs e)
		{
			e.Cancel = true;
		};
		if (!qq && !bili)
		{
			await core.AddScriptToExecuteOnDocumentCreatedAsync(WithLevel("media10"));
		}
		if (!shutting33 && !base.IsDisposed)
		{
			Fit();
			ApplyMute();
			navigated = false;
			Gate("checking");
			core.Navigate(qq ? "https://y.qq.com/n/ryqq_v2/profile" : Home);
			online = true;
			pump.Interval = (qq ? 110 : 190);
			pump.Tick += delegate
			{
				Sync();
			};
			pump.Start();
		}
	}

	private bool Official(string url)
	{
		if (bili)
		{
			return Bili.Official(url);
		}
		Uri result;
		if (qq)
		{
			if (Uri.TryCreate(url, UriKind.Absolute, out result) && result.Scheme == "https" && result.IsDefaultPort)
			{
				if (!(result.Host == "y.qq.com") && !(result.Host == "graph.qq.com") && !(result.Host == "open.weixin.qq.com") && !(result.Host == "ssl.ptlogin2.qq.com"))
				{
					return result.Host == "xui.ptlogin2.qq.com";
				}
				return true;
			}
			return false;
		}
		if (Uri.TryCreate(url, UriKind.Absolute, out result) && result.Scheme == "https")
		{
			if (!(result.Host == "music.163.com") && !result.Host.EndsWith(".music.163.com") && !(result.Host == "reg.163.com"))
			{
				return result.Host == "dl.reg.163.com";
			}
			return true;
		}
		return false;
	}

	private static void Silence33(WebView2 view)
	{
		try
		{
			if (view != null && !view.IsDisposed && view.CoreWebView2 != null)
			{
				view.CoreWebView2.IsMuted = true;
			}
		}
		catch
		{
		}
	}

	public void StopSite()
	{
		if (shutting33)
		{
			return;
		}
		shutting33 = true;
		Coop.Detach(this);
		Live.Detach(this);
		leaving = (reopening = true);
		Restart = null;
		online = false;
		request++;
		songSerial++;
		AudioOff22();
		Silence33(ui);
		Silence33(web);
		Silence33(player);
		Silence33(spare23);
		Silence33(accountPage);
		try
		{
			pump.Stop();
		}
		catch
		{
		}
		try
		{
			Finish27();
		}
		catch
		{
		}
		try
		{
			End22();
		}
		catch
		{
		}
		try
		{
			Lyrics.Finish();
		}
		catch
		{
		}
		try
		{
			ResetViews();
		}
		catch
		{
		}
		try
		{
			audioHost34.Dispose();
		}
		catch
		{
		}
		try
		{
			pump.Dispose();
		}
		catch
		{
		}
		try
		{
			Dispose();
		}
		catch
		{
		}
	}

	public void Prepare27(bool initial)
	{
		if (moon != null || done27 || (online && access != "checking"))
		{
			return;
		}
		try
		{
			moon = new Moon27(qq, initial && !once27);
			once27 = true;
			moon.Bounds = base.Bounds;
			ready27 = 0L;
			base.Opacity = 0.004;
		}
		catch
		{
			moon = null;
		}
	}

	public void Start27()
	{
		if (moon != null)
		{
			moon.Bounds = base.Bounds;
			if (moon.first)
			{
				moon.Shape29();
			}
			else
			{
				Clip28(moon);
			}
			if (!moon.Visible)
			{
				moon.Show(this);
			}
			moon.Update();
		}
	}

	public void Finish27()
	{
		Moon27 moon = this.moon;
		if (moon != null)
		{
			this.moon = null;
			ready27 = 0L;
			if (bus != null)
			{
				bus.mem.Write(2008L, 0L);
				bus.mem.Write(16L, 0);
			}
			Clear22();
			moon.Dispose();
			if (!base.IsDisposed)
			{
				Fade26(fraction26);
			}
		}
	}

	private void Reached27()
	{
		done27 = true;
		if (ready27 == 0L)
		{
			ready27 = ScreenBus.Now;
		}
	}

	public void Frame27()
	{
		Moon27 moon = this.moon;
		if (moon == null || base.IsDisposed || !base.Visible)
		{
			return;
		}
		if (moon.IsDisposed)
		{
			Finish27();
			return;
		}
		if (moon.Bounds != base.Bounds)
		{
			moon.Bounds = base.Bounds;
			Clip28(moon);
		}
		if (moon.first && !moon.mirrored)
		{
			moon.Shape29();
		}
		if (!done27 && online && html27 && access != "checking" && (access != "login" || login27))
		{
			Reached27();
		}
		if (!done27 && moon.Age > 28.0)
		{
			if (online && html27)
			{
				if (access == "checking")
				{
					View(open: false);
					Gate("retry");
				}
			}
			else
			{
				info.Text = "网页连接超时，点击重试";
				info.Cursor = Cursors.Hand;
				info.BringToFront();
				failed = true;
			}
			Reached27();
		}
		if (done27 && moon.end == 0L && moon.Age >= (moon.first ? 2.22 : 0.68) && ScreenBus.Now - ready27 > Stopwatch.Frequency / 8)
		{
			moon.end = ScreenBus.Now;
		}
		double fade = moon.Fade;
		if (fade >= 1.0)
		{
			Finish27();
			return;
		}
		double num = fade * fade * (3.0 - 2.0 * fade);
		moon.amount = (1.0 - num) * fraction26;
		double num2 = Math.Max(0.004, ((web != null && web.Visible) ? 1.0 : ((double)alpha / 100.0)) * fraction26 * num);
		if (Math.Abs(base.Opacity - num2) > 0.002)
		{
			base.Opacity = num2;
		}
		if (bus != null && moon.mirrored && !bus.Fresh(24))
		{
			moon.mirrored = false;
		}
		double num3 = Math.Max(0.004, moon.mirrored ? 0.004 : (moon.amount * (double)alpha / 100.0));
		if (Math.Abs(moon.Opacity - num3) > 0.002)
		{
			moon.Opacity = num3;
		}
		if (!moon.mirrored && moon.Opacity > 0.006)
		{
			moon.Refresh();
		}
		if (bus != null)
		{
			bus.mem.Write(2000L, 1 + (int)Math.Round(moon.amount * 1000.0));
		}
	}

	private void Mirror27(IntPtr game)
	{
		Moon27 moon = this.moon;
		if (moon == null || !base.Visible || off)
		{
			return;
		}
		if (bus == null)
		{
			bus = new ScreenBus();
		}
		MemoryMappedViewAccessor mem = bus.mem;
		if (!bus.Fresh(0))
		{
			moon.mirrored = false;
			return;
		}
		mem.Write(8L, ScreenBus.Now);
		if (mem.ReadInt64(2008L) != moon.origin || mem.ReadInt32(16L) != snapshot)
		{
			if (!Client22(game, out var area) || area.Width < 600 || area.Height < 250)
			{
				return;
			}
			string text = Paths16.Base;
			if (Path.GetPathRoot(text).Equals(Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			Erase22();
			lastPath = Path.Combine(text, "HMPanel22-" + Guid.NewGuid().ToString("N") + ".jpg");
			using (Stream stream = moon.ImageData())
			{
				using FileStream destination = new FileStream(lastPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
				stream.CopyTo(destination);
			}
			snapshot = (snapshot + 1) & 0x3FFFFFFF;
			if (snapshot == 0)
			{
				snapshot = 1;
			}
			mem.Write(2008L, moon.origin);
			mem.Write(2016L, base.Width);
			mem.Write(2020L, base.Height);
			mem.Write(2024L, qq ? 1 : 0);
			mem.Write(2028L, moon.first ? 1 : 0);
			mem.Write(2000L, 1 + (int)Math.Round(moon.amount * 1000.0));
			bus.Show(snapshot, Short22(text) + Path.DirectorySeparatorChar + Path.GetFileName(lastPath), area.Width, area.Height, alpha);
		}
		else if (mem.ReadInt32(20L) == snapshot && bus.Fresh(24))
		{
			Erase22();
			moon.mirrored = true;
		}
		else if (mem.ReadInt32(20L) == -1)
		{
			moon.mirrored = false;
			off = true;
			Clear22();
		}
	}

	[DllImport("user32.dll", EntryPoint = "GetClientRect")]
	private static extern bool Client22(IntPtr hwnd, out Rectangle area);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern uint GetShortPathName(string path, StringBuilder result, int capacity);

	[DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
	private static extern int memcmp(byte[] a, byte[] b, UIntPtr length);

	private bool Same33(MemoryStream ms, Rectangle area)
	{
		MemoryMappedViewAccessor mem = bus.mem;
		if (backed && shown33 != null && shown33.Length == ms.Length && mem.ReadInt32(16L) == snapshot && mem.ReadInt32(20L) == snapshot && bus.Fresh(24) && mem.ReadInt32(32L) == area.Width && mem.ReadInt32(36L) == area.Height && mem.ReadInt32(40L) == alpha)
		{
			return memcmp(ms.GetBuffer(), shown33.GetBuffer(), (UIntPtr)(ulong)ms.Length) == 0;
		}
		return false;
	}

	private double PanelOpacity23()
	{
		if (!Covering27)
		{
			return Math.Max(0.001, (backed ? 0.016 : ((double)alpha / 100.0)) * fraction26);
		}
		return 0.004;
	}

	private void Clip31()
	{
		if (Covering27 || backed || fraction26 >= 0.999 || fraction26 <= 0.0 || base.Width < 140 || base.Height < 140)
		{
			if (clipped31)
			{
				Clip28(this);
				clipped31 = false;
				prevClip31 = -1;
			}
			return;
		}
		int num = Math.Max(0, (int)((double)(base.Height - 8) * 0.5 * (double)(1f - Open29.Ease((fraction26 - 0.035) / 0.91))));
		if (num != prevClip31)
		{
			int num2 = Math.Min(base.Height - num * 2 - 1, Math.Max(3, (int)((double)base.Height * 0.051)));
			using (GraphicsPath graphicsPath = new GraphicsPath())
			{
				graphicsPath.AddArc(0, num, num2, num2, 180f, 90f);
				graphicsPath.AddArc(base.Width - num2, num, num2, num2, 270f, 90f);
				graphicsPath.AddArc(base.Width - num2, base.Height - num - num2, num2, num2, 0f, 90f);
				graphicsPath.AddArc(0, base.Height - num - num2, num2, num2, 90f, 90f);
				graphicsPath.CloseFigure();
				base.Region = new Region(graphicsPath);
			}
			clipped31 = true;
			prevClip31 = num;
		}
	}

	public void Fade26(double amount)
	{
		fraction26 = Math.Max(0.0, Math.Min(1.0, amount));
		if (!base.IsDisposed)
		{
			Clip31();
			if (bus != null)
			{
				bus.mem.Write(2032L, closing31 ? 1 : 0);
			}
			if (bus != null)
			{
				bus.mem.Write(2000L, 1 + (int)Math.Round(1000.0 * fraction26));
			}
			if (!Covering27)
			{
				base.Opacity = ((web != null && web.Visible) ? Math.Max(0.001, fraction26) : PanelOpacity23());
			}
		}
	}

	private void Move23()
	{
		dirty = true;
	}

	private void Bars36(string cmd)
	{
		if (bus == null || base.IsDisposed || !base.Visible || !online || access != "ready" || privateDisplay || web == null || web.Visible || Covering27)
		{
			return;
		}
		MemoryMappedViewAccessor mem = bus.mem;
		if (cmd.Length == 7)
		{
			mem.Write(1952L, 0);
		}
		else
		{
			if (cmd.Length > 380)
			{
				return;
			}
			string[] array = cmd.Split(':');
			if (array.Length != 12)
			{
				return;
			}
			for (int i = 0; i < bars36.Length; i++)
			{
				if (!float.TryParse(array[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || float.IsNaN(result) || result < 0f || result > 16384f)
				{
					return;
				}
				bars36[i] = result;
			}
			int num = 1952;
			int num2 = (mem.ReadInt32(num) & -2) + 1;
			mem.Write(num, num2);
			Thread.MemoryBarrier();
			mem.WriteArray(num + 4, bars36, 0, bars36.Length);
			mem.Write(2040L, ScreenBus.Now);
			Thread.MemoryBarrier();
			mem.Write(num, num2 + 1);
		}
	}

	private static string Short22(string path)
	{
		StringBuilder stringBuilder = new StringBuilder(1024);
		uint shortPathName = GetShortPathName(path, stringBuilder, stringBuilder.Capacity);
		if (shortPathName == 0 || shortPathName >= stringBuilder.Capacity)
		{
			return path;
		}
		return stringBuilder.ToString();
	}

	private void Local22()
	{
		if (backed)
		{
			backed = false;
			if (!base.IsDisposed)
			{
				base.Opacity = ((web != null && web.Visible) ? Math.Max(0.001, fraction26) : PanelOpacity23());
			}
		}
	}

	private void Clear22()
	{
		try
		{
			screenEpoch++;
			capture33 = (shown33 = null);
			dirty = true;
			due = 0L;
			if (bus != null)
			{
				bus.mem.Write(1952L, 0);
				bus.mem.Write(16L, 0);
				bus.mem.Write(2008L, 0L);
				if (moon != null)
				{
					moon.mirrored = false;
				}
			}
			Local22();
			Erase22();
		}
		catch
		{
		}
	}

	private void Erase22()
	{
		if (lastPath != null)
		{
			try
			{
				File.Delete(lastPath);
				lastPath = null;
			}
			catch
			{
			}
		}
	}

	private void End22()
	{
		Clear22();
		if (bus != null)
		{
			bus.Dispose();
			bus = null;
		}
		ReleaseAccount();
		AudioOff22();
	}

	public async void Paint22(IntPtr game, bool show)
	{
		if (off || base.IsDisposed)
		{
			return;
		}
		try
		{
			if (show && Covering27)
			{
				Mirror27(game);
				return;
			}
			if (privateDisplay || !show || !base.Visible || !online || failed || web == null || web.Visible || access != "ready" || reopening || leaving)
			{
				if (saving || backed || lastPath != null || (bus != null && bus.mem.ReadInt32(16L) != 0))
				{
					Clear22();
				}
				return;
			}
			if (bus == null)
			{
				bus = new ScreenBus();
			}
			MemoryMappedViewAccessor mem = bus.mem;
			mem.Write(2032L, closing31 ? 1 : 0);
			mem.Write(2024L, qq ? 1 : 0);
			mem.Write(2000L, 1 + (int)Math.Round(fraction26 * 1000.0));
			if (!bus.Fresh(0))
			{
				Clear22();
				return;
			}
			long now = ScreenBus.Now;
			mem.Write(8L, now);
			int num = mem.ReadInt32(20L);
			if (num == -1 && lastPath != null)
			{
				Clear22();
				off = true;
				return;
			}
			if (num == snapshot && bus.Fresh(24))
			{
				Erase22();
				backed = true;
				double num2 = PanelOpacity23();
				if (Math.Abs(base.Opacity - num2) > 0.003)
				{
					base.Opacity = num2;
				}
			}
			else
			{
				if (lastPath != null)
				{
					if (now - cacheAt > Stopwatch.Frequency * 2)
					{
						Clear22();
						off = true;
					}
					return;
				}
				if (!bus.Fresh(24))
				{
					Local22();
				}
			}
			long num3 = Stopwatch.Frequency / 90;
			if (saving || now + num3 / 4 < due || (!dirty && now - cacheAt < Stopwatch.Frequency / 2) || !Client22(game, out var area) || area.Width < 600 || area.Height < 250)
			{
				return;
			}
			due = ((due > 0 && now - due < num3) ? (due + num3) : (now + num3));
			saving = true;
			dirty = false;
			int epoch = screenEpoch;
			try
			{
				MemoryStream ms = capture33 ?? (capture33 = new MemoryStream());
				ms.SetLength(0L);
				ms.Position = 0L;
				await ui.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg, ms);
				if (base.IsDisposed || epoch != screenEpoch || access != "ready" || web.Visible || !base.Visible || ms.Length < 1024)
				{
					return;
				}
				if (Same33(ms, area))
				{
					cacheAt = ScreenBus.Now;
					return;
				}
				string text = Paths16.Base;
				if (Path.GetPathRoot(text).Equals(Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase))
				{
					off = true;
					return;
				}
				string path = (lastPath = Path.Combine(text, "HMPanel22-" + Guid.NewGuid().ToString("N") + ".jpg"));
				using (FileStream stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 8192, FileOptions.SequentialScan))
				{
					File.SetAttributes(path, FileAttributes.Temporary | FileAttributes.NotContentIndexed);
					ms.WriteTo(stream);
				}
				snapshot = (snapshot + 1) & 0x3FFFFFFF;
				if (snapshot == 0)
				{
					snapshot = 1;
				}
				cacheAt = ScreenBus.Now;
				bus.Show(snapshot, Short22(text) + Path.DirectorySeparatorChar + Path.GetFileName(path), area.Width, area.Height, alpha);
				capture33 = shown33;
				shown33 = ms;
			}
			finally
			{
				saving = false;
			}
		}
		catch
		{
			Clear22();
			off = true;
		}
	}

	private void Meter23()
	{
		if (relay && base.Visible)
		{
			string text = ((level == 0) ? "已静音" : ((heard23 != 0 && (uint)(Environment.TickCount - heard23) < 1200u) ? "有信号" : "等待信号"));
			if (!(text == meter23))
			{
				meter23 = text;
				Post(js.Serialize(new
				{
					meter23 = text
				}));
				dirty = true;
			}
		}
	}

	private async void AutoRelay23()
	{
		try
		{
			if (!relay && !connecting23 && (!File.Exists(RelayFile23) || !(File.ReadAllText(RelayFile23).Trim() == "0")))
			{
				await Switch23(enabled: true, save: false);
			}
		}
		catch
		{
		}
	}

	private async Task Switch23(bool enabled, bool save)
	{
		if (connecting23)
		{
			return;
		}
		connecting23 = true;
		Post(js.Serialize(new
		{
			meter23 = "切换中…"
		}));
		try
		{
			await ChangeRoute(enabled);
			if (!base.IsDisposed && save && relay == enabled)
			{
				try
				{
					File.WriteAllText(RelayFile23, relay ? "1" : "0");
					return;
				}
				catch
				{
					return;
				}
			}
		}
		finally
		{
			connecting23 = false;
			meter23 = "";
			if (!base.IsDisposed)
			{
				Meter23();
			}
		}
	}

	private void RelayGain()
	{
		float num = (float)level / 100f;
		limiter23 = (qq ? num : (num * num));
		relayVolume = limiter23 * 16777216f;
	}

	private void AudioOff22()
	{
		relay = false;
		relayId++;
		relayVolume = 0f;
		heard23 = 0;
		meter23 = "";
		ManualResetEvent manualResetEvent = Interlocked.Exchange(ref halt33, null);
		if (manualResetEvent != null)
		{
			try
			{
				manualResetEvent.Set();
			}
			catch (ObjectDisposedException)
			{
			}
		}
	}

	private async Task ChangeRoute(bool enabled)
	{
		if (shutting33 || base.IsDisposed)
		{
			return;
		}
		AudioOff22();
		int ticket = relayId;
		int browser = (int)ui.CoreWebView2.BrowserProcessId;
		if (enabled && browser > 0 && browser != Process.GetCurrentProcess().Id)
		{
			TaskCompletionSource<bool> opened = new TaskCompletionSource<bool>();
			ManualResetEvent halt = new ManualResetEvent(initialState: false);
			halt33 = halt;
			Thread thread = new Thread((ThreadStart)delegate
			{
				try
				{
					Mix22.Sink sink = new Mix22.Sink();
					try
					{
						float gain = 0f;
						Mix22.Loop(browser, () => ticket == relayId, delegate(float[] samples, int n)
						{
							if (!opened.Task.IsCompleted)
							{
								opened.TrySetResult(result: true);
							}
							if (ticket == relayId)
							{
								float num = (relay ? relayVolume : 0f);
								float num2 = 0f;
								for (int i = 0; i < n; i++)
								{
									num2 = Math.Max(num2, Math.Abs(samples[i]));
								}
								if (num2 > 0f)
								{
									float val = ((num2 > 3.8146973E-06f) ? 0f : (limiter23 * 0.98f / num2));
									num = Math.Min(num, val);
									gain = Math.Min(gain, val);
								}
								float num3 = 0f;
								for (int j = 0; j < n; j++)
								{
									if ((j & 1) == 0)
									{
										gain = ((num == 0f) ? 0f : (gain + (num - gain) * 0.004f));
									}
									samples[j] = Math.Max(-0.99f, Math.Min(0.99f, samples[j] * gain));
									num3 = Math.Max(num3, Math.Abs(samples[j]));
								}
								if (relay && ticket == relayId && sink.Write(samples, n) && num3 > 1E-06f)
								{
									heard23 = Environment.TickCount;
								}
							}
						}, halt);
					}
					finally
					{
						if (sink != null)
						{
							((IDisposable)sink).Dispose();
						}
					}
				}
				catch
				{
					if (!opened.TrySetResult(result: false) && ticket == relayId && !base.IsDisposed)
					{
						try
						{
							BeginInvoke((Action)async delegate
							{
								try
								{
									if (ticket == relayId)
									{
										await ChangeRoute(enabled: false);
									}
								}
								catch
								{
								}
							});
							return;
						}
						catch
						{
							return;
						}
					}
				}
				finally
				{
					Interlocked.CompareExchange(ref halt33, null, halt);
					halt.Dispose();
				}
			});
			thread.IsBackground = true;
			thread.SetApartmentState(ApartmentState.MTA);
			thread.Start();
			bool flag = (byte)((await Task.WhenAny(opened.Task, Task.Delay(4800)) == opened.Task && opened.Task.Result) ? 1 : 0) != 0;
			if (base.IsDisposed || ticket != relayId)
			{
				return;
			}
			if (!flag)
			{
				AudioOff22();
				Post("{\"relay\":false,\"notice\":\"当前设备无法启用直播音频\"}");
				return;
			}
			relay = true;
		}
		try
		{
			if (!qq)
			{
				await ui.ExecuteScriptAsync("window.cast22=" + (relay ? "true" : "false") + ";adjust(engine)");
				await Run("vol:" + WebLevel);
			}
			else if (matched)
			{
				await PlayerRun("vol:" + QQLevel);
			}
			if (ticket != relayId)
			{
				return;
			}
			if (relay)
			{
				await Task.Delay(180);
			}
			if (ticket == relayId)
			{
				if (relay)
				{
					RelayGain();
				}
				Post(js.Serialize(new
				{
					relay = relay,
					notice = (relay ? "已开启游戏进程音频" : "已恢复网页音频")
				}));
			}
		}
		catch
		{
			AudioOff22();
			try
			{
				if (!qq)
				{
					await ui.ExecuteScriptAsync("window.cast22=false;adjust(engine)");
					await Run("vol:" + level);
				}
				else if (matched)
				{
					await PlayerRun("vol:" + level);
				}
			}
			catch
			{
			}
			Post("{\"relay\":false,\"notice\":\"游戏音频不可用，请检查网页直放\"}");
		}
	}

	private int LoadOffset24()
	{
		try
		{
			if (int.TryParse(File.ReadAllText(TimePref24), out var result) && Math.Abs(result) <= 2000)
			{
				return result;
			}
		}
		catch
		{
		}
		return 0;
	}

	private void AdjustTime24(string value)
	{
		if (!int.TryParse(value, out var result) || result < -2000 || result > 2000)
		{
			return;
		}
		Lyrics.advance24 = result;
		try
		{
			File.WriteAllText(TimePref24, result.ToString());
		}
		catch
		{
			Post("{\"notice\":\"本次歌词已调整，未能保存\"}");
		}
	}

	private static string Cost24(int? n)
	{
		if (n != 1)
		{
			if (n != 4)
			{
				if (n != 8)
				{
					int? num = n;
					if (num.GetValueOrDefault() != 0 || !num.HasValue)
					{
						return "";
					}
					return "open";
				}
				return "basic";
			}
			return "paid";
		}
		return "vip";
	}

	private static async Task<string> Public24(string url)
	{
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
		httpWebRequest.AllowAutoRedirect = false;
		httpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) HuntMusic/0.24";
		httpWebRequest.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
		using CancellationTokenSource timer = new CancellationTokenSource(11500);
		using (timer.Token.Register(httpWebRequest.Abort))
		{
			using WebResponse resp = await httpWebRequest.GetResponseAsync().ConfigureAwait(continueOnCapturedContext: false);
			using StreamReader r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8);
			char[] buf = new char[url.Contains("y.qq.com") ? 100000 : 600000];
			int num = await r.ReadBlockAsync(buf, 0, buf.Length).ConfigureAwait(continueOnCapturedContext: false);
			return (num == buf.Length) ? "" : new string(buf, 0, num);
		}
	}

	public static async Task<Dictionary<string, string>> FeesFor24(bool isQQ, string list)
	{
		Dictionary<string, string> result = new Dictionary<string, string>();
		if (isQQ)
		{
			if (!Regex.IsMatch(list, "^[A-Za-z0-9]{5,32}$"))
			{
				return result;
			}
			string text = await Public24("https://y.qq.com/n/ryqq_v2/songDetail/" + list).ConfigureAwait(continueOnCapturedContext: false);
			if (text.Contains(list) && text.Contains("data__name_txt"))
			{
				if (text.Contains("data__name_icon_vip"))
				{
					result[list] = "vip";
				}
				else if (text.Contains("data__name_icon_pay"))
				{
					result[list] = "paid";
				}
				else
				{
					result[list] = "open";
				}
			}
		}
		else
		{
			if (!Regex.IsMatch(list, "^\\d{1,15}(,\\d{1,15}){0,19}$"))
			{
				return result;
			}
			string input = await Public24("https://music.163.com/api/song/detail/?ids=%5B" + list + "%5D").ConfigureAwait(continueOnCapturedContext: false);
			Songs songs = new JavaScriptSerializer().Deserialize<Songs>(input);
			if (songs?.songs != null)
			{
				Song[] songs2 = songs.songs;
				foreach (Song song in songs2)
				{
					if (song != null && song.album?.picUrl != null && Uri.TryCreate(song.album.picUrl, UriKind.Absolute, out var result2) && result2.Host.EndsWith(".music.126.net", StringComparison.OrdinalIgnoreCase) && result2.IsDefaultPort && result2.UserInfo.Length == 0)
					{
						result["art/" + song.id.ToString(CultureInfo.InvariantCulture)] = new UriBuilder(result2)
						{
							Scheme = "https",
							Port = -1
						}.Uri.AbsoluteUri;
					}
				}
			}
			if (songs != null && songs.songs != null)
			{
				Song[] songs2 = songs.songs;
				foreach (Song song2 in songs2)
				{
					if (song2 != null && song2.fee.HasValue)
					{
						result[song2.id.ToString()] = Cost24(song2.fee);
					}
				}
			}
		}
		return result;
	}

	private async Task Badges24(string ids)
	{
		if (querying24)
		{
			return;
		}
		querying24 = true;
		int epoch = acEpoch;
		try
		{
			Dictionary<string, string> rights = await Task.Run(() => FeesFor24(qq, ids));
			if (!base.IsDisposed && access == "ready" && online && epoch == acEpoch)
			{
				Post(js.Serialize(new
				{
					rights24 = rights
				}));
			}
		}
		catch
		{
		}
		finally
		{
			querying24 = false;
			if (!base.IsDisposed && online)
			{
				Post("{\"done24\":true}");
			}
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
internal static class Paths16
{
	private static readonly object gate = new object();

	private static string current;

	public static string Base
	{
		get
		{
			lock (gate)
			{
				if (current == null)
				{
					current = Choose();
				}
				return current;
			}
		}
	}

	private static string Choose()
	{
		string fullPath = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(Paths16).Assembly.Location), "..\\.."));
		string pathRoot = Path.GetPathRoot(Environment.SystemDirectory);
		using (WindowsIdentity windowsIdentity = WindowsIdentity.GetCurrent())
		{
			SecurityIdentifier user = windowsIdentity.User;
			if (user != null && !string.Equals(Path.GetPathRoot(fullPath), pathRoot, StringComparison.OrdinalIgnoreCase))
			{
				try
				{
					if (new DriveInfo(Path.GetPathRoot(fullPath)).DriveType == DriveType.Fixed)
					{
						string text = Path.Combine(fullPath, "HuntMusicData");
						if (!Directory.Exists(text))
						{
							Directory.CreateDirectory(text);
						}
						if ((File.GetAttributes(text) & FileAttributes.ReparsePoint) != 0)
						{
							throw new IOException();
						}
						string path = Path.Combine(text, user.Value);
						DirectorySecurity directorySecurity = new DirectorySecurity();
						directorySecurity.SetOwner(user);
						directorySecurity.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
						SecurityIdentifier[] array = new SecurityIdentifier[2]
						{
							user,
							new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null)
						};
						foreach (SecurityIdentifier identity in array)
						{
							directorySecurity.AddAccessRule(new FileSystemAccessRule(identity, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
						}
						if (!Directory.Exists(path))
						{
							Directory.CreateDirectory(path, directorySecurity);
						}
						if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
						{
							throw new IOException();
						}
						DirectorySecurity accessControl = Directory.GetAccessControl(path);
						if (!accessControl.AreAccessRulesProtected || !user.Equals(accessControl.GetOwner(typeof(SecurityIdentifier))))
						{
							throw new UnauthorizedAccessException();
						}
						return Writable(path);
					}
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
				catch (SecurityException)
				{
				}
				catch (NotSupportedException)
				{
				}
			}
		}
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		if (string.IsNullOrEmpty(folderPath) || !Path.IsPathRooted(folderPath))
		{
			throw new DirectoryNotFoundException();
		}
		return Writable(Path.Combine(folderPath, "HuntMusic", "MHW"));
	}

	private static string Writable(string path)
	{
		Directory.CreateDirectory(path);
		using FileStream fileStream = new FileStream(Path.Combine(path, Guid.NewGuid().ToString("N") + ".tmp"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
		fileStream.WriteByte(0);
		return path;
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
internal class SongLyrics
{
	public class Item
	{
		public string lyric { get; set; }
	}

	public class Packet
	{
		public Item lrc { get; set; }

		public Item yrc { get; set; }

		public Item klyric { get; set; }
	}

	public class Line
	{
		public long at;

		public int length;

		public ushort[] beats;

		public string text;

		public Line(long t, string s)
		{
			at = t;
			text = s;
		}
	}

	public class QWords
	{
		public int code { get; set; }

		public string lyric { get; set; }
	}

	private static readonly Regex stamp = new Regex("\\[(\\d{1,3}):([0-5]?\\d)(?:[.:](\\d{1,3}))?\\]");

	private static readonly Regex head15 = new Regex("^\\[(\\d{1,8}),(\\d{1,7})\\](.*)$");

	private static readonly Regex syllable15 = new Regex("\\((\\d{1,8}),(\\d{1,7}),-?\\d+\\)");

	private readonly Stopwatch time = Stopwatch.StartNew();

	private readonly Action<string> send;

	private readonly Dictionary<string, List<Line>> cache = new Dictionary<string, List<Line>>();

	private readonly Queue<string> keys = new Queue<string>();

	private readonly JavaScriptSerializer json = new JavaScriptSerializer();

	private List<Line> lines;

	public int generation = -1;

	public int style = 1;

	public bool smooth37 = true;

	public string song = "";

	public string shown = "";

	private int pending = -1;

	private int attempts37;

	private long retryAt37 = long.MaxValue;

	private long clock;

	private long stampAt;

	private bool playing;

	private bool known;

	public readonly Fonts30 fonts;

	private string preference;

	public int advance24;

	private bool qqTimed24;

	private int liveRow = -1;

	private int candidate = -1;

	private long sample21 = -1L;

	private long empty21 = -1L;

	private long even21;

	private string proposed = "";

	private int repeats29;

	private long raw29 = -1L;

	private long change29;

	private long base29;

	private long displayed25 = -1L;

	private readonly Dictionary<string, Task<List<Line>>> fetching = new Dictionary<string, Task<List<Line>>>();

	private VerseChannel pipe;

	private int token = Environment.TickCount | 1;

	private int current = -1;

	private bool live;

	private long nextTry;

	private long check;

	private int link = -1;

	private int prior26;

	private int pending26;

	private string FollowFile => Path.Combine(Path.GetDirectoryName(preference), "smooth37.txt");

	public bool Active36
	{
		get
		{
			if (style != 0 && known && playing)
			{
				return time.ElapsedMilliseconds - stampAt <= 2600;
			}
			return false;
		}
	}

	public void SetSmooth(bool enabled)
	{
		smooth37 = enabled;
		try
		{
			File.WriteAllText(FollowFile, enabled ? "1" : "0");
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
	}

	private static bool Usable37(List<Line> batch)
	{
		return batch?.Exists((Line l) => !string.IsNullOrWhiteSpace(l.text)) ?? false;
	}

	private static bool Credit(string text)
	{
		if (!Regex.IsMatch(text, "^(作词|作曲|编曲|制作人|歌词|混音|录音|母带|吉他|演唱|作词人|作曲人|发行|企划|监制|和声|统筹|出品|策划|词|曲|Lyrics|Composer|Produced by)\\s*[:：]", RegexOptions.IgnoreCase))
		{
			return text.Contains("纯音乐，请欣赏");
		}
		return true;
	}

	public static List<Line> Parse(string lrc)
	{
		SortedDictionary<long, string> sortedDictionary = new SortedDictionary<long, string>();
		int result = 0;
		Match match = Regex.Match(lrc, "\\[offset:([+-]?\\d{1,6})\\]", RegexOptions.IgnoreCase);
		if (match.Success)
		{
			int.TryParse(match.Groups[1].Value, out result);
		}
		string[] array = lrc.Split('\n');
		foreach (string input in array)
		{
			MatchCollection matchCollection = stamp.Matches(input);
			if (matchCollection.Count == 0)
			{
				continue;
			}
			string text = Regex.Replace(stamp.Replace(input, ""), "<\\d+:\\d+[.:]\\d+>", "").Trim();
			if (Credit(text))
			{
				text = "";
			}
			if (text.Length > 240)
			{
				text = text.Substring(0, 240);
			}
			foreach (Match item in matchCollection)
			{
				long key = long.Parse(item.Groups[1].Value) * 60000 + long.Parse(item.Groups[2].Value) * 1000 + int.Parse(item.Groups[3].Value.PadRight(3, '0')) - result;
				if (!sortedDictionary.ContainsKey(key) || sortedDictionary[key] == "")
				{
					sortedDictionary[key] = text;
				}
			}
		}
		List<Line> list = new List<Line>();
		foreach (KeyValuePair<long, string> item2 in sortedDictionary)
		{
			list.Add(new Line(item2.Key, item2.Value));
		}
		return list;
	}

	public static List<Line> Timed(string data, bool relative)
	{
		SortedDictionary<long, Line> sortedDictionary = new SortedDictionary<long, Line>();
		string[] array = data.Split('\n');
		foreach (string text in array)
		{
			Match match = head15.Match(text.Trim());
			if (!match.Success)
			{
				continue;
			}
			int num = int.Parse(match.Groups[1].Value);
			int num2 = int.Parse(match.Groups[2].Value);
			if (num2 < 60 || num2 > 30000)
			{
				continue;
			}
			string value = match.Groups[3].Value;
			MatchCollection matchCollection = syllable15.Matches(value);
			if (matchCollection.Count == 0 || matchCollection.Count > 240)
			{
				continue;
			}
			StringBuilder stringBuilder = new StringBuilder();
			List<ushort> list = new List<ushort>();
			int num3 = -1;
			int num4 = 0;
			bool flag = true;
			for (int j = 0; j < matchCollection.Count; j++)
			{
				Match match2 = matchCollection[j];
				int num5 = int.Parse(match2.Groups[1].Value) - ((!relative) ? num : 0);
				if (num5 < 0 || num5 < num3 || num5 >= 30000)
				{
					flag = false;
					break;
				}
				int num6 = match2.Index + match2.Length;
				int num7 = ((j + 1 < matchCollection.Count) ? matchCollection[j + 1].Index : value.Length);
				if (num7 > num6)
				{
					num4 = Math.Max(num4, Math.Min(30000, num5 + int.Parse(match2.Groups[2].Value)));
					stringBuilder.Append(value, num6, num7 - num6);
					while (list.Count < stringBuilder.Length)
					{
						list.Add((ushort)num5);
					}
					num3 = num5;
				}
			}
			if (!flag || stringBuilder.Length == 0 || stringBuilder.Length > 240)
			{
				continue;
			}
			string text2 = stringBuilder.ToString();
			int index = text2.Length - text2.TrimStart().Length;
			text2 = text2.Trim();
			if (text2.Length != 0 && !Credit(text2))
			{
				int num8 = list[index];
				ushort[] array2 = list.GetRange(index, text2.Length).ToArray();
				for (int k = 0; k < array2.Length; k++)
				{
					array2[k] = (ushort)(array2[k] - num8);
				}
				if (array2[array2.Length - 1] == 0 && array2.Length > 4)
				{
					array2 = null;
				}
				sortedDictionary[num + num8] = new Line(num + num8, text2)
				{
					beats = array2,
					length = Math.Max(num2, num4) - num8
				};
			}
		}
		return new List<Line>(sortedDictionary.Values);
	}

	public static List<Line> Decode(Packet packet)
	{
		if (packet == null)
		{
			return new List<Line>();
		}
		List<Line> list = Parse((packet.lrc == null) ? "" : (packet.lrc.lyric ?? ""));
		Item[] array = new Item[2] { packet.yrc, packet.klyric };
		foreach (Item item in array)
		{
			if (item == null || string.IsNullOrEmpty(item.lyric))
			{
				continue;
			}
			List<Line> list2 = Timed(item.lyric, item == packet.klyric);
			int num = 0;
			int num2 = 0;
			foreach (Line item2 in list)
			{
				num2 += item2.text.Length;
			}
			foreach (Line item3 in list2)
			{
				num += item3.text.Length;
			}
			if (list2.Count > 0 && (double)num >= (double)num2 * 0.78)
			{
				Line line3 = list.Find((Line line4) => line4.text.Length > 0);
				if (line3 != null && line3.at + 500 < list2[0].at && !string.Equals(Regex.Replace(line3.text, "\\s", ""), Regex.Replace(list2[0].text, "\\s", ""), StringComparison.OrdinalIgnoreCase))
				{
					list2.Insert(0, line3);
				}
				return list2;
			}
		}
		return list;
	}

	public static async Task<List<Line>> GetQQ(string id)
	{
		List<Line> empty = new List<Line>();
		if (!Regex.IsMatch(id, "^[A-Za-z0-9]{5,32}$"))
		{
			return empty;
		}
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://c.y.qq.com/lyric/fcgi-bin/fcg_query_lyric_new.fcg?songmid=" + id + "&format=json&nobase64=1");
		httpWebRequest.Referer = "https://y.qq.com/";
		httpWebRequest.UserAgent = "HuntMusic/0.24";
		httpWebRequest.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
		httpWebRequest.AllowAutoRedirect = false;
		using CancellationTokenSource ct = new CancellationTokenSource(4900);
		using (ct.Token.Register(httpWebRequest.Abort))
		{
			using WebResponse resp = await httpWebRequest.GetResponseAsync().ConfigureAwait(continueOnCapturedContext: false);
			using StreamReader reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8);
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			JavaScriptSerializer javaScriptSerializer2 = javaScriptSerializer;
			QWords qWords = javaScriptSerializer2.Deserialize<QWords>(await reader.ReadToEndAsync().ConfigureAwait(continueOnCapturedContext: false));
			if (qWords == null || qWords.code != 0 || string.IsNullOrWhiteSpace(qWords.lyric))
			{
				return empty;
			}
			List<Line> list = Parse(WebUtility.HtmlDecode(qWords.lyric));
			return list.Exists((Line x) => x.text.Length > 0) ? list : empty;
		}
	}

	public static async Task<List<Line>> Get(string id)
	{
		if (id.StartsWith("qq/"))
		{
			return await GetQQ(id.Substring(3)).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (Bili.IsSong(id))
		{
			return await Bili.Words(id).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (!Regex.IsMatch(id, "^\\d{1,15}$"))
		{
			return new List<Line>();
		}
		try
		{
			List<Line> list = await Fetch("https://music.163.com/api/song/lyric/v1?id=" + id + "&lv=1&kv=1&tv=1&rv=1&yv=1&ytv=1&yrv=1&cp=false", 4100).ConfigureAwait(continueOnCapturedContext: false);
			if (Usable37(list))
			{
				return list;
			}
		}
		catch
		{
		}
		return await Fetch("https://music.163.com/api/song/lyric?id=" + id + "&lv=1&tv=-1&kv=-1", 4500).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<List<Line>> Fetch(string url, int timeout)
	{
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
		httpWebRequest.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
		httpWebRequest.UserAgent = "HuntMusic/0.15";
		httpWebRequest.AllowAutoRedirect = false;
		using CancellationTokenSource ct = new CancellationTokenSource(timeout);
		using (ct.Token.Register(httpWebRequest.Abort))
		{
			using WebResponse response = await httpWebRequest.GetResponseAsync().ConfigureAwait(continueOnCapturedContext: false);
			using StreamReader sr = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
			string input = await sr.ReadToEndAsync().ConfigureAwait(continueOnCapturedContext: false);
			return Decode(new JavaScriptSerializer().Deserialize<Packet>(input));
		}
	}

	public static int Find(List<Line> list, long pos)
	{
		int num = 0;
		int num2 = list.Count;
		while (num < num2)
		{
			int num3 = (num + num2) / 2;
			if (list[num3].at <= pos)
			{
				num = num3 + 1;
			}
			else
			{
				num2 = num3;
			}
		}
		return num - 1;
	}

	public SongLyrics(Action<string> post, string pref)
	{
		send = post;
		preference = pref;
		try
		{
			if (File.Exists(FollowFile))
			{
				smooth37 = File.ReadAllText(FollowFile).Trim() != "0";
			}
		}
		catch
		{
		}
		fonts = new Fonts30(Path.GetDirectoryName(pref), post);
		try
		{
			if (int.TryParse(File.ReadAllText(pref), out var result) && result >= 0 && result <= 8)
			{
				style = result;
			}
		}
		catch
		{
		}
	}

	public void PrimeQQ(string id)
	{
		if (style != 0 && fetching.Count < 3)
		{
			Warm23("qq/" + id);
		}
	}

	public void StartQQ(int seq, string id)
	{
		if (seq >= generation)
		{
			Reset(seq);
			song = "qq/" + id;
			if (style != 0)
			{
				Load(song, seq);
			}
		}
	}

	public void Message(string cmd)
	{
		if (cmd.StartsWith("lywarm:"))
		{
			string text = cmd.Substring(7);
			if (style != 0 && Regex.IsMatch(text, "^(\\d{1,15}|BV[A-Za-z0-9]{10}(p[1-9]\\d{0,3})?)$") && fetching.Count < 3)
			{
				Warm23(text);
			}
			return;
		}
		string[] array = cmd.Split(':');
		if (array[0] == "lystyle" && array.Length == 2 && int.TryParse(array[1], out var result) && result >= 0 && result <= 8)
		{
			if (style == 0 || result == 0)
			{
				current = -1;
			}
			style = result;
			link = -1;
			check = 0L;
			Hide();
			try
			{
				File.WriteAllText(preference, style.ToString());
			}
			catch
			{
			}
			if (style == 0)
			{
				Set("");
			}
			else if (song != "" && (lines == null || (!Usable37(lines) && !Bili.IsSong(song)) || (song.StartsWith("qq/") && !qqTimed24)))
			{
				attempts37 = 0;
				Load(song, generation);
			}
		}
		else
		{
			if (array.Length < 2 || !int.TryParse(array[1], out var result2) || result2 < generation)
			{
				return;
			}
			if (array[0] == "lystart" && array.Length == 3 && Regex.IsMatch(array[2], "^(\\d{1,15}|BV[A-Za-z0-9]{10}(p[1-9]\\d{0,3})?)$"))
			{
				Reset(result2);
				song = array[2];
				if (style != 0)
				{
					Load(song, result2);
				}
			}
			else if (array[0] == "lystop")
			{
				Reset(result2);
			}
			else
			{
				if (!(array[0] == "lytime") || (array.Length != 4 && array.Length != 5) || !long.TryParse(array[2], out var result3) || result3 < 0 || result3 >= 86400000)
				{
					return;
				}
				if (array.Length == 5 && (song == "" || result2 > generation) && Regex.IsMatch(array[4], "^(\\d{1,15}|BV[A-Za-z0-9]{10}(p[1-9]\\d{0,3})?)$"))
				{
					Reset(result2);
					song = array[4];
					if (style != 0)
					{
						Load(song, result2);
					}
				}
				if (result2 == generation && !(song == "") && (array.Length != 5 || !(array[4] != song)))
				{
					Observe25(result3, array[3] == "1", precise: true, time.ElapsedMilliseconds);
				}
			}
		}
	}

	private long Pacing29(long ms, bool running, long now)
	{
		if (!running || !playing || raw29 < 0 || ms != raw29)
		{
			raw29 = ms;
			change29 = now;
			base29 = ms;
		}
		long num = Math.Max(0L, now - change29);
		if (!running || num < 1100)
		{
			return ms;
		}
		return Math.Max(ms, base29 + num);
	}

	private void Observe25(long ms, bool running, bool precise, long now)
	{
		long num = Math.Max(0L, Math.Min(1250L, now - stampAt));
		long num2 = clock + (playing ? num : 0);
		bool flag = sample21 >= 0 && (ms < sample21 - (precise ? 500 : 1350) || ms > num2 + 1450);
		if (flag || !known || sample21 < 0 || !playing || !running)
		{
			clock = ms;
			displayed25 = -1L;
			if (flag)
			{
				current = -1;
			}
		}
		else
		{
			long num3 = ms - num2;
			if (!precise && ms == sample21)
			{
				clock = Math.Min(ms + 999, num2);
			}
			else if (!precise && num3 < 0 && num3 >= -980)
			{
				clock = num2;
			}
			else if (num3 > 380)
			{
				clock = ms;
			}
			else
			{
				long num4 = Math.Max(1L, num / 5);
				clock = num2 + Math.Max(-num4, Math.Min(num4, num3 / 3));
				if (precise)
				{
					clock = Math.Min(ms + 135, clock);
				}
			}
		}
		sample21 = ms;
		stampAt = now;
		playing = running;
		known = true;
	}

	public void Seek21()
	{
		raw29 = -1L;
		repeats29 = 0;
		empty21 = -1L;
		prior26 = (pending26 = 0);
		displayed25 = -1L;
		sample21 = -1L;
		liveRow = (candidate = -1);
		known = false;
		Gap();
	}

	public void External(int seq, int row, string words, string upcoming, long ms, bool running, bool precise = true)
	{
		if (seq < generation)
		{
			return;
		}
		if (seq != generation)
		{
			Reset(seq);
		}
		long elapsedMilliseconds = time.ElapsedMilliseconds;
		ms = Pacing29(ms, running, elapsedMilliseconds);
		long num = clock + (playing ? Math.Min(1250L, elapsedMilliseconds - stampAt) : 0);
		bool flag = sample21 >= 0 && (ms < sample21 - 1400 || ms > num + 2400);
		if (qqTimed24)
		{
			Observe25(ms, running, precise, elapsedMilliseconds);
			return;
		}
		if (flag)
		{
			Seek21();
		}
		if (sample21 < 0 || !known)
		{
			num = ms;
		}
		else if (ms > sample21 && ms > num)
		{
			num = ms;
		}
		sample21 = ms;
		if (ms + 1100 < num)
		{
			num = Math.Max(clock, ms + 1000);
		}
		clock = num;
		stampAt = elapsedMilliseconds;
		playing = running;
		string text = (words ?? "").Trim();
		if (row < 0 || text == "" || Credit(text))
		{
			repeats29 = 0;
			if (empty21 < 0)
			{
				empty21 = elapsedMilliseconds;
			}
			if (elapsedMilliseconds - empty21 > 950)
			{
				known = false;
				liveRow = -1;
				Gap();
			}
			candidate = -1;
			return;
		}
		empty21 = -1L;
		bool flag2 = liveRow >= 0 && known && lines != null && lines.Count > 0;
		bool flag3 = flag2 && row == liveRow;
		if (flag2 && ((flag3 && lines[0].text == text) || (lines[0].text == text && Math.Abs(liveRow - row) <= 1 && clock - lines[0].at < 950) || (row < liveRow && row + 2 >= liveRow && lines[1].text != text)))
		{
			candidate = -1;
			repeats29 = 0;
			return;
		}
		if (candidate != row || proposed != text)
		{
			candidate = row;
			proposed = text;
			even21 = clock;
			repeats29 = 1;
			if (!running || flag2)
			{
				return;
			}
		}
		else
		{
			repeats29++;
		}
		if ((!flag3 || !(lines[1].text != text) || (repeats29 >= 3 && clock - even21 >= 155)) && (liveRow != row || lines == null || !known || lines[0].text != text))
		{
			pending26 = ((liveRow >= 0 && current >= 0) ? token : 0);
			liveRow = row;
			current = -1;
			known = true;
			int num2 = Math.Min(5700, Math.Max(2300, Regex.Replace(text, "\\s", "").Length * (Regex.IsMatch(text, "[\\u3040-\\u9fff\\uac00-\\ud7af]") ? 290 : 118)));
			lines = new List<Line>
			{
				new Line(even21, text)
				{
					length = num2
				},
				new Line(even21 + num2, upcoming ?? "")
			};
		}
	}

	public void Finish()
	{
		fonts.Clear();
		Reset(int.MaxValue);
		Disconnect();
	}

	private void Reset(int seq)
	{
		attempts37 = 0;
		retryAt37 = long.MaxValue;
		raw29 = -1L;
		repeats29 = 0;
		clock = (stampAt = 0L);
		prior26 = (pending26 = 0);
		displayed25 = -1L;
		qqTimed24 = false;
		candidate = -1;
		sample21 = (empty21 = -1L);
		liveRow = -1;
		current = -1;
		song = "";
		generation = seq;
		known = false;
		playing = false;
		lines = null;
		Hide();
		Set("");
	}

	private async void Warm23(string id)
	{
		try
		{
			await Cached23(id);
		}
		catch
		{
		}
	}

	private async Task<List<Line>> Cached23(string id)
	{
		if (cache.TryGetValue(id, out var value))
		{
			return value;
		}
		if (fetching.TryGetValue(id, out var value2))
		{
			return await value2;
		}
		Dictionary<string, Task<List<Line>>> dictionary = fetching;
		string key = id;
		Task<List<Line>> value3;
		value2 = (value3 = Task.Run(() => Get(id)));
		dictionary[key] = value3;
		try
		{
			List<Line> list = await value2;
			if (Usable37(list) && !cache.ContainsKey(id))
			{
				keys.Enqueue(id);
				cache[id] = list;
				if (keys.Count > 10)
				{
					cache.Remove(keys.Dequeue());
				}
			}
			return list;
		}
		finally
		{
			fetching.Remove(id);
		}
	}

	private async void Load(string id, int seq)
	{
		if (pending == seq)
		{
			return;
		}
		pending = seq;
		retryAt37 = long.MaxValue;
		attempts37++;
		try
		{
			List<Line> list = await Cached23(id);
			if (seq != generation || song != id)
			{
				return;
			}
			if (id.StartsWith("qq/"))
			{
				if (list.Count == 0)
				{
					return;
				}
				int num = Find(list, clock + advance24);
				bool num2 = known && current >= 0 && liveRow >= 0 && num >= 0 && list[num].text.Trim() == shown.Trim();
				qqTimed24 = true;
				liveRow = (candidate = -1);
				empty21 = -1L;
				if (num2)
				{
					current = num;
				}
				else
				{
					current = -1;
					Gap();
				}
			}
			lines = list;
			if (list.Exists((Line l) => l.text.Length > 0))
			{
				return;
			}
			if (Bili.IsSong(id))
			{
				list = await Bili.Make(id, () => seq == generation && song == id && style != 0, delegate(string note)
				{
					Set("", note);
				});
				if (seq != generation || song != id)
				{
					return;
				}
				if (list.Count > 0)
				{
					if (!cache.ContainsKey(id))
					{
						keys.Enqueue(id);
					}
					cache[id] = list;
					lines = list;
					return;
				}
			}
			Set("", "暂无同步歌词");
		}
		catch
		{
			if (seq == generation && song == id && !id.StartsWith("qq/"))
			{
				Set("", "本曲歌词暂未加载");
			}
		}
		finally
		{
			if (pending == seq)
			{
				pending = -1;
				if (seq == generation && song == id && !id.StartsWith("qq/") && !Bili.IsSong(id) && !Usable37(lines) && attempts37 < 4)
				{
					retryAt37 = time.ElapsedMilliseconds + ((attempts37 == 1) ? 700 : ((attempts37 == 2) ? 2400 : 6500));
				}
			}
		}
	}

	private void Set(string text, string note = "")
	{
		if (shown == text && note == "")
		{
			return;
		}
		shown = text;
		try
		{
			send(json.Serialize(new
			{
				line11 = text,
				lyNote = note
			}));
		}
		catch
		{
		}
	}

	public void RefreshStatus()
	{
		link = -1;
		check = 0L;
	}

	private void Disconnect()
	{
		if (pipe != null)
		{
			try
			{
				pipe.Dispose();
			}
			catch
			{
			}
			pipe = null;
		}
		live = false;
		nextTry = time.ElapsedMilliseconds + 3000;
	}

	private void Status(long now)
	{
		if (now < check)
		{
			return;
		}
		check = now + 1000;
		int num = ((pipe != null && pipe.Ready) ? 1 : 0);
		if (num == link)
		{
			return;
		}
		try
		{
			send(json.Serialize(new
			{
				worldReady = num
			}));
			link = num;
		}
		catch
		{
		}
	}

	private void End()
	{
		if (!live)
		{
			return;
		}
		fonts.Clear();
		try
		{
			pipe.Publish(0, "", 0L, 0L, play: false, visible: false);
			live = false;
		}
		catch
		{
			Disconnect();
		}
	}

	public void Hide()
	{
		End();
	}

	private void Gap()
	{
		prior26 = (pending26 = 0);
		current = -1;
		Hide();
		Set("");
	}

	public static long Life26(List<Line> list, int index, bool web, out int fade, out int voice)
	{
		Line line = list[index];
		bool flag = index + 1 < list.Count;
		long num = (flag ? Math.Max(1L, list[index + 1].at - line.at) : 0);
		int num2 = (int)Math.Min(num, 60000L);
		int num3 = Math.Min(8500, Math.Max(3000, 160 * line.text.Length + 1600));
		if (web)
		{
			voice = Math.Max(1, line.length);
			fade = Math.Max(4650, voice + 900);
		}
		else if (line.length > 0)
		{
			voice = line.length;
			fade = voice + 35;
			if (flag && num2 - voice <= 2600)
			{
				fade = Math.Max(fade, num2 - 335);
			}
		}
		else
		{
			bool flag2 = flag && num <= 16000;
			voice = (flag2 ? Math.Max(1, Math.Min(num2, num3 + 2200)) : num3);
			fade = (flag2 ? Math.Max((int)((double)num2 * 0.89), num2 - 300) : Math.Max(10500, num3 + 950));
			if (flag && list[index + 1].text.Length == 0 && flag2)
			{
				fade = num2;
			}
		}
		return (long)fade + 780L;
	}

	public void Tick(IntPtr game, bool allow)
	{
		long elapsedMilliseconds = time.ElapsedMilliseconds;
		if (style != 0)
		{
			if (pipe == null && elapsedMilliseconds >= nextTry)
			{
				try
				{
					pipe = new VerseChannel(Process.GetCurrentProcess().Id);
				}
				catch
				{
					Disconnect();
				}
			}
			Status(elapsedMilliseconds);
		}
		if (style != 0 && known && playing && song != "" && elapsedMilliseconds >= retryAt37 && pending < 0 && elapsedMilliseconds - stampAt <= 2600)
		{
			Load(song, generation);
		}
		if (style == 0 || !known || lines == null || elapsedMilliseconds - stampAt > 2600)
		{
			Gap();
			return;
		}
		if (!playing)
		{
			Hide();
			Set("");
			return;
		}
		long val = clock + Math.Min(1250L, elapsedMilliseconds - stampAt);
		displayed25 = Math.Max(displayed25, val);
		long num = displayed25 + ((liveRow < 0) ? advance24 : 0);
		int num2 = ((liveRow < 0) ? Find(lines, num) : 0);
		if (num2 < 0)
		{
			Gap();
			return;
		}
		if (lines[num2].text.Length == 0 && num2 > 0 && num - lines[num2].at < 810)
		{
			num2--;
		}
		long num3 = Math.Max(0L, num - lines[num2].at);
		int fade;
		int voice;
		long num4 = Life26(lines, num2, liveRow >= 0, out fade, out voice);
		if (liveRow >= 0 && empty21 >= 0 && elapsedMilliseconds - empty21 > 130)
		{
			fade = Math.Min(fade, (int)Math.Max(0L, num3 - (elapsedMilliseconds - empty21) + 135));
			num4 = fade + 780;
		}
		if (num3 >= num4 || lines[num2].text.Length == 0)
		{
			Gap();
			return;
		}
		string text = lines[num2].text;
		Set(text);
		if (current != num2)
		{
			prior26 = ((current >= 0 && num2 == current + 1) ? token : pending26);
			pending26 = 0;
			current = num2;
			token++;
			if (token == 0)
			{
				token = 1;
			}
		}
		if (!allow || game == IntPtr.Zero)
		{
			Hide();
		}
		else if (pipe != null)
		{
			try
			{
				string next = ((num2 + 1 < lines.Count && lines[num2 + 1].at - lines[num2].at < 12000) ? lines[num2 + 1].text : "");
				fonts.Update(pipe, text, next);
				pipe.Publish(token, text, num3, num4, playing, visible: true, lines[num2].beats, style == 3, style == 2, next, prior26, fade, voice, Math.Max(0, style - 3), fonts.id, fonts.path, smooth37);
				live = true;
			}
			catch
			{
				Disconnect();
			}
		}
	}
}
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

	public void Publish(int key, string text, long elapsed, long duration, bool play, bool visible, ushort[] beats = null, bool ink = false, bool classic = false, string next = "", int prior = 0, int fade = 0, int voice = 0, int accent = 0, int atlas = 0, string path = "", bool smooth = false)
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
		data.Write(20L, (int)((visible ? 1u : 0u) | (uint)(play ? 2 : 0) | (uint)(ink ? 4 : 0) | (uint)(classic ? 8 : 0) | (uint)((accent & 3) << 4) | (uint)((accent & 4) << 5)) | (smooth ? 64 : 0));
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
			accent = (((num2 >> 4) & 3) | ((num2 >> 5) & 4)),
			prior = data.ReadInt32(3264L),
			fade = data.ReadInt32(3268L),
			voice = data.ReadInt32(3272L),
			key = data.ReadInt32(16L),
			play = ((num2 & 2) != 0),
			ink = ((num2 & 4) != 0),
			classic = ((num2 & 8) != 0),
			ticks = data.ReadInt64(24L),
			elapsed = data.ReadInt64(32L),
			duration = data.ReadInt64(40L)
		};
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
internal static class WebSong
{
	private static readonly JavaScriptSerializer js = new JavaScriptSerializer();

	private static readonly Queue<string> waiting = new Queue<string>();

	private static WebView2 page;

	private static MusicSite owner;

	private static MusicSite asker;

	private static bool running;

	private static int epoch;

	private const string Script = "(()=>{\n if(location.origin!=='https://music.163.com')return;\n let box;try{box=top.__coopTake||(top.__coopTake={want:'',url:'',why:'',via:'',clicked:0,seen:''})}catch{return}\n const fit=u=>/^https?:\\/\\/[a-z0-9-]+\\.music\\.126\\.net\\//.test(u);\n const $=(s,r=document)=>r&&r.querySelector(s);\n function read(u,t){\n  if(!/song\\/enhance\\/player\\/url/.test(u))return;\n  let j;try{j=JSON.parse(t)}catch{box.seen='接口返回的内容无法识别';return}\n  for(const d of Array.isArray(j.data)?j.data:[])if(String(d.id)===box.want){\n   box.seen='接口 code='+d.code+' 试听='+!!d.freeTrialInfo+' 地址='+!!d.url;\n   if(d.freeTrialInfo)box.why='trial';else if(fit(d.url)){box.url=d.url;box.via='接口'}else if(!d.url)box.why='none'\n  }\n }\n const F=window.fetch;\n window.fetch=function(u){const r=F.apply(this,arguments),s=String(u&&u.url||u);if(/song\\/enhance\\/player\\/url/.test(s))r.then(x=>x.clone().text()).then(t=>read(s,t)).catch(()=>{});return r};\n const X=XMLHttpRequest.prototype,O=X.open;\n X.open=function(m,u){const s=String(u);if(/song\\/enhance\\/player\\/url/.test(s))this.addEventListener('load',()=>{try{read(s,this.responseText)}catch{}});return O.apply(this,arguments)};\n // 只要地址，不在这里放：音频元素既不载入也不播放\n const M=HTMLMediaElement.prototype,D=Object.getOwnPropertyDescriptor(M,'src');\n function got(u){\n  if(!box.want||!box.clicked||box.url||box.why)return;\n  if(!fit(u)){if(u)box.seen='播放元素的地址不是音频文件';return}\n  const now=$('#g_player .words .name',top.document);\n  if(!now||(String(now.href).match(/[?&]id=(\\d+)/)||[])[1]!==box.want)return;\n  box.url=u;box.via='播放元素';box.since=Date.now()\n }\n Object.defineProperty(M,'src',{configurable:true,enumerable:true,get(){return D.get.call(this)},set(u){if(this.tagName==='AUDIO'){const s=String(u);got(s);setTimeout(()=>got(s),250);return}D.set.call(this,u)}});\n const play=M.play;M.play=function(){if(this.tagName==='AUDIO')return Promise.resolve();return play.apply(this,arguments)};\n if(top!==window)return;\n box.step=id=>{\n  if(box.want!==id){box.want=id;box.url=box.why=box.via=box.seen='';box.clicked=0;box.button='';location.hash='/song?id='+id;return 'load'}\n  if(box.why)return 'no';\n  if(box.url&&(box.via==='接口'||Date.now()-box.since>1500))return 'ok';   // 从播放元素得来的，等接口说一声是不是只有试听\n  if(box.url)return 'wait';\n  if($('.m-tophead [data-action=login]')){box.why='login';return 'no'}\n  const d=$('#g_iframe')&&$('#g_iframe').contentDocument;\n  if(!d||!d.URL.includes('/song?id='+id))return 'load';\n  const b=[...d.querySelectorAll('[data-res-id=\"'+id+'\"]')].find(x=>x.dataset.resAction==='play');\n  if(!b)return 'load';\n  box.button=b.className;\n  if(/openvip/.test(b.className)){box.why='trial';return 'no'}\n  if(b.closest('.js-dis,.js-disable,.ply-dis')){box.why='none';return 'no'}\n  if(!box.clicked){if(d.readyState==='loading')return 'load';box.clicked=Date.now();b.click();return 'click'}\n  if(Date.now()-box.clicked>6000&&!box.again){box.again=true;b.click()}\n  return 'wait'\n };\n})();";

	private static string LogFile => Path.Combine(Paths16.Base, "coop-vip.log");

	public static void Note(string text)
	{
		try
		{
			File.AppendAllText(LogFile, DateTime.Now.ToString("HH:mm:ss.fff") + " " + text + Environment.NewLine, Encoding.UTF8);
		}
		catch
		{
		}
	}

	public static void Ask(MusicSite site, string id)
	{
		if (Regex.IsMatch(id, "^[0-9]{1,15}$") && !waiting.Contains(id) && waiting.Count < 8)
		{
			asker = site;
			waiting.Enqueue(id);
			if (!running)
			{
				Work(site);
			}
		}
	}

	public static void Close()
	{
		epoch++;
		waiting.Clear();
		WebView2 webView = page;
		page = null;
		owner = null;
		if (webView != null)
		{
			try
			{
				webView.Dispose();
			}
			catch
			{
			}
		}
	}

	private static async void Work(MusicSite site)
	{
		running = true;
		int ticket = epoch;
		try
		{
			while (waiting.Count > 0 && ticket == epoch)
			{
				string id = waiting.Peek();
				Dictionary<string, object> dictionary = await Take(site, id, ticket);
				if (ticket == epoch)
				{
					waiting.Dequeue();
					dictionary["id"] = id;
					try
					{
						site.Tell(js.Serialize(new
						{
							coop = new
							{
								take = dictionary
							}
						}));
					}
					catch
					{
					}
					continue;
				}
				break;
			}
		}
		finally
		{
			running = false;
			if (waiting.Count > 0)
			{
				Work(asker);
			}
		}
	}

	private static async Task<Dictionary<string, object>> Take(MusicSite site, string id, int ticket)
	{
		Dictionary<string, object> result = new Dictionary<string, object>
		{
			["url"] = "",
			["why"] = "fail"
		};
		DateTime start = DateTime.UtcNow;
		string last = "";
		bool fresh = false;
		try
		{
			if (page == null || owner != site)
			{
				fresh = true;
				owner = site;
				WebView2 webView = await site.CoopPage("(()=>{\n if(location.origin!=='https://music.163.com')return;\n let box;try{box=top.__coopTake||(top.__coopTake={want:'',url:'',why:'',via:'',clicked:0,seen:''})}catch{return}\n const fit=u=>/^https?:\\/\\/[a-z0-9-]+\\.music\\.126\\.net\\//.test(u);\n const $=(s,r=document)=>r&&r.querySelector(s);\n function read(u,t){\n  if(!/song\\/enhance\\/player\\/url/.test(u))return;\n  let j;try{j=JSON.parse(t)}catch{box.seen='接口返回的内容无法识别';return}\n  for(const d of Array.isArray(j.data)?j.data:[])if(String(d.id)===box.want){\n   box.seen='接口 code='+d.code+' 试听='+!!d.freeTrialInfo+' 地址='+!!d.url;\n   if(d.freeTrialInfo)box.why='trial';else if(fit(d.url)){box.url=d.url;box.via='接口'}else if(!d.url)box.why='none'\n  }\n }\n const F=window.fetch;\n window.fetch=function(u){const r=F.apply(this,arguments),s=String(u&&u.url||u);if(/song\\/enhance\\/player\\/url/.test(s))r.then(x=>x.clone().text()).then(t=>read(s,t)).catch(()=>{});return r};\n const X=XMLHttpRequest.prototype,O=X.open;\n X.open=function(m,u){const s=String(u);if(/song\\/enhance\\/player\\/url/.test(s))this.addEventListener('load',()=>{try{read(s,this.responseText)}catch{}});return O.apply(this,arguments)};\n // 只要地址，不在这里放：音频元素既不载入也不播放\n const M=HTMLMediaElement.prototype,D=Object.getOwnPropertyDescriptor(M,'src');\n function got(u){\n  if(!box.want||!box.clicked||box.url||box.why)return;\n  if(!fit(u)){if(u)box.seen='播放元素的地址不是音频文件';return}\n  const now=$('#g_player .words .name',top.document);\n  if(!now||(String(now.href).match(/[?&]id=(\\d+)/)||[])[1]!==box.want)return;\n  box.url=u;box.via='播放元素';box.since=Date.now()\n }\n Object.defineProperty(M,'src',{configurable:true,enumerable:true,get(){return D.get.call(this)},set(u){if(this.tagName==='AUDIO'){const s=String(u);got(s);setTimeout(()=>got(s),250);return}D.set.call(this,u)}});\n const play=M.play;M.play=function(){if(this.tagName==='AUDIO')return Promise.resolve();return play.apply(this,arguments)};\n if(top!==window)return;\n box.step=id=>{\n  if(box.want!==id){box.want=id;box.url=box.why=box.via=box.seen='';box.clicked=0;box.button='';location.hash='/song?id='+id;return 'load'}\n  if(box.why)return 'no';\n  if(box.url&&(box.via==='接口'||Date.now()-box.since>1500))return 'ok';   // 从播放元素得来的，等接口说一声是不是只有试听\n  if(box.url)return 'wait';\n  if($('.m-tophead [data-action=login]')){box.why='login';return 'no'}\n  const d=$('#g_iframe')&&$('#g_iframe').contentDocument;\n  if(!d||!d.URL.includes('/song?id='+id))return 'load';\n  const b=[...d.querySelectorAll('[data-res-id=\"'+id+'\"]')].find(x=>x.dataset.resAction==='play');\n  if(!b)return 'load';\n  box.button=b.className;\n  if(/openvip/.test(b.className)){box.why='trial';return 'no'}\n  if(b.closest('.js-dis,.js-disable,.ply-dis')){box.why='none';return 'no'}\n  if(!box.clicked){if(d.readyState==='loading')return 'load';box.clicked=Date.now();b.click();return 'click'}\n  if(Date.now()-box.clicked>6000&&!box.again){box.again=true;b.click()}\n  return 'wait'\n };\n})();");
				if (ticket != epoch || webView == null)
				{
					webView?.Dispose();
					return result;
				}
				page = webView;
				Note("官网页已建立");
				page.CoreWebView2.Navigate("https://music.163.com/#/song?id=" + id);
			}
			int limit = (fresh ? 60 : 30);
			while ((DateTime.UtcNow - start).TotalSeconds < (double)limit)
			{
				await Task.Delay(300);
				if (ticket != epoch || page == null)
				{
					return result;
				}
				string text = await page.CoreWebView2.ExecuteScriptAsync("(()=>{const b=window.__coopTake;if(!b||!b.step)return null;const s=b.step('" + id + "');return {s,url:b.url,why:b.why,via:b.via,seen:b.seen,button:b.button||''}})()");
				if (text != null && !(text == "null") && js.DeserializeObject(text) is Dictionary<string, object> dictionary)
				{
					string text2 = dictionary["s"] as string;
					if (text2 != last)
					{
						last = text2;
						Note("歌曲 " + id + "：" + text2 + "，第 " + (DateTime.UtcNow - start).TotalSeconds.ToString("0.0") + " 秒，播放键 " + dictionary["button"]?.ToString() + "，" + dictionary["seen"]);
					}
					if (text2 == "ok")
					{
						Uri uri = new Uri((string)dictionary["url"]);
						Note("取得地址，来自" + dictionary["via"]?.ToString() + "，服务器 " + uri.Host);
						result["url"] = new UriBuilder(uri)
						{
							Scheme = "https",
							Port = -1
						}.Uri.AbsoluteUri;
						result["why"] = "";
						return result;
					}
					if (text2 == "no")
					{
						result["why"] = dictionary["why"];
						Note("放不了，原因 " + dictionary["why"]);
						return result;
					}
				}
			}
			result["why"] = "slow";
			Note("等待超时，停在 " + last);
		}
		catch (Exception ex)
		{
			Note("出错 " + ex.GetBaseException().Message);
		}
		return result;
	}
}
internal struct Wind27
{
	public Graphics g;

	public Pen pen;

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
			int red = ((!cool) ? 255 : (jade ? 117 : 166));
			int green = (cool ? 247 : 220);
			int blue = (cool ? 242 : 154);
			if (opening && !jade && cool)
			{
				red = 198;
				green = 61;
				blue = 95;
			}
			float x = this.x + a * w;
			float y = this.y + b * h;
			float x2 = this.x + c * w;
			float y2 = this.y + e * h;
			float num2 = Math.Max(0.44f, r * h);
			pen.Color = Color.FromArgb(num, red, green, blue);
			pen.Width = num2 * 2f;
			g.DrawLine(pen, x, y, x2, y2);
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
