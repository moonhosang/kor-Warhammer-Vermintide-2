// 화면 전체 번역(F9). 영어 획만 찾아 주변 배경으로 메우고, 같은 자리에 같은 색과 크기로 한글을 쓴다.
// 글자마다 그 자리의 그림을 기억해 두었다가 바뀌면 바로 지우고, 배율을 바꿔 가며 다시 읽어 빠진 글자를 채운다.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

class Pixels
{
    public readonly int W, H; public readonly int[] A;
    public Pixels(Bitmap b)
    {
        W = b.Width; H = b.Height; A = new int[W * H];
        var d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); Marshal.Copy(d.Scan0, A, 0, A.Length); b.UnlockBits(d);
    }
    public int Light(int x, int y) { int p = A[y * W + x]; return Math.Max(p >> 16 & 255, Math.Max(p >> 8 & 255, p & 255)); }
    public Rectangle Clip(Rectangle r) { return Rectangle.Intersect(r, new Rectangle(0, 0, W, H)); }
}

// 한 줄의 영어에서 뽑아낸 것: 획, 글자색, 실제 높이, 획을 지운 배경
class Ink
{
    public Rectangle Area, Tight; public Color Color; public Bitmap Patch;

    public static Ink Of(Pixels p, RectangleF row, int letters, bool patch)
    {
        var r = p.Clip(Rectangle.Round(row)); if (r.Width < 4 || r.Height < 5) return null;
        int grow = Math.Max(3, (int)Math.Round(r.Height * 0.13)); var near = p.Clip(Rectangle.Inflate(r, 3, letters > 0 ? Math.Max(3, r.Height * 2 / 5) : 2)); var a = p.Clip(Rectangle.Inflate(near, grow + 3, grow + 3));
        // 밝기를 둘로 나누는 경계(오츠)
        var hist = new int[256]; int n = 0; long sum = 0;
        for (int y = r.Y; y < r.Bottom; y++) for (int x = r.X; x < r.Right; x++) { int v = p.Light(x, y); hist[v]++; sum += v; n++; }
        double best = -1; int cut = 128; long w0 = 0, s0 = 0;
        for (int t = 0; t < 255; t++) { w0 += hist[t]; s0 += (long)t * hist[t]; if (w0 == 0 || w0 == n) continue; double m0 = (double)s0 / w0, m1 = (double)(sum - s0) / (n - w0), q = (double)w0 * (n - w0) * (m0 - m1) * (m0 - m1); if (q > best) { best = q; cut = t; } }
        // 가장자리에 많은 쪽이 배경이다
        int up = 0, all = 0;
        for (int x = a.X; x < a.Right; x += 2) { if (p.Light(x, a.Y) > cut) up++; if (p.Light(x, a.Bottom - 1) > cut) up++; all += 2; }
        // 글자는 상자의 절반을 채우지 못한다. 넓이로 가리고, 애매할 때만 가장자리를 본다(툴팁의 밝은 테두리에 속지 않게)
        int lit = 0; for (int t = cut + 1; t < 256; t++) lit += hist[t]; bool bright = lit < n * 0.42 || (lit < n * 0.58 && up * 2 <= all); int aw = a.Width, ah = a.Height; var ink = new bool[aw * ah]; var o = new Ink { Area = a };
        int x0 = 9999, x1 = -1, y0 = 9999, y1 = -1; double cr = 0, cg = 0, cb = 0, cw = 0; var rowsum = new int[ah];
        for (int y = near.Y; y < near.Bottom; y++) for (int x = near.X; x < near.Right; x++)
        {
            int v = p.Light(x, y); if (v > cut != bright) continue;
            ink[(y - a.Y) * aw + x - a.X] = true; rowsum[y - a.Y]++; if (x < x0) x0 = x; if (x > x1) x1 = x;
            int c = p.A[y * p.W + x]; double k = Math.Pow(Math.Abs(v - cut), 2); cr += k * (c >> 16 & 255); cg += k * (c >> 8 & 255); cb += k * (c & 255); cw += k;
        }
        // 상자에 이웃 줄이나 그림이 섞여 들면 글자 수에 어울리는 높이의 띠 하나만 남긴다
        if (letters > 0)
        {
            int gap = Math.Max(2, (int)(r.Height * 0.07)), from = -1, end = -1; var runs = new List<int[]>();
            for (int y = 0; y <= ah + gap; y++) { bool on = y < ah && rowsum[y] > 1; if (on) { if (from < 0) from = y; end = y; } else if (from >= 0 && y - end > gap) { runs.Add(new[] { from, end, rowsum.Skip(from).Take(end - from + 1).Sum() }); from = -1; } }
            // 이웃 줄과 획이 맞닿았으면 OCR 상자 안쪽만 잘라 본 것도 후보에 넣는다
            foreach (var q in runs.ToList()) { int lo = Math.Max(q[0], r.Y - a.Y), hi = Math.Min(q[1], r.Bottom - 1 - a.Y); while (lo < hi && rowsum[lo] < 2) lo++; if (hi - lo > 4 && (lo > q[0] || hi < q[1])) runs.Add(new[] { lo, hi, rowsum.Skip(lo).Take(hi - lo + 1).Sum() }); }
            if (runs.Count > 1)
            {
                double want = Math.Max(6, r.Width / (letters * 0.62)); int top = runs.Max(q => q[2]); // 높이, 폭, OCR 상자와 겹친 정도를 함께 본다
                Func<int[], double> cost = q =>
                {
                    int lo = 9999, hi = -1; for (int y = q[0]; y <= q[1]; y++) for (int x = 0; x < aw; x++) if (ink[y * aw + x]) { lo = Math.Min(lo, x); hi = Math.Max(hi, x); }
                    double over = Math.Min(q[1] + a.Y, r.Bottom) - Math.Max(q[0] + a.Y, r.Y) + 1;
                    return Math.Abs(Math.Log((q[1] - q[0] + 1) / want)) + 1.5 * Math.Abs(Math.Log(Math.Max(1.0, hi - lo) / r.Width)) + (over < 0.4 * (q[1] - q[0] + 1) ? 1 : 0);
                };
                var pick = runs.Where(q => q[2] >= top * 0.12).OrderBy(cost).First();
                x0 = 9999; x1 = -1;
                for (int y = 0; y < ah; y++) for (int x = 0; x < aw; x++) { if (y < pick[0] || y > pick[1]) { ink[y * aw + x] = false; rowsum[y] = 0; } else if (ink[y * aw + x]) { x0 = Math.Min(x0, x + a.X); x1 = Math.Max(x1, x + a.X); } }
            }
        }
        for (int y = 0; y < ah; y++) if (rowsum[y] > 1) { y0 = Math.Min(y0, y + a.Y); y1 = Math.Max(y1, y + a.Y); }
        if (x1 < 0 || y1 < 0 || cw == 0) return null;
        o.Tight = Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1); o.Color = Color.FromArgb((int)(cr / cw), (int)(cg / cw), (int)(cb / cw));
        if (!patch) return o;
        // 획과 그림자까지 넉넉히 덮도록 넓힌다
        var mask = new bool[aw * ah]; var tmp = new bool[aw * ah];
        for (int y = 0; y < ah; y++) for (int x = 0; x < aw; x++) if (ink[y * aw + x]) for (int i = Math.Max(0, x - grow); i <= Math.Min(aw - 1, x + grow); i++) tmp[y * aw + i] = true;
        for (int y = 0; y < ah; y++) for (int x = 0; x < aw; x++) if (tmp[y * aw + x]) for (int i = Math.Max(0, y - grow); i <= Math.Min(ah - 1, y + grow); i++) mask[i * aw + x] = true;
        // 네 방향에서 가장 가까운 배경을 거리에 따라 섞어 메운다
        var acc = new float[aw * ah * 4];
        Action<int, int, int, int> run = (start, step, count, _) =>
        {
            int from = -1;
            for (int i = 0, q = start; i < count; i++, q += step)
            {
                if (!mask[q]) { from = i; continue; } if (from < 0) continue;
                int c = p.A[(a.Y + (start + from * step) / aw) * p.W + a.X + (start + from * step) % aw]; float k = 1f / ((i - from) * (i - from));
                acc[q * 4] += k * (c >> 16 & 255); acc[q * 4 + 1] += k * (c >> 8 & 255); acc[q * 4 + 2] += k * (c & 255); acc[q * 4 + 3] += k;
            }
        };
        for (int y = 0; y < ah; y++) { run(y * aw, 1, aw, 0); run(y * aw + aw - 1, -1, aw, 0); }
        for (int x = 0; x < aw; x++) { run(x, aw, ah, 0); run((ah - 1) * aw + x, -aw, ah, 0); }
        var f = new float[aw * ah * 3];
        for (int q = 0; q < aw * ah; q++) { int c = p.A[(a.Y + q / aw) * p.W + a.X + q % aw]; float k = acc[q * 4 + 3]; bool m = mask[q] && k > 0; f[q * 3] = m ? acc[q * 4] / k : c >> 16 & 255; f[q * 3 + 1] = m ? acc[q * 4 + 1] / k : c >> 8 & 255; f[q * 3 + 2] = m ? acc[q * 4 + 2] / k : c & 255; }
        for (int pass = 0; pass < 3; pass++)
        {
            var g = (float[])f.Clone();
            for (int y = 1; y < ah - 1; y++) for (int x = 1; x < aw - 1; x++) { int q = y * aw + x; if (mask[q]) for (int c = 0; c < 3; c++) f[q * 3 + c] = (g[q * 3 + c] * 2 + g[(q - 1) * 3 + c] + g[(q + 1) * 3 + c] + g[(q - aw) * 3 + c] + g[(q + aw) * 3 + c]) / 6; }
        }
        var px = new int[aw * ah]; for (int q = 0; q < px.Length; q++) if (mask[q]) px[q] = 255 << 24 | (int)f[q * 3] << 16 | (int)f[q * 3 + 1] << 8 | (int)f[q * 3 + 2];
        o.Patch = new Bitmap(aw, ah, PixelFormat.Format32bppPArgb); var d = o.Patch.LockBits(new Rectangle(0, 0, aw, ah), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(px, 0, d.Scan0, px.Length); o.Patch.UnlockBits(d);
        return o;
    }
}

