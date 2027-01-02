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
[assembly: AssemblyVersion("1.2.0.0")]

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

    static void Panel(Graphics g, RectangleF r, int alpha, bool frame)
    {
        using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(alpha, 24, 17, 12), Color.FromArgb(alpha, 10, 8, 7), 90f)) g.FillRectangle(b, r);
        if (!frame) return;
        using (var p = new Pen(Color.FromArgb(Math.Min(255, alpha + 20), Brass))) { g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height); }
        using (var p = new Pen(Color.FromArgb(alpha / 3, Gold))) g.DrawRectangle(p, r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6);
    }
    static void Text(Graphics g, string s, float px, RectangleF r, Color c, bool center)
    {
        using (var path = new GraphicsPath()) using (var f = Fmt(center)) using (var pen = new Pen(Color.FromArgb(230, 0, 0, 0), Math.Max(2f, px / 8)) { LineJoin = LineJoin.Round }) using (var b = new SolidBrush(c))
        { path.AddString(s, body, 0, px, r, f); g.DrawPath(pen, path); g.FillPath(b, path); }
    }
    public static SizeF Measure(Graphics g, string s, float px, float width)
    {
        using (var f = new Font(body, px, FontStyle.Regular, GraphicsUnit.Pixel)) using (var fm = Fmt(false)) return g.MeasureString(s, f, new SizeF(width, 4000), fm);
    }
    // 한글은 그냥 두면 글자 단위로 줄이 바뀐다. 띄어쓰기에서만 바꾼다.
    public static string Wrap(Graphics g, string s, float px, float width)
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
    public static void Quality(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAlias; }

    // 영어 자막과 목표가 있던 자리를 그대로 덮는다
    public static void Subtitles(Graphics g, Size s, List<Block> l, Block goal, float scale, bool wide)
    {
        Quality(g); float u = Reader.Base(s) / 1080f, px = (wide ? 30 : 25) * u * scale, pad = 7 * u;
        if (goal != null)
        {
            var m = Measure(g, goal.Text, px, s.Width); float cx = s.Width / 2f, cy = goal.Box.Y + goal.Box.Height / 2;
            float gw = Math.Max(m.Width, 2 * Math.Max(cx - goal.Box.X, goal.Box.Right - cx)) + pad * 4, gh = Math.Max(goal.Box.Height + pad, 34 * u);
            var r = new RectangleF(cx - gw / 2, cy - gh / 2, gw, gh); Panel(g, r, 255, false); Text(g, goal.Text, px, r, Ink, true);
        }
        foreach (var p in Place(g, s, l, scale, wide))
        {
            foreach (var r in p.Cover) using (var br = new SolidBrush(Color.FromArgb(255, 15, 12, 10))) g.FillRectangle(br, r);
            for (int i = 0; i < p.Lines.Length; i++) Text(g, p.Lines[i], p.Px, new RectangleF(p.At[i].X, p.At[i].Y, 4000, 200), Ink, false);
            if (p.Name != "") Text(g, p.Name + ":", p.Px, new RectangleF(p.At[0].X, p.At[0].Y, 4000, 200), Gold, false);
        }
    }

    // 임무 설명은 영어가 흘러가는 자리에 번역 전문을 멈춰 두고 보여 준다. 흐르지 않으므로 제 속도로 읽을 수 있다
    // 떠 있는 한글의 오른쪽 아래에 붙는 작은 닫기 안내
    public static void Close(Graphics g, Size s, RectangleF by)
    {
        Quality(g); float u = Reader.Base(s) / 1080f, px = 19 * u, h = 30 * u, pad = 10 * u, k = Measure(g, "F6", px, 9999).Width + 7 * u, w = pad * 2 + k + Measure(g, "닫기", px, 9999).Width;
        float x = Math.Max(0, Math.Min(s.Width - w, by.Right - w)), y = by.Bottom + 6 * u; if (y + h > s.Height) y = by.Y - h - 6 * u;
        Panel(g, new RectangleF(x, y, w, h), 200, false); Text(g, "F6", px, new RectangleF(x + pad, y + (h - px * 1.25f) / 2, w, h), Gold, false); Text(g, "닫기", px, new RectangleF(x + pad + k, y + (h - px * 1.25f) / 2, w, h), Ink, false);
    }
    public static void Story(Graphics g, Size s, Block story, Block tip, float scale)
    {
        Quality(g); float u = Reader.Base(s) / 1080f, cx = s.Width / 2f, top = (s.Height - Reader.Base(s)) / 2f;
        if (story != null)
        {
            float px = 30 * u * scale, pitch; string[] t; while (true) { t = Wrap(g, story.Text.Replace("\n", " "), px, 860 * u).Split('\n'); pitch = px * 1.42f; if (pitch * t.Length <= 300 * u || px < 21 * u) break; px -= u; }
            float h = Math.Max(244 * u, pitch * t.Length + 40 * u), cy = top + 643 * u; var r = new RectangleF(cx - 460 * u, cy - h / 2, 920 * u, h); Panel(g, r, 255, true); Close(g, s, r);
            for (int i = 0; i < t.Length; i++) Text(g, t[i], px, new RectangleF(r.X, cy + pitch * (i - (t.Length - 1) / 2f) - pitch / 2, r.Width, pitch), Ink, true);
        }
        if (tip != null)
        {
            float px = 25 * u * scale, full = 1800 * u; while (px > 16 * u && Measure(g, tip.Text, px, 99999).Width > full) px -= 0.5f * u; float w = Math.Max(tip.Box.Width + 40 * u, Measure(g, tip.Text, px, 99999).Width + 20 * u), cy = tip.Box.Y + tip.Box.Height / 2, h = Math.Max(tip.Box.Height + 10 * u, px * 1.5f);
            using (var br = new SolidBrush(Color.Black)) g.FillRectangle(br, cx - w / 2, cy - h / 2, w, h); Text(g, tip.Text, px, new RectangleF(cx - w / 2, cy - h / 2, w, h), Ink, true);
        }
    }

    public class Spot { public string Name; public string[] Lines; public PointF[] At; public float Px; public List<RectangleF> Cover = new List<RectangleF>(); }

    // 한글은 영어가 쓰던 줄 수와 자리를 넘지 않는다. 넘치면 글자를 줄이고, 그래도 넘치면 이름을 짧게 쓴다.
    // 가리는 곳은 영어가 있던 줄과 한글이 놓이는 줄뿐이다. 대사 사이와 줄 끝의 빈 곳은 게임 화면을 그대로 둔다.
    public static List<Spot> Place(Graphics g, Size s, List<Block> l, float scale, bool wide)
    {
        float u = Reader.Base(s) / 1080f, max = (wide ? 28 : 22) * u * scale, min = Math.Min(max, (wide ? 22 : 18) * u * scale), full = (wide ? 1400 : 850) * u, limit = float.MaxValue; var res = new List<Spot>();
        foreach (var b in l.OrderByDescending(x => x.Box.Bottom))
        {
            var rows = b.Rows.Count > 0 ? b.Rows.OrderBy(r => r.Y).ToList() : new List<RectangleF> { b.Box }; int n = rows.Count; bool center = wide && string.IsNullOrEmpty(b.Speaker);
            float left = rows.Min(r => r.X), w = rows.Max(r => r.Right) - left, px = max; string name = b.Speaker ?? "", text = b.Text.Replace("\n", " "); string[] t = null;
            Func<string, float, float, string[]> wrap = (who, size, width) => Wrap(g, (who == "" ? "" : who + ": ") + text, size, width).Split('\n');
            // 1) 영어 폭 안에서, 2) 자막 폭 안에서 줄 수를 지키는 가장 큰 글자를 찾는다. 한 줄짜리는 오른쪽으로 조금 길어지는 편이 작아지는 것보다 낫다
            var tries = new List<Tuple<string, float, float>>();
            foreach (var who in new[] { name, Short(name) }.Distinct())
            {
                for (float q = max; q >= min + (max - min) / 2; q -= 0.5f * u) tries.Add(Tuple.Create(who, q, w));
                for (float q = max; q >= min; q -= 0.5f * u) tries.Add(Tuple.Create(who, q, Math.Max(w, full)));
            }
            foreach (var c in tries) { t = wrap(c.Item1, c.Item2, c.Item3); name = c.Item1; px = c.Item2; if (t.Length <= n) break; }
            float pitch = n > 1 ? (rows[n - 1].Y - rows[0].Y) / (n - 1) : 29 * u * (wide ? 1.25f : 1); pitch = Math.Max(px * 1.18f, Math.Min(pitch, 40 * u));
            // 줄마다 영어 줄의 가운데 높이에 맞춘다. 줄이 모자라면 위로 늘리고, 아래 대사를 덮지 않게 한다
            float first = rows[0].Y + rows[0].Height / 2; if (t.Length > n) first = rows[n - 1].Y + rows[n - 1].Height / 2 - pitch * (t.Length - 1);
            float last = first + pitch * (t.Length - 1) + pitch / 2; if (last > limit && t.Length > n) first -= last - limit;
            var spot = new Spot { Name = name, Lines = t, Px = px, At = new PointF[t.Length] }; float pad = 6 * u;
            // 줄이 바뀐 영어는 마지막 줄만 빼고 폭 끝까지 차 있다. 끝 낱말을 못 읽었어도 남지 않게 덮는다
            if (!center) for (int i = 0; i < n - 1; i++) rows[i] = new RectangleF(rows[i].X, rows[i].Y, Math.Max(rows[i].Width, full), rows[i].Height);
            foreach (var r in rows) spot.Cover.Add(new RectangleF(r.X - pad, r.Y + r.Height / 2 - Math.Max(r.Height + 4 * u, pitch) / 2, r.Width + pad * 2, Math.Max(r.Height + 4 * u, pitch)));
            for (int i = 0; i < t.Length; i++)
            {
                var m = Measure(g, t[i], px, 100000); float mid = i < n && t.Length <= n ? rows[i].Y + rows[i].Height / 2 : first + pitch * i, x = center ? rows.Average(r => r.X + r.Width / 2) - m.Width / 2 : left;
                spot.At[i] = new PointF(x, mid - m.Height / 2); spot.Cover.Add(new RectangleF(x - pad, mid - pitch / 2, m.Width + pad * 2, pitch));
            }
            limit = spot.Cover.Min(r => r.Y); res.Add(spot);
        }
        return res;
    }
    static string Short(string name) { int i = name.IndexOf(' '); return i < 0 ? name : name.EndsWith("솔츠파이어") ? "솔츠파이어" : name.Substring(0, i); }
    // 단축키와 지금 상태를 적은 판. 방금 누른 줄은 밝게 표시한다
    public static Bitmap Keys(int height, bool screen, bool subs, int pressed) // pressed: 0 제목 화면, -1 임무 설명, 나머지는 방금 누른 키
    {
        float u = height / 1080f, px = 21 * u, line = 36 * u, pad = 16 * u, key = 54 * u, state = 78 * u; Color off = Color.FromArgb(150, 142, 130), lit = Color.FromArgb(150, 214, 96);
        var rows = new[] { new[] { "F9", "스킬 설명 볼 때", screen ? "ON" : "OFF" }, new[] { "F8", "잘 안 되면 다시 번역", pressed == 8 ? "실행" : "" }, new[] { "F7", "대사 자막", subs ? "ON" : "OFF" }, new[] { "F6", "떠 있는 한글 닫기", pressed == 6 ? "실행" : "" } }; int[] id = { 9, 8, 7, 6 };
        float w = pad * 2 + key + 190 * u + state, head = pressed == 0 ? 66 * u : 0, h = line * rows.Length + pad + head; var b = new Bitmap((int)w, (int)h, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(b))
        {
            Quality(g); Panel(g, new RectangleF(0, 0, w, h), 215, false);
            if (head > 0)
            {
                Text(g, "한글패치 적용됨", px * 1.1f, new RectangleF(pad, pad * 0.6f, w, line), lit, false); Text(g, "대사 자막과 스킬 설명 보기용", px * 0.86f, new RectangleF(pad, pad * 0.6f + 29 * u, w, line), Ink, false);
                using (var br = new SolidBrush(Color.FromArgb(120, Brass))) g.FillRectangle(br, pad, head + 2 * u, w - pad * 2, Math.Max(1, u)); g.TranslateTransform(0, head);
            }
            for (int i = 0; i < rows.Length; i++)
            {
                float y = pad / 2 + line * i, ty = y + (line - px * 1.25f) / 2; if (id[i] == pressed) using (var br = new SolidBrush(Color.FromArgb(70, Gold))) g.FillRectangle(br, 0, y, w, line);
                Text(g, rows[i][0], px, new RectangleF(pad, ty, w, line), Gold, false); Text(g, rows[i][1], px, new RectangleF(pad + key, ty, w, line), Ink, false);
                var m = Measure(g, rows[i][2], px, 9999); Text(g, rows[i][2], px, new RectangleF(w - pad - m.Width, ty, w, line), rows[i][2] == "ON" || rows[i][2] == "실행" ? lit : off, false);
            }
        }
        return b;
    }
    // 장비와 탤런트 창의 맨 위 빈 자리에 놓는 한 줄 안내
    public static Bitmap Hint(int height, bool screen)
    {
        float u = height / 1080f, px = 21 * u, x = 14 * u, h = 36 * u; var t = screen ? new[] { "F8", "다시 번역", "F9", "끄기" } : new[] { "F9", "한글로 보기" };
        using (var one = new Bitmap(1, 1)) using (var m = Graphics.FromImage(one))
        {
            Quality(m); var at = new float[t.Length]; for (int i = 0; i < t.Length; i++) { at[i] = x; x += Measure(m, t[i], px, 9999).Width + (i % 2 == 0 ? 8 : 22) * u; }
            var b = new Bitmap((int)(x - 8 * u), (int)h, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b)) { Quality(g); Panel(g, new RectangleF(0, 0, b.Width, h), 170, false); for (int i = 0; i < t.Length; i++) Text(g, t[i], px, new RectangleF(at[i], (h - px * 1.25f) / 2, 9999, h), i % 2 == 0 ? Gold : Ink, false); }
            return b;
        }
    }
    // PACTSWORN 탭과 가방 그림 사이
    public static Point HintAt(Size win, Size hint) { float u = Reader.Base(win) / 1080f; return new Point((int)(win.Width / 2 + 490 * u - hint.Width / 2), (int)(8 * u)); }
    static string Full(Block b) { return string.IsNullOrEmpty(b.Speaker) ? b.Text : b.Speaker + ": " + b.Text; }

    // 화면 전체 번역의 글 한 덩이. 원래 글자의 자리, 정렬, 색을 따른다
    public static void Label(Graphics g, Item i, Color c, float u, int screen)
    {
        var t = i.Tight; float px = i.Px, w; string s; SizeF m; bool one = i.B.Rows.Count == 1;
        for (; ; px -= Math.Max(0.5f, px * 0.03f))
        {
            if (one) { s = i.B.Text.Replace("\n", " "); m = Measure(g, s, px, 100000); w = Math.Max(t.Width * 1.06f, t.Width + 6 * u); if (m.Width <= w || px <= Math.Max(14 * u, i.Px * 0.72f)) break; }
            else { w = t.Width + 4 * u; s = Wrap(g, i.B.Text, px, w); m = Measure(g, s, px, w + 60); if (m.Height <= t.Height * 1.08f || px <= Math.Max(14 * u, i.Px * 0.72f)) break; }
        }
        float x = i.Align < 0 ? t.X : i.Align > 0 ? t.Right - m.Width : t.X + t.Width / 2 - m.Width / 2, y = one ? t.Y + t.Height / 2 - m.Height / 2 : t.Y - px * 0.12f;
        x = Math.Max(2, Math.Min(x, screen - m.Width - 2));
        int light = Math.Max(c.R, Math.Max(c.G, c.B)); if (light > 90 && light < 150) c = Color.FromArgb(c.R * 150 / light, c.G * 150 / light, c.B * 150 / light);
        using (var path = new GraphicsPath()) using (var f = new StringFormat(StringFormat.GenericTypographic) { Alignment = one || i.Align < 0 ? StringAlignment.Near : StringAlignment.Center })
        {
            path.AddString(s, body, 0, px, new RectangleF(x, y, m.Width + (i.Align < 0 || one ? 60 : 0), m.Height + 40), f);
            if (light > 90) using (var sh = (GraphicsPath)path.Clone()) using (var mv = new Matrix()) using (var pen = new Pen(Color.FromArgb(110, 0, 0, 0), 2.4f * u) { LineJoin = LineJoin.Round }) using (var d = new SolidBrush(Color.FromArgb(200, 0, 0, 0))) { g.DrawPath(pen, path); mv.Translate(1.4f * u, 1.6f * u); sh.Transform(mv); g.FillPath(d, sh); }
            using (var br = new SolidBrush(c)) g.FillPath(br, path);
        }
    }
}

