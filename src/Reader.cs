// 화면(또는 그림)에서 글자를 읽고 한글로 바꾼다.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Text.RegularExpressions;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

class Line { public string Text; public RectangleF Box; public List<KeyValuePair<string, RectangleF>> Words = new List<KeyValuePair<string, RectangleF>>(); }
class Block { public string Speaker, Text; public RectangleF Box; public int Lines; public double Score; public string En; public bool Risky; public List<RectangleF> Rows = new List<RectangleF>(); public List<string> RowText = new List<string>(); }

class Reader
{
    readonly OcrEngine ocr; readonly System.Collections.Concurrent.BlockingCollection<OcrEngine> free = new System.Collections.Concurrent.BlockingCollection<OcrEngine>(); readonly Matcher m; public readonly string Language;
    public Reader(Matcher matcher)
    {
        m = matcher;
        foreach (var l in new[] { "en-US", "en-GB", "en", "ko" }) if (ocr == null) { var g = new Language(l); if (OcrEngine.IsLanguageSupported(g)) { ocr = OcrEngine.TryCreateFromLanguage(g); Language = l; } }
        if (ocr == null) ocr = OcrEngine.TryCreateFromUserProfileLanguages();
        if (ocr == null) throw new Exception("윈도우 글자 인식 기능이 없습니다. 설정 > 시간 및 언어 > 언어에서 영어 또는 한국어의 '광학 문자 인식'을 추가해 주세요.");
        // 자막, 툴팁, 화면 전체가 서로 기다리지 않게 인식기를 여럿 둔다
        free.Add(ocr); for (int i = 1; i < Math.Max(3, Math.Min(7, Environment.ProcessorCount / 2)); i++) free.Add(OcrEngine.TryCreateFromLanguage(ocr.RecognizerLanguage) ?? ocr);
    }

