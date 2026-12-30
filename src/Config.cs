using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using D = System.Collections.Generic.Dictionary<string, object>;

static class Log
{
    public static void Write(string s)
    {
        try { lock (typeof(Log)) File.AppendAllText(Path.Combine(Config.Dir, "airdeck.log"), DateTime.Now.ToString("s") + " " + s + "\r\n"); } catch { }
    }
}

// Kleine Helfer für JSON-Objekte.
static class J
{
    public static string S(D d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o != null ? o.ToString() : ""; }
    public static int I(D d, string k) { int n; return int.TryParse(S(d, k), out n) ? n : 0; }
    public static object[] A(D d, string k) { object o; return d != null && d.TryGetValue(k, out o) && o is object[] ? (object[])o : new object[0]; }
    public static D O(D d, string k) { object o; return d != null && d.TryGetValue(k, out o) ? o as D : null; }
    public static D New(params object[] kv) { var d = new D(); for (int i = 0; i < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1]; return d; }
}

class Bad : Exception { public Bad(string m) : base(m) { } }

static class Config
{
    public static readonly string Dir = Paths.Data;
    static readonly string file = Path.Combine(Dir, "config.json");
    static readonly object gate = new object();
    static D data;
    static readonly string[] Folders = { "desktop", "docs", "downloads", "pictures", "videos" };
    static readonly string[] Cmds = { "lock", "mic", "prev", "play", "next", "volup", "voldown", "volmute", "lastgame", "closegame", "dcmic", "dcsound", "dcstream", "dcchannel", "dcserver", "dcleave", "audioout", "audioin", "shutdown", "restart", "hibernate", "screenshot", "obsrec", "obsstream" };
    static readonly string[] Widgets = { "clock", "music", "perf", "volume", "battery", "timer", "stopwatch", "gif" };

    public static string Json(object o) { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(o); }
    public static D Parse(string s) { try { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(s) as D; } catch { return null; } }
    static object[] Norm(IEnumerable<object> l) { return new List<object>(l).ToArray(); }

    public static void Load()
    {
        if (File.Exists(file)) data = Parse(File.ReadAllText(file));
        if (data == null)
        {
            if (File.Exists(file)) File.Copy(file, file + ".defekt", true);
            data = Defaults();
        }
        if (J.S(data, "lang") != Lang.Code) data["lang"] = Lang.Code;
        foreach (D l in J.A(data, "layouts")) Ensure(l);
        StockNames();
        LoadCustom();
        Save();
        CleanIcons();
    }

    static void Save()
    {
        File.WriteAllText(file + ".tmp", Json(data));
        if (File.Exists(file)) File.Replace(file + ".tmp", file, null); else File.Move(file + ".tmp", file);
    }

    public static string[] Strings(string k) { lock (gate) return Array.ConvertAll(J.A(data, k), delegate(object o) { return "" + o; }); }

    // Größe des PC-Fensters in Prozent, kommt zur Skalierung von Windows dazu.
    static readonly int[] Scales = { 80, 90, 100, 110, 125, 150, 175, 200 };
    public static int Scale
    {
        get { lock (gate) { int n = J.I(data, "scale"); return Array.IndexOf(Scales, n) < 0 ? 100 : n; } }
        set { if (Array.IndexOf(Scales, value) < 0) throw new Bad(Lang.T("Diese Größe gibt es nicht.")); lock (gate) { data["scale"] = value; Save(); } }
    }
    // Lage des PC-Fensters beim letzten Mal in Pixeln. Leer, wenn es noch keine gibt.
    public static Rectangle Place { get { lock (gate) { var w = J.O(data, "window"); return w == null ? Rectangle.Empty : new Rectangle(J.I(w, "x"), J.I(w, "y"), J.I(w, "w"), J.I(w, "h")); } } }
    public static bool Big { get { lock (gate) return J.S(J.O(data, "window"), "max") == "True"; } }
    public static void SetPlace(Rectangle r, bool big)
    {
        lock (gate)
        {
            if (r == Place && big == Big) return;
            data["window"] = J.New("x", r.X, "y", r.Y, "w", r.Width, "h", r.Height, "max", big);
            Save();
        }
    }
    public static void SetLang(bool en) { lock (gate) { Lang.En = en; data["lang"] = Lang.Code; StockNames(); Save(); } }

    // Diesen Namen hat jemand selbst vergeben, er wird nie übersetzt
    static bool Named(D d) { return J.S(d, "named") == "True"; }

    // Mitgelieferte Namen folgen der Sprache: das Layout „Alltag“ und das erste Profil „Standard“. Selbst vergebene Namen bleiben.
    static void StockNames()
    {
        bool changed = false;
        foreach (D l in J.A(data, "layouts"))
        {
            if (J.S(l, "id") == "alltag") changed |= StockName(l, "Alltag", "Everyday");
            var all = J.A(l, "profiles");
            if (all.Length > 0) changed |= StockName((D)all[0], "Standard", "Default");
        }
        if (changed) data["rev"] = J.I(data, "rev") + 1;
    }

    static bool StockName(D d, string de, string en)
    {
        if (Named(d)) return false;
        string now = J.S(d, "name"), want = Lang.En ? en : de;
        if (now == want || now != de && now != en) return false;
        d["name"] = want;
        return true;
    }

