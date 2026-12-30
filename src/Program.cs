using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using D = System.Collections.Generic.Dictionary<string, object>;

static class Actions
{
    static void Open(string file, string args, string dir)
    {
        using (Process.Start(new ProcessStartInfo(file, args ?? "") { UseShellExecute = true, WorkingDirectory = dir ?? "" })) { }
    }

    static bool FocusRunning(string process)
    {
        if (string.IsNullOrEmpty(process)) return false;
        foreach (var p in Process.GetProcessesByName(process))
            using (p) if (p.MainWindowHandle != IntPtr.Zero) { Native.Focus(p.MainWindowHandle); return true; }
        return false;
    }

    public static void ShowDiscord() 
    {
        if (Paths.FakeDiscord) return;
        try { if (!FocusRunning("Discord")) Open("discord://", null, null); } catch { } // steckt es neben der Uhr, holt der Link es hervor
    }

    public static string Run(D a, string name)
    {
        string id = J.S(a, "id");
        switch (J.S(a, "type"))
        {
            case "app":
                App app;
                if (!Library.Apps.TryGetValue(id, out app)) throw new Bad(name + Lang.T(" ist am PC nicht mehr installiert."));
                if (FocusRunning(app.Process)) return name + Lang.T(" in den Vordergrund geholt");
                Open(app.File, app.Args, id.StartsWith("own:") ? Path.GetDirectoryName(app.File) : null);
                return name + Lang.T(" gestartet");
            case "game":
                var g = Library.Games.Find(delegate(Game x) { return x.Id == id; });
                if (g == null) throw new Bad(name + Lang.T(" ist am PC nicht mehr installiert."));
                Open(g.Launch, g.Args, null);
                return name + Lang.T(" wird gestartet");
            case "url": Open(id, null, null); return name + Lang.T(" geöffnet");
            case "folder": Open(Folder(id), null, null); return name + Lang.T(" geöffnet");
            case "macro":
                int ok = 0, all = 0;
                foreach (D s in J.A(a, "steps"))
                {
                    all++;
                    try { Run(s, J.S(s, "label")); ok++; Thread.Sleep(400); } catch (Exception e) { Log.Write("Ablauf " + name + ": " + e.Message); }
                }
                return name + ": " + ok + Lang.T(" von ") + all + Lang.T(" Schritten ausgeführt");
            case "cmd": return Cmd(id);
        }
        throw new Bad(Lang.T("Diese Taste hat keine Aktion."));
    }

    static string Folder(string id)
    {
        if (id == "downloads") return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        return Environment.GetFolderPath(id == "docs" ? Environment.SpecialFolder.MyDocuments : id == "pictures" ? Environment.SpecialFolder.MyPictures : id == "videos" ? Environment.SpecialFolder.MyVideos : Environment.SpecialFolder.DesktopDirectory);
    }

