// 실험실 2차: 게임 동안만 Windows 설정을 바꾸고 끝나면 그대로 되돌림.
// 바꾸기 전 값은 settings.json (lab.bak.*) 에 저장 → 비정상 종료 뒤에도 다음 실행 때 복원.
using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    static class SysTweaks
    {
        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(uint a, uint p, int[] v, uint w);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(uint a, uint p, ref ANIMATIONINFO v, uint w);
        [StructLayout(LayoutKind.Sequential)] struct ANIMATIONINFO { public uint cbSize; public int iMinAnimate; }
        const uint SPI_GETMOUSE = 0x0003, SPI_SETMOUSE = 0x0004, SPI_GETANIMATION = 0x0048, SPI_SETANIMATION = 0x0049;
        const uint SPIF_UPDATEINIFILE = 0x01, SPIF_SENDCHANGE = 0x02;
        const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        public static bool HasBackup => Kit.Get("lab.bak.mouse", "") != "" || Kit.Get("lab.bak.transp", "") != "" || Kit.Get("lab.bak.anim", "") != "";

        // ── 마우스 가속 ──
        public static void MouseAccelOff()
        {
            if (Kit.Get("lab.bak.mouse", "") != "") return;   // 이미 바꿔 둠
            var m = new int[3];
            if (!SystemParametersInfo(SPI_GETMOUSE, 0, m, 0)) return;
            if (m[2] == 0) return;   // 이미 꺼져 있음: 건드리지 않음
            Kit.Set("lab.bak.mouse", m[0] + "," + m[1] + "," + m[2]);
            SystemParametersInfo(SPI_SETMOUSE, 0, new[] { 0, 0, 0 }, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
            Kit.Log("실험실: 게임 중 마우스 가속 끔 (원래 " + m[0] + "," + m[1] + "," + m[2] + ")");
        }

        // ── 투명 효과 · 창 애니메이션 ──
        public static void EffectsOff()
        {
            if (Kit.Get("lab.bak.transp", "") == "")
            {
                using (var k = Registry.CurrentUser.OpenSubKey(Personalize, true))
                {
                    if (k != null && k.GetValue("EnableTransparency") is int t && t != 0)
                    {
                        Kit.Set("lab.bak.transp", t.ToString());
                        k.SetValue("EnableTransparency", 0, RegistryValueKind.DWord);
                        Broadcast();
                    }
                }
            }
            if (Kit.Get("lab.bak.anim", "") == "")
            {
                var ai = new ANIMATIONINFO { cbSize = (uint)Marshal.SizeOf(typeof(ANIMATIONINFO)) };
                if (SystemParametersInfo(SPI_GETANIMATION, ai.cbSize, ref ai, 0) && ai.iMinAnimate != 0)
                {
                    Kit.Set("lab.bak.anim", ai.iMinAnimate.ToString());
                    ai.iMinAnimate = 0;
                    SystemParametersInfo(SPI_SETANIMATION, ai.cbSize, ref ai, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                }
            }
        }

        // ── 절전 · 화면 꺼짐 막기 (전원 요청: 스레드와 상관없이 유지) ──
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct REASON_CONTEXT { public uint Version; public uint Flags; [MarshalAs(UnmanagedType.LPWStr)] public string Reason; }
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr PowerCreateRequest(ref REASON_CONTEXT c);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool PowerSetRequest(IntPtr h, int t);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool PowerClearRequest(IntPtr h, int t);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        static IntPtr _req = IntPtr.Zero;
        public static void Awake(bool on)
        {
            if (on && _req == IntPtr.Zero)
            {
                var rc = new REASON_CONTEXT { Version = 0, Flags = 1 /* SIMPLE_STRING */, Reason = "CouchOn: game running" };
                _req = PowerCreateRequest(ref rc);
                if (_req == IntPtr.Zero || _req == new IntPtr(-1)) { _req = IntPtr.Zero; return; }
                PowerSetRequest(_req, 0 /* DisplayRequired */); PowerSetRequest(_req, 1 /* SystemRequired */);
            }
            else if (!on && _req != IntPtr.Zero)
            {
                PowerClearRequest(_req, 0); PowerClearRequest(_req, 1); CloseHandle(_req); _req = IntPtr.Zero;
            }
        }

        /// <summary>바꿔 둔 것을 모두 저장해 둔 원래 값으로</summary>
        public static void RestoreAll()
        {
            Awake(false);
            var mb = Kit.Get("lab.bak.mouse", "");
            if (mb != "")
            {
                var p = mb.Split(',');
                if (p.Length == 3 && int.TryParse(p[0], out int a) && int.TryParse(p[1], out int b) && int.TryParse(p[2], out int c))
                    SystemParametersInfo(SPI_SETMOUSE, 0, new[] { a, b, c }, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                Kit.Set("lab.bak.mouse", "");
            }
            var tb = Kit.Get("lab.bak.transp", "");
            if (tb != "")
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(Personalize, true)) if (k != null && int.TryParse(tb, out int t)) { k.SetValue("EnableTransparency", t, RegistryValueKind.DWord); Broadcast(); } } catch { }
                Kit.Set("lab.bak.transp", "");
            }
            var ab = Kit.Get("lab.bak.anim", "");
            if (ab != "")
            {
                if (int.TryParse(ab, out int v))
                {
                    var ai = new ANIMATIONINFO { cbSize = (uint)Marshal.SizeOf(typeof(ANIMATIONINFO)), iMinAnimate = v };
                    SystemParametersInfo(SPI_SETANIMATION, ai.cbSize, ref ai, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                }
                Kit.Set("lab.bak.anim", "");
            }
        }

        // 투명 효과 바뀐 것을 작업 표시줄 등에 알림
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);
        static void Broadcast() { try { SendMessageTimeout(new IntPtr(0xffff), 0x001A, IntPtr.Zero, "ImmersiveColorSet", 0x0002, 1000, out _); } catch { } }
    }
}
