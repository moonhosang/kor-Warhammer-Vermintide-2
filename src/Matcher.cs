// OCR로 읽은 영어와 게임 문장을 대조해 한글을 찾는다. OCR 오독을 견디도록 세 글자 색인과 편집 거리를 쓴다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

class Hit { public string En, Ko; public double Score; public int Id; public bool Risky; } // Risky: 화면에서 읽은 숫자에 기댄 결과라 다시 확인해야 한다

class Matcher
{
    readonly List<string> en = new List<string>(), ko = new List<string>(), key = new List<string>();
    readonly Dictionary<string, int> exact = new Dictionary<string, int>();
    readonly Dictionary<int, List<int>> grams = new Dictionary<int, List<int>>();
    readonly System.Threading.ThreadLocal<int[]> counts; readonly List<List<string[]>> same = new List<List<string[]>>(); // 영어가 같은 문장들: {원문, 한글, 횟수}
    static readonly Regex Slot = new Regex(@"%[\d.]*[sdfi](?:%%)?|\d+(?:\.\d+)?"), Num = new Regex(@"\d+(?:[.,]\d+)?"), Tag = new Regex(@"\{#[^}]*\}"), Key = new Regex(@"\$[^;\s]*;\w*:?");
    public int Count { get { return en.Count; } }

    public Matcher(Dictionary<uint, string> e, Dictionary<uint, string> k)
    {
        // 같은 영어 문장이 여러 번호에 있으면 한글이 있는 쪽을 함께 쓴다
        foreach (var kv in e)
        {
            string t; if (!k.TryGetValue(kv.Key, out t) || !Regex.IsMatch(t, "[가-힣]")) continue;
            string n = Norm(kv.Value); if (n.Length < 2) continue;
            int id; string ce = Clean(kv.Value), ck = Fix(kv.Value, Clean(t));
            if (exact.TryGetValue(n, out id))
            {
                var v = same[id].FirstOrDefault(x => x[0] == ce && x[1] == ck);
                if (v != null) v[2] = (int.Parse(v[2]) + 1).ToString(); else same[id].Add(new[] { ce, ck, "1" }); continue;
            }
            same.Add(new List<string[]> { new[] { ce, ck, "1" } });
            id = en.Count; exact[n] = id; en.Add(ce); ko.Add(ck); key.Add(n);
            foreach (int g in Grams(n)) { List<int> l; if (!grams.TryGetValue(g, out l)) grams[g] = l = new List<int>(); l.Add(id); }
        }
        counts = new System.Threading.ThreadLocal<int[]>(() => new int[en.Count]);
    }

    static string Clean(string s) { return Regex.Replace(Key.Replace(Tag.Replace(s, ""), "[키]").Replace("[[키]]", "[키]"), @"\[키\]\s*키", "지정한 키").Trim(); }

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

    public static int Distance(string a, string b, int max)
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

    readonly Dictionary<string, Hit> memo = new Dictionary<string, Hit>();
    public Hit Find(string text)
    {
        Hit h; lock (memo) { if (memo.TryGetValue(text, out h)) return h; }
        string t = Digits(text); h = Look(t) ?? Compose(t); lock (memo) { if (memo.Count > 30000) memo.Clear(); memo[text] = h; } return h;
    }
    // "IO.O%"처럼 숫자 자리에서 글자로 읽힌 것을 되돌린다
    static string Digits(string s) { s = Regex.Replace(s, @"(?<=[A-Za-z] )(?:011|이1|\(기1)(?=[\s:,.]|$)", "on"); s = Regex.Replace(s, @"(?<=[A-Za-z] )\(규(?=\s)", "of");
        // 영어에 끼어든 한글이나 로마 숫자는 깨진 글자다. 거기 바로 붙은 1이나 0도 숫자로 세지 않는다. 낱말은 남긴다
        s = Regex.Replace(s, @"(?<=[가-힣ㄱ-ㅣⅠ-ⅿ一-龥])\d(?![\d.,/%])|(?<![\d.,/])\d(?=[가-힣ㄱ-ㅣⅠ-ⅿ一-龥])", ""); s = Regex.Replace(s, @"(?<=[\dIlOo|][.,][\dIlOo|])(?:96|9/0|0/0|9b)(?!\d)", "%"); return Regex.Replace(s, @"(?<![A-Za-z\d.])[\dIlOo|]{1,3}[.,][\dIlOo|]{1,2}(?=\s?%)", m => m.Value.Replace('I', '1').Replace('l', '1').Replace('|', '1').Replace('O', '0').Replace('o', '0').Replace(',', '.')); }

