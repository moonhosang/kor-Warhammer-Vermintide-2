// OCR로 읽은 영어와 게임 문장을 대조해 한글을 찾는다. OCR 오독을 견디도록 세 글자 색인과 편집 거리를 쓴다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

class Hit { public string En, Ko; public double Score; public int Id; }

class Matcher
{
    readonly List<string> en = new List<string>(), ko = new List<string>(), key = new List<string>();
    readonly Dictionary<string, int> exact = new Dictionary<string, int>();
    readonly Dictionary<int, List<int>> grams = new Dictionary<int, List<int>>();
    readonly int[] count;
    static readonly Regex Slot = new Regex(@"%[\d.]*[sdfi](?:%%)?|\d+(?:\.\d+)?"), Num = new Regex(@"\d+(?:[.,]\d+)?"), Tag = new Regex(@"\{#[^}]*\}"), Key = new Regex(@"\$[^;\s]*;");
    public int Count { get { return en.Count; } }

    public Matcher(Dictionary<uint, string> e, Dictionary<uint, string> k)
    {
        // 같은 영어 문장이 여러 번호에 있으면 한글이 있는 쪽을 함께 쓴다
        foreach (var kv in e)
        {
            string t; if (!k.TryGetValue(kv.Key, out t) || !Regex.IsMatch(t, "[가-힣]")) continue;
            string n = Norm(kv.Value); if (n.Length < 2 || exact.ContainsKey(n)) continue;
            int id = en.Count; exact[n] = id; en.Add(Clean(kv.Value)); ko.Add(Fix(kv.Value, Clean(t))); key.Add(n);
            foreach (int g in Grams(n)) { List<int> l; if (!grams.TryGetValue(g, out l)) grams[g] = l = new List<int>(); l.Add(id); }
        }
        count = new int[en.Count];
    }

    static string Clean(string s) { return Key.Replace(Tag.Replace(s, ""), "[키]").Trim(); }

    // 용어 통일: 브레토니아의 "the Lady"를 기존 한글패치가 "여제"로 옮긴 것을 바로잡는다
    static string Fix(string e, string k)
    {
        if (!Regex.IsMatch(e, @"\bLady\b") || k.IndexOf("여제", StringComparison.Ordinal) < 0) return k;
        var m = new Dictionary<string, string> { { "를", "을" }, { "가", "이" }, { "는", "은" }, { "와", "과" }, { "로", "으로" }, { "여", "이여" } };
        return Regex.Replace(k, "여제(를|가|는|와|로|여)?", x => "여인" + (x.Groups[1].Success ? m[x.Groups[1].Value] : ""));
    }

    // 글자만 남긴다. OCR이 자주 헷갈리는 글자는 하나로 합친다.
    public static string Norm(string s)
    {
        s = Key.Replace(Tag.Replace(s, " "), " "); s = Regex.Replace(s, @"%%|%[\d.]*[sdfi]", " ");
        s = Regex.Replace(s, @"(?<![A-Za-z])[\d.,:+/%-]+(?![A-Za-z])", " ");
        var b = new StringBuilder();
        foreach (char c0 in s.Normalize(NormalizationForm.FormD))
        {
            char c = char.ToLowerInvariant(c0);
            if (c == 'i' || c == '1' || c == '|') c = 'l'; else if (c == '0') c = 'o';
            if (c >= 'a' && c <= 'z') b.Append(c);
        }
        return b.ToString();
    }

    static IEnumerable<int> Grams(string n)
    {
        var seen = new HashSet<int>(); string p = "`" + n + "`";
        for (int i = 0; i + 3 <= p.Length; i++) { int g = p[i] << 16 | p[i + 1] << 8 | p[i + 2]; if (seen.Add(g)) yield return g; }
    }

    static int Distance(string a, string b, int max)
    {
        var p = new int[b.Length + 1]; var c = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) p[j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            c[0] = i; int low = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int v = Math.Min(Math.Min(p[j], c[j - 1]) + 1, p[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                c[j] = v; if (v < low) low = v;
            }
            if (low > max) return max + 1;
            var t = p; p = c; c = t;
        }
        return p[b.Length];
    }

    public static double Need(int len) { return len < 5 ? 1.0 : len < 9 ? 0.87 : len < 16 ? 0.8 : 0.74; }

