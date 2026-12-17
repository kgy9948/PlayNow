// 홈 · 가이드가 함께 쓰는 메뉴: 전원 · 열린 창 · 해상도 · 소리 · 키 맵핑 · 글 입력 · 설정 항목
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using NowKit;

namespace PlayNow
{
    public static class Menus
    {
        static string T(string s) => I18n.T(s);
        static string OnOff(bool b) => b ? T("켜짐") : T("꺼짐");

        public static void Confirm(PadForm host, string title, string desc, string yes, Action ok, bool danger = true)
        {
            host.PushLayer(new Sheet(title, desc) { W = 760 }.Add(yes, ok, danger ? Style.ICheck : null, null, danger).Add(T("취소"), null, Style.IClose));
        }

        // ── 전원 ──
        public static void Power(PadForm host)
        {
            string warn = Hub.RemoteNow.Active ? T("원격 플레이 중입니다. 끄거나 잠자기하면 원격으로 다시 켤 수 없을 수 있습니다 (Wake-on-LAN 이 없으면).") : null;
            host.PushLayer(new Sheet(T("전원"), warn)
                .Add(T("잠금"), () => SystemCtl.Power("lock"), Style.ILock)
                // 런처(전체 화면 홈) · 프로그램(트레이의 PlayNow): 모두 한 번 더 확인
                .Add(T("런처만 닫기"), () => Confirm(host, T("런처만 닫을까요?"), T("PlayNow 는 계속 실행됩니다 (컨트롤러 · 가이드 버튼 · 트레이). 가이드 버튼이나 트레이로 다시 열 수 있습니다."), T("닫기"), Ui.CloseLauncher), Style.IClose, T("PlayNow 는 계속 실행"))
                .Add(T("런처 + 프로그램 닫기"), () => Confirm(host, T("PlayNow 를 완전히 닫을까요?"), T("런처와 PlayNow 프로그램을 모두 닫습니다. 바꾼 해상도는 원래대로 돌아갑니다. 다시 켜려면 시작 메뉴의 PlayNow."), T("모두 닫기"), Ui.QuitAll), Style.IClose, T("완전히 종료"))
                .Add(T("런처 다시 시작"), () => Confirm(host, T("런처를 다시 시작할까요?"), T("홈 화면을 닫았다가 새로 엽니다."), T("다시 시작"), Ui.RestartLauncher), Style.IRestart)
                .Add(T("런처 + 프로그램 다시 시작"), () => Confirm(host, T("PlayNow 를 다시 시작할까요?"), T("PlayNow 프로그램을 끝냈다가 다시 켜고 홈을 엽니다 (몇 초 걸림)."), T("다시 시작"), Ui.RestartAll), Style.IRestart)
                .Add(T("잠자기"), () => Confirm(host, T("잠자기"), warn, T("잠자기"), () => SystemCtl.Power("sleep")), Style.ISleep)
                .Add(T("로그아웃"), () => Confirm(host, T("로그아웃할까요?"), T("저장하지 않은 작업이 사라질 수 있습니다."), T("로그아웃"), () => SystemCtl.Power("signout")), Style.ISignOut)
                .Add(T("PC 다시 시작"), () => Confirm(host, T("PC 를 다시 시작할까요?"), warn ?? T("저장하지 않은 작업이 사라질 수 있습니다."), T("다시 시작"), () => SystemCtl.Power("restart")), Style.IRestart)
                .Add(T("컴퓨터 종료"), () => Confirm(host, T("컴퓨터를 끌까요?"), warn ?? T("저장하지 않은 작업이 사라질 수 있습니다."), T("끄기"), () => SystemCtl.Power("shutdown")), Style.IPower, null, true));
        }

        // ── 열린 창 ──
        public static void Windows(PadForm host, Action afterSwitch = null)
        {
            var wins = SystemCtl.Windows();
            var s = new Sheet(T("열린 창"), wins.Count == 0 ? T("열린 창이 없습니다.") : T("A 로 고르면 전환 · 닫기 · 키 맵핑을 고릅니다.")) { W = 980 };
            foreach (var w in wins.Take(30))
            {
                var win = w;
                s.Sub(win.Title, () => WindowActions(host, win, afterSwitch), Style.IWindow, win.Exe);
            }
            host.PushLayer(s);
        }
        static void WindowActions(PadForm host, SystemCtl.Win w, Action afterSwitch)
        {
            host.PushLayer(new Sheet(w.Title, w.Exe) { W = 860 }
                .Add(T("이 창으로 전환"), () => { afterSwitch?.Invoke(); SystemCtl.Front(w.H); }, Style.IWindow)
                .Sub(T("키 맵핑 (이 프로그램)"), () => Mapping(host, w.Exe), Style.IGame)
                .Sub(T("홈 게임 목록에 추가"), () => { try { using (var p = System.Diagnostics.Process.GetProcessById(w.Pid)) Library.AddManual(w.Title.Length > 40 ? w.Exe : w.Title, p.MainModule.FileName); host.Toast(T("게임 목록에 추가했습니다")); } catch (Exception ex) { host.Toast(ex.Message); } }, Style.IAdd)
                .Add(T("닫기"), () => SystemCtl.Close(w.H), Style.IClose)
                .Add(T("강제로 끝내기"), () => Confirm(host, T("강제로 끝낼까요?"), T("저장하지 않은 진행이 사라집니다."), T("끝내기"), () => host.Toast(SystemCtl.Kill(w.Pid) ? T("끝냈습니다") : T("끝내지 못했습니다 (관리자 권한이 필요할 수 있음)"))), Style.IClose, null, true));
        }

