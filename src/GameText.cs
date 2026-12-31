// 게임과 창작마당 한글패치에서 문장표를 읽는다. 어떤 파일에도 쓰지 않는다.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

static class GameText
{
    const ulong StringsType = 0x0D972BAB10B40FD3UL; const uint TableMagic = 0x3E85F3AE;
    public const string TextBundle = "ab0abf5ac607baf5", KoreanMod = "2430437198";

    public static byte[] Unpack(string path, Zstd z, int maxChunks)
    {
        var outp = new MemoryStream();
        using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var r = new BinaryReader(f))
        {
            uint kind = r.ReadUInt32(); r.ReadInt64();
            if (kind != 0xF0000006 && kind != 0xF0000007) throw new InvalidDataException("모르는 묶음 형식: " + Path.GetFileName(path));
            var buf = new byte[1 << 19];
            for (int n = 0; f.Position + 4 <= f.Length && (maxChunks == 0 || n < maxChunks); n++)
            {
                int k = r.ReadInt32(); if (k <= 0) break;
                var c = r.ReadBytes(k); int got;
                if (k == 65536) { outp.Write(c, 0, k); continue; }
                if (kind == 0xF0000007) got = z.Decode(c, k, buf);
                else
                    using (var d = new DeflateStream(new MemoryStream(c, 2, k - 2), CompressionMode.Decompress))
                    { got = 0; int g; while ((g = d.Read(buf, got, buf.Length - got)) > 0) got += g; }
                outp.Write(buf, 0, got);
            }
        }
        return outp.ToArray();
    }

    public static List<Dictionary<uint, string>> Tables(byte[] d)
    {
        var res = new List<Dictionary<uint, string>>();
        for (int i = 0; i + 8 < d.Length; i++)
        {
            if (d[i] != 0xAE || BitConverter.ToUInt32(d, i) != TableMagic) continue;
            int n = BitConverter.ToInt32(d, i + 4);
            if (n <= 0 || n > 1000000 || i + 8L + n * 8L > d.Length) continue;
            var t = new Dictionary<uint, string>(n);
            for (int k = 0; k < n; k++)
            {
                int s = i + BitConverter.ToInt32(d, i + 12 + k * 8), e = s;
                if (s < i || s >= d.Length) { t = null; break; }
                while (e < d.Length && d[e] != 0) e++;
                t[BitConverter.ToUInt32(d, i + 8 + k * 8)] = Encoding.UTF8.GetString(d, s, e - s);
            }
            if (t != null) { res.Add(t); i += 7 + n * 8; }
        }
        return res;
    }

    static bool HasTable(byte[] head)
    {
        for (int i = 0; i + 8 <= head.Length; i++) if (head[i] == 0xD3 && BitConverter.ToUInt64(head, i) == StringsType) return true;
        return false;
    }

    // 표는 한 자료마다 영어가 맨 앞에 오고 다른 언어가 이어진다. 같은 번호가 이미 있으면 영어가 먼저 들어간 것이다.
    public static Dictionary<uint, string> English(string game)
    {
        string b = Path.Combine(game, "bundle"); var z = new Zstd(File.ReadAllBytes(Path.Combine(b, "compression.dictionary")));
        var files = new List<string>(); string known = Path.Combine(b, TextBundle);
        if (File.Exists(known) && HasTable(Unpack(known, z, 1))) files.Add(known);
        else
            foreach (var f in Directory.GetFiles(b))
                if (Path.GetExtension(f) == "" && Path.GetFileName(f).Length == 16)
                    try { if (HasTable(Unpack(f, z, 1))) files.Add(f); } catch (InvalidDataException) { }
        var en = new Dictionary<uint, string>();
        foreach (var f in files)
            foreach (var t in Tables(Unpack(f, z, 0)))
                foreach (var kv in t) if (!en.ContainsKey(kv.Key)) en[kv.Key] = kv.Value;
        return en;
    }

    public static Dictionary<uint, string> Korean(string modFolder)
    {
        var ko = new Dictionary<uint, string>();
        foreach (var f in Directory.GetFiles(modFolder, "*.mod_bundle"))
            foreach (var t in Tables(Unpack(f, null, 0)))
                foreach (var kv in t) if (Regex.IsMatch(kv.Value, "[가-힣]")) ko[kv.Key] = kv.Value;
        return ko;
    }

    // 추가 번역: 한 줄에 "번호(16진수) 탭 한글"
    public static void Extra(string path, Dictionary<uint, string> ko, bool replace)
    {
        if (!File.Exists(path)) return;
        foreach (var l in File.ReadAllLines(path, Encoding.UTF8))
        {
            int t = l.IndexOf('\t'); uint id;
            if (t > 0 && uint.TryParse(l.Substring(0, t), System.Globalization.NumberStyles.HexNumber, null, out id) && (replace || !ko.ContainsKey(id)))
                ko[id] = l.Substring(t + 1).Replace("\\n", "\n");
        }
    }

    // 용어표: 영어 조건에 맞는 문장에서 한글 용어를 바꾸고, 받침이 달라지면 뒤의 조사도 맞춘다
    public static int Terms(string path, Dictionary<uint, string> en, Dictionary<uint, string> ko)
    {
        if (!File.Exists(path)) return 0; int n = 0;
        var rule = File.ReadAllLines(path, Encoding.UTF8).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t')).Where(p => p.Length == 3).Select(p => new { If = new System.Text.RegularExpressions.Regex(p[0]), Old = p[1], New = p[2] }).ToList();
        foreach (var id in ko.Keys.ToList())
        {
            string e, k = ko[id], k0 = k; if (!en.TryGetValue(id, out e)) continue;
            foreach (var r in rule) if (k.IndexOf(r.Old, StringComparison.Ordinal) >= 0 && r.If.IsMatch(e)) k = Swap(k, r.Old, r.New);
            if (k != k0) { ko[id] = k; n++; }
        }
        return n;
    }
    static int Final(string w) { char c = w[w.Length - 1]; return c < 0xAC00 || c > 0xD7A3 ? 0 : (c - 0xAC00) % 28; }
    static string Swap(string k, string old, string now)
    {
        int a = Final(old), b = Final(now); string pat = System.Text.RegularExpressions.Regex.Escape(old) + @"(으로|로|은|는|이여|여|이랑|랑|이나|나|을|를|과|와|이|가|아|야)?(?=([가-힣]?))";
        return System.Text.RegularExpressions.Regex.Replace(k, pat, m =>
        {
            string j = m.Groups[1].Value; bool end = m.Groups[2].Value == "", closed = b != 0; if (j == "") return now + (closed && a == 0 && System.Text.RegularExpressions.Regex.IsMatch(k.Substring(m.Index + m.Length), "^(다|라|네|군|로군|었|거든|지|고|잖|더|니|면|구|던|죠|요|예|에요)(?!리|른)") && !System.Text.RegularExpressions.Regex.IsMatch(k.Substring(m.Index + m.Length), "^(다운|네들)") ? "이" : "");
            if ((a != 0) == closed && j != "로" && j != "으로") return now + j;
            if (j == "로" || j == "으로") { if (!end && m.Groups[2].Value == "군") return now + (closed ? "이로" : "로"); return now + (closed && b != 8 ? "으로" : "로"); }
            if (j == "이" && !end) return now + (closed ? "이" : m.Groups[2].Value == "야" || m.Groups[2].Value == "다" || m.Groups[2].Value == "라" || m.Groups[2].Value == "로" || m.Groups[2].Value == "군" || m.Groups[2].Value == "네" ? "" : "이");
            if (j == "야" && closed) return now + (k.Substring(m.Index).IndexOf(',') == m.Length || (m.Index > 0 && k.LastIndexOf(',', m.Index) == m.Index - 2) ? "아" : "이야");
            if (!end && j != "이랑" && j != "랑") return now + j;
            var to = closed ? new Dictionary<string, string> { { "는", "은" }, { "가", "이" }, { "를", "을" }, { "와", "과" }, { "여", "이여" }, { "랑", "이랑" }, { "나", "이나" } } : new Dictionary<string, string> { { "은", "는" }, { "이", "가" }, { "을", "를" }, { "과", "와" }, { "아", "야" }, { "이여", "여" }, { "이랑", "랑" }, { "이나", "나" } };
            string t; return now + (to.TryGetValue(j, out t) ? t : j);
        });
    }

    public static string FindGame()
    {
        foreach (var lib in Libraries()) { var g = Path.Combine(lib, @"steamapps\common\Warhammer Vermintide 2"); if (Directory.Exists(Path.Combine(g, "bundle"))) return g; }
        return null;
    }
    public static string FindMod()
    {
        foreach (var lib in Libraries()) { var g = Path.Combine(lib, @"steamapps\workshop\content\552500\" + KoreanMod); if (Directory.Exists(g) && Directory.GetFiles(g, "*.mod_bundle").Length > 0) return g; }
        return null;
    }
    static IEnumerable<string> Libraries()
    {
        var steam = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string ?? @"C:\Program Files (x86)\Steam";
        yield return steam;
        string v = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
        if (File.Exists(v)) foreach (Match m in Regex.Matches(File.ReadAllText(v), "\"path\"\\s+\"([^\"]+)\"")) yield return m.Groups[1].Value.Replace(@"\\", @"\");
    }
}