// 같은 대사가 떠 있는 동안 자리와 크기를 붙들어 둔다. 배경이 움직이면 읽을 때마다 줄의 자리와 폭이 조금씩 달라져, 그대로 쓰면 한글이 울렁인다
class Steady
{
    class Kept { public Block B; public DateTime Seen; public int Other, Raw; public float At; public bool Shown; public string Name; }
    readonly List<Kept> kept = new List<Kept>();
    static float Low(Block b) { var r = b.Rows.Count > 0 ? b.Rows.OrderBy(x => x.Y).Last() : b.Box; return r.Y + r.Height / 2; }
    static float Wide(Block b) { return b.Rows.Count > 0 ? b.Rows.Max(r => r.Right) - b.Rows.Min(r => r.X) : b.Box.Width; }
    static int Raw(Block b) { return b.RowText.Sum(t => t.Length); }
    static bool Ended(Block b) { return b.RowText.Count > 0 && System.Text.RegularExpressions.Regex.IsMatch(b.RowText[b.RowText.Count - 1].TrimEnd(), "[.!?…\"'”’)]$"); }
    public List<Block> Fix(List<Block> found, float u, DateTime now)
    {
        kept.RemoveAll(k => (now - k.Seen).TotalMilliseconds > 1500); var used = new HashSet<Kept>(); var res = new List<Block>(); bool fresh = found.Any(f => !kept.Any(x => x.B.En == f.En && x.B.Text == f.Text));
        foreach (var f in found)
        {
            var k = kept.Where(x => !used.Contains(x) && x.B.En == f.En && x.B.Text == f.Text).OrderBy(x => Math.Abs(Low(x.B) - Low(f))).FirstOrDefault();
            // 글자가 차례로 나오는 중이면 덜 나온 문장이 다른 대사로 보일 수 있다. 문장이 끝났거나 두 번 이어 같은 길이로 읽혀야 보여 준다
            if (k == null) { k = new Kept { B = f, At = Low(f), Shown = Ended(f) }; kept.Add(k); }
            else if (!k.Shown) { k.Shown = Ended(f) || Math.Abs(Raw(f) - k.Raw) <= 1; k.B = f; }
            else
            {
                // 덜 읽힌 줄은 무시한다. 줄이 더 있거나 더 길게 두 번 이어 읽히면 처음 것이 모자랐던 것이다
                bool more = f.Rows.Count > k.B.Rows.Count || (f.Rows.Count == k.B.Rows.Count && Wide(f) > Wide(k.B) + 14 * u); k.Other = more ? k.Other + 1 : 0;
                if (k.Other >= 2) { k.B = f; k.Other = 0; }
                else if (f.Rows.Count == k.B.Rows.Count)
                {
                    // 새 대사에 밀려 올라간 것이면 모양은 그대로 두고 높이만 옮긴다
                    // 움직이는 동안 따라다니면 울렁이므로 멈춘 뒤 한 번에 옮긴다. 새 대사가 나온 순간에는 서로 겹치지 않게 모두 함께 옮긴다
                    float d = Low(f) - Low(k.B); bool rest = Math.Abs(Low(f) - k.At) < 4 * u || fresh; if (Math.Abs(d) > 9 * u && rest) k.B = new Block { Speaker = k.B.Speaker, Text = k.B.Text, En = k.B.En, Lines = k.B.Lines, Score = k.B.Score, Risky = k.B.Risky, RowText = k.B.RowText, Box = new RectangleF(k.B.Box.X, k.B.Box.Y + d, k.B.Box.Width, k.B.Box.Height), Rows = k.B.Rows.Select(r => new RectangleF(r.X, r.Y + d, r.Width, r.Height)).ToList() };
                }
            }
            // 이름을 한 번 읽었으면 다음에 못 읽어도 지우지 않는다
            if (string.IsNullOrEmpty(k.B.Speaker) && !string.IsNullOrEmpty(f.Speaker)) k.B.Speaker = f.Speaker; if (!string.IsNullOrEmpty(k.B.Speaker)) k.Name = k.B.Speaker; else if (k.Name != null && k.B.Speaker != null) k.B.Speaker = k.Name;
            k.Seen = now; k.Raw = Raw(f); k.At = Low(f); used.Add(k); if (k.Shown) res.Add(k.B);
        }
        return res;
    }
}

