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

class Line { public string Text; public RectangleF Box; }
class Block { public string Speaker, Text; public RectangleF Box; public int Lines; public double Score; public string En; }

class Reader
{
    readonly OcrEngine ocr; readonly Matcher m; public readonly string Language;
    public Reader(Matcher matcher)
    {
        m = matcher;
        foreach (var l in new[] { "en-US", "en-GB", "en", "ko" }) if (ocr == null) { var g = new Language(l); if (OcrEngine.IsLanguageSupported(g)) { ocr = OcrEngine.TryCreateFromLanguage(g); Language = l; } }
        if (ocr == null) ocr = OcrEngine.TryCreateFromUserProfileLanguages();
        if (ocr == null) throw new Exception("윈도우 글자 인식 기능이 없습니다. 설정 > 시간 및 언어 > 언어에서 영어 또는 한국어의 '광학 문자 인식'을 추가해 주세요.");
    }

    public List<Line> Read(Bitmap src, RectangleF part, float zoom)
    {
        zoom = Math.Min(zoom, (OcrEngine.MaxImageDimension - 8) / Math.Max(part.Width, part.Height)); // 이보다 크면 인식기가 빈 결과를 준다
        int w = (int)(part.Width * zoom), h = (int)(part.Height * zoom); byte[] px;
        using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(src, new RectangleF(0, 0, w, h), part, GraphicsUnit.Pixel); }
            var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); px = new byte[w * h * 4];
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d);
            // 색 글씨도 잘 읽히게 밝기만 남긴다
            for (int i = 0; i < px.Length; i += 4) { byte v = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2])); px[i] = px[i + 1] = px[i + 2] = v; px[i + 3] = 255; }
        }
        var res = new List<Line>();
        using (var s = SoftwareBitmap.CreateCopyFromBuffer(Windows.Security.Cryptography.CryptographicBuffer.CreateFromByteArray(px), BitmapPixelFormat.Bgra8, w, h, BitmapAlphaMode.Premultiplied))
        {
            var t = ocr.RecognizeAsync(s); while (t.Status == Windows.Foundation.AsyncStatus.Started) System.Threading.Thread.Sleep(2);
            foreach (var l in t.GetResults().Lines)
            {
                // 멀리 떨어진 낱말은 다른 줄로 본다
                Line cur = null;
                foreach (var x in l.Words)
                {
                    var r = new RectangleF((float)x.BoundingRect.X / zoom + part.X, (float)x.BoundingRect.Y / zoom + part.Y, (float)x.BoundingRect.Width / zoom, (float)x.BoundingRect.Height / zoom);
                    if (cur != null && r.X - cur.Box.Right > 1.6f * Math.Max(r.Height, cur.Box.Height)) cur = null;
                    if (cur == null) { cur = new Line { Text = x.Text, Box = r }; res.Add(cur); }
                    else { cur.Text += " " + x.Text; cur.Box = RectangleF.Union(cur.Box, r); }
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
            if (row == null) res.Add(x); else { row.Text += " " + x.Text; row.Box = RectangleF.Union(row.Box, x.Box); }
        }
        return res.OrderBy(q => q.Box.Y).ToList();
    }

    // "이름: 대사"에서 이름을 떼고 대조한다. 쌍점을 못 읽었으면 아는 이름일 때만 뗀다.
    Block Speech(string t)
    {
        Block best = null; var w = t.Split(' '); double all = 0;
        for (int k = 0; k <= 4 && k < w.Length; k++)
        {
            string head = string.Join(" ", w.Take(k)).TrimEnd(':', ';', '.', ' '), body = string.Join(" ", w.Skip(k));
            var h = m.Find(body); if (h == null || Matcher.Norm(h.En).Length < 4) continue;
            string sp = null; double s = h.Score; if (k == 0) all = s;
            // 쌍점이 없는데 통째로 읽어도 그만큼 맞으면, 첫 낱말은 이름이 아니라 대사의 일부다 ("Legend tell that...")
            if (k > 0 && !Regex.IsMatch(w[k - 1], "[:;]$") && all >= h.Score) continue;
            if (k > 0) { var n = m.Find(head); if (n != null && n.Ko.Length <= 24) { sp = n.Ko; s += 0.15; } else if (w[k - 1].EndsWith(":")) { sp = head; s -= 0.02 * k; } else continue; }
            if (best == null || s > best.Score) best = new Block { Speaker = sp, Text = h.Ko, En = h.En, Score = s };
        }
        return best;
    }

    static bool Follows(Line a, Line b)
    {
        float h = Math.Max(a.Box.Height, b.Box.Height), gap = b.Box.Y - a.Box.Bottom;
        if (gap > h * 1.1f || gap < -h * 0.6f) return false;
        return Math.Abs(a.Box.X - b.Box.X) < h * 2.5f || Math.Abs(a.Box.X + a.Box.Width / 2 - b.Box.X - b.Box.Width / 2) < h * 2.5f;
    }

    public List<Block> Translate(List<Line> lines, bool speech, int maxLines)
    {
        var res = new List<Block>(); var used = new bool[lines.Count];
        for (int i = 0; i < lines.Count; i++)
        {
            if (used[i]) continue;
            var chain = new List<int> { i };
            for (int j = i + 1; j < lines.Count && chain.Count < maxLines; j++) if (!used[j] && Follows(lines[chain[chain.Count - 1]], lines[j])) chain.Add(j);
            Block best = null;
            for (int n = chain.Count; n >= 1; n--)
            {
                string t = string.Join(" ", chain.Take(n).Select(c => lines[c].Text)); Block b;
                if (speech) b = Speech(t); else { var h = m.Find(t); b = h == null ? null : new Block { Text = h.Ko, En = h.En, Score = h.Score }; }
                if (b != null && (best == null || b.Score > best.Score + 0.03)) { b.Lines = n; best = b; }
            }
            if (best == null) continue;
            best.Box = lines[i].Box;
            for (int n = 0; n < best.Lines; n++) { used[chain[n]] = true; best.Box = RectangleF.Union(best.Box, lines[chain[n]].Box); }
            res.Add(best);
        }
        return res;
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
        using (var b = grab(SubtitleArea(s))) l = Translate(Join(Read(b, new RectangleF(0, 0, b.Width, b.Height), Math.Max(1f, 1620f / s.Height))), true, 6);
        l.ForEach(x => x.Box.Offset(SubtitleArea(s).Location)); if (l.Count > 0) return l;
        using (var b = grab(CinematicArea(s))) l = Translate(Join(Read(b, new RectangleF(0, 0, b.Width, b.Height), Math.Max(1f, 1620f / s.Height))), true, 4);
        l.RemoveAll(x => Matcher.Norm(x.En).Length < 18); l.ForEach(x => x.Box.Offset(CinematicArea(s).Location)); wide = l.Count > 0; return l;
    }
    public Block Objective(Size s, Func<RectangleF, Bitmap> grab)
    {
        Block o; using (var b = grab(ObjectiveArea(s))) o = Translate(Read(b, new RectangleF(0, 0, b.Width, b.Height), Math.Max(1f, 1620f / s.Height)), false, 2).OrderByDescending(x => x.Score).FirstOrDefault();
        if (o != null) o.Box.Offset(ObjectiveArea(s).Location); return o;
    }
    public List<Block> Whole(Bitmap b)
    {
        var a = new RectangleF(0, 0, b.Width, b.Height); var lines = Read(b, a, Zoom(b, a)); var res = Translate(lines, false, 10); int left = 24;
        // 못 알아본 줄은 크게 늘려 한 번 더 읽는다
        foreach (var l in lines.Where(x => x.Text.Length > 3 && !res.Any(r => r.Box.IntersectsWith(x.Box))).ToList())
        {
            if (left-- == 0) break;
            var c = RectangleF.Intersect(a, RectangleF.Inflate(l.Box, l.Box.Height, l.Box.Height * 0.5f));
            foreach (float z in new[] { 1f, 2.6f })
            {
                var t = Translate(Read(b, c, Math.Max(z, 44f / c.Height)), false, 1).Where(r => !res.Any(q => q.Box.IntersectsWith(r.Box))).ToList();
                if (t.Count > 0) { res.AddRange(t); break; }
            }
        }
        return res;
    }
    static float Zoom(Bitmap b, RectangleF a) { float z = Math.Max(1f, 1620f / b.Height); return Math.Min(z, (OcrEngine.MaxImageDimension - 8) / Math.Max(a.Width, a.Height)); }
}