class Item
{
    public Block B; public float Size, Px; public int Align; public bool Sure; public Dictionary<int, string> Read = new Dictionary<int, string>(); public bool Show; public int How; public DateTime Seen; public int Age; public float[] Sig; public RectangleF Tight; // Align: -1 왼쪽, 0 가운데, 1 오른쪽
}

// 화면에서 방금 바뀌고 멈춘 곳을 찾는다. 툴팁은 뜬 뒤 가만히 있고, 움직이는 배경은 계속 바뀌므로 둘을 가릴 수 있다
class Watch
{
    const int S = 16; int cw, ch; float[] last, read, busy; byte[] still; bool[] dirty;
    static float[] Cells(Pixels p, int cw, int ch)
    {
        var f = new float[cw * ch];
        Parallel.For(0, ch, cy => { for (int cx = 0; cx < cw; cx++) { int sum = 0, edge = 0; for (int y = cy * S + 1; y < cy * S + S; y += 3) { int q = -1; for (int x = cx * S; x < cx * S + S; x += 2) { int v = p.Light(x, y); sum += v; if (q >= 0) edge += Math.Abs(v - q); q = v; } } f[cy * cw + cx] = sum / 40f + edge / 35f; } });
        return f;
    }
    // 새로 읽을 곳. 없으면 빈 사각형
    public Rectangle Look(Pixels p)
    {
        if (cw != p.W / S || ch != p.H / S) { cw = p.W / S; ch = p.H / S; last = read = Cells(p, cw, ch); still = new byte[cw * ch]; busy = new float[cw * ch]; dirty = new bool[cw * ch]; return Rectangle.Empty; }
        var now = Cells(p, cw, ch);
        for (int i = 0; i < now.Length; i++) { still[i] = Math.Abs(now[i] - last[i]) < 2.5f ? (byte)Math.Min(200, still[i] + 1) : (byte)0; dirty[i] = still[i] >= 1 && busy[i] < 6 && Math.Abs(now[i] - read[i]) > 7; busy[i] *= 0.98f; }
        last = now;
        // 두 칸 안쪽으로 이어진 덩어리 가운데 가장 큰 것
        var seen = new bool[now.Length]; var best = Rectangle.Empty; int most = 0; var q = new Queue<int>();
        for (int i = 0; i < now.Length; i++)
        {
            if (!dirty[i] || seen[i]) continue; int n = 0, l = cw, t = ch, r = 0, b = 0; seen[i] = true; q.Enqueue(i);
            while (q.Count > 0) { int c = q.Dequeue(), x = c % cw, y = c / cw; n++; l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y); for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) { int nx = x + dx, ny = y + dy, k = ny * cw + nx; if (nx >= 0 && ny >= 0 && nx < cw && ny < ch && dirty[k] && !seen[k]) { seen[k] = true; q.Enqueue(k); } } }
            if (n > most && r - l >= 5 && n >= 10) { most = n; best = Rectangle.FromLTRB(l * S, t * S, (r + 1) * S, (b + 1) * S); }
        }
        return best;
    }
    // 이곳은 지금 모습으로 읽었다
    public void Done(Rectangle a) { read = (float[])read.Clone(); for (int y = a.Y / S; y < Math.Min(ch, a.Bottom / S); y++) for (int x = a.X / S; x < Math.Min(cw, a.Right / S); x++) { int i = y * cw + x; if (Math.Abs(last[i] - read[i]) > 7) busy[i]++; read[i] = last[i]; } } // 자꾸 바뀌는 곳(불꽃 따위)은 한동안 보지 않는다
}

