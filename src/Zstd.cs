// zstd 해제기 (RFC 8878). 사전(dictionary)을 쓰는 프레임을 지원한다. 읽기 전용으로 게임 문장표를 푸는 데만 쓴다.
using System;
using System.IO;

class Fse
{
    public int Log; public byte[] Sym; public byte[] Bits; public ushort[] Base;

    public static Fse Rle(byte s) { return new Fse { Log = 0, Sym = new[] { s }, Bits = new byte[1], Base = new ushort[1] }; }

    public static Fse Build(short[] norm, int count, int log)
    {
        int size = 1 << log, high = size;
        var t = new Fse { Log = log, Sym = new byte[size], Bits = new byte[size], Base = new ushort[size] };
        var next = new int[count];
        for (int s = 0; s < count; s++)
            if (norm[s] == -1) { t.Sym[--high] = (byte)s; next[s] = 1; } else next[s] = norm[s];
        int step = (size >> 1) + (size >> 3) + 3, mask = size - 1, pos = 0;
        for (int s = 0; s < count; s++)
            for (int i = 0; i < norm[s]; i++)
            {
                t.Sym[pos] = (byte)s;
                do pos = (pos + step) & mask; while (pos >= high);
            }
        if (pos != 0) throw new InvalidDataException("FSE 표가 올바르지 않습니다");
        for (int i = 0; i < size; i++)
        {
            int n = next[t.Sym[i]]++, nb = log - Zstd.HighBit(n);
            t.Bits[i] = (byte)nb; t.Base[i] = (ushort)((n << nb) - size);
        }
        return t;
    }

    // 표 머리를 읽고 다음 위치를 돌려준다
    public static Fse Read(byte[] b, ref int p, int end, int maxLog, int maxSym)
    {
        int bit = 0, start = p;
        Func<int, int> rd = n =>
        {
            int v = 0;
            for (int i = 0; i < n; i++, bit++)
            {
                int q = start + (bit >> 3);
                if (q >= end) throw new InvalidDataException("FSE 머리가 잘렸습니다");
                v |= ((b[q] >> (bit & 7)) & 1) << i;
            }
            return v;
        };
        int log = rd(4) + 5;
        if (log > maxLog) throw new InvalidDataException("FSE 정밀도 초과");
        int remaining = 1 << log, sym = 0;
        var norm = new short[maxSym + 1];
        while (remaining > 0)
        {
            if (sym > maxSym) throw new InvalidDataException("FSE 기호 초과");
            int bits = Zstd.HighBit(remaining + 1) + 1;
            int low = (1 << (bits - 1)) - 1, thr = (1 << bits) - 1 - (remaining + 1);
            int v = rd(bits - 1);
            if (v >= thr) { v |= rd(1) << (bits - 1); if (v > low) v -= thr; }
            int pr = v - 1;
            remaining -= pr < 0 ? -pr : pr;
            norm[sym++] = (short)pr;
            if (pr == 0)
                for (; ; )
                {
                    int r = rd(2);
                    sym += r;
                    if (sym > maxSym + 1) throw new InvalidDataException("FSE 기호 초과");
                    if (r != 3) break;
                }
        }
        if (remaining != 0) throw new InvalidDataException("FSE 확률 합 오류");
        p = start + ((bit + 7) >> 3);
        return Build(norm, sym, log);
    }
}

// 뒤에서부터 읽는 비트열
class BackBits
{
    readonly byte[] b; readonly int s; public int Pos;
    public BackBits(byte[] buf, int start, int end)
    {
        if (end <= start || buf[end - 1] == 0) throw new InvalidDataException("비트열 끝 표시가 없습니다");
        b = buf; s = start; Pos = (end - start - 1) * 8 + Zstd.HighBit(buf[end - 1]);
    }
    public int Peek(int n)
    {
        if (n == 0) return 0;
        int from = Pos - n, sh = 0;
        if (from < 0) { sh = -from; if (sh >= n) return 0; n -= sh; from = 0; }
        int q = s + (from >> 3), off = from & 7; long v = 0;
        for (int i = 0, k = (off + n + 7) >> 3; i < k; i++) v |= (long)b[q + i] << (8 * i);
        return (int)((v >> off) & ((1L << n) - 1)) << sh;
    }
    public int Read(int n) { int v = Peek(n); Pos -= n; return v; }
}

class Huff
{
    public int Log; public byte[] Sym, Bits;

