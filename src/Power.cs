using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// Befehle für den ganzen PC: herunterfahren, neu starten, Ruhezustand und Screenshot.
// Im Testbetrieb schaltet nichts davon den PC wirklich aus, es steht nur im Protokoll.
static class Power
{
    [DllImport("powrprof.dll")] [return: MarshalAs(UnmanagedType.I1)] static extern bool IsPwrHibernateAllowed();

    // Das alles beendet, was gerade läuft. Es geht nur nach einem Ja am Gerät.
    public static bool Ends(string id) { return id == "shutdown" || id == "restart" || id == "hibernate"; }

    public static string Do(string id)
    {
        if (id == "screenshot") return Shot();
        bool deep = id == "hibernate" && IsPwrHibernateAllowed();
        // Erst antworten, dann ausführen: Sonst erfährt das Handy nicht mehr, dass es geklappt hat.
        ThreadPool.QueueUserWorkItem(delegate
        {
            Thread.Sleep(1200);
            if (Paths.Test != "") { Log.Write("Test, nicht ausgeführt: " + id); return; }
            try
            {
                if (id == "hibernate") Application.SetSuspendState(deep ? PowerState.Hibernate : PowerState.Suspend, false, false);
                // Ohne /f und ohne Wartezeit: Programme mit Ungespeichertem dürfen noch nachfragen.
                else using (Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), id == "restart" ? "/r /t 0" : "/s /t 0") { UseShellExecute = false, CreateNoWindow = true })) { }
            }
            catch (Exception e) { Log.Write(id + ": " + e.Message); }
        });
        return id == "shutdown" ? Lang.T("PC fährt herunter") : id == "restart" ? Lang.T("PC startet neu") : deep ? Lang.T("PC geht in den Ruhezustand") : Lang.T("PC geht in den Energiesparmodus");
    }

    // Alle Bildschirme in einem Bild, im Ordner „Bilder“.
    static string Shot()
    {
        string dir = Paths.Test != "" ? Path.Combine(Paths.Test, "bilder") : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        Directory.CreateDirectory(dir);
        string name = "Screenshot " + DateTime.Now.ToString("dd-MM-yyyy HH-mm-ss"), file = Path.Combine(dir, name + ".png");
        for (int i = 2; File.Exists(file); i++) file = Path.Combine(dir, name + " (" + i + ").png");
        var r = SystemInformation.VirtualScreen;
        try
        {
            using (var b = new Bitmap(r.Width, r.Height))
            {
                using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                b.Save(file, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        catch (System.ComponentModel.Win32Exception) { throw new Bad(Lang.T("Der PC ist gesperrt. Dann geht kein Screenshot.")); }
        return Lang.T("Screenshot liegt im Ordner „Bilder“");
    }
}