class Scene
{
    readonly List<Item> past = new List<Item>(); // 방금 사라진 글. 마우스가 스쳐 잠깐 바뀐 것이면 크기와 읽은 값을 이어 쓴다

    // 화면에서 읽은 숫자가 들어간 글은 서로 다른 방법으로 두 번 읽어 같을 때만 보여 준다. 그 전에는 영어로 둔다
    static bool Vote(Item i, string text, bool risky, int how)
    {
        i.Read[how] = text; string old = i.Show ? i.B.Text : null; i.B.Risky |= risky;
        var g = i.Read.Values.GroupBy(x => x).OrderByDescending(x => x.Count()).ToList(); bool clear = g.Count == 1 || g[0].Count() > g[1].Count();
        if (clear && (g[0].Count() > 1 || !i.B.Risky)) { i.B.Text = g[0].Key; i.Show = true; } else if (i.B.Risky) i.Show = false;
        return old != (i.Show ? i.B.Text : null);
    }

    readonly Reader reader; public List<Item> Items = new List<Item>(); int pass, idle; Task<List<Item>> work; Task<List<Item>[]> quick; Spot reading; readonly Watch watch = new Watch(); readonly List<Spot> spots = new List<Spot>(); class Spot { public Rectangle At; public int Pass; } DateTime next = DateTime.MinValue, drawn = DateTime.MinValue;
    public Scene(Reader r) { reader = r; }