    // 게임이 조각을 이어 붙여 만든 글을 풀어서 옮긴다. 조각 하나라도 모르면 옮기지 않는다
    //   +5.0% Attack Speed (3.0% - 5.0%)      문장 (범위)
    //   Wide Sweeps, Crowd Control            낱말, 낱말
    //   Item equipped on: Pyromancer (1), ... 이름표: 낱말 (번호), 낱말
    Hit Compose(string text)
    {
        string t = Regex.Replace(text, @"^[^A-Za-z\d+]+", "").Trim(); if (t.Length < 6) return null; Hit h;
        var r = Regex.Match(t, @"^(.*[A-Za-z.])\s*\(\s*(\d+(?:\.\d+)?)(%?)\s*[-–—~]\s*(\d+(?:\.\d+)?)(%?)\s*\)$");
        if (r.Success)
        {
            // 값은 범위 안에 있어야 한다. 아니면 어느 숫자인가를 잘못 읽은 것이다
            var got = Numbers(r.Groups[1].Value); double lo = Num1(r.Groups[2].Value), hi = Num1(r.Groups[4].Value); if (r.Groups[3].Value != r.Groups[5].Value || lo > hi || got.Count != 1 || Num1(got[0]) < lo || Num1(got[0]) > hi) return null;
            h = Look(r.Groups[1].Value); return h == null ? null : new Hit { Id = h.Id, En = h.En + " ( - )", Ko = h.Ko + " (" + r.Groups[2].Value + r.Groups[3].Value + " - " + r.Groups[4].Value + r.Groups[5].Value + ")", Score = h.Score, Risky = true };
        }
        // [E]OPEN     [키] 할 일
        var key = Regex.Match(text.Trim(), @"^([\[(][A-Za-z0-9 ]{1,8}[\])])\s*([A-Za-z].*)$"); if (key.Success) { h = Look(key.Groups[2].Value); return h == null || h.Risky || h.Score < 0.95 ? null : new Hit { Id = h.Id, En = h.En, Ko = "[" + key.Groups[1].Value.Trim('[', ']', '(', ')') + "] " + h.Ko, Score = h.Score }; }
        string head = "", en = "", rest = t; var l = Regex.Match(t, @"^([A-Za-z][^:,.!?]{2,34}):\s*(\S.*)$");
        if (l.Success) { h = Look(l.Groups[1].Value); if (h == null || h.Risky) return null; head = h.Ko.TrimEnd(':', ' ') + ": "; en = h.En + ": "; rest = l.Groups[2].Value; }
        var part = Regex.Split(rest, @"\s*,\s*"); if (part.Length < 2 && head == "") return null; var ko1 = new List<string>(); var en1 = new List<string>(); bool risky = false;
        foreach (var p in part)
        {
            var q = Regex.Match(p, @"^(\S.*?)\s*(\(\d{1,2}\))?$"); string w = q.Groups[1].Value; if (!Regex.IsMatch(w, @"^[A-Za-z][A-Za-z' -]+$")) return null;
            h = Look(char.ToUpperInvariant(w[0]) + w.Substring(1)); if (h == null || h.Risky || h.Score < 0.9 || Norm(h.En).Length < 3 || Regex.IsMatch(h.En, "[.!?]$") && same[h.Id].All(x => Regex.IsMatch(x[0], "[.!?]$"))) return null;
            ko1.Add(h.Ko.TrimEnd('.') + (q.Groups[2].Success ? " " + q.Groups[2].Value : "")); en1.Add(h.En); risky |= q.Groups[2].Success;
        }
        // 번호는 모든 낱말에 붙거나 하나도 없어야 하고, 이름표 없는 목록에는 번호가 없다. 아니면 긴 목록의 토막이다
        int numbered = part.Count(p => Regex.IsMatch(p, @"\(\d{1,2}\)$")); if (numbered != 0 && (numbered != part.Length || head == "")) return null;
        return new Hit { Id = -1, En = en + string.Join(", ", en1), Ko = head + string.Join(", ", ko1), Score = 1, Risky = risky };
    }
    static double Num1(string s) { return double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }

    Hit Look(string text)
    {
        string n = Norm(text); int id; if (n.Length < 2) return null;
        if (exact.TryGetValue(n, out id)) return Make(id, 1, text);
        // U를 CI로, M을 RN으로 읽는 일이 잦다
        foreach (var alt in new[] { n.Replace("cl", "u"), n.Replace("rn", "m"), n.Replace("vv", "w"), n.Replace("ll", "u") }) if (alt != n && exact.TryGetValue(alt, out id)) return Make(id, 0.95, text);
        if (n.Length < 5) return null;
        {
            var count = counts.Value; var touched = new List<int>(); int gs = 0;
            foreach (int g in Grams(n))
            {
                gs++; List<int> l; if (!grams.TryGetValue(g, out l)) continue;
                foreach (int i in l) { if (count[i]++ == 0) touched.Add(i); }
            }
            double need = Need(n.Length), best = 0, second = 0; int bi = -1;
            // 편집 거리가 d면 세 글자 조각은 많아야 3d개 달라진다. 그보다 덜 겹치는 문장은 닮을 수 없으므로 재지 않는다
            int least = Math.Max(1, (int)(gs - 3 * ((1 - need) * n.Length / need + 1)));
            foreach (int i in touched.Where(x => count[x] >= least && Math.Abs(key[x].Length - n.Length) <= (1 - need) * Math.Max(key[x].Length, n.Length) + 1)
                                     .OrderByDescending(x => 2.0 * count[x] / (gs + key[x].Length)).Take(24))
            {
                int m = Math.Max(n.Length, key[i].Length), d = Distance(n, key[i], (int)((1 - need) * m) + 1);
                double s = 1 - (double)d / m; if (s > best) { if (bi >= 0 && ko[bi] != ko[i]) second = best; best = s; bi = i; } else if (s > second && bi >= 0 && ko[bi] != ko[i]) second = s;
            }
            foreach (int i in touched) count[i] = 0;
            // 닮은 문장(one-handed / two-handed)이 거의 같은 점수면 고르지 않는다
            return bi >= 0 && best >= need && (best > 0.985 || best - second > (best < 0.9 && n.Length < 24 ? 0.08 : 0.02)) ? Make(bi, best, text) : null;
        }
    }

    // 긴 글의 일부만 보일 때(불러오기 화면에서 위로 흘러가는 임무 설명) 그 글 전체를 찾는다. 세 글자 조각이 가장 많이 담긴 긴 글이고, 다른 글과 뚜렷이 차이 나야 한다
    public Hit Part(IEnumerable<string> lines)
    {
        var rows = lines.Select(Norm).Where(n => n.Length >= 8).Select(n => Grams("`" + n).ToList()).ToList(); if (rows.Count == 0) return null; var count = new Dictionary<int, int[]>();
        for (int r = 0; r < rows.Count; r++) foreach (int g in rows[r]) { List<int> l; if (grams.TryGetValue(g, out l)) foreach (int i in l) if (key[i].Length >= 70) { int[] c; if (!count.TryGetValue(i, out c)) count[i] = c = new int[rows.Count]; c[r]++; } }
        if (count.Count == 0) return null; var top = count.OrderByDescending(x => x.Value.Sum()).Take(8).ToList(); int id = top[0].Key;
        // 깨져서 이 글과 거의 닮지 않은 줄은 빼고 잰다
        var good = Enumerable.Range(0, rows.Count).Where(r => top[0].Value[r] >= 0.45 * rows[r].Count).ToList(); int all = good.Sum(r => rows[r].Count); if (all < 20) return null;
        Func<int[], double> share = c => good.Sum(r => c[r]) / (double)all; double best = share(top[0].Value);
        if (best < 0.6 || top.Any(x => ko[x.Key] != ko[id] && best - share(x.Value) < 0.15)) return null; return Make(id, best, en[id]);
    }

