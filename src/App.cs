// 버민타이드 2 한글 덧자막. 게임 파일, 게임 메모리, 게임 입력을 건드리지 않고 화면만 읽어 별도의 창에 한글을 띄운다.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Vermintide 2 Korean Overlay")]
[assembly: AssemblyProduct("Vermintide 2 Korean Overlay")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Paint2
{
    static readonly PrivateFontCollection fonts = new PrivateFontCollection(); static FontFamily body;
    static readonly Color Ink = Color.FromArgb(238, 226, 198), Gold = Color.FromArgb(214, 170, 92), Brass = Color.FromArgb(150, 112, 58);

    public static void Load(string dir)
    {
        string f = Path.Combine(dir, "SongMyung-Regular.ttf");
        if (File.Exists(f)) { fonts.AddFontFile(f); body = fonts.Families[0]; } else body = new FontFamily("Batang");
    }
    static StringFormat Fmt(bool center) { return new StringFormat(StringFormat.GenericTypographic) { Alignment = center ? StringAlignment.Center : StringAlignment.Near, LineAlignment = center ? StringAlignment.Center : StringAlignment.Near }; }

    static void Panel(Graphics g, RectangleF r, int alpha)
    {
        using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(alpha, 24, 17, 12), Color.FromArgb(alpha, 10, 8, 7), 90f)) g.FillRectangle(b, r);
        using (var p = new Pen(Color.FromArgb(Math.Min(255, alpha + 20), Brass))) { g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height); }
        using (var p = new Pen(Color.FromArgb(alpha / 3, Gold))) g.DrawRectangle(p, r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6);
    }
    static void Text(Graphics g, string s, float px, RectangleF r, Color c, bool center)
    {
        using (var path = new GraphicsPath()) using (var f = Fmt(center)) using (var pen = new Pen(Color.FromArgb(230, 0, 0, 0), Math.Max(2f, px / 8)) { LineJoin = LineJoin.Round }) using (var b = new SolidBrush(c))
        { path.AddString(s, body, 0, px, r, f); g.DrawPath(pen, path); g.FillPath(b, path); }
    }
    static SizeF Measure(Graphics g, string s, float px, float width)
    {
        using (var f = new Font(body, px, FontStyle.Regular, GraphicsUnit.Pixel)) using (var fm = Fmt(false)) return g.MeasureString(s, f, new SizeF(width, 4000), fm);
    }
    // 한글은 그냥 두면 글자 단위로 줄이 바뀐다. 띄어쓰기에서만 바꾼다.
    static string Wrap(Graphics g, string s, float px, float width)
    {
        var o = new StringBuilder();
        foreach (var para in s.Split('\n'))
        {
            string line = "";
            foreach (var w in para.Split(' '))
            {
                string t = line == "" ? w : line + " " + w;
                if (line != "" && Measure(g, t, px, 100000).Width > width - 2) { o.Append(line).Append('\n'); line = w; } else line = t;
            }
            o.Append(line).Append('\n');
        }
        return o.ToString().TrimEnd('\n');
    }
    static void Quality(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAlias; }

    // 자막 띠: 게임 자막 바로 위에 그린다
    public static void Subtitles(Graphics g, Size s, List<Block> l, Block goal, float scale, bool wide)
    {
        Quality(g); float px = s.Height / 1080f * 27 * scale, pad = px * 0.55f, w = s.Height * 16f / 9 * 0.52f, bottom = s.Height * (wide ? 0.815f : 0.648f); // 방패와 과열 표시 위
        if (goal != null)
        {
            // 목표 배너의 오른쪽. 배너 아래에는 우두머리 체력이 나온다
            float gp = px * 0.9f, x = s.Width / 2f + s.Height * 0.256f, o = Reader.ObjectiveArea(s).Top; var m = Measure(g, goal.Text, gp, Math.Max(200, s.Width - x - pad * 4));
            var r = new RectangleF(x, o, m.Width + pad * 2, m.Height + pad);
            Panel(g, r, 205); Text(g, goal.Text, gp, r, Gold, true);
        }
        if (l.Count == 0) return;
        var ts = l.Select(b => Wrap(g, Full(b), px, w)).ToList(); var hs = ts.Select(t => Measure(g, t, px, w + 40)).ToList(); float h = hs.Sum(x => x.Height) + pad * (1 + l.Count), y = bottom - h;
        float ww = hs.Max(x => x.Width) + 2; var p = new RectangleF((s.Width - ww) / 2 - pad * 1.4f, y, ww + pad * 2.8f, h);
        Panel(g, p, 205); y += pad;
        for (int i = 0; i < l.Count; i++)
        {
            var r = new RectangleF((s.Width - ww) / 2, y, ww + 40, hs[i].Height + 4);
            Text(g, ts[i], px, r, Ink, false);
            if (l[i].Speaker != null) Text(g, l[i].Speaker + ":", px, r, Gold, false);
            y += hs[i].Height + pad;
        }
    }
    static string Full(Block b) { return b.Speaker == null ? b.Text : b.Speaker + ": " + b.Text; }

    // 화면 전체 번역: 영어가 있던 자리를 한글로 덮는다
    public static void Whole(Graphics g, Size s, List<Block> l)
    {
        Quality(g); float u = s.Height / 1080f;
        foreach (var b in l.OrderBy(x => x.Box.Y))
        {
            float line = b.Box.Height / Math.Max(1, b.Lines), px = Math.Max(18 * u, Math.Min(line * 1.1f, 46 * u)), w = Math.Max(b.Box.Width, 60 * u) + 8 * u; string t = Wrap(g, b.Text, px, w); SizeF m = Measure(g, t, px, w + 40);
            while (m.Height > b.Box.Height + 8 * u && px > 18 * u) { px -= 1; t = Wrap(g, b.Text, px, w); m = Measure(g, t, px, w + 40); }
            w = Math.Max(w, m.Width);
            var r = new RectangleF(b.Box.X - 5 * u, b.Box.Y - 4 * u, w + 6 * u, Math.Max(b.Box.Height, m.Height) + 8 * u);
            bool one = b.Lines == 1 && m.Height < px * 1.6f;
            Panel(g, r, 255); Text(g, t, px, one ? r : new RectangleF(r.X + 5 * u, r.Y + 4 * u, w + 40, r.Height), Ink, one);
        }
    }
}