    static float[] Sign(Pixels p, Block b)
    {
        var s = new List<float>();
        foreach (var row in b.Rows) { var r = p.Clip(Rectangle.Round(row)); int step = r.Width > 400 ? 3 : 2; for (int y = r.Y; y < r.Bottom; y += 2) for (int x = r.X; x < r.Right; x += step) s.Add(p.Light(x, y)); }
        return s.ToArray();
    }
    // 밝기가 달라져도 글자 모양이 같으면 1에 가깝다
    static double Same(float[] a, float[] b)
    {
        if (a.Length != b.Length || a.Length == 0) return 0; double ma = a.Average(), mb = b.Average(), ab = 0, aa = 0, bb = 0;
        for (int i = 0; i < a.Length; i++) { double x = a[i] - ma, y = b[i] - mb; ab += x * y; aa += x * x; bb += y * y; }
        return aa < 1 || bb < 1 ? 0 : ab / Math.Sqrt(aa * bb);
    }

    // 같은 색의 글자가 바로 옆에 이어지면 긴 문장의 토막을 읽은 것이다
    static bool Continues(Pixels p, Ink k)
    {
        int h = k.Tight.Height, light = Math.Max(k.Color.R, Math.Max(k.Color.G, k.Color.B));
        foreach (var side in new[] { new Rectangle(k.Tight.X - h * 5 / 4, k.Tight.Y, h, h), new Rectangle(k.Tight.Right + h / 4, k.Tight.Y, h, h) })
        {
            var a = p.Clip(side); if (a.Width < h / 2) continue; int n = 0, cols = 0;
            // 글자 쪽에서 바깥으로 훑다가 테두리(위아래로 곧은 선)를 만나면 멈춘다. 그 너머는 다른 그림이다
            int step = side.X < k.Tight.X ? -1 : 1, was = -1;
            for (int x = step < 0 ? a.Right - 1 : a.X; x >= a.X && x < a.Right; x += step) { int lo = 255, hi = 0, mean = 0; for (int y = a.Y; y < a.Bottom; y++) { int v = p.Light(x, y); lo = Math.Min(lo, v); hi = Math.Max(hi, v); mean += v; } mean /= a.Height; if (was >= 0 && hi - lo < 40 && mean - was > 14) break; was = mean;
                int c = 0; for (int y = a.Y; y < a.Bottom; y++) { int q = p.A[y * p.W + x]; if (Math.Abs((q >> 16 & 255) - k.Color.R) + Math.Abs((q >> 8 & 255) - k.Color.G) + Math.Abs((q & 255) - k.Color.B) < Math.Max(60, light / 3)) c++; } n += c; if (c > 0) cols++; }
            // 배경이 통째로 비슷한 색이면 글자가 아니다
            double part = (double)n / (a.Width * a.Height); if (part > 0.05 && part < 0.45 && cols > h * 0.3) return true;
        }
        return false;
    }

