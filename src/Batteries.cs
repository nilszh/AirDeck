using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using D = System.Collections.Generic.Dictionary<string, object>;

// Akkustände von Maus, Headset und Co. Die liest BatteryHub aus, ein eigenes Programm, das man dazu installieren kann:
// https://github.com/krisgfx9/Wireless-Device-Battery-Monitor. Läuft es, liest AirDeck seine status.json, sonst fragt AirDeck
// mit "BatteryHub.exe --json" nach. Beides ist dort für andere Programme vorgesehen (docs/yasb.md).
static class Batteries
{
    // Selten genug, dass Headsets, die beim Auslesen kurz aussetzen, nicht stören.
    const int Every = 5 * 60000, Again = 20000;
    static bool running; // Die status.json ist frisch: Nachsehen kostet nichts und stört kein Gerät.
    static readonly object gate = new object();
    static object[] devices = new object[0];
    // Funkgeräte im Schlaf antworten nicht jedes Mal. BatteryHub sagt, wie lange der letzte Stand noch gilt (graceSec).
    class Seen { public D Device; public DateTime Until; }
    static readonly Dictionary<string, Seen> seen = new Dictionary<string, Seen>();
    static string state = "wait"; // wait = noch nichts gelesen, none = BatteryHub fehlt, error = keine Antwort, ok
    static int time;
    static bool busy;

    // Antwortet sofort mit dem letzten Stand und liest im Hintergrund neu, wenn er zu alt ist. soon: Am PC schaut gerade jemand hin.
    public static D Now(bool soon)
    {
        lock (gate)
        {
            int age = Environment.TickCount - time;
            if (!busy && (time == 0 || age > (soon || running || state != "ok" ? Again : Every))) { busy = true; ThreadPool.QueueUserWorkItem(delegate { Read(); }); }
            return J.New("state", state, "devices", devices);
        }
    }

    static void Read()
    {
        string s = "error"; object[] l = null; bool live = false;
        try
        {
            string text = null, fake = Path.Combine(Paths.Data, "akkus.json"); // nur im Testbetrieb: erfundene Geräte
            if (Paths.Test != "" && File.Exists(fake)) text = File.ReadAllText(fake);
            else if ((text = Snapshot()) != null) live = true;
            else
            {
                string exe = Find();
                if (exe == null) s = "none"; else text = Run(exe);
            }
            if (text != null) { l = List(text); s = "ok"; }
        }
        catch (Exception e) { Log.Write("BatteryHub: " + e.Message); }
        lock (gate) { state = s; running = live; if (l != null || s == "none") devices = l ?? new object[0]; time = Environment.TickCount | 1; busy = false; }
    }

    // BatteryHub schreibt jede Minute seinen Stand und löscht die Datei beim Beenden. Älter als drei Minuten gilt sie nicht mehr.
    static string Snapshot()
    {
        string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"WirelessBattery\status.json");
        try { return File.Exists(f) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalMinutes < 3 ? File.ReadAllText(f) : null; }
        catch (IOException) { return null; } // wird gerade geschrieben
    }

    static string Find()
    {
        const string path = @"Microsoft\Windows\CurrentVersion\Uninstall";
        foreach (var root in new[] { Registry.CurrentUser.OpenSubKey(@"Software\" + path), Registry.LocalMachine.OpenSubKey(@"SOFTWARE\" + path), Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\" + path) })
        {
            if (root == null) continue;
            using (root)
                foreach (var id in root.GetSubKeyNames())
                    try
                    {
                        using (var k = root.OpenSubKey(id))
                        {
                            if (k == null || !((k.GetValue("DisplayName") as string) ?? "").StartsWith("BatteryHub")) continue;
                            string f = Path.Combine(((k.GetValue("InstallLocation") as string) ?? "").Trim('"'), "BatteryHub.exe");
                            if (Path.IsPathRooted(f) && File.Exists(f)) return f;
                        }
                    }
                    catch (System.Security.SecurityException) { }
        }
        return null;
    }

    static string Run(string exe)
    {
        var i = new ProcessStartInfo(exe, "--json") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
        using (var p = Process.Start(i))
        {
            var text = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(15000)) { try { p.Kill(); } catch { } throw new Exception("keine Antwort"); }
            return text.Result;
        }
    }

    static object[] List(string text)
    {
        var l = new List<object>();
        foreach (var o in J.A(Config.Parse(text.TrimStart().StartsWith("[") ? "{\"devices\":" + text + "}" : text), "devices"))
        {
            var d = o as D;
            string id = J.S(d, "key"), name = J.S(d, "name").Trim();
            if (id == "" || id.Length > 160 || name == "" || l.Count >= 30) continue;
            int n;
            if (!int.TryParse(J.S(d, "percent"), out n) || n < 0 || n > 100) n = -1;
            var x = J.New("id", id, "name", name.Length > 60 ? name.Substring(0, 60) : name, "kind", J.S(d, "kind"), "percent", n, "charging", J.S(d, "charging") == "True", "on", J.S(d, "connected") == "True");
            l.Add(x);
            int keep;
            if (int.TryParse(J.S(d, "graceSec"), out keep) && keep > 0 && n >= 0) seen[id] = new Seen { Device = x, Until = DateTime.UtcNow.AddSeconds(Math.Min(keep, 86400)) };
            else seen.Remove(id);
        }
        foreach (var s in seen.Values) if (s.Until > DateTime.UtcNow && !l.Exists(delegate(object y) { return J.S((D)y, "id") == J.S(s.Device, "id"); })) l.Add(s.Device);
        return l.ToArray();
    }
}