    public static int Floor = 60;
    public List<Line> Read(Bitmap src, RectangleF part, float zoom, bool local = false, bool white = false)
    {
        zoom = Math.Min(zoom, (OcrEngine.MaxImageDimension - 8) / Math.Max(part.Width, part.Height)); // 이보다 크면 인식기가 빈 결과를 준다
        int w = (int)(part.Width * zoom), h = (int)(part.Height * zoom); byte[] px;
        using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(src, new RectangleF(0, 0, w, h), part, GraphicsUnit.Pixel); }
            var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); px = new byte[w * h * 4];
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d);
            // 색 글씨도 잘 읽히게 밝기만 남긴다
            for (int i = 0; i < px.Length; i += 4) { byte v = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2]));
                // 자막은 흰 글씨다. 세 색이 모두 밝은 곳만 남기면 불빛이나 색 있는 배경이 사라진다
                if (white) v = (byte)Math.Max(0, Math.Min(255, (Math.Min(px[i], Math.Min(px[i + 1], px[i + 2])) - Floor) * 255 / (225 - Floor)));
                px[i] = px[i + 1] = px[i + 2] = v; px[i + 3] = 255; }
            if (local)
            {
                // 밝은 바탕의 밝은 글씨도 드러나게 주변 평균과의 차이만 남긴다
                int R = Math.Max(8, (int)(16 * zoom)); var sum = new long[(w + 1) * (h + 1)];
                for (int y = 0; y < h; y++) { long s = 0; for (int x = 0; x < w; x++) { s += px[(y * w + x) * 4]; sum[(y + 1) * (w + 1) + x + 1] = sum[y * (w + 1) + x + 1] + s; } }
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int xa = Math.Max(0, x - R), xb = Math.Min(w, x + R), ya = Math.Max(0, y - R), yb = Math.Min(h, y + R); long m = (sum[yb * (w + 1) + xb] - sum[ya * (w + 1) + xb] - sum[yb * (w + 1) + xa] + sum[ya * (w + 1) + xa]) / ((xb - xa) * (yb - ya));
                    int q = (y * w + x) * 4, v = (int)Math.Max(0, Math.Min(255, (px[q] - m) * 3)); px[q] = px[q + 1] = px[q + 2] = (byte)v;
                }
            }
        }
        var res = new List<Line>();
        using (var s = SoftwareBitmap.CreateCopyFromBuffer(Windows.Security.Cryptography.CryptographicBuffer.CreateFromByteArray(px), BitmapPixelFormat.Bgra8, w, h, BitmapAlphaMode.Premultiplied))
        {
            OcrResult found; var eng = free.Take(); try { var t = eng.RecognizeAsync(s); while (t.Status == Windows.Foundation.AsyncStatus.Started) System.Threading.Thread.Sleep(2); found = t.GetResults(); } finally { free.Add(eng); } // 인식기 하나는 한 번에 한 장만 읽는다
            foreach (var l in found.Lines)
            {
                // 멀리 떨어진 낱말은 다른 줄로 본다
                Line cur = null;
                foreach (var x in l.Words)
                {
                    var r = new RectangleF((float)x.BoundingRect.X / zoom + part.X, (float)x.BoundingRect.Y / zoom + part.Y, (float)x.BoundingRect.Width / zoom, (float)x.BoundingRect.Height / zoom);
                    if (cur != null && r.X - cur.Box.Right > 1.6f * Math.Max(r.Height, cur.Box.Height)) cur = null;
                    if (cur == null) { cur = new Line { Text = x.Text, Box = r }; res.Add(cur); cur.Words.Add(new KeyValuePair<string, RectangleF>(x.Text, r)); }
                    else { cur.Text += " " + x.Text; cur.Box = RectangleF.Union(cur.Box, r); cur.Words.Add(new KeyValuePair<string, RectangleF>(x.Text, r)); }
                }
            }
        }
        return res.OrderBy(l => l.Box.Y).ToList();
    }

    // 자막은 한 줄이 둘로 끊겨 읽히면 다시 잇는다
    static List<Line> Join(List<Line> l)
    {
        var res = new List<Line>();
        foreach (var x in l.OrderBy(q => q.Box.X))
        {
            var row = res.FirstOrDefault(r => Math.Abs(r.Box.Y + r.Box.Height / 2 - x.Box.Y - x.Box.Height / 2) < 0.5f * Math.Max(r.Box.Height, x.Box.Height) && x.Box.X - r.Box.Right < 12 * r.Box.Height);
            if (row == null) res.Add(x); else { row.Text += " " + x.Text; row.Words.AddRange(x.Words); row.Box = RectangleF.Union(row.Box, x.Box); }
        }
        return res.OrderBy(q => q.Box.Y).ToList();
    }

    // "이름: 대사"에서 이름을 떼고 대조한다. 쌍점을 못 읽었으면 아는 이름일 때만 뗀다.
    Block Speech(string t)
    {
        Block best = null; var w = t.Split(' '); double all = 0; int colon = Array.FindIndex(w, x => Regex.IsMatch(x, "[:;]$")); if (colon > 3) colon = -1;
        for (int k = 0; k <= 4 && k < w.Length; k++)
        {
            if (colon >= 0 && k != 0 && k != colon + 1) continue;
            string head = Lead.Replace(string.Join(" ", w.Take(k)).TrimEnd(':', ';', '.', ' '), ""), body = string.Join(" ", w.Skip(k));
            var h = m.Find(body); if (h == null || Matcher.Norm(h.En).Length < 4) continue;
            string sp = null; double s = h.Score; if (k == 0) all = s;
            // 쌍점을 못 읽었을 때는 등장인물 이름이어야 한다. 나란히 놓인 두 글(트위치 투표 선택지 등)을 이름과 대사로 보지 않는다
            if (k > 0 && !Regex.IsMatch(w[k - 1], "[:;]$") && !Cast.Contains(Matcher.Norm(head))) continue;
            // 쌍점이 없는데 통째로 읽어도 그만큼 맞으면, 첫 낱말은 이름이 아니라 대사의 일부다 ("Legend tell that...")
            if (k > 0 && !Regex.IsMatch(w[k - 1], "[:;]$") && all >= h.Score) continue;
            if (k > 0) { var n = head.Length > 1 ? m.Find(head) : null; if (n != null && n.Ko.Length <= 24) { sp = n.Ko; s += 0.15; } else if (colon >= 0) sp = Nearest(head); else continue; }
            if (best == null || s > best.Score) best = new Block { Speaker = sp, Text = h.Ko, En = h.En, Score = s, Risky = h.Risky };
        }
        return best;
    }

    static readonly HashSet<string> Cast = new HashSet<string>(new[] { "Victor Saltzpyre", "Bardin Goreksson", "Kerillian", "Markus Kruber", "Sienna Fuegonasus", "Franz Lohner", "Olesya Pimenova", "Hedda Bardinsdottir", "Catrinne", "Rasknitt", "Bodvarr Ribspreader", "Burblespue Halescourge" }.Select(Matcher.Norm));
    // 깨진 이름은 가장 가까운 등장인물로 고치고, 짐작할 수 없으면 이름 없이 대사만 보여 준다
    string Nearest(string head)
    {
        string n = Matcher.Norm(head); if (n.Length < 4) return ""; var c = Cast.Select(x => new { x, d = Matcher.Distance(n, x, 99) / (double)Math.Max(n.Length, x.Length) }).OrderBy(x => x.d).ToList();
        if (c[0].d > 0.45 || c[1].d - c[0].d < 0.15) return ""; var h = m.Find(c[0].x); return h == null ? "" : h.Ko;
    }
    static readonly Regex Lead = new Regex(@"^(?:[^A-Za-z\s]+\s+)+(?=[A-Za-z])"); // 앞에 있는 그림이나 레벨 숫자가 글자로 읽힌 것
    // 줄 맨 앞에서 그림을 글자로 읽은 토막을 떼어 낸 자리
    static RectangleF Trim(Line l, string en)
    {
        int k = 0; string all = Matcher.Norm(en); float h = l.Box.Height;
        while (k + 1 < l.Words.Count && k < 3)
        {
            string w = l.Words[k].Key, n = Matcher.Norm(w); float gap = l.Words[k + 1].Value.X - l.Words[k].Value.Right; string num = Regex.Replace(w, @"\D", "");
            if (Regex.IsMatch(w, @"^\d+/\d+$")) break;
            bool known = n.Length > 0 ? all.Contains(n) && (n.Length > 1 || gap < h * 0.5f) : num != "" ? en.Contains(num) || en.IndexOf('%') >= 0 : en.TrimStart().StartsWith(w.Substring(0, 1));
            if (known || (n.Length > 2 && gap < h * 0.55f)) break; k++;
        }
        return k == 0 ? l.Box : l.Words.Skip(k).Select(x => x.Value).Aggregate(RectangleF.Union);
    }

    static bool Follows(Line a, Line b)
    {
        float h = Math.Max(a.Box.Height, b.Box.Height), gap = b.Box.Y - a.Box.Bottom;
        if (gap > h * 1.1f || gap < -h * 0.6f || h > 1.75f * Math.Min(a.Box.Height, b.Box.Height)) return false;
        return Math.Abs(a.Box.X - b.Box.X) < h * 2.5f || Math.Abs(a.Box.X + a.Box.Width / 2 - b.Box.X - b.Box.Width / 2) < h * 2.5f;
    }

    public List<Block> Translate(List<Line> lines, bool speech, int maxLines)
    {
        var res = new List<Block>(); var used = new bool[lines.Count];
        // 이어 볼 줄들을 여러 코어에서 미리 찾아 둔다. 아래에서는 찾아 둔 결과를 쓴다
        if (!speech && lines.Count > 3)
        {
            var want = new HashSet<string>();
            for (int i = 0; i < lines.Count; i++) { var last = lines[i]; string t = last.Text; int n = 1; want.Add(t); for (int j = i + 1; j < lines.Count && n < maxLines; j++) if (Follows(last, lines[j])) { last = lines[j]; t += " " + last.Text; n++; want.Add(t); } }
            System.Threading.Tasks.Parallel.ForEach(want, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Math.Min(6, Environment.ProcessorCount / 2)) }, t => { if (m.Find(t) == null) { string cut = Lead.Replace(t, ""); if (cut != t && cut.Length > 3) m.Find(cut); } });
        }
        for (int i = 0; i < lines.Count; i++)
        {
            if (used[i]) continue;
            var chain = new List<int> { i };
            for (int j = i + 1; j < lines.Count && chain.Count < maxLines; j++) if (!used[j] && Follows(lines[chain[chain.Count - 1]], lines[j]))
                {
                    if (speech && Regex.IsMatch(lines[j].Text, @"^[A-Z][^:.!?]{1,34}:\s")) break; // "이름:"으로 시작하는 줄은 새 대사다
                    chain.Add(j);
                }
            Block best = null;
            for (int n = chain.Count; n >= 1; n--)
            {
                string t = string.Join(" ", chain.Take(n).Select(c => lines[c].Text)); Block b;
                if (speech) b = Speech(t); else { var h = m.Find(t); if (h == null) { string cut = Lead.Replace(t, ""); if (cut != t && cut.Length > 3) h = m.Find(cut); var c = Regex.Match(t, @"^(\d{1,3}) ?/ ?(\d{1,3})\s"); if (h != null && c.Success && int.Parse(c.Groups[1].Value) <= int.Parse(c.Groups[2].Value)) h = new Hit { En = h.En, Ko = c.Groups[1].Value + "/" + c.Groups[2].Value + " " + h.Ko, Score = h.Score, Id = h.Id, Risky = true }; } // "2/4 목표"의 진행도
                b = h == null ? null : new Block { Text = h.Ko, En = h.En, Score = h.Score, Risky = h.Risky }; }
                if (b != null && (best == null || b.Score > best.Score + 0.03)) { b.Lines = n; best = b; }
            }
            if (best == null) continue;
            // 소문자로 시작하고 바로 위에 옮기지 못한 줄이 있으면 문단의 토막이다
            string first = lines[i].Text.TrimStart(); bool low = first != "" && char.IsLower(first[0]) && first[0] != 'l' && best.En.Length > 0 && char.IsUpper(best.En[0]);
            // 마침표로 끝나는데 찾은 문장에는 마침표가 없을 때도 그렇다
            bool tail = first.TrimEnd().EndsWith(".") && best.En.Length > 0 && char.IsLetter(best.En[best.En.Length - 1]);
            if (!speech && (low || tail) && Enumerable.Range(0, i).Any(j => !used[j] && Follows(lines[j], lines[i]))) continue;
            best.Box = lines[i].Box;
            for (int n = 0; n < best.Lines; n++) { used[chain[n]] = true; best.Rows.Add(speech ? lines[chain[n]].Box : Trim(lines[chain[n]], best.En)); best.RowText.Add(lines[chain[n]].Text); best.Box = RectangleF.Union(best.Box, lines[chain[n]].Box); }
            res.Add(best);
        }
        return res;
    }

    List<Block> Speeches(List<Line> lines) { var t = Translate(lines, true, 6); t.RemoveAll(x => x.Speaker == null || !(Sentence(x.En) || Matcher.Norm(x.En).Length >= 12)); return t; }

    // 줄이 "이름:"이나 등장인물 이름으로 시작하면 {이름, 이름의 오른쪽 끝}
    static KeyValuePair<string, float>? Who(Line l)
    {
        string t = ""; for (int k = 0; k < Math.Min(4, l.Words.Count); k++)
        {
            t = (t + " " + l.Words[k].Key).Trim(); bool colon = Regex.IsMatch(t, "[:;]$");
            if ((colon && Matcher.Norm(t).Length > 2) || Cast.Contains(Matcher.Norm(t))) return new KeyValuePair<string, float>(t.TrimEnd(':', ';', ' '), l.Words[k].Value.Right);
        }
        return null;
    }

    // 흰 글씨만 읽은 줄 앞에, 같은 높이에서 따로 읽은 이름을 붙인다
    static List<Line> Named(List<Line> white, List<Line> plain)
    {
        foreach (var w in white)
        {
            if (Who(w) != null) continue; float mid = w.Box.Y + w.Box.Height / 2; string body = Regex.Replace(w.Text, @"^[^A-Za-z]+", ""); bool colon = Regex.IsMatch(w.Text, @"^\s*[:;.•]");
            var p = plain.Where(x => mid > x.Box.Y - 2 && mid < x.Box.Bottom + 2 && Who(x) != null).OrderBy(x => x.Box.X).FirstOrDefault(); if (p == null && !colon) continue;
            var who = p == null ? null : Who(p); if (who != null && who.Value.Value > w.Box.X + 1.2f * w.Box.Height) continue; // 이름이 대사와 겹치면 잘못 짝지은 것이다
            w.Text = (who == null ? "?" : who.Value.Key) + ": " + body; if (p != null) w.Box = RectangleF.Union(w.Box, p.Box);
        }
        return white;
    }

    // 화면 크기에 대한 비율로 정한 자막 자리와 목표 자리
    public static RectangleF SubtitleArea(Size s) { return Center(s, 0.50f, 0.70f, 0.895f); }
    public static RectangleF CinematicArea(Size s) { return Center(s, 0.94f, 0.80f, 0.935f); }
    public static RectangleF ObjectiveArea(Size s) { return Center(s, 0.36f, 0.025f, 0.075f); }
    static RectangleF Center(Size s, float w, float top, float bottom) { float x = s.Height * 16f / 9 * w; return new RectangleF((s.Width - x) / 2, s.Height * top, x, s.Height * (bottom - top)); }

    // 자막 자리를 읽고, 비어 있으면 영상 자막이 나오는 넓은 자리를 읽는다. grab은 화면의 한 부분을 떠 온다.
    public List<Block> Subtitles(Size s, Func<RectangleF, Bitmap> grab, out bool wide)
    {
        wide = false; List<Block> l;
        // 대사 자막에는 늘 "이름:"이 붙는다. 이름이 없으면 그 자리에 뜬 메뉴나 목록의 글자다
        using (var b = grab(SubtitleArea(s)))
        {
            float z = Math.Max(1f, 1620f / s.Height); var all = new RectangleF(0, 0, b.Width, b.Height); var plain = Join(Read(b, all, z));
            l = Speeches(Named(Join(Read(b, all, z, false, true)), plain)); // 대사는 흰색, 이름은 인물마다 다른 색이다. 따로 읽어 합친다
            foreach (var x in Speeches(plain)) if (!l.Any(y => y.Box.IntersectsWith(x.Box))) l.Add(x);
            // 한쪽 읽기에서 놓친 낱말도 덮이도록 같은 줄의 폭을 합친다
            foreach (var x in l) for (int i = 0; i < x.Rows.Count; i++) foreach (var q in plain)
            {
                var r = x.Rows[i]; float mid = q.Box.Y + q.Box.Height / 2; if (mid < r.Y || mid > r.Bottom || q.Box.X > r.Right + 2 * r.Height || q.Box.Right < r.X - 2 * r.Height) continue;
                float left = Math.Min(r.X, q.Box.X); x.Rows[i] = new RectangleF(left, r.Y, Math.Max(r.Right, q.Box.Right) - left, r.Height);
            }
            // 이름이 보이는데 대사를 못 찾은 줄이 있으면 명암을 바꿔 다시 읽는다
            if (l.Count < plain.Count(x => Who(x) != null)) foreach (var x in Speeches(Named(Join(Read(b, all, z * 1.4f, true)), plain))) if (!l.Any(y => y.Box.IntersectsWith(x.Box))) l.Add(x);
        }
        l.ForEach(x => Move(x, SubtitleArea(s).Location)); if (l.Count > 0) return l;
        using (var b = grab(CinematicArea(s))) l = Translate(Join(Read(b, new RectangleF(0, 0, b.Width, b.Height), Math.Max(1f, 1620f / s.Height))), true, 4);
        l.ForEach(x => Move(x, CinematicArea(s).Location)); l.RemoveAll(x => Matcher.Norm(x.En).Length < 18 || !Sentence(x.En) || Regex.IsMatch(x.En, "©|trademark|copyright|rights reserved", RegexOptions.IgnoreCase) || !Centered(x.Box, s)); wide = l.Count > 0; return l;
    }
    static void Move(Block b, PointF d) { b.Box.Offset(d); b.Rows = b.Rows.Select(r => { r.Offset(d); return r; }).ToList(); }
    static bool Sentence(string en) { return Regex.IsMatch(en.TrimEnd(), "[.!?…,\\-—)\"'”’]$"); }
    static bool Centered(RectangleF b, Size s) { return Math.Abs(b.X + b.Width / 2 - s.Width / 2f) < s.Height * 0.03f; }
    public Block Objective(Size s, Func<RectangleF, Bitmap> grab)
    {
        Block o; using (var b = grab(ObjectiveArea(s))) o = Translate(Read(b, new RectangleF(0, 0, b.Width, b.Height), Math.Max(1f, 1620f / s.Height)), false, 2).OrderByDescending(x => x.Score).FirstOrDefault();
        if (o != null) { o.Box.Offset(ObjectiveArea(s).Location); if (!Centered(o.Box, s)) o = null; } return o;
    }
    // 화면 전체를 한 번 읽는다. k마다 배율과 자르는 방법이 달라 서로 놓친 글자를 채운다.
    public const int Passes = 5;
    public List<Block> Pass(Bitmap b, int k)
    {
        float w = b.Width, h = b.Height, top = (OcrEngine.MaxImageDimension - 8); var parts = new List<RectangleF>(); float zoom;
        if (k == 0) { parts.Add(new RectangleF(0, 0, w, h)); zoom = Math.Max(1f, 1620f / h); }
        else if (k == 1) { parts.Add(new RectangleF(0, 0, w * 0.54f, h)); parts.Add(new RectangleF(w * 0.46f, 0, w * 0.54f, h)); zoom = 2376f / h; }
        else if (k == 2) { parts.Add(new RectangleF(0, 0, w, h)); zoom = Math.Max(1f, 1512f / h); }
        else { for (int i = 0; i < 6; i++) // 3은 주변과의 차이로, 4는 밝기 그대로
                parts.Add(new RectangleF(w * (0.32f * (i % 3)), h * 0.48f * (i / 3), w * 0.36f, h * 0.52f)); zoom = 3000f / h; }
        var res = new List<Block>();
        foreach (var part in parts)
        {
            var a = RectangleF.Intersect(part, new RectangleF(0, 0, w, h)); var lines = Read(b, a, Math.Min(zoom, top / Math.Max(a.Width, a.Height)), k == 2 || k == 3);
            lines.RemoveAll(l => l.Text.Count(c => c < 128 && char.IsLetter(c)) < 3 || (a.X > 0 && l.Box.X < a.X + 4) || (a.Right < w - 1 && l.Box.Right > a.Right - 4)); // 자른 곳에 걸린 줄은 다른 조각에서 읽는다
            foreach (var x in Translate(lines, false, 12).Concat(Names(lines))) if (Sure(x) && !res.Any(r => r.En == x.En && r.Box.IntersectsWith(x.Box))) res.Add(x);
        }
        return res;
    }
    // 제목 화면의 밝고 어두운 모양(가로 32칸, 세로 위 15칸의 밝기). 글자가 없는 불러오기 중에도, 어두워졌을 때도 알아본다
    static readonly double[] cover = Convert.FromBase64String("fYGkf4SIj5KZlpmdo6elmKObmJ2ppYxzZGNdX1xYWV6CgKWzz83R0J+Zm5uapZybm5OXoKihi3hrY19kYFxcXpLP7eXy7/jt8e+ml5OdlpOJnqObmZuIfHNoaGppY2Jima3DqrGlprjJvqqPipGQk4iUoJKEh4GFhnJvamxtcWyjjJCVlJual52YlZSMjpCDh4efl4Z9e4KKfHdxd296faaSk6OWmZaYlpKXnJmWkHJcjpSUgn57gYN5cXaCgIaDnZKFoKKtmJaWlpifpZpqUlFQS32GgXqDjH9/gYSbpn98io2lq5qcnZ6hnYGVmGdXVldLgJ6blpiZiouYoMu6omZ+fId5i3yGkaOVaGxsXmBZSVGFkJCWlJiDhpapppSObGZqjmxscXF7g3OLbW1mUUtdV3OJcXGIbWxmcISFcHp0Znh/Z3B1cnRrbHNweWhWVUZVaoRlYmtpbV5gYWhmdoB1f4N8jIZuZGdsd3N2YlBXTlhod2Nec21xYmFnaWdtdXt9fIF/fHCAcH9+g4NiTVtQW31uZWGMe4dyb3BuaHFhXl5nbmxvb3hzcHuBg2RvaFdvjXBvbnN6d25sbGhnZlphaGVhXWBjZ2BeW2JiWF1aV1ZeXmBcXF9bXltVXlpY").Select(x => x - 128.0).ToArray();
    public static double Cover(Bitmap b)
    {
        int w = Math.Min(b.Width, b.Height * 16 / 9), left = (b.Width - w) / 2; var v = new double[cover.Length];
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try
        {
            var row = new int[b.Width];
            for (int j = 0; j < 15; j++) for (int k = 0; k < 8; k++)
            {
                System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(d.Scan0, d.Stride * (int)((j + (k + 0.5) / 8) * b.Height / 18)), row, 0, row.Length);
                for (int i = 0; i < 32; i++) for (int q = 0; q < 8; q++) { int c = row[left + (int)((i + (q + 0.5) / 8) * w / 32)]; v[j * 32 + i] += 0.299 * (c >> 16 & 255) + 0.587 * (c >> 8 & 255) + 0.114 * (c & 255); }
            }
        }
        finally { b.UnlockBits(d); }
        double m = v.Average(), n = cover.Average(), x = 0, y = 0, z = 0; for (int i = 0; i < v.Length; i++) { double p = v[i] - m, q = cover[i] - n; x += p * q; y += p * p; z += q * q; }
        return y < 64 * 64 * 1000 ? 0 : x / Math.Sqrt(y * z); // 거의 까만 화면은 따지지 않는다
    }
    // "Press any button to continue"가 떠 있는 제목 화면인가. 이 글은 밝아졌다 어두워지므로 아래의 상표 문구도 함께 본다
    public string TitleText = "";
    public bool Title(Bitmap b)
    {
        float w = b.Height * 1.2f; var l = Read(b, new RectangleF((b.Width - w) / 2, b.Height * 0.80f, w, b.Height * 0.13f), Math.Max(1f, 1300f / b.Height)); TitleText = " " + string.Join(" / ", l.Select(x => x.Text));
        string press = Matcher.Norm("Press any button to continue"), mark = Matcher.Norm("FATSHARK AB AND THE FATSHARK LOGO ARE TRADEMARKS OF FATSHARK AB");
        return l.Any(x => { string n = Matcher.Norm(x.Text); return (n.Length > 18 && Matcher.Distance(n, press, 8) <= 7) || (n.Length > 40 && Matcher.Distance(n.Substring(0, Math.Min(n.Length, mark.Length)), mark, 20) <= 16); });
    }
    // 장비와 탤런트 창인가. 맨 위에 나란히 있는 탭 이름이 둘 넘게 읽히면 그 창이다
    static readonly string[] tabs = new[] { "EQUIPMENT", "TALENTS", "CRAFTING", "COSMETICS", "PACTSWORN" }.Select(Matcher.Norm).ToArray();
    public static Rectangle Tabs(Size s) { return new Rectangle((int)(s.Width / 2 - s.Height * 0.62f), 0, (int)(s.Height * 0.90f), (int)(s.Height * 0.055f)); }
    public bool Menu(Bitmap strip)
    {
        var words = Read(strip, new RectangleF(0, 0, strip.Width, strip.Height), Math.Max(1f, 90f / strip.Height)).SelectMany(l => l.Words.Select(w => Matcher.Norm(w.Key)).Concat(new[] { Matcher.Norm(l.Text) })).ToList();
        return tabs.Count(t => words.Any(w => w.Contains(t) || (Math.Abs(w.Length - t.Length) <= 2 && Matcher.Distance(w, t, 3) <= 2))) >= 2;
    }
    // 인식기는 줄 수만큼 시간이 걸린다. 줄 사이 빈 곳에서 가로로 나눠 한꺼번에 읽는다
    public List<Line> Split(Bitmap b, Rectangle a, float zoom, bool local)
    {
        int n = Math.Min(Math.Min(5, Environment.ProcessorCount / 2), a.Height / 90); if (n < 2) return Read(b, a, zoom, local);
        var cut = new List<int> { 0 }; var rough = new int[a.Height];
        using (var c = b.Clone(a, PixelFormat.Format32bppRgb))
        {
            var p = new Pixels(c); for (int y = 0; y < a.Height; y++) { int q = p.Light(0, y); for (int x = 2; x < a.Width; x += 2) { int v = p.Light(x, y); if (Math.Abs(v - q) > 24) rough[y]++; q = v; } }
            for (int i = 1; i < n; i++)
            {
                int mid = a.Height * i / n, best = mid; double low = 1e9; for (int y = mid - a.Height / (n * 3); y <= mid + a.Height / (n * 3); y++) { double v = rough[y - 1] + 2 * rough[y] + rough[y + 1] + Math.Abs(y - mid) * 0.02; if (v < low) { low = v; best = y; } } cut.Add(best);
            }
            cut.Add(a.Height); var part = new List<Bitmap>(); for (int i = 0; i < n; i++) part.Add(c.Clone(new Rectangle(0, cut[i], a.Width, cut[i + 1] - cut[i]), PixelFormat.Format32bppRgb));
            var res = new List<Line>[n];
            System.Threading.Tasks.Parallel.For(0, n, i => { using (var s = part[i]) res[i] = Read(s, new RectangleF(0, 0, s.Width, s.Height), zoom, local); });
            for (int i = 0; i < n; i++) foreach (var l in res[i]) { float dx = a.X, dy = a.Y + cut[i]; l.Box.Offset(dx, dy); l.Words = l.Words.Select(w => { var r = w.Value; r.Offset(dx, dy); return new KeyValuePair<string, RectangleF>(w.Key, r); }).ToList(); }
            return res.SelectMany(x => x).OrderBy(l => l.Box.Y).ToList();
        }
    }
    // 화면의 한 부분만 크게 읽는다. 방법이 서로 달라 숫자가 맞는지 바로 견줄 수 있다
    public const int Closer = 4;
    public List<Block> Near(Bitmap b, Rectangle a, int k)
    {
        float z = 1080f / b.Height * new[] { 2.2f, 2.8f, 1.6f, 2.4f }[k]; var lines = Split(b, a, z, k == 3); int max = 24;
        lines.RemoveAll(l => l.Text.Count(c => c < 128 && char.IsLetter(c)) < 3 || (a.X > 0 && l.Box.X < a.X + 3) || (a.Right < b.Width && l.Box.Right > a.Right - 3)); var res = new List<Block>();
        foreach (var x in Translate(lines, false, max).Concat(Names(lines))) if (Sure(x) && !res.Any(r => r.En == x.En && r.Box.IntersectsWith(x.Box))) res.Add(x);
        return res;
    }
    // "이름: 대사" 꼴의 줄
    IEnumerable<Block> Names(List<Line> lines)
    {
        return Translate(lines.Where(l => l.Text.IndexOf(':') > 1).SelectMany(l => new[] { l }.Concat(lines.Where(x => x != l && Follows(l, x) && x.Text.IndexOf(':') < 0).Take(1))).Distinct().OrderBy(l => l.Box.Y).ToList(), true, 3)
            .Where(x => !string.IsNullOrEmpty(x.Speaker) && Matcher.Norm(x.En).Length > 5).Select(x => { x.Text = x.Speaker + ": " + x.Text; x.Speaker = null; return x; });
    }
    // 짧은 낱말은 거의 똑같을 때만 믿는다
    static bool Sure(Block x) { if (x.Text.IndexOf('…') >= 0 && x.En.IndexOf('%') >= 0) return false; int n = Matcher.Norm(x.En).Length; return x.Score >= (n < 9 ? 0.88 : n < 16 ? 0.83 : 0.76); }
}
