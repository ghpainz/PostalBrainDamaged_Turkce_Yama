using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

// POSTAL: Brain Damaged - Turkce Yama kurucusu.
// Yama dosyasi sadece farklari icerir; oyun dosyalari kullanicinin kendi kopyasindan olusturulur.
public static class PbdYama
{
    const int BUF = 4 * 1024 * 1024;
    public const string YEDEK = ".orijinal";
    const string GECICI = ".trgecici";

    class Op { public bool Copy; public long Off, Len; public byte[] Data; }
    class Region { public long Off; public byte[] Old, New; }
    class Entry
    {
        public string Path; public bool Rebuild; public long OldSize, NewSize;
        public byte[] OldSha, NewSha; public List<Op> Ops; public List<Region> Regions;
        public List<byte[]> Eski;   // bu yamanin onceki surumlerinin urettigi dosyalar
        public string Kaynak;       // yeni dosyanin uretilecegi orijinal
    }

    static void Log(string s) { Console.WriteLine(s); }
    static bool Same(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    static List<Entry> Load(string patch)
    {
        var ms = new MemoryStream();
        using (var gz = new GZipStream(File.OpenRead(patch), CompressionMode.Decompress)) gz.CopyTo(ms);
        ms.Position = 0;
        var r = new BinaryReader(ms);
        if (Encoding.ASCII.GetString(r.ReadBytes(8)) != "PBDTR002") throw new Exception("Yama dosyası bozuk.");
        int n = r.ReadInt32();
        var list = new List<Entry>();
        for (int i = 0; i < n; i++)
        {
            var e = new Entry();
            e.Path = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())).Replace('/', '\\');
            e.Rebuild = r.ReadByte() == (byte)'R';
            e.OldSize = r.ReadInt64();
            if (e.Rebuild)
            {
                e.OldSha = r.ReadBytes(32); e.NewSize = r.ReadInt64(); e.NewSha = r.ReadBytes(32);
                int m = r.ReadInt32(); e.Eski = new List<byte[]>(); for (int j = 0; j < m; j++) e.Eski.Add(r.ReadBytes(32));
                int k = r.ReadInt32(); e.Ops = new List<Op>();
                for (int j = 0; j < k; j++)
                {
                    var o = new Op { Copy = r.ReadByte() == (byte)'C' };
                    if (o.Copy) { o.Off = r.ReadInt64(); o.Len = r.ReadInt64(); }
                    else { o.Len = r.ReadInt64(); o.Data = r.ReadBytes((int)o.Len); }
                    e.Ops.Add(o);
                }
            }
            else
            {
                int k = r.ReadInt32(); e.Regions = new List<Region>();
                for (int j = 0; j < k; j++)
                {
                    var g = new Region { Off = r.ReadInt64() }; int len = r.ReadInt32();
                    g.Old = r.ReadBytes(len); g.New = r.ReadBytes(len); e.Regions.Add(g);
                }
            }
            list.Add(e);
        }
        return list;
    }

    // 0 = orijinal, 1 = yamali, 2 = karisik (yarim kalmis), -1 = taninmayan surum
    static int RegionState(string file, Entry e)
    {
        if (!File.Exists(file) || new FileInfo(file).Length != e.OldSize) return -1;
        int o = 0, n = 0;
        using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
            foreach (var g in e.Regions)
            {
                var b = new byte[g.Old.Length]; fs.Position = g.Off; ReadFull(fs, b);
                if (Same(b, g.Old)) o++; else if (Same(b, g.New)) n++; else return -1;
            }
        return n == 0 ? 0 : o == 0 ? 1 : 2;
    }

    static void ReadFull(Stream s, byte[] b)
    {
        int p = 0;
        while (p < b.Length) { int k = s.Read(b, p, b.Length - p); if (k <= 0) throw new EndOfStreamException(); p += k; }
    }

    static void WriteRegions(string file, Entry e, bool toNew)
    {
        using (var fs = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            foreach (var g in e.Regions) { fs.Position = g.Off; var d = toNew ? g.New : g.Old; fs.Write(d, 0, d.Length); }
            fs.Flush(true);
        }
    }

    static bool Eskisi(Entry e, byte[] h) { return e.Eski.Exists(x => Same(x, h)); }

    static byte[] HashFile(string f)
    {
        using (var sha = SHA256.Create())
        using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read, BUF, FileOptions.SequentialScan))
            return sha.ComputeHash(fs);
    }

    // Kaynagi bastan sona bir kez okur: hem kaynagi dogrular hem yeni dosyayi yazar.
    static void Build(string src, string dst, Entry e)
    {
        byte[] srcSha, dstSha; long written = 0;
        using (var sh = SHA256.Create()) using (var dh = SHA256.Create())
        using (var i = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read, BUF, FileOptions.SequentialScan))
        using (var o = new FileStream(dst, FileMode.Create, FileAccess.Write, FileShare.None, BUF))
        {
            var buf = new byte[BUF]; long pos = 0;
            Action<long, bool> pump = (len, emit) =>
            {
                while (len > 0)
                {
                    int k = i.Read(buf, 0, (int)Math.Min(buf.Length, len));
                    if (k <= 0) throw new EndOfStreamException();
                    sh.TransformBlock(buf, 0, k, null, 0); pos += k; len -= k;
                    if (emit) { dh.TransformBlock(buf, 0, k, null, 0); o.Write(buf, 0, k); written += k; }
                }
            };
            foreach (var op in e.Ops)
            {
                if (op.Copy)
                {
                    if (op.Off < pos) throw new Exception("Yama dosyası bozuk (sıra).");
                    pump(op.Off - pos, false); pump(op.Len, true);
                }
                else { dh.TransformBlock(op.Data, 0, op.Data.Length, null, 0); o.Write(op.Data, 0, op.Data.Length); written += op.Data.Length; }
            }
            pump(i.Length - pos, false);
            sh.TransformFinalBlock(buf, 0, 0); dh.TransformFinalBlock(buf, 0, 0);
            srcSha = sh.Hash; dstSha = dh.Hash; o.Flush(true);
        }
        if (!Same(srcSha, e.OldSha)) { File.Delete(dst); throw new Exception("Oyun dosyası beklenen sürümde değil: " + e.Path); }
        if (written != e.NewSize || !Same(dstSha, e.NewSha)) { File.Delete(dst); throw new Exception("Oluşturulan dosya doğrulanamadı: " + e.Path); }
    }

    public static void Kur(string data, string patch)
    {
        var es = Load(patch); var todo = new List<Entry>(); long need = 0;
        Log("Oyun dosyaları kontrol ediliyor...");
        foreach (var e in es)
        {
            string f = Path.Combine(data, e.Path);
            if (!File.Exists(f)) throw new Exception("Dosya bulunamadı: " + e.Path);
            if (e.Rebuild)
            {
                e.Kaynak = f;
                if (new FileInfo(f).Length != e.OldSize)
                {
                    byte[] h = HashFile(f);
                    if (Same(h, e.NewSha)) { Log("  zaten yamalı: " + e.Path); continue; }
                    // Yalnizca bu yamanin taninan eski surumu, yedekteki orijinalden yenilenir (Build yedegi de dogrular).
                    if (!Eskisi(e, h) || !File.Exists(f + YEDEK)) throw new Exception("Oyun sürümü bu yamayla uyumlu değil: " + e.Path + "\nHiçbir dosya değiştirilmedi.");
                    Log("  eski yama yenilenecek: " + e.Path); e.Kaynak = f + YEDEK;
                }
                need += e.NewSize;
            }
            else
            {
                int st = RegionState(f, e);
                if (st < 0) throw new Exception("Oyun sürümü bu yamayla uyumlu değil: " + e.Path + "\nHiçbir dosya değiştirilmedi.");
                if (st == 1) { Log("  zaten yamalı: " + e.Path); continue; }
            }
            todo.Add(e);
        }
        if (todo.Count == 0) { Log("Yama zaten kurulu."); return; }
        var drv = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(data)));
        if (drv.AvailableFreeSpace < need + (200L << 20)) throw new Exception("Yeterli boş disk alanı yok. Gereken: " + (need >> 20) + " MB");
        // 1. asama: yeni dosyalari orijinallere dokunmadan hazirla ve dogrula
        try
        {
            foreach (var e in todo) if (e.Rebuild)
                { Log("  hazırlanıyor: " + e.Path); Build(e.Kaynak, Path.Combine(data, e.Path) + GECICI, e); }
        }
        catch
        {
            foreach (var e in todo) if (e.Rebuild) { string t = Path.Combine(data, e.Path) + GECICI; if (File.Exists(t)) File.Delete(t); }
            throw;
        }
        // 2. asama: yerlerine koy; hata olursa hepsini geri al
        var done = new List<Entry>();
        try
        {
            foreach (var e in todo)
            {
                string f = Path.Combine(data, e.Path); done.Add(e);
                if (e.Rebuild)
                {
                    // Eski yedek, Steam guncellemesinden once kalmis olabilir; gecerli orijinal yenisidir.
                    if (e.Kaynak == f) { if (File.Exists(f + YEDEK)) File.Delete(f + YEDEK); File.Move(f, f + YEDEK); }
                    else File.Delete(f);
                    File.Move(f + GECICI, f);
                }
                else WriteRegions(f, e, true);
                Log("  tamam: " + e.Path);
            }
        }
        catch
        {
            Log("Hata oluştu, değişiklikler geri alınıyor...");
            foreach (var e in done) { try { Restore(data, e); } catch (Exception x) { Log("  geri alınamadı: " + e.Path + " - " + x.Message); } }
            throw;
        }
    }

    static bool Restore(string data, Entry e)
    {
        string f = Path.Combine(data, e.Path);
        if (e.Rebuild)
        {
            if (File.Exists(f + GECICI)) File.Delete(f + GECICI);
            if (!File.Exists(f + YEDEK)) return false;
            if (File.Exists(f))
            {
                // Steam oyunu guncellediyse yeni dosyayi eski yedekle ezme.
                if (new FileInfo(f).Length != e.NewSize && !Eskisi(e, HashFile(f))) { Log("  dosya yama sonrası değişmiş, dokunulmadı: " + e.Path); return false; }
                File.Delete(f);
            }
            File.Move(f + YEDEK, f); return true;
        }
        int st = RegionState(f, e);
        if (st < 1) return false;
        WriteRegions(f, e, false); return true;
    }

    public static void Kaldir(string data, string patch)
    {
        int n = 0;
        foreach (var e in Load(patch)) if (Restore(data, e)) { n++; Log("  geri yüklendi: " + e.Path); }
        Log(n == 0 ? "Geri yüklenecek bir şey yok, yama kurulu değil." : "Orijinal dosyalar geri yüklendi.");
    }

    public static bool Dogrula(string data, string patch, bool yamali)
    {
        bool ok = true;
        foreach (var e in Load(patch))
        {
            string f = Path.Combine(data, e.Path); bool b;
            if (e.Rebuild) b = File.Exists(f) && Same(HashFile(f), yamali ? e.NewSha : e.OldSha);
            else b = RegionState(f, e) == (yamali ? 1 : 0);
            Log((b ? "  sağlam: " : "  UYUŞMUYOR: ") + e.Path); ok &= b;
        }
        return ok;
    }
}
