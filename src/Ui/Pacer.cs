// 화면 주사율에 맞춘 프레임 신호 (WinForms Timer 는 15.6ms 단위라 16ms 가 실제로는 31ms = 약 32fps)
// DwmFlush 는 다음 화면 합성까지 기다림 → 모니터 주사율(60 · 120 · 144Hz)에 맞춰 한 번씩. 프레임 제한 설정 반영.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    static class Pacer
    {
        [DllImport("dwmapi.dll")] static extern int DwmFlush();
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);

        /// <summary>프레임마다 (UI 스레드)</summary>
        public static event Action Frame;
        /// <summary>지난 프레임과의 간격을 60fps 한 프레임 기준으로 (60fps = 1, 30fps = 2, 120fps = 0.5)</summary>
        public static float K { get; private set; } = 1f;

        /// <summary>0 = 자동(화면 주사율), 30 · 60 · 90 · 120</summary>
        public static int Cap { get => (int)Kit.GetNum("ui.fps", 0); set => Kit.Set("ui.fps", value); }
        /// <summary>애니메이션 줄이기: 움직임 없이 바로 바뀜</summary>
        public static bool Reduce { get => Kit.GetBool("ui.reducemotion", false); set => Kit.Set("ui.reducemotion", value); }

        /// <summary>v 를 to 쪽으로 (60fps 한 프레임에 rate 만큼) — 프레임 수와 상관없이 같은 속도</summary>
        public static float Ease(float rate) => Reduce ? 1f : 1f - (float)Math.Pow(1f - rate, K);
        public static float Decay(float keep) => Reduce ? 0f : (float)Math.Pow(keep, K);

        static Control _ui; static int _pending; static Thread _th;
        static readonly Stopwatch _sw = Stopwatch.StartNew();
        static double _last;

        public static void Start(Control ui)
        {
            if (_th != null) return;
            _ui = ui;
            try { timeBeginPeriod(1); } catch { }
            _th = new Thread(Loop) { IsBackground = true, Name = "CouchOn frame pacer", Priority = ThreadPriority.AboveNormal };
            _th.Start();
        }

        // 고른 간격: 화면 갱신 (vsync) 몇 번마다 한 프레임인지 (div) 를 정해 늘 같은 간격으로 그림.
        //  · 프레임 제한이 주사율을 나누어떨어지지 않으면 (144Hz 에 120fps) 1·1·1·1·2 간격이 되어 툭툭 끊겨 보임 → 가까운 약수로
        //  · 한 프레임 그리기가 간격보다 오래 걸리면 (큰 화면 · 느린 PC) 들쑥날쑥 대신 한 단계 낮춰 고르게
        static int _hz = 60, _slowDiv = 1, _hzCheck;
        static double _workEma;
        public static int Divider { get; private set; } = 1;
        /// <summary>지금 한 프레임 간격 (ms)</summary>
        public static double FrameMs => 1000.0 / Math.Max(24, _hz) * Divider;

        static void Loop()
        {
            double lastPost = 0; long vblank = 0;
            while (true)
            {
                bool vsync = false;
                try { vsync = DwmFlush() == 0; } catch { }
                if (!vsync) Thread.Sleep(4);
                double now = _sw.Elapsed.TotalMilliseconds;
                if (Environment.TickCount - _hzCheck > 2000) { _hzCheck = Environment.TickCount; try { int hz = Display.Current.Hz; if (hz >= 24) _hz = hz; } catch { } }
                int cap = Cap;
                int div = cap > 0 ? Math.Max(1, (int)Math.Round((double)_hz / cap)) : 1;
                div = Math.Max(div, _slowDiv);
                Divider = div;
                if (vsync)
                {
                    vblank++;
                    if (vblank % div != 0) continue;
                }
                else if (now - lastPost < 1000.0 / Math.Max(30, Math.Min(60, _hz / div)) - 1.5) continue;   // DWM 가 없으면 60fps 쯤
                if (Interlocked.CompareExchange(ref _pending, 1, 0) != 0) { vblank--; continue; }   // 앞 프레임이 아직이면 다음 vsync 에
                lastPost = now;
                try { _ui.BeginInvoke((Action)Fire); } catch { _pending = 0; Thread.Sleep(50); }
            }
        }

        /// <summary>그리는 데 걸린 시간을 보고 단계 조절 (움직일 때만 셈)</summary>
        static void Measure(double ms)
        {
            _workEma = _workEma == 0 ? ms : _workEma * 0.9 + ms * 0.1;
            double budget = 1000.0 / _hz * Divider;
            if (_workEma > budget * 0.92 && _slowDiv < 4) { _slowDiv = Divider + 1; _workEma = 0; }
            else if (_slowDiv > 1 && _workEma < 1000.0 / _hz * (_slowDiv - 1) * 0.55) { _slowDiv--; _workEma = 0; }
        }

        static void Fire()
        {
            double now = _sw.Elapsed.TotalMilliseconds;
            K = _last == 0 ? 1f : (float)Math.Max(0.25, Math.Min(4.0, (now - _last) / (1000.0 / 60)));
            _last = now;
            _drew = false;
            try { Frame?.Invoke(); } catch { }
            if (_drew) Measure(_sw.Elapsed.TotalMilliseconds - now);
            _pending = 0;
        }

        // 측정: 최근 1초 프레임 수
        static int _n; static double _t0; static bool _drew; public static int Fps { get; private set; }
        public static void Count() { _drew = true; _n++; double now = _sw.Elapsed.TotalMilliseconds; if (now - _t0 >= 1000) { Fps = _n; _n = 0; _t0 = now; } }
    }
}
