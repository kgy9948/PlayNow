// 게임패드 중심: 125번/초 읽어서
//  1) 조합 (가이드 · Back+Start = 가이드 메뉴, 가이드 꾹 = 홈, Back+Y = 화상 키보드)
//  2) PlayNow 화면(홈 · 가이드 · 키보드)이 열려 있으면 그 화면으로, 아니면 키 맵핑(Mapper)으로
//  3) 원격 연결(Sunshine · Apollo · Parsec)이 생기고 패드가 있으면 홈을 연다
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using NowKit;

namespace PlayNow
{
    /// <summary>패드 입력을 받는 PlayNow 화면</summary>
    public interface IPadTarget
    {
        /// <summary>버튼을 눌렀을 때 (방향 · B · LB · RB 는 꾹 누르면 반복 = repeat)</summary>
        void OnPad(Pad b, bool repeat);
    }

    public static class Hub
    {
        public static Mapper Map;
        public static PadState Last;
        public static int Pads;
        public static int Battery = -1;
        /// <summary>UI 스레드에서 실행 (Program 이 정함)</summary>
        public static Action<Action> Post = a => a();
        /// <summary>명령 처리 (UI 스레드): guide · home · keyboard · mapping · hide</summary>
        public static Action<string> OnCommand;
        public static event Action<string> Notice;

        static readonly List<IPadTarget> _targets = new List<IPadTarget>();
        /// <summary>맨 위 화면이 패드를 받는다 (UI 스레드에서만 호출)</summary>
        public static void Push(IPadTarget t) { lock (_targets) { _targets.Remove(t); _targets.Add(t); } }
        public static void Pop(IPadTarget t) { lock (_targets) _targets.Remove(t); }
        public static IPadTarget Top { get { lock (_targets) return _targets.Count > 0 ? _targets[_targets.Count - 1] : null; } }

        public static bool GuideButton { get => Kit.GetBool("guide.button", true); set => Kit.Set("guide.button", value); }
        public static bool RumbleOn { get => Kit.GetBool("rumble", true); set => Kit.Set("rumble", value); }
        public static bool AutoHome { get => Kit.GetBool("remote.autohome", true); set => Kit.Set("remote.autohome", value); }

        public static void Command(string c) => Post(() => OnCommand?.Invoke(c));
        public static void Say(string s) => Post(() => Notice?.Invoke(s));

        static Thread _t;
        static volatile bool _stop;
        public static void Start(ISink sink)
        {
            Map = new Mapper(sink);
            _t = new Thread(Loop) { IsBackground = true, Name = "pad", Priority = ThreadPriority.AboveNormal };
            _t.Start();
            if (!Boot.LockMode) new Thread(RemoteLoop) { IsBackground = true, Name = "remote" }.Start();
        }
        public static void Stop() { _stop = true; }

        static void Loop()
        {
            var sw = Stopwatch.StartNew(); double last = 0, fgCheck = 0; int lastPads = -1;
            var g = new Gate();
            while (!_stop)
            {
                double now = sw.Elapsed.TotalSeconds, dt = Math.Min(0.05, now - last); last = now;
                var m = ReadAll(out int n);
                if (n != lastPads) { if (lastPads >= 0) Say(n > lastPads ? I18n.T("컨트롤러 연결됨") : I18n.T("컨트롤러 연결 끊김")); lastPads = n; }
                Pads = n; Last = m;
                if ((fgCheck -= dt) <= 0) { fgCheck = 0.5; if (Top == null) Map.Use(Boot.LockMode ? Mapper.Desktop : Mapper.Pick(Mapper.Foreground())); }
                try { g.Step(m, dt); } catch (Exception ex) { Kit.Log("패드 처리 오류: " + ex.Message); }
                Thread.Sleep(n == 0 ? 400 : 8);
            }
            Map.ReleaseAll();
        }

