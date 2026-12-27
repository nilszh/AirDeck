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
}

static class Sound
{
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant v);

    static readonly object gate = new object();

    public static bool Valid(string id) { return id == "all" || Regex.IsMatch(id, @"\Adev:[\w{}.\-]{1,120}\z") || Regex.IsMatch(id, "\\Aapp:[^\\\\/:*?\"<>|\\x00-\\x1f]{1,80}\\z"); }

    // Alle Ausgabegeräte, die gerade angeschlossen und eingeschaltet sind.
    static List<IMMDevice> Devices()
    {
        var l = new List<IMMDevice>();
        IMMDeviceCollection all; uint n; IMMDevice d;
        if (((IMMDeviceEnumerator)new MMDeviceEnumerator()).EnumAudioEndpoints(0, 1, out all) != 0 || all.GetCount(out n) != 0) return l;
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