    public static List<Item> Study(Pixels p, List<Block> l, int how)
    {
        var res = new List<Item>();
        foreach (var b in l)
        {
            var inks = b.Rows.Select((r, n) => Ink.Of(p, r, b.RowText[n].Length, false)).ToList(); if (inks.Any(i => i == null)) continue;
            b.Rows = inks.Select(i => RectangleF.Inflate(i.Tight, 1, 1)).ToList();
            if (inks.Any(i => Continues(p, i))) continue;
            // 대문자 높이로 글자 크기를 잰다. 줄에 받침(g, y)이나 큰 글자가 있는지에 따라 높이가 다르다
            var caps = new List<float>();
            for (int i = 0; i < inks.Count && i < b.RowText.Count; i++) { string t = b.RowText[i]; float k = (t.Any(c => char.IsUpper(c) || char.IsDigit(c) || "bdfhklt".IndexOf(c) >= 0) ? 1f : 0.7f) + (t.Any(c => "gjpqy,;".IndexOf(c) >= 0) ? 0.27f : 0); caps.Add(inks[i].Tight.Height / k); }
            caps.Sort(); var tight = inks.Select(i => (RectangleF)i.Tight).Aggregate(RectangleF.Union);
            res.Add(new Item { B = b, Size = caps[caps.Count / 2] * 1.32f, Tight = tight, Sig = Sign(p, b), How = how });
        }
        return res;
    }

    static bool Hits(Block a, Block b) { return a.Rows.Any(x => b.Rows.Any(y => { var i = RectangleF.Intersect(x, y); return i.Width > 3 && i.Height > 0.35f * Math.Min(x.Height, y.Height); })); }

    bool Merge(List<Item> add)
    {
        bool any = false;
        foreach (var n in add.OrderByDescending(x => x.B.En.Length))
        {
            var old = Items.Where(o => Hits(o.B, n.B)).ToList();
            var twin = old.FirstOrDefault(o => Matcher.Norm(o.B.En) == Matcher.Norm(n.B.En)); if (twin != null) { any |= Vote(twin, n.B.Text, n.B.Risky, n.How); continue; }
            if (old.Any(o => o.B.En.Length > n.B.En.Length || (o.B.En.Length == n.B.En.Length && o.B.Score >= n.B.Score - 0.02 && o.B.Text == n.B.Text) || (o.B.En.Length == n.B.En.Length && o.B.Score > n.B.Score))) continue;
            foreach (var o in old) Items.Remove(o);
            var was = past.LastOrDefault(o => o.B.En == n.B.En && Hits(o.B, n.B)); string now = n.B.Text;
            if (was != null) { n.Px = was.Px; n.Align = was.Align; n.Age = was.Age; n.Read = was.Read; n.B.Text = was.B.Text; past.Remove(was); } Vote(n, now, n.B.Risky, n.How);
            Items.Add(n); any = true;
        }
        return any;
    }

