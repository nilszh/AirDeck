using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using D = System.Collections.Generic.Dictionary<string, object>;

// Lautstärke einzelner Ausgabegeräte und Programme. Ein Ziel ist "all", "dev:" und die Geräte-ID oder "app:" und der Name der EXE.
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection
{
    [PreserveSig] int GetCount(out uint n);
    [PreserveSig] int Item(uint i, out IMMDevice device);
}

[StructLayout(LayoutKind.Sequential, Pack = 4)]
struct PropKey { public Guid Id; public int Pid; }

[StructLayout(LayoutKind.Sequential)]
struct PropVariant { public ushort Type, a, b, c; public IntPtr Value, More; }

[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore
{
    [PreserveSig] int GetCount(out uint n);
    [PreserveSig] int GetAt(uint i, out PropKey key);
    [PreserveSig] int GetValue(ref PropKey key, out PropVariant v);
}

[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionManager2
{
    [PreserveSig] int GetAudioSessionControl(IntPtr id, int flags, out IntPtr control);
    [PreserveSig] int GetSimpleAudioVolume(IntPtr id, int flags, out IntPtr volume);
    [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e);
}

[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionEnumerator
{
    [PreserveSig] int GetCount(out int n);
    [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object session);
}

[ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionControl2
{
    [PreserveSig] int GetState(out int state);
    [PreserveSig] int GetDisplayName(out IntPtr s);
    [PreserveSig] int SetDisplayName(IntPtr s, IntPtr ctx);
    [PreserveSig] int GetIconPath(out IntPtr s);
    [PreserveSig] int SetIconPath(IntPtr s, IntPtr ctx);
    [PreserveSig] int GetGroupingParam(out Guid g);
    [PreserveSig] int SetGroupingParam(IntPtr g, IntPtr ctx);
    [PreserveSig] int RegisterAudioSessionNotification(IntPtr n);
    [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
    [PreserveSig] int GetSessionIdentifier(out IntPtr s);
    [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr s);
    [PreserveSig] int GetProcessId(out uint pid);
}

[ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISimpleAudioVolume
{
    [PreserveSig] int SetMasterVolume(float l, ref Guid ctx);
    [PreserveSig] int GetMasterVolume(out float l);
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid ctx);
    [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
}

// Setzt das Standardgerät. Dafür gibt es in Windows keinen offiziellen Weg, diese Schnittstelle nutzt die Systemsteuerung selbst.
// Die ersten zehn Einträge werden nicht gebraucht, müssen aber für die richtige Reihenfolge dastehen.
[ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPolicyConfig
{
    void A(); void B(); void C(); void D(); void E(); void F(); void G(); void H(); void I(); void J();
    [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
}
[ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class PolicyConfig { }

static class Sound
{
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant v);

    static readonly object gate = new object();

    public static bool Valid(string id) { return id == "all" || Regex.IsMatch(id, @"\Adev:[\w{}.\-]{1,120}\z") || Regex.IsMatch(id, "\\Aapp:[^\\\\/:*?\"<>|\\x00-\\x1f]{1,80}\\z"); }

    // Alle Geräte, die gerade angeschlossen und eingeschaltet sind. flow: 0 = Ausgabe, 1 = Mikrofone
    static List<IMMDevice> Devices(int flow = 0)
    {
        var l = new List<IMMDevice>();
        IMMDeviceCollection all; uint n; IMMDevice d;
        if (((IMMDeviceEnumerator)new MMDeviceEnumerator()).EnumAudioEndpoints(flow, 1, out all) != 0 || all.GetCount(out n) != 0) return l;
        for (uint i = 0; i < n; i++) if (all.Item(i, out d) == 0) l.Add(d);
        return l;
    }

    static string IdOf(IMMDevice d) { string s; return d.GetId(out s) == 0 ? "dev:" + s : ""; }

    static string NameOf(IMMDevice d)
    {
        IPropertyStore p; PropVariant v;
        var key = new PropKey { Id = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Pid = 14 };
        if (d.OpenPropertyStore(0, out p) != 0 || p.GetValue(ref key, out v) != 0) return "";
        try { return v.Type == 31 ? Marshal.PtrToStringUni(v.Value) : ""; } finally { PropVariantClear(ref v); }
    }

    // ---- Standardgeräte von Windows ----
    // Eine Taste mit festem Gerät heißt "snd", dann o = Lautsprecher oder i = Mikrofon, dann d = Standardgerät,
    // c = Standard-Kommunikationsgerät oder b = beides, dann ":" und die Geräte-ID.
    static readonly Regex Fixed = new Regex(@"\Asnd([oi])([dcb]):([\w{}.\-]{1,120})\z");
    public static bool IsSwitch(string id) { return Fixed.IsMatch(id); }

    // Rolle 1 = Standardgerät, 2 = Kommunikation
    static string DefaultId(int flow, int role)
    {
        IMMDevice d; string s;
        return ((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(flow, role, out d) == 0 && d != null && d.GetId(out s) == 0 ? s : "";
    }

    public static D Defaults(int flow)
    {
        string std = DefaultId(flow, 1), com = DefaultId(flow, 2);
        var l = new List<object>();
        foreach (var d in Devices(flow)) { string id; if (d.GetId(out id) == 0) l.Add(J.New("id", id, "name", NameOf(d), "std", id == std, "com", id == com)); }
        return J.New("devices", l);
    }

    public static string SetDefault(string what)
    {
        var m = Fixed.Match(what);
        if (!m.Success) throw new Bad(Lang.T("Unbekannter Befehl."));
        int flow = m.Groups[1].Value == "o" ? 0 : 1;
        string role = m.Groups[2].Value, id = m.Groups[3].Value;
        // Nur ein Gerät, das Windows gerade selbst anbietet
        var dev = Devices(flow).Find(delegate(IMMDevice d) { string s; return d.GetId(out s) == 0 && s == id; });
        if (dev == null) throw new Bad(Lang.T("Dieses Gerät ist gerade nicht angeschlossen."));
        lock (gate)
        {
            var p = (IPolicyConfig)new PolicyConfig();
            foreach (int r in role == "d" ? new[] { 0, 1 } : role == "c" ? new[] { 2 } : new[] { 0, 1, 2 })
                if (p.SetDefaultEndpoint(id, r) != 0) throw new Bad(Lang.T("Windows hat das Gerät nicht umgestellt."));
        }
        return (role == "c" ? Lang.T("Kommunikation: ") : flow == 0 ? Lang.T("Lautsprecher: ") : Lang.T("Mikrofon: ")) + NameOf(dev);
    }

    // Kennungen der Tasten, deren festes Gerät gerade eingestellt ist
    public static List<string> Active(Dictionary<string, string> keys)
    {
        var r = new List<string>();
        if (keys.Count == 0) return r;
        string[] now = { DefaultId(0, 1), DefaultId(0, 2), DefaultId(1, 1), DefaultId(1, 2) };
        foreach (var k in keys)
        {
            var m = Fixed.Match(k.Value);
            if (!m.Success) continue;
            int at = m.Groups[1].Value == "o" ? 0 : 2; string role = m.Groups[2].Value, id = m.Groups[3].Value;
            if ((role == "c" || now[at] == id) && (role == "d" || now[at + 1] == id)) r.Add(k.Key);
        }
        return r;
    }

    static T Get<T>(IMMDevice d) where T : class
    {
        Guid iid = typeof(T).GUID; object o;
        return d.Activate(ref iid, 23, IntPtr.Zero, out o) == 0 ? o as T : null;
    }

    // Ruft f für jeden Tonkanal eines Programms auf. Ein Programm kann mehrere haben, auch auf verschiedenen Geräten.
    static void Sessions(List<IMMDevice> devices, Action<string, ISimpleAudioVolume> f)
    {
        foreach (var d in devices)
        {
            var m = Get<IAudioSessionManager2>(d);
            IAudioSessionEnumerator e; int n;
            if (m == null || m.GetSessionEnumerator(out e) != 0 || e.GetCount(out n) != 0) continue;
            for (int i = 0; i < n; i++)
            {
                object o; int state; uint pid;
                if (e.GetSession(i, out o) != 0) continue;
                var c = o as IAudioSessionControl2; var v = o as ISimpleAudioVolume;
                if (c == null || v == null || c.GetState(out state) != 0 || state == 2 || c.GetProcessId(out pid) < 0 || pid == 0) continue;
                string path = Native.PathOf((int)pid);
                if (path != "") f(path, v);
            }
        }
    }

    static string AppId(string path) { return "app:" + Path.GetFileNameWithoutExtension(path).ToLowerInvariant(); }

    static string AppName(string path)
    {
        string s = "";
        try { s = (FileVersionInfo.GetVersionInfo(path).FileDescription ?? "").Trim(); } catch { }
        return s == "" ? Path.GetFileNameWithoutExtension(path) : s;
    }

    // Was zur Auswahl steht: Geräte und Programme, die gerade Ton haben.
    public static D Choices()
    {
        var devs = new List<object>(); var apps = new SortedDictionary<string, string>();
        var all = Devices();
        foreach (var d in all) { string id = IdOf(d); if (Valid(id)) devs.Add(J.New("id", id, "name", NameOf(d))); }
        Sessions(all, delegate(string path, ISimpleAudioVolume v) { string id = AppId(path); if (Valid(id) && !apps.ContainsKey(id)) apps[id] = AppName(path); });
        var l = new List<object>();
        foreach (var a in apps) l.Add(J.New("id", a.Key, "name", a.Value));
        return J.New("devices", devs, "apps", l);
    }

    // ---- Ton oder Mikrofone einzelner Geräte aus- und einschalten ----
    // Eine Taste ist hier ihre Richtung ("0" = Ausgabe, "1" = Mikrofone), danach ihre Ziele: "all", "dev:" und die Geräte-ID
    // oder, nur bei der Ausgabe, "app:" und der Name der EXE.
    // Windows kennzeichnet die Richtung auch in der ID, so passt kein Mikrofon zu einer Sound-Taste.
    public static bool CanMute(string id, int flow) { return id == "all" || Valid(id) && (id.StartsWith("dev:{0.0." + flow + ".") || flow == 0 && id.StartsWith("app:")); }

    // Ein Gerät oder ein Tonkanal eines Programms
    class Voice
    {
        public IAudioEndpointVolume Device; public ISimpleAudioVolume App;
        public int On { get { bool m; return (Device != null ? Device.GetMute(out m) : App.GetMute(out m)) == 0 ? m ? 0 : 1 : -1; } }
        public void Mute(bool m) { Guid g = Guid.Empty; if (Device != null) Device.SetMute(m, ref g); else App.SetMute(m, ref g); }
    }

    // apps: alle Tonkanäle, nach Programm sortiert. Wird nur geholt, wenn eine Taste ein Programm nennt.
    static Dictionary<string, List<Voice>> Apps(List<IMMDevice> devices)
    {
        var r = new Dictionary<string, List<Voice>>();
        Sessions(devices, delegate(string path, ISimpleAudioVolume v) { string id = AppId(path); if (!r.ContainsKey(id)) r[id] = new List<Voice>(); r[id].Add(new Voice { App = v }); });
        return r;
    }

    static bool NeedsApps(string[] key) { return Array.Exists(key, delegate(string t) { return t.StartsWith("app:"); }); }

    static List<Voice> Targets(string[] key, List<IMMDevice> devices, Dictionary<string, List<Voice>> apps)
    {
        var l = new List<Voice>(); List<Voice> some;
        if (apps != null) foreach (var t in key) if (apps.TryGetValue(t, out some)) l.AddRange(some);
        foreach (var d in devices)
        {
            if (Array.IndexOf(key, "all", 1) < 0 && Array.IndexOf(key, IdOf(d), 1) < 0) continue;
            var v = Get<IAudioEndpointVolume>(d);
            if (v != null) l.Add(new Voice { Device = v });
        }
        return l;
    }

    // 1 = mindestens eins ist an, 0 = alle stumm, -1 = keins davon ist da
    static int IsOn(List<Voice> l)
    {
        int r = -1;
        foreach (var v in l) r = Math.Max(r, v.On);
        return r;
    }

    public static Dictionary<string, int> On(Dictionary<string, string[]> keys)
    {
        var r = new Dictionary<string, int>(); var all = new List<IMMDevice>[2];
        Dictionary<string, List<Voice>> apps = null;
        foreach (var k in keys)
        {
            int f = k.Value[0] == "1" ? 1 : 0;
            if (all[f] == null) all[f] = Devices(f);
            if (apps == null && NeedsApps(k.Value)) apps = Apps(all[f]);
            r[k.Key] = IsOn(Targets(k.Value, all[f], apps));
        }
        return r;
    }

    // Ist noch eins an, werden alle stumm. Sonst gehen alle wieder an.
    public static int Toggle(string[] key)
    {
        lock (gate)
        {
            var all = Devices(key[0] == "1" ? 1 : 0);
            var l = Targets(key, all, NeedsApps(key) ? Apps(all) : null); int on = IsOn(l);
            if (on < 0) return -1;
            foreach (var v in l) v.Mute(on == 1);
            return IsOn(l);
        }
    }

    // Lautstärke je Widget in Prozent, bei mehreren Zielen die lauteste. -1, wenn gerade keins davon da ist.
    public static Dictionary<string, int> Levels(Dictionary<string, string[]> wanted) { return Walk(wanted, 0); }

    public static int Change(string[] targets, int delta)
    {
        var w = new Dictionary<string, string[]>(); w["x"] = targets;
        lock (gate) return Walk(w, delta)["x"]; // schnelles Tippen darf keinen Schritt verlieren
    }

    static Dictionary<string, int> Walk(Dictionary<string, string[]> wanted, int delta)
    {
        var r = new Dictionary<string, int>();
        bool apps = false;
        foreach (var w in wanted) { r[w.Key] = -1; foreach (var t in w.Value) apps |= t.StartsWith("app:"); }
        if (r.Count == 0) return r;
        var all = Devices();
        Guid g = Guid.Empty;
        foreach (var d in all)
        {
            string id = IdOf(d); var v = Get<IAudioEndpointVolume>(d); float l;
            if (v == null || v.GetMasterVolumeLevelScalar(out l) != 0) continue;
            int n = Next(l, delta), old = Next(l, 0);
            if (Note(r, wanted, id, "all", n) && n != old) v.SetMasterVolumeLevelScalar(n / 100f, ref g);
        }
        if (apps) Sessions(all, delegate(string path, ISimpleAudioVolume v)
        {
            float l; Guid c = Guid.Empty;
            if (v.GetMasterVolume(out l) != 0) return;
            int n = Next(l, delta), old = Next(l, 0);
            if (Note(r, wanted, AppId(path), "", n) && n != old) v.SetMasterVolume(n / 100f, ref c);
        });
        return r;
    }

    static int Next(float l, int delta) { return Math.Max(0, Math.Min(100, (int)Math.Round(l * 100) + delta)); }

    static bool Note(Dictionary<string, int> r, Dictionary<string, string[]> wanted, string id, string group, int level)
    {
        bool hit = false;
        foreach (var w in wanted)
            if (Array.IndexOf(w.Value, id) >= 0 || group != "" && Array.IndexOf(w.Value, group) >= 0) { hit = true; r[w.Key] = Math.Max(r[w.Key], level); }
        return hit;
    }
}