    static char Tail(string s) { s = s.TrimEnd(); return s.Length > 0 && ".!?…".IndexOf(s[s.Length - 1]) >= 0 ? s[s.Length - 1] : ' '; }
    Hit Make(int id, double score, string seen)
    {
        // 인식기는 %를 96, 9/0, 0/0, 9b로 자주 읽는다. 원문에서 %가 붙는 문장이면 먼저 되돌린다 ("5096" -> "50%")
        if (same[id].Any(x => Regex.IsMatch(x[0], @"(%[\d.]*[sdfi]%%|\d%)"))) seen = Regex.Replace(seen, @"(?<![\d.])(\d+(?:[.,]\d+)?) ?(?:96|[09oO] ?[/lI] ?[0oO9b]|9b|[0oO]/[0oO])(?![\d%])", "$1%");
        // 틀린 한글은 영어보다 나쁘다. 문장에 박힌 숫자는 게임 문장표를 믿고, 화면에서 읽은 숫자는 어느 문장인지 가리는 데와 빈자리(%d)를 채우는 데만 쓴다.
        var got = Numbers(seen); char tail = Tail(seen); var list = same[id];
        var fit = list.Where(x => Fits(x[0], got)).ToList();
        // 화면에 숫자가 있으면 숫자 자리가 있는 문장이 먼저다. "+5.0% Attack Speed"를 제목 "Attack Speed"로 보지 않는다
        if (got.Count > 0 && fit.Any(x => Slot.IsMatch(x[0]))) fit = fit.Where(x => Slot.IsMatch(x[0])).ToList();
        if (fit.Count == 0)
        {
            // 숫자를 잘못 읽었다. 숫자가 다른 후보가 또 있거나 빈자리를 채워야 하면 알 수 없으므로 영어로 둔다
            if (list.Any(x => x[0].IndexOf('%') >= 0 && Slot.Matches(x[0]).Cast<Match>().Any(m => m.Value[0] == '%')) || list.Select(x => string.Join(" ", Numbers(x[0]))).Distinct().Count() > 1) return null;
            fit = list;
        }
        var v = fit.OrderByDescending(x => (x[0].IndexOf('%') < 0 || !Slot.Matches(x[0]).Cast<Match>().Any(m => m.Value[0] == '%') ? 8 : 0) + (got.Count > 0 && Regex.IsMatch(x[0], @"%[\d.]*[dfi]") ? 6 : 0) + (Tail(x[0]) == tail ? 4 : 0) + (x[1].EndsWith("*") ? 0 : 2) + Math.Min(9, int.Parse(x[2])) * 0.2).First();
        string k = Fill(v[0], v[1], seen); if (k == null) return null;
        // 화면에 실제로 적힌 키가 하나 읽혔으면 그 키를 쓴다
        if (v[0].IndexOf("[키]") >= 0) { var q = Regex.Matches(seen, @"\[([A-Z0-9]{1,5})\]"); if (q.Count == 1 && Regex.Matches(v[0], @"\[키\]").Count == 1) k = k.Replace("지정한 키", q[0].Value + " 키").Replace("[키]", q[0].Value); }
        // "Lobbies Found: 50"처럼 문장 뒤에 게임이 붙인 숫자는 모양이 온전할 때만 살린다
        bool risky = Slot.IsMatch(v[0]) && (v[0].IndexOf('%') >= 0 && Regex.IsMatch(v[0], @"%[\d.]*[sdfi]") || list.Select(x => string.Join(" ", Numbers(x[0]))).Distinct().Count() > 1);
        if (got.Count > 0 && Numbers(v[0]).Count == 0 && !Slot.IsMatch(v[0]) && Tail(v[0]) == ' ')
        {
            var rest = Regex.Match(seen.TrimEnd(), @"(?<=[A-Za-z:)]\s*)(:?)\s*(\d{1,2}(?::\d\d){1,2}|\d+ ?/ ?\d+|\d+%?)$"); if (!rest.Success) return score == 1 && v[0].Any(char.IsDigit) ? new Hit { Id = id, En = v[0], Ko = k, Score = score } : null;
            bool colon = rest.Groups[1].Value != "" || seen.Substring(0, rest.Index).TrimEnd().EndsWith(":"); k = k.TrimEnd(':', ' ') + (colon ? ": " : " ") + rest.Groups[2].Value; risky = true;
        }
        return new Hit { Id = id, En = v[0], Ko = k, Score = score, Risky = risky };
    }

    // 낱말에 붙지 않은 수만 센다. 자릿수 쉼표는 없앤다
    static List<string> Numbers(string s) { return Regex.Matches(Regex.Replace(Regex.Replace(s, @"%[\d.]*[sdfi]", " "), @"(?<=\d),(?=\d{3})", ""), @"(?<![A-Za-z\d])\d+(?:[.,]\d+)?").Cast<Match>().Select(m => m.Value.Replace(',', '.')).ToList(); }
    // %d는 정수, %.1f는 소수 한 자리다. 0이 앞에 붙은 수도 잘못 읽은 것이다
    static bool Shape(string slot, string n)
    {
        if (n.Length > 1 && n[0] == '0' && n[1] != '.') return false;
        var f = Regex.Match(slot, @"\.(\d)f"); if (f.Success) return Regex.IsMatch(n, f.Groups[1].Value == "0" ? @"^\d+$" : @"^\d+\.\d{" + f.Groups[1].Value + "}$");
        return !slot.EndsWith("d") && !slot.EndsWith("i") || n.IndexOf('.') < 0;
    }
    static bool Fits(string e, List<string> got)
    {
        // 원문의 수와 빈자리를 차례로 맞춰 본다
        var want = Regex.Matches(Regex.Replace(e, @"(?<=\d),(?=\d{3})", ""), @"%[\d.]*[sdfi]|(?<![A-Za-z\d])\d+(?:[.,]\d+)?").Cast<Match>().Select(m => m.Value.Replace(',', '.')).Where(x => !(x[0] == '%' && x.EndsWith("s"))).ToList();
        if (want.Count == 0) return got.Count == 0 || !Regex.IsMatch(e, "[.!?]$"); // 제목 뒤에는 게임이 수를 붙이기도 한다
        return want.Count == got.Count && !want.Where((w, i) => w[0] != '%' ? w != got[i] : !Shape(w, got[i])).Any();
    }