        // ── 해상도 ──
        public static void Resolution(PadForm host)
        {
            var cur = Display.Current;
            var modes = Display.Modes();
            var s = new Sheet(T("해상도"), I18n.F("지금 {0}. 원격 기기 화면과 같게 맞추면 글자가 선명하고 지연이 줄어듭니다.", cur)) { W = 980 };
            if (Display.Changed) s.Add(T("원래대로"), () => { Display.Restore(); host.Toast(T("원래 해상도로 돌렸습니다")); Ui.Restyle(); }, Style.IRefresh, T("Windows 설정에 저장된 해상도"));
            foreach (var h in Display.Handhelds)
            {
                var m = Display.Best(h.w, h.h, cur.Hz);
                if (m == null || m.Value.W != h.w || m.Value.H != h.h) continue;
                var mm = m.Value;
                s.Add(mm.ToString(), () => Apply(host, mm), Style.IGame, I18n.En ? h.en : h.ko);
            }
            foreach (var m in modes.GroupBy(x => (x.W, x.H)).Select(x => x.OrderBy(y => Math.Abs(y.Hz - cur.Hz)).First()).Take(14))
            {
                var mm = m;
                s.Add(mm.ToString() + (mm.W == cur.W && mm.H == cur.H ? "  ✓" : ""), () => Apply(host, mm), Style.IDisplay, Display.DeviceHint(mm.W, mm.H));
            }
            host.PushLayer(s);
        }
        static void Apply(PadForm host, Display.Mode m)
        {
            var err = Display.Set(m);
            if (err != null) { host.Toast(err); return; }
            Ui.Restyle();
            host.Toast(I18n.F("{0} 로 바꿨습니다", m));
        }

        // ── 소리 ──
        public static Opt VolumeOpt() => new Opt
        {
            Glyph = Style.IVolume, Label = T("볼륨"), Show = () => SystemCtl.Volume >= 0,
            Level = () => SystemCtl.Muted ? 0 : SystemCtl.Volume, Value = () => SystemCtl.Muted ? T("음소거") : SystemCtl.Volume.ToString(),
            Change = d => { SystemCtl.Volume = SystemCtl.Volume + d * 5; },
        };
        public static Opt MuteOpt() => new Opt { Glyph = Style.IMute, Label = T("음소거"), Value = () => OnOff(SystemCtl.Muted), Change = d => SystemCtl.Muted = !SystemCtl.Muted, Show = () => SystemCtl.Volume >= 0 };
        static int _bright = -2;
        public static Opt BrightOpt() => new Opt
        {
            Glyph = Style.IBright, Label = T("밝기"), Show = () => (_bright == -2 ? (_bright = SystemCtl.Brightness) : _bright) >= 0,
            Level = () => Math.Max(0, _bright), Change = d => { _bright = Math.Max(0, Math.Min(100, _bright + d * 10)); int v = _bright; Task.Run(() => SystemCtl.Brightness = v); },
        };
        public static void Sound(PadForm host)
        {
            var s = new Sheet(T("소리")) { W = 900 };
            s.Keep(VolumeOpt()).Keep(MuteOpt());
            host.PushLayer(s);
        }

        // ── 키 맵핑 ──
        public static string ProfileName(string p) => p == Mapper.Desktop ? T("데스크톱 (게임이 앞에 없을 때)") : p;