    public static string Cmd(string id)
    {
        if (id.StartsWith("snd")) return Sound.SetDefault(id);
        if (id.StartsWith("dcroom:")) return Discord.Go(id.Substring(7));
        if (id.StartsWith("obs")) return Obs.Press(id);
        switch (id)
        {
            case "shutdown": case "restart": case "hibernate": case "screenshot": return Power.Do(id);
            case "lock": Native.LockWorkStation(); return Lang.T("PC gesperrt");
            case "mic":
                int m = Audio.ToggleMute(1);
                if (m < 0) throw new Bad(Lang.T("Kein Mikrofon gefunden."));
                return m == 1 ? Lang.T("Mikrofon ist aus") : Lang.T("Mikrofon ist an");
            case "prev": Native.Tap(0xB1); return Lang.T("Voriger Titel");
            case "play": Native.Tap(0xB3); return Lang.T("Wiedergabe umgeschaltet");
            case "next": Native.Tap(0xB0); return Lang.T("Nächster Titel");
            case "volup": return Lang.T("Lautstärke ") + Audio.ChangeVolume(5) + " %";
            case "voldown": return Lang.T("Lautstärke ") + Audio.ChangeVolume(-5) + " %";
            case "volmute": { int v = Audio.ToggleMute(0); if (v < 0) throw new Bad(Lang.T("Kein Lautsprecher gefunden.")); return v == 1 ? Lang.T("Sound ist aus") : Lang.T("Sound ist an"); }
            case "dcmic": case "dcsound": case "dcstream": case "dcleave": case "dcchannel": case "dcserver": return Discord.Press(id);
            case "audioout": case "audioin": throw new Bad(Lang.T("Hier musst du etwas auswählen. Das geht nur mit einer eigenen Taste, nicht in einem Ablauf."));
            case "lastgame":
                var g = Config.LastGame();
                if (g == null) throw new Bad(Lang.T("Es wurde noch kein Spiel erkannt."));
                Open(J.S(g, "launch"), J.S(g, "args"), null);
                return J.S(g, "name") + Lang.T(" wird gestartet");
            case "closegame":
                int pid = Watcher.Now.GamePid;
                if (pid == 0) throw new Bad(Lang.T("Es läuft kein erkanntes Spiel."));
                using (var p = Process.GetProcessById(pid)) // höflich schließen, nie hart beenden
                    if (!p.CloseMainWindow()) throw new Bad(Lang.T("Das Spiel lässt sich von hier nicht schließen. Beende es am PC."));
                return Lang.T("Spiel wird geschlossen");
        }
        throw new Bad(Lang.T("Unbekannter Befehl."));
    }
}

static class Program
{
    static int Port { get { return Paths.Port; } }
    const string Letters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    static string code = NewCode();
    static int misses;
    static DateTime pageSeen = DateTime.MinValue;
    static readonly object pairGate = new object();

    static string NewCode()
    {
        var b = new byte[8]; var sb = new StringBuilder();
        using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
        foreach (var x in b) sb.Append(Letters[x % Letters.Length]);
        return sb.ToString();
    }

