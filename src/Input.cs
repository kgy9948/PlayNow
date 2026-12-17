// 컨트롤러 읽기 (XInput) · 입력 보내기 (SendInput: 마우스 · 키 · 글자 · 휠)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace PlayNow
{
    [Flags]
    public enum Pad : uint
    {
        None = 0, Up = 0x1, Down = 0x2, Left = 0x4, Right = 0x8, Start = 0x10, Back = 0x20, LS = 0x40, RS = 0x80,
        LB = 0x100, RB = 0x200, Guide = 0x400, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000,
        LT = 0x10000, RT = 0x20000   // 트리거는 기준값을 넘으면 버튼처럼
    }

    public struct PadState
    {
        public bool Connected;
        public Pad Buttons;
        public float LX, LY, RX, RY, LT, RT;   // -1..1 · 0..1
        public int Battery = -1;              // 0 빈 · 1 낮음 · 2 보통 · 3 가득 · -1 모름(유선)
        public PadState() { }
    }

    /// <summary>XInput (Xbox 컨트롤러 · 대부분의 PC 컨트롤러). DualSense · 스위치 프로는 Steam Input 이나 DS4Windows 로 XInput 처럼 쓴다</summary>
    public static class XInput
    {
        [StructLayout(LayoutKind.Sequential)] struct GAMEPAD { public ushort wButtons; public byte bLeftTrigger, bRightTrigger; public short sThumbLX, sThumbLY, sThumbRX, sThumbRY; }
        [StructLayout(LayoutKind.Sequential)] struct STATE { public uint dwPacketNumber; public GAMEPAD Gamepad; }
        [StructLayout(LayoutKind.Sequential)] struct VIBRATION { public ushort wLeftMotorSpeed, wRightMotorSpeed; }
        [StructLayout(LayoutKind.Sequential)] struct BATTERY { public byte BatteryType, BatteryLevel; }
        // 서수 100 = XInputGetStateEx: 가이드(Xbox) 버튼까지 알려 줌
        [DllImport("xinput1_4.dll", EntryPoint = "#100")] static extern int GetStateEx(int i, out STATE s);
        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern int GetState(int i, out STATE s);
        [DllImport("xinput1_4.dll", EntryPoint = "XInputSetState")] static extern int SetState(int i, ref VIBRATION v);
        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetBatteryInformation")] static extern int GetBattery(int i, byte devType, out BATTERY b);
        static bool _noEx;

        public static PadState Read(int slot)
        {
            STATE s; int r;
            if (!_noEx) { try { r = GetStateEx(slot, out s); } catch (EntryPointNotFoundException) { _noEx = true; r = GetState(slot, out s); } }
            else r = GetState(slot, out s);
            if (r != 0) return new PadState { Connected = false };
            var g = s.Gamepad;
            return new PadState
            {
                Connected = true, Buttons = (Pad)g.wButtons,
                LX = Norm(g.sThumbLX), LY = Norm(g.sThumbLY), RX = Norm(g.sThumbRX), RY = Norm(g.sThumbRY),
                LT = g.bLeftTrigger / 255f, RT = g.bRightTrigger / 255f
            };
        }
        static float Norm(short v) => Math.Max(-1f, v / 32767f);

        public static int Battery(int slot)
        {
            try { if (GetBattery(slot, 0, out var b) == 0 && b.BatteryType >= 2 && b.BatteryType <= 3) return b.BatteryLevel; } catch { }
            return -1;
        }

        /// <summary>짧은 진동 (켜기 · 끄기 알림)</summary>
        public static void Rumble(int slot, int ms, ushort strength = 30000)
        {
            new Thread(() =>
            {
                try { var v = new VIBRATION { wLeftMotorSpeed = strength, wRightMotorSpeed = strength }; SetState(slot, ref v); Thread.Sleep(ms); v = default; SetState(slot, ref v); } catch { }
            }) { IsBackground = true }.Start();
        }
    }

    /// <summary>PlayStation 패드 (DualShock 4 · DualSense · 스트리밍 때 PlayNow Host 의 가상 DualShock 4) — winmm 으로 읽음.
    /// XInput 이 못 보는 패드라 XInput 과 함께 읽어도 겹치지 않는다 (Sony 장치만)</summary>
    public static class HidPad
    {
        [StructLayout(LayoutKind.Sequential)]
        struct JOYINFOEX { public int dwSize, dwFlags, dwXpos, dwYpos, dwZpos, dwRpos, dwUpos, dwVpos, dwButtons, dwButtonNumber, dwPOV, dwReserved1, dwReserved2; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct JOYCAPS
        {
            public ushort wMid, wPid; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
            public int wXmin, wXmax, wYmin, wYmax, wZmin, wZmax, wNumButtons, wPeriodMin, wPeriodMax, wRmin, wRmax, wUmin, wUmax, wVmin, wVmax, wCaps, wMaxAxes, wNumAxes, wMaxButtons;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szRegKey; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szOEMVxD;
        }
        [DllImport("winmm.dll")] static extern int joyGetNumDevs();
        [DllImport("winmm.dll")] static extern int joyGetPosEx(int id, ref JOYINFOEX ji);
        [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "joyGetDevCapsW")] static extern int joyGetDevCaps(int id, out JOYCAPS caps, int size);
        const int JOY_RETURNALL = 0xFF;

        static int[] _ids = new int[0];
        static DateTime _scan = DateTime.MinValue;

        /// <summary>Sony 패드 목록 (2초마다 다시 찾기: 스트리밍 중 붙고 떨어짐)</summary>
        static int[] Ids()
        {
            if ((DateTime.Now - _scan).TotalSeconds < 2) return _ids;
            _scan = DateTime.Now;
            var l = new List<int>();
            try
            {
                int n = Math.Min(16, joyGetNumDevs());
                for (int i = 0; i < n; i++)
                {
                    var ji = new JOYINFOEX { dwSize = Marshal.SizeOf(typeof(JOYINFOEX)), dwFlags = JOY_RETURNALL };
                    if (joyGetPosEx(i, ref ji) != 0) continue;
                    if (joyGetDevCaps(i, out var c, Marshal.SizeOf(typeof(JOYCAPS))) == 0 && c.wMid == 0x054C) l.Add(i);
                }
            }
            catch { }
            return _ids = l.ToArray();
        }

        static float Ax(int v) => Math.Max(-1f, Math.Min(1f, (v - 32767.5f) / 32767.5f));

        public static IEnumerable<PadState> ReadAll()
        {
            foreach (int id in Ids())
            {
                var ji = new JOYINFOEX { dwSize = Marshal.SizeOf(typeof(JOYINFOEX)), dwFlags = JOY_RETURNALL };
                if (joyGetPosEx(id, ref ji) != 0) { _scan = DateTime.MinValue; continue; }
                int b = ji.dwButtons; var p = Pad.None;
                // DualShock 4 / DualSense: 1 □  2 ✕  3 ○  4 △  5 L1  6 R1  7 L2  8 R2  9 Share  10 Options  11 L3  12 R3  13 PS  14 터치패드
                if ((b & 0x1) != 0) p |= Pad.X; if ((b & 0x2) != 0) p |= Pad.A; if ((b & 0x4) != 0) p |= Pad.B; if ((b & 0x8) != 0) p |= Pad.Y;
                if ((b & 0x10) != 0) p |= Pad.LB; if ((b & 0x20) != 0) p |= Pad.RB;
                if ((b & 0x100) != 0 || (b & 0x2000) != 0) p |= Pad.Back; if ((b & 0x200) != 0) p |= Pad.Start;
                if ((b & 0x400) != 0) p |= Pad.LS; if ((b & 0x800) != 0) p |= Pad.RS; if ((b & 0x1000) != 0) p |= Pad.Guide;
                int pov = ji.dwPOV & 0xFFFF;
                if (pov != 0xFFFF)
                {
                    if (pov >= 31500 || pov <= 4500) p |= Pad.Up; if (pov >= 4500 && pov <= 13500) p |= Pad.Right;
                    if (pov >= 13500 && pov <= 22500) p |= Pad.Down; if (pov >= 22500 && pov <= 31500) p |= Pad.Left;
                }
                yield return new PadState
                {
                    Connected = true, Buttons = p,
                    LX = Ax(ji.dwXpos), LY = -Ax(ji.dwYpos), RX = Ax(ji.dwZpos), RY = -Ax(ji.dwRpos),
                    LT = (b & 0x40) != 0 ? 1f : Math.Max(0f, (Ax(ji.dwUpos) + 1) / 2), RT = (b & 0x80) != 0 ? 1f : Math.Max(0f, (Ax(ji.dwVpos) + 1) / 2)
                };
            }
        }
    }

    /// <summary>입력 내보내기. 시험(selftest) 때는 Record 로 바꿔 실제로 누르지 않고 기록만 한다</summary>
    public interface ISink
    {
        void MouseMove(int dx, int dy);
        void MouseButton(string b, bool down);
        void Wheel(int dy, int dx);
        void Key(ushort vk, bool down);
        void Text(string s);
    }

    public sealed class RecordSink : ISink
    {
        public readonly List<string> Log = new List<string>();
        public void MouseMove(int dx, int dy) { if (dx != 0 || dy != 0) Log.Add($"move {dx},{dy}"); }
        public void MouseButton(string b, bool down) => Log.Add($"mouse {b} {(down ? "down" : "up")}");
        public void Wheel(int dy, int dx) => Log.Add($"wheel {dy},{dx}");
        public void Key(ushort vk, bool down) => Log.Add($"key {vk} {(down ? "down" : "up")}");
        public void Text(string s) => Log.Add("text " + s);
    }

    public sealed class SendInputSink : ISink
    {
        [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public int mouseData; public uint dwFlags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Explicit)] struct U { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public U u; }
        [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] i, int size);
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);
        static void Send(params INPUT[] i) => SendInput((uint)i.Length, i, Marshal.SizeOf<INPUT>());
        static INPUT M(uint flags, int dx = 0, int dy = 0, int data = 0) => new INPUT { type = 0, u = new U { mi = new MOUSEINPUT { dx = dx, dy = dy, mouseData = data, dwFlags = flags } } };

        public void MouseMove(int dx, int dy) { if (dx != 0 || dy != 0) Send(M(0x1, dx, dy)); }
        public void MouseButton(string b, bool down)
        {
            switch (b)
            {
                case "left": Send(M(down ? 0x2u : 0x4u)); break;
                case "right": Send(M(down ? 0x8u : 0x10u)); break;
                case "middle": Send(M(down ? 0x20u : 0x40u)); break;
                case "back": Send(M(down ? 0x80u : 0x100u, data: 1)); break;     // XBUTTON1
                case "forward": Send(M(down ? 0x80u : 0x100u, data: 2)); break;  // XBUTTON2
            }
        }
        public void Wheel(int dy, int dx) { if (dy != 0) Send(M(0x800, data: dy)); if (dx != 0) Send(M(0x1000, data: dx)); }
        static readonly HashSet<ushort> Extended = new HashSet<ushort> { 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x2E, 0x5B, 0x5C, 0x5D, 0xA3, 0xA5, 0x6F, 0x90, 0x2C };
        public void Key(ushort vk, bool down)
        {
            uint flags = (down ? 0u : 2u) | (Extended.Contains(vk) ? 1u : 0u);
            Send(new INPUT { type = 1, u = new U { ki = new KEYBDINPUT { wVk = vk, wScan = (ushort)MapVirtualKey(vk, 0), dwFlags = flags } } });
        }
        public void Text(string s)
        {
            var list = new List<INPUT>();
            foreach (char c in s)
            {
                list.Add(new INPUT { type = 1, u = new U { ki = new KEYBDINPUT { wScan = c, dwFlags = 4 } } });       // KEYEVENTF_UNICODE
                list.Add(new INPUT { type = 1, u = new U { ki = new KEYBDINPUT { wScan = c, dwFlags = 4 | 2 } } });
            }
            if (list.Count > 0) Send(list.ToArray());
        }
    }

    /// <summary>키 이름 ↔ 가상 키: "ctrl+shift+esc", "win+d", "f5", "enter", "a", "한영"</summary>
    public static class Keys
    {
        static readonly Dictionary<string, ushort> Map = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase)
        {
            ["ctrl"] = 0xA2, ["control"] = 0xA2, ["shift"] = 0xA0, ["alt"] = 0xA4, ["win"] = 0x5B, ["rctrl"] = 0xA3, ["ralt"] = 0xA5,
            ["enter"] = 0x0D, ["esc"] = 0x1B, ["escape"] = 0x1B, ["tab"] = 0x09, ["space"] = 0x20, ["backspace"] = 0x08, ["bksp"] = 0x08,
            ["delete"] = 0x2E, ["del"] = 0x2E, ["insert"] = 0x2D, ["ins"] = 0x2D, ["home"] = 0x24, ["end"] = 0x23, ["pageup"] = 0x21, ["pgup"] = 0x21,
            ["pagedown"] = 0x22, ["pgdn"] = 0x22, ["up"] = 0x26, ["down"] = 0x28, ["left"] = 0x25, ["right"] = 0x27,
            ["printscreen"] = 0x2C, ["prtsc"] = 0x2C, ["capslock"] = 0x14, ["menu"] = 0x5D, ["apps"] = 0x5D, ["pause"] = 0x13,
            ["hangul"] = 0x15, ["한영"] = 0x15, ["hanja"] = 0x19, ["한자"] = 0x19,
            ["volup"] = 0xAF, ["voldown"] = 0xAE, ["mute"] = 0xAD, ["playpause"] = 0xB3, ["next"] = 0xB0, ["prev"] = 0xB1, ["stop"] = 0xB2,
            ["browserback"] = 0xA6, ["browserforward"] = 0xA7,
            ["-"] = 0xBD, ["="] = 0xBB, ["["] = 0xDB, ["]"] = 0xDD, [";"] = 0xBA, ["'"] = 0xDE, [","] = 0xBC, ["."] = 0xBE, ["/"] = 0xBF, ["\\"] = 0xDC, ["`"] = 0xC0,
        };

        public static ushort Vk(string name)
        {
            name = (name ?? "").Trim();
            if (Map.TryGetValue(name, out var v)) return v;
            if (name.Length == 1) { char c = char.ToUpperInvariant(name[0]); if (c >= 'A' && c <= 'Z' || c >= '0' && c <= '9') return c; }
            if (name.Length >= 2 && (name[0] == 'f' || name[0] == 'F') && int.TryParse(name.Substring(1), out int f) && f >= 1 && f <= 24) return (ushort)(0x6F + f);
            if (name.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && ushort.TryParse(name.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out var hx)) return hx;
            return 0;
        }

        /// <summary>"ctrl+c" → [ctrl, c]. 모르는 이름이 있으면 null</summary>
        public static ushort[] Combo(string combo)
        {
            var parts = (combo ?? "").Split('+').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
            if (parts.Count == 0) return null;
            var vks = parts.Select(Vk).ToArray();
            return vks.Any(v => v == 0) ? null : vks;
        }
    }
}