        public static void Profiles(PadForm host)
        {
            var s = new Sheet(T("키 맵핑"), T("데스크톱 = 게임이 앞에 없을 때 패드로 마우스 · 키보드. 게임 프로필 = 그 프로그램이 앞에 있을 때만 (패드를 지원하지 않는 게임용).")) { W = 980 };
            s.Sub(ProfileName(Mapper.Desktop), () => Mapping(host, Mapper.Desktop), Style.IMouse, OnOff(Mapper.DesktopOn));
            foreach (var p in Mapper.Profiles) { var pp = p; s.Sub(pp, () => Mapping(host, pp), Style.IGame, T("게임 프로필")); }
            s.Sub(T("열린 창에서 새 프로필"), () => Windows(host), Style.IAdd, T("창을 고른 뒤 '키 맵핑'"));
            s.Sub(T("게임 목록에서 새 프로필"), () => PickGame(host), Style.IAdd);
            host.PushLayer(s);
        }
        static void PickGame(PadForm host)
        {
            var s = new Sheet(T("게임 고르기")) { W = 900 };
            foreach (var g in Library.Visible().Take(40))
            {
                var gg = g;
                s.Add(gg.Name, () =>
                {
                    var exe = Library.GuessExe(gg);
                    if (exe == null) { host.Toast(T("실행 파일을 찾지 못했습니다. 게임을 켠 뒤 '열린 창'에서 만드세요.")); return; }
                    Mapping(host, exe);
                }, Style.IGame, gg.Source);
            }
            host.PushLayer(s);
        }

        public static void Mapping(PadForm host, string profile)
        {
            if (string.IsNullOrEmpty(profile)) return;
            if (profile != Mapper.Desktop) Mapper.AddProfile(profile);
            var s = new Sheet(I18n.F("키 맵핑 · {0}", ProfileName(profile)), profile == Mapper.Desktop ? null : T("이 프로그램이 앞에 있을 때만 동작합니다. 패드 입력은 게임에도 그대로 가므로, 게임이 패드를 지원하면 '없음'으로 두세요.")) { W = 1100 };
            s.List.RowH = 72;
            if (profile == Mapper.Desktop) s.Keep(new Opt { Glyph = Style.IMouse, Label = T("데스크톱 마우스 모드"), Value = () => OnOff(Mapper.DesktopOn), Change = d => Mapper.DesktopOn = !Mapper.DesktopOn });
            string RoleName(string r) => r == "mouse" ? T("마우스") : r == "scroll" ? T("스크롤") : r == "arrows" ? T("방향키") : r == "wasd" ? "WASD" : T("없음");
            foreach (var left in new[] { true, false })
            {
                bool l = left;
                s.Keep(new Opt
                {
                    Label = l ? T("왼쪽 스틱") : T("오른쪽 스틱"), Value = () => RoleName(Mapper.Stick(profile, l)),
                    Change = d => { int i = Array.IndexOf(Mapper.StickRoles, Mapper.Stick(profile, l)); Mapper.SetStick(profile, l, Mapper.StickRoles[(i + d + Mapper.StickRoles.Length) % Mapper.StickRoles.Length]); },
                });
            }
            foreach (var b in Mapper.Buttons)
            {
                var pad = b;
                s.Keep(new Opt { Label = PadLabel(pad), Value = () => Actions.Describe(Mapper.Binding(profile, pad)), Run = () => PickAction(host, Mapper.Binding(profile, pad), a => Mapper.SetBinding(profile, pad, a)) });
            }
            s.Keep(new Opt { Glyph = Style.IRefresh, Label = T("기본값으로"), Run = () => Confirm(host, T("이 프로필을 기본값으로 되돌릴까요?"), null, T("되돌리기"), () => Mapper.ResetProfile(profile)) });
            if (profile != Mapper.Desktop) s.Keep(new Opt { Glyph = Style.IClose, Label = T("프로필 지우기"), Danger = true, Run = () => Confirm(host, T("이 프로필을 지울까요?"), profile, T("지우기"), () => { Mapper.RemoveProfile(profile); s.Close(); }) });
            host.PushLayer(s);
        }

        public static string PadLabel(Pad p)
        {
            switch (p)
            {
                case Pad.Up: return T("방향 ↑"); case Pad.Down: return T("방향 ↓"); case Pad.Left: return T("방향 ←"); case Pad.Right: return T("방향 →");
                case Pad.Back: return T("Back (보기)"); case Pad.Start: return T("Start (메뉴)");
                case Pad.LS: return T("LS (왼쪽 스틱 누르기)"); case Pad.RS: return T("RS (오른쪽 스틱 누르기)");
            }
            return p.ToString();
        }

