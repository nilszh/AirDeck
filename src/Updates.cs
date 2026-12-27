using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using D = System.Collections.Generic.Dictionary<string, object>;

// Sucht im neuesten GitHub-Release nach einer neuen Version und lädt auf Wunsch eine ältere. Das PC-Fenster zeigt den Stand und fragt nach,
// geladen und installiert wird nur nach einem Ja.
static class Updates
{
    // version.json: { "version": "1.18.0", "sha256": "…", "notes": ["…"], "notes_en": ["…"] }, beides hängt am Release, siehe .github/workflows/release.yml.
    const string Home = "https://github.com/nilszh/AirDeck/", List = "https://api.github.com/repos/nilszh/AirDeck/releases?per_page=100";
    static string Feed = Home + "releases/latest/download/";
    const string File1 = "AirDeck-Setup.exe", Prefix = "AirDeck-Update-";
    const int MaxBytes = 60 * 1024 * 1024;

    class Release { public Version Number; public string Sha, Date; public List<object> Notes; }

    static readonly object gate = new object();
    static string state = "";  // "" = Ruhe, search, load, check, start
    static string tell = "";   // Meldung, die das Fenster noch zeigen soll: found, none, error
    static string error = "";
    static string later = "";  // „Später“ gilt bis zum nächsten Start, damit das Öffnen nicht nervt
    static bool loud;          // Der Nutzer hat selbst gesucht und bekommt immer eine Antwort
    static int percent;
    static Release newest;
    static List<Release> older;

    public static void Init(string[] args)
    {
        // Nur im Testbetrieb darf die Quelle eine andere sein.
        if (Paths.Test != "") { Feed = ""; foreach (var a in args) if (a.StartsWith("--feed=")) Feed = a.Substring(7); }
        try { foreach (var d in Directory.GetDirectories(Path.GetTempPath(), Prefix + "*")) if (Directory.GetCreationTimeUtc(d) < DateTime.UtcNow.AddHours(-1)) Directory.Delete(d, true); } catch { }
    }

    static bool GitHub { get { return Feed.StartsWith(Home); } }

