// 화면 관리: 홈 · 가이드 · 화상 키보드 · 알림 영역 · 명령 처리 (모두 UI 스레드)
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    public static class Ui
    {
        static HomeForm _home; static GuideForm _guide; static OskForm _osk;
        static NotifyIcon _tray; static bool _bootWarned;
        static string T(string s) => I18n.T(s);
        public static bool Quitting;

        public static HomeForm Home => _home ?? (_home = new HomeForm());
        public static GuideForm Guide => _guide ?? (_guide = new GuideForm());
        public static OskForm Osk => _osk ?? (_osk = new OskForm());
        public static bool HomeVisible => _home != null && _home.Visible;

        public static void Init()
        {
            Hub.OnCommand = Command;
            Hub.Notice += s => { if (!Compat.Quiet) Notify(s); };
            _tray = new NotifyIcon { Text = "PlayNow", Visible = false }; NoFlicker.KeepTrayIcon(_tray);
            try { _tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { _tray.Icon = System.Drawing.SystemIcons.Application; }
            _tray.Visible = true;   // 아이콘 그림을 정한 뒤에 띄움
            BuildTray();
            _tray.DoubleClick += (s, e) => ShowSettingsWindow();
            try { var h = Guide.Handle; } catch { }   // 가이드 창은 미리 만들어 둠: 누를 때 바로 뜨게
            HostUpdate.NewVersion += r => Notify(I18n.F("PlayNow Host {0} 이 나왔습니다 — 설정 창 › PlayNow Host 에서 업데이트", r.Version));
            HostUpdate.AutoCheck();
            var pace = new Control(); var _h = pace.Handle; Pacer.Start(pace);   // 화면 주사율 프레임
            AudioOut.Watch();   // 스트림이 끝나면 PC 소리 출력 장치를 원래대로
            _tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowHome(0); };
            // 시작 설정 점검 (서비스 · 작업 · 자동 실행이 없는 파일 · 다른 버전을 가리키면 알림 → 설정에서 '복구')
            Boot.HealthChanged += () => { var h = Boot.LastHealth; if (h != null && h.Broken && !_bootWarned) { _bootWarned = true; Notify(T("시작 설정에 문제가 있습니다 — 홈 설정 › 일반 › 시작 상태 또는 설정 창에서 '복구'")); } };
            var bootT = new Timer { Interval = 4000 }; bootT.Tick += (s, e) => { bootT.Stop(); bootT.Dispose(); Boot.CheckAsync(); }; bootT.Start();
            var keep = new Timer { Interval = 20000 };
            keep.Tick += (s, e) => KeepAwake();
            keep.Start();
        }

        public static void BuildTray()
        {
            if (_tray == null) return;
            var old = _tray.ContextMenuStrip;
            var m = new ContextMenuStrip();
            m.Items.Add(I18n.T("콘솔 홈 열기"), null, (s, e) => ShowHome(0));
            m.Items.Add(I18n.T("가이드 메뉴"), null, (s, e) => ShowGuide());
            m.Items.Add(I18n.T("화상 키보드"), null, (s, e) => ShowKeyboard());
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(I18n.T("스트리밍 연결 끊기"), null, (s, e) => System.Threading.Tasks.Task.Run(() => { var err = GameWatch.Disconnect(); Notify(err ?? I18n.T("스트리밍 연결을 끊었습니다")); }));
            m.Items.Add(I18n.T("PC 설정 창"), null, (s, e) => ShowSettingsWindow());
            m.Items.Add(I18n.T("끝내기"), null, (s, e) => QuitAll());
            _tray.ContextMenuStrip = m; old?.Dispose();
        }

        public static void Command(string c)
        {
            if (Quitting) return;
            switch (c)
            {
                case "home": ShowHome(-1); break;
                case "guide": if (_guide != null && _guide.Visible) _guide.HideGuide(true); else ShowGuide(); break;
                case "keyboard": ShowKeyboard(); break;
                case "mapping":
                    bool on = !(Mapper.DesktopOn || Mapper.GamesOn);
                    Mapper.DesktopOn = on; Mapper.GamesOn = on;
                    Notify(on ? I18n.T("키 맵핑 켜짐") : I18n.T("키 맵핑 꺼짐 — 패드는 게임 · 앱에 그대로"));
                    break;
                case "hide": HideHome(); break;
                case "show": ShowSettingsWindow(); break;
                case "quit": QuitAll(); break;
            }
        }

        public static void ShowHome(int tab)
        {
            if (_guide != null && _guide.Visible) _guide.HideGuide(false);
            if (_osk != null && _osk.Visible && !_osk.Internal) _osk.CloseKb();
            bool first = _home == null || !_home.Visible;
            Home.Open(tab);
            if (first) BootIntro.Play(false);
        }
        public static void HideHome() { if (_home != null && _home.Visible) _home.Hide(); }
        public static void RefitKeyboard() { if (_osk != null && _osk.Visible) _osk.Place(); }
        public static void ShowGuide() { if (_osk != null && _osk.Visible) _osk.CloseKb(); Guide.Open(); }
        public static void ShowKeyboard()
        {
            if (_osk != null && _osk.Visible) { _osk.CloseKb(); return; }
            if (_guide != null && _guide.Visible) _guide.HideGuide(true);
            Osk.Open();
        }

        /// <summary>해상도 · 테마 · 언어가 바뀌면 화면을 다시 맞춤</summary>
        public static void Restyle()
        {
            Kit.ApplyTheme();
            if (_home != null && _home.Visible) _home.Open(-1);
            if (_guide != null && _guide.Visible) _guide.Open();
            if (_osk != null && _osk.Visible && !_osk.Internal) _osk.Open();
            BuildTray();
            MainForm.Current?.RefreshPage();
        }

        public static void Notify(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            PadForm f = _home != null && _home.Visible ? (PadForm)_home : _guide != null && _guide.Visible ? _guide : null;
            if (f != null) { f.Toast(s); return; }
            try { _tray?.ShowBalloonTip(3000, "PlayNow", s, ToolTipIcon.None); } catch { }
        }

        public static void ShowSettingsWindow()
        {
            var f = MainForm.Current; if (f == null) return;
            f.Show(); f.WindowState = FormWindowState.Normal; SystemCtl.Front(f.Handle); f.Activate();
        }

        /// <summary>PlayNow 종료: 확인 → 바꾼 해상도 되돌리고 끝냄 (보통 Windows 로)</summary>
        public static void ExitToWindows(PadForm host)
        {
            Sfx.Play("back");
            Menus.Confirm(host, I18n.T("PlayNow 를 종료하고 Windows 로 돌아갈까요?"), I18n.T("바꾼 해상도는 원래대로 돌아가고, 스트리밍 중이면 연결도 끊습니다. 다시 켜려면 시작 메뉴의 PlayNow."), I18n.T("종료"), QuitAll);
        }

        // ── 전원 메뉴: 런처(홈 · 가이드 화면) 와 프로그램(PlayNow) ──
        /// <summary>런처만 닫음: PlayNow 는 트레이에서 계속 (가이드 버튼으로 다시 열기)</summary>
        public static void CloseLauncher()
        {
            try { if (_guide != null && _guide.Visible) _guide.Hide(); } catch { }
            HideHome();
        }

        /// <summary>런처 + 프로그램: 해상도 되돌리고 끝냄</summary>
        public static void QuitAll()
        {
            try { if (Display.Changed) Display.Restore(); } catch { }
            GameWatch.Disconnect();   // PlayNow 를 끝내면 스트리밍 연결도 끊음 (원격으로 남아 있지 않게)
            Quit();
        }

        /// <summary>런처 다시 시작: 홈 창을 버리고 새로 만들어 엶</summary>
        public static void RestartLauncher()
        {
            int tab = 0;
            try { if (_guide != null && _guide.Visible) _guide.Hide(); } catch { }
            if (_home != null)
            {
                var old = _home; _home = null;
                try { old.Hide(); old.Dispose(); } catch { }
            }
            var t = new Timer { Interval = 300 };
            t.Tick += (s, e) => { t.Stop(); t.Dispose(); ShowHome(tab); };
            t.Start();
        }

        /// <summary>런처 + 프로그램 다시 시작: 이 PlayNow 가 끝난 뒤 새 PlayNow 가 홈을 열고 시작</summary>
        public static void RestartAll()
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe",
                    "/c ping -n 3 127.0.0.1 >nul & start \"\" " + Kit.Quote(Kit.ExePath) + " --home")
                { UseShellExecute = false, CreateNoWindow = true });
            }
            catch { }
            Quit();
        }

        public static void Quit()
        {
            Quitting = true;
            AudioOut.OnQuit();
            if (_tray != null) _tray.Visible = false;
            Hub.Stop();
            foreach (Form f in Application.OpenForms.Cast<Form>().ToList()) { try { f.Close(); } catch { } }
            Application.Exit();
        }

        // ── 원격 중에는 PC 가 잠들지 않게 ──
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
        public static bool KeepAwakeOn { get => Kit.GetBool("remote.awake", true); set => Kit.Set("remote.awake", value); }
        static bool _awake;
        static void KeepAwake()
        {
            bool want = KeepAwakeOn && Hub.RemoteNow.Active;
            if (want == _awake) { if (want) SetThreadExecutionState(0x80000000 | 0x1 | 0x2); return; }
            _awake = want;
            SetThreadExecutionState(want ? 0x80000000 | 0x1 | 0x2 : 0x80000000);   // ES_CONTINUOUS | SYSTEM | DISPLAY
        }

        // ── 로그인할 때 시작 (자세한 방식은 Boot) ──
        public static bool AutoRun => Boot.RunKey || Boot.TaskExists;
    }
}
