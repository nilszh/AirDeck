using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("AirDeck Setup")]
[assembly: AssemblyVersion("1.26.0.0")]

// Installiert AirDeck für den angemeldeten Benutzer, ohne Administratorrechte.
static class Setup
{
    [STAThread]
    static int Main(string[] args)
    {
        Paths.Init(args);
        Lang.Init(args, Path.Combine(Paths.Data, "config.json"), Path.Combine(Paths.OldData, "config.json"), Import());
        if (Array.IndexOf(args, "--update") >= 0) return Update(args);
        if (Array.IndexOf(args, "--silent") >= 0) { try { Install(true, Paths.Autostart || Paths.OldAutostart); return 0; } catch (Exception e) { File.WriteAllText(Path.Combine(Path.GetTempPath(), "airdeck-setup.log"), e.ToString()); return 1; } }
        Application.EnableVisualStyles();
        Application.Run(new SetupForm());
        return 0;
    }

    // Vom Programm selbst gestartet, nachdem der Nutzer dem Update zugestimmt hat. Danach läuft AirDeck in jedem Fall wieder.
    static int Update(string[] args)
    {
        string here = "";
        foreach (var a in args) if (a.StartsWith("--here=")) here = a.Substring(7);
        int code = 0;
        try
        {
            if (here == "") Install(File.Exists(Path.Combine(Paths.Desktop, Paths.Name + ".lnk")), Paths.Autostart || Paths.OldAutostart);
            else { Paths.App = here; Stop(); Unpack(Path.Combine(here, "AirDeck.exe")); }
        }
        catch (Exception e)
        {
            code = 1;
            MessageBox.Show(Lang.T("Das Update hat nicht geklappt, deine bisherige Version bleibt.\n") + e.Message, "AirDeck Update", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        try { Start(); } catch { }
        return code;
    }

    // Erst vollständig daneben schreiben, dann tauschen: Bricht etwas ab, bleibt die alte Version heil.
    static void Unpack(string exe)
    {
        string part = exe + ".neu";
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("AirDeck.exe")) using (var f = File.Create(part)) s.CopyTo(f);
        for (int i = 0; ; i++)
        {
            try { File.Delete(exe); break; } // Das beendete Programm gibt seine Datei manchmal erst kurz danach frei.
            catch (Exception) { if (i == 40) { File.Delete(part); throw; } System.Threading.Thread.Sleep(250); }
        }
        File.Move(part, exe);
    }

    [System.Runtime.InteropServices.DllImport("shell32")] static extern void SHChangeNotify(int what, int flags, IntPtr a, IntPtr b);

    static void Link(string folder, string exe)
    {
        Directory.CreateDirectory(folder);
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic l = shell.CreateShortcut(Path.Combine(folder, Paths.Name + ".lnk"));
        l.TargetPath = exe; l.Arguments = Paths.TestArg.Trim(); l.WorkingDirectory = Paths.App; l.Description = Lang.T("AirDeck: dein Handy als Stream Deck");
        l.Save();
    }

    public static string Import() { return Path.Combine(Path.GetDirectoryName(Paths.Exe), "config.json"); }

    static bool Has(string dir) { return File.Exists(Path.Combine(dir, "config.json")); }
    public static bool OldSettings { get { return Has(Paths.OldData) && !Has(Paths.Data); } }

    // Einstellungen aus der Zeit als Handy-Deck. Klappt das nicht, bricht das Setup ab, bevor etwas entfernt ist.
    static void TakeOver()
    {
        if (!OldSettings) return;
        if (!Directory.Exists(Paths.Data)) { Directory.CreateDirectory(Path.GetDirectoryName(Paths.Data)); Directory.Move(Paths.OldData, Paths.Data); }
        else
        {
            foreach (var part in new[] { "gifs", "profile", "" })
            {
                string from = Path.Combine(Paths.OldData, part), to = Path.Combine(Paths.Data, part);
                if (!Directory.Exists(from)) continue;
                Directory.CreateDirectory(to);
                foreach (var f in Directory.GetFiles(from)) if (!File.Exists(Path.Combine(to, Path.GetFileName(f)))) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
            }
        }
        try { if (Directory.Exists(Paths.OldCache) && !Directory.Exists(Paths.Cache)) { Directory.CreateDirectory(Path.GetDirectoryName(Paths.Cache)); Directory.Move(Paths.OldCache, Paths.Cache); } } catch { }
    }

    // Räumt nur weg, was das alte Setup angelegt hat.
    static void DropOld()
    {
        Paths.DropOldAutostart();
        foreach (var d in new[] { Paths.StartMenu, Paths.Desktop }) File.Delete(Path.Combine(d, Paths.OldName + ".lnk"));
        Registry.CurrentUser.DeleteSubKey(Paths.Uninstalls + Paths.OldName, false);
        try { File.Delete(Path.Combine(Paths.OldApp, "Handy-Deck.exe")); Directory.Delete(Paths.OldApp); } catch { }
        try { if (Paths.Test == "") Directory.Delete(Path.GetDirectoryName(Paths.OldCache)); } catch { }
    }

    static void Stop()
    {
        if (!Paths.Quit())
        {
            // Der Prototyp kennt das Zeichen zum Beenden noch nicht.
            foreach (var n in new[] { "AirDeck", "Handy-Deck" })
                foreach (var p in Process.GetProcessesByName(n)) using (p) if (Paths.Test == "") { p.Kill(); p.WaitForExit(3000); }
            if (!Paths.Quit()) throw new Exception(Lang.T("AirDeck läuft noch. Beende es über das Symbol neben der Uhr und versuche es nochmal."));
        }
    }

    // Gibt zurück, ob Einstellungen des Prototyps übernommen wurden.
    public static bool Install(bool desktop, bool autostart)
    {
        Stop();
        TakeOver();
        Directory.CreateDirectory(Paths.App);
        string exe = Path.Combine(Paths.App, "AirDeck.exe");
        Unpack(exe);

        // Vorhandene Einstellungen werden nie überschrieben.
        Directory.CreateDirectory(Paths.Data);
        bool taken = false;
        string to = Path.Combine(Paths.Data, "config.json");
        if (File.Exists(Import()) && !File.Exists(to))
        {
            foreach (var part in new[] { "gifs", "profile" })
            {
                string from = Path.Combine(Path.GetDirectoryName(Import()), part);
                if (!Directory.Exists(from)) continue;
                Directory.CreateDirectory(Path.Combine(Paths.Data, part));
                foreach (var g in Directory.GetFiles(from)) File.Copy(g, Path.Combine(Paths.Data, part, Path.GetFileName(g)), true);
            }
            File.Copy(Import(), to);
            taken = true;
        }

        Link(Paths.StartMenu, exe);
        if (desktop) Link(Paths.Desktop, exe);
        Paths.SetAutostart(autostart, exe);
        using (var k = Registry.CurrentUser.CreateSubKey(Paths.UninstallKey))
        {
            k.SetValue("DisplayName", Paths.Name); k.SetValue("DisplayVersion", Paths.Version); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", Paths.App);
            k.SetValue("UninstallString", "\"" + exe + "\" --uninstall" + Paths.TestArg);
            k.SetValue("EstimatedSize", (int)(new FileInfo(exe).Length / 1024)); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
        }
        DropOld();
        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); // Windows soll das neue Symbol gleich zeigen
        return taken;
    }

