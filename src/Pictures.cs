using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;

// Bilder der Profile und eigene Symbole von Tasten, liegen im Ordner "profile" neben den Einstellungen.
static class Pictures
{
    static readonly string dir = Path.Combine(Config.Dir, "profile");
    static readonly Regex name = new Regex(@"\A[0-9a-f]{32}\z");
    static string At(string id) { return Path.Combine(dir, id + ".png"); }

    // Die PC-Seite schickt das Bild schon verkleinert als PNG.
    public static string Add(string data)
    {
        const string head = "data:image/png;base64,";
        byte[] b = null;
        try { if (data.StartsWith(head)) b = Convert.FromBase64String(data.Substring(head.Length)); } catch (FormatException) { }
        if (b == null || !Good(b)) throw new Bad(Lang.T("Das Bild lässt sich nicht lesen. Nimm ein PNG oder JPG."));
        Directory.CreateDirectory(dir);
        string id = Guid.NewGuid().ToString("N");
        File.WriteAllBytes(At(id), b);
        return id;
    }

    static bool Good(byte[] b)
    {
        try { using (var m = new MemoryStream(b)) using (var i = Image.FromStream(m)) return i.Width <= 512 && i.Height <= 512 && i.RawFormat.Guid == System.Drawing.Imaging.ImageFormat.Png.Guid; }
        catch { return false; }
    }

    // Aus einer Sicherung, mit der alten Kennung
    public static void Put(string id, Func<byte[]> read)
    {
        if (!name.IsMatch(id) || Has(id)) return;
        var b = read();
        if (!Good(b)) return;
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(At(id), b);
    }

    public static List<string> List()
    {
        var l = new List<string>();
        if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir, "*.png")) if (name.IsMatch(Path.GetFileNameWithoutExtension(f))) l.Add(Path.GetFileNameWithoutExtension(f));
        return l;
    }

    public static Blob Get(string id) { return name.IsMatch(id) && File.Exists(At(id)) ? new Blob { Data = File.ReadAllBytes(At(id)), Type = "image/png" } : null; }

    public static bool Has(string id) { return name.IsMatch(id) && File.Exists(At(id)); }

    // Räumt Bilder weg, die nichts mehr benutzt. Neue bleiben einen Tag: Sie sind vielleicht noch nicht gespeichert oder gerade kopiert.
    public static void Keep(HashSet<string> used, bool all = false)
    {
        if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir, "*.png"))
        {
            string id = Path.GetFileNameWithoutExtension(f);
            if (name.IsMatch(id) && !used.Contains(id) && (all || File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddDays(-1))) try { File.Delete(f); } catch { }
        }
    }
}