class Overlay : Form
{
    [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct RC { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RC r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref PT p);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref PT size, IntPtr src, ref PT sp, int key, ref BLEND b, int flags);

    readonly Reader reader; readonly string title; readonly NotifyIcon tray; readonly float scale; readonly Rectangle? board;
    volatile bool on = true, quit, whole, shot; bool wide; Rectangle win; string last = "";

    public Overlay(Reader r, string windowTitle, float textScale, bool second)
    {
        reader = r; title = windowTitle; scale = textScale;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Text = "버민타이드 2 한글 덧자막";
        if (second) { var o = Screen.AllScreens.FirstOrDefault(x => !x.Primary); if (o != null) board = o.Bounds; }
        var menu = new ContextMenuStrip(); menu.Items.Add("화면 전체 번역 (F9)", null, (a, b) => Shot()); menu.Items.Add("자막 켜기/끄기 (F10)", null, (a, b) => Toggle()); menu.Items.Add("끝내기", null, (a, b) => Close());
        tray = new NotifyIcon { Icon = SystemIcons.Application, Text = Text, Visible = true, ContextMenuStrip = menu };
        tray.ShowBalloonTip(4000, Text, "F9 화면 전체 번역, F10 자막 켜기/끄기. 끝내려면 이 아이콘을 오른쪽 단추로 누르세요.", ToolTipIcon.Info);
    }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x8 | 0x80 | 0x8000000; return p; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!RegisterHotKey(Handle, 1, 0x4000, (uint)Keys.F9) | !RegisterHotKey(Handle, 2, 0x4000, (uint)Keys.F10)) tray.ShowBalloonTip(4000, Text, "F9 또는 F10을 다른 프로그램이 쓰고 있습니다. 아이콘 메뉴를 쓰세요.", ToolTipIcon.Warning);
        new Thread(Loop) { IsBackground = true }.Start();
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { quit = true; UnregisterHotKey(Handle, 1); UnregisterHotKey(Handle, 2); tray.Dispose(); base.OnFormClosing(e); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x312) { if ((int)m.WParam == 1) Shot(); else Toggle(); } base.WndProc(ref m); }
    void Shot() { if (whole) { whole = false; last = ""; Clear(); } else shot = true; }
    void Toggle() { on = !on; last = ""; if (!on && !whole) Clear(); }

    bool Locate()
    {
        IntPtr h = IntPtr.Zero; RC r; var cls = new StringBuilder(64);
        // 스팀의 게임 화면 창(SDL_app)과 실행기(WPF)도 제목이 같으므로 뺀다
        do { h = FindWindowEx(IntPtr.Zero, h, null, title); cls.Clear(); if (h != IntPtr.Zero) GetClassName(h, cls, 64); } while (h != IntPtr.Zero && (cls.ToString() == "SDL_app" || cls.ToString().StartsWith("HwndWrapper"))); var p = new PT();
        if (h == IntPtr.Zero || IsIconic(h) || (board == null && GetForegroundWindow() != h)) return false;
        GetClientRect(h, out r); ClientToScreen(h, ref p); win = new Rectangle(p.X, p.Y, r.R, r.B); return r.R > 300 && r.B > 200;
    }
    static Bitmap Grab(Rectangle r) { var b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size); return b; }

    void Loop()
    {
        var held = new List<Tuple<Block, DateTime>>(); Tuple<Block, DateTime> goal = null;
        while (!quit)
        {
            try
            {
                if (!Locate()) { if (last != "") { last = ""; whole = false; Clear(); } shot = false; Thread.Sleep(500); continue; }
                if (shot)
                {
                    shot = false; if (board == null) { Clear(); Thread.Sleep(60); }
                    using (var b = Grab(win)) { var l = reader.Whole(b); whole = true; last = "whole"; Show(g => Paint2.Whole(g, win.Size, l)); }
                    continue;
                }
                if (whole || !on) { Thread.Sleep(80); continue; }
                var now = DateTime.UtcNow; bool w; Func<RectangleF, Bitmap> grab = f => { var r = Rectangle.Round(f); return Grab(new Rectangle(win.X + r.X, win.Y + r.Y, r.Width, r.Height)); };
                var found = reader.Subtitles(win.Size, grab, out w); var ob = reader.Objective(win.Size, grab); if (found.Count > 0) wide = w;
                // 한 번 못 읽었다고 깜빡이지 않게 잠시 붙들어 둔다
                held.RemoveAll(h => (now - h.Item2).TotalMilliseconds > 900 || found.Any(f => f.En == h.Item1.En)); held.AddRange(found.Select(f => Tuple.Create(f, now)));
                if (ob != null) goal = Tuple.Create(ob, now); else if (goal != null && (now - goal.Item2).TotalMilliseconds > 900) goal = null;
                var show = held.Select(h => h.Item1).OrderBy(x => x.Box.Y).ToList(); var go = goal == null ? null : goal.Item1;
                string sig = string.Join("|", show.Select(x => x.Speaker + x.Text)) + "#" + (go == null ? "" : go.Text);
                if (sig != last && !whole && !shot) { last = sig; Show(g => Paint2.Subtitles(g, win.Size, show, go, scale, wide)); }
                Thread.Sleep(180);
            }
            catch (Exception ex) { File.AppendAllText(Path.Combine(Program.Data, "error.log"), DateTime.Now + " " + ex + "\r\n"); Thread.Sleep(1000); }
        }
    }
    void Clear() { Show(g => { }); }
    void Show(Action<Graphics> draw)
    {
        if (quit || !IsHandleCreated || win.Width == 0) return;
        using (var b = new Bitmap(win.Width, win.Height, PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(b)) draw(g);
            BeginInvoke(new Action<Bitmap>(Push), b.Clone());
        }
    }
    void Push(Bitmap b)
    {
        using (b)
        {
            IntPtr s = GetDC(IntPtr.Zero), d = CreateCompatibleDC(s), h = b.GetHbitmap(Color.FromArgb(0)), o = SelectObject(d, h);
            var at = board ?? win; var p = new PT { X = at.X, Y = at.Y }; var z = new PT { X = b.Width, Y = b.Height }; var q = new PT(); var bl = new BLEND { Alpha = 255, Format = 1 };
            UpdateLayeredWindow(Handle, s, ref p, ref z, d, ref q, 0, ref bl, 2);
            SelectObject(d, o); DeleteObject(h); DeleteDC(d); ReleaseDC(IntPtr.Zero, s);
        }
    }
    public static void DpiAware() { SetProcessDPIAware(); }
}