// 클릭이 통과하고 앞으로 나서지 않는 투명 창
class Glass : Form
{
    [StructLayout(LayoutKind.Sequential)] protected struct PT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref PT size, IntPtr src, ref PT sp, int key, ref BLEND b, int flags);
    public Glass() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x8 | 0x80 | 0x8000000; return p; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    public void Paste(Bitmap b, Point at)
    {
        IntPtr s = GetDC(IntPtr.Zero), d = CreateCompatibleDC(s), h = b.GetHbitmap(Color.FromArgb(0)), o = SelectObject(d, h);
        var p = new PT { X = at.X, Y = at.Y }; var z = new PT { X = b.Width, Y = b.Height }; var q = new PT(); var bl = new BLEND { Alpha = 255, Format = 1 };
        UpdateLayeredWindow(Handle, s, ref p, ref z, d, ref q, 0, ref bl, 2);
        SelectObject(d, o); DeleteObject(h); DeleteDC(d); ReleaseDC(IntPtr.Zero, s);
    }
}

// 오른쪽 위의 상태판. 화면을 읽는 일과 따로 돌아 키를 누르면 바로 뜬다
class Badge : Glass
{
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer(); string shown = "";
    public Badge() { Text = "버민타이드 2 한글 덧자막 상태"; timer.Tick += (a, b) => Away(); }
    public void Pop(Rectangle win, bool screen, bool subs, int pressed, int ms)
    {
        if (pressed <= 0 && shown != "" && !shown.EndsWith("|0") && !shown.EndsWith("|-1")) return; // 방금 누른 키의 표시를 제목 화면 안내가 덮지 않게 한다
        timer.Stop(); timer.Interval = ms; timer.Start(); string now = win + "|" + screen + subs + "|" + pressed; if (now == shown) return; shown = now;
        using (var b = Paint2.Keys(Reader.Base(win.Size), screen, subs, pressed)) { int m = Reader.Base(win.Size) / 30; Paste(b, new Point(win.Right - b.Width - m, win.Y + m)); } if (!Visible) Show();
    }
    public void Away() { timer.Stop(); if (shown == "") return; shown = ""; Hide(); }
}

// 장비와 탤런트 창에서만 보이는 한 줄 안내
class Tip : Glass
{
    string shown = "";
    public Tip() { Text = "버민타이드 2 한글 덧자막 안내"; }
    public void Set(Rectangle win, bool want, bool screen)
    {
        string now = want ? win + "|" + screen : ""; if (now == shown) return; shown = now; if (!want) { Hide(); return; }
        using (var b = Paint2.Hint(Reader.Base(win.Size), screen)) { var p = Paint2.HintAt(win.Size, b.Size); Paste(b, new Point(win.X + p.X, win.Y + p.Y)); } if (!Visible) Show();
    }
}

