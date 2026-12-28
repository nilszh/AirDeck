using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using D = System.Collections.Generic.Dictionary<string, object>;

// Spricht mit der Discord-App auf diesem PC (Discord RPC über eine Named Pipe).
// Der Nutzer legt dafür einmal eine eigene Discord-Anwendung an. Kennung und Anmeldung liegen
// verschlüsselt (nur für dieses Windows-Konto lesbar) in discord.dat und verlassen den PC nur Richtung Discord.
static class Discord
{
    class Reply { public readonly ManualResetEvent Done = new ManualResetEvent(false); public D Msg; }
    class RpcError : Bad { public RpcError(string m) : base(m) { } }
    class Dead : Exception { public Dead(string m) : base(m) { } } // Anmeldung gilt nicht mehr

    static string PipeName { get { return !Paths.FakeDiscord ? "discord-ipc-" : "handydeck-test-ipc-"; } }
    static string TokenUrl { get { return !Paths.FakeDiscord ? "https://discord.com/api/oauth2/token" : "http://localhost:8767/token/"; } }
    const string Redirect = "http://localhost";
    static readonly string[] Voice = { "rpc", "rpc.voice.read", "rpc.voice.write" }, Share = { "rpc.screenshare.read", "rpc.screenshare.write" };

    static readonly object gate = new object(), writing = new object(), pressing = new object();
    static readonly AutoResetEvent wake = new AutoResetEvent(false);
    static readonly Dictionary<string, Reply> open = new Dictionary<string, Reply>();
    static D saved;                      // id, secret, access, refresh, until
    static NamedPipeClientStream pipe;
    static volatile bool ask;            // Nutzer hat „Verbinden“ geklickt: Discord darf nachfragen
    static volatile string status = "off", note = "", user = "";
    static volatile int mute = -1, deaf = -1, share = -1; // 1 = ja, 0 = nein, -1 = unbekannt
    static volatile bool canShare;

    static string FileName { get { return Path.Combine(Paths.Data, "discord.dat"); } }