    public static Huff Read(byte[] b, ref int p, int end)
    {
        var w = new byte[256]; int n = 0, h = b[p++];
        if (h >= 128)
        {
            n = h - 127;
            for (int i = 0; i < n; i++) w[i] = (byte)((i & 1) == 0 ? b[p + i / 2] >> 4 : b[p + i / 2] & 15);
            p += (n + 1) / 2;
        }
        else
        {
            int e = p + h, q = p;
            var t = Fse.Read(b, ref q, e, 6, 255);
            var r = new BackBits(b, q, e);
            int s1 = r.Read(t.Log), s2 = r.Read(t.Log);
            for (; ; )
            {
                w[n++] = t.Sym[s1]; s1 = t.Base[s1] + r.Read(t.Bits[s1]);
                if (r.Pos < 0) { w[n++] = t.Sym[s2]; break; }
                w[n++] = t.Sym[s2]; s2 = t.Base[s2] + r.Read(t.Bits[s2]);
                if (r.Pos < 0) { w[n++] = t.Sym[s1]; break; }
                if (n > 253) throw new InvalidDataException("허프만 가중치 초과");
            }
            p = e;
        }
        int sum = 0;
        for (int i = 0; i < n; i++) if (w[i] > 0) sum += 1 << (w[i] - 1);
        int log = Zstd.HighBit(sum) + 1, left = (1 << log) - sum;
        if (log > 11 || (left & (left - 1)) != 0) throw new InvalidDataException("허프만 표 오류");
        w[n++] = (byte)(Zstd.HighBit(left) + 1);
        var u = new Huff { Log = log, Sym = new byte[1 << log], Bits = new byte[1 << log] };
        int at = 0;
        for (int k = 1; k <= log; k++)
            for (int s = 0; s < n; s++)
                if (w[s] == k)
                    for (int i = 0; i < 1 << (k - 1); i++, at++) { u.Sym[at] = (byte)s; u.Bits[at] = (byte)(log + 1 - k); }
        return u;
    }

    public void Decode(byte[] b, int start, int end, byte[] o, int at, int count)
    {
        var r = new BackBits(b, start, end);
        for (int i = 0; i < count; i++) { int v = r.Peek(Log); o[at + i] = Sym[v]; r.Pos -= Bits[v]; }
        if (r.Pos != 0) throw new InvalidDataException("허프만 비트열 길이 오류");
    }
}

class Zstd
{
    static readonly int[] LLb = { 0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,18,20,22,24,28,32,40,48,64,128,256,512,1024,2048,4096,8192,16384,32768,65536 };
    static readonly byte[] LLx = { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,1,1,1,2,2,3,3,4,6,7,8,9,10,11,12,13,14,15,16 };
    static readonly int[] MLb = { 3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,32,33,34,35,37,39,41,43,47,51,59,67,83,99,131,259,515,1027,2051,4099,8195,16387,32771,65539 };
    static readonly byte[] MLx = { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,1,1,1,2,2,3,3,4,4,5,7,8,9,10,11,12,13,14,15,16 };
    static readonly Fse DLL = Fse.Build(new short[] { 4,3,2,2,2,2,2,2,2,2,2,2,2,1,1,1,2,2,2,2,2,2,2,2,2,3,2,1,1,1,1,1,-1,-1,-1,-1 }, 36, 6);
    static readonly Fse DML = Fse.Build(new short[] { 1,4,3,2,2,2,2,2,2,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,-1,-1,-1,-1,-1,-1,-1 }, 53, 6);
    static readonly Fse DOF = Fse.Build(new short[] { 1,1,1,1,1,1,2,2,2,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,-1,-1,-1,-1,-1 }, 29, 5);

    readonly byte[] dict; readonly int dictAt; readonly int[] dRep = { 1, 4, 8 };
    readonly Huff dHuf; readonly Fse dLL, dML, dOF;

    public static int HighBit(int v) { int r = -1; while (v != 0) { v >>= 1; r++; } return r; }

    public Zstd(byte[] d)
    {
        dict = d ?? new byte[0];
        if (dict.Length > 8 && BitConverter.ToUInt32(dict, 0) == 0xEC30A437)
        {
            int p = 8;
            dHuf = Huff.Read(dict, ref p, dict.Length);
            dOF = Fse.Read(dict, ref p, dict.Length, 8, 31);
            dML = Fse.Read(dict, ref p, dict.Length, 9, 52);
            dLL = Fse.Read(dict, ref p, dict.Length, 9, 35);
            for (int i = 0; i < 3; i++, p += 4) dRep[i] = BitConverter.ToInt32(dict, p);
            dictAt = p;
        }
    }

    // 한 프레임을 풀어 o의 처음부터 쓰고 길이를 돌려준다
    public int Decode(byte[] b, int len, byte[] o)
    {
        int p = 0, at = 0;
        if (len < 6 || BitConverter.ToUInt32(b, 0) != 0xFD2FB528) throw new InvalidDataException("zstd 자료가 아닙니다");
        int h = b[4]; p = 5; bool single = (h & 32) != 0;
        if (!single) p++;
        p += new[] { 0, 1, 2, 4 }[h & 3];
        p += new[] { single ? 1 : 0, 2, 4, 8 }[h >> 6];
        Huff huf = dHuf; Fse ll = dLL, of = dOF, ml = dML; var rep = (int[])dRep.Clone(); var lit = new byte[1 << 17];
        for (bool last = false; !last; )
        {
            int bh = b[p] | b[p + 1] << 8 | b[p + 2] << 16; p += 3;
            last = (bh & 1) != 0; int type = (bh >> 1) & 3, size = bh >> 3;
            if (type == 0) { Buffer.BlockCopy(b, p, o, at, size); at += size; p += size; }
            else if (type == 1) { for (int i = 0; i < size; i++) o[at++] = b[p]; p++; }
            else if (type == 2) { Block(b, p, p + size, o, ref at, lit, ref huf, ref ll, ref of, ref ml, rep); p += size; }
            else throw new InvalidDataException("zstd 블록 종류 오류");
        }
        return at;
    }