class Overlay : Glass
{
    [StructLayout(LayoutKind.Sequential)] struct RC { public int L, T, R, B; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RC r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref PT p);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    readonly Reader reader; readonly string title; readonly NotifyIcon tray; readonly float scale; readonly Rectangle? board;
    volatile bool on = true, quit, whole, shot, again; bool wide; Rectangle win; IntPtr hwnd; Capture cap; Scene scene; string last = "";

    public Overlay(Reader r, string windowTitle, float textScale, bool second)
    {
        reader = r; title = windowTitle; scale = textScale;
        Text = "버민타이드 2 한글 덧자막";
        if (second) { var o = Screen.AllScreens.FirstOrDefault(x => !x.Primary); if (o != null) board = o.Bounds; }
        var menu = new ContextMenuStrip(); menu.Items.Add("스킬 설명 번역 켜기/끄기 (F9)", null, (a, b) => Shot()); menu.Items.Add("다시 번역 (F8)", null, (a, b) => Again()); menu.Items.Add("자막 켜기/끄기 (F7)", null, (a, b) => Toggle()); menu.Items.Add("떠 있는 한글 닫기 (F6)", null, (a, b) => Dismiss()); menu.Items.Add("끝내기", null, (a, b) => { Program.Bye(); Close(); });
        tray = new NotifyIcon { Icon = SystemIcons.Application, Text = Text, Visible = true, ContextMenuStrip = menu };
    }
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        new Thread(Loop) { IsBackground = true }.Start(); new Thread(Guard) { IsBackground = true }.Start();
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { quit = true; Hook(false); tray.Dispose(); base.OnFormClosing(e); }
    readonly Badge badge = new Badge(); readonly Tip tip = new Tip(); bool keys, warned;
    // 게임이 앞에 있을 때만 키를 잡는다. 다른 프로그램에서는 원래대로 듣는다. F10은 게임이 매칭 취소에 쓰므로 건드리지 않는다
    void Hook(bool want)
    {
        if (keys == want) return; keys = want;
        if (!want) { for (int i = 1; i <= 3; i++) UnregisterHotKey(Handle, i); HookClose(false); badge.Away(); tip.Set(win, false, false); return; }
        bool ok = RegisterHotKey(Handle, 1, 0x4000, (uint)Keys.F9) & RegisterHotKey(Handle, 2, 0x4000, (uint)Keys.F7) & RegisterHotKey(Handle, 3, 0x4000, (uint)Keys.F8);
        if (!ok && !warned) { warned = true; tray.ShowBalloonTip(4000, Text, "F7, F8, F9 가운데 하나를 다른 프로그램이 쓰고 있습니다. 아이콘 메뉴를 쓰세요.", ToolTipIcon.Warning); }
    }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x312) { int k = (int)m.WParam; if (k == 1) Shot(); else if (k == 2) Toggle(); else if (k == 4) Dismiss(); else Again(); } base.WndProc(ref m); }
    // F6은 게임 화면에 한글이 떠 있을 때만 잡는다
    bool closing; void HookClose(bool want) { want &= keys; if (closing == want) return; closing = want; if (want) RegisterHotKey(Handle, 4, 0x4000, (uint)Keys.F6); else UnregisterHotKey(Handle, 4); }
    // F6: 지금 떠 있는 한글만 닫는다. 같은 글은 화면에서 사라졌다가 다시 나올 때까지 띄우지 않고, 새 글은 그대로 나온다
    volatile bool dismiss; void Dismiss() { dismiss = true; shot = false; whole = false; last = ""; Clear(); State(6, 1500); }
    // 방금 누른 키의 상태판이 떠 있는 동안에는 겹치지 않게 비켜 준다
    void Guide(bool want) { tip.Set(board ?? win, want && keys && !badge.Visible, whole || shot); }
    void State(int pressed, int ms) { tip.Set(win, false, false); if (win.Width > 0) badge.Pop(board ?? win, whole || shot, on, pressed, ms); }
    void Shot() { if (whole || shot) { shot = false; whole = false; last = ""; Clear(); } else shot = true; State(9, 2500); }
    void Toggle() { on = !on; last = ""; if (!on && !whole) Clear(); State(7, 2500); }
    // F8 하나만 눌러도 번역된 화면이 나오게, 꺼져 있으면 화면 번역도 함께 켠다
    void Again() { if (!whole) shot = true; again = true; State(8, 2500); }

    IntPtr FindGame()
    {
        IntPtr h = IntPtr.Zero; var cls = new StringBuilder(64);
        // 스팀의 게임 화면 창(SDL_app)과 실행기(WPF), 안티치트가 게임보다 먼저 띄우는 그림 창도 제목이 같으므로 뺀다
        do { h = FindWindowEx(IntPtr.Zero, h, null, title); cls.Clear(); if (h != IntPtr.Zero) GetClassName(h, cls, 64); } while (h != IntPtr.Zero && (cls.ToString() == "SDL_app" || cls.ToString().StartsWith("HwndWrapper") || Splash(h)));
        return h;
    }
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    // 안티치트 시작 프로그램의 창인가. 창마다 한 번만 알아본다. 창 번호는 다시 쓰일 수 있으므로 프로그램 번호까지 견준다
    IntPtr askedFor; int askedPid; bool askedSplash; readonly object asking = new object();
    bool Splash(IntPtr h)
    {
        int pid; GetWindowThreadProcessId(h, out pid);
        lock (asking)
        {
            if (h == askedFor && pid == askedPid) return askedSplash; bool yes = false;
            try { using (var p = System.Diagnostics.Process.GetProcessById(pid)) yes = p.ProcessName.StartsWith("start_protected_game", StringComparison.OrdinalIgnoreCase) || p.ProcessName.StartsWith("EasyAntiCheat", StringComparison.OrdinalIgnoreCase); } catch (ArgumentException) { } catch (InvalidOperationException) { }
            askedFor = h; askedPid = pid; return askedSplash = yes;
        }
    }

    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    // PLAY를 누르는 실행기 창이 떠 있는가
    bool Lobby()
    {
        IntPtr h = IntPtr.Zero; var cls = new StringBuilder(64);
        while ((h = FindWindowEx(IntPtr.Zero, h, null, title)) != IntPtr.Zero) { cls.Clear(); GetClassName(h, cls, 64); if (cls.ToString().StartsWith("HwndWrapper") && IsWindowVisible(h)) return true; }
        return false;
    }

    // 게임 창이 한 번 나타났다가(또는 Steam이 켠 실행기가 끝나고) 5분 동안 없으면 스스로 끝낸다. 실행기에 머무는 동안은 세지 않는다
    // Steam이 켰으면 덧자막이 남아 있는 동안 Steam이 게임을 실행 중으로 본다. 그래서 게임과 실행기가 모두 끝나면 10초 뒤에 끝낸다
    // PLAY를 누르고 창이 뜨기 전에는 창 대신 안티치트나 게임 프로그램이 돌고 있으므로 이름으로 살핀다. 게임을 아직 못 봤으면 실행기가 업데이트로 다시 켜지는 중일 수 있어 30초를 준다
    static readonly HashSet<string> crew = new HashSet<string>(new[] { "Launcher", "start_protected_game", "EasyAntiCheat_EOS_Setup", "EasyAntiCheat_Setup", "vermintide2", "vermintide2_dx12" }, StringComparer.OrdinalIgnoreCase);
    static bool Crew()
    {
        bool any = false; foreach (var p in System.Diagnostics.Process.GetProcesses()) using (p) try { any |= crew.Contains(p.ProcessName); } catch (InvalidOperationException) { }
        return any;
    }
    public void Watch(System.Diagnostics.Process game)
    {
        new Thread(() =>
        {
            bool seen = false; int gone = 0, over = 0;
            while (!quit && gone < 300 && over < (seen ? 10 : 30))
            {
                bool here = FindGame() != IntPtr.Zero, lobby = !here && Lobby(); if (here) seen = true;
                if (here || lobby) gone = 0; else if (seen || (game != null && game.HasExited)) gone++;
                over = game != null && !here && !lobby && game.HasExited && !Crew() ? over + 1 : 0;
                Thread.Sleep(1000);
            }
            if (!quit) try { BeginInvoke(new Action(Close)); } catch (InvalidOperationException) { }
        }) { IsBackground = true }.Start();
    }

    bool Locate()
    {
        IntPtr h = FindGame(); RC r; var p = new PT();
        if (h == IntPtr.Zero || IsIconic(h) || (board == null && GetForegroundWindow() != h)) return false;
        GetClientRect(h, out r); ClientToScreen(h, ref p); hwnd = h; win = new Rectangle(p.X, p.Y, r.R, r.B); return r.R > 300 && r.B > 200;
    }
    [StructLayout(LayoutKind.Sequential)] struct RC2 { public int L, T, R, B; }
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RC2 r, int n);
    // 게임 화면(테두리와 제목 줄을 뺀 부분) 한 장. 위의 방법이 안 되면 아래로 내려간다. 마지막 것만 깜빡인다
    //  0 창 캡처  1 창 그림 복사(PrintWindow)  2 덧자막을 캡처에서 빼고 화면 읽기  3 덧자막을 잠깐 지우고 화면 읽기
    Bitmap Frame()
    {
        // 창 캡처는 창이 막 뜨거나 바뀌는 순간에 실패할 수 있다. 몇 번 더 해 보고, 윈도우가 창을 내주지 않는 것이면 30초마다 계속 해 본다
        if (hwnd != capFor) { capFor = hwnd; capFails = 0; capNext = DateTime.MinValue; capNulls = 0; refused = false; printBad = false; strikes = 0; oldDots = oldScreen = null; }
        if (force <= 0 && (capFails < 6 || refused) && DateTime.UtcNow >= capNext)
            try
            {
                var f = Window(); if (f != null && Broken(f)) { f.Dispose(); throw new Exception("창 캡처가 " + fault + " 그림을 줍니다."); }
                if (f != null) { capNulls = 0; if ((DateTime.UtcNow - capNext).TotalSeconds > 60) capFails = 0; Use(0); return f; }
                if (++capNulls < (way > 0 ? 1 : 4)) return null;
                throw new Exception("창 캡처가 그림을 주지 않습니다.");
            }
            catch (Exception ex)
            {
                if (cap != null) cap.Dispose(); cap = null; capNulls = 0; capFails++; capNext = DateTime.UtcNow.AddSeconds(Math.Min(30, 3 * capFails)); if (capFails <= 6 || capFails % 20 == 0 || ex.Message != capWhy) Note("창 캡처 실패 " + capFails + "번째. " + ex); capWhy = ex.Message;
            }
        if (force <= 1 && !printBad) { var f = Print(); if (f != null) { Use(1); return f; } }
        if (board != null) { Use(2); return Grab(win); } // 덧자막이 다른 모니터에 있으면 가리지 않는다
        if (force <= 2 && Unseen()) { Use(2); return Grab(win); }
        Use(3); if (last != "") { Clear(); Thread.Sleep(50); last = ""; }
        return Grab(win);
    }
    static readonly int force = Array.IndexOf(new[] { "", "print", "hide", "erase" }, Environment.GetEnvironmentVariable("VT2KO_CAPTURE") ?? ""); // 시험용
    static readonly string[] ways = { "창 캡처", "창 그림 복사", "덧자막을 빼고 화면 읽기", "덧자막을 지우고 화면 읽기(깜빡임)" };
    IntPtr capFor; int capFails, capNulls, strikes, way = -1, unseen; DateTime capNext, compared; bool printBad, refused; byte[] oldDots, oldScreen; string fault, capWhy;
    void Use(int w) { if (way == w) return; way = w; Note("화면을 읽는 방법: " + ways[w]); }
    static void Note(string s) { var f = Path.Combine(Program.Data, "error.log"); if (File.Exists(f) && new FileInfo(f).Length > 1 << 20) File.Delete(f); File.AppendAllText(f, DateTime.Now + " [1.2.12, 윈도우 " + Build() + "] " + s + "\r\n"); }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OSV { public int Size, Major, Minor, Build, Platform; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Pack; }
    [DllImport("ntdll.dll", CharSet = CharSet.Unicode)] static extern int RtlGetVersion(ref OSV v);
    static int Build() { var v = new OSV(); v.Size = Marshal.SizeOf(v); return RtlGetVersion(ref v) == 0 ? v.Build : 0; }

    Bitmap Window()
    {
        if (cap == null || cap.Window != hwnd) { if (cap != null) cap.Dispose(); cap = null; refused = true; cap = new Capture(hwnd); if (refused) capFails = Math.Min(capFails, 3); refused = false; } // 드디어 붙잡았으면 쌓인 실패를 덜어, 바로 포기하지 않게 한다
        var f = cap.Latest(); RC2 o; if (f == null) return null;
        if (DwmGetWindowAttribute(hwnd, 9, out o, 16) != 0) { o.L = win.X; o.T = win.Y; }
        var part = Rectangle.Intersect(new Rectangle(0, 0, f.Width, f.Height), new Rectangle(Math.Max(0, win.X - o.L), Math.Max(0, win.Y - o.T), win.Width, win.Height));
        return part.Width == win.Width && part.Height == win.Height ? f.Clone(part, f.PixelFormat) : null;
    }

    // 윈도우 8.1부터 있는 기능. 윈도우가 갖고 있는 게임 창의 그림을 받으므로 위에 덮은 덧자막이 찍히지 않는다
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, int flags);
    Bitmap Print()
    {
        var b = new Bitmap(win.Width, win.Height, PixelFormat.Format32bppRgb); bool ok;
        using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); ok = PrintWindow(hwnd, dc, 3); g.ReleaseHdc(dc); }
        if (ok && Broken(b)) { ok = false; Note("창 그림 복사가 " + fault + " 그림을 줍니다."); }
        if (ok) return b;
        printBad = true; b.Dispose(); return null;
    }
    // 까만 그림이나 멈춘 그림이 오면 이미 사라진 자막을 계속 읽게 된다. 1초마다 실제 화면과 견주어 세 번 잇달아 이상하면 그 방법을 버린다
    bool Broken(Bitmap b)
    {
        if ((DateTime.UtcNow - compared).TotalMilliseconds < 1000) return false; compared = DateTime.UtcNow;
        byte[] p = Dots(b), was = oldDots; oldDots = p; bool black = p.All(x => x < 8), same = was != null && p.SequenceEqual(was);
        if (!black && !same) { strikes = 0; oldScreen = null; return false; } // 그림이 살아 움직이면 화면을 뜰 것도 없다
        byte[] s, old = oldScreen; using (var g = Grab(win)) s = Dots(g); oldScreen = s;
        bool dark = black && s.Count(x => x >= 24) > s.Length / 20, stuck = same && old != null && s.Where((x, i) => Math.Abs(x - old[i]) > 12).Count() > s.Length / 5;
        if (!dark && !stuck) { strikes = 0; return false; }
        fault = dark ? "까만" : "멈춘"; if (++strikes < 3) return false; strikes = 0; oldDots = oldScreen = null; return true;
    }
    static byte[] Dots(Bitmap b) { var r = new byte[40 * 24]; for (int i = 0; i < r.Length; i++) { var c = b.GetPixel((i % 40 * 2 + 1) * b.Width / 80, (i / 40 * 2 + 1) * b.Height / 48); r[i] = (byte)((c.R + c.G + c.B) / 3); } return r; }

    // 윈도우 10 2004부터 있는 기능. 덧자막 창이 눈에는 보이고 화면을 찍을 때만 빠진다. 더 옛날 윈도우에서는 까맣게 찍히므로 쓰지 않는다
    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, int a);
    bool Unseen()
    {
        if (unseen == 0) unseen = Build() >= 19041 && (bool)Invoke(new Func<bool>(() => SetWindowDisplayAffinity(Handle, 0x11) & SetWindowDisplayAffinity(badge.Handle, 0x11) & SetWindowDisplayAffinity(tip.Handle, 0x11))) ? 1 : -1;
        return unseen > 0;
    }
    static Bitmap Grab(Rectangle r) { var b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppRgb); using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size); return b; }

    void Loop()
    {
        int idle = 0; var shut = new Dictionary<string, DateTime>(); string plain = ""; DateTime listed = DateTime.MinValue, since = DateTime.UtcNow; bool toured = false; var steady = new Steady(); var aims = new Steady(); var held = new List<Tuple<Block, DateTime>>(); Tuple<Block, DateTime> goal = null; System.Threading.Tasks.Task<Tuple<List<Block>, bool, Block, bool, Block, Block, int>> subs = null; Block story = null, tip = null; DateTime load = DateTime.MinValue; bool nudged = false; DateTime seen = DateTime.MinValue; bool away = false; System.Threading.Tasks.Task<bool> tabs = null; DateTime looked = DateTime.MinValue, menu = DateTime.MinValue, peeked = DateTime.MinValue;
        while (!quit)
        {
            try
            {
                bool here = Locate(), front = hwnd != IntPtr.Zero && GetForegroundWindow() == hwnd; if (front != keys) BeginInvoke(new Action(() => Hook(front)));
                // 다른 창에 다녀와도 켜고 끈 상태는 그대로 둔다. 화면만 새로 읽는다
                beat = DateTime.UtcNow; if (!here) { good = beat; if (last != "") Clear(); last = ""; away = true; held.Clear(); goal = null; Thread.Sleep(250); continue; }
                if (away) { away = false; if (whole) { scene = new Scene(reader); last = "whole"; } }
                if (shot) { shot = false; scene = new Scene(reader); whole = true; last = "whole"; Clear(); }
                // F8: 지금까지 읽은 것을 버리고 처음부터 다시 읽는다
                if (again) { again = false; shut.Clear(); held.Clear(); goal = null; last = whole ? "whole" : ""; if (whole) scene = new Scene(reader); Clear(); }
                if (!whole && !on) { BeginInvoke(new Action(() => Guide(false))); held.Clear(); goal = null; Thread.Sleep(80); continue; }
                using (var b = Frame())
                {
                    beat = DateTime.UtcNow;
                    // 그림을 못 받는 동안에는 자막이 끝났는지 알 수 없다. 남겨 두느니 지운다
                    if (b == null) { if ((beat - good).TotalMilliseconds > 1500 && last != "") { Clear(); last = ""; held.Clear(); goal = null; if (whole) scene = new Scene(reader); } Thread.Sleep(100); continue; }
                    good = beat;
                    // 장비와 탤런트 창에 들어가면 F9를 알려 주고, 나가면 치운다. 맨 위 한 줄만 이따금 읽는다
                    if (tabs != null && tabs.IsCompleted) { if (tabs.Result) menu = DateTime.UtcNow; tabs = null; bool there = (DateTime.UtcNow - menu).TotalMilliseconds < 900; BeginInvoke(new Action(() => Guide(there))); }
                    if (tabs == null && (DateTime.UtcNow - looked).TotalMilliseconds > 350)
                    {
                        looked = DateTime.UtcNow; var full = b.Size; var strip = b.Clone(Rectangle.Intersect(Reader.Tabs(b.Size), new Rectangle(0, 0, b.Width, b.Height)), b.PixelFormat);
                        tabs = System.Threading.Tasks.Task.Factory.StartNew(() => { using (strip) return reader.Menu(strip, full); });
                    }
                    // 제목 화면은 그림으로 알아본다. 등장하자마자 단축키를 알려 주고, 불러오는 동안에도 그대로 두고, 지나가면 치운다
                    if ((DateTime.UtcNow - peeked).TotalMilliseconds > 250) { peeked = DateTime.UtcNow; if (Reader.Cover(b) > 0.8) { seen = peeked; BeginInvoke(new Action(() => { if (keys) State(0, 900); })); } }
                    // 자막은 화면 번역과 따로, 동시에 읽는다. 둘 다 켜져 있으면 둘 다 제 속도로 나온다
                    if (subs != null && !subs.IsCompleted && (!whole || (DateTime.UtcNow - asked).TotalSeconds > 10) && !subs.Wait(whole ? 0 : 10000)) throw new TimeoutException("자막 읽기가 끝나지 않습니다.");
                    if (subs != null && (!whole || subs.IsCompleted))
                    {
                        var got = subs.Result; subs = null; var now = DateTime.UtcNow; if (got.Item1.Count > 0) wide = got.Item2; var now1 = steady.Fix(got.Item1, Reader.Base(win.Size) / 1080f, now);
                        // 한 번 못 읽었다고 깜빡이지 않게 잠시 붙들어 둔다
                        held.RemoveAll(h => (now - h.Item2).TotalMilliseconds > 900 || now1.Any(f => f.En == h.Item1.En || f.Box.IntersectsWith(h.Item1.Box))); held.AddRange(now1.Select(f => Tuple.Create(f, now)));
                        var aim = got.Item3 == null ? null : aims.Fix(new List<Block> { got.Item3 }, Reader.Base(win.Size) / 1080f, now).FirstOrDefault(); if (aim != null) goal = Tuple.Create(aim, now); else if (goal != null && (now - goal.Item2).TotalMilliseconds > 1500) goal = null;
                        // 임무 설명은 맵을 훑는 장면이 끝나고 화면이 어두워진 뒤 3초까지 그대로 둔다. 그 앞의 까만 화면은 불러오는 중이므로 세지 않는다
                        if (got.Item7 == 2) toured = true; if (got.Item7 == 1 || got.Item7 == 2 || got.Item7 == 3 && !toured) load = now; else if ((now - load).TotalMilliseconds > 3000) { story = tip = null; toured = false; } if (got.Item5 != null) story = got.Item5; if (got.Item6 != null && (tip == null || tip.En != got.Item6.En)) tip = got.Item6; if (got.Item7 != 1) tip = null;
                        // 제목 화면이 뜨면 바로 단축키를 알려 주고, 지나가면 바로 치운다. 한 번 지나간 뒤에는 다시 찾지 않는다
                        if (!nudged)
                        {
                            if (got.Item4) { seen = now; BeginInvoke(new Action(() => { if (keys) State(0, 1200); })); }
                            else if (seen != DateTime.MinValue && (now - seen).TotalSeconds > 5 || (got.Item1.Count > 0 && !got.Item2) || got.Item3 != null) nudged = true;
                        }
                    }
                    if (!on) { held.Clear(); goal = null; story = tip = null; }
                    if (subs == null && on)
                    {
                        asked = DateTime.UtcNow;
                        var copy = b.Clone(new Rectangle(0, 0, b.Width, b.Height), b.PixelFormat); var size = win.Size; bool look = !nudged, told = story != null;
                        subs = System.Threading.Tasks.Task.Factory.StartNew(() =>
                        {
                            using (copy) { Func<RectangleF, Bitmap> cut = f => copy.Clone(Rectangle.Intersect(Rectangle.Round(f), new Rectangle(0, 0, copy.Width, copy.Height)), copy.PixelFormat); bool w = false; int kind = Reader.Loading(copy); bool load1 = kind > 0; if (!load1) reader.Forget(); Block st = null, ti = null, name = reader.Objective(size, cut);
                                // 맨 위에 임무 이름이 있으면 불러오기 화면이다. 까만 띠만 있고 이름이 없으면 영상일 수 있으니 자막을 먼저 읽고, 설명은 가끔만 찾는다
                                bool brief = kind == 1 && (told || name != null); if (!told && (brief || kind == 2)) st = reader.Story(size, cut); var found = brief || st != null ? new List<Block>() : reader.Subtitles(size, cut, out w);
                                if (!told && !brief && (kind == 1 || kind == 3) && found.Count == 0 && ++idle % 3 == 0) st = reader.Story(size, cut); if (brief) ti = reader.Advice(size, cut); return Tuple.Create(found, w, name, look && reader.Title(copy), st, ti, kind); }
                        });
                    }
                    var show = held.Select(h => h.Item1).OrderBy(x => x.Box.Y).ToList(); var go = goal == null ? null : goal.Item1; Block st1 = story, ti1 = tip;
                    // 닫은 글은 화면에 남아 있는 동안 빼고, 5초 동안 안 보이면 잊는다
                    var all = show.Concat(new[] { go, st1, ti1 }.Where(x => x != null)).ToList(); if (dismiss) { dismiss = false; foreach (var x in all) shut[x.En] = DateTime.UtcNow; }
                    if (shut.Count > 0)
                    {
                        foreach (var x in all) if (shut.ContainsKey(x.En)) shut[x.En] = DateTime.UtcNow; foreach (var k in shut.Where(x => (DateTime.UtcNow - x.Value).TotalSeconds > 5).Select(x => x.Key).ToList()) shut.Remove(k);
                        show.RemoveAll(x => shut.ContainsKey(x.En)); if (go != null && shut.ContainsKey(go.En)) go = null; if (st1 != null && shut.ContainsKey(st1.En)) st1 = null; if (ti1 != null && shut.ContainsKey(ti1.En)) ti1 = null;
                    }
                    bool shown = whole || show.Count > 0 || go != null || st1 != null || ti1 != null; if ((st1 != null || ti1 != null) && (DateTime.UtcNow - listed).TotalMilliseconds > 250) { listed = DateTime.UtcNow; BeginInvoke(new Action(() => { if (keys) State(-1, 900); })); } /* 임무 설명이 떠 있는 동안 펑션키 목록을 보여 준다 */ if (shown != closing) BeginInvoke(new Action(() => HookClose(shown)));
                    // 대사나 미션 이름이 10초 넘게 그대로면 닫는 키를 알려 준다
                    string text = string.Join("|", show.Select(x => x.Text)) + "#" + (go == null ? "" : go.Text); if (text != plain) { plain = text; since = DateTime.UtcNow; } var by = go ?? show.FirstOrDefault(); bool stay = by != null && st1 == null && (DateTime.UtcNow - since).TotalSeconds > 10;
                    string sig = string.Join("|", show.Select(x => x.Speaker + x.Text + (int)(x.Box.Y / 12) + "," + (int)(x.Box.X / 12))) + "#" + (go == null ? "" : go.Text) + "#" + (st1 == null ? "" : st1.Text) + "#" + (ti1 == null ? "" : ti1.Text) + (stay ? "닫기" : "");
                    if (whole)
                    {
                        var sc = scene; var busy = show.Select(x => x.Box).ToList(); if (go != null) busy.Add(go.Box);
                        if ((sc.Step(b, false) | sig != last) && whole) { last = sig; Show(g => { sc.Draw(g, b, busy); Paint2.Subtitles(g, win.Size, show, go, scale, wide); Paint2.Story(g, win.Size, st1, ti1, scale); if (stay) Paint2.Close(g, win.Size, by.Box); }); }
                    }
                    else if (sig != last && !shot) { last = sig; Show(g => { Paint2.Subtitles(g, win.Size, show, go, scale, wide); Paint2.Story(g, win.Size, st1, ti1, scale); if (stay) Paint2.Close(g, win.Size, by.Box); }); }
                }
                Thread.Sleep(way == 3 ? (whole ? 400 : 1200) : whole ? 60 : 120);
            }
            catch (Exception ex)
            {
                // 읽던 것을 모두 버리고 지운 뒤 새로 시작한다. 그대로 두면 같은 오류를 되풀이하며 옛 자막이 화면에 남는다
                subs = null; tabs = null; held.Clear(); goal = null; story = tip = null; steady = new Steady(); aims = new Steady(); if (whole) scene = new Scene(reader); last = whole ? "whole" : ""; Clear();
                Note(ex.ToString()); beat = DateTime.UtcNow; Thread.Sleep(1000);
            }
        }
    }
    // 읽는 쪽이 통째로 멎어도 자막이 남지 않게, 따로 도는 감시자가 4초 동안 소식이 없으면 지운다
    DateTime beat = DateTime.UtcNow, good = DateTime.UtcNow, asked; volatile bool drawn;
    void Guard()
    {
        while (!quit)
        {
            Thread.Sleep(500); if (!drawn || (DateTime.UtcNow - beat).TotalSeconds < 4) continue;
            try { Clear(); last = ""; Note("읽기가 멎어 자막을 지웠습니다."); } catch (Exception) { }
        }
    }
    void Clear() { Show(g => { }); drawn = false; }
    void Show(Action<Graphics> draw)
    {
        if (quit || !IsHandleCreated || win.Width == 0) return;
        using (var b = new Bitmap(win.Width, win.Height, PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(b)) draw(g); drawn = true;
            BeginInvoke(new Action<Bitmap>(Push), b.Clone());
        }
    }
    void Push(Bitmap b) { using (b) Paste(b, (board ?? win).Location); }
    public static void DpiAware() { SetProcessDPIAware(); }
}