    static byte[] Load(string address, int max, bool show)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var q = WebRequest.Create(address);
        q.Timeout = 15000;
        var h = q as HttpWebRequest;
        if (h != null) { h.UserAgent = "AirDeck"; h.ReadWriteTimeout = 15000; }
        using (var r = q.GetResponse()) using (var s = r.GetResponseStream()) using (var m = new MemoryStream())
        {
            var b = new byte[65536]; int n;
            while ((n = s.Read(b, 0, b.Length)) > 0)
            {
                m.Write(b, 0, n);
                if (m.Length > max) throw new Bad(Lang.T("Die Datei ist zu groß."));
                if (show && r.ContentLength > 0) lock (gate) percent = (int)(m.Length * 100 / r.ContentLength);
            }
            return m.ToArray();
        }
    }

    static Version Current { get { return new Version(Paths.Version); } }

    public static D Info()
    {
        lock (gate) return J.New("state", state, "version", newest == null ? "" : newest.Number.ToString(), "fresh", newest != null && newest.Number > Current,
            "notes", newest == null ? new List<object>() : newest.Notes, "tell", tell, "error", Lang.T(error), "percent", percent);
    }

    // Das Fenster hat die Meldung gezeigt.
    public static void Seen() { lock (gate) { if (tell == "found") later = newest.Number.ToString(); tell = ""; } }

    static List<object> Short(object[] notes)
    {
        var l = new List<object>();
        foreach (var n in notes) { string t = ("" + n).Trim(); if (t != "" && l.Count < 8) l.Add(t.Length > 160 ? t.Substring(0, 160) + "…" : t); }
        return l;
    }

    public static void Search(bool manual)
    {
        lock (gate)
        {
            if (Feed == "") { if (manual) { error = "Im Testbetrieb ist die Update-Suche aus."; tell = "error"; } return; }
            if (state != "" && state != "search") return;
            if (manual) loud = true;
            if (state == "search") return;
            state = "search";
        }
        ThreadPool.QueueUserWorkItem(delegate
        {
            Release found = null;
            try
            {
                var j = Config.Parse(Encoding.UTF8.GetString(Load(Feed + "version.json", 65536, false)));
                found = new Release { Number = new Version(J.S(j, "version")), Sha = J.S(j, "sha256"), Notes = Short(J.A(j, Lang.En && J.A(j, "notes_en").Length > 0 ? "notes_en" : "notes")) };
            }
            catch (Exception e) { Log.Write("Update-Suche: " + e.Message); }
            lock (gate)
            {
                if (found != null) newest = found;
                if (found == null) { if (loud) { error = "Die Suche nach Updates hat nicht geklappt. Prüf deine Internetverbindung und versuch es später nochmal."; tell = "error"; } }
                else if (found.Number > Current) { if (loud || later != found.Number.ToString()) tell = "found"; }
                else if (loud) tell = "none";
                loud = false; state = "";
            }
        });
    }

    // Ältere Versionen von GitHub. Ohne Prüfsumme lässt sich eine Version nicht sicher laden und fehlt deshalb.
    // Vor 1.18.0 konnte das Setup noch nicht aus dem Programm heraus wechseln.
    public static object Older()
    {
        var l = new List<Release>();
        if (Feed != "") try
        {
            var j = Config.Parse("{\"all\":" + Encoding.UTF8.GetString(Load(GitHub ? List : Feed + "releases.json", 8 << 20, false)) + "}");
            if (j == null) throw new Exception("Antwort nicht lesbar");
            foreach (var o in J.A(j, "all"))
            {
                var r = o as D;
                var tag = Regex.Match(J.S(r, "tag_name"), @"\Av(\d{1,4}\.\d{1,4}\.\d{1,4})\z");
                if (!tag.Success || J.S(r, "draft") == "True" || J.S(r, "prerelease") == "True") continue;
                var v = new Version(tag.Groups[1].Value);
                if (v >= Current || v < new Version(1, 18, 0)) continue;
                foreach (var x in J.A(r, "assets"))
                {
                    var sha = Regex.Match(J.S(x as D, "digest"), @"\Asha256:([0-9a-fA-F]{64})\z");
                    if (J.S(x as D, "name") != File1 || !sha.Success) continue;
                    DateTime t;
                    l.Add(new Release { Number = v, Sha = sha.Groups[1].Value, Date = DateTime.TryParse(J.S(r, "published_at"), out t) ? t.ToString("dd-MM-yyyy") : "" });
                    break;
                }
            }
        }
        catch (Exception e) { Log.Write("Ältere Versionen: " + e.Message); throw new Bad(Lang.T("Die Liste der Versionen ließ sich nicht laden. Prüf deine Internetverbindung und versuch es später nochmal.")); }
        l.Sort(delegate(Release a, Release b) { return b.Number.CompareTo(a.Number); });
        lock (gate) older = l;
        return J.New("versions", l.ConvertAll<object>(delegate(Release r) { return J.New("version", r.Number.ToString(), "date", r.Date); }));
    }

    // Installiert nur Versionen, die vorher gefunden wurden.
    public static void Install(string version)
    {
        Release r = null;
        string address = "";
        lock (gate)
        {
            if (state != "") throw new Bad(Lang.T("Das läuft gerade schon."));
            if (newest != null && newest.Number > Current && newest.Number.ToString() == version) r = newest;
            else if (older != null) r = older.Find(delegate(Release x) { return x.Number.ToString() == version; });
            if (r == null) throw new Bad(Lang.T("Diese Version gibt es nicht."));
            // Das Setup kommt über die genaue Version: „latest“ zeigt bei GitHub kurz nach einem Release teils noch auf die alte.
            address = (GitHub ? Home + "releases/download/v" + version + "/" : r == newest ? Feed : Feed + "v" + version + "/") + File1;
            state = "load"; percent = 0; tell = "";
        }
        ThreadPool.QueueUserWorkItem(delegate { Fetch(address, r.Sha); });
    }

    static void Fetch(string address, string sha)
    {
        string wrong = "";
        try
        {
            var b = Load(address, MaxBytes, true);
            lock (gate) state = "check";
            string have;
            using (var h = SHA256.Create()) have = BitConverter.ToString(h.ComputeHash(b)).Replace("-", "");
            if (!have.Equals(sha, StringComparison.OrdinalIgnoreCase)) throw new Bad("Das Update wird gerade erst veröffentlicht oder ist unvollständig. Versuch es in ein paar Minuten nochmal.");
            string dir = Path.Combine(Path.GetTempPath(), Prefix + Guid.NewGuid().ToString("N")), exe = Path.Combine(dir, File1), here = Path.GetDirectoryName(Paths.Exe);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(exe, b);
            // Die portable Version wird in ihrem Ordner ersetzt statt neu installiert.
            lock (gate) state = "start";
            // Das Setup beendet dieses Programm und startet danach die andere Version.
            using (Process.Start(new ProcessStartInfo(exe, "--silent --update" + (Paths.Portable ? " \"--here=" + here + "\"" : "") + Paths.TestArg) { UseShellExecute = false, WorkingDirectory = dir })) { }
            Thread.Sleep(60000); // Lebt AirDeck danach noch, hat das Setup selbst Bescheid gegeben.
        }
        catch (Bad e) { wrong = e.Message; }
        catch (Exception e) { wrong = "Das Update ließ sich nicht laden. Versuch es später nochmal."; Log.Write("Update: " + e); }
        lock (gate) { state = ""; if (wrong != "") { error = wrong; tell = "error"; } }
    }
}