    public static void Start()
    {
        try { if (File.Exists(FileName)) saved = Config.Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FileName), null, DataProtectionScope.CurrentUser))); }
        catch (Exception e) { Log.Write("Discord-Anmeldung nicht lesbar: " + e.Message); }
        var t = new Thread(Loop);
        t.IsBackground = true;
        t.Start();
    }

    static void Store()
    {
        lock (gate)
        {
            if (saved == null) { File.Delete(FileName); return; }
            File.WriteAllBytes(FileName, ProtectedData.Protect(Encoding.UTF8.GetBytes(Config.Json(saved)), null, DataProtectionScope.CurrentUser));
        }
    }

    // ---- Für die PC-Seite ----
    public static D Info() { return J.New("status", status, "note", Lang.T(note), "user", user, "share", canShare, "known", saved != null); }

    public static void Setup(D b)
    {
        if (J.S(b, "portal") == "True") { System.Diagnostics.Process.Start("https://discord.com/developers/applications"); return; }
        if (J.S(b, "off") == "True") { lock (gate) saved = null; Store(); ask = false; status = "off"; note = ""; Drop(); wake.Set(); return; }
        string id = J.S(b, "id").Trim(), secret = J.S(b, "secret").Trim();
        if (id != "" || secret != "")
        {
            if (!Regex.IsMatch(id, @"^\d{15,22}$")) throw new Bad(Lang.T("Die Client-ID ist eine lange Zahl. Kopier sie nochmal aus Discord."));
            if (!Regex.IsMatch(secret, @"^[\w\-]{20,100}$")) throw new Bad(Lang.T("Das Client Secret sieht nicht richtig aus. Kopier es nochmal aus Discord."));
            lock (gate) saved = J.New("id", id, "secret", secret);
            Store();
        }
        else if (saved == null) throw new Bad(Lang.T("Trag zuerst Client-ID und Client Secret ein."));
        ask = true; status = "wait"; note = "";
        Drop(); wake.Set();
    }

    // ---- Zustand und Tasten ----
    // 1 = an, 0 = aus, -1 = unbekannt
    public static int Mic { get { return mute < 0 ? -1 : mute == 1 || deaf == 1 ? 0 : 1; } }
    public static int Sound { get { return deaf < 0 ? -1 : 1 - deaf; } }
    public static int Stream { get { return share; } }

    public static string Press(string what)
    {
        if (what == "dcstream") return Show("toggle", "", false);
        if (what == "dcleave") return Leave();
        if (what == "dcchannel" || what == "dcserver") throw new Bad(Lang.T("Hier musst du etwas auswählen. Das geht nur mit einer eigenen Taste, nicht in einem Ablauf."));
        lock (pressing)
        {
            NeedOn();
            if (what == "dcmic")
            {
                bool on = Mic != 1;
                // Wer in Discord nichts hört, ist auch stumm. Mikro an hebt deshalb beides auf.
                TakeVoice(Ask("SET_VOICE_SETTINGS", on && deaf == 1 ? J.New("mute", false, "deaf", false) : J.New("mute", !on), null, 6000));
                return Mic == 1 ? Lang.T("Discord-Mikro ist an") : Lang.T("Discord-Mikro ist aus");
            }
            if (what == "dcsound")
            {
                TakeVoice(Ask("SET_VOICE_SETTINGS", J.New("deaf", Sound == 1), null, 6000));
                return Sound == 1 ? Lang.T("Discord-Sound ist an") : Lang.T("Discord-Sound ist aus");
            }
            throw new Bad(Lang.T("Unbekannter Befehl."));
        }
    }

    static void NeedOn()
    {
        if (status != "on") throw new Bad(status == "closed" ? Lang.T("Discord ist am PC nicht geöffnet.") : Lang.T("Discord ist noch nicht verbunden. Das geht am PC in AirDeck unter „Einstellungen“."));
    }

    static void NeedCall()
    {
        NeedOn();
        if (!canShare) throw new Bad(Lang.T("Discord erlaubt das Streamen über AirDeck gerade nicht."));
        if (Ask("GET_SELECTED_VOICE_CHANNEL", new D(), null, 6000) == null) throw new Bad(Lang.T("Geh in Discord zuerst in einen Sprachkanal."));
    }

    // ---- Bildschirm streamen ----
    static readonly object sharing = new object(); // eigene Sperre, damit Mikro und Sound beim Starten weiter gehen
    static List<Source> shown = new List<Source>(); // zuletzt gezeigt, nur das darf ein Gerät ansehen oder streamen

    public static D Choices()
    {
        NeedCall();
        List<Source> w = Sources.Windows(), s = Sources.Screens(), d = Sources.Devices();
        var all = new List<Source>(w); all.AddRange(s); all.AddRange(d);
        shown = all;
        Converter<Source, object> row = delegate(Source x) { return J.New("key", x.Key, "name", x.Name, "title", x.Title, "game", x.Game); };
        return J.New("active", share == 1, "apps", w.ConvertAll(row), "screens", s.ConvertAll(row), "devices", d.ConvertAll(row));
    }

    static Source Known(string key) { return shown.Find(delegate(Source x) { return x.Key == key; }); }
    public static Blob Icon(string key) { var s = Known(key); return s == null || string.IsNullOrEmpty(s.File) ? null : Icons.ForFile(s.File); }
    public static Blob Picture(string key) { var s = Known(key); return s == null || s.Key[0] == 'd' ? null : Sources.Picture(s); }

    static bool Started() { return share == 1; }
    static bool WaitStart(int ms) { for (int i = 0; i < ms && share != 1; i += 100) Thread.Sleep(100); return share == 1; }

    // how: toggle = Discord entscheidet, one = diese Quelle, pick = Auswahl am PC, stop = beenden
    public static string Show(string how, string key, bool swap)
    {
        lock (sharing)
        {
            NeedOn();
            if (share == 1)
            {
                bool start = how == "one" || how == "pick";
                if (start && !swap) throw new Bad(Lang.T("Du streamst schon. Beende zuerst den laufenden Stream."));
                if (how == "one") Check(key); // erst prüfen, dann den laufenden Stream beenden
                Ask("TOGGLE_SCREENSHARE", new D(), null, 10000);
                for (int i = 0; i < 30 && share == 1; i++) Thread.Sleep(100);
                if (!start) return Lang.T("Stream beendet");
                if (share == 1) throw new Bad(Lang.T("Discord hat den laufenden Stream nicht beendet. Versuch es nochmal."));
                Thread.Sleep(600); // Discord räumt den alten Stream noch auf
                try { return Begin(how, key); }
                catch (Bad e) { throw new Bad(Lang.T("Der alte Stream ist beendet. ") + e.Message); }
            }
            if (how == "stop") return Lang.T("Es läuft kein Stream");
            return Begin(how, key);
        }
    }

    static string Begin(string how, string key)
    {
        NeedCall();
        if (how == "one") return One(key);
            if (!Picker.Open) Ask("TOGGLE_SCREENSHARE", new D(), null, 10000);
            // Erkennt Discord ein Spiel, streamt es sofort. Sonst fragt es nach dem Bildschirm, dann muss sein Fenster nach vorne.
            if (WaitStart(1500)) return Lang.T("Stream läuft");
            Actions.ShowDiscord();
            return Lang.T("Wähl am PC in Discord aus, was du zeigen willst");
    }

    static Source Check(string key)
    {
        var s = Known(key);
        if (s == null) throw new Bad(Lang.T("Diese Auswahl ist veraltet. Öffne sie nochmal."));
        int kind = key[0] == 'w' ? 0 : key[0] == 's' ? 1 : 2;
        if (kind == 0)
        {
            var now = Sources.Windows().Find(delegate(Source x) { return x.Key == key && x.Pid == s.Pid; });
            if (now == null) throw new Bad(Lang.T("Dieses Fenster ist nicht mehr offen."));
            s = now; // der Titel kann sich geändert haben
        }
        return s;
    }

    static string One(string key)
    {
        var s = Check(key);
        int kind = key[0] == 'w' ? 0 : key[0] == 's' ? 1 : 2;
        if (s.Game)
        {
            Ask("TOGGLE_SCREENSHARE", J.New("pid", s.Pid), null, 10000);
            if (WaitStart(3000)) return s.Name + Lang.T(" wird gestreamt");
        }
        IntPtr front = Picker.GetForegroundWindow();
        if (!Picker.Open)
        {
            Ask("TOGGLE_SCREENSHARE", new D(), null, 10000);
            for (int i = 0; i < 25 && share != 1 && !Picker.Open; i++) Thread.Sleep(100);
            if (share == 1)
            {
                // Discord hat von allein ein Spiel genommen. Gezeigt wird nur, was angetippt wurde.
                if (s.Game) return Lang.T("Stream läuft");
                Ask("TOGGLE_SCREENSHARE", new D(), null, 10000);
                throw new Bad(Lang.T("Discord nimmt gerade von allein dein Spiel. Ich habe das wieder beendet. Tipp das Spiel selbst an oder wähl es in Discord am PC."));
            }
        }
        Actions.ShowDiscord();
        if (Picker.Wait(3000) && Picker.Choose(kind, s, Started))
        {
            if (front != IntPtr.Zero) try { Native.Focus(front); } catch { } // zurück zu dem, was vorher vorne war
            return s.Name + Lang.T(" wird gestreamt");
        }
        throw new Bad(Lang.T("Das hat in Discord nicht geklappt. Klick am PC in Discord auf „") + s.Name + Lang.T("“."));
    }

    // ---- Sprachkanal wechseln und verlassen ----
    static readonly object choosing = new object();
    static readonly Dictionary<string, D> servers = new Dictionary<string, D>();         // zuletzt gezeigt, nur das darf ein Gerät öffnen
    static readonly HashSet<string> rooms = new HashSet<string>();                       // ebenso die Kanäle
    static readonly Dictionary<string, Blob> icons = new Dictionary<string, Blob>();
    static string lastServer = "";

    static D Call() { return Ask("GET_SELECTED_VOICE_CHANNEL", new D(), null, 6000); }

    public static D Servers()
    {
        NeedOn();
        var now = Call();
        var list = new List<object>();
        lock (choosing)
        {
            servers.Clear();
            foreach (var o in J.A(Ask("GET_GUILDS", new D(), null, 8000), "guilds"))
            {
                var g = o as D;
                if (J.S(g, "id") == "") continue;
                servers[J.S(g, "id")] = g;
                list.Add(J.New("id", J.S(g, "id"), "name", J.S(g, "name"), "icon", J.S(g, "icon_url") != ""));
            }
        }
        return J.New("servers", list, "here", J.S(now, "guild_id"), "current", J.S(now, "id"));
    }

    // Kanäle des Servers, auf dem man gerade spricht oder zuletzt war. Gibt es keinen, kommt die Liste der Server.
    public static D Here()
    {
        var all = Servers();
        string id = J.S(all, "here") != "" ? J.S(all, "here") : lastServer;
        lock (choosing) if (!servers.ContainsKey(id)) return all;
        return Channels(id);
    }

    public static D Channels(string id)
    {
        NeedOn();
        D server;
        lock (choosing) if (!servers.TryGetValue(id, out server)) throw new Bad(Lang.T("Diese Auswahl ist veraltet. Öffne sie nochmal."));
        var now = Call();
        var found = new List<D>();
        var until = DateTime.UtcNow.AddSeconds(4);
        foreach (var o in J.A(Ask("GET_CHANNELS", J.New("guild_id", id), null, 8000), "channels"))
        {
            var c = o as D;
            int type = J.I(c, "type");
            if (type != 2 && type != 13) continue; // Sprachkanal und Bühne
            var people = new List<object>();
            D more = null;
            // Wer drin ist, steht nur beim einzelnen Kanal. Dauert das zu lange, fehlt nur diese Angabe.
            if (DateTime.UtcNow < until) try { more = Ask("GET_CHANNEL", J.New("channel_id", J.S(c, "id")), null, 1500); } catch (RpcError) { }
            foreach (var v in J.A(more, "voice_states"))
            {
                var u = J.O(v as D, "user");
                string nick = J.S(v as D, "nick");
                people.Add(nick != "" ? nick : J.S(u, "global_name") != "" ? J.S(u, "global_name") : J.S(u, "username"));
            }
            found.Add(J.New("id", J.S(c, "id"), "name", J.S(c, "name"), "stage", type == 13, "people", people, "limit", more == null ? 0 : J.I(more, "user_limit"), "at", more == null ? int.MaxValue : J.I(more, "position"), "n", found.Count));
        }
        found.Sort(delegate(D a, D b) { int d = ((int)a["at"]).CompareTo((int)b["at"]); return d != 0 ? d : ((int)a["n"]).CompareTo((int)b["n"]); });
        lock (choosing) foreach (var c in found) rooms.Add(J.S(c, "id"));
        lastServer = id;
        return J.New("server", J.New("id", id, "name", J.S(server, "name")), "channels", found, "current", J.S(now, "id"));
    }

    public static string Join(string id, bool swap)
    {
        lock (choosing) if (!rooms.Contains(id)) throw new Bad(Lang.T("Diese Auswahl ist veraltet. Öffne sie nochmal."));
        if (share == 1 && !swap) throw new Bad(Lang.T("Du streamst gerade. Beim Wechseln endet der Stream."));
        return Go(id);
    }

    // Geht in diesen Kanal. Auch für Tasten mit festem Kanal, deren Ziel in der Belegung am PC steht.
    public static string Go(string id)
    {
        lock (pressing)
        {
            NeedOn();
            var now = Call();
            if (J.S(now, "id") == id) return Lang.T("Du bist schon in ") + J.S(now, "name");
            var args = J.New("channel_id", id, "timeout", 10);
            if (now != null) args["force"] = true; // Discord verlangt das, wenn man schon in einem Kanal ist
            try { now = Ask("SELECT_VOICE_CHANNEL", args, null, 12000); }
            catch (RpcError e) { throw new Bad(Lang.T("Discord lässt dich nicht in diesen Kanal: ") + e.Message); }
            if (J.S(now, "guild_id") != "") lastServer = J.S(now, "guild_id");
            return Lang.T("Verbunden mit ") + J.S(now, "name");
        }
    }

    public static string Leave()
    {
        lock (pressing)
        {
            NeedOn();
            if (Call() == null) return Lang.T("Du bist in keinem Sprachkanal");
            Ask("SELECT_VOICE_CHANNEL", J.New("channel_id", null), null, 8000);
            return Lang.T("Verbindung getrennt");
        }
    }

    // Lädt der PC, damit das Handy nichts direkt aus dem Internet holt. Nur von Discords eigener Adresse.
    public static Blob ServerIcon(string id)
    {
        D g; Uri u; Blob b;
        lock (choosing) if (!servers.TryGetValue(id, out g)) return null;
        string at = J.S(g, "icon_url");
        if (!Uri.TryCreate(at, UriKind.Absolute, out u) || u.Scheme != "https" || u.Host != "cdn.discordapp.com") return null;
        lock (icons) if (icons.TryGetValue(at, out b)) return b;
        try
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var q = (HttpWebRequest)WebRequest.Create(u);
            q.UserAgent = "AirDeck"; q.Timeout = q.ReadWriteTimeout = 6000; q.AllowAutoRedirect = false;
            using (var a = (HttpWebResponse)q.GetResponse())
            using (var s = a.GetResponseStream())
            using (var m = new MemoryStream())
            {
                var part = new byte[16384];
                for (int n; (n = s.Read(part, 0, part.Length)) > 0; ) { m.Write(part, 0, n); if (m.Length > 2 << 20) return null; }
                if (a.StatusCode != HttpStatusCode.OK || !a.ContentType.StartsWith("image/") || a.ContentType.Contains("svg")) return null;
                b = new Blob { Data = m.ToArray(), Type = a.ContentType };
            }
        }
        catch (Exception e) { Log.Write("Discord, Serverbild: " + e.Message); return null; }
        lock (icons) icons[at] = b;
        return b;
    }

    static void TakeVoice(D v)
    {
        if (v == null) return;
        if (v.ContainsKey("deaf")) deaf = J.S(v, "deaf") == "True" ? 1 : 0;
        if (v.ContainsKey("mute")) mute = J.S(v, "mute") == "True" ? 1 : 0;
    }

    // ---- Verbindung ----
    static void Loop()
    {
        while (true)
        {
            D s; lock (gate) s = saved;
            if (s == null) { wake.WaitOne(); continue; }
            try { Session(); }
            catch (Exception e)
            {
                if (saved != null && status != "login")
                {
                    if (!(e is Bad)) Log.Write("Discord: " + e.Message);
                    if (status != "closed") { status = "error"; note = e is Bad ? e.Message : Lang.T("Die Verbindung zu Discord hat nicht geklappt."); }
                }
            }
            Drop();
            if (saved == null) { status = "off"; note = ""; }
            // Ohne Anmeldung wird erst nach einem Klick auf „Verbinden“ weitergemacht.
            wake.WaitOne(status == "login" ? Timeout.Infinite : 5000);
        }
    }

    static void Drop()
    {
        mute = deaf = share = -1; canShare = false;
        lock (choosing) { servers.Clear(); rooms.Clear(); }
        var p = pipe; pipe = null;
        if (p != null) try { p.Dispose(); } catch { }
        lock (open) { foreach (var r in open.Values) r.Done.Set(); open.Clear(); }
    }

    static NamedPipeClientStream Connect()
    {
        for (int i = 0; i < 10; i++)
        {
            var p = new NamedPipeClientStream(".", PipeName + i, PipeDirection.InOut, PipeOptions.Asynchronous);
            try { p.Connect(50); return p; } catch (TimeoutException) { p.Dispose(); } catch (IOException) { p.Dispose(); } catch (UnauthorizedAccessException) { p.Dispose(); }
        }
        return null;
    }

    static void Session()
    {
        D s; lock (gate) s = saved;
        bool mayAsk = ask;
        var p = Connect();
        if (p == null) { status = "closed"; note = ""; throw new Bad(Lang.T("Discord ist nicht geöffnet.")); }
        status = "wait"; note = "";
        pipe = p;
        var ended = new ManualResetEvent(false);
        var ready = new Reply();
        lock (open) open["READY"] = ready;
        string[] closed = { "" };
        var t = new Thread(delegate() { try { Read(p, closed); } catch { } if (pipe == p) Drop(); ready.Done.Set(); ended.Set(); });
        t.IsBackground = true; t.Start();
        Write(p, 0, J.New("v", 1, "client_id", J.S(s, "id")));
        if (!ready.Done.WaitOne(10000) || ready.Msg == null) throw new Bad(closed[0] != "" ? Lang.T("Discord sagt: ") + closed[0] : Lang.T("Discord antwortet nicht."));

        if (!SignIn(s, mayAsk))
        {
            status = "login"; note = Lang.T("Klick auf „Verbinden“ und bestätige danach das Fenster in Discord.");
            return;
        }
        ask = false;
        Ask("SUBSCRIBE", new D(), "VOICE_SETTINGS_UPDATE", 8000);
        TakeVoice(Ask("GET_VOICE_SETTINGS", new D(), null, 8000));
        try { Ask("SUBSCRIBE", new D(), "SCREENSHARE_STATE_UPDATE", 8000); canShare = true; if (share < 0) share = 0; }
        catch (Bad e) { Log.Write("Discord, Streamen: " + e.Message); }
        status = "on"; note = "";
        ended.WaitOne();
        if (status == "on") { status = "wait"; }
    }

    // Meldet sich an, wenn möglich ohne Nachfrage. false: der Nutzer muss erst zustimmen.
    static bool SignIn(D s, bool mayAsk)
    {
        if (J.S(s, "access") != "")
        {
            try
            {
                long until; long.TryParse(J.S(s, "until"), out until);
                if (until < Now() + 300) Refresh(s);
                try { Hello(s); }
                catch (RpcError) { Refresh(s); Hello(s); }
                return true;
            }
            catch (Dead) { }
            catch (RpcError) { }
            s.Remove("access"); s.Remove("refresh"); Store();
        }
        if (!mayAsk) return false;
        ask = false;
        status = "ask"; note = Lang.T("Bestätige jetzt das Fenster, das in Discord aufgegangen ist.");
        Actions.ShowDiscord();
        D r;
        try { r = Authorize(s, true); }
        catch (RpcError e)
        {
            if (e.Message.IndexOf("scope", StringComparison.OrdinalIgnoreCase) < 0) { status = "login"; note = Lang.T("Discord hat nicht zugestimmt: ") + e.Message; throw; }
            r = Authorize(s, false); // ohne Streamen
        }
        try { Token(s, "grant_type=authorization_code&redirect_uri=" + Uri.EscapeDataString(Redirect) + "&code=" + Uri.EscapeDataString(J.S(r, "code"))); }
        catch (Dead e) { status = "login"; note = Lang.T("Discord hat die Anmeldung abgelehnt (") + e.Message + Lang.T("). Prüfe Client Secret und Redirect, dann klick nochmal auf „Verbinden“."); throw; }
        Hello(s);
        return true;
    }

    static D Authorize(D s, bool withShare)
    {
        var scopes = new List<object>(Voice);
        if (withShare) scopes.AddRange(Share);
        return Ask("AUTHORIZE", J.New("client_id", J.S(s, "id"), "scopes", scopes.ToArray()), null, 180000);
    }

    static void Hello(D s)
    {
        var r = Ask("AUTHENTICATE", J.New("access_token", J.S(s, "access")), null, 15000);
        var u = J.O(r, "user");
        user = J.S(u, "global_name") != "" ? J.S(u, "global_name") : J.S(u, "username");
    }

    static long Now() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds; }
    static void Refresh(D s)
    {
        if (J.S(s, "refresh") == "") throw new Dead("abgelaufen");
        Token(s, "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(J.S(s, "refresh")));
    }

    static void Token(D s, string form)
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
        var q = (HttpWebRequest)WebRequest.Create(TokenUrl);
        q.Method = "POST"; q.ContentType = "application/x-www-form-urlencoded"; q.UserAgent = "AirDeck"; q.Timeout = 15000;
        var body = Encoding.UTF8.GetBytes(form + "&client_id=" + J.S(s, "id") + "&client_secret=" + Uri.EscapeDataString(J.S(s, "secret")));
        string text;
        try
        {
            using (var o = q.GetRequestStream()) o.Write(body, 0, body.Length);
            using (var a = q.GetResponse()) using (var r = new StreamReader(a.GetResponseStream())) text = r.ReadToEnd();
        }
        catch (WebException e)
        {
            var a = e.Response as HttpWebResponse;
            if (a != null && ((int)a.StatusCode == 400 || (int)a.StatusCode == 401))
                using (var r = new StreamReader(a.GetResponseStream())) { var err = Config.Parse(r.ReadToEnd()); throw new Dead(J.S(err, "error") != "" ? J.S(err, "error") : Lang.T("Fehler ") + (int)a.StatusCode); }
            throw new Bad(Lang.T("Discord ist im Internet gerade nicht erreichbar."));
        }
        var j = Config.Parse(text);
        if (J.S(j, "access_token") == "") throw new Dead(Lang.T("keine Antwort"));
        s["access"] = J.S(j, "access_token"); s["refresh"] = J.S(j, "refresh_token"); s["until"] = "" + (Now() + J.I(j, "expires_in"));
        lock (gate) if (saved != s) return; // inzwischen getrennt oder neu eingerichtet
        Store();
    }

    // ---- Nachrichten: 4 Byte Art, 4 Byte Länge, dann JSON ----
    static void Write(Stream p, int op, D d)
    {
        var b = Encoding.UTF8.GetBytes(Config.Json(d));
        var m = new byte[8 + b.Length];
        BitConverter.GetBytes(op).CopyTo(m, 0); BitConverter.GetBytes(b.Length).CopyTo(m, 4); b.CopyTo(m, 8);
        lock (writing) { p.Write(m, 0, m.Length); p.Flush(); }
    }

    static byte[] Take(Stream p, int n)
    {
        var b = new byte[n];
        for (int i = 0; i < n;) { int k = p.Read(b, i, n - i); if (k <= 0) throw new EndOfStreamException(); i += k; }
        return b;
    }

    static void Read(Stream p, string[] closed)
    {
        while (true)
        {
            var h = Take(p, 8);
            int op = BitConverter.ToInt32(h, 0), len = BitConverter.ToInt32(h, 4);
            if (len < 0 || len > 16 << 20) return;
            var m = Config.Parse(Encoding.UTF8.GetString(Take(p, len))) ?? new D();
            if (op == 2) { closed[0] = J.S(m, "message"); return; }
            if (op == 3) { Write(p, 4, m); continue; }
            string evt = J.S(m, "evt"), key = J.S(m, "nonce");
            if (key == "" && evt == "READY") key = "READY";
            Reply r = null;
            lock (open) if (key != "" && open.TryGetValue(key, out r)) open.Remove(key);
            if (r != null) { r.Msg = m; r.Done.Set(); }
            else if (evt == "VOICE_SETTINGS_UPDATE") TakeVoice(J.O(m, "data"));
            else if (evt == "SCREENSHARE_STATE_UPDATE") share = J.S(J.O(m, "data"), "active") == "True" ? 1 : 0;
        }
    }

    static D Ask(string cmd, D args, string evt, int ms)
    {
        var p = pipe;
        if (p == null) throw new Bad(Lang.T("Discord ist nicht verbunden."));
        string nonce = Guid.NewGuid().ToString();
        var r = new Reply();
        lock (open) open[nonce] = r;
        var m = J.New("cmd", cmd, "nonce", nonce, "args", args);
        if (evt != null) m["evt"] = evt;
        try { Write(p, 1, m); } catch (Exception) { throw new Bad(Lang.T("Discord ist nicht verbunden.")); }
        bool ok = r.Done.WaitOne(ms);
        lock (open) open.Remove(nonce);
        if (!ok || r.Msg == null) throw new Bad(ok ? Lang.T("Discord hat die Verbindung beendet.") : Lang.T("Discord antwortet nicht."));
        if (J.S(r.Msg, "evt") == "ERROR") throw new RpcError(J.S(J.O(r.Msg, "data"), "message"));
        return J.O(r.Msg, "data");
    }
}
