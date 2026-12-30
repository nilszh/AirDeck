using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using D = System.Collections.Generic.Dictionary<string, object>;

// Steuert OBS Studio über dessen eingebauten WebSocket-Server (Protokoll 5, ab OBS 28), nur auf diesem PC.
// Port und Passwort liest AirDeck nach einem Klick auf „Verbinden“ aus den Einstellungen von OBS. Von Hand eingetragene
// liegen verschlüsselt (nur für dieses Windows-Konto lesbar) in obs.dat. Beides verlässt den PC nie und geht an kein Handy.
static class Obs
{
    class Reply { public readonly ManualResetEvent Done = new ManualResetEvent(false); public D Msg; }
    class Item { public int Id; public string Name; public bool On; }

    static readonly object gate = new object(), writing = new object(), pressing = new object();
    static readonly AutoResetEvent wake = new AutoResetEvent(false), stale = new AutoResetEvent(false);
    static readonly Dictionary<string, Reply> open = new Dictionary<string, Reply>();
    static D saved;                       // auto oder port und password
    static ClientWebSocket ws;
    static volatile string status = "off", note = "";
    static volatile int rec = -1, live = -1; // 1 = läuft, 0 = aus, -1 = unbekannt
    static volatile string scene = "";
    static List<string> order = new List<string>();
    static Dictionary<string, List<Item>> scenes = new Dictionary<string, List<Item>>();
    static int number;

