using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    /// <summary>
    /// PlayNow 홈 창 모드: 전체 화면 (작업 표시줄 위, 항상 위) · 보더리스 (모니터 전체, 작업 표시줄 즉시 내림 · 기본)
    /// · 창 포커스 (작업 표시줄 빼고 전체) · 일반 창. 해상도가 바뀌면 바로 다시 맞춤.
    /// </summary>
    public static class WinMode
    {
        public static readonly string[] Modes = { "borderless", "fullscreen", "focus", "window" };
        public static string Mode
        {
            get { var m = Kit.Get("ui.window", "borderless"); return Array.IndexOf(Modes, m) >= 0 ? m : "borderless"; }
            set => Kit.Set("ui.window", value);
        }
        public static string Name(string m) =>
            m == "fullscreen" ? I18n.T("전체 화면") : m == "focus" ? I18n.T("창 포커스") : m == "window" ? I18n.T("일반 창") : I18n.T("보더리스");
        public static string Desc(string m) =>
            m == "fullscreen" ? I18n.T("항상 맨 위 · 작업 표시줄까지 가림") : m == "focus" ? I18n.T("작업 표시줄은 보이고 나머지 전체")
            : m == "window" ? I18n.T("크기 조절 가능한 보통 창") : I18n.T("모니터 전체 · 작업 표시줄 바로 내림 (기본)");

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT pt, int flags);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);

        /// <summary>지금 주 모니터 (Screen 캐시를 거치지 않고 바로 읽음: 해상도가 막 바뀌어도 정확)</summary>
        public static Rectangle Monitor(bool work = false)
        {
            var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (GetMonitorInfo(MonitorFromPoint(new POINT(), 1), ref mi))
            {
                var r = work ? mi.rcWork : mi.rcMonitor;
                return Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
            }
            return work ? Screen.PrimaryScreen.WorkingArea : Screen.PrimaryScreen.Bounds;
        }

        [ComImport, Guid("602D4995-B13A-429b-A66E-1935E44F4317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ITaskbarList2
        {
            void HrInit(); void AddTab(IntPtr h); void DeleteTab(IntPtr h); void ActivateTab(IntPtr h); void SetActiveAlt(IntPtr h);
            void MarkFullscreenWindow(IntPtr h, [MarshalAs(UnmanagedType.Bool)] bool full);
        }
        [ComImport, Guid("56FDF344-FD6D-11d0-958A-006097C9A090")] class TaskbarList { }
        static ITaskbarList2 _tb;
        /// <summary>작업 표시줄에 "전체 화면 창"이라고 바로 알림 (자동 감지를 기다리지 않음)</summary>
        static void MarkFull(IntPtr h, bool full)
        {
            try { if (_tb == null) { _tb = (ITaskbarList2)new TaskbarList(); _tb.HrInit(); } _tb.MarkFullscreenWindow(h, full); } catch { }
        }

        /// <summary>창 모드대로 창을 놓음. 돌려주는 값 = 창이 차지한 영역</summary>
        public static Rectangle Apply(Form f)
        {
            var m = Mode;
            Rectangle r;
            switch (m)
            {
                case "window":
                    var w = Monitor(true);
                    r = f.FormBorderStyle == FormBorderStyle.Sizable && f.Bounds.Width > 200 && w.IntersectsWith(f.Bounds) ? f.Bounds
                        : new Rectangle(w.X + w.Width / 10, w.Y + w.Height / 10, w.Width * 8 / 10, w.Height * 8 / 10);
                    f.FormBorderStyle = FormBorderStyle.Sizable; f.TopMost = false; f.ShowInTaskbar = true;
                    break;
                case "focus":
                    r = Monitor(true);
                    f.FormBorderStyle = FormBorderStyle.None; f.TopMost = false; f.ShowInTaskbar = true;
                    break;
                case "fullscreen":
                    r = Monitor();
                    f.FormBorderStyle = FormBorderStyle.None; f.ShowInTaskbar = false; f.TopMost = true;
                    break;
                default:
                    r = Monitor();
                    f.FormBorderStyle = FormBorderStyle.None; f.ShowInTaskbar = false; f.TopMost = false;
                    break;
            }
            if (f.WindowState != FormWindowState.Normal) f.WindowState = FormWindowState.Normal;
            if (f.Bounds != r) f.Bounds = r;
            if (f.IsHandleCreated) MarkFull(f.Handle, m == "borderless" || m == "fullscreen");
            return r;
        }
    }
}
