using System;
using System.IO;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;

// Orte und Namen, die Programm und Setup gemeinsam nutzen.
// --test=ORDNER legt alles in einen eigenen Ordner, damit Tests die echte Installation nicht berühren.
static class Paths
{
    public const string Version = "1.22.0";
    public static bool Portable;
    public static bool Lan; // --lan: Auch der Testbetrieb ist im Heimnetz erreichbar, sonst nur auf diesem PC.
    public static bool FakeDiscord; // Der Testbetrieb spricht mit einem nachgebauten Discord, mit --discord mit dem echten.
    public static string Test = "", Name = "AirDeck", App, Data, Cache, StartMenu, Desktop;
    // Bis 1.15.1 hieß das Programm Handy-Deck. Das Setup zieht solche Installationen um.
    public static string OldName = "Handy-Deck", OldApp, OldData, OldCache;
    public static int Port = 8765;
    public static readonly string Exe = Assembly.GetExecutingAssembly().Location;

    static string In(Environment.SpecialFolder f, string rest) { return Path.Combine(Environment.GetFolderPath(f), rest); }

    public static void Init(string[] args)
    {
        bool realDiscord = false;
        foreach (var a in args)
        {
            if (a.StartsWith("--test=")) { Test = Path.GetFullPath(a.Substring(7)); Name = "AirDeck Test"; OldName = "Handy-Deck Test"; Port = 8766; }
            if (a == "--lan") Lan = true;
            if (a == "--discord") realDiscord = true;
            if (a.StartsWith("--port=")) int.TryParse(a.Substring(7), out Port);
        }
        bool t = Test != "";
        FakeDiscord = t && !realDiscord;
        App = t ? Path.Combine(Test, "programm") : In(Environment.SpecialFolder.LocalApplicationData, @"Programs\AirDeck");
        Data = t ? Path.Combine(Test, "daten") : In(Environment.SpecialFolder.ApplicationData, "AirDeck");
        Cache = t ? Path.Combine(Test, "fenster") : In(Environment.SpecialFolder.LocalApplicationData, @"AirDeck\Fenster");
        OldApp = t ? Path.Combine(Test, "app") : In(Environment.SpecialFolder.LocalApplicationData, @"Programs\Handy-Deck");
        OldData = t ? Path.Combine(Test, "data") : In(Environment.SpecialFolder.ApplicationData, "Handy-Deck");
        OldCache = t ? Path.Combine(Test, "cache") : In(Environment.SpecialFolder.LocalApplicationData, @"Handy-Deck\Fenster");
        StartMenu = t ? Path.Combine(Test, "start") : Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        Desktop = t ? Path.Combine(Test, "desktop") : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        // Portabel: Liegt portable.txt oder eine config.json neben der EXE, bleibt alles in diesem Ordner.
        string here = Path.GetDirectoryName(Exe);
        Portable = Path.GetFileName(Exe).IndexOf("Setup", StringComparison.OrdinalIgnoreCase) < 0 && (File.Exists(Path.Combine(here, "portable.txt")) || File.Exists(Path.Combine(here, "config.json")));
        if (Portable) { Data = here; Cache = Path.Combine(here, "fenster"); }
    }

    public static string TestArg { get { return Test == "" ? "" : " \"--test=" + Test + "\"" + (Port == 8766 ? "" : " --port=" + Port) + (Lan ? " --lan" : "") + (FakeDiscord ? "" : " --discord"); } }
    public static string UninstallKey { get { return Uninstalls + Name; } }
    public const string Uninstalls = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static EventWaitHandle Signal(string what) { return new EventWaitHandle(false, EventResetMode.AutoReset, "HandyDeck" + what /* bleibt so, damit das Setup auch alte Versionen beenden kann */  + Port); }

    // Eigener Eintrag, damit die portable Version den einer installierten nicht überschreibt.
    static string RunName { get { return Portable ? Name + " Portable" : Name; } }

    public static bool Autostart
    {
        get { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null; }
        set { SetAutostart(value, Exe); }
    }

    public static void SetAutostart(bool on, string exe)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            if (on) k.SetValue(RunName, "\"" + exe + "\" --no-open" + TestArg); else k.DeleteValue(RunName, false);
    }

    public static bool OldAutostart { get { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(OldName) != null; } }

    // Startete bisher Handy-Deck mit Windows, startet jetzt AirDeck. Die portable Version trägt nur ein, wo ihr Ordner jetzt liegt.
    public static void MoveAutostart()
    {
        if (Portable) { if (Autostart) Autostart = true; return; }
        if (!OldAutostart) return;
        Autostart = true;
        DropOldAutostart();
    }
    public static void DropOldAutostart() { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) k.DeleteValue(OldName, false); }

    // Bittet ein laufendes AirDeck, sich zu beenden. true, wenn danach keins mehr läuft.
    public static bool Quit()
    {
        using (var q = Signal("Quit")) q.Set();
        for (int i = 0; i < 30; i++)
        {
            bool free;
            using (new Mutex(true, "HandyDeckPrototyp" + Port, out free)) if (free) { using (var q = Signal("Quit")) q.Reset(); return true; }
            Thread.Sleep(100);
        }
        return false;
    }
}
