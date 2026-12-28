using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;

// Discord hat keinen Befehl für „streame Bildschirm 2“. Deshalb wird in Discords eigener Auswahl
// das angetippte Feld gedrückt, über die Bedienungshilfen von Windows. Gelesen wird nur diese Auswahl.
static class Picker
{
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out PT p);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(PT p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, int d, UIntPtr e);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();

    static readonly string[][] Tabs = { new[] { "Anwendungen", "Applications" }, new[] { "Gesamter Bildschirm", "Entire Screen", "Screens" }, new[] { "Geräte", "Devices", "Capture Devices" } };
    static readonly Regex Share = new Regex("^(Bildschirm teilen|Live gehen|Teilen|Share Screen|Go Live|Share)$", RegexOptions.IgnoreCase);
    static readonly TreeWalker walk = TreeWalker.RawViewWalker;

    static List<AutomationElement> DiscordWindows()
    {
        var pids = new HashSet<int>();
        foreach (var p in Process.GetProcesses())
            using (p) if (!Paths.FakeDiscord ? p.ProcessName.StartsWith("Discord") : p.ProcessName == "msedge" && p.MainWindowTitle.StartsWith("Testauswahl")) pids.Add(p.Id);
        var l = new List<AutomationElement>();
        foreach (AutomationElement w in AutomationElement.RootElement.FindAll(TreeScope.Children, Condition.TrueCondition))
            try { if (pids.Contains(w.Current.ProcessId) && (!Paths.FakeDiscord || w.Current.Name.StartsWith("Testauswahl"))) l.Add(w); } catch (ElementNotAvailableException) { }
        return l;
    }

    static AutomationElement Tab(int kind)
    {
        var tabs = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem);
        foreach (var w in DiscordWindows())
            try { foreach (AutomationElement t in w.FindAll(TreeScope.Descendants, tabs)) if (Array.IndexOf(Tabs[kind], t.Current.Name.Trim()) >= 0) return t; } catch (ElementNotAvailableException) { }
        return null;
    }

    public static bool Open { get { return Tab(1) != null; } }
    public static bool Wait(int ms) { for (int i = 0; i < ms; i += 200) { if (Open) return true; Thread.Sleep(200); } return false; }

    // Der Teil des Fensters, der nur die Auswahl enthält.
    static AutomationElement Root(AutomationElement tab)
    {
        var e = tab;
        double most = 0;
        for (var p = tab; p != null && p != AutomationElement.RootElement; p = walk.GetParent(p)) most = Math.Max(most, p.Current.BoundingRectangle.Width);
        for (int i = 0; i < 12; i++)
        {
            var p = walk.GetParent(e);
            if (p == null || p == AutomationElement.RootElement || p.Current.BoundingRectangle.Width > most * 0.9) break;
            e = p;
        }
        return e;
    }

    // Drückt das passende Feld. started meldet, ob Discord streamt. false: nicht gefunden oder nichts passiert.
    public static bool Choose(int kind, Source s, Func<bool> started)
    {
        try
        {
            var tab = Tab(kind);
            if (tab == null) { Log.Write("Auswahl: Reiter " + kind + " fehlt"); return false; }
            object o;
            for (int i = 0; i < 3 && !Selected(tab); i++)
            {
                if (i < 2 && tab.TryGetCurrentPattern(i == 0 ? SelectionItemPattern.Pattern : InvokePattern.Pattern, out o))
                { if (i == 0) ((SelectionItemPattern)o).Select(); else ((InvokePattern)o).Invoke(); }
                else if (i == 2) Click(Middle(tab));
                Thread.Sleep(400);
                tab = Tab(kind);
                if (tab == null) return started();
            }
            AutomationElement hit = null, root = null;
            for (int i = 0; i < 20 && hit == null; i++) { root = Root(tab); hit = Find(root, kind, s); if (hit == null) Thread.Sleep(200); }
            if (hit == null) { Note(root, "Feld nicht gefunden"); return false; }

            var label = hit.Current.BoundingRectangle;
            // 1. Das Feld selbst drücken
            var b = hit;
            for (int i = 0; i < 5 && b != null && !Same(b, root); i++, b = walk.GetParent(b))
                if (b.TryGetCurrentPattern(InvokePattern.Pattern, out o)) { ((InvokePattern)o).Invoke(); if (Began(started, 2000)) return true; break; }
            // 2. Den Knopf „Bildschirm teilen“ drücken, falls er jetzt da ist
            if (!Open) return Began(started, 3000);
            if (PressShare(root, label) && Began(started, 2000)) return true;
            // 3. Wie von Hand: Maus kurz auf die Kachel, klicken, zurück
            if (!Open) return Began(started, 3000);
            hit = Find(root, kind, s) ?? hit;
            label = hit.Current.BoundingRectangle;
            var at = label.Height > 60 ? Middle(hit) : new PT { x = (int)(label.X + 60), y = (int)(label.Y - 60) }; // der Name steht unter dem Bild
            if (Click(at) && Began(started, 3000)) return true;
            if (Open && PressShare(root, label) && Began(started, 2500)) return true;
            Note(root, "Drücken ohne Wirkung");
            return started();
        }
        catch (ElementNotAvailableException) { return Began(started, 3000); }
        catch (InvalidOperationException) { return Began(started, 3000); }
        catch (Exception e) { Log.Write("Auswahl: " + e.Message); return started(); }
    }

    static bool Same(AutomationElement a, AutomationElement b) { return b != null && a.Equals(b); }
    static bool Selected(AutomationElement t) { object o; return t.TryGetCurrentPattern(SelectionItemPattern.Pattern, out o) && ((SelectionItemPattern)o).Current.IsSelected; }
    static bool Began(Func<bool> started, int ms) { for (int i = 0; i < ms; i += 100) { if (started()) return true; Thread.Sleep(100); } return started(); }

    static AutomationElement Find(AutomationElement root, int kind, Source s)
    {
        AutomationElement best = null;
        int score = 0;
        var nr = new Regex(@"^(Bildschirm|Screen|Display|Monitor)\s*" + s.Nr + @"\b", RegexOptions.IgnoreCase);
        string want = Plain(s.Title);
        foreach (AutomationElement e in root.FindAll(TreeScope.Descendants, Condition.TrueCondition))
        {
            string n = Plain(e.Current.Name);
            if (n == "" || e.Current.ControlType == ControlType.TabItem || Share.IsMatch(n)) continue;
            // Titel ändern sich manchmal vorne („(2) …“), deshalb zählt auch ein langes gemeinsames Stück.
            int v = kind == 1 ? (nr.IsMatch(n) ? 4 : 0) : n == want ? 4 : want.Length > 5 && (n.Contains(want) || (n.Length > 9 && want.Contains(n))) ? 2 : 0;
            object o;
            if (v > 0 && e.TryGetCurrentPattern(InvokePattern.Pattern, out o)) v++;
            if (v > score) { score = v; best = e; }
        }
        return best;
    }

    static string Plain(string s) { return Regex.Replace(Regex.Replace(s ?? "", @"^\(\d+\)\s*", ""), @"\s+", " ").Trim(); }

    static bool PressShare(AutomationElement root, System.Windows.Rect near)
    {
        AutomationElement best = null;
        double least = double.MaxValue;
        object o;
        foreach (AutomationElement e in root.FindAll(TreeScope.Descendants, Condition.TrueCondition))
        {
            if (!Share.IsMatch(e.Current.Name.Trim()) || !e.TryGetCurrentPattern(InvokePattern.Pattern, out o)) continue;
            var r = e.Current.BoundingRectangle;
            double d = Math.Abs(r.X + r.Width / 2 - near.X - 100) + Math.Abs(r.Y + r.Height / 2 - near.Y + 100);
            if (d < least) { least = d; best = e; }
        }
        if (best == null || !best.TryGetCurrentPattern(InvokePattern.Pattern, out o)) return false;
        ((InvokePattern)o).Invoke();
        return true;
    }

    static PT Middle(AutomationElement e) { var r = e.Current.BoundingRectangle; return new PT { x = (int)(r.X + r.Width / 2), y = (int)(r.Y + r.Height / 2) }; }

    // Klickt nur, wenn an der Stelle wirklich Discord liegt.
    static bool Click(PT p)
    {
        uint pid; PT was;
        GetWindowThreadProcessId(WindowFromPoint(p), out pid);
        bool ok = false;
        foreach (var w in DiscordWindows()) if (w.Current.ProcessId == pid) ok = true;
        if (!ok) { Log.Write("Auswahl: Discord ist verdeckt"); return false; }
        GetCursorPos(out was);
        SetCursorPos(p.x, p.y); mouse_event(1, 1, 0, 0, UIntPtr.Zero);
        Thread.Sleep(250);
        mouse_event(2, 0, 0, 0, UIntPtr.Zero); mouse_event(4, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(60);
        SetCursorPos(was.x, was.y);
        return true;
    }

    // Für die Fehlersuche: Aufbau der Auswahl ohne Fenstertitel.
    static void Note(AutomationElement root, string what)
    {
        var sb = new StringBuilder("Auswahl: " + what);
        int n = 0;
        if (root != null) foreach (AutomationElement e in root.FindAll(TreeScope.Descendants, Condition.TrueCondition))
        {
            if (n++ > 60) break;
            string t = e.Current.Name; object o;
            bool known = Share.IsMatch(t) || Regex.IsMatch(t, @"^(Bildschirm|Screen) \d+$") || e.Current.ControlType == ControlType.TabItem;
            sb.Append(" | " + e.Current.ControlType.ProgrammaticName.Replace("ControlType.", "") + ":" + (known ? t : t.Length + "Z") + (e.TryGetCurrentPattern(InvokePattern.Pattern, out o) ? "!" : ""));
        }
        Log.Write(sb.ToString());
    }
}