    // 숫자마다 그 앞에 있는 글자 수
    static List<int> Places(string s, string pat) { var ms = Regex.Matches(s, pat).Cast<Match>().ToList(); return ms.Select(m => { int n = 0; for (int i = 0; i < m.Index; i++) if (char.IsLetter(s[i]) && !ms.Any(q => i >= q.Index && i < q.Index + q.Length)) n++; return n; }).ToList(); }

    // 한글 문장의 빈자리(%d, %s)를 화면에서 읽은 값으로 채운다. 하나라도 확실하지 않으면 null
    string Fill(string e, string k, string seen)
    {
        var want = Regex.Matches(Regex.Replace(e, @"(?<=\d),(?=\d{3})", ""), @"%[\d.]*[sdfi]|(?<![A-Za-z\d])\d+(?:[.,]\d+)?").Cast<Match>().Select(m => m.Value).ToList(); var slots = want.Where(w => w[0] == '%').ToList();
        if (slots.Count == 0) return Regex.IsMatch(k, @"%[\d.]*[sdfi]") ? null : k.Replace("%%", "%");
        var val = new List<string>();
        if (slots.Any(s => s.EndsWith("s")))
        {
            string flat = Regex.Replace(e.Replace("%%", "%"), @"\s+", " "), pat = "^"; int at = 0;
            foreach (Match m in Regex.Matches(flat, @"%[\d.]*[sdfi]")) { pat += Regex.Escape(flat.Substring(at, m.Index - at)) + (m.Value.EndsWith("s") ? "(.+?)" : @"([\d.,]+)"); at = m.Index + m.Length; }
            var r = Regex.Match(Regex.Replace(seen, @"\s+", " ").Trim(), pat + Regex.Escape(flat.Substring(at)) + "$", RegexOptions.IgnoreCase); if (!r.Success) return null;
            for (int i = 0; i < slots.Count; i++) { string x = r.Groups[i + 1].Value; int id; if (slots[i].EndsWith("s") && exact.TryGetValue(Norm(x), out id) && same[id].Count == 1 && Numbers(x).Count == 0) x = ko[id]; val.Add(x); }
        }
        else
        {
            var got = Numbers(seen); if (got.Count != want.Count) return null;
            // 숫자는 있던 자리도 맞아야 한다. 뒤에 붙은 범위의 숫자를 앞의 빈자리에 넣지 않는다
            var at = Places(Regex.Replace(seen, @"(?<=\d),(?=\d{3})", ""), @"(?<![A-Za-z\d])\d+(?:[.,]\d+)?"); var to = Places(Regex.Replace(e, @"(?<=\d),(?=\d{3})", ""), @"%[\d.]*[sdfi]|(?<![A-Za-z\d])\d+(?:[.,]\d+)?"); if (at.Count != to.Count) return null;
            for (int i = 0; i < at.Count; i++) if (Math.Abs(at[i] - to[i]) > Math.Max(5, to[i] * 0.2)) return null;
            for (int i = 0; i < want.Count; i++) if (want[i][0] == '%') val.Add(got[i]);
        }
        var used = new bool[slots.Count]; bool ok = true;
        string o = Regex.Replace(k, @"%[\d.]*[sdfi]", m =>
        {
            int f = -1;
            for (int i = 0; i < slots.Count && f < 0; i++) if (!used[i] && slots[i] == m.Value) f = i;
            for (int i = 0; i < slots.Count && f < 0; i++) if (!used[i] && slots[i].EndsWith("s") == m.Value.EndsWith("s")) f = i;
            if (f < 0) { ok = false; return ""; } used[f] = true; return val[f];
        });
        return ok ? o.Replace("%%", "%") : null;
    }
}