        static readonly string[] Common =
        {
            "none", "mouse:left", "mouse:right", "mouse:middle", "key:enter", "key:esc", "key:space", "key:tab", "key:backspace",
            "key:w", "key:a", "key:s", "key:d", "key:e", "key:q", "key:r", "key:f", "key:shift", "key:ctrl", "key:alt",
            "key:1", "key:2", "key:3", "key:4", "key:up", "key:down", "key:left", "key:right", "key:f5", "key:alt+tab", "key:alt+f4",
            "media:volup", "media:voldown", "media:mute", "media:playpause", "play:keyboard", "play:guide", "play:home",
            "system:taskview", "system:desktop", "system:screenshot",
        };
        public static void PickAction(PadForm host, string current, Action<string> pick)
        {
            var s = new Sheet(T("동작 고르기"), I18n.F("지금: {0}", Actions.Describe(current))) { W = 900 };
            s.Add(T("키 직접 입력…"), () => Prompt(host, T("키 · 단축키"), T("예: f1 · ctrl+s · shift+tab · alt+enter"), current.StartsWith("key:") ? current.Substring(4) : "", t =>
            {
                if (Keys.Combo(t) == null) { host.Toast(I18n.F("알 수 없는 키: {0}", t)); return; }
                pick("key:" + t.Trim().ToLowerInvariant());
            }), Style.IKeyboard);
            s.Add(T("글자 입력…"), () => Prompt(host, T("누를 때 입력할 글자"), null, current.StartsWith("text:") ? current.Substring(5) : "", t => { if (t.Length > 0) pick("text:" + t); }), Style.IKeyboard);
            foreach (var a in Common)
            {
                var aa = a;
                s.Add(Actions.Describe(aa), () => pick(aa), aa == current ? Style.ICheck : null, aa.StartsWith("key:") ? aa.Substring(4) : null);
            }
            host.PushLayer(s);
        }

        // ── 글 입력 (화상 키보드로) ──
        public static void Prompt(PadForm host, string title, string hint, string init, Action<string> done)
        {
            host.PushLayer(new PromptLayer(title, hint, init, done));
        }

        sealed class PromptLayer : Layer
        {
            readonly string _title, _hint; readonly Action<string> _done;
            readonly BufferSink _buf = new BufferSink();
            bool _opened;
            public PromptLayer(string title, string hint, string init, Action<string> done)
            {
                _title = title; _hint = hint; _done = done; _buf.Text.Append(init ?? "");
                _buf.Enter = () => Finish(true); _buf.Changed = () => Host?.Invalidate();
            }
            void Finish(bool ok)
            {
                Ui.Osk.Closed = null; if (Ui.Osk.Visible) Ui.Osk.CloseKb();
                Close();
                if (ok) _done(_buf.Text.ToString().Trim());
            }
            public override void Draw(Graphics g, Rectangle r)
            {
                if (!_opened) { _opened = true; Host.BeginInvoke(new Action(() => { Ui.Osk.Open(_buf); Ui.Osk.Closed = () => Finish(false); })); }
                using (var b = new SolidBrush(St.Dim)) g.FillRectangle(b, r);
                float w = Math.Min(St.P(1100), r.Width - St.P(80));
                var box = new RectangleF(r.X + (r.Width - w) / 2, r.Y + St.P(90), w, St.P(_hint == null ? 220 : 270));
                St.Fill(g, box, St.Bg2, 20);
                St.Str(g, _title, St.F(34, true), St.Text, new RectangleF(box.X + St.P(36), box.Y + St.P(24), w - St.P(72), St.P(56)));
                float y = box.Y + St.P(86);
                if (_hint != null) { St.Str(g, _hint, St.F(22), St.Sub, new RectangleF(box.X + St.P(36), y, w - St.P(72), St.P(40))); y += St.P(48); }
                var field = new RectangleF(box.X + St.P(36), y, w - St.P(72), St.P(84));
                St.Fill(g, field, St.Surface, 12); St.Stroke(g, field, St.Accent, 12, 2.5f);
                St.Str(g, _buf.Text + "▏", St.F(34), St.Text, RectangleF.Inflate(field, -St.P(20), 0));
            }
            public override void Pad(Pad b, bool repeat) { if (b == PlayNow.Pad.B && !repeat) Finish(false); }
            public override void OnClosed() { if (Ui.Osk.Visible && Ui.Osk.Internal) { Ui.Osk.Closed = null; Ui.Osk.CloseKb(); } }
        }

        // ── 설정 (홈 › 설정 탭) ──
        public sealed class Category { public string Name, Glyph; public Func<PadForm, List<Opt>> Build; }

