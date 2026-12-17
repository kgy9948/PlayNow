// 키 맵핑: 게임패드 → 마우스 · 키보드 (ControlNow 엔진을 프로필 단위로)
//  · "desktop" 프로필 = 게임이 앞에 없을 때 (스틱 마우스 · A 클릭 …)
//  · 게임 프로필 = 그 프로그램(exe 이름)이 앞에 있을 때만. 패드를 지원하지 않는 게임을 키보드 · 마우스로
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using NowKit;

namespace PlayNow
{
    public sealed class Mapper
    {
        public const string Desktop = "desktop";
        public static readonly Pad[] Buttons = { Pad.A, Pad.B, Pad.X, Pad.Y, Pad.LB, Pad.RB, Pad.LT, Pad.RT, Pad.Up, Pad.Down, Pad.Left, Pad.Right, Pad.Back, Pad.Start, Pad.LS, Pad.RS };
        public static readonly string[] StickRoles = { "mouse", "scroll", "arrows", "wasd", "none" };

        static readonly Dictionary<Pad, string> DesktopDefaults = new Dictionary<Pad, string>
        {
            [Pad.A] = "mouse:left", [Pad.B] = "mouse:right", [Pad.X] = "key:backspace", [Pad.Y] = "play:keyboard",
            [Pad.LB] = "mouse:back", [Pad.RB] = "mouse:forward", [Pad.LT] = "media:voldown", [Pad.RT] = "media:volup",
            [Pad.Up] = "key:up", [Pad.Down] = "key:down", [Pad.Left] = "key:left", [Pad.Right] = "key:right",
            [Pad.Back] = "system:taskview", [Pad.Start] = "key:win", [Pad.LS] = "mouse:middle", [Pad.RS] = "key:enter",
        };

