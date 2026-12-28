using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

// Eigenes Programmfenster. Zeigt die Einstellungsseite mit WebView2, das zu Windows 11 gehört.
[ComImport, Guid("b96d755e-0319-4e92-a296-23436f46a1fc"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IWebEnv { void CreateController(IntPtr parent, IControllerDone done); }

[StructLayout(LayoutKind.Sequential)]
public struct Box { public int Left, Top, Right, Bottom; }

[ComImport, Guid("4d00c0d1-9434-4eb6-8078-8697a560334f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IController
{
    int GetVisible(); void SetVisible(int v); Box GetBounds(); void SetBounds(Box b);
    double GetZoom(); void SetZoom(double z); void a1(); void a2(); void a3(); void MoveFocus(int reason);
    void b1(); void b2(); void b3(); void b4(); void b5(); void b6(); void b7(); void b8();
    IntPtr GetParent(); void SetParent(IntPtr p); void ParentMoved(); void Close(); IWeb GetWeb();
}

[ComImport, Guid("76eceacb-0462-4d94-ac83-423a6793775e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IWeb { IWebSettings GetSettings(); [return: MarshalAs(UnmanagedType.LPWStr)] string GetSource(); void Navigate([MarshalAs(UnmanagedType.LPWStr)] string url); }

[ComImport, Guid("e562e4f0-d7fa-43ac-8d71-c05150499f00"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IWebSettings
{
    int g1(); void s1(int v); int g2(); void s2(int v); int g3(); void s3(int v);
    int GetStatusBar(); void SetStatusBar(int v); int GetDevTools(); void SetDevTools(int v); int GetMenus(); void SetMenus(int v);
}

[ComImport, Guid("4e8a3389-c9d8-4bd2-b6b5-124fee6cc14d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IEnvDone { [PreserveSig] int Invoke(int hr, IWebEnv env); }

[ComImport, Guid("6c4819f3-c9b7-4260-8127-c9f5bde7f68c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IControllerDone { [PreserveSig] int Invoke(int hr, IController c); }

[ComVisible(true)]
public class EnvDone : IEnvDone { public Action<int, IWebEnv> Do; public int Invoke(int hr, IWebEnv env) { Do(hr, env); return 0; } }
[ComVisible(true)]
public class ControllerDone : IControllerDone { public Action<int, IController> Do; public int Invoke(int hr, IController c) { Do(hr, c); return 0; } }

class DeckWindow : Form
{
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibrary(string f);
    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr m, string n);
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int CreateEnv([MarshalAs(UnmanagedType.I1)] bool check, int type, [MarshalAs(UnmanagedType.LPWStr)] string folder, IntPtr options, IEnvDone done);

    readonly string url;
    readonly Action failed;
    IController view;
    readonly float dpi;
    object keep1, keep2; // Rückrufe leben, bis das Fenster zu ist

    public DeckWindow(string url, Action failed)
    {
        this.url = url; this.failed = failed;
        Text = Paths.Name;
        Icon = Program.Symbol(SystemInformation.IconSize);
        BackColor = Color.FromArgb(15, 17, 19);
        using (var g = CreateGraphics()) dpi = g.DpiX / 96f;
        StartPosition = FormStartPosition.Manual;
        Bounds = Start(Config.Place);
        Zoom();
        big = Config.Big;
        if (big) WindowState = FormWindowState.Maximized;
        ready = true;
    }

    bool big, ready; // big: zuletzt maximiert, gilt auch, während das Fenster minimiert ist

    // Öffnet dort, wo das Fenster zuletzt war. Ist die Titelleiste dort nicht mehr zu erreichen, etwa weil ein Bildschirm fehlt, kommt es in die Mitte.
    Rectangle Start(Rectangle last)
    {
        if (last.Width > 0 && last.Height > 0)
            foreach (var s in Screen.AllScreens)
            {
                var top = Rectangle.Intersect(s.WorkingArea, new Rectangle(last.X, last.Y, last.Width, (int)(30 * dpi)));
                if (top.Width >= 120 * dpi && top.Height >= 15 * dpi) return last;
            }
        else last.Size = new Size((int)(1280 * dpi), (int)(940 * dpi));
        var area = Screen.PrimaryScreen.WorkingArea;
        int w = Math.Min(last.Width, area.Width), h = Math.Min(last.Height, area.Height);
        return new Rectangle(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);
    }

    void Remember()
    {
        if (!ready) return;
        try { Config.SetPlace(WindowState == FormWindowState.Normal ? Bounds : RestoreBounds, big); } catch (Exception e) { Log.Write("Fenster merken: " + e.Message); }
    }

    // Holt das Fenster aus der Taskleiste zurück, so groß wie vorher.
    public void Raise() { if (WindowState == FormWindowState.Minimized) WindowState = big ? FormWindowState.Maximized : FormWindowState.Normal; }

    // Übernimmt die Größe aus den Einstellungen. Größer dargestellt braucht das Fenster auch mehr Platz.
    public void Zoom()
    {
        float z = Config.Scale / 100f, s = dpi * Math.Max(1, z);
        var area = Screen.FromControl(this).WorkingArea;
        MinimumSize = new Size(Math.Min((int)(480 * s), area.Width), Math.Min((int)(500 * s), area.Height));
        if (view != null) view.SetZoom(z);
    }

    // Macht das Fenster gerade so breit, dass die Leiste links ausgeklappt hineinpasst: ab 1081 Pixeln, siehe „narrow“ in pc.html.
    public void Widen()
    {
        if (WindowState != FormWindowState.Normal) return;
        int need = (int)Math.Ceiling(1082 * dpi * Config.Scale / 100f) + Width - ClientSize.Width;
        var area = Screen.FromControl(this).WorkingArea;
        int w = Math.Min(need, area.Width);
        if (w > Width) SetBounds(Math.Max(area.Left, Math.Min(Left, area.Right - w)), Top, w, Height);
    }

    static string Runtime()
    {
        const string id = @"Microsoft\EdgeUpdate\ClientState\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
        foreach (var k in new[] { @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\" + id, @"HKEY_LOCAL_MACHINE\SOFTWARE\" + id, @"HKEY_CURRENT_USER\Software\" + id })
        {
            var d = Registry.GetValue(k, "EBWebView", null) as string;
            if (d == null) continue;
            string f = Path.Combine(d, @"EBWebView\x64\EmbeddedBrowserWebView.dll");
            if (File.Exists(f)) return f;
        }
        return null;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int on = 1; DwmSetWindowAttribute(Handle, 20, ref on, 4); // dunkle Titelleiste
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            string f = Runtime();
            if (f == null) throw new Exception("WebView2 fehlt");
            IntPtr m = LoadLibrary(f), p = m == IntPtr.Zero ? m : GetProcAddress(m, "CreateWebViewEnvironmentWithOptionsInternal");
            if (p == IntPtr.Zero) throw new Exception("WebView2 lässt sich nicht laden");
            Environment.SetEnvironmentVariable("WEBVIEW2_DEFAULT_BACKGROUND_COLOR", "FF0F1113");
            Directory.CreateDirectory(Paths.Cache);
            var make = (CreateEnv)Marshal.GetDelegateForFunctionPointer(p, typeof(CreateEnv));
            var done = new EnvDone { Do = GotEnv };
            keep1 = done;
            Marshal.ThrowExceptionForHR(make(true, 0, Paths.Cache, IntPtr.Zero, done));
        }
        catch (Exception x) { Fail(x.Message); }
    }

    void GotEnv(int hr, IWebEnv env)
    {
        if (IsDisposed) return;
        try
        {
            Marshal.ThrowExceptionForHR(hr);
            var done = new ControllerDone { Do = GotView };
            keep2 = done;
            env.CreateController(Handle, done);
        }
        catch (Exception x) { Fail(x.Message); }
    }

    void GotView(int hr, IController c)
    {
        try
        {
            if (IsDisposed) { if (c != null) c.Close(); return; }
            Marshal.ThrowExceptionForHR(hr);
            view = c;
            Fit(); Zoom();
            var web = c.GetWeb();
            var set = web.GetSettings();
            set.SetStatusBar(0); set.SetDevTools(0); set.SetMenus(0);
            web.Navigate(url);
            c.MoveFocus(0);
        }
        catch (Exception x) { Fail(x.Message); }
    }

    // Klappt das eigene Fenster nicht, gibt es die Seite weiter im Browser.
    void Fail(string why) { Log.Write("Fenster: " + why); BeginInvoke((Action)delegate { Close(); failed(); }); }

    void Fit() { if (view != null && WindowState != FormWindowState.Minimized) view.SetBounds(new Box { Right = ClientSize.Width, Bottom = ClientSize.Height }); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); if (ready && WindowState != FormWindowState.Minimized) big = WindowState == FormWindowState.Maximized; Fit(); }
    protected override void OnResizeEnd(EventArgs e) { base.OnResizeEnd(e); Remember(); }
    protected override void OnMove(EventArgs e) { base.OnMove(e); if (view != null) view.ParentMoved(); }
    protected override void OnActivated(EventArgs e) { base.OnActivated(e); if (view != null) try { view.MoveFocus(0); } catch { } }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        Remember();
        // Seite wirklich schließen: Koppeln geht nur, solange sie offen ist.
        if (view != null) { try { view.Close(); } catch { } view = null; }
        base.OnFormClosing(e);
    }
}
