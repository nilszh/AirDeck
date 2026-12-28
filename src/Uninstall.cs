using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

static class Uninstall
{
    // Entfernt nur, was das Setup angelegt hat. Layouts und GIFs nur auf Wunsch.
    public static void Run(bool silent)
    {
        if (Paths.Portable) return; // hier hat das Setup nichts angelegt
        bool all = false;
        if (!silent)
        {
            var r = MessageBox.Show(Lang.T("AirDeck wird entfernt.\n\nSollen auch deine Layouts, GIFs und gekoppelten Handys gelöscht werden?\n\nJa: alles löschen\nNein: Einstellungen behalten"), Lang.T("AirDeck entfernen"), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r == DialogResult.Cancel) return;
            all = r == DialogResult.Yes;
        }
        if (!Paths.Quit()) { if (!silent) MessageBox.Show(Lang.T("AirDeck läuft noch. Beende es über das Symbol neben der Uhr und versuche es nochmal."), "AirDeck"); return; }
        Paths.SetAutostart(false, "");
        foreach (var d in new[] { Paths.StartMenu, Paths.Desktop }) File.Delete(Path.Combine(d, Paths.Name + ".lnk"));
        Registry.CurrentUser.DeleteSubKey(Paths.UninstallKey, false);
        try { if (Directory.Exists(Paths.Cache)) Directory.Delete(Paths.Cache, true); } catch { }
        if (all)
        {
            foreach (var f in new[] { "config.json", "airdeck.log", "handy-deck.log", "discord.dat" }) File.Delete(Path.Combine(Paths.Data, f));
            foreach (var id in Gifs.List()) File.Delete(Path.Combine(Paths.Data, "gifs", id));
            try { Directory.Delete(Path.Combine(Paths.Data, "gifs")); } catch { }
            Pictures.Keep(new System.Collections.Generic.HashSet<string>(), true);
            try { Directory.Delete(Path.Combine(Paths.Data, "profile")); } catch { }
            try { Directory.Delete(Paths.Data); } catch { }
        }
        if (!silent) MessageBox.Show(Lang.T("AirDeck wurde entfernt."), "AirDeck");
        // Die laufende EXE kann sich nicht selbst löschen. Der Ordner geht nur weg, wenn er leer ist.
        if (string.Equals(Path.GetDirectoryName(Paths.Exe), Paths.App, StringComparison.OrdinalIgnoreCase))
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del \"" + Paths.Exe + "\" & rd \"" + Paths.App + "\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
    }
}
