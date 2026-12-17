using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    /// <summary>
    /// Windows 설정 (게임패드로): 전원 · 디스플레이 · 소리 · 네트워크 · 시스템.
    /// 바로 바꿀 수 있는 것은 여기서 (powercfg · 레지스트리 · 단축키), 나머지는 Windows 설정의 해당 화면 (ms-settings:) 을 엶.
    /// </summary>
    public static class WinSettings
    {
        static string Run(string exe, string args)
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.Default }))
                { var o = p.StandardOutput.ReadToEnd(); p.WaitForExit(15000); return o; }
            }
            catch { return ""; }
        }

        /// <summary>Windows 설정의 한 화면 (PlayNow 홈은 잠깐 숨김)</summary>
        public static void Open(string page) { Ui.HideHome(); Kit.Open("ms-settings:" + page); }

        // ── 전원 ──
        public sealed class Plan { public string Guid, Name; public bool Active; }
        static readonly Regex PlanRx = new Regex(@"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s+\(([^)]*)\)\s*(\*)?");
        static List<Plan> _plans; static DateTime _plansAt;
        public static List<Plan> Plans(bool fresh = false)
        {
            if (!fresh && _plans != null && (DateTime.Now - _plansAt).TotalSeconds < 5) return _plans;
            _plans = PlanRx.Matches(Run("powercfg.exe", "/list")).Cast<Match>().Select(m => new Plan { Guid = m.Groups[1].Value, Name = m.Groups[2].Value.Trim(), Active = m.Groups[3].Success }).ToList();
            _plansAt = DateTime.Now;
            return _plans;
        }
        public static string PlanName() => Plans().FirstOrDefault(p => p.Active)?.Name ?? "—";
        public static void NextPlan(int d)
        {
            var l = Plans(true); if (l.Count == 0) return;
            int i = Math.Max(0, l.FindIndex(p => p.Active));
            Run("powercfg.exe", "/setactive " + l[((i + d) % l.Count + l.Count) % l.Count].Guid);
            Plans(true);
        }

        /// <summary>시간 설정 (분, 0 = 안 함): (AC, 배터리)</summary>
        static (int ac, int dc) Minutes(string sub, string setting)
        {
            var hex = Regex.Matches(Run("powercfg.exe", "/q SCHEME_CURRENT " + sub + " " + setting), @":\s*0x([0-9a-fA-F]{8})\s*$", RegexOptions.Multiline).Cast<Match>().Select(m => Convert.ToInt32(m.Groups[1].Value, 16)).ToList();
            // 순서: 최소 · 최대 · 단위 같은 값 다음에 AC · DC 인덱스가 마지막 두 개
            if (hex.Count < 2) return (-1, -1);
            return (hex[hex.Count - 2] / 60, hex[hex.Count - 1] / 60);
        }
        static readonly int[] Steps = { 1, 2, 3, 5, 10, 15, 20, 30, 45, 60, 120, 0 };
        static int Step(int cur, int d)
        {
            int i = Array.IndexOf(Steps, cur); if (i < 0) i = Array.FindIndex(Steps, s => s != 0 && s >= cur); if (i < 0) i = Steps.Length - 1;
            return Steps[Math.Max(0, Math.Min(Steps.Length - 1, i + d))];
        }
        public static string MinText(int m) => m < 0 ? "—" : m == 0 ? I18n.T("안 함") : m >= 60 && m % 60 == 0 ? I18n.F("{0}시간", m / 60) : I18n.F("{0}분", m);
        public static bool OnBattery => System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Offline;
        public static int ScreenOff() { var t = Minutes("SUB_VIDEO", "VIDEOIDLE"); return OnBattery ? t.dc : t.ac; }
        public static int Sleep() { var t = Minutes("SUB_SLEEP", "STANDBYIDLE"); return OnBattery ? t.dc : t.ac; }
        public static void ScreenOff(int d) { int v = Step(ScreenOff(), d); Run("powercfg.exe", "/change monitor-timeout-" + (OnBattery ? "dc " : "ac ") + v); }
        public static void Sleep(int d) { int v = Step(Sleep(), d); Run("powercfg.exe", "/change standby-timeout-" + (OnBattery ? "dc " : "ac ") + v); }

        // ── 레지스트리 켜기/끄기 (사용자 설정) ──
        static int GetDw(string key, string name, int def) { try { using (var k = Registry.CurrentUser.OpenSubKey(key)) return k?.GetValue(name) is int v ? v : def; } catch { return def; } }
        static void SetDw(string key, string name, int v) { try { using (var k = Registry.CurrentUser.CreateSubKey(key)) k.SetValue(name, v, RegistryValueKind.DWord); } catch { } }

        const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        public static bool DarkMode
        {
            get => GetDw(Personalize, "AppsUseLightTheme", 1) == 0;
            set { SetDw(Personalize, "AppsUseLightTheme", value ? 0 : 1); SetDw(Personalize, "SystemUsesLightTheme", value ? 0 : 1); Broadcast("ImmersiveColorSet"); }
        }
        public static bool Transparency
        {
            get => GetDw(Personalize, "EnableTransparency", 1) == 1;
            set { SetDw(Personalize, "EnableTransparency", value ? 1 : 0); Broadcast("ImmersiveColorSet"); }
        }
        public static bool GameMode
        {
            get => GetDw(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1) == 1;
            set { SetDw(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", value ? 1 : 0); SetDw(@"Software\Microsoft\GameBar", "AllowAutoGameMode", value ? 1 : 0); }
        }
        const string Toasts = @"Software\Microsoft\Windows\CurrentVersion\PushNotifications";
        /// <summary>알림 배너 (토스트) 켜기 · 끄기</summary>
        public static bool Notifications
        {
            get => GetDw(Toasts, "ToastEnabled", 1) == 1;
            set { SetDw(Toasts, "ToastEnabled", value ? 1 : 0); Broadcast("Policy"); }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, string l, uint flags, uint timeout, out IntPtr res);
        static void Broadcast(string what) { try { SendMessageTimeout((IntPtr)0xffff, 0x001A, IntPtr.Zero, what, 0x0002, 1000, out _); } catch { } }

        /// <summary>HDR 켜기 · 끄기 (Windows 단축키 Win + Alt + B)</summary>
        public static void ToggleHdr()
        {
            keybd_event(0x5B, 0, 0, UIntPtr.Zero); keybd_event(0x12, 0, 0, UIntPtr.Zero); keybd_event(0x42, 0, 0, UIntPtr.Zero);
            keybd_event(0x42, 0, 2, UIntPtr.Zero); keybd_event(0x12, 0, 2, UIntPtr.Zero); keybd_event(0x5B, 0, 2, UIntPtr.Zero);
        }
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

        // ── 네트워크 ──
        static string _net; static DateTime _netAt;
        public static string NetworkText()
        {
            if (_net != null && (DateTime.Now - _netAt).TotalSeconds < 10) return _net;
            string r = null;
            var w = Run("netsh.exe", "wlan show interfaces");
            var ssid = Regex.Match(w, @"^\s*SSID\s*:\s*(.+)$", RegexOptions.Multiline);
            var sig = Regex.Match(w, @":\s*(\d+)%", RegexOptions.Multiline);
            if (ssid.Success) r = "Wi-Fi · " + ssid.Groups[1].Value.Trim() + (sig.Success ? " · " + sig.Groups[1].Value + "%" : "");
            if (r == null)
                try
                {
                    var up = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up
                        && n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Ethernet && n.GetIPProperties().GatewayAddresses.Count > 0);
                    r = up != null ? I18n.T("유선") + " · " + (up.Speed >= 1000000000 ? up.Speed / 1000000000 + " Gbps" : up.Speed / 1000000 + " Mbps") : I18n.T("연결 없음");
                }
                catch { r = "—"; }
            _netAt = DateTime.Now;
            return _net = r;
        }
    }
}