static class Program
{
    public static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vermintide2KoreanOverlay");
    [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);

    static Matcher Load(string dir, StringBuilder log)
    {
        string game = GameText.FindGame(), mod = GameText.FindMod();
        if (game == null) throw new Exception("버민타이드 2가 설치된 폴더를 찾지 못했습니다.");
        var en = GameText.English(game); var ko = mod == null ? new Dictionary<uint, string>() : GameText.Korean(mod);
        log.AppendLine("게임 문장 " + en.Count + ", 창작마당 한글 " + ko.Count); GameText.Extra(Path.Combine(dir, "korean_extra.tsv"), ko, false); GameText.Extra(Path.Combine(dir, "korean_fix.tsv"), ko, true);
        var m = new Matcher(en, ko); log.AppendLine("한글 합계 " + ko.Count + ", 대조할 수 있는 문장 " + m.Count);
        if (mod == null) log.AppendLine("창작마당 한글패치(2430437198)가 없어 추가 번역만 씁니다.");
        return m;
    }

    [STAThread]
    static int Main(string[] a)
    {
        Overlay.DpiAware(); Directory.CreateDirectory(Data); string dir = AppDomain.CurrentDomain.BaseDirectory; var log = new StringBuilder(); Paint2.Load(dir);
        try
        {
            if (a.Length >= 3 && a[0] == "--image")
            {
                // 그림 파일로 시험: --image 입력 출력 [whole]
                AttachConsole(-1); var o = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true }; var r = new Reader(Load(dir, log)); o.Write(log); o.WriteLine("글자 인식 언어 " + r.Language);
                for (int i = 1; i + 1 < a.Length && a[i] != "whole" && a[i] != "raw"; i += 2)
                    using (var src = new Bitmap(a[i])) using (var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(b)) g.DrawImage(src, 0, 0, src.Width, src.Height); var w = System.Diagnostics.Stopwatch.StartNew(); List<Block> l; Block goal = null; bool wide = false; bool full = a.Contains("whole");
                        if (full) l = r.Whole(b); else { Func<RectangleF, Bitmap> cut = f => b.Clone(Rectangle.Round(f), b.PixelFormat); l = r.Subtitles(b.Size, cut, out wide); goal = r.Objective(b.Size, cut); }
                        if (a.Contains("raw")) foreach (var q in r.Read(b, new RectangleF(0, 0, b.Width, b.Height), 1.5f)) o.WriteLine("     [" + q.Text + "] " + Rectangle.Round(q.Box)); o.WriteLine("== " + Path.GetFileName(a[i]) + " " + w.ElapsedMilliseconds + "ms"); foreach (var x in l.Concat(goal == null ? new Block[0] : new[] { goal })) o.WriteLine("  {0:0.00} {1} | {2}{3}", x.Score, x.En.Replace("\n", "/"), x.Speaker == null ? "" : x.Speaker + ": ", x.Text.Replace("\n", "/"));
                        using (var g = Graphics.FromImage(b)) if (full) Paint2.Whole(g, b.Size, l); else Paint2.Subtitles(g, b.Size, l, goal, 1, wide);
                        b.Save(a[i + 1], ImageFormat.Png);
                    }
                return 0;
            }
            bool first; using (new Mutex(true, "Vermintide2KoreanOverlay", out first))
            {
                if (!first) { MessageBox.Show("이미 실행 중입니다. 작업 표시줄 오른쪽 아이콘을 확인하세요."); return 1; }
                int t = Array.IndexOf(a, "--window"), z = Array.IndexOf(a, "--size"); float size = 1; if (z >= 0) float.TryParse(a[z + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out size);
                Application.EnableVisualStyles(); var m = Load(dir, log); File.WriteAllText(Path.Combine(Data, "last.log"), log.ToString(), Encoding.UTF8);
                Application.Run(new Overlay(new Reader(m), t >= 0 ? a[t + 1] : "Warhammer: Vermintide 2", size, a.Contains("--second"))); return 0;
            }
        }
        catch (Exception ex) { File.AppendAllText(Path.Combine(Data, "error.log"), DateTime.Now + " " + ex + "\r\n"); if (a.Length > 0 && a[0] == "--image") Console.Error.WriteLine(ex); else MessageBox.Show(ex.Message, "버민타이드 2 한글 덧자막"); return 1; }
    }
}
