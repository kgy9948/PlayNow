// Windows 다루기: 볼륨 (Core Audio) · 밝기 (WMI) · 전원 · 열린 창 · 창 앞으로 · 게임 닫기
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using NowKit;

namespace PlayNow
{
    public static class SystemCtl
    {
        // ── 볼륨 ──
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator { int NotImpl1(); [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice dev); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr p); int UnregisterControlChangeNotify(IntPtr p); int GetChannelCount(out int n);
            int SetMasterVolumeLevel(float db, Guid ctx); int SetMasterVolumeLevelScalar(float v, Guid ctx);
            int GetMasterVolumeLevel(out float db); int GetMasterVolumeLevelScalar(out float v);
            int SetChannelVolumeLevel(uint ch, float db, Guid ctx); int SetChannelVolumeLevelScalar(uint ch, float v, Guid ctx);
            int GetChannelVolumeLevel(uint ch, out float db); int GetChannelVolumeLevelScalar(uint ch, out float v);
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, Guid ctx); int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
        }
        static IAudioEndpointVolume Ep()
        {
            try
            {
                var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                if (en.GetDefaultAudioEndpoint(0, 1, out var dev) != 0 || dev == null) return null;
                var iid = typeof(IAudioEndpointVolume).GUID;
                dev.Activate(ref iid, 23, IntPtr.Zero, out var o);
                return o as IAudioEndpointVolume;
            }
            catch { return null; }
        }
        /// <summary>0..100, 소리 장치가 없으면 -1</summary>
        public static int Volume
        {
            get { var e = Ep(); if (e == null) return -1; e.GetMasterVolumeLevelScalar(out var v); return (int)Math.Round(v * 100); }
            set { var e = Ep(); if (e == null) return; e.SetMasterVolumeLevelScalar(Math.Max(0, Math.Min(100, value)) / 100f, Guid.Empty); if (value > 0) e.SetMute(false, Guid.Empty); }
        }
        public static bool Muted
        {
            get { var e = Ep(); if (e == null) return false; e.GetMute(out var m); return m; }
            set { Ep()?.SetMute(value, Guid.Empty); }
        }

        // ── 밝기 (노트북 · 일체형 내장 화면만) ──
        /// <summary>0..100, 바꿀 수 없는 화면이면 -1</summary>
        public static int Brightness
        {
            get
            {
                try { using (var s = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness")) foreach (ManagementObject o in s.Get()) return Convert.ToInt32(o["CurrentBrightness"]); }
                catch { }
                return -1;
            }
            set
            {
                try { using (var s = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightnessMethods")) foreach (ManagementObject o in s.Get()) o.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)Math.Max(0, Math.Min(100, value)) }); }
                catch (Exception ex) { Kit.Log("밝기 실패: " + ex.Message); }
            }
        }

        // ── 전원 ──
        [DllImport("powrprof.dll")] static extern bool SetSuspendState(bool hibernate, bool force, bool wakeupEventsDisabled);
        [DllImport("user32.dll")] static extern bool LockWorkStation();
        public static void Power(string what)
        {
            Kit.Log("전원: " + what);
            switch (what)
            {
                case "sleep": SetSuspendState(false, false, false); break;
                case "restart": Kit.Run("shutdown.exe", "/r /t 0", 5000); break;
                case "shutdown": Kit.Run("shutdown.exe", "/s /t 0", 5000); break;
                case "signout": Kit.Run("shutdown.exe", "/l", 5000); break;
                case "lock": LockWorkStation(); break;
            }
        }

        // ── 창 ──
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);
        /// <summary>단축키 누르기 (예: Win+F11). 0x1 = KEYEVENTF_EXTENDEDKEY, 0x2 = KEYUP</summary>
        public static void KeyCombo(byte mod, byte key)
        {
            keybd_event(mod, 0, 0x1, IntPtr.Zero); keybd_event(key, 0, 0, IntPtr.Zero);
            System.Threading.Thread.Sleep(40);
            keybd_event(key, 0, 0x2, IntPtr.Zero); keybd_event(mod, 0, 0x1 | 0x2, IntPtr.Zero);
        }
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);

        public sealed class Win { public IntPtr H; public string Title, Exe; public int Pid; }

        /// <summary>작업 표시줄에 보이는 창들 (PlayNow 제외, 맨 앞부터)</summary>
        public static List<Win> Windows()
        {
            var list = new List<Win>(); int me = Process.GetCurrentProcess().Id;
            EnumWindows((h, l) =>
            {
                if (!IsWindowVisible(h) || GetWindow(h, 4) != IntPtr.Zero) return true;   // GW_OWNER
                int ex = GetWindowLong(h, -20);
                if ((ex & 0x80) != 0 && (ex & 0x40000) == 0) return true;                    // 도구 창
                if (DwmGetWindowAttribute(h, 14, out int cloaked, 4) == 0 && cloaked != 0) return true;   // 숨은 UWP 창
                int n = GetWindowTextLength(h); if (n == 0) return true;
                var sb = new StringBuilder(n + 1); GetWindowText(h, sb, sb.Capacity);
                GetWindowThreadProcessId(h, out int pid); if (pid == me) return true;
                string exe = ""; try { using (var p = Process.GetProcessById(pid)) exe = p.ProcessName; } catch { }
                if (exe == "TextInputHost" || exe == "ShellExperienceHost" || exe == "SearchHost" || exe == "StartMenuExperienceHost") return true;
                list.Add(new Win { H = h, Title = sb.ToString(), Exe = exe, Pid = pid });
                return true;
            }, IntPtr.Zero);
            return list;
        }

        /// <summary>창을 앞으로. 패드 입력은 '사용자 입력'으로 치지 않아 Windows 가 막으므로 Alt 를 살짝 눌러 허락을 얻는다</summary>
        public static void Front(IntPtr h)
        {
            if (h == IntPtr.Zero) return;
            if (IsIconic(h)) ShowWindow(h, 9);
            keybd_event(0x12, 0, 0, IntPtr.Zero); keybd_event(0x12, 0, 2, IntPtr.Zero);
            SetForegroundWindow(h);
        }

        public static void Close(IntPtr h) { if (h != IntPtr.Zero) PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); }   // WM_CLOSE

        public static bool Kill(int pid)
        {
            try { using (var p = Process.GetProcessById(pid)) { p.Kill(); return true; } } catch { return false; }
        }

        public static int PidOf(IntPtr h) { GetWindowThreadProcessId(h, out int pid); return pid; }

        // ── 전체 화면 · 작업 표시줄 ──
        public static System.Drawing.Rectangle Screen => System.Windows.Forms.Screen.PrimaryScreen.Bounds;

        public static string Battery()
        {
            var p = System.Windows.Forms.SystemInformation.PowerStatus;
            if (p.BatteryChargeStatus.HasFlag(System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) || p.BatteryLifePercent > 1.01f) return null;
            return (int)Math.Round(p.BatteryLifePercent * 100) + "%" + (p.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online ? "⚡" : "");
        }
    }
}