    static Fse Table(int mode, byte[] b, ref int p, int end, Fse def, Fse prev, int maxLog, int maxSym)
    {
        if (mode == 0) return def;
        if (mode == 1) return Fse.Rle(b[p++]);
        if (mode == 2) return Fse.Read(b, ref p, end, maxLog, maxSym);
        if (prev == null) throw new InvalidDataException("이전 표가 없습니다");
        return prev;
    }

    void Block(byte[] b, int p, int end, byte[] o, ref int at, byte[] lit, ref Huff huf, ref Fse ll, ref Fse of, ref Fse ml, int[] rep)
    {
        int t = b[p] & 3, sf = (b[p] >> 2) & 3, n;
        if (t < 2)
        {
            if ((sf & 1) == 0) { n = b[p] >> 3; p++; }
            else if (sf == 1) { n = (b[p] | b[p + 1] << 8) >> 4; p += 2; }
            else { n = (b[p] | b[p + 1] << 8 | b[p + 2] << 16) >> 4; p += 3; }
            if (t == 0) { Buffer.BlockCopy(b, p, lit, 0, n); p += n; }
            else { for (int i = 0; i < n; i++) lit[i] = b[p]; p++; }
        }
        else
        {
            int hb = sf < 2 ? 3 : sf + 2, w = sf < 2 ? 10 : sf == 2 ? 14 : 18; long v = 0;
            for (int i = 0; i < hb; i++) v |= (long)b[p + i] << (8 * i);
            n = (int)(v >> 4) & ((1 << w) - 1); int cs = (int)(v >> (4 + w)) & ((1 << w) - 1);
            p += hb; int e = p + cs;
            if (t == 2) huf = Huff.Read(b, ref p, e);
            if (huf == null) throw new InvalidDataException("허프만 표가 없습니다");
            if (sf == 0) huf.Decode(b, p, e, lit, 0, n);
            else
            {
                int a1 = b[p] | b[p + 1] << 8, a2 = b[p + 2] | b[p + 3] << 8, a3 = b[p + 4] | b[p + 5] << 8, q = (n + 3) / 4; p += 6;
                huf.Decode(b, p, p + a1, lit, 0, q); p += a1;
                huf.Decode(b, p, p + a2, lit, q, q); p += a2;
                huf.Decode(b, p, p + a3, lit, 2 * q, q); p += a3;
                huf.Decode(b, p, e, lit, 3 * q, n - 3 * q);
            }
            p = e;
        }
        int seq = b[p++], lp = 0;
        if (seq == 255) { seq = b[p] + (b[p + 1] << 8) + 0x7F00; p += 2; }
        else if (seq >= 128) seq = ((seq - 128) << 8) + b[p++];
        if (seq > 0)
        {
            int m = b[p++];
            ll = Table(m >> 6, b, ref p, end, DLL, ll, 9, 35);
            of = Table((m >> 4) & 3, b, ref p, end, DOF, of, 8, 31);
            ml = Table((m >> 2) & 3, b, ref p, end, DML, ml, 9, 52);
            var r = new BackBits(b, p, end);
            int sl = r.Read(ll.Log), so = r.Read(of.Log), sm = r.Read(ml.Log);
            for (int i = 0; i < seq; i++)
            {
                int oc = of.Sym[so], mc = ml.Sym[sm], lc = ll.Sym[sl];
                int ov = (1 << oc) + r.Read(oc), mlen = MLb[mc] + r.Read(MLx[mc]), llen = LLb[lc] + r.Read(LLx[lc]), off;
                if (ov > 3) { off = ov - 3; rep[2] = rep[1]; rep[1] = rep[0]; rep[0] = off; }
                else
                {
                    int k = ov - 1 + (llen == 0 ? 1 : 0);
                    off = k == 3 ? rep[0] - 1 : rep[k];
                    if (k > 1) rep[2] = rep[1];
                    if (k > 0) { rep[1] = rep[0]; rep[0] = off; }
                }
                if (i + 1 < seq)
                {
                    sl = ll.Base[sl] + r.Read(ll.Bits[sl]);
                    sm = ml.Base[sm] + r.Read(ml.Bits[sm]);
                    so = of.Base[so] + r.Read(of.Bits[so]);
                }
                Buffer.BlockCopy(lit, lp, o, at, llen); lp += llen; at += llen;
                int src = at - off;
                if (off <= 0 || src < dictAt - dict.Length) throw new InvalidDataException("zstd 거리 오류");
                for (int j = 0; j < mlen; j++, src++) o[at++] = src < 0 ? dict[dict.Length + src] : o[src];
            }
            if (r.Pos != 0) throw new InvalidDataException("zstd 비트열 길이 오류");
        }
        Buffer.BlockCopy(lit, lp, o, at, n - lp); at += n - lp;
    }
}
