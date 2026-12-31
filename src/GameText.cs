// 게임과 창작마당 한글패치에서 문장표를 읽는다. 어떤 파일에도 쓰지 않는다.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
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