    public static void Start(string more = "") { Process.Start(new ProcessStartInfo(Path.Combine(Paths.App, "AirDeck.exe"), (more + Paths.TestArg).Trim()) { WorkingDirectory = Paths.App }); }
}

class SetupForm : Form
{
    readonly Label text = new Label();
    readonly CheckBox desk = new CheckBox(), auto = new CheckBox();
    readonly Button go = new Button(), lang = new Button();
    readonly Label title = new Label();
    bool done;

    public SetupForm()
    {
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        Text = "AirDeck Setup"; Icon = Icon.ExtractAssociatedIcon(Paths.Exe);
        ClientSize = new Size(480, 330); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(15, 17, 19); ForeColor = Color.FromArgb(244, 245, 246); Font = new Font("Segoe UI", 10.5f);
        title.Font = new Font("Segoe UI Semibold", 18f); title.Location = new Point(24, 20); title.Size = new Size(340, 40);
        lang.Location = new Point(376, 24); lang.Size = new Size(80, 30); lang.FlatStyle = FlatStyle.Flat; lang.FlatAppearance.BorderColor = Color.FromArgb(89, 97, 107); lang.Font = new Font("Segoe UI", 9f);
        lang.Click += delegate { Lang.En = !Lang.En; Words(); };
        text.Location = new Point(26, 68); text.Size = new Size(430, 104);
        existing = Setup.OldSettings || File.Exists(Import());
        desk.Checked = true; desk.Location = new Point(28, 180); desk.Size = new Size(420, 28);
        auto.Checked = Paths.Autostart || Paths.OldAutostart; auto.Location = new Point(28, 210); auto.Size = new Size(420, 28);
        go.Location = new Point(296, 268); go.Size = new Size(160, 42); go.FlatStyle = FlatStyle.Flat; go.FlatAppearance.BorderSize = 0;
        go.BackColor = Color.FromArgb(242, 193, 78); go.ForeColor = Color.FromArgb(23, 25, 28); go.Font = new Font("Segoe UI Semibold", 11f);
        go.Click += delegate { Click1(); };
        AcceptButton = go;
        Controls.AddRange(new Control[] { title, text, desk, auto, go, lang });
        Words();
    }

    bool existing, taken;

    void Words()
    {
        lang.Text = Lang.En ? "Deutsch" : "English";
        title.Text = Lang.T("AirDeck installieren"); desk.Text = Lang.T("Symbol auf dem Desktop"); auto.Text = Lang.T("Mit Windows starten");
        go.Text = Lang.T(done ? "Starten" : "Installieren");
        text.Text = done ? Lang.T("Fertig installiert.") + (taken ? Lang.T(" Deine Einstellungen sind übernommen.") : "") + Lang.T("\n\nWichtig: Fragt Windows gleich nach der Firewall, klick auf „Zulassen“. Sonst erreicht dein Handy den PC nicht.")
            : Lang.T("Dein Handy wird zum Stream Deck für diesen PC. Installiert wird nur für dein Benutzerkonto.") + (existing ? Lang.T("\n\nDeine bisherigen Layouts, GIFs und gekoppelten Handys werden übernommen.") : "");
    }

    static string Import() { string to = Path.Combine(Paths.Data, "config.json"); return File.Exists(to) ? "" : Setup.Import(); }

    void Click1()
    {
        if (done) { Setup.Start("--lang=" + Lang.Code); Close(); return; }
        go.Enabled = false; Cursor = Cursors.WaitCursor;
        try
        {
            taken = Setup.Install(desk.Checked, auto.Checked);
            done = true;
            desk.Visible = auto.Visible = false;
            text.Height = 180;
            Words();
        }
        catch (Exception e) { MessageBox.Show(Lang.T("Die Installation hat nicht geklappt:\n") + e.Message, "AirDeck Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        go.Enabled = true; Cursor = Cursors.Default;
    }
}