        static PadState ReadAll(out int n)
        {
            var m = new PadState { Connected = false }; n = 0;
            for (int i = 0; i < 4; i++)
            {
                var s = XInput.Read(i);
                if (!s.Connected) continue;
                n++; m.Connected = true; m.Buttons |= s.Buttons;
                if (Math.Abs(s.LX) > Math.Abs(m.LX)) m.LX = s.LX; if (Math.Abs(s.LY) > Math.Abs(m.LY)) m.LY = s.LY;
                if (Math.Abs(s.RX) > Math.Abs(m.RX)) m.RX = s.RX; if (Math.Abs(s.RY) > Math.Abs(m.RY)) m.RY = s.RY;
                m.LT = Math.Max(m.LT, s.LT); m.RT = Math.Max(m.RT, s.RT);
                if (Battery < 0 || n == 1) Battery = XInput.Battery(i);
            }
            foreach (var s in HidPad.ReadAll())   // PlayStation 패드 · 스트리밍의 가상 DualShock 4
            {
                n++; m.Connected = true; m.Buttons |= s.Buttons;
                if (Math.Abs(s.LX) > Math.Abs(m.LX)) m.LX = s.LX; if (Math.Abs(s.LY) > Math.Abs(m.LY)) m.LY = s.LY;
                if (Math.Abs(s.RX) > Math.Abs(m.RX)) m.RX = s.RX; if (Math.Abs(s.RY) > Math.Abs(m.RY)) m.RY = s.RY;
                m.LT = Math.Max(m.LT, s.LT); m.RT = Math.Max(m.RT, s.RT);
            }
            return m;
        }

        /// <summary>조합 판정 · 화면/맵핑으로 나누기. 시험(selftest)이 직접 돌린다</summary>
        public sealed class Gate
        {
            public Action<string> Fire = Command;
            public Func<IPadTarget> TopTarget = () => Top;
            public Action<Pad, bool> ToUi;     // 시험용: 화면 대신 받기
            double _guideFor = -1, _bsFor, _now;
            bool _guideLong, _bsFired, _comboUsed;
            Pad _prev;
            readonly Dictionary<Pad, double> _rep = new Dictionary<Pad, double>();
            static readonly Pad[] UiButtons = { Pad.A, Pad.B, Pad.X, Pad.Y, Pad.LB, Pad.RB, Pad.LT, Pad.RT, Pad.Up, Pad.Down, Pad.Left, Pad.Right, Pad.Back, Pad.Start, Pad.LS, Pad.RS };
            static bool Repeats(Pad p) => p == Pad.Up || p == Pad.Down || p == Pad.Left || p == Pad.Right || p == Pad.B || p == Pad.LB || p == Pad.RB;

