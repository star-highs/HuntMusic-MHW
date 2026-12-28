using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("弦月听风 · 启动检查")]
[assembly: AssemblyProduct("弦月听风 MHW 启动检查")]
[assembly: AssemblyVersion("1.0.0.0")]

internal sealed class BootWindow : Form
{
    static readonly Color Accent = Color.FromArgb(169, 41, 80);
    static readonly Color Ink = Color.FromArgb(54, 37, 49);
    static readonly Color Muted = Color.FromArgb(98, 86, 100);
    static readonly Color Teal = Color.FromArgb(24, 106, 94);
    readonly Label headline = new Label();
    readonly CheckBox events = new CheckBox { AutoSize=true, Text="附上近 24 小时 MHW 故障事件", Anchor=AnchorStyles.Left };
    readonly TextBox output = new TextBox {
        ReadOnly=true, BackColor=Color.White, ForeColor=Ink, BorderStyle=BorderStyle.None, Multiline=true,
        Dock=DockStyle.Fill, ScrollBars=ScrollBars.Vertical, WordWrap=true, ShortcutsEnabled=true
    };
    readonly Button choose = MakeButton("选择游戏文件", true);
    readonly Button refresh = MakeButton("重新检查");
    readonly Button copy = MakeButton("复制报告");
    readonly Button save = MakeButton("保存报告");
    readonly Label status = new Label { Text="只读检查 · 不修改游戏文件或系统设置", ForeColor=Muted, AutoSize=true, Anchor=AnchorStyles.Left };
    string gameRoot, body;
    bool busy;

    static Button MakeButton(string label, bool primary=false)
    {
        var b = new Button { Text=label, AutoSize=true, Margin=new Padding(0,3,10,3), FlatStyle=FlatStyle.Flat,
            Cursor=Cursors.Hand, Padding=new Padding(13,5,13,5), BackColor=primary ? Accent : Color.White,
            ForeColor=primary ? Color.White : Ink, UseVisualStyleBackColor=false };
        b.FlatAppearance.BorderColor = primary ? Accent : Color.FromArgb(218,210,215);
        return b;
    }