    // 크기가 비슷한 글자는 같은 크기로 맞추고, 이웃과 맞춰진 쪽을 보고 정렬을 정한다
    void Arrange(int w, int h)
    {
        var s = Items.OrderBy(i => i.Size).ToList(); float u = h / 1080f; var kept = Items.ToDictionary(i => i, i => i.Px);
        for (int i = 0; i < s.Count; )
        {
            int j = i; while (j < s.Count && s[j].Size <= s[i].Size * 1.18f) j++;
            float mid = Math.Max(17 * u, s[(i + j - 1) / 2].Size); for (; i < j; i++) s[i].Px = mid;
        }
        // 같은 줄에 놓인 비슷한 글자는 크기도 같게 한다
        foreach (var i in Items) { var row = Items.Where(o => Math.Abs(o.Tight.Y + o.Tight.Height / 2 - i.Tight.Y - i.Tight.Height / 2) < 6 * u && o.Size < i.Size * 1.45f && i.Size < o.Size * 1.45f).Select(o => o.Size).OrderBy(x => x).ToList(); if (row.Count > 2) i.Px = Math.Max(17 * u, row[row.Count / 2]); }
        // 조금 달라진 정도로는 크기를 바꾸지 않는다
        foreach (var i in Items) if (kept[i] > 0 && (i.Age > 8 || Math.Abs(i.Px - kept[i]) < kept[i] * 0.15f)) i.Px = kept[i];
        foreach (var i in Items)
        {
            if (i.Age++ > 8) continue; // 자리를 잡은 글은 새 글이 나타나도 정렬을 바꾸지 않는다
            if (i.B.Rows.Count > 1)
            {
                var r = i.B.Rows; float l = r.Max(x => x.X) - r.Min(x => x.X), c = r.Max(x => x.X + x.Width / 2) - r.Min(x => x.X + x.Width / 2); i.Align = l <= c + 3 * u ? -1 : 0; continue;
            }
            var t = i.Tight; float e = 4 * u; Func<Item, bool> close = o => Math.Abs(o.Tight.Y - t.Y) < h * 0.12f && Math.Abs(o.Px - i.Px) < 3 * u; Func<Func<RectangleF, float>, int> votes = f => Items.Count(o => o != i && Math.Abs(o.Tight.Width - t.Width) > 2 * e && Math.Abs(o.Tight.Y - t.Y) < h * 0.8f && Math.Abs(f(o.Tight) - f(t)) < e);
            int left = votes(x => x.X), mid = votes(x => x.X + x.Width / 2) + (Math.Abs(t.X + t.Width / 2 - w / 2f) < e ? 2 : 0), right = Items.Count(o => o != i && close(o) && Math.Abs(o.Tight.Width - t.Width) > 2 * e && Math.Abs(o.Tight.Right - t.Right) < e);
            i.Align = left > 0 && left >= mid && left >= right ? -1 : right > mid && right > left ? 1 : 0; i.Sure = left + mid + right > 0;
        }
        // 짝이 없는 글자는 같은 줄의 이웃을 따른다
        foreach (var i in Items.Where(x => !x.Sure && x.B.Rows.Count == 1)) { var row = Items.Where(o => o.Sure && o.B.Rows.Count == 1 && Math.Abs(o.Tight.Bottom - i.Tight.Bottom) < 5 * u && Math.Abs(o.Px - i.Px) < 3 * u).ToList(); if (row.Count > 0 && row.Count(o => o.Align < 0) * 2 >= row.Count) i.Align = -1; }
    }