        // ── 프로필 · 설정 ──
        /// <summary>게임 프로필 (exe 이름, 확장자 없이)</summary>
        public static List<string> Profiles
        {
            get => Kit.Get("profiles", "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            set => Kit.Set("profiles", string.Join("\n", value.Distinct(StringComparer.OrdinalIgnoreCase)));
        }
        public static void AddProfile(string exe)
        {
            exe = Norm(exe); if (exe.Length == 0 || exe == Desktop) return;
            var p = Profiles; if (!p.Contains(exe, StringComparer.OrdinalIgnoreCase)) { p.Add(exe); Profiles = p; }
        }
        public static void RemoveProfile(string exe)
        {
            exe = Norm(exe);
            Profiles = Profiles.Where(x => !string.Equals(x, exe, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var b in Buttons) Kit.Set(Key(exe, b.ToString()), null);
            Kit.Set(Key(exe, "stick.left"), null); Kit.Set(Key(exe, "stick.right"), null);
        }
        public static string Norm(string exe) => System.IO.Path.GetFileNameWithoutExtension((exe ?? "").Trim());
        static string Key(string profile, string what) => "map." + profile.ToLowerInvariant() + "." + what;

        public static string Binding(string profile, Pad p)
        {
            string def = profile == Desktop && DesktopDefaults.TryGetValue(p, out var d) ? d : "none";
            return Kit.Get(Key(profile, p.ToString()), def);
        }
        public static void SetBinding(string profile, Pad p, string a) => Kit.Set(Key(profile, p.ToString()), a);
        public static string Stick(string profile, bool left) => Kit.Get(Key(profile, left ? "stick.left" : "stick.right"), profile == Desktop ? (left ? "mouse" : "scroll") : "none");
        public static void SetStick(string profile, bool left, string role) => Kit.Set(Key(profile, left ? "stick.left" : "stick.right"), role);
        public static void ResetProfile(string profile) { foreach (var b in Buttons) Kit.Set(Key(profile, b.ToString()), null); Kit.Set(Key(profile, "stick.left"), null); Kit.Set(Key(profile, "stick.right"), null); }

        public static bool DesktopOn { get => Kit.GetBool("desktop.mouse", false); set => Kit.Set("desktop.mouse", value); }
        public static bool GamesOn { get => Kit.GetBool("games.mapping", false); set => Kit.Set("games.mapping", value); }
        public static double Speed { get => Kit.GetNum("mouse.speed", 1400); set => Kit.Set("mouse.speed", value); }
        public static double Curve { get => Kit.GetNum("mouse.curve", 2.0); set => Kit.Set("mouse.curve", value); }
        public static double Deadzone { get => Kit.GetNum("deadzone", 0.15); set => Kit.Set("deadzone", value); }
        public static double ScrollSpeed { get => Kit.GetNum("scroll.speed", 12); set => Kit.Set("scroll.speed", value); }
        public static double TriggerAt { get => Kit.GetNum("trigger.at", 0.5); set => Kit.Set("trigger.at", value); }

        // ── 상태 ──
        readonly ISink _sink;
        public string Profile { get; private set; }   // null = 쉼
        readonly Dictionary<Pad, string> _held = new Dictionary<Pad, string>();
        readonly Dictionary<Pad, double> _heldFor = new Dictionary<Pad, double>(), _nextRepeat = new Dictionary<Pad, double>();
        readonly HashSet<Pad> _tapPending = new HashSet<Pad>();
        Pad _prev;
        double _mx, _my, _sy, _sx, _now;

        public Mapper(ISink sink) { _sink = sink; }

        /// <summary>쓸 프로필을 바꿈 (바뀌면 누르고 있던 것을 뗀다)</summary>
        public void Use(string profile)
        {
            if (profile == Profile) return;
            ReleaseAll(); Profile = profile;
        }

        /// <summary>Back · Start 를 조합(가이드 · 키보드)에 썼으니 각자의 동작은 하지 않음</summary>
        public void CancelTaps() => _tapPending.Clear();

        /// <summary>한 번 처리 (시간 dt 초). 시험(selftest)도 이 함수를 부른다</summary>
        public void Process(PadState s, double dt)
        {
            _now += dt;
            var cur = s.Connected ? s.Buttons : Pad.None;
            if (s.LT >= TriggerAt) cur |= Pad.LT;
            if (s.RT >= TriggerAt) cur |= Pad.RT;
            if (Profile == null) { _prev = cur; return; }
            foreach (var p in Buttons)
            {
                bool now = (cur & p) != 0, was = (_prev & p) != 0;
                string act = Binding(Profile, p);
                // Back · Start 는 뗄 때 동작 (둘을 같이 누르는 가이드 조합과 헷갈리지 않게)
                if (p == Pad.Back || p == Pad.Start)
                {
                    if (now && !was) _tapPending.Add(p);
                    else if (!now && was && _tapPending.Remove(p)) { Actions.Press(act, _sink, this); Actions.Release(act, _sink); }
                    continue;
                }
                if (now && !was)
                {
                    Actions.Press(act, _sink, this);
                    if (Actions.IsHold(act)) _held[p] = act;
                    _heldFor[p] = 0; _nextRepeat[p] = 0.40;
                }
                else if (now && was && _heldFor.ContainsKey(p))
                {
                    _heldFor[p] += dt;
                    if (Actions.Repeats(act) && _heldFor[p] >= _nextRepeat[p])
                    {
                        _nextRepeat[p] += 0.06;
                        Actions.Split(act, out var t, out _);
                        if (t == "key") { var vks = Keys.Combo(act.Substring(4)); if (vks != null) _sink.Key(vks[0], true); }
                        else Actions.Press(act, _sink, this);
                    }
                }
                else if (!now && was)
                {
                    if (_held.TryGetValue(p, out var h)) { Actions.Release(h, _sink); _held.Remove(p); }
                    _heldFor.Remove(p);
                }
            }
            _prev = cur;
            if (!s.Connected) return;
            DoStick(Stick(Profile, true), s.LX, s.LY, dt, true);
            DoStick(Stick(Profile, false), s.RX, s.RY, dt, false);
        }

        readonly Dictionary<string, ushort> _dirHeld = new Dictionary<string, ushort>();
        readonly Dictionary<string, double> _dirNext = new Dictionary<string, double>();
        void DoStick(string role, float x, float y, double dt, bool left)
        {
            double dz = Deadzone;
            double mag = Math.Sqrt(x * x + y * y);
            double k = mag <= dz ? 0 : (mag - dz) / (1 - dz) / mag;
            double ax = x * k, ay = y * k;
            string side = left ? "L" : "R";
            switch (role)
            {
                case "mouse":
                {
                    double m = Math.Sqrt(ax * ax + ay * ay); if (m <= 0) return;
                    double sp = Math.Pow(Math.Min(1, m), Curve) * Speed * dt / m;
                    _mx += ax * sp; _my -= ay * sp;
                    int ix = (int)_mx, iy = (int)_my; _mx -= ix; _my -= iy;
                    _sink.MouseMove(ix, iy);
                    break;
                }
                case "scroll":
                {
                    _sy += Math.Sign(ay) * Math.Pow(Math.Abs(ay), 1.5) * ScrollSpeed * 120 * dt;
                    _sx += Math.Sign(ax) * Math.Pow(Math.Abs(ax), 1.5) * ScrollSpeed * 120 * dt;
                    int ny = (int)(_sy / 120) * 120, nx = (int)(_sx / 120) * 120;   // 휠 한 칸(120) 단위
                    if (ny != 0 || nx != 0) { _sink.Wheel(ny, nx); _sy -= ny; _sx -= nx; }
                    break;
                }
                case "arrows":
                    Dir(side + "x", ax > 0.5 ? (ushort)0x27 : ax < -0.5 ? (ushort)0x25 : (ushort)0, true);
                    Dir(side + "y", ay > 0.5 ? (ushort)0x26 : ay < -0.5 ? (ushort)0x28 : (ushort)0, true);
                    break;
                case "wasd":   // 게임용: 반복 없이 누른 채로
                    Dir(side + "x", ax > 0.45 ? (ushort)'D' : ax < -0.45 ? (ushort)'A' : (ushort)0, false);
                    Dir(side + "y", ay > 0.45 ? (ushort)'W' : ay < -0.45 ? (ushort)'S' : (ushort)0, false);
                    break;
            }
        }
        /// <summary>스틱으로 키: 기울이면 누르고, 놓으면 뗀다. repeat 면 0.4초 뒤부터 반복 (메뉴 · 글 편집용)</summary>
        void Dir(string slot, ushort vk, bool repeat)
        {
            _dirHeld.TryGetValue(slot, out var cur);
            if (cur == vk)
            {
                if (repeat && vk != 0 && _now >= (_dirNext.TryGetValue(slot, out var nx) ? nx : double.MaxValue)) { _sink.Key(vk, true); _dirNext[slot] = _now + 0.06; }
                return;
            }
            if (cur != 0) _sink.Key(cur, false);
            if (vk != 0) { _sink.Key(vk, true); _dirNext[slot] = _now + 0.40; }
            _dirHeld[slot] = vk;
        }

        public void ReleaseAll()
        {
            foreach (var h in _held.Values.ToList()) Actions.Release(h, _sink);
            _held.Clear(); _heldFor.Clear(); _tapPending.Clear();
            foreach (var a in _dirHeld.Values.Where(v => v != 0).ToList()) _sink.Key(a, false);
            _dirHeld.Clear();
        }

        // ── 앞에 있는 프로그램 ──
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

        public struct Front { public IntPtr Hwnd; public string Exe; public bool Fullscreen; public bool Ours; }

        public static Front Foreground()
        {
            var f = new Front { Exe = "" };
            try
            {
                var h = GetForegroundWindow(); f.Hwnd = h;
                if (h == IntPtr.Zero || h == GetShellWindow()) return f;
                var cls = new StringBuilder(64); GetClassName(h, cls, 64);
                if (cls.ToString() == "WorkerW" || cls.ToString() == "Progman" || cls.ToString() == "Shell_TrayWnd") return f;
                GetWindowThreadProcessId(h, out int pid);
                if (pid == System.Diagnostics.Process.GetCurrentProcess().Id) { f.Ours = true; return f; }
                try { using (var p = System.Diagnostics.Process.GetProcessById(pid)) f.Exe = p.ProcessName; } catch { return f; }
                if (GetWindowRect(h, out var r))
                {
                    var scr = System.Windows.Forms.Screen.FromHandle(h).Bounds;
                    var notGames = new[] { "chrome", "msedge", "firefox", "whale", "vlc", "mpc-hc64", "PotPlayerMini64", "explorer", "ApplicationFrameHost", "steamwebhelper" };
                    f.Fullscreen = r.L <= scr.Left && r.T <= scr.Top && r.R >= scr.Right && r.B >= scr.Bottom && !notGames.Any(x => string.Equals(x, f.Exe, StringComparison.OrdinalIgnoreCase));
                }
            }
            catch { }
            return f;
        }

        /// <summary>지금 쓸 프로필: 게임 프로필이 있는 프로그램이 앞이면 그것, 아니면 (전체 화면 게임이 아닐 때) 데스크톱</summary>
        public static string Pick(Front f)
        {
            if (f.Ours) return null;
            if (GamesOn && f.Exe.Length > 0 && Profiles.FirstOrDefault(x => string.Equals(x, f.Exe, StringComparison.OrdinalIgnoreCase)) is string g) return g;
            if (!DesktopOn || f.Fullscreen) return null;
            return Desktop;
        }
    }
}