    public Hit Find(string text)
    {
        string n = Norm(text); int id; if (n.Length < 2) return null;
        if (exact.TryGetValue(n, out id)) return Make(id, 1, text);
        if (n.Length < 5) return null;
        lock (count)
        {
            var touched = new List<int>(); int gs = 0;
            foreach (int g in Grams(n))
            {
                gs++; List<int> l; if (!grams.TryGetValue(g, out l)) continue;
                foreach (int i in l) { if (count[i]++ == 0) touched.Add(i); }
            }
            double need = Need(n.Length), best = 0; int bi = -1;
            foreach (int i in touched.Where(x => Math.Abs(key[x].Length - n.Length) <= (1 - need) * Math.Max(key[x].Length, n.Length) + 1)
                                     .OrderByDescending(x => 2.0 * count[x] / (gs + key[x].Length)).Take(24))
            {
                int m = Math.Max(n.Length, key[i].Length), d = Distance(n, key[i], (int)((1 - need) * m) + 1);
                double s = 1 - (double)d / m; if (s > best) { best = s; bi = i; }
            }
            foreach (int i in touched) count[i] = 0;
            return bi >= 0 && best >= need ? Make(bi, best, text) : null;
        }
    }

    Hit Make(int id, double score, string seen) { return new Hit { Id = id, En = en[id], Ko = Fill(en[id], ko[id], seen), Score = score }; }

    // 화면에 보이는 숫자와 이름을 한글 문장의 빈자리에 채운다
    string Fill(string e, string k, string seen)
    {
        var slots = Slot.Matches(e).Cast<Match>().Select(m => m.Value).ToList();
        if (slots.Count == 0) return k.Replace("%%", "%");
        var val = new string[slots.Count];
        if (slots.Any(s => s.Contains("s")))
        {
            string flat = Regex.Replace(e, @"\s+", " "), pat = "^"; int at = 0;
            foreach (Match m in Slot.Matches(flat)) { pat += Regex.Escape(flat.Substring(at, m.Index - at)) + (m.Value.Contains("s") ? "(.+?)" : @"([\d.,]+%?)"); at = m.Index + m.Length; }
            var r = Regex.Match(Regex.Replace(seen, @"\s+", " ").Trim(), pat + Regex.Escape(flat.Substring(at)) + "$", RegexOptions.IgnoreCase);
            if (r.Success) for (int i = 0; i < val.Length; i++) { val[i] = r.Groups[i + 1].Value.TrimEnd('%'); if (slots[i].Contains("s")) { int id; if (exact.TryGetValue(Norm(val[i]), out id)) val[i] = ko[id]; } }
        }
        var nums = Num.Matches(seen).Cast<Match>().Select(m => m.Value.Replace(',', '.')).ToList();
        var ns = Enumerable.Range(0, slots.Count).Where(i => !slots[i].Contains("s")).ToList();
        if (nums.Count == ns.Count) for (int i = 0; i < ns.Count; i++) if (val[ns[i]] == null) val[ns[i]] = nums[i];
        for (int i = 0; i < val.Length; i++) if (val[i] == null && slots[i][0] != '%') val[i] = slots[i];
        var used = new bool[slots.Count]; var ks = Slot.Matches(k).Cast<Match>().Select(m => m.Value).ToList();
        bool literal = ks.Count == slots.Count && slots.All(s => s[0] != '%') && ks.All(s => s[0] != '%');
        int seq = 0;
        string o = Slot.Replace(k, m =>
        {
            int j = seq++;
            if (literal) return val[j] ?? m.Value;
            string t = m.Value.Replace("%%", ""); int f = -1;
            if (m.Value[0] != '%') return m.Value;
            for (int i = 0; i < slots.Count && f < 0; i++) if (!used[i] && slots[i] == m.Value) f = i;
            for (int i = 0; i < slots.Count && f < 0; i++) if (!used[i] && slots[i][0] == '%' && slots[i].Contains("s") == t.Contains("s")) f = i;
            if (f < 0) return "…";
            used[f] = true; return (val[f] ?? "…") + (m.Value.EndsWith("%%") ? "%" : "");
        });
        return o.Replace("%%", "%");
    }
}