    // 한 번 돌 때마다 부른다. 다시 그려야 하면 true
    public bool Step(Bitmap b, bool wait)
    {
        var p = new Pixels(b); bool change = false;
        past.RemoveAll(i => (DateTime.UtcNow - i.Seen).TotalSeconds > 6);
        var lost = Items.Where(i => Same(i.Sig, Sign(p, i.B)) < 0.72).ToList(); foreach (var i in lost) { Items.Remove(i); i.Seen = DateTime.UtcNow; past.Add(i); } if (lost.Count > 0) { change = true; idle = 0; next = DateTime.MinValue; }
        // 툴팁처럼 갑자기 나타난 곳은 그곳만 크게, 방법을 바꿔 가며 바로 읽는다
        if (quick != null && (wait || quick.IsCompleted))
        {
            var both = quick.Result; quick = null; if (both.All(x => x.Count == 0)) spots.Remove(reading); // 글이 없는 곳(불꽃 따위)은 다시 보지 않는다
            foreach (var got in both) { got.RemoveAll(i => Same(i.Sig, Sign(p, i.B)) < 0.72); if (Merge(got)) change = true; }
        }
        var fresh = watch.Look(p);
        if (!fresh.IsEmpty)
        {
            watch.Done(fresh); fresh.Inflate(32, 32); fresh = p.Clip(fresh);
            // 화면이 통째로 바뀌었으면 전체 읽기에 맡기고, 일부만 바뀌었으면 그곳을 먼저 크게 읽는다. 새것에 덮인 곳은 버린다
            if ((double)fresh.Width * fresh.Height > 0.4 * p.W * p.H) { spots.Clear(); idle = 0; next = DateTime.MinValue; }
            else { spots.RemoveAll(o => { var c = Rectangle.Intersect(o.At, fresh); return (double)c.Width * c.Height > 0.6 * o.At.Width * o.At.Height; }); spots.Add(new Spot { At = fresh }); if (spots.Count > 4) spots.RemoveAt(0); }
        }
        // 덜 읽은 곳부터, 같으면 새로 나타난 곳부터. 다른 곳이 바뀌어도 읽던 곳을 버리지 않는다
        if (quick == null && spots.Count > 0)
        {
            // 두 가지 방법으로 한꺼번에 읽어 숫자까지 바로 견준다
            var o = spots.OrderBy(x => x.Pass).ThenByDescending(x => spots.IndexOf(x)).First(); reading = o; var part = o.At; int k = o.Pass; o.Pass += 2; if (o.Pass >= Reader.Closer) spots.Remove(o);
            var copy = new[] { b.Clone(new Rectangle(0, 0, b.Width, b.Height), b.PixelFormat), b.Clone(new Rectangle(0, 0, b.Width, b.Height), b.PixelFormat) };
            quick = Task.Factory.StartNew(() => { var both = new List<Item>[2]; Parallel.For(0, 2, j => { using (copy[j]) both[j] = Study(new Pixels(copy[j]), reader.Near(copy[j], part, k + j), Reader.Passes + k + j); }); return both; });
        }
        if (work != null && (wait || work.IsCompleted))
        {
            var got = work.Result; work = null; got.RemoveAll(i => Same(i.Sig, Sign(p, i.B)) < 0.72);
            if (Merge(got)) { change = true; idle = 0; } else idle++;
            // 새 글자가 더 나오지 않으면 천천히 읽는다
            next = DateTime.UtcNow.AddMilliseconds(idle < Reader.Passes ? 0 : 900);
        }
        if (work == null && DateTime.UtcNow >= next)
        {
            var copy = b.Clone(new Rectangle(0, 0, b.Width, b.Height), b.PixelFormat); int k = pass++ % Reader.Passes;
            work = Task.Factory.StartNew(() => { using (copy) return Study(new Pixels(copy), reader.Pass(copy, k), k); });
        }
        if (change) Arrange(b.Width, b.Height);
        // 움직이는 배경을 따라가도록 바뀐 것이 없어도 가끔 다시 그린다
        if (!change && (Items.Count == 0 || (DateTime.UtcNow - drawn).TotalMilliseconds < 350)) return false;
        drawn = DateTime.UtcNow; return true;
    }

    // skip: 자막이 맡은 자리. 같은 글을 두 번 쓰지 않는다
    public void Draw(Graphics g, Bitmap b, List<RectangleF> skip = null)
    {
        var p = new Pixels(b); float u = b.Height / 1080f; Paint2.Quality(g); var texts = new List<Action>();
        foreach (var i in Items.Where(x => x.Show && (skip == null || !skip.Any(r => r.IntersectsWith(x.Tight)))))
        {
            var inks = i.B.Rows.Select(r => Ink.Of(p, r, 0, true)).Where(k => k != null).ToList(); if (inks.Count == 0) continue;
            foreach (var k in inks) { g.DrawImage(k.Patch, k.Area.X, k.Area.Y, k.Area.Width, k.Area.Height); k.Patch.Dispose(); }
            var color = inks.OrderByDescending(k => k.Tight.Width).First().Color; var item = i; texts.Add(() => Paint2.Label(g, item, color, u, b.Width));
        }
        foreach (var t in texts) t();
    }
}