    static string FileName { get { return Path.Combine(Paths.Data, "obs.dat"); } }
    // Im Testbetrieb gilt eine nachgebaute Einstellung im Testordner, nie das echte OBS.
    static string ObsFile { get { return Paths.Test != "" ? Path.Combine(Paths.Test, "obs.json") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"obs-studio\plugin_config\obs-websocket\config.json"); } }

    public static void Start()
    {
        try { if (File.Exists(FileName)) saved = Config.Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FileName), null, DataProtectionScope.CurrentUser))); }
        catch (Exception e) { Log.Write("OBS-Zugang nicht lesbar: " + e.Message); }
        foreach (ThreadStart f in new ThreadStart[] { Loop, Refresh }) new Thread(f) { IsBackground = true }.Start();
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
    public static D Info() { lock (gate) return J.New("status", status, "note", Lang.T(note), "known", saved != null); }

    public static void Setup(D b)
    {
        if (J.S(b, "off") == "True") { lock (gate) saved = null; Store(); status = "off"; note = ""; Drop(); wake.Set(); return; }
        string port = J.S(b, "port").Trim(), password = J.S(b, "password");
        if (port != "" || password != "")
        {
            int n;
            if (port == "") port = "4455";
            if (!Regex.IsMatch(port, @"\A[0-9]{1,5}\z") || !int.TryParse(port, out n) || n < 1 || n > 65535) throw new Bad(Lang.T("Der Port ist eine Zahl, meistens 4455."));
            if (password.Length > 200) throw new Bad(Lang.T("Das Passwort ist zu lang."));
            lock (gate) saved = J.New("port", port, "password", password);
        }
        else lock (gate) saved = J.New("auto", true);
        Store();
        status = "wait"; note = "";
        Drop(); wake.Set();
    }

    // ---- Zustand ----
    public static int Rec { get { return rec; } }
    public static int Live { get { return live; } }

    static readonly Regex SceneId = new Regex(@"\Aobsscene:([^\s/]{1,900})\z"), SourceId = new Regex(@"\Aobssource:([^\s/]{1,900})/([^\s/]{1,900})\z");
    // Tasten mit fester Szene oder Quelle: „obsscene:Szene“ und „obssource:Szene/Quelle“, Namen wie in einer Adresse verschlüsselt
    public static bool IsKey(string id) { return SceneId.IsMatch(id) || SourceId.IsMatch(id); }

    static Item Find(string id)
    {
        var m = SourceId.Match(id); List<Item> l;
        if (!m.Success) return null;
        string s = Uri.UnescapeDataString(m.Groups[1].Value), n = Uri.UnescapeDataString(m.Groups[2].Value);
        lock (gate) return scenes.TryGetValue(s, out l) ? l.Find(delegate(Item x) { return x.Name == n; }) : null;
    }

    // Szene: 1 = gerade gezeigt. Quelle: 1 = eingeblendet. -1 = nicht verbunden oder nicht mehr da
    public static int State(string id)
    {
        if (status != "on") return -1;
        var m = SceneId.Match(id);
        if (m.Success) { string s = Uri.UnescapeDataString(m.Groups[1].Value); lock (gate) return !scenes.ContainsKey(s) ? -1 : s == scene ? 1 : 0; }
        var i = Find(id);
        return i == null ? -1 : i.On ? 1 : 0;
    }

    public static D Choices()
    {
        NeedOn();
        lock (gate) return J.New("current", scene, "scenes", order.ConvertAll<object>(delegate(string s) { return J.New("name", s, "sources", scenes[s].ConvertAll<object>(delegate(Item x) { return x.Name; })); }));
    }

    // ---- Tasten ----
    static void NeedOn()
    {
        if (status != "on") throw new Bad(status == "closed" ? Lang.T("OBS ist am PC nicht geöffnet.") : Lang.T("OBS ist noch nicht verbunden. Das geht am PC in AirDeck unter „Einstellungen“."));
    }

    public static string Press(string id)
    {
        if (id == "obsstream") return Stream(live != 1);
        lock (pressing)
        {
            NeedOn();
            if (id == "obsrec")
            {
                bool on = rec != 1;
                Ask(on ? "StartRecord" : "StopRecord", null);
                for (int i = 0; i < 50 && rec != (on ? 1 : 0); i++) Thread.Sleep(100);
                if (rec != (on ? 1 : 0)) throw new Bad(on ? Lang.T("OBS hat die Aufnahme nicht gestartet. Schau am PC in OBS nach.") : Lang.T("OBS beendet die Aufnahme noch."));
                return on ? Lang.T("Aufnahme läuft") : Lang.T("Aufnahme beendet");
            }
            var m = SceneId.Match(id);
            if (m.Success)
            {
                string s = Uri.UnescapeDataString(m.Groups[1].Value);
                lock (gate) if (!scenes.ContainsKey(s)) throw new Bad(Lang.T("Diese Szene gibt es in OBS nicht mehr."));
                Ask("SetCurrentProgramScene", J.New("sceneName", s));
                scene = s;
                return Lang.T("Szene: ") + s;
            }
            m = SourceId.Match(id);
            if (!m.Success) throw new Bad(Lang.T("Unbekannter Befehl."));
            var x = Find(id);
            if (x == null) throw new Bad(Lang.T("Diese Quelle gibt es in OBS nicht mehr."));
            bool show = !x.On;
            Ask("SetSceneItemEnabled", J.New("sceneName", Uri.UnescapeDataString(m.Groups[1].Value), "sceneItemId", x.Id, "sceneItemEnabled", show));
            x.On = show;
            return x.Name + (show ? Lang.T(" ist eingeblendet") : Lang.T(" ist ausgeblendet"));
        }
    }

    // on kommt vom Gerät: Hat sich der Stand seit der Rückfrage geändert, passiert nicht das Gegenteil.
    public static string Stream(bool on)
    {
        lock (pressing)
        {
            NeedOn();
            if (live == (on ? 1 : 0)) return on ? Lang.T("Stream läuft") : Lang.T("Es läuft kein Stream");
            Ask(on ? "StartStream" : "StopStream", null);
            for (int i = 0; i < 120 && live != (on ? 1 : 0); i++) Thread.Sleep(100);
            if (live != (on ? 1 : 0)) throw new Bad(on ? Lang.T("OBS hat den Stream nicht gestartet. Prüf in OBS die Einstellungen unter „Stream“.") : Lang.T("OBS beendet den Stream noch."));
            return on ? Lang.T("Stream läuft") : Lang.T("Stream beendet");
        }
    }

    // ---- Verbindung ----
    static bool Running()
    {
        if (Paths.Test != "") return true;
        bool r = false;
        foreach (var n in new[] { "obs64", "obs32" }) foreach (var p in Process.GetProcessesByName(n)) using (p) r = true;
        return r;
    }

    static void Loop()
    {
        while (true)
        {
            D s; lock (gate) s = saved;
            if (s == null) { status = "off"; note = ""; wake.WaitOne(); continue; }
            if (!Running()) { status = "closed"; note = ""; wake.WaitOne(3000); continue; }
            try { Session(s); if (saved == s) { status = "closed"; note = ""; } }
            catch (Bad e) { if (saved == s) { status = "error"; note = e.Message; } }
            catch (Exception e) { if (saved == s) { Log.Write("OBS: " + e.Message); status = "error"; note = Lang.T("OBS antwortet nicht. Ist in OBS unter „Werkzeuge“, „WebSocket-Servereinstellungen“ der Server eingeschaltet?"); } }
            Drop();
            wake.WaitOne(4000);
        }
    }

    static void Drop()
    {
        rec = live = -1; scene = "";
        var w = ws; ws = null;
        if (w != null) try { w.Abort(); w.Dispose(); } catch { }
        lock (gate) { order = new List<string>(); scenes = new Dictionary<string, List<Item>>(); }
        lock (open) { foreach (var r in open.Values) r.Done.Set(); open.Clear(); }
    }

    static void Access(D s, out string port, out string password)
    {
        port = J.S(s, "port"); password = J.S(s, "password");
        if (J.S(s, "auto") != "True") return;
        if (!File.Exists(ObsFile)) throw new Bad(Lang.T("Die Einstellungen von OBS sind nicht zu finden. Trag Port und Passwort selbst ein."));
        var c = Config.Parse(File.ReadAllText(ObsFile));
        if (J.S(c, "server_enabled") != "True") throw new Bad(Lang.T("Schalte in OBS unter „Werkzeuge“, „WebSocket-Servereinstellungen“ den WebSocket-Server ein."));
        port = J.I(c, "server_port") > 0 ? J.S(c, "server_port") : "4455"; password = J.S(c, "server_password");
    }

    static string Sha(string s) { using (var h = SHA256.Create()) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(s))); }

    static void Session(D s)
    {
        string port, password;
        Access(s, out port, out password);
        var w = new ClientWebSocket();
        w.Options.Proxy = null;
        w.Options.AddSubProtocol("obswebsocket.json");
        lock (gate) { if (saved != s) { w.Dispose(); return; } ws = w; }
        using (var stop = new CancellationTokenSource(6000)) w.ConnectAsync(new Uri("ws://127.0.0.1:" + port + "/"), stop.Token).Wait();
        bool known = false;
        while (true)
        {
            var m = Read(w, !known);
            if (m == null)
            {
                if ((int)(w.CloseStatus ?? 0) == 4009) throw new Bad(Lang.T("OBS nimmt das Passwort nicht an."));
                return;
            }
            var d = J.O(m, "d");
            switch (J.S(m, "op"))
            {
                case "0":
                    var auth = J.O(d, "authentication");
                    var id = J.New("rpcVersion", 1, "eventSubscriptions", 1 | 4 | 64 | 128); // Allgemeines, Szenen, Ausgaben, Quellen in Szenen
                    if (auth != null) id["authentication"] = Sha(Sha(password + J.S(auth, "salt")) + J.S(auth, "challenge"));
                    Write(w, J.New("op", 1, "d", id));
                    break;
                case "2": known = true; stale.Set(); break; // jetzt den Stand holen, in einem eigenen Faden
                case "5": Event(J.S(d, "eventType"), J.O(d, "eventData")); break;
                case "7":
                    Reply r;
                    lock (open) { if (open.TryGetValue(J.S(d, "requestId"), out r)) open.Remove(J.S(d, "requestId")); }
                    if (r != null) { r.Msg = d; r.Done.Set(); }
                    break;
            }
        }
    }

    static D Read(ClientWebSocket w, bool hurry)
    {
        var part = new byte[16384];
        using (var m = new MemoryStream()) using (var stop = new CancellationTokenSource())
        {
            if (hurry) stop.CancelAfter(8000);
            while (true)
            {
                var t = w.ReceiveAsync(new ArraySegment<byte>(part), stop.Token);
                t.Wait();
                if (t.Result.MessageType == WebSocketMessageType.Close) return null;
                m.Write(part, 0, t.Result.Count);
                if (m.Length > 16 << 20) throw new IOException("Nachricht zu groß");
                if (t.Result.EndOfMessage) return Config.Parse(Encoding.UTF8.GetString(m.ToArray())) ?? new D();
            }
        }
    }

    static void Event(string what, D e)
    {
        if (what == "StreamStateChanged") live = J.S(e, "outputActive") == "True" ? 1 : 0;
        else if (what == "RecordStateChanged") rec = J.S(e, "outputActive") == "True" ? 1 : 0;
        else if (what == "CurrentProgramSceneChanged") scene = J.S(e, "sceneName");
        else if (what == "SceneItemEnableStateChanged")
        {
            List<Item> l;
            lock (gate) if (scenes.TryGetValue(J.S(e, "sceneName"), out l)) foreach (var x in l) if (x.Id == J.I(e, "sceneItemId")) x.On = J.S(e, "sceneItemEnabled") == "True";
        }
        else if (what.StartsWith("Scene") || what.StartsWith("CurrentSceneCollection")) stale.Set(); // umbenannt, neu, gelöscht oder andere Sammlung
    }

    // Holt Szenen und Quellen neu, gebündelt, falls sich vieles auf einmal ändert.
    static void Refresh()
    {
        while (true)
        {
            stale.WaitOne();
            var w = ws;
            try
            {
                if (status == "on") Thread.Sleep(300);
                stale.Reset();
                var all = Ask("GetSceneList", null);
                var names = new List<string>(); var items = new Dictionary<string, List<Item>>();
                foreach (var o in J.A(all, "scenes")) names.Insert(0, J.S(o as D, "sceneName")); // OBS nennt die unterste zuerst
                foreach (var n in names)
                {
                    var l = new List<Item>();
                    foreach (var o in J.A(Ask("GetSceneItemList", J.New("sceneName", n)), "sceneItems")) l.Insert(0, new Item { Id = J.I(o as D, "sceneItemId"), Name = J.S(o as D, "sourceName"), On = J.S(o as D, "sceneItemEnabled") == "True" });
                    items[n] = l;
                }
                int r = J.S(Ask("GetRecordStatus", null), "outputActive") == "True" ? 1 : 0, s = J.S(Ask("GetStreamStatus", null), "outputActive") == "True" ? 1 : 0;
                lock (gate)
                {
                    if (w == null || ws != w) continue;
                    order = names; scenes = items; scene = J.S(all, "currentProgramSceneName"); rec = r; live = s;
                    status = "on"; note = "";
                }
            }
            catch (Exception e) { if (ws == w && w != null) { Log.Write("OBS, Szenen: " + e.Message); Thread.Sleep(1500); stale.Set(); } }
        }
    }

    static void Write(ClientWebSocket w, D d)
    {
        var b = Encoding.UTF8.GetBytes(Config.Json(d));
        using (var stop = new CancellationTokenSource(5000)) lock (writing) w.SendAsync(new ArraySegment<byte>(b), WebSocketMessageType.Text, true, stop.Token).Wait();
    }

    static D Ask(string what, D args)
    {
        var w = ws;
        if (w == null) throw new Bad(Lang.T("OBS ist nicht verbunden."));
        string id = Interlocked.Increment(ref number).ToString();
        var r = new Reply();
        lock (open) open[id] = r;
        var d = J.New("requestType", what, "requestId", id);
        if (args != null) d["requestData"] = args;
        try { Write(w, J.New("op", 6, "d", d)); } catch (Exception) { lock (open) open.Remove(id); throw new Bad(Lang.T("OBS ist nicht verbunden.")); }
        bool ok = r.Done.WaitOne(6000);
        lock (open) open.Remove(id);
        if (!ok || r.Msg == null) throw new Bad(ok ? Lang.T("OBS ist nicht verbunden.") : Lang.T("OBS antwortet nicht."));
        var st = J.O(r.Msg, "requestStatus");
        if (J.S(st, "result") != "True") throw new Bad(Lang.T("OBS sagt: ") + (J.S(st, "comment") != "" ? J.S(st, "comment") : Lang.T("Fehler ") + J.S(st, "code")));
        return J.O(r.Msg, "responseData");
    }
}