    internal BootWindow(string initial)
    {
        SuspendLayout();
        Text = "弦月听风  ·  启动检查    |    v" + ReleaseInfo.Current;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96,96);
        BackColor = Color.FromArgb(249,246,247);
        ForeColor = Ink;
        Font = new Font("Microsoft YaHei UI",10);
        MinimumSize = new Size(700,460);
        ClientSize = new Size(832,601);
        Padding = new Padding(22,17,22,14);
        var layout = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=5, Margin=Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for (int i=0;i<5;i++) layout.RowStyles.Add(i==2 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.AutoSize));
        headline.AutoSize = true;
        headline.Text = "选择游戏，检查启动环境";
        headline.Font = new Font(Font.FontFamily,15,FontStyle.Bold);
        headline.Margin = new Padding(0,0,0,10);
        var actions = new FlowLayoutPanel { AutoSize=true, Dock=DockStyle.Fill, Margin=new Padding(0,0,0,12) };
        actions.Controls.AddRange(new Control[]{choose,refresh,events});
        var paper = new Panel { Dock=DockStyle.Fill, BackColor=Color.White, Padding=new Padding(15,12,10,12), Margin=Padding.Empty };
        paper.Controls.Add(output);
        output.Text = "在 Steam 游戏库中右键《怪物猎人：世界》，选择「管理」→「浏览本地文件」。\r\n\r\n" +
            "把 MonsterHunterWorld.exe 拖到此处，或点击「选择游戏文件」。工具只用它定位安装目录，不会启动游戏。\r\n\r\n" +
            "检查 LuaEngine 等前置、.NET 8–11 桌面运行时、整包文件和加载器日志。勾选故障事件后，报告会附上游戏的故障时间、模块、PID、异常码和偏移。\r\n\r\n" +
            "仍然启动失败，请将检查报告与故障时间反馈给仓库作者 star-highs。工具不会自动上传。";
        var bottom = new FlowLayoutPanel { AutoSize=true, Dock=DockStyle.Fill, Margin=new Padding(0,11,0,5) };
        var link = new LinkLabel { Text="微软 .NET 10 桌面运行时 x64 ↗", AutoSize=true,
            Anchor=AnchorStyles.Left, LinkColor=Accent, ActiveLinkColor=Ink, Margin=new Padding(9,0,0,0) };
        link.LinkClicked += (s,e) => {
            try { Process.Start(new ProcessStartInfo(BootReport.RuntimeUrl) { UseShellExecute=true }); }
            catch { status.Text = "浏览器无法打开，请使用说明中的微软链接。"; }
        };
        var feedback = new LinkLabel { Text="向仓库作者反馈 ↗", AutoSize=true, Anchor=AnchorStyles.Left,
            LinkColor=Accent, ActiveLinkColor=Ink, Margin=new Padding(10,0,0,0) };
        feedback.LinkClicked += (s,e) => {
            try { Process.Start(new ProcessStartInfo(BootReport.Issues) { UseShellExecute=true }); }
            catch { status.Text = "浏览器无法打开，请从 README 中的反馈链接联系作者。"; }
        };
        bottom.Controls.AddRange(new Control[]{copy,save,link,feedback});
        layout.Controls.Add(headline,0,0); layout.Controls.Add(actions,0,1); layout.Controls.Add(paper,0,2);
        layout.Controls.Add(bottom,0,3); layout.Controls.Add(status,0,4);
        Controls.Add(layout);
        Action<Control> drop = c => {
            c.AllowDrop = true;
            c.DragEnter += (s,e) => e.Effect = !busy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            c.DragDrop += (s,e) => { var files = e.Data.GetData(DataFormats.FileDrop) as string[]; if (!busy && files != null) SelectGame(files.FirstOrDefault()); };
        };
        drop(this); drop(output);
        choose.Click += (s,e) => {
            using (var dialog = new OpenFileDialog { Filter="MHW 主程序|MonsterHunterWorld.exe", Title="选择游戏目录里的 MonsterHunterWorld.exe", RestoreDirectory=true })
                if (dialog.ShowDialog(this) == DialogResult.OK) SelectGame(dialog.FileName);
        };
        refresh.Click += (s,e) => Scan();
        events.CheckedChanged += (s,e) => { if (gameRoot!=null) Scan(); };
        copy.Click += (s,e) => {
            try { Clipboard.SetText(body); status.Text = "已复制。请检查报告内容后再发给仓库作者 star-highs。"; }
            catch { status.Text = "剪贴板暂不可用，请保存报告。"; }
        };
        save.Click += (s,e) => Save();
        SetBusy(false);
        ResumeLayout(true);
        if (!String.IsNullOrEmpty(initial)) Shown += (s,e) => SelectGame(initial);
    }

    void SetBusy(bool value)
    {
        busy = value;
        choose.Enabled = events.Enabled = !busy;
        refresh.Enabled = !busy && gameRoot != null;
        copy.Enabled = save.Enabled = !busy && body != null;
    }

    void SelectGame(string selection)
    {
        string root = BootInstall.LocalRoot(selection);
        if (root == null)
        {
            status.Text = "未切换目录。请选择本地的 MonsterHunterWorld.exe 或它所在的文件夹。";
            return;
        }
        gameRoot = root;
        Scan();
    }

    async void Scan()
    {
        if (busy || gameRoot == null) return;
        SetBusy(true);
        bool readEvents = events.Checked;
        status.Text = "正在核对本机文件和日志…";
        try
        {
            var result = await Task.Run(()=>BootReport.Run(gameRoot, readEvents));
            if (IsDisposed || Disposing) return;
            ShowReport(result);
        }
        catch
        {
            if (IsDisposed || Disposing) return;
            body = null;
            output.Text = "";
            headline.Text = "未能完成检查";
            status.Text = "请确认游戏目录仍可访问，然后重新选择。";
        }
        finally { if (!IsDisposed && !Disposing) SetBusy(false); }
    }

    internal void ShowReport(BootReport report)
    {
        headline.Text = report.Title;
        headline.ForeColor = report.Warning ? Accent : Teal;
        body = report.Body;
        output.Text = body;
        output.Select(0,0);
        output.ScrollToCaret();
        status.Text = "只读检查，未上传。仍未解决请把报告反馈给仓库作者。私有测试期间可通过原测试渠道联系。";
        SetBusy(false);
    }

    void Save()
    {
        using (var dialog = new SaveFileDialog { Filter="文本报告|*.txt", DefaultExt="txt", AddExtension=true,
            InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            FileName="弦月听风-启动检查-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt",
            RestoreDirectory=true, OverwritePrompt=false })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                if (!String.Equals(Path.GetExtension(dialog.FileName),".txt",StringComparison.OrdinalIgnoreCase))
                    throw new IOException();
                using (var f = new FileStream(dialog.FileName, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var w = new StreamWriter(f,new UTF8Encoding(true))) w.WriteLine(body);
                status.Text = "已保存文本报告。";
            }
            catch { status.Text = "未写入文件。请另选可写目录和未使用的 .txt 文件名。"; }
        }
    }
}

internal static class StartupProgram
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--report")
        {
            var root = args.Length >= 2 ? BootInstall.LocalRoot(args[1]) : null;
            if (root == null) return 2;
            try
            {
                using (var w = new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)))
                    w.WriteLine(BootReport.Run(root, args.Contains("--events")).Body);
                return 0;
            }
            catch { return 1; }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string initial = args.FirstOrDefault() ?? BootInstall.NearGame(AppDomain.CurrentDomain.BaseDirectory);
        using (var window = new BootWindow(initial)) Application.Run(window);
        return 0;
    }
}