    static string LanIp()
    {
        try
        {
            // Verbindet nur lokal, sendet nichts: so nennt Windows die Adresse im Heimnetz.
            using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)) { s.Connect("192.0.2.1", 9); return ((IPEndPoint)s.LocalEndPoint).Address.ToString(); }
        }
        catch { return "127.0.0.1"; }
    }

    static DeckWindow window;
    // Nur das eigene Fenster lässt sich von hier vergrößern, ein Browser hat dafür seinen eigenen Zoom.
    static bool Own { get { var w = window; return w != null && !w.IsDisposed; } }
    static Control ui;
    static string Page { get { return "http://localhost:" + Port + "/pc"; } }
    static void OpenBrowser() { try { Process.Start(Page); } catch { } }

    static void OpenPage()
    {
        if (window == null || window.IsDisposed) { window = new DeckWindow(Page, OpenBrowser); window.Show(); }
        window.Raise();
        window.Activate();
        Native.Focus(window.Handle);
        Updates.Search(false);
    }

    // Wartet auf Zeichen anderer Prozesse: Fenster zeigen (zweiter Start) oder beenden (Setup).
    static void Listen(string what, Action act)
    {
        var t = new Thread(delegate() { using (var s = Paths.Signal(what)) while (true) { s.WaitOne(); ui.BeginInvoke(act); } });
        t.IsBackground = true;
        t.Start();
    }

    // Web-Dateien stecken in der EXE. Liegt ein Ordner web daneben, gilt der (zum Entwickeln).
    static readonly string webDir = Path.Combine(Path.GetDirectoryName(Paths.Exe), "web");
    static byte[] Web(string f)
    {
        string p = Path.Combine(webDir, f);
        if (File.Exists(p)) return File.ReadAllBytes(p);
        using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(f)) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
    }
    // Holt die passende Größe aus der Symboldatei, statt eine große zu verkleinern.
    public static Icon Symbol(Size n) { using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.ico")) return new Icon(s, n); }
    static string WebVersion() { string p = Path.Combine(webDir, "app.html"); return File.GetLastWriteTimeUtc(File.Exists(p) ? p : Paths.Exe).Ticks + Lang.Code; }

    // Läuft genau diese EXE schon?
    static bool Myself()
    {
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Paths.Exe)))
            using (p) if (p.Id != Process.GetCurrentProcess().Id && Paths.Exe.Equals(Native.PathOf(p.Id), StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    [STAThread]
    static void Main(string[] args)
    {
        bool quiet = Array.IndexOf(args, "--no-open") >= 0, first;
        Paths.Init(args);
        Lang.Init(args, Path.Combine(Paths.Data, "config.json"));
        Updates.Init(args);
        Application.EnableVisualStyles();
        if (Array.IndexOf(args, "--uninstall") >= 0) { Uninstall.Run(Array.IndexOf(args, "--silent") >= 0); return; }
        using (new Mutex(true, "HandyDeckPrototyp" + Port, out first))
        {
            if (!first && !quiet && Paths.Portable && !Myself()) { MessageBox.Show(Lang.T("Es läuft schon ein anderes AirDeck. Beende es zuerst mit einem Rechtsklick auf das Symbol neben der Uhr."), "AirDeck"); return; }
            if (!first) { if (!quiet) { Native.AllowSetForegroundWindow(-1); using (var s = Paths.Signal("Show")) s.Set(); } return; }
            TcpListener l;
            try
            {
                Directory.CreateDirectory(Paths.Data);
                Library.Scan();
                Config.Load();
                l = new TcpListener(Paths.Test == "" || Paths.Lan ? IPAddress.Any : IPAddress.Loopback, Port);
                l.Start();
            }
            catch (Exception e) { Log.Write("Start: " + e); MessageBox.Show(Lang.T("AirDeck konnte nicht starten:\n") + e.Message, "AirDeck"); return; }
            try { Paths.MoveAutostart(); } catch (Exception e) { Log.Write("Autostart: " + e.Message); }
            int w, io; ThreadPool.GetMinThreads(out w, out io); ThreadPool.SetMinThreads(Math.Max(w, 32), io); // wartende Geräte sollen niemanden aufhalten
            Watcher.Start();
            Discord.Start();
            Obs.Start();
            var t = new Thread(delegate()
            {
                while (true)
                {
                    try { var c = l.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(delegate { Serve(c); }); }
                    catch (Exception e) { Log.Write("Netz: " + e.Message); Thread.Sleep(200); }
                }
            });
            t.IsBackground = true;
            t.Start();
            ui = new Control();
            ui.CreateControl();
            var h = ui.Handle;
            Listen("Show", OpenPage);
            Listen("Quit", delegate { Application.Exit(); });
            if (!quiet) OpenPage();

            var menu = new ContextMenu();
            var open = menu.MenuItems.Add("", delegate { OpenPage(); });
            var auto = menu.MenuItems.Add("", delegate { Paths.Autostart = !Paths.Autostart; });
            var find = menu.MenuItems.Add("", delegate { OpenPage(); Updates.Search(true); }); // die Antwort steht im Fenster
            var lang = menu.MenuItems.Add("", delegate { Config.SetLang(!Lang.En); });
            var quit = menu.MenuItems.Add("", delegate { Application.Exit(); });
            menu.Popup += delegate
            {
                auto.Checked = Paths.Autostart;
                open.Text = Lang.T("AirDeck öffnen"); auto.Text = Lang.T("Mit Windows starten"); find.Text = Lang.T("Nach Updates suchen"); quit.Text = Lang.T("Beenden");
                lang.Text = Lang.En ? "Auf Deutsch umstellen" : "Switch to English";
            };
            using (var icon = new NotifyIcon { Icon = Program.Symbol(SystemInformation.SmallIconSize), Text = Paths.Name, Visible = true, ContextMenu = menu })
            {
                icon.DoubleClick += delegate { OpenPage(); };
                Application.Run();
                icon.Visible = false;
            }
            Watcher.Stop();
        }
    }

    static bool Private(IPAddress ip)
    {
        if (IPAddress.IsLoopback(ip)) return true;
        var b = ip.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 169 && b[1] == 254);
    }

    static void Serve(TcpClient c)
    {
        using (c)
        {
            try
            {
                c.ReceiveTimeout = c.SendTimeout = 5000;
                var ip = ((IPEndPoint)c.Client.RemoteEndPoint).Address;
                if (!Private(ip)) return; // nur Heimnetz
                var s = c.GetStream();
                var head = new MemoryStream();
                int x, tail = 0;
                var one = new BufferedStream(s, 4096);
                while (tail < 4)
                {
                    x = one.ReadByte();
                    if (x < 0 || head.Length > 16384) return;
                    head.WriteByte((byte)x);
                    tail = x == (tail % 2 == 0 ? 13 : 10) ? tail + 1 : x == 13 ? 1 : 0;
                }
                var lines = Encoding.ASCII.GetString(head.ToArray()).Split(new[] { "\r\n" }, StringSplitOptions.None);
                var rl = lines[0].Split(' ');
                if (rl.Length < 3) return;
                var h = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 1; i < lines.Length; i++) { int p = lines[i].IndexOf(':'); if (p > 0) h[lines[i].Substring(0, p)] = lines[i].Substring(p + 1).Trim(); }
                string v; int len = 0;
                if (h.TryGetValue("Content-Length", out v)) int.TryParse(v, out len);
                string path = rl[1].Split('?')[0];
                bool loop = IPAddress.IsLoopback(ip);
                // Große Dateien nur von gekoppelten Handys annehmen.
                if (len < 0 || len > (path == "/api/gifs" && Allowed(h, loop) ? Gifs.MaxBytes : path == Restoring && Local(h, loop) ? Backup.MaxBytes : 262144)) { Send(s, 413, "text/plain", Lang.T("zu groß")); return; }
                var body = new byte[len];
                for (int n = 0; n < len; ) { int r = one.Read(body, n, len - n); if (r <= 0) return; n += r; }
                Route(s, rl[0], path, h, loop, body);
            }
            catch (IOException) { }
            catch (Exception e) { Log.Write("Anfrage: " + e); }
        }
    }

    static void Send(Stream s, int status, string type, string text) { Send(s, status, type + "; charset=utf-8", Encoding.UTF8.GetBytes(text)); }

    static void Send(Stream s, int status, string type, byte[] b)
    {
        var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + " X\r\nContent-Type: " + type + "\r\nContent-Length: " + b.Length +
            "\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nX-Frame-Options: SAMEORIGIN\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n\r\n");
        s.Write(h, 0, h.Length); s.Write(b, 0, b.Length); s.Flush();
    }

    const string Restoring = "/api/admin/restore"; // die ZIP-Datei einer Sicherung, nur am PC selbst

    static string Head(Dictionary<string, string> h, string k) { string v; return h.TryGetValue(k, out v) ? v : ""; }

    static bool Here(Dictionary<string, string> h, bool loop) { string host = Head(h, "Host"); return loop && (host == "localhost:" + Port || host == "127.0.0.1:" + Port); }
    // Fremde Webseiten können den Kopf X-Deck nicht setzen.
    static bool Local(Dictionary<string, string> h, bool loop) { return Here(h, loop) && Head(h, "X-Deck") == "local"; }
    static bool Allowed(Dictionary<string, string> h, bool loop) { return Local(h, loop) || Config.Known(Token(h)); }
    static string Token(Dictionary<string, string> h) { return Head(h, "Authorization").Replace("Bearer ", ""); }

    static void Route(Stream s, string method, string path, Dictionary<string, string> h, bool loop, byte[] raw)
    {
        string host = Head(h, "Host");
        bool here = Here(h, loop);
        if (method == "GET" && !path.StartsWith("/api/"))
        {
            if (path == "/wach.mp4") { Send(s, 200, "video/mp4", Web("wach.mp4")); return; }
            if (path == "/icon.png") { Send(s, 200, "image/png", Web("icon.png")); return; }
            string f = path == "/" ? "app.html" : path == "/qr.js" ? "qr.js" : path == "/lang.js" ? "lang.js" : path == "/pc" && here ? "pc.html" : null;
            if (f == null) Send(s, 404, "text/plain", Lang.T("Nicht gefunden"));
            else if (f.EndsWith(".js")) Send(s, 200, "text/javascript; charset=utf-8", Web(f));
            else Send(s, 200, "text/html", Encoding.UTF8.GetString(Web(f)).Replace("<html lang=\"de\">", "<html lang=\"" + Lang.Code + "\">")); // lang.js richtet sich danach
            return;
        }
        string origin = Head(h, "Origin");
        if (origin != "" && origin != "http://" + host) { Send(s, 403, "text/plain", "Fremde Seite"); return; }
        bool local = Local(h, loop);
        string body = path == "/api/gifs" || path == Restoring ? "" : Encoding.UTF8.GetString(raw);
        try
        {
            if (!local && method == "POST" && !Config.Edit && Allowed(h, loop) && Array.IndexOf(new[] { "/api/layouts", "/api/gifs", "/api/gifs/delete", "/api/lang" }, path) >= 0) throw new Bad(Lang.T("Das Deck lässt sich nur am PC ändern."));
            object r;
            if (path == "/api/pair" && method == "POST") r = Pair(Config.Parse(body));
            else if (local && path == Restoring && method == "POST") { Backup.Restore(raw); r = J.New("ok", true); }
            else if (local && path.StartsWith("/api/admin")) r = AdminApi(path, method, Config.Parse(body));
            else if (path == "/api/gifs" && method == "POST" && Allowed(h, loop)) r = J.New("id", Gifs.Add(raw));
            else if (Allowed(h, loop)) r = Api(path, method, Config.Parse(body), local ? "" : Token(h));
            else { Send(s, 401, "application/json", Config.Json(J.New("error", Lang.T("Dieses Handy ist nicht gekoppelt.")))); return; }
            var file = r as Blob;
            if (file != null) { Send(s, 200, file.Type, file.Data); return; }
            if (r == null) Send(s, 404, "application/json", Config.Json(J.New("error", Lang.T("Nicht gefunden"))));
            else Send(s, 200, "application/json", Config.Json(r));
        }
        catch (Bad e) { Send(s, 400, "application/json", Config.Json(J.New("error", e.Message))); }
        catch (IOException) { throw; }
        catch (Exception e) { Log.Write(path + ": " + e); Send(s, 500, "application/json", Config.Json(J.New("error", Lang.T("Das hat am PC nicht geklappt: ") + e.Message))); }
    }

    static object Pair(D b)
    {
        lock (pairGate)
        {
            if ((DateTime.UtcNow - pageSeen).TotalSeconds > 15) throw new Bad(Lang.T("Klick am PC in AirDeck links auf „Handy koppeln“ und versuche es nochmal."));
            if (J.S(b, "code").Trim().ToUpperInvariant() != code)
            {
                Thread.Sleep(500);
                if (++misses >= 5) { code = NewCode(); misses = 0; }
                throw new Bad(Lang.T("Der Code stimmt nicht."));
            }
            code = NewCode(); misses = 0;
            return J.New("token", Config.AddDevice(J.S(b, "name")), "pc", Config.PcName());
        }
    }

    static object AdminApi(string path, string method, D b)
    {
        if (method == "POST")
        {
            if (path == "/api/admin/code") lock (pairGate)
            {
                bool open = J.S(b, "open") == "True";
                pageSeen = open ? DateTime.UtcNow : DateTime.MinValue;
                return J.New("address", "http://" + LanIp() + ":" + Port + "/", "code", open ? code : "");
            }
            if (path == "/api/admin/profile") return Config.Profile(J.S(b, "how"), b);
            if (path == "/api/admin/picture") return J.New("id", Pictures.Add(J.S(b, "data")));
            if (path == "/api/admin/rules") Config.SaveRules(b);
            else if (path == "/api/admin/remove") Config.RemoveDevice(J.S(b, "id"));
            else if (path == "/api/admin/device") Config.SetDevice(J.S(b, "id"), J.S(b, "name"), J.S(b, "layout"));
            else if (path == "/api/admin/auto") Config.Auto = J.S(b, "on") == "True";
            else if (path == "/api/admin/bar") Config.Bar = J.S(b, "on") == "True";
            else if (path == "/api/admin/awake") Config.Awake = J.S(b, "on") == "True";
            else if (path == "/api/admin/obs") Obs.Setup(b);
            else if (path == "/api/admin/edit") Config.Edit = J.S(b, "on") == "True";
            else if (path == "/api/admin/scale") { Config.Scale = J.I(b, "scale"); ui.BeginInvoke((Action)delegate { if (Own) window.Zoom(); }); }
            else if (path == "/api/admin/widen") ui.BeginInvoke((Action)delegate { if (Own) window.Widen(); });
            else if (path == "/api/admin/update")
            {
                string how = J.S(b, "how");
                if (how == "older") return Updates.Older();
                if (how == "search") Updates.Search(true);
                else if (how == "seen") Updates.Seen();
                else if (how == "install") Updates.Install(J.S(b, "version"));
                else throw new Bad(Lang.T("Unbekannter Befehl."));
                return Updates.Info();
            }
            else if (path == "/api/admin/open")
            {
                string what = J.S(b, "what");
                Process.Start(what == "battery" ? "https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/releases/latest" : what == "github" ? "https://github.com/nilszh/AirDeck" : what == "web" ? "https://airdeck.nilszh.de" + (Lang.En ? "" : "/de") : "https://discord.gg/7M2S966R8e");
            }
            else if (path == "/api/admin/discord") Discord.Setup(b);
            else if (path == "/api/admin/name") Config.SetPcName(J.S(b, "name"));
            else if (path == "/api/admin/autostart") Paths.Autostart = J.S(b, "on") == "True";
            else if (path == "/api/admin/program") Config.AddCustom(J.S(b, "name"), J.S(b, "path"));
            else return null;
            return J.New("ok", true);
        }
        if (path == "/api/admin/backup") return Backup.Make();
        if (path != "/api/admin") return null;
        var r = Config.Admin();
        var n = Watcher.Now;
        var names = new List<string>(n.Names);
        names.Sort(StringComparer.OrdinalIgnoreCase);
        r["pc"] = Config.PcName(); r["processes"] = names; r["layout"] = n.Layout; r["why"] = n.Why; r["games"] = Library.Games.Count; r["autostart"] = Paths.Autostart; r["version"] = Paths.Version; r["lang"] = Lang.Code; r["scale"] = Own ? Config.Scale : 0; r["discord"] = Discord.Info(); r["obs"] = Obs.Info(); r["update"] = Updates.Info();
        return r;
    }

    static int OnOff(int flow) { try { int m = Audio.Muted(flow); return m < 0 ? -1 : 1 - m; } catch { return -1; } }

    // Windows wird höchstens alle 100 ms gefragt, egal wie viele Geräte gerade zuschauen.
    static readonly object swGate = new object();
    static int swMic = -1, swSound = -1, swVolume = -1, swTime, volTime;
    static Dictionary<string, int> swVols = new Dictionary<string, int>(), swMutes = new Dictionary<string, int>();
    static D Switches()
    {
        lock (swGate)
        {
            if (swTime == 0 || Environment.TickCount - swTime >= 100) { swMic = OnOff(1); swSound = OnOff(0); try { swVolume = Audio.Volume(); } catch { swVolume = -1; } swTime = Environment.TickCount; }
            // Einzelne Geräte und Programme zu fragen dauert länger, deshalb seltener.
            if (volTime == 0 || Environment.TickCount - volTime >= 400) { try { swVols = Sound.Levels(Config.Volumes()); } catch (Exception e) { swVols = new Dictionary<string, int>(); Log.Write("Lautstärke: " + e.Message); } try { swMutes = Sound.On(Config.Mutes()); } catch (Exception e) { swMutes = new Dictionary<string, int>(); Log.Write("Stummschalten: " + e.Message); } volTime = Environment.TickCount; }
            var r = J.New("mic", swMic, "volmute", swSound, "dcmic", Discord.Mic, "dcsound", Discord.Sound, "dcstream", Discord.Stream, "obsrec", Obs.Rec, "obsstream", Obs.Live, "volume", swVolume);
            foreach (var id in Config.ObsKeys()) r[id] = Obs.State(id);
            foreach (var v in swVols) r["vol:" + v.Key] = v.Value;
            foreach (var v in swMutes) r["mute:" + v.Key] = v.Value;
            return r;
        }
    }

    // Antwortet erst, wenn sich ein Schalter geändert hat (oder nach 15 Sekunden). So springen die Symbole sofort um.
    static D WaitSwitches(D have)
    {
        for (int i = 0; ; i++)
        {
            var now = Switches();
            bool same = i < 150;
            foreach (var k in now) if (J.S(have, k.Key) != k.Value.ToString()) same = false;
            if (!same) return J.New("sw", now);
            Thread.Sleep(100);
        }
    }

    static object Api(string path, string method, D b, string token)
    {
        if (method == "GET")
        {
            if (path == "/api/layouts") return Config.Layouts();
            if (path == "/api/library")
            {
                var apps = new List<App>(Library.Apps.Values);
                apps.Sort(delegate(App x, App y) { return string.Compare(x.Name, y.Name, StringComparison.CurrentCultureIgnoreCase); });
                return J.New("apps", apps.ConvertAll<object>(delegate(App a) { return J.New("id", a.Id, "name", a.Name); }),
                    "games", Library.Games.FindAll(delegate(Game g) { return !string.IsNullOrEmpty(g.Launch); }).ConvertAll<object>(delegate(Game g) { return J.New("id", g.Id, "name", g.Name); }));
            }
            if (path.StartsWith("/api/icon/"))
            {
                string name; App app;
                var a = Config.FindAction(path.Substring(10), out name);
                if (a != null && J.S(a, "type") == "url") return Sites.For(J.S(a, "id"));
                return a != null && J.S(a, "type") == "app" && Library.Apps.TryGetValue(J.S(a, "id"), out app) ? Icons.For(app) : null;
            }
            if (path.StartsWith("/api/profile/icon/")) return Pictures.Get(path.Substring(18));
            if (path == "/api/audio") return Sound.Choices();
            if (path == "/api/battery") return Batteries.Now(true);
            if (path == "/api/audio/out") return Sound.Defaults(0);
            if (path == "/api/audio/in") return Sound.Defaults(1);
            if (path == "/api/obs") return Obs.Choices();
            if (path == "/api/share") return Discord.Choices();
            if (path.StartsWith("/api/share/pic/")) return Discord.Picture(path.Substring(15));
            if (path.StartsWith("/api/share/icon/")) return Discord.Icon(path.Substring(16));
            if (path == "/api/voice") return Discord.Servers();
            if (path == "/api/voice/here") return Discord.Here();
            if (path.StartsWith("/api/voice/icon/")) return Discord.ServerIcon(path.Substring(16));
            if (path.StartsWith("/api/voice/")) return Discord.Channels(path.Substring(11));
            if (path == "/api/gifs") return J.New("ids", Gifs.List());
            if (path.StartsWith("/api/gifs/")) return Gifs.Get(path.Substring(10));
            if (path == "/api/state")
            {
                var n = Watcher.Now;
                string own = Config.DeviceLayout(token);
                var sw = Switches();
                return J.New("v", WebVersion(), "pc", Config.PcName(), "rev", Config.Rev(), "layout", own == "" ? n.Layout : own, "why", own == "" ? n.Why : Lang.T("am PC für dieses Gerät eingestellt"), "own", own, "auto", Config.Auto, "bar", Config.Bar, "edit", Config.Edit, "awake", Config.Awake, "running", Config.Running(n), "cpu", n.Cpu, "ram", n.Ram,
                    "gpu", n.Gpu, "gpuTemp", n.GpuTemp, "volume", sw["volume"], "title", n.Title, "artist", n.Artist, "playing", n.Playing,
                    // 1 = an, 0 = aus, -1 = unbekannt
                    "game", n.GamePid != 0 ? n.GameName : "", "sw", sw, "bat", Config.HasWidget("battery") ? Batteries.Now(false) : null);
            }
            return null;
        }
        if (method != "POST") return null;
        if (path == "/api/layouts") { Config.SaveLayouts(b); return Config.Layouts(); }
        if (path == "/api/gifs/delete") { Gifs.Delete(J.S(b, "id")); return J.New("ok", true); }
        if (path == "/api/lang") { Config.SetLang(J.S(b, "lang") == "en"); return J.New("ok", true); }
        if (path == "/api/profile") return Config.Profile("use", b);
        if (path == "/api/share")
        {
            string how = J.S(b, "how");
            if (Array.IndexOf(new[] { "one", "pick", "stop" }, how) < 0) throw new Bad(Lang.T("Unbekannter Befehl."));
            return J.New("msg", Discord.Show(how, J.S(b, "key"), J.S(b, "swap") == "True"));
        }
        if (path == "/api/audio/default") { string done = Sound.SetDefault(J.S(b, "id")); lock (swGate) swTime = 0; return J.New("msg", done); }
        if (path == "/api/voice") return J.New("msg", J.S(b, "how") == "leave" ? Discord.Leave() : Discord.Join(J.S(b, "id"), J.S(b, "swap") == "True"));
        if (path == "/api/switches") return WaitSwitches(J.O(b, "have"));
        if (path == "/api/press")
        {
            string name;
            var a = Config.FindAction(J.S(b, "id"), out name);
            if (a == null) throw new Bad(Lang.T("Diese Taste gibt es nicht mehr."));
            // Was den PC ausschaltet, braucht ein Ja vom Gerät.
            if (J.S(b, "sure") != "True" && Config.Any(a, Power.Ends)) throw new Bad(Lang.T("Dafür fehlt die Rückfrage am Gerät. Lade das Deck dort neu."));
            if (J.S(a, "type") == "cmd" && J.S(a, "id") == "obsstream" && b.ContainsKey("on")) return J.New("msg", Obs.Stream(J.S(b, "on") == "True"));
            string[] mute; // bestimmte Lautsprecher oder Mikrofone, die Auswahl steht am PC
            if (Config.Mutes().TryGetValue(J.S(b, "id"), out mute))
            {
                int on = Sound.Toggle(mute);
                lock (swGate) volTime = 0;
                if (on < 0) throw new Bad(Array.Exists(mute, delegate(string t) { return t.StartsWith("app:"); }) ? Lang.T("Hier gibt es gerade nichts stummzuschalten. Das Gerät ist aus oder das Programm hat keinen Ton.") : Lang.T("Dieses Gerät ist gerade nicht angeschlossen."));
                return J.New("msg", mute[0] == "1" ? on == 1 ? Lang.T("Mikrofon ist an") : Lang.T("Mikrofon ist aus") : on == 1 ? Lang.T("Sound ist an") : Lang.T("Sound ist aus"));
            }
            return J.New("msg", Actions.Run(a, name));
        }
        if (path == "/api/cmd")
        {
            string c = J.S(b, "cmd");
            if (Array.IndexOf(new[] { "prev", "play", "next", "volup", "voldown", "volmute" }, c) < 0) throw new Bad(Lang.T("Unbekannter Befehl."));
            // Ein Lautstärke-Widget schickt nur seine Kennung. Was es regelt, steht am PC.
            string[] targets;
            if (c.StartsWith("vol") && c != "volmute" && Config.Volumes().TryGetValue(J.S(b, "id"), out targets))
            {
                int level = Sound.Change(targets, c == "volup" ? 5 : -5);
                lock (swGate) volTime = 0;
                if (level < 0) throw new Bad(Lang.T("Hier gibt es gerade nichts zu regeln. Das Gerät ist aus oder das Programm hat keinen Ton."));
                return J.New("msg", Lang.T("Lautstärke ") + level + " %", "volume", level);
            }
            string msg = Actions.Cmd(c);
            lock (swGate) swTime = 0; // gleich neu messen
            return J.New("msg", msg, "volume", Switches()["volume"]);
        }
        return null;
    }
}
