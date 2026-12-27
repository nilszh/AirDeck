using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

// Windows-Schnittstellen: Fenster, Tasten, Lautstärke, Auslastung.
static class Native
{
    [DllImport("user32")] public static extern bool AllowSetForegroundWindow(int pid);
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr h, bool alt);
    [DllImport("user32.dll")] public static extern bool LockWorkStation();
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    [StructLayout(LayoutKind.Sequential)]
    struct MemStatus { public uint len; public uint load; public ulong a, b, c, d, e, f, g; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemStatus m);

    public static HashSet<int> PidsWithWindow()
    {
        var set = new HashSet<int>();
        EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            uint pid;
            if (IsWindowVisible(h)) { GetWindowThreadProcessId(h, out pid); set.Add((int)pid); }
            return true;
        }, IntPtr.Zero);
        return set;
    }

    public static int ForegroundPid()
    {
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        return (int)pid;
    }

    public static void Focus(IntPtr h)
    {
        if (IsIconic(h)) ShowWindow(h, 9);
        SwitchToThisWindow(h, true);
    }

    public static string PathOf(int pid)
    {
        IntPtr h = OpenProcess(0x1000, false, pid);
        if (h == IntPtr.Zero) return "";
        try
        {
            var sb = new StringBuilder(1024);
            int n = sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : "";
        }
        finally { CloseHandle(h); }
    }

    public static void Tap(byte vk)
    {
        keybd_event(vk, 0, 1, UIntPtr.Zero);
        keybd_event(vk, 0, 3, UIntPtr.Zero);
    }

    static long lastIdle, lastTotal;
    public static int Cpu()
    {
        long i, k, u;
        if (!GetSystemTimes(out i, out k, out u)) return 0;
        long total = k + u, dt = total - lastTotal, di = i - lastIdle;
        lastTotal = total; lastIdle = i;
        return dt <= 0 ? 0 : (int)Math.Max(0, Math.Min(100, 100 - 100 * di / dt));
    }

    public static int Ram()
    {
        var m = new MemStatus();
        m.len = (uint)Marshal.SizeOf(typeof(MemStatus));
        return GlobalMemoryStatusEx(ref m) ? (int)m.load : 0;
    }
}

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumerator { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection devices);
    [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore p);
    [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
}

[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume
{
    [PreserveSig] int RegisterControlChangeNotify(IntPtr n);
    [PreserveSig] int UnregisterControlChangeNotify(IntPtr n);
    [PreserveSig] int GetChannelCount(out uint c);
    [PreserveSig] int SetMasterVolumeLevel(float l, ref Guid ctx);
    [PreserveSig] int SetMasterVolumeLevelScalar(float l, ref Guid ctx);
    [PreserveSig] int GetMasterVolumeLevel(out float l);
    [PreserveSig] int GetMasterVolumeLevelScalar(out float l);
    [PreserveSig] int SetChannelVolumeLevel(uint c, float l, ref Guid ctx);
    [PreserveSig] int SetChannelVolumeLevelScalar(uint c, float l, ref Guid ctx);
    [PreserveSig] int GetChannelVolumeLevel(uint c, out float l);
    [PreserveSig] int GetChannelVolumeLevelScalar(uint c, out float l);
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid ctx);
    [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
}

static class Audio
{
    // flow: 0 = Lautsprecher, 1 = Mikrofon. Liefert null, wenn kein Gerät da ist.
    static IAudioEndpointVolume Open(int flow)
    {
        var e = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDevice dev;
        if (e.GetDefaultAudioEndpoint(flow, flow == 1 ? 2 : 1, out dev) != 0 || dev == null) return null;
        Guid iid = typeof(IAudioEndpointVolume).GUID;
        object o;
        return dev.Activate(ref iid, 23, IntPtr.Zero, out o) == 0 ? (IAudioEndpointVolume)o : null;
    }

    public static int Volume()
    {
        var v = Open(0); float l;
        return v != null && v.GetMasterVolumeLevelScalar(out l) == 0 ? (int)Math.Round(l * 100) : -1;
    }

    static readonly object step = new object();
    public static int ChangeVolume(int delta)
    {
        lock (step) // schnelles Tippen darf keinen Schritt verlieren
        {
        var v = Open(0); float l; Guid g = Guid.Empty;
        if (v == null || v.GetMasterVolumeLevelScalar(out l) != 0) return -1;
        int n = Math.Max(0, Math.Min(100, (int)Math.Round(l * 100) + delta));
        v.SetMasterVolumeLevelScalar(n / 100f, ref g);
        return n;
        }
    }

    // 1 = stumm, 0 = an, -1 = kein Gerät
    public static int Muted(int flow)
    {
        var v = Open(flow); bool m;
        return v != null && v.GetMute(out m) == 0 ? (m ? 1 : 0) : -1;
    }

    public static int ToggleMute(int flow)
    {
        var v = Open(flow); bool m; Guid g = Guid.Empty;
        if (v == null || v.GetMute(out m) != 0) return -1;
        return v.SetMute(!m, ref g) < 0 ? -1 : (m ? 0 : 1);
    }
}