        public static List<Category> Categories() => new List<Category>
        {
            new Category { Name = T("화면"), Glyph = Style.IDisplay, Build = h => new List<Opt>
            {
                new Opt { Glyph = Style.IDisplay, Label = T("해상도"), Value = () => Display.Current.ToString(), Run = () => Resolution(h) },
                new Opt { Glyph = Style.IRefresh, Label = T("원래 해상도로"), Sub = T("Windows 설정에 저장된 해상도"), Show = () => Display.Changed, Run = () => { Display.Restore(); Ui.Restyle(); } },
                new Opt { Label = T("원격이 끝나면 해상도 원래대로"), Value = () => OnOff(Display.RestoreAfterRemote), Change = d => Display.RestoreAfterRemote = !Display.RestoreAfterRemote },
                BrightOpt(),
            }},
            new Category { Name = T("소리"), Glyph = Style.IVolume, Build = h => new List<Opt> { VolumeOpt(), MuteOpt() } },
            new Category { Name = T("컨트롤러"), Glyph = Style.IGame, Build = h => new List<Opt>
            {
                new Opt { Glyph = Style.IGame, Label = T("연결된 컨트롤러"), Value = () => Hub.Pads == 0 ? T("없음") : I18n.F("{0}개 · 배터리 {1}", Hub.Pads, BatteryText(Hub.Battery)) },
                new Opt { Glyph = Style.IMouse, Label = T("키 맵핑"), Sub = T("데스크톱 마우스 모드 · 게임별 키보드 · 마우스"), Run = () => Profiles(h) },
                new Opt { Label = T("데스크톱 마우스 모드"), Sub = T("게임이 앞에 없으면 스틱 = 마우스, A = 클릭"), Value = () => OnOff(Mapper.DesktopOn), Change = d => Mapper.DesktopOn = !Mapper.DesktopOn },
                new Opt { Label = T("게임 프로필 키 맵핑"), Value = () => OnOff(Mapper.GamesOn), Change = d => Mapper.GamesOn = !Mapper.GamesOn },
                new Opt { Label = T("마우스 빠르기"), Level = () => (int)((Mapper.Speed - 200) / 38), Value = () => ((int)Mapper.Speed).ToString(), Change = d => Mapper.Speed = Math.Max(200, Math.Min(4000, Mapper.Speed + d * 100)) },
                new Opt { Label = T("스크롤 빠르기"), Level = () => (int)(Mapper.ScrollSpeed * 2.5), Value = () => ((int)Mapper.ScrollSpeed).ToString(), Change = d => Mapper.ScrollSpeed = Math.Max(2, Math.Min(40, Mapper.ScrollSpeed + d)) },
                new Opt { Label = T("데드존"), Level = () => (int)(Mapper.Deadzone * 250), Value = () => ((int)Math.Round(Mapper.Deadzone * 100)) + "%", Change = d => Mapper.Deadzone = Math.Max(0.05, Math.Min(0.4, Mapper.Deadzone + d * 0.01)) },
                new Opt { Label = T("가이드(Xbox) 버튼 쓰기"), Sub = T("Steam 이 가이드 버튼을 가져가면 끄고 Back + Start 를 쓰세요"), Value = () => OnOff(Hub.GuideButton), Change = d => Hub.GuideButton = !Hub.GuideButton },
                new Opt { Label = T("진동"), Value = () => OnOff(Hub.RumbleOn), Change = d => Hub.RumbleOn = !Hub.RumbleOn },
                Opt.H(T("단축 조합")),
                new Opt { Label = T("가이드 짧게 · Back + Start"), Value = () => T("가이드 메뉴"), Run = () => { } },
                new Opt { Label = T("가이드 꾹 (0.8초)"), Value = () => T("홈"), Run = () => { } },
                new Opt { Label = "Back + Y", Value = () => T("화상 키보드"), Run = () => { } },
            }},
            new Category { Name = T("키보드"), Glyph = Style.IKeyboard, Build = h => new List<Opt>
            {
                new Opt { Glyph = Style.ILang, Label = T("처음 언어"), Value = () => Kit.Get("osk.lang", I18n.En ? "en" : "ko") == "ko" ? "한국어" : "English", Change = d => Kit.Set("osk.lang", Kit.Get("osk.lang", I18n.En ? "en" : "ko") == "ko" ? "en" : "ko") },
                new Opt { Glyph = Style.IKeyboard, Label = T("화상 키보드 써 보기"), Run = () => Prompt(h, T("화상 키보드 써 보기"), T("A 입력 · B 지우기 · X 띄어쓰기 · Y 대문자 · LS 한/영 · RT 확인"), "", t => h.Toast(t)) },
            }},
            new Category { Name = T("원격"), Glyph = Style.IRemote, Build = h => RemoteOpts(h) },
            new Category { Name = T("성능 · 호환"), Glyph = Style.IStar, Build = h => TuneOpts(h) },
            new Category { Name = T("일반"), Glyph = Style.ISettings, Build = h => new List<Opt>
            {
                new Opt { Glyph = Style.ITheme, Label = T("테마"), Sub = T("다크 · 라이트 · 크로스 · 메트로 · 하이브리드 · 컴팩트"), Value = () => HomeThemeName(CurrentHomeTheme()), Change = d => { int i = Array.IndexOf(HomeThemes, CurrentHomeTheme()); SetHomeTheme(HomeThemes[(i + d + HomeThemes.Length) % HomeThemes.Length]); Ui.Restyle(); } },
                new Opt { Label = T("다크 · 라이트"), Sub = T("크로스 · 메트로 · 하이브리드 · 컴팩트에도 적용"), Value = () => ThemeName(Kit.Get("theme", "auto")), Change = d => { var ch = new[] { "auto", "light", "dark" }; int i = Array.IndexOf(ch, Kit.Get("theme", "auto")); Kit.Set("theme", ch[(i + d + 3) % 3]); Kit.ApplyTheme(); Ui.Restyle(); } },
                new Opt { Label = T("부팅 애니메이션"), Sub = T("홈을 처음 열 때 테마별 애니메이션"), Value = () => OnOff(Style.BootAnim), Change = d => Style.BootAnim = !Style.BootAnim },
                new Opt { Label = T("부팅 애니메이션 미리 보기"), Run = () => BootIntro.Play(true) },
                new Opt { Label = T("효과음"), Sub = T("메뉴 이동 · 선택 · 실행 · 부팅 (테마마다 다른 소리)"), Value = () => OnOff(Sfx.On), Change = d => Sfx.On = !Sfx.On },
                new Opt { Label = T("효과음 크기"), Level = () => Sfx.Volume, Value = () => Sfx.Volume + "%", Change = d => { Sfx.Volume = Math.Max(10, Math.Min(100, Sfx.Volume + d * 10)); Sfx.Play("select"); } },
                new Opt { Glyph = Style.ILang, Label = T("언어 · Language"), Value = () => LangName(Kit.Get("lang", "auto")), Change = d => { var ch = new[] { "auto", "ko", "en" }; int i = Array.IndexOf(ch, Kit.Get("lang", "auto")); Kit.Set("lang", ch[(i + d + 3) % 3]); I18n.Init(Kit.Get("lang", "auto")); Ui.Restyle(); } },
                new Opt { Glyph = Style.IPower, Label = T("Windows 가 켜지면"), Sub = T("실행 안 함 · 자동 실행 · 관리자 권한 · 서비스(잠금 화면에서도). 관리자 권한은 확인 창이 뜹니다"), Value = () => Boot.ModeName(Boot.Mode), Run = () => StartupModes(h) },
                new Opt { Glyph = Style.ISettings, Label = T("PC 설정 창 열기"), Sub = T("게임 추가 · 키 맵핑을 마우스로"), Run = () => { Ui.HideHome(); Ui.ShowSettingsWindow(); } },
                new Opt { Glyph = Style.IClose, Label = T("PlayNow 끝내기"), Danger = true, Run = () => Confirm(h, T("PlayNow 를 끝낼까요?"), T("홈 · 가이드 · 화상 키보드 · 키 맵핑이 모두 멈춥니다."), T("끝내기"), Ui.Quit) },
            }},
            new Category { Name = T("정보"), Glyph = Style.IInfo, Build = h => new List<Opt>
            {
                new Opt { Glyph = Style.IInfo, Label = "PlayNow", Value = () => "v" + Kit.Version, Run = () => { } },
                new Opt { Label = T("만든 곳"), Value = () => "NAMU.LABS · MIT", Run = () => { } },
                new Opt { Glyph = Style.IGlobe, Label = T("웹사이트"), Value = () => "kgy9948.github.io/PlayNow", Run = () => { Ui.HideHome(); Kit.Open("https://kgy9948.github.io/PlayNow/"); } },
            }},
        };

