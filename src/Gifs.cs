using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

class Blob { public byte[] Data; public string Type; }

// Hochgeladene GIFs und Bilder, liegen im Ordner "gifs" neben der EXE.
static class Gifs
{
    public const int MaxBytes = 20 * 1024 * 1024, MaxFiles = 50;
    static readonly string dir = Path.Combine(Config.Dir, "gifs");
    static readonly Regex name = new Regex(@"\A[0-9a-f]{32}\.(gif|webp|png|jpg)\z");

    public static bool Fits(string id) { return name.IsMatch(id); }

    static string Kind(byte[] b)
    {
        string head = System.Text.Encoding.ASCII.GetString(b, 0, Math.Min(12, b.Length));
        return head.StartsWith("GIF87a") || head.StartsWith("GIF89a") ? ".gif" : head.StartsWith("RIFF") && head.EndsWith("WEBP") ? ".webp"
            : b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 ? ".png" : b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF ? ".jpg" : null;
    }

    // Aus einer Sicherung, mit der alten Kennung
    public static void Put(string id, byte[] b)
    {
        if (Has(id) || !Fits(id) || Kind(b) != Path.GetExtension(id)) return;
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, id), b);
    }

    public static bool Has(string id) { return name.IsMatch(id) && File.Exists(Path.Combine(dir, id)); }

    public static string Add(byte[] b)
    {
        string ext = Kind(b);
        if (ext == null) throw new Bad(Lang.T("Das ist kein GIF und kein Bild."));
        Directory.CreateDirectory(dir);
        if (List().Count >= MaxFiles) throw new Bad(Lang.T("Es sind schon ") + MaxFiles + Lang.T(" GIFs und Bilder gespeichert. Lösche zuerst eins."));
        string id = Guid.NewGuid().ToString("N") + ext;
        File.WriteAllBytes(Path.Combine(dir, id), b);
        return id;
    }

    public static Blob Get(string id)
    {
        return Has(id) ? new Blob { Data = File.ReadAllBytes(Path.Combine(dir, id)), Type = id.EndsWith(".gif") ? "image/gif" : id.EndsWith(".png") ? "image/png" : id.EndsWith(".jpg") ? "image/jpeg" : "image/webp" } : null;
    }

    public static List<string> List()
    {
        var l = new List<string>();
        if (!Directory.Exists(dir)) return l;
        var files = new List<FileInfo>(new DirectoryInfo(dir).GetFiles());
        files.Sort(delegate(FileInfo a, FileInfo b) { return b.CreationTimeUtc.CompareTo(a.CreationTimeUtc); });
        foreach (var f in files) if (name.IsMatch(f.Name)) l.Add(f.Name);
        return l;
    }

    public static void Delete(string id)
    {
        if (!Has(id)) return;
        if (Config.UsesGif(id)) throw new Bad(Lang.T("Das wird noch auf einem Deck benutzt."));
        File.Delete(Path.Combine(dir, id));
    }
}