            Pad _rawPrev;   // 조합으로 가리기 전의 버튼 (누른 순간 찾기)
            public void Step(PadState s, double dt)
            {
                _now += dt;
                var cur = s.Connected ? s.Buttons : Pad.None;
                if (s.LT >= 0.5) cur |= Pad.LT;
                if (s.RT >= 0.5) cur |= Pad.RT;
                var ui = TopTarget();
                // 화면을 다룰 때는 왼쪽 스틱도 방향
                if (ui != null || ToUi != null)
                {
                    if (s.LX > 0.55) cur |= Pad.Right; else if (s.LX < -0.55) cur |= Pad.Left;
                    if (s.LY > 0.55) cur |= Pad.Up; else if (s.LY < -0.55) cur |= Pad.Down;
                }

                // ── 가이드 버튼: 짧게 = 가이드 메뉴, 꾹(0.8초) = 홈 ──
                if (GuideButton && (cur & Pad.Guide) != 0)
                {
                    if (_guideFor < 0) _guideFor = 0;
                    _guideFor += dt;
                    if (_guideFor >= 0.8 && !_guideLong) { _guideLong = true; Fire("home"); }
                }
                else if (_guideFor >= 0)
                {
                    if (!_guideLong) Fire("guide");
                    _guideFor = -1; _guideLong = false;
                }

                // ── Back + Start 0.5초 = 가이드 메뉴 (가이드 버튼이 없거나 Steam 이 가져갈 때) ──
                bool back = (cur & Pad.Back) != 0;
                if (back && (cur & Pad.Start) != 0)
                {
                    _comboUsed = true; _bsFor += dt;
                    if (_bsFor >= 0.5 && !_bsFired) { _bsFired = true; Fire("guide"); }
                }
                else { _bsFor = 0; if ((cur & (Pad.Back | Pad.Start)) == 0) _bsFired = false; }
                // ── Back + Y = 화상 키보드 ──
                bool yDown = (cur & Pad.Y) != 0 && (_rawPrev & Pad.Y) == 0; _rawPrev = cur;
                if (back && yDown) { _comboUsed = true; Fire("keyboard"); }
                if (back || (cur & Pad.Start) != 0 && _bsFired) cur &= ~(Pad.Y | Pad.Start);   // 조합에 쓴 버튼은 보내지 않음
                if (_comboUsed)
                {
                    Map?.CancelTaps();
                    if (!back && (cur & Pad.Start) == 0) _comboUsed = false;
                    cur &= ~(Pad.Back | Pad.Start);
                }

                if (ui != null || ToUi != null)
                {
                    Map?.Use(null);
                    foreach (var p in UiButtons)
                    {
                        bool now = (cur & p) != 0, was = (_prev & p) != 0;
                        if (now && !was) { Send(ui, p, false); _rep[p] = _now + 0.38; }
                        else if (now && Repeats(p) && _rep.TryGetValue(p, out var at) && _now >= at) { Send(ui, p, true); _rep[p] = _now + 0.075; }
                    }
                }
                else if (Map != null)
                {
                    var ms = s; ms.Buttons = cur & ~(Pad.LT | Pad.RT); if ((cur & Pad.LT) == 0) ms.LT = Math.Min(ms.LT, 0.49f); if ((cur & Pad.RT) == 0) ms.RT = Math.Min(ms.RT, 0.49f);
                    if (back) { ms.Buttons &= ~Pad.Y; }
                    Map.Process(ms, dt);
                }
                _prev = cur;
            }

            void Send(IPadTarget ui, Pad p, bool repeat)
            {
                if (ToUi != null) { ToUi(p, repeat); return; }
                Post(() => { if (Top == ui) ui.OnPad(p, repeat); });
            }
        }

        // ── 원격 연결 감시 ──
        public static Remote.Info RemoteNow = new Remote.Info();
        static void RemoteLoop()
        {
            bool was = false, remoteWas = false; DateTime lostAt = DateTime.MinValue; bool restored = false;
            Thread.Sleep(1500);
            while (!_stop)
            {
                try
                {
                    var r = Remote.Detect();
                    bool on = r.Active && Pads > 0;
                    bool started = r.Active && !RemoteNow.Active;
                    RemoteNow = r;
                    if (started) Say(I18n.F("원격 플레이 연결됨 · {0}", r.Host));
                    if (on && !was && AutoHome && !Compat.On) Command("home");
                    // 연결이 끊기면 (5초 넘게) 해상도 원래대로 — 컨트롤러가 없어도. 다시 연결되어 같은 게임을 이어 하면 다시 맞춤
                    if (r.Active) lostAt = DateTime.MinValue;
                    else if (remoteWas) lostAt = DateTime.Now;
                    if (!r.Active && lostAt != DateTime.MinValue && (DateTime.Now - lostAt).TotalSeconds >= 5 && !restored
                        && Display.Changed && Display.RestoreAfterRemote)
                    { Display.Restore(); restored = true; Kit.Log("연결 끊김 → 해상도 원래대로"); }
                    if (r.Active && !remoteWas && restored)
                    {
                        restored = false;
                        if (Display.RestoreAfterRemote && Display.Parse(Display.StreamMode, out int sw, out int sh, out int shz) && !Display.Changed)
                        {
                            var m = Display.Best(sw, sh, shz);
                            if (m != null && !m.Value.Equals(Display.Current)) { Display.Set(m.Value); Kit.Log("다시 연결 → 해상도 " + m.Value); }
                        }
                    }
                    remoteWas = r.Active;
                    was = on;
                }
                catch (Exception ex) { Kit.Log("원격 감시 오류: " + ex.Message); }
                for (int i = 0; i < 20 && !_stop; i++) Thread.Sleep(100);
            }
        }
    }
}