        static void StartupModes(PadForm h)
        {
            var cur = Boot.Mode;
            var sh = new Sheet(T("Windows 가 켜지면"), T("서비스 방식은 로그인 전 잠금 화면 · UAC 확인 창에서도 패드로 마우스와 화상 키보드(PIN 입력)를 씁니다.")) { W = 900 };
            foreach (var m in Boot.Modes)
            {
                var mm = m;
                sh.Add((mm == cur ? "● " : "") + Boot.ModeName(mm), () =>
                {
                    if (mm == cur) return;
                    h.Toast(T("바꾸는 중…"));
                    var err = Boot.SetMode(mm);
                    h.Toast(err ?? I18n.F("{0} 로 바꿨습니다", Boot.ModeName(mm)));
                }, mm == "service" ? Style.ILock : mm == "admin" ? Style.ISettings : mm == "logon" ? Style.IPlay : Style.IClose, Boot.ModeDesc(mm));
            }
            h.PushLayer(sh);
        }

        static List<Opt> TuneOpts(PadForm h)
        {
            var l = new List<Opt>
            {
                new Opt { Glyph = Style.ICheck, Label = T("권장 최적화 한 번에 켜기"), Sub = T("전원 · 게임 녹화 · 게임 모드 · 네트워크 · 작업 우선순위. 일부는 관리자 확인 창이 뜹니다"),
                    Run = () => Confirm(h, T("권장 최적화를 켤까요?"), T("바꾸기 전 값을 저장해 두고, 끄면 되돌립니다."), T("켜기"), () =>
                    {
                        var errs = Tune.Recommended.Select(id => Tune.Set(id, true)).Where(x => x != null).Distinct().ToList();
                        h.Toast(errs.Count == 0 ? T("켰습니다") : errs[0]);
                    }, false) },
                Opt.H(T("하나씩")),
            };
            foreach (var it in Tune.All())
            {
                var item = it;
                l.Add(new Opt
                {
                    Label = item.Name, Sub = item.Desc + (item.Admin ? "  · " + T("관리자") : "") + (item.Reboot ? "  · " + T("다시 시작 필요") : ""),
                    Value = () => { try { return OnOff(item.IsOn()); } catch { return "-"; } },
                    Change = d => { bool on; try { on = item.IsOn(); } catch { on = false; } var err = Tune.Set(item.Id, !on); if (err != null) h.Toast(err); },
                });
            }
            l.Add(Opt.H(T("게임 호환")));
            l.Add(new Opt
            {
                Label = T("게임 호환 모드"), Sub = T("PlayNow 가 게임에 끼어드는 것을 줄임: 해상도 자동 변경 · 홈 자동 열기 · 게임 중 알림 · 진동 끔"),
                Value = () => OnOff(Compat.On),
                Change = d =>
                {
                    if (Compat.On) { Compat.On = false; return; }
                    // 경고 두 번
                    Confirm(h, T("경고 1/2"), T("이 모드는 PlayNow 의 동작만 줄입니다. 게임 · 안티치트가 원격 플레이를 감지하지 못하게 숨기지는 않으며, 그런 우회는 계정 제재 · 이용 약관 위반이 될 수 있어 넣지 않았습니다."), T("계속"),
                        () => Confirm(h, T("경고 2/2"), T("켜면 원격이 연결돼도 해상도가 바뀌지 않고 콘솔 홈이 저절로 열리지 않습니다. 게임 중 알림도 보이지 않습니다. 정말 켤까요?"), T("켜기"), () => Compat.On = true));
                },
            });
            return l;
        }