    // ---- Kopplung ----
    static string Hash(string t) { using (var h = SHA256.Create()) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(t))); }

    public static string AddDevice(string name)
    {
        var b = new byte[32];
        using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
        string token = BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();
        lock (gate)
        {
            var l = new List<object>(J.A(data, "devices"));
            l.Add(J.New("id", Guid.NewGuid().ToString("N"), "name", Cut(name, 40), "hash", Hash(token), "since", DateTime.Now.ToString("dd.MM.yyyy")));
            data["devices"] = l.ToArray();
            Save();
        }
        return token;
    }

    public static bool Known(string token)
    {
        if (token.Length != 64) return false;
        string h = Hash(token);
        lock (gate) foreach (D d in J.A(data, "devices")) if (J.S(d, "hash") == h) return true;
        return false;
    }

    // Wann sich welches Gerät zuletzt gemeldet hat. Nur für die Anzeige, wird nicht gespeichert.
    static readonly Dictionary<string, DateTime> seen = new Dictionary<string, DateTime>();

    // Festes Layout des Geräts mit diesem Schlüssel, leer heißt Auto.
    public static string DeviceLayout(string token)
    {
        if (token.Length != 64) return "";
        string h = Hash(token);
        lock (gate) foreach (D d in J.A(data, "devices")) if (J.S(d, "hash") == h)
        {
            seen[J.S(d, "id")] = DateTime.UtcNow;
            return HasLayout(J.S(d, "layout")) ? J.S(d, "layout") : "";
        }
        return "";
    }

    public static void SetDevice(string id, string name, string layout)
    {
        lock (gate) foreach (D d in J.A(data, "devices")) if (J.S(d, "id") == id)
        {
            name = Cut(name, 24);
            if (name == "") throw new Bad(Lang.T("Das Gerät braucht einen Namen."));
            if (layout != "" && !HasLayout(layout)) throw new Bad(Lang.T("Dieses Layout gibt es nicht mehr."));
            d["name"] = name; d["layout"] = layout;
            Save();
            return;
        }
        throw new Bad(Lang.T("Dieses Gerät ist nicht mehr gekoppelt."));
    }

    public static void RemoveDevice(string id)
    {
        lock (gate)
        {
            var l = new List<object>(J.A(data, "devices"));
            l.RemoveAll(delegate(object o) { return J.S((D)o, "id") == id; });
            data["devices"] = l.ToArray();
            Save();
        }
    }

    // ---- Layouts ----
    public static D Layouts()
    {
        lock (gate) return J.New("rev", J.I(data, "rev"), "layouts", Array.ConvertAll<object, object>(J.A(data, "layouts"), delegate(object o)
        {
            var l = new D((D)o);
            // Von ruhenden Profilen gehen nur Name und eine kleine Vorschau hinaus.
            l["profiles"] = Array.ConvertAll<object, object>(J.A(l, "profiles"), delegate(object p) { return Brief((D)p, J.S((D)p, "id") == J.S(l, "profile") ? l : (D)p); });
            return l;
        }));
    }

    // ---- Profile ----
    // Jedes Layout hat Profile mit eigenen Tasten und eigenem Aussehen. Der Inhalt des aktiven Profils steht
    // direkt im Layout, die anderen warten in "profiles".
    static readonly string[] Parts = { "items", "look", "cols", "rows" };
    const int MostProfiles = 10;

    static void Ensure(D l)
    {
        var all = J.A(l, "profiles");
        if (all.Length == 0) l["profiles"] = all = new object[] { J.New("id", NewId(), "name", Lang.T("Standard")) };
        if (!Array.Exists(all, delegate(object p) { return J.S((D)p, "id") == J.S(l, "profile"); }))
        {
            l["profile"] = J.S((D)all[0], "id");
            foreach (var k in Parts) if (((D)all[0]).ContainsKey(k)) { l[k] = ((D)all[0])[k]; ((D)all[0]).Remove(k); }
        }
    }

    static string NewId() { return Guid.NewGuid().ToString("N"); }

    static D Brief(D p, D from)
    {
        var sb = new StringBuilder();
        foreach (D it in J.A(from, "items")) sb.Append(J.I(it, "slot") + "," + J.S(it, "span") + "," + (J.S(J.O(it, "bg"), "mode") == "media" ? "gif" : it.ContainsKey("bg") ? J.S(J.O(it, "bg"), "a") : J.S(it, "kind") == "key" ? J.S(it, "color") : J.S(it, "widget") == "gif" ? "gif" : "") + ";");
        return J.New("id", J.S(p, "id"), "name", J.S(p, "name"), "icon", J.S(p, "icon"), "cols", J.I(from, "cols"), "rows", J.I(from, "rows"), "look", Look(J.O(from, "look")), "cells", sb.ToString());
    }

    // Eigene Kopie mit neuen Kennungen für die Tasten
    static object[] CopyItems(D from)
    {
        var items = J.A(Parse(Json(J.New("items", J.A(from, "items")))), "items");
        foreach (D it in items) { it["id"] = NewId(); foreach (var u in J.A(it, "under")) if (u != null) ((D)u)["id"] = NewId(); }
        return items;
    }

    static D CopyProfile(D p, D from, string name)
    {
        var c = J.New("id", NewId(), "name", name, "icon", J.S(p, "icon"), "items", CopyItems(from), "look", Look(J.O(from, "look")));
        if (from.ContainsKey("cols")) { c["cols"] = from["cols"]; c["rows"] = from["rows"]; }
        return c;
    }

    static void Activate(D l, D p)
    {
        if (J.S(p, "id") == J.S(l, "profile")) return;
        foreach (D o in J.A(l, "profiles")) if (J.S(o, "id") == J.S(l, "profile")) foreach (var k in Parts) if (l.ContainsKey(k)) o[k] = l[k];
        foreach (var k in Parts) { if (p.ContainsKey(k)) l[k] = p[k]; else l.Remove(k); p.Remove(k); }
        if (!l.ContainsKey("items")) l["items"] = new object[0];
        l["profile"] = J.S(p, "id");
    }

    // how: use = benutzen, add = neues leeres, copy = Kopie, name = umbenennen, icon = Bild, move = verschieben, delete = löschen
    public static D Profile(string how, D b)
    {
        lock (gate)
        {
            D l = null, p = null;
            foreach (D x in J.A(data, "layouts")) if (J.S(x, "id") == J.S(b, "layout")) l = x;
            if (l == null) throw new Bad(Lang.T("Dieses Layout gibt es nicht mehr."));
            var all = new List<object>(J.A(l, "profiles"));
            foreach (D x in all) if (J.S(x, "id") == J.S(b, "id")) p = x;
            if (p == null && how != "add") throw new Bad(Lang.T("Dieses Profil gibt es nicht mehr."));
            string name = Cut(System.Text.RegularExpressions.Regex.Replace(J.S(b, "name"), @"\s+", " "), 20), made = "";
            if ((how == "add" || how == "copy") && all.Count >= MostProfiles) throw new Bad(Lang.T("Mehr als ") + MostProfiles + Lang.T(" Profile pro Layout sind nicht möglich."));
            if (how == "use") { if (J.S(p, "id") == J.S(l, "profile")) return Layouts(); Activate(l, p); }
            else if (how == "add" || how == "copy")
            {
                D n = how == "copy" ? CopyProfile(p, J.S(p, "id") == J.S(l, "profile") ? l : p, name == "" ? Cut(J.S(p, "name"), 18) + " 2" : name)
                    : J.New("id", NewId(), "name", name == "" ? Lang.T("Profil ") + (all.Count + 1) : name, "items", new object[0], "look", Look(null));
                if (name != "") n["named"] = true;
                if (how == "add" && l.ContainsKey("cols")) { n["cols"] = l["cols"]; n["rows"] = l["rows"]; }
                all.Insert(how == "copy" ? all.IndexOf(p) + 1 : all.Count, n);
                l["profiles"] = all.ToArray();
                Activate(l, n); // gleich zeigen, damit man es einrichten kann
                made = J.S(n, "id");
            }
            else if (how == "name") { if (name == "") throw new Bad(Lang.T("Ein Profil braucht einen Namen.")); p["name"] = name; p["named"] = true; }
            else if (how == "icon") p["icon"] = J.S(b, "data") == "" ? "" : Pictures.Add(J.S(b, "data")); // leer = Icon entfernen
            else if (how == "move")
            {
                int i = all.IndexOf(p), to = i + (J.I(b, "by") < 0 ? -1 : 1);
                if (to < 0 || to >= all.Count) return Layouts();
                all.RemoveAt(i); all.Insert(to, p);
                l["profiles"] = all.ToArray();
            }
            else if (how == "delete")
            {
                if (all.Count < 2) throw new Bad(Lang.T("Das letzte Profil kann man nicht löschen."));
                int i = all.IndexOf(p);
                if (J.S(p, "id") == J.S(l, "profile")) Activate(l, (D)all[i == 0 ? 1 : i - 1]);
                all.RemoveAt(i);
                l["profiles"] = all.ToArray();
            }
            else throw new Bad(Lang.T("Unbekannter Befehl."));
            data["rev"] = J.I(data, "rev") + 1;
            Save();
            CleanIcons();
            var r = Layouts();
            r["made"] = made;
            return r;
        }
    }

    static void CleanIcons()
    {
        var used = new HashSet<string>();
        foreach (D l in J.A(data, "layouts")) foreach (D p in J.A(l, "profiles")) used.Add(J.S(p, "icon"));
        foreach (var it in AllItems()) { used.Add(J.S(it, "own")); foreach (var u in J.A(it, "under")) used.Add(J.S(u as D, "own")); }
        Pictures.Keep(used);
    }

    // Alle Elemente, auch die in ruhenden Profilen
    static IEnumerable<D> AllItems()
    {
        foreach (D l in J.A(data, "layouts"))
        {
            foreach (D it in J.A(l, "items")) yield return it;
            foreach (D p in J.A(l, "profiles")) foreach (D it in J.A(p, "items")) yield return it;
        }
    }

    // Was ein Lautstärke-Widget regelt, siehe Sound. Ohne Angabe das Standardgerät.
    static void Vol(D to, D from)
    {
        var l = new List<object>();
        foreach (var o in J.A(from, "vol"))
        {
            string id = J.S(o as D, "id");
            if (l.Count < 12 && Sound.Valid(id)) l.Add(J.New("id", id, "name", Cut(J.S(o as D, "name"), 80)));
        }
        if (l.Count > 0) to["vol"] = l.ToArray();
        string label = Cut(J.S(from, "label"), 24);
        if (label != "") to["label"] = label;
    }

    // Welche Akkus ein Widget zeigt, siehe Batteries. Ohne Angabe alle verbundenen.
    static void Bats(D to, D from)
    {
        var l = new List<object>();
        foreach (var o in J.A(from, "bats"))
        {
            string id = J.S(o as D, "id");
            if (l.Count < 12 && id != "" && id.Length <= 160) l.Add(J.New("id", id, "name", Cut(J.S(o as D, "name"), 60), "kind", Cut(J.S(o as D, "kind"), 20)));
        }
        if (l.Count > 0) to["bats"] = l.ToArray();
        if (Array.IndexOf(new[] { "bar", "icon", "line", "ring" }, J.S(from, "style")) >= 0) to["style"] = J.S(from, "style"); // sonst die Liste
    }

    public static bool HasWidget(string kind)
    {
        lock (gate) foreach (D l in J.A(data, "layouts")) foreach (D it in J.A(l, "items")) if (J.S(it, "widget") == kind) return true;
        return false;
    }

    // Alle Lautstärke-Widgets mit eigener Auswahl: Kennung des Widgets und seine Ziele.
    public static Dictionary<string, string[]> Volumes()
    {
        var r = new Dictionary<string, string[]>();
        lock (gate) foreach (D l in J.A(data, "layouts")) foreach (D it in J.A(l, "items"))
        {
            var v = J.A(it, "vol");
            if (v.Length > 0 && J.S(it, "kind") == "widget") r[J.S(it, "id")] = Array.ConvertAll<object, string>(v, delegate(object o) { return J.S(o as D, "id"); });
        }
        return r;
    }

    // -1 = keine Taste zum Stummschalten, 0 = Sound, 1 = Mikro
    static int MuteFlow(D key) { var a = J.O(key, "action"); string id = J.S(a, "type") == "cmd" ? J.S(a, "id") : ""; return id == "volmute" ? 0 : id == "mic" ? 1 : -1; }

    // Alle Tasten, die bestimmte Lautsprecher oder Mikrofone stummschalten, siehe Sound.Toggle
    public static Dictionary<string, string[]> Mutes()
    {
        var r = new Dictionary<string, string[]>();
        lock (gate) foreach (D l in J.A(data, "layouts")) foreach (D it in J.A(l, "items"))
        {
            var v = J.A(it, "vol"); int flow = J.S(it, "kind") == "key" ? MuteFlow(it) : -1;
            if (v.Length == 0 || flow < 0) continue;
            var k = new List<string> { flow.ToString() };
            foreach (var o in v) k.Add(J.S(o as D, "id"));
            r[J.S(it, "id")] = k.ToArray();
        }
        return r;
    }

    // Alle Tasten auf den Decks, die eine Szene oder Quelle in OBS schalten, siehe Obs.State
    public static HashSet<string> ObsKeys()
    {
        var r = new HashSet<string>();
        lock (gate) foreach (D l in J.A(data, "layouts")) foreach (D it in J.A(l, "items"))
        {
            var a = J.O(it, "action");
            if (J.S(a, "type") == "cmd" && Obs.IsKey(J.S(a, "id"))) r.Add(J.S(a, "id"));
        }
        return r;
    }

    // Trifft das auf den Befehl einer Taste oder einen Schritt ihres Ablaufs zu?
    public static bool Any(D a, Predicate<string> f) { return J.S(a, "type") == "cmd" && f(J.S(a, "id")) || Array.Exists(J.A(a, "steps"), delegate(object s) { return Any(s as D, f); }); }

    public static int Rev() { lock (gate) return J.I(data, "rev"); }

    static string Cut(string s, int n) { s = (s ?? "").Trim(); return s.Length > n ? s.Substring(0, n) : s; }
    static string Key(D a) { return J.S(a, "type") + "|" + J.S(a, "id"); }

    static void Collect(D a, HashSet<string> set)
    {
        if (a == null) return;
        set.Add(Key(a));
        foreach (var s in J.A(a, "steps")) Collect(s as D, set);
    }

    // Das Handy darf nur Bekanntes zuweisen: gefundene Programme, Spiele, Webadressen, feste Befehle.
    static D CleanAction(D a, HashSet<string> had, bool inner)
    {
        string t = J.S(a, "type"), id = J.S(a, "id"), label = Cut(J.S(a, "label"), 60);
        bool ok = false;
        if (t == "app") ok = Library.Apps.ContainsKey(id) || had.Contains(Key(a));
        else if (t == "game") ok = Library.Games.Exists(delegate(Game g) { return g.Id == id; }) || had.Contains(Key(a));
        else if (t == "folder") ok = Array.IndexOf(Folders, id) >= 0;
        else if (t == "cmd") ok = Array.IndexOf(Cmds, id) >= 0 || System.Text.RegularExpressions.Regex.IsMatch(id, @"\Adcroom:[0-9]{1,22}\z") // fester Sprachkanal
            || Sound.IsSwitch(id) || Obs.IsKey(id); // festes Audiogerät, Szene oder Quelle in OBS
        else if (t == "url")
        {
            Uri u;
            ok = id.Length < 2000 && Uri.TryCreate(id, UriKind.Absolute, out u) && (u.Scheme == "http" || u.Scheme == "https");
            if (!ok) throw new Bad(Lang.T("Die Adresse muss mit http:// oder https:// beginnen."));
        }
        else if (t == "macro" && !inner)
        {
            var steps = new List<object>();
            foreach (var s in J.A(a, "steps")) steps.Add(CleanAction(s as D, had, true));
            if (steps.Count == 0 || steps.Count > 10) throw new Bad(Lang.T("Ein Ablauf braucht 1 bis 10 Schritte."));
            return J.New("type", t, "steps", steps.ToArray());
        }
        if (!ok) throw new Bad(Lang.T("Diese Aktion ist am PC nicht bekannt."));
        return J.New("type", t, "id", id, "label", label);
    }

    static D CleanKey(D k, HashSet<string> had)
    {
        string name = Cut(J.S(k, "name"), 24), color = J.S(k, "color");
        if (name == "") throw new Bad(Lang.T("Die Taste braucht einen Namen."));
        if (!System.Text.RegularExpressions.Regex.IsMatch(color, "^#[0-9A-Fa-f]{6}$")) color = "#434A54";
        var c = J.New("id", Guid.NewGuid().ToString("N"), "kind", "key", "name", name, "color", color, "icon", Cut(J.S(k, "icon"), 12), "action", CleanAction(J.O(k, "action"), had, false));
        if (Named(k)) c["named"] = true;
        Alpha(c, k);
        OwnBack(c, k);
        // Welche Geräte eine Taste stummschaltet. Ohne Angabe das Standardgerät.
        int flow = MuteFlow(c); var vol = new List<object>();
        if (flow >= 0) foreach (var o in J.A(k, "vol")) { string id = J.S(o as D, "id"); if (vol.Count < 12 && Sound.CanMute(id, flow)) vol.Add(J.New("id", id, "name", Cut(J.S(o as D, "name"), 80))); }
        if (vol.Count > 0) c["vol"] = vol.ToArray();
        // Eigenes Symbol: Name eines eingebauten oder die Nummer eines Bildes, das am PC hochgeladen wurde
        string own = J.S(k, "own");
        if (System.Text.RegularExpressions.Regex.IsMatch(own, @"\A[a-z]{1,12}\z") || Pictures.Has(own)) c["own"] = own;
        return c;
    }

    static string Span(string s, bool widget, bool gif, bool bat) { return !widget ? (s == "h" || s == "v" || s == "q" ? s : "1") : s == "v" || s == "q" && gif || s == "1" && (gif || bat) ? s : "h"; }

    // Belegt die Felder eines Elements: 1, h = 2 breit, v = 2 hoch, q = 2 x 2.
    static bool Take(HashSet<int> used, int p, string span, int cols, int rows)
    {
        bool wide = span == "h" || span == "q", high = span == "v" || span == "q";
        if (p < 0 || p >= cols * rows || wide && p % cols == cols - 1 || high && p + cols >= cols * rows) return false;
        return used.Add(p) && (!wide || used.Add(p + 1)) && (!high || used.Add(p + cols)) && (span != "q" || used.Add(p + cols + 1));
    }

    public static bool UsesGif(string id)
    {
        lock (gate)
        {
            foreach (D it in AllItems())
            {
                if (J.S(it, "media") == id || J.S(J.O(it, "bg"), "media") == id) return true;
                foreach (var u in J.A(it, "under")) if (J.S(J.O(u as D, "bg"), "media") == id) return true;
            }
            foreach (D l in J.A(data, "layouts"))
            {
                if (J.S(J.O(J.O(l, "look"), "keys"), "media") == id) return true;
                foreach (D p in J.A(l, "profiles")) if (J.S(J.O(J.O(p, "look"), "keys"), "media") == id) return true;
            }
            return false;
        }
    }

    // Farben eines Layouts: back = ganzer Hintergrund, gap = zwischen den Knöpfen, clear = Durchsichtigkeit der Knöpfe in Prozent, full = ganz farbige Knöpfe, keys = Hintergrund aller Knöpfe.
    static D Look(D k)
    {
        return J.New("back", Paint(J.O(k, "back")), "gap", Paint(J.O(k, "gap")), "keys", Back(J.O(k, "keys")), "clear", Math.Max(0, Math.Min(70, J.I(k, "clear"))), "full", J.S(k, "full") == "True");
    }

    // Hintergrund von Knöpfen: wie Paint, dazu media = Bild je Knopf und wall = ein großes Bild über alle Knöpfe.
    static D Back(D p)
    {
        var r = Paint(p);
        string mode = J.S(p, "mode"), media = J.S(p, "media");
        if ((mode == "media" || mode == "wall") && Gifs.Has(media))
        {
            r["mode"] = mode; r["media"] = media;
            r["fit"] = J.S(p, "fit") == "fill" ? "fill" : "cover";
            r["dim"] = Math.Max(0, Math.Min(70, J.I(p, "dim")));
            Crop(r, p);
            Fx(r, p);
        }
        return r;
    }

    // Tempo, Helligkeit und Farben eines Bildes. Gespeichert wird nur, was vom Normalen abweicht.
    static void Fx(D to, D from)
    {
        var f = J.O(from, "fx");
        var r = new D();
        foreach (var x in new[] { new { K = "speed", Min = 25, Max = 400, Std = 100 }, new { K = "light", Min = 20, Max = 200, Std = 100 }, new { K = "contrast", Min = 20, Max = 200, Std = 100 }, new { K = "sat", Min = 0, Max = 200, Std = 100 }, new { K = "warm", Min = -100, Max = 100, Std = 0 } })
        {
            int n;
            if (!int.TryParse(J.S(f, x.K), out n)) continue;
            n = Math.Max(x.Min, Math.Min(x.Max, n));
            if (n != x.Std) r[x.K] = n;
        }
        if (r.Count > 0) to["fx"] = r;
    }

    // Ausschnitt eines Bildes, für Hoch- und Querformat getrennt: Lage in Promille (500 = Mitte), Zoom in Prozent (100 = füllt genau) und, wenn das Bild gedreht ist, der Winkel in Grad.
    static void Crop(D to, D from)
    {
        var c = J.O(from, "crop");
        var r = new D();
        foreach (string k in new[] { "tall", "wide" })
        {
            var a = J.A(c, k);
            int x, y, z, turn = 0;
            if (a.Length < 3 || a.Length > 4 || !int.TryParse("" + a[0], out x) || !int.TryParse("" + a[1], out y) || !int.TryParse("" + a[2], out z) || a.Length == 4 && !int.TryParse("" + a[3], out turn)) continue;
            var c4 = new List<object> { Math.Max(0, Math.Min(1000, x)), Math.Max(0, Math.Min(1000, y)), Math.Max(20, Math.Min(400, z)) };
            turn = (turn % 360 + 360) % 360;
            if (turn != 0) c4.Add(turn);
            r[k] = c4.ToArray();
        }
        if (r.Count > 0) to["crop"] = r;
    }

    // Eigener Hintergrund eines Elements, ohne Angabe gilt der für alle Knöpfe.
    static void OwnBack(D to, D from)
    {
        var b = Back(J.O(from, "bg"));
        if (J.S(b, "mode") == "wall") b["mode"] = "media";
        if (J.S(b, "mode") != "none") to["bg"] = b;
    }

    static D Paint(D p)
    {
        string mode = J.S(p, "mode"), dir = J.S(p, "dir");
        if (mode != "solid" && mode != "grad") mode = "none";
        if (Array.IndexOf(new[] { "br", "r", "b", "bl" }, dir) < 0) dir = "br";
        var c = J.New("mode", mode, "a", Color(J.S(p, "a"), "#d11a2a"), "b", Color(J.S(p, "b"), "#000000"), "dir", dir);
        Alpha(c, p);
        return c;
    }

    // Deckkraft einer Farbe in Prozent. Ohne Angabe ist sie ganz deckend.
    static void Alpha(D to, D from)
    {
        int n;
        if (int.TryParse(J.S(from, "alpha"), out n) && n < 100) to["alpha"] = Math.Max(0, n);
    }

    static string Color(string s, string other) { return System.Text.RegularExpressions.Regex.IsMatch(s, @"\A#[0-9a-fA-F]{6}\z") ? s.ToLowerInvariant() : other; }

    static readonly string[] Sizes = { "3x2", "4x2", "4x3", "5x3", "6x3", "6x4", "8x4" };

    // Prüft ein Layout, das von einem Gerät oder aus einer Sicherung kommt. ids sammelt, welche Kennungen es schon gibt.
    static D CleanLayout(D l, HashSet<string> had, HashSet<string> ids)
    {
        string id = Cut(J.S(l, "id"), 40), name = Cut(J.S(l, "name"), 14);
        if (id == "" || name == "" || id == "auto" || !ids.Add(id)) throw new Bad(Lang.T("Jedes Layout braucht einen Namen."));
        // Raster im Querformat, im Hochformat gedreht.
        int cols = J.I(l, "cols"), rows = J.I(l, "rows");
        if (Array.IndexOf(Sizes, cols + "x" + rows) < 0) { cols = 4; rows = 3; }
        var used = new HashSet<int>();
        var wideUsed = new HashSet<int>();
        var items = new List<object>();
        foreach (var io in J.A(l, "items"))
        {
            var it = io as D;
            int slot = J.I(it, "slot");
            string span = J.S(it, "span");
            bool widget = J.S(it, "kind") == "widget";
            bool gif = widget && J.S(it, "widget") == "gif", bat = widget && J.S(it, "widget") == "battery";
            span = Span(span, widget, gif, bat);
            if (!Take(used, slot, span, rows, cols)) throw new Bad(Lang.T("Zwei Tasten liegen auf demselben Platz."));
            D c;
            // Tasten, die ein größeres Element verdeckt
            var under = new List<object>();
            foreach (var u in J.A(it, "under")) if (under.Count < 4) under.Add(u == null ? null : CleanKey((D)u, had));
            if (widget)
            {
                if (Array.IndexOf(Widgets, J.S(it, "widget")) < 0) throw new Bad(Lang.T("Unbekanntes Widget."));
                c = J.New("id", Guid.NewGuid().ToString("N"), "kind", "widget", "widget", J.S(it, "widget"), "under", under.ToArray());
                if (gif)
                {
                    c["media"] = Gifs.Has(J.S(it, "media")) ? J.S(it, "media") : "";
                    c["show"] = J.S(it, "show") == "all" ? "all" : "fill";
                    Crop(c, it);
                    Fx(c, it);
                }
                else OwnBack(c, it);
                if (J.S(it, "widget") == "clock" && J.S(it, "secs") == "True") c["secs"] = true;
                if (J.S(it, "widget") == "timer" || J.S(it, "widget") == "stopwatch") c["tid"] = Lasting(it, ids);
                if (J.S(it, "widget") == "timer") c["dur"] = J.I(it, "dur") == 0 ? 300 : Math.Max(10, Math.Min(86340, J.I(it, "dur"))); // Sekunden
                if (J.S(it, "widget") == "volume") Vol(c, it);
                if (J.S(it, "widget") == "battery") Bats(c, it);
            }
            else { c = CleanKey(it, had); if (span != "1") c["under"] = under.ToArray(); }
            c["slot"] = slot; c["span"] = span;
            if (it.ContainsKey("wide")) // eigener Platz im Querformat
            {
                int w = J.I(it, "wide");
                string ws = Span(J.S(it, "wspan"), widget, gif, bat);
                if (!Take(wideUsed, w, ws, cols, rows)) throw new Bad(Lang.T("Zwei Tasten liegen im Querformat auf demselben Platz."));
                c["wide"] = w; c["wspan"] = ws;
            }
            items.Add(c);
        }
        return J.New("id", id, "name", name, "cols", cols, "rows", rows, "items", items.ToArray(), "look", Look(J.O(l, "look")));
    }

    // Timer und Stoppuhren behalten ihre Kennung beim Speichern, damit sie am Handy weiterlaufen.
    static string Lasting(D it, HashSet<string> ids)
    {
        string t = J.S(it, "tid");
        return System.Text.RegularExpressions.Regex.IsMatch(t, @"\A[0-9a-f]{32}\z") && ids.Add("t:" + t) ? t : NewId();
    }

    public static void SaveLayouts(D body)
    {
        lock (gate)
        {
            if (J.I(body, "rev") != J.I(data, "rev")) throw new Bad(Lang.T("Das Deck wurde inzwischen woanders geändert. Bitte nochmal versuchen."));
            var had = new HashSet<string>();
            foreach (D it in AllItems())
            {
                Collect(J.O(it, "action"), had);
                foreach (var u in J.A(it, "under")) Collect(J.O(u as D, "action"), had);
            }
            var outL = new List<object>();
            var ids = new HashSet<string>();
            foreach (var lo in J.A(body, "layouts"))
            {
                var l = lo as D;
                var done = CleanLayout(l, had, ids);
                string id = J.S(done, "id"), name = J.S(done, "name");
                // Profile verwaltet nur der PC selbst. Ein kopiertes Layout ("from") nimmt seine Profile mit.
                D old = null;
                bool copy = false;
                foreach (D o in J.A(data, "layouts")) if (J.S(o, "id") == id) old = o;
                if (old == null) foreach (D o in J.A(data, "layouts")) if (J.S(o, "id") == J.S(l, "from")) { old = o; copy = true; }
                if (old != null)
                {
                    if (!copy && (Named(old) || J.S(old, "name") != name)) done["named"] = true;
                    done["profile"] = J.S(old, "profile");
                    done["profiles"] = !copy ? J.A(old, "profiles") : Array.ConvertAll<object, object>(J.A(old, "profiles"), delegate(object o)
                    {
                        var p = (D)o;
                        bool now = J.S(p, "id") == J.S(old, "profile");
                        var c = now ? J.New("id", NewId(), "name", J.S(p, "name"), "icon", J.S(p, "icon")) : CopyProfile(p, p, J.S(p, "name"));
                        if (Named(p)) c["named"] = true;
                        if (now) done["profile"] = J.S(c, "id");
                        return c;
                    });
                }
                Ensure(done);
                outL.Add(done);
            }
            if (outL.Count == 0 || outL.Count > 8) throw new Bad(Lang.T("Es sind 1 bis 8 Layouts möglich."));
            data["layouts"] = outL.ToArray();
            data["rev"] = J.I(data, "rev") + 1;
            if (!ids.Contains(J.S(data, "fallback"))) data["fallback"] = J.S((D)outL[0], "id");
            var rules = new List<object>(J.A(data, "rules"));
            rules.RemoveAll(delegate(object r) { return !ids.Contains(J.S((D)r, "layout")); });
            data["rules"] = rules.ToArray();
            Save();
        }
    }

    public static D FindAction(string keyId, out string name)
    {
        lock (gate) foreach (D l in J.A(data, "layouts")) foreach (D it in J.A(l, "items"))
            if (J.S(it, "id") == keyId && J.S(it, "kind") == "key") { name = J.S(it, "name"); return J.O(it, "action"); }
        name = "";
        return null;
    }

    public static List<string> Running(Snapshot n)
    {
        var r = new List<string>(); var sound = new Dictionary<string, string>();
        lock (gate) foreach (D l in J.A(data, "layouts")) foreach (D it in J.A(l, "items"))
        {
            var a = J.O(it, "action");
            if (J.S(a, "type") == "cmd" && J.S(a, "id").StartsWith("snd")) sound[J.S(it, "id")] = J.S(a, "id");
            App app;
            if (J.S(a, "type") == "app" && Library.Apps.TryGetValue(J.S(a, "id"), out app) && app.Process != "" && n.Names.Contains(app.Process)) r.Add(J.S(it, "id"));
        }
        try { r.AddRange(Sound.Active(sound)); } catch (Exception e) { Log.Write("Standardgerät: " + e.Message); }
        return r;
    }

    // ---- Regeln ----
    // Ist das aus, wechselt kein Gerät mehr von selbst. Fehlt die Angabe, ist es an.
    // Darf man das Deck auch am Handy ändern? Ist das aus, dienen die Geräte nur zum Drücken.
    public static bool Edit
    {
        get { lock (gate) return J.S(data, "edit") != "False"; }
        set { lock (gate) { data["edit"] = value; Save(); } }
    }

    // Soll das Display an den Geräten anbleiben, solange das Deck offen ist?
    public static bool Awake
    {
        get { lock (gate) return J.S(data, "awake") != "False"; }
        set { lock (gate) { data["awake"] = value; Save(); } }
    }

    // Layout-Leiste auf dem Deck. Ohne sie wechselt man nur durch Wischen.
    public static bool Bar
    {
        get { lock (gate) return J.S(data, "bar") != "False"; }
        set { lock (gate) { data["bar"] = value; Save(); } }
    }

    public static bool Auto
    {
        get { lock (gate) return J.S(data, "auto") != "False"; }
        set { lock (gate) { data["auto"] = value; Save(); } }
    }

    public static void Decide(Snapshot n)
    {
        lock (gate)
        {
            foreach (D r in J.A(data, "rules"))
            {
                string c = J.S(r, "cond"), v = J.S(r, "value");
                string why = c == "game" && n.GamePid != 0 ? n.GameName + Lang.T(" läuft")
                    : c == "running" && v != "" && n.Names.Contains(v) ? v + Lang.T(" läuft")
                    : c == "front" && v != "" && string.Equals(n.Front, v, StringComparison.OrdinalIgnoreCase) ? v + Lang.T(" ist vorne") : null;
                if (why == null) continue;
                n.Layout = J.S(r, "layout"); n.Why = why;
                return;
            }
            n.Layout = J.S(data, "fallback"); n.Why = Lang.T("keine Regel trifft zu");
        }
    }

    static bool HasLayout(string id) { foreach (D l in J.A(data, "layouts")) if (J.S(l, "id") == id) return true; return false; }
    static string Proc(string s) { s = Cut(s, 80); return s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? s.Substring(0, s.Length - 4) : s; }

    public static void SaveRules(D body)
    {
        lock (gate)
        {
            var l = new List<object>();
            foreach (var o in J.A(body, "rules"))
            {
                var r = o as D;
                string c = J.S(r, "cond");
                if (c != "game" && c != "running" && c != "front" || !HasLayout(J.S(r, "layout"))) throw new Bad(Lang.T("Ungültige Regel."));
                l.Add(J.New("cond", c, "value", Proc(J.S(r, "value")), "layout", J.S(r, "layout")));
            }
            if (!HasLayout(J.S(body, "fallback"))) throw new Bad(Lang.T("Ungültiges Standard-Layout."));
            var ex = new List<object>();
            foreach (var o in J.A(body, "extraGames")) { string p = Proc("" + o); if (p != "") ex.Add(p); }
            data["rules"] = l.ToArray(); data["fallback"] = J.S(body, "fallback"); data["extraGames"] = ex.ToArray();
            Save();
        }
    }

    // Angezeigter Name des PCs. Leer heißt: der Name aus Windows.
    public static string PcName() { lock (gate) { string n = J.S(data, "pcName"); return n == "" ? Environment.MachineName : n; } }
    public static void SetPcName(string n) { lock (gate) { data["pcName"] = Cut(System.Text.RegularExpressions.Regex.Replace(n ?? "", @"\s+", " "), 24); Save(); } }

    public static D Admin()
    {
        lock (gate)
        {
            var dev = new List<object>();
            foreach (D d in J.A(data, "devices"))
            {
                DateTime t;
                dev.Add(J.New("id", J.S(d, "id"), "name", J.S(d, "name"), "since", J.S(d, "since"), "layout", HasLayout(J.S(d, "layout")) ? J.S(d, "layout") : "",
                    "on", seen.TryGetValue(J.S(d, "id"), out t) && (DateTime.UtcNow - t).TotalSeconds < 8));
            }
            return J.New("devices", dev, "auto", Auto, "bar", Bar, "edit", Edit, "awake", Awake, "rules", data["rules"], "fallback", data["fallback"], "extraGames", data["extraGames"]);
        }
    }

    // ---- Eigene Programme (nur am PC einstellbar) ----
    static void LoadCustom()
    {
        foreach (D c in J.A(data, "customApps"))
        {
            var a = new App { Id = J.S(c, "id"), Name = J.S(c, "name"), File = J.S(c, "path"), Process = Path.GetFileNameWithoutExtension(J.S(c, "path")) };
            Library.Apps[a.Id] = a;
        }
    }

    public static void AddCustom(string name, string path)
    {
        path = (path ?? "").Trim().Trim('"');
        if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !Path.IsPathRooted(path) || !File.Exists(path)) throw new Bad(Lang.T("Unter diesem Pfad liegt keine EXE-Datei."));
        name = Cut(name, 40);
        if (name == "") name = Path.GetFileNameWithoutExtension(path);
        lock (gate)
        {
            var l = new List<object>(J.A(data, "customApps"));
            l.Add(J.New("id", "own:" + Guid.NewGuid().ToString("N"), "name", name, "path", path));
            data["customApps"] = l.ToArray();
            Save();
            LoadCustom();
        }
    }

    // ---- Sicherung, siehe Backup ----
    static readonly string[] Switches = { "auto", "bar", "edit", "awake" };

    public static D Export()
    {
        lock (gate)
        {
            var r = J.New("airdeck", 1, "version", Paths.Version, "saved", DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss"));
            foreach (var k in new[] { "layouts", "rules", "fallback", "extraGames", "customApps", "pcName" }) if (data.ContainsKey(k)) r[k] = data[k];
            foreach (var k in Switches) r[k] = J.S(data, k) != "False";
            return Parse(Json(r)); // eigene Kopie, die sich nicht mehr ändert
        }
    }

    // Prüft alles wie bei einer Änderung am Deck und übernimmt es erst, wenn alles stimmt. Gekoppelte Geräte bleiben.
    public static void Import(D b)
    {
        lock (gate)
        {
            var had = new HashSet<string>(); var ids = new HashSet<string>(); var outL = new List<object>();
            foreach (var lo in J.A(b, "layouts")) foreach (var p in new List<object>(J.A(lo as D, "profiles")) { lo }) foreach (var it in J.A(p as D, "items"))
            {
                Collect(J.O(it as D, "action"), had);
                foreach (var u in J.A(it as D, "under")) Collect(J.O(u as D, "action"), had);
            }
            foreach (var lo in J.A(b, "layouts"))
            {
                var l = lo as D;
                var done = CleanLayout(l, had, ids);
                if (Named(l)) done["named"] = true;
                var profiles = new List<object>(); var seenP = new HashSet<string>();
                foreach (var po in J.A(l, "profiles"))
                {
                    var p = po as D;
                    string id = J.S(p, "id"), name = Cut(J.S(p, "name"), 20);
                    if (id == "" || id.Length > 40 || name == "" || !seenP.Add(id) || profiles.Count >= MostProfiles) continue;
                    var c = J.New("id", id, "name", name, "icon", Pictures.Has(J.S(p, "icon")) ? J.S(p, "icon") : "");
                    if (Named(p)) c["named"] = true;
                    if (id == J.S(l, "profile")) done["profile"] = id;
                    else
                    {
                        var q = new D(p); q["id"] = "p" + ids.Count; q["name"] = "p";
                        var clean = CleanLayout(q, had, ids);
                        foreach (var k in Parts) c[k] = clean[k];
                    }
                    profiles.Add(c);
                }
                // Fehlt das aktive Profil in der Liste, bekommt der Inhalt des Layouts ein eigenes
                if (!done.ContainsKey("profile")) { string id = NewId(); profiles.Insert(0, J.New("id", id, "name", Lang.T("Standard"))); done["profile"] = id; }
                done["profiles"] = profiles.ToArray();
                outL.Add(done);
            }
            if (outL.Count == 0 || outL.Count > 8) throw new Bad(Lang.T("Es sind 1 bis 8 Layouts möglich."));
            var has = new HashSet<string>(outL.ConvertAll<string>(delegate(object o) { return J.S(o as D, "id"); }));

            var rules = new List<object>();
            foreach (var o in J.A(b, "rules"))
            {
                var r = o as D; string c = J.S(r, "cond");
                if ((c == "game" || c == "running" || c == "front") && has.Contains(J.S(r, "layout"))) rules.Add(J.New("cond", c, "value", Proc(J.S(r, "value")), "layout", J.S(r, "layout")));
            }
            var extra = new List<object>();
            foreach (var o in J.A(b, "extraGames")) { string p = Proc("" + o); if (p != "") extra.Add(p); }
            var apps = new List<object>(J.A(data, "customApps"));
            foreach (var o in J.A(b, "customApps"))
            {
                var a = o as D; string id = J.S(a, "id"), path = J.S(a, "path");
                if (!System.Text.RegularExpressions.Regex.IsMatch(id, @"\Aown:[0-9a-f]{32}\z") || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !Path.IsPathRooted(path)) continue;
                if (!apps.Exists(delegate(object x) { return J.S(x as D, "id") == id; })) apps.Add(J.New("id", id, "name", Cut(J.S(a, "name"), 40), "path", path));
            }

            if (File.Exists(file)) File.Copy(file, Path.Combine(Dir, "config.vorher.json"), true); // falls es die falsche Sicherung war
            data["layouts"] = outL.ToArray(); data["rules"] = rules.ToArray(); data["extraGames"] = extra.ToArray(); data["customApps"] = apps.ToArray();
            data["fallback"] = has.Contains(J.S(b, "fallback")) ? J.S(b, "fallback") : J.S((D)outL[0], "id");
            foreach (var k in Switches) data[k] = J.S(b, k) != "False";
            data["pcName"] = Cut(J.S(b, "pcName"), 24);
            data["rev"] = J.I(data, "rev") + 1;
            StockNames();
            LoadCustom();
            Save();
            CleanIcons();
        }
    }

    // ---- Letztes Spiel ----
    public static void RememberGame(string name, string launch, string args)
    {
        lock (gate)
        {
            var last = J.O(data, "lastGame");
            if (J.S(last, "launch") == launch && J.S(last, "args") == args) return;
            data["lastGame"] = J.New("name", name, "launch", launch, "args", args);
            Save();
        }
    }
    public static D LastGame() { lock (gate) return J.O(data, "lastGame"); }

    // ---- Startbelegung aus dem, was auf dem PC gefunden wurde ----
    static D FindApp(string name)
    {
        foreach (var a in Library.Apps.Values)
            if (a.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase)) return J.New("type", "app", "id", a.Id, "label", a.Name);
        return null;
    }
    static void Put(List<object> l, int slot, string name, string color, string icon, D action)
    {
        if (action != null) l.Add(J.New("id", Guid.NewGuid().ToString("N"), "kind", "key", "slot", slot, "span", "1", "name", name, "color", color, "icon", icon, "action", action));
    }
    static void Wid(List<object> l, int slot, string span, string w)
    {
        l.Add(J.New("id", Guid.NewGuid().ToString("N"), "kind", "widget", "slot", slot, "span", span, "widget", w, "under", new object[0]));
    }
    static D Url(string u) { return J.New("type", "url", "id", u, "label", u); }
    static D Cmd(string c) { return J.New("type", "cmd", "id", c, "label", ""); }

    static D Defaults()
    {
        const string B = "#2F62C9", V = "#7350BD", R = "#BB3B3B", S = "#434A54", T = "#1C7480", O = "#AD541B";
        D discord = FindApp("Discord"), obs = FindApp("OBS Studio"), steam = FindApp("Steam"), epic = FindApp("Epic Games");
        var a = new List<object>();
        Put(a, 0, "Browser", B, "globe", Url(Lang.T("https://www.google.de/"))); Put(a, 1, "YouTube", R, "play", Url("https://www.youtube.com/")); Put(a, 2, "Discord", V, "chat", discord);
        Put(a, 3, Lang.T("E-Mail"), T, "mail", Url("https://mail.google.com/")); Put(a, 4, "Downloads", S, "folder", J.New("type", "folder", "id", "downloads", "label", "Downloads")); Put(a, 5, Lang.T("Mikro"), S, "mic", Cmd("mic"));
        Wid(a, 6, "h", "clock"); Put(a, 8, Lang.T("Letztes Spiel"), B, "game", Cmd("lastgame"));
        Wid(a, 9, "h", "music"); Put(a, 11, Lang.T("PC sperren"), S, "lock", Cmd("lock"));
        var g = new List<object>();
        Put(g, 0, "Steam", B, "game", steam); Put(g, 1, "Epic Games", S, "game", epic); Put(g, 2, "Discord", V, "chat", discord);
        var steps = new List<object>();
        if (obs != null) steps.Add(obs);
        if (discord != null) steps.Add(discord);
        if (steps.Count > 0) Put(g, 3, Lang.T("Stream-Setup"), O, "bolt", J.New("type", "macro", "steps", steps.ToArray()));
        Put(g, 4, Lang.T("Mikro"), S, "mic", Cmd("mic")); Put(g, 5, "OBS", S, "cam", obs);
        Wid(g, 6, "h", "perf"); Wid(g, 8, "v", "volume");
        Put(g, 9, "YouTube", R, "play", Url("https://www.youtube.com/")); Put(g, 10, Lang.T("Spiel beenden"), S, "stop", Cmd("closegame"));
        var s = new List<object>();
        Put(s, 0, "OBS", B, "cam", obs); Put(s, 1, Lang.T("Mikro"), S, "mic", Cmd("mic")); Put(s, 2, "Discord", V, "chat", discord);
        Put(s, 3, "Twitch", V, "chat", Url("https://dashboard.twitch.tv/")); Put(s, 4, "YouTube Studio", R, "play", Url("https://studio.youtube.com/")); Put(s, 5, Lang.T("Letztes Spiel"), B, "game", Cmd("lastgame"));
        Wid(s, 6, "h", "clock"); Wid(s, 8, "v", "volume"); Wid(s, 9, "h", "perf");
        return J.New("rev", 1, "devices", new object[0], "customApps", new object[0], "extraGames", new object[0], "fallback", "alltag",
            "rules", new object[] { J.New("cond", "running", "value", "obs64", "layout", "stream"), J.New("cond", "game", "value", "", "layout", "gaming") },
            "layouts", new object[] { J.New("id", "alltag", "name", Lang.T("Alltag"), "items", a.ToArray()), J.New("id", "gaming", "name", "Gaming", "items", g.ToArray()), J.New("id", "stream", "name", "Stream", "items", s.ToArray()) });
    }
}
