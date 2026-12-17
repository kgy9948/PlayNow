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
            _th = new Thread(Loop) { IsBackground = true, Name = "PlayNow frame pacer", Priority = ThreadPriority.AboveNormal };
            _th.Start();
        }

        static void Loop()
        {
            double lastPost = 0;
            while (true)
            {
                bool vsync = false;
                try { vsync = DwmFlush() == 0; } catch { }
                if (!vsync) Thread.Sleep(4);
                double now = _sw.Elapsed.TotalMilliseconds;
                int cap = Cap;
                if (cap > 0 && now - lastPost < 1000.0 / cap - 1.5) { if (!vsync) Thread.Sleep(1); continue; }
                if (!vsync && now - lastPost < 1000.0 / 60 - 1.5) continue;   // DWM 가 없으면 60fps
                if (Interlocked.CompareExchange(ref _pending, 1, 0) != 0) continue;   // 앞 프레임이 아직 안 끝났으면 건너뜀
                lastPost = now;
                try { _ui.BeginInvoke((Action)Fire); } catch { _pending = 0; Thread.Sleep(50); }
            }
        }

        static void Fire()
        {
            double now = _sw.Elapsed.TotalMilliseconds;
            K = _last == 0 ? 1f : (float)Math.Max(0.25, Math.Min(4.0, (now - _last) / (1000.0 / 60)));
            _last = now;
            try { Frame?.Invoke(); } catch { }
            _pending = 0;
        }

        // 측정: 최근 1초 프레임 수
        static int _n; static double _t0; public static int Fps { get; private set; }
        public static void Count() { _n++; double now = _sw.Elapsed.TotalMilliseconds; if (now - _t0 >= 1000) { Fps = _n; _n = 0; _t0 = now; } }
    }
}