static class Program
{
    public static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vermintide2KoreanOverlay");
    [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);

    static Matcher Load(string dir, StringBuilder log)
    {
        string game = GameText.FindGame();
        if (game == null) throw new Exception("버민타이드 2가 설치된 폴더를 찾지 못했습니다.");
        var en = GameText.English(game); var ko = new Dictionary<uint, string>(); GameText.Extra(Path.Combine(dir, "korean_base.tsv"), ko, false); if (ko.Count == 0) throw new Exception("번역 파일(korean_base.tsv)이 없습니다. 다시 설치해 주십시오.");
        log.AppendLine("게임 문장 " + en.Count + ", 한글패치 번역 " + ko.Count); GameText.Extra(Path.Combine(dir, "korean_extra.tsv"), ko, false); GameText.Extra(Path.Combine(dir, "korean_fix.tsv"), ko, true); log.AppendLine("용어를 맞춘 문장 " + GameText.Terms(Path.Combine(dir, "korean_terms.tsv"), en, ko));
        var m = new Matcher(en, ko); log.AppendLine("한글 합계 " + ko.Count + ", 대조할 수 있는 문장 " + m.Count);
        return m;
    }

    // Steam 시작 옵션의 %command%를 그대로 실행한다. 작업 폴더와 환경 변수는 Steam이 준 것을 물려준다.
    static System.Diagnostics.Process StartGame(string[] a)
    {
        int i = 0;
        while (i < a.Length && a[i].StartsWith("--")) i += a[i] == "--size" || a[i] == "--window" ? 2 : 1;
        if (i >= a.Length) return null;
        var rest = a.Skip(i + 1).Select(x => x.Length > 0 && x.IndexOfAny(new[] { ' ', '\t', '"' }) < 0 ? x : "\"" + System.Text.RegularExpressions.Regex.Replace(x, @"(\\*)(""|$)", m => m.Groups[1].Value + m.Groups[1].Value + (m.Groups[2].Value == "" ? "" : "\\\"")) + "\"");
        return System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(a[i], string.Join(" ", rest)) { UseShellExecute = false });
    }

    const string Quit = "Vermintide2KoreanOverlayQuit";
    // 사용자가 직접 끝냈다고, 기다리는 다른 덧자막에 알린다
    public static void Bye() { try { using (var e = EventWaitHandle.OpenExisting(Quit)) e.Set(); } catch (WaitHandleCannotBeOpenedException) { } }

    [STAThread]
    static int Main(string[] a)
    {
        Overlay.DpiAware(); int tw, tio; ThreadPool.GetMinThreads(out tw, out tio); ThreadPool.SetMinThreads(Math.Max(tw, 32), tio); /* 인식을 기다리는 동안 화면 그리기가 밀리지 않게 */ Directory.CreateDirectory(Data); string dir = AppDomain.CurrentDomain.BaseDirectory; var log = new StringBuilder(); Paint2.Load(dir);
        try
        {
            if (a.Length >= 3 && a[0] == "--image")
            {
                // 그림 파일로 시험: --image 입력 출력 [whole]
                AttachConsole(-1); var o = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true }; var r = new Reader(Load(dir, log)); o.Write(log); o.WriteLine("글자 인식 언어 " + r.Language);
                for (int i = 1; i + 1 < a.Length && a[i] != "whole" && a[i] != "raw"; i += 2)
                    using (var src = new Bitmap(a[i])) using (var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(b)) g.DrawImage(src, 0, 0, src.Width, src.Height); var w = System.Diagnostics.Stopwatch.StartNew(); List<Block> l; Block goal = null, st = null, ti = null; bool wide = false; bool full = a.Contains("whole");
                        var sc = new Scene(r); if (full) { for (int q = 0; q <= Reader.Passes; q++) { sc.Step(b, true); o.WriteLine("  " + q + "번 읽음: " + sc.Items.Count + "곳, " + w.ElapsedMilliseconds + "ms"); } l = sc.Items.Where(z => z.Show).Select(z => z.B).ToList(); } else { Func<RectangleF, Bitmap> cut = f => b.Clone(Rectangle.Round(f), b.PixelFormat); l = r.Subtitles(b.Size, cut, out wide); goal = r.Objective(b.Size, cut); if (Reader.Loading(b) > 0) { r.Forget(); st = r.Story(b.Size, cut); ti = r.Advice(b.Size, cut); o.WriteLine("  불러오기 화면"); foreach (var q in new[] { st, ti }) if (q != null) o.WriteLine("  {0:0.00} {1} | {2}", q.Score, q.En, q.Text); } }
                        if (a.Contains("raw")) foreach (var q in r.Read(b, new RectangleF(0, 0, b.Width, b.Height), 1.5f)) o.WriteLine("     [" + q.Text + "] " + Rectangle.Round(q.Box)); o.WriteLine("== " + Path.GetFileName(a[i]) + " " + w.ElapsedMilliseconds + "ms"); if (a.Contains("raw")) foreach (var z in sc.Items) o.WriteLine("  @ " + z.B.RowText[0] + " " + Rectangle.Round(z.Tight) + " size " + z.Size + " px " + z.Px + " align " + z.Align); foreach (var x in l.Concat(goal == null ? new Block[0] : new[] { goal })) o.WriteLine("  {0:0.00} {1} | {2}{3}", x.Score, x.En.Replace("\n", "/"), x.Speaker == null ? "" : x.Speaker + ": ", x.Text.Replace("\n", "/"));
                        using (var g = Graphics.FromImage(b)) if (full) using (var clean = (Bitmap)b.Clone()) sc.Draw(g, clean); else { Paint2.Subtitles(g, b.Size, l, goal, 1, wide); Paint2.Story(g, b.Size, st, ti, 1); }
                        b.Save(a[i + 1], ImageFormat.Png);
                    }
                return 0;
            }
            if (a.Length > 1 && a[0] == "--title") { AttachConsole(-1); var o = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true }; var r = new Reader(Load(dir, log)); foreach (var f in a.Skip(1)) using (var b = new Bitmap(f)) { var q = System.Diagnostics.Stopwatch.StartNew(); using (var s = b.Clone(Reader.Tabs(b.Size), PixelFormat.Format32bppRgb)) o.Write(r.Menu(s, b.Size) ? "[장비/탤런트 창] " : "[-] "); o.Write(q.ElapsedMilliseconds + "ms "); q.Restart(); o.Write("그림 " + Reader.Cover(b).ToString("0.00") + " " + q.ElapsedMilliseconds + "ms "); var w = System.Diagnostics.Stopwatch.StartNew(); bool t = r.Title(b); o.WriteLine(Path.GetFileName(f) + " " + (t ? "제목 화면" : "-") + " " + w.ElapsedMilliseconds + "ms" + r.TitleText); } return 0; }
            if (a.Length == 3 && a[0] == "--tip") { using (var src = new Bitmap(a[1])) using (var b = new Bitmap(src)) { int y = 36; foreach (int k in new[] { -1, 0, 8, 9, 7, 6 }) using (var c = Paint2.Keys(b.Height, k == 8 || k == 9, k != 7, k)) using (var g = Graphics.FromImage(b)) { g.DrawImage(c, b.Width - c.Width - 36, y, c.Width, c.Height); y += c.Height + 12; } foreach (bool k in new[] { false, true }) using (var c = Paint2.Hint(b.Height, k)) using (var g = Graphics.FromImage(b)) { var at = Paint2.HintAt(b.Size, c.Size); g.DrawImage(c, at.X, at.Y + (k ? 50 : 0), c.Width, c.Height); } using (var g = Graphics.FromImage(b)) { Paint2.Story(g, b.Size, new Block { En = "x", Text = "시험용 임무 설명입니다. 길어도 칸 안에 들어가고, 오른쪽 아래에 닫기 안내가 보여야 합니다." }, null, 1); Paint2.Close(g, b.Size, new RectangleF(b.Width * .3f, b.Height * .84f, b.Width * .4f, b.Height * .03f)); } b.Save(a[2], ImageFormat.Png); } return 0; }
            if (a.Length == 3 && a[0] == "--capture")
            {
                IntPtr h = IntPtr.Zero; foreach (var p in System.Diagnostics.Process.GetProcesses()) if (p.MainWindowTitle == a[1]) h = p.MainWindowHandle;
                using (var c = new Capture(h)) { var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 10; i++) c.Latest(); log.AppendLine("한 장 " + w.ElapsedMilliseconds / 10 + "ms"); c.Latest().Save(a[2], ImageFormat.Png); }
                File.WriteAllText(a[2] + ".txt", log.ToString()); return 0;
            }
            var game = StartGame(a); // 덧자막에 문제가 생겨도 게임은 켜지도록 먼저 실행한다
            bool first; using (var one = new Mutex(true, "Vermintide2KoreanOverlay", out first))
            {
                // 이름만 남아 있고 맡은 덧자막은 없을 수 있다. 정말 비었는지 잡아 보고 정한다
                if (!first) try { first = one.WaitOne(0); } catch (AbandonedMutexException) { first = true; }
                // Steam으로 켰는데 덧자막이 이미 있으면 자막은 그쪽에 맡기고 기다린다. 그쪽이 꺼지면 이어받는다. 사용자가 "끝내기"로 껐으면 되살리지 않는다
                if (!first && game != null) using (var bye = new EventWaitHandle(false, EventResetMode.ManualReset, Quit))
                {
                    while (!first) { if (game.WaitForExit(500)) return 0; try { first = one.WaitOne(0); } catch (AbandonedMutexException) { first = true; } }
                    if (bye.WaitOne(0)) { one.ReleaseMutex(); game.WaitForExit(); return 0; }
                }
                if (!first) return 0; // 이미 켜져 있으면 조용히 물러난다
                int t = Array.IndexOf(a, "--window"), z = Array.IndexOf(a, "--size"); float size = 1; if (z >= 0) float.TryParse(a[z + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out size);
                Application.EnableVisualStyles(); var m = Load(dir, log); File.WriteAllText(Path.Combine(Data, "last.log"), log.ToString(), Encoding.UTF8);
                var o = new Overlay(new Reader(m), t >= 0 ? a[t + 1] : "Warhammer: Vermintide 2", size, a.Contains("--second")); var _ = o.Handle; o.Watch(game); Application.Run(o); return 0;
            }
        }
        catch (Exception ex) { File.AppendAllText(Path.Combine(Data, "error.log"), DateTime.Now + " " + ex + "\r\n"); if (a.Length > 0 && a[0] == "--image") Console.Error.WriteLine(ex); else MessageBox.Show(ex.Message, "버민타이드 2 한글 덧자막"); return 1; }
    }
}