        // 스트리밍 소리 상태 (Host 에 묻는 값을 잠깐 기억: 그릴 때마다 묻지 않게)
        static HostLink.AudioState _aud; static DateTime _audT = DateTime.MinValue;
        static HostLink.AudioState Aud()
        {
            if ((DateTime.Now - _audT).TotalSeconds > (_aud == null ? 15 : 4))
            {
                _audT = DateTime.Now;
                _aud = Remote.HostInfo().running ? HostLink.GetAudio() : null;
            }
            return _aud;
        }

        static List<Opt> RemoteOpts(PadForm h)
        {
            var l = new List<Opt>
            {
                new Opt { Glyph = Style.IRemote, Label = T("지금"), Value = () => Hub.RemoteNow.Active ? I18n.F("{0} 연결됨", Hub.RemoteNow.Host) : T("원격 연결 없음"), Run = () => { } },
                new Opt { Glyph = Style.IKeyboard, Label = T("기기 연결 (PIN)"), Sub = T("PlayNow for Android 에 보이는 4자리 숫자"), Show = () => Remote.HostInfo().dir.Length > 0, Run = HostLink.AskPin },
                new Opt { Label = T("PlayNow Host 다시 시작"), Show = () => Remote.HostInfo().dir.Length > 0, Run = HostLink.Restart },
                new Opt { Label = T("스트리밍 소리"), Sub = T("스트리밍할 때 소리가 나는 곳 · 스트리밍 중에도 바로 바뀜"), Show = () => Aud() != null,
                    Value = () => HostLink.AudioModeName(Aud()?.Mode ?? "phone"),
                    Change = d =>
                    {
                        var a = Aud(); if (a == null) return;
                        int i = (Array.IndexOf(HostLink.AudioModes, a.Mode) + d + HostLink.AudioModes.Length) % HostLink.AudioModes.Length;
                        string m = HostLink.AudioModes[i], dev = a.Device;
                        if (m == "pcdevice" && dev.Length == 0) { var other = a.Devices.FirstOrDefault(x => !x.def); dev = other.id ?? (a.Devices.Count > 0 ? a.Devices[0].id : ""); }
                        if (m == "pcdevice" && dev.Length == 0) m = HostLink.AudioModes[(i + d + HostLink.AudioModes.Length) % HostLink.AudioModes.Length];
                        _aud = HostLink.SetAudio(m, dev) ?? a; _audT = DateTime.Now;
                    } },
                new Opt { Label = T("PC 출력 장치"), Show = () => Aud()?.Mode == "pcdevice",
                    Value = () => { var a = Aud(); return a == null ? "" : a.NameOf(a.Device); },
                    Change = d =>
                    {
                        var a = Aud(); if (a == null || a.Devices.Count == 0) return;
                        int i = Math.Max(0, a.Devices.FindIndex(x => x.id == a.Device));
                        i = (i + d + a.Devices.Count) % a.Devices.Count;
                        _aud = HostLink.SetAudio("pcdevice", a.Devices[i].id) ?? a; _audT = DateTime.Now;
                    } },
                new Opt { Label = T("원격이 연결되면 홈 열기"), Sub = T("Sunshine · Apollo(Artemis) · Parsec 연결 + 컨트롤러가 있으면"), Value = () => OnOff(Hub.AutoHome), Change = d => Hub.AutoHome = !Hub.AutoHome },
                new Opt { Glyph = Style.IPlay, Label = "PlayNow Host", Sub = T("PlayNow 와 짝을 이루는 스트리밍 서버 · 부팅 때 서비스로"), Value = () => { var ph = Remote.HostInfo(); return ph.dir.Length == 0 ? T("설치 안 됨") : !ph.running ? T("설치됨 · 꺼짐") : ph.state == "streaming" ? T("스트리밍 중") : ph.state == "connected" ? T("기기 연결됨") : T("켜짐 · 연결 기다리는 중"); }, Run = () => { } },
            };
            var hosts = Remote.SunshineHosts().Where(x => x.name != "PlayNow Host").ToList();   // Host 에는 처음부터 PlayNow 앱이 있음
            foreach (var hh in hosts)
            {
                var host = hh;
                l.Add(new Opt
                {
                    Glyph = Style.IAdd, Label = I18n.F("{0} 에 PlayNow 앱 등록", host.name),
                    Sub = T("Moonlight · Artemis 앱 목록에 'PlayNow' — 기기 화면에 맞게 해상도를 바꾸고 바로 홈"),
                    Value = () => Remote.IsRegistered(host.dir) ? T("등록됨") : "",
                    Run = () => Confirm(h, I18n.F("{0} 에 등록할까요?", host.name), T("관리자 권한을 묻습니다. 등록 뒤 서비스를 다시 시작하므로 지금 원격 연결이 잠깐 끊길 수 있습니다."), T("등록"), () =>
                    {
                        bool ok = Kit.RelaunchElevated("--register-sunshine " + Kit.Quote(host.dir), true);
                        h.Toast(ok && Remote.IsRegistered(host.dir) ? T("등록했습니다") : T("등록하지 못했습니다"));
                    }, false),
                });
            }
            if (hosts.Count == 0) l.Add(new Opt { Label = T("Sunshine · Apollo 가 없습니다"), Sub = T("PC 에 Sunshine 또는 Apollo 를 설치하고, 기기에서 Moonlight · Artemis 로 연결하세요"), Run = () => { } });
            l.Add(new Opt { Label = "Parsec", Value = () => System.Diagnostics.Process.GetProcessesByName("parsecd").Length > 0 ? T("켜져 있음") : T("꺼져 있음"), Run = () => { } });
            return l;
        }

