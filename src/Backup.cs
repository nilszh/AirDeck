using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using D = System.Collections.Generic.Dictionary<string, object>;

// Sicherung als ZIP: airdeck.json mit Layouts und Einstellungen, dazu die Ordner gifs und profile mit den Bildern.
// Gekoppelte Geräte und die Zugänge zu Discord und OBS kommen nie hinein.
static class Backup
{
    public const int MaxBytes = 1200 * 1024 * 1024;
    const int MaxJson = 32 << 20, MaxPicture = 4 << 20;

    public static Blob Make()
    {
        var m = new MemoryStream();
        using (var z = new ZipArchive(m, ZipArchiveMode.Create, true))
        {
            Put(z, "airdeck.json", Encoding.UTF8.GetBytes(Config.Json(Config.Export())), CompressionLevel.Optimal);
            foreach (var id in Gifs.List()) Put(z, "gifs/" + id, Gifs.Get(id).Data, CompressionLevel.NoCompression);
            foreach (var id in Pictures.List()) Put(z, "profile/" + id + ".png", Pictures.Get(id).Data, CompressionLevel.NoCompression);
        }
        return new Blob { Data = m.ToArray(), Type = "application/zip" };
    }

    static void Put(ZipArchive z, string name, byte[] b, CompressionLevel how) { using (var s = z.CreateEntry(name, how).Open()) s.Write(b, 0, b.Length); }

    public static void Restore(byte[] raw)
    {
        try
        {
            using (var z = new ZipArchive(new MemoryStream(raw), ZipArchiveMode.Read))
            {
                var e = z.GetEntry("airdeck.json");
                var d = e == null ? null : Config.Parse(Encoding.UTF8.GetString(Take(e, MaxJson)));
                if (d == null || J.S(d, "airdeck") != "1") throw new Bad(Lang.T("Das ist keine Sicherung von AirDeck."));
                // Bilder zuerst, denn Layouts dürfen nur auf Bilder zeigen, die es gibt. Vorhandene bleiben, wie sie sind.
                foreach (var x in z.Entries)
                {
                    if (x.FullName.StartsWith("gifs/")) { if (Gifs.Fits(x.FullName.Substring(5))) Gifs.Put(x.FullName.Substring(5), Take(x, Gifs.MaxBytes)); }
                    else if (x.FullName.StartsWith("profile/") && x.FullName.EndsWith(".png")) Pictures.Put(x.FullName.Substring(8, x.FullName.Length - 12), delegate { return Take(x, MaxPicture); });
                }
                Config.Import(d);
            }
        }
        catch (InvalidDataException) { throw new Bad(Lang.T("Das ist keine Sicherung von AirDeck.")); }
    }

    // Liest höchstens so viel, wie erlaubt ist. Die Größenangabe in der Datei kann falsch sein.
    static byte[] Take(ZipArchiveEntry e, int max)
    {
        using (var s = e.Open()) using (var m = new MemoryStream())
        {
            var part = new byte[65536];
            for (int n; (n = s.Read(part, 0, part.Length)) > 0; ) { m.Write(part, 0, n); if (m.Length > max) throw new Bad(Lang.T("Das ist keine Sicherung von AirDeck.")); }
            return m.ToArray();
        }
    }
}