        public static readonly string[] HomeThemes = { "dark", "light", "auto", "cross", "metro", "hybrid", "compact" };
        public static string CurrentHomeTheme() { var k = Style.HomeKind; return k == "playnow" ? Kit.Get("theme", "auto") : k; }
        public static void SetHomeTheme(string v)
        {
            if (v == "dark" || v == "light" || v == "auto") { Style.HomeKind = "playnow"; Kit.Set("theme", v); Kit.ApplyTheme(); }
            else Style.HomeKind = v;
        }
        public static string HomeThemeName(string k)
        {
            switch (k)
            {
                case "cross": return T("크로스");
                case "metro": return T("메트로");
                case "hybrid": return T("하이브리드");
                case "compact": return T("컴팩트");
                default: return ThemeName(k);
            }
        }
        public static string ThemeName(string k) => k == "light" ? T("심플 라이트") : k == "dark" ? T("심플 다크") : T("자동 (Windows 따라감)");
        public static string LangName(string k) => k == "ko" ? "한국어" : k == "en" ? "English" : T("자동");
        public static string BatteryText(int b) => b < 0 ? T("유선 · 모름") : new[] { T("비었음"), T("낮음"), T("보통"), T("가득") }[Math.Max(0, Math.Min(3, b))];
    }
}
