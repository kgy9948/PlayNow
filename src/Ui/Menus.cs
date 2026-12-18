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
        /// <summary>스트리밍 연결 끊기 (확인 후). 게임 · 앱은 PC 에서 그대로</summary>
        public static void Disconnect(PadForm host)
        {
            if (!Hub.RemoteNow.Active) { host.Toast(T("원격 연결 없음")); return; }
            Confirm(host, T("스트리밍 연결을 끊을까요?"), I18n.F("{0} 의 연결된 기기에서 스트리밍이 끝납니다. 게임 · 앱은 PC 에서 그대로 실행됩니다.", Hub.RemoteNow.Host), T("연결 끊기"),
                () => System.Threading.Tasks.Task.Run(() => { var e = GameWatch.Disconnect(); Hub.Post(() => host.Toast(e ?? T("스트리밍 연결을 끊었습니다"))); }));
        }

        /// <param name="fromHome">홈 첫 화면의 B: 맨 위에 '계속' · '데스크톱으로' (B 한 번에 홈이 바로 닫히지 않게)</param>
        public static void Power(PadForm host, bool fromHome = false)
        {
            string warn = Hub.RemoteNow.Active ? T("원격 플레이 중입니다. 끄거나 잠자기하면 원격으로 다시 켤 수 없을 수 있습니다 (Wake-on-LAN 이 없으면).") : null;
            var sheet = new Sheet(fromHome ? T("메뉴") : T("전원"), warn);
            if (fromHome)
                sheet.Add(T("계속"), null, Style.ICheck, T("이 화면에 그대로"))
                     .Add(T("데스크톱으로"), Ui.HideHome, Style.IDisplay, T("홈을 숨김 · 가이드 버튼으로 다시 열기"));
            if (Hub.RemoteNow.Active) sheet.Add(T("스트리밍 연결 끊기"), () => Disconnect(host), Style.IRemote, Hub.RemoteNow.Host);
            host.PushLayer(sheet
                .Add(T("잠금"), () => SystemCtl.Power("lock"), Style.ILock)
                // 런처(전체 화면 홈) · 프로그램(트레이의 PlayNow): 모두 한 번 더 확인
                .Add(T("런처만 닫기"), () => Confirm(host, T("런처만 닫을까요?"), T("PlayNow 는 계속 실행됩니다 (컨트롤러 · 가이드 버튼 · 트레이). 가이드 버튼이나 트레이로 다시 열 수 있습니다."), T("닫기"), Ui.CloseLauncher), Style.IClose, T("PlayNow 는 계속 실행"))
                .Add(T("런처 + 프로그램 닫기"), () => Confirm(host, T("PlayNow 를 완전히 닫을까요?"), T("런처와 PlayNow 프로그램을 모두 닫습니다. 바꾼 해상도는 원래대로 돌아가고, 스트리밍 중이면 연결도 끊습니다. 다시 켜려면 시작 메뉴의 PlayNow."), T("모두 닫기"), Ui.QuitAll), Style.IClose, T("완전히 종료"))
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
        // ── 가이드 버튼 충돌: 끌 수 있으면 "비활성화 할까요?" → 끄기, 못 끄면 직접 끄는 방법 ──
        public static void GuideCheck(PadForm host, bool firstRun, Action then = null)
        {
            var list = GuideConflicts.Detect();
            if (list.Count == 0)
            {
                if (!firstRun) host.Toast(T("가이드 버튼을 가로채는 프로그램이 없습니다"));
                then?.Invoke();
                return;
            }
            var s = new Sheet(T("가이드 버튼 충돌"), T("아래 프로그램이 가이드 버튼이나 패드 단축키를 먼저 가져가서 PlayNow 메뉴가 안 열리거나 두 번 열릴 수 있습니다.")) { W = 1000 };
            foreach (var c in list)
            {
                var cc = c;
                if (cc.Fix != null)
                    s.Add(cc.Name + " · " + T("비활성화 할까요?"), () => Confirm(host, I18n.F("{0}: 비활성화 할까요?", cc.Name),
                        cc.What + (cc.FixNote != null ? "\n\n" + cc.FixNote : ""), T("비활성화"), () =>
                        {
                            host.Toast(T("바꾸는 중…"));
                            System.Threading.Tasks.Task.Run(cc.Fix).ContinueWith(t => host.BeginInvoke(new Action(() =>
                            {
                                if (t.Result == null) host.Toast(I18n.F("{0}: 껐습니다", cc.Name));
                                else Confirm(host, I18n.F("{0}: 끄지 못했습니다", cc.Name), t.Result + "\n\n" + cc.How, T("확인"), null, false);
                            })));
                        }, false), Style.ICheck, cc.What);
                else
                    s.Add(cc.Name + " · " + T("직접 꺼 주세요"), () => Confirm(host, cc.Name, cc.What + "\n\n" + cc.How, T("확인"), null, false), Style.IInfo, cc.What);
            }
            s.Add(firstRun ? T("나중에 (설정 › 컨트롤러에서 다시 검사)") : T("닫기"), then, Style.IClose);
            host.PushLayer(s);
        }

        /// <summary>처음 켰을 때 한 번: 기기 권한 안내 → 가이드 버튼 충돌 검사</summary>
        // ── 처음 설정 (마법사): 처음 켤 때 한 번 (setup.v2 가 없을 때). 설정 › 일반 › '처음 설정 다시' 로 언제든 ──
        //  ① 모양 ② 시작 ③ 원격 ④ 컨트롤러 ⑤ 홈 ⑥ 실험실 ⑦ 끝. 기본값은 그대로 — 아무것도 바꾸지 않고 넘기면 동작이 바뀌지 않음
        public const int FirstRunSteps = 7;
        public static void FirstRun(PadForm host, bool again = false)
        {
            if (!again && Kit.GetBool("setup.v2", false)) return;
            Kit.Set("setup.v2", true);   // 중간에 닫아도 '본 것'
            FirstRunStep(host, 0);
        }

        /// <summary>실험실 이름 (앞의 🧪 그림 문자는 홈 글꼴에 없어 네모로 보이므로 뺌)</summary>
        static string LabName(Labs.Lab l) => T(l.Name).Replace("🧪", "").Trim();
        static string StepName(int i) => new[] { T("모양"), T("시작"), T("원격"), T("컨트롤러"), T("홈"), T("실험실"), T("끝") }[i];

        /// <summary>마법사 한 단계 (개발용 화면 찍기에서도 씀)</summary>
        public static void FirstRunStep(PadForm h, int i)
        {
            i = Math.Max(0, Math.Min(FirstRunSteps - 1, i));
            string title = I18n.F("처음 설정 {0}/{1} · {2}", i + 1, FirstRunSteps, StepName(i));
            string desc;
            var s = new Sheet(title) { W = 1120 };
            s.List.RowH = 80;
            switch (i)
            {
                case 0:
                    desc = T("홈 모양과 언어를 고릅니다. ◀▶ 로 바꾸고, 바로 적용됩니다.");
                    s.Keep(new Opt { Glyph = Style.ITheme, Label = T("홈 스타일"), Sub = T("다크 · 라이트 · 크로스 · 메트로 · 하이브리드 · 컴팩트 · 스포트라이트"), Value = () => HomeThemeName(CurrentHomeTheme()),
                        Change = d => { int k = Array.IndexOf(HomeThemes, CurrentHomeTheme()); SetHomeTheme(HomeThemes[(k + d + HomeThemes.Length) % HomeThemes.Length]); Ui.Restyle(); } });
                    s.Keep(new Opt { Label = T("다크 · 라이트"), Sub = T("자동 = Windows 를 따라감 (심플 다크 · 심플 라이트)"), Value = () => ThemeName(Kit.Get("theme", "auto")),
                        Change = d => { var ch = new[] { "auto", "light", "dark" }; int k = Array.IndexOf(ch, Kit.Get("theme", "auto")); Kit.Set("theme", ch[(k + d + 3) % 3]); Kit.ApplyTheme(); Ui.Restyle(); } });
                    s.Keep(new Opt { Glyph = Style.ILang, Label = T("언어 · Language"), Value = () => LangName(Kit.Get("lang", "auto")),
                        Change = d => { var ch = new[] { "auto", "ko", "en" }; int k = Array.IndexOf(ch, Kit.Get("lang", "auto")); Kit.Set("lang", ch[(k + d + 3) % 3]); I18n.Init(Kit.Get("lang", "auto")); Ui.Restyle(); s.Close(); FirstRunStep(h, 0); } });
                    break;
                case 1:
                    desc = T("Windows 가 켜질 때 PlayNow 를 어떻게 띄울지. 관리자 권한이 필요한 방식은 고를 때 확인 창(UAC)이 뜹니다.");
                    s.Keep(new Opt { Glyph = Style.IPower, Label = T("Windows 가 켜지면"), Sub = T("실행 안 함 · 자동 실행 · 관리자 권한 · 서비스(잠금 화면에서도)"), Value = () => Boot.ModeName(LogonRemote.Read().BootMode), Run = () => StartupModes(h) });
                    s.Keep(new Opt { Glyph = Style.ILock, Label = T("재부팅 후 잠금 화면에서도 원격 접속"), Sub = T("PlayNow Host 서비스 자동 시작 + PlayNow 서비스. 바꿀 것이 있을 때만 확인 창"),
                        Value = () => { var st = LogonRemote.Read(); return st.NeedsFix ? T("켜짐 · 고칠 것 있음") : OnOff(st.On); }, Change = d => ToggleLogon(h), Run = () => ToggleLogon(h) });
                    s.Keep(new Opt { Glyph = Style.IInfo, Label = T("시작 설정 점검"), Value = () => { var x = Boot.LastHealth; return x == null ? T("확인 중…") : x.Broken ? I18n.F("⚠ 문제 {0}개", x.Problems.Count) : T("정상"); }, Run = () => BootHealth(h) });
                    Boot.CheckAsync();
                    break;
                case 2:
                    desc = T("폰 · 태블릿에서 이 PC 를 스트리밍할 때. 새로 짝지은 기기는 '보기만' 권한으로 시작합니다.");
                    s.Keep(new Opt { Glyph = Style.IPlay, Label = "PlayNow Host", Sub = T("PlayNow 와 짝을 이루는 스트리밍 서버 · 설치는 PC 설정 창에서"),
                        Value = () => { var ph = Remote.HostInfo(); return ph.dir.Length == 0 ? T("설치 안 됨") : !ph.running ? T("설치됨 · 꺼짐") : T("켜짐"); },
                        Run = () => { if (Remote.HostInfo().dir.Length == 0) { Ui.HideHome(); Ui.ShowSettingsWindow(); } } });
                    s.Keep(new Opt { Glyph = Style.IKeyboard, Label = T("기기 연결 (PIN)"), Show = () => Remote.HostInfo().dir.Length > 0, Run = HostLink.AskPin });
                    s.Keep(new Opt { Glyph = Style.ISettings, Label = T("기기 권한"), Sub = T("기기마다 입력 · 클립보드 · 파일 · 실행 권한"), Show = () => Remote.HostInfo().running, Run = () => DevicePerms(h) });
                    s.Keep(new Opt { Label = T("원격이 연결되면 홈 열기"), Sub = T("Sunshine · Apollo(Artemis) · Parsec 연결 + 컨트롤러가 있으면"), Value = () => OnOff(Hub.AutoHome), Change = d => Hub.AutoHome = !Hub.AutoHome, Run = () => Hub.AutoHome = !Hub.AutoHome });
                    s.Keep(new Opt { Glyph = Style.IGlobe, Label = T("UPnP 로 공유기 포트 자동 열기"), Sub = T("밖에서 연결 · 기본 꺼짐 · 켤 때 경고"), Show = () => Upnp.On != null, Value = () => OnOff(Upnp.On == true), Change = d => ToggleUpnp(h), Run = () => ToggleUpnp(h) });
                    break;
                case 3:
                    desc = T("패드로 데스크톱 · 키보드 · 마우스 게임을 다룰지. 가이드 버튼 · Back + Start = 메뉴, Back + Y = 화상 키보드.");
                    s.Keep(new Opt { Glyph = Style.IMouse, Label = T("데스크톱 마우스 모드"), Sub = T("게임이 앞에 없으면 스틱 = 마우스, A = 클릭"), Value = () => OnOff(Mapper.DesktopOn), Change = d => Mapper.DesktopOn = !Mapper.DesktopOn, Run = () => Mapper.DesktopOn = !Mapper.DesktopOn });
                    s.Keep(new Opt { Glyph = Style.IGame, Label = T("게임 프로필 키 맵핑"), Sub = T("패드를 지원하지 않는 게임용"), Value = () => OnOff(Mapper.GamesOn), Change = d => Mapper.GamesOn = !Mapper.GamesOn, Run = () => Mapper.GamesOn = !Mapper.GamesOn });
                    s.Keep(new Opt { Label = T("가이드 버튼 쓰기"), Sub = T("Steam 이 가이드 버튼을 가져가면 끄고 Back + Start 를 쓰세요"), Value = () => OnOff(Hub.GuideButton), Change = d => Hub.GuideButton = !Hub.GuideButton, Run = () => Hub.GuideButton = !Hub.GuideButton });
                    s.Keep(new Opt { Label = T("진동"), Value = () => OnOff(Hub.RumbleOn), Change = d => Hub.RumbleOn = !Hub.RumbleOn, Run = () => Hub.RumbleOn = !Hub.RumbleOn });
                    s.Keep(new Opt { Glyph = Style.IInfo, Label = T("가이드 버튼 충돌 검사"), Sub = T("Steam · Xbox Game Bar 등 가이드 버튼 · 단축키를 가로채는 프로그램"), Run = () => GuideCheck(h, false) });
                    s.Keep(new Opt { Glyph = Style.IMouse, Label = T("키 맵핑"), Sub = T("데스크톱 마우스 모드 · 게임별 키보드 · 마우스"), Run = () => Profiles(h) });
                    break;
                case 4:
                    desc = T("홈의 소리 · 움직임. 설정 › 일반에서 언제든 바꿀 수 있습니다.");
                    s.Keep(new Opt { Label = T("홈 배경 음악"), Sub = T("홈이 보이는 동안 잔잔한 음악 (게임을 열거나 홈을 닫으면 천천히 멈춤)"), Value = () => OnOff(HomeMusic.On), Change = d => HomeMusic.On = !HomeMusic.On, Run = () => HomeMusic.On = !HomeMusic.On });
                    s.Keep(new Opt { Label = T("음악"), Value = () => HomeMusic.Name(HomeMusic.Track), Change = d => { int k = Array.IndexOf(HomeMusic.Tracks, HomeMusic.Track); HomeMusic.Track = HomeMusic.Tracks[((k < 0 ? 0 : k) + d + HomeMusic.Tracks.Length) % HomeMusic.Tracks.Length]; } });
                    s.Keep(new Opt { Label = T("음악 크기"), Level = () => HomeMusic.Volume, Value = () => HomeMusic.Volume + "%", Change = d => HomeMusic.Volume = Math.Max(5, Math.Min(100, HomeMusic.Volume + d * 5)) });
                    s.Keep(new Opt { Label = T("효과음"), Value = () => OnOff(Sfx.On), Change = d => Sfx.On = !Sfx.On, Run = () => Sfx.On = !Sfx.On });
                    s.Keep(new Opt { Label = T("부팅 애니메이션"), Value = () => OnOff(Style.BootAnim), Change = d => Style.BootAnim = !Style.BootAnim, Run = () => Style.BootAnim = !Style.BootAnim });
                    s.Keep(new Opt { Glyph = Style.IMouse, Label = T("홈에서 마우스 커서 숨기기"), Value = () => OnOff(HomeForm.HideCursor), Change = d => HomeForm.HideCursor = !HomeForm.HideCursor, Run = () => HomeForm.HideCursor = !HomeForm.HideCursor });
                    break;
                case 5:
                    desc = T("모두 기본 꺼짐. Windows 설정을 바꾸는 것은 켤 때 무엇을 바꾸는지 · 생길 수 있는 문제 · 되돌리는 법을 보여 주고 확인을 받습니다.");
                    foreach (var lb in Labs.All)
                    {
                        var l = lb;
                        Action flip = () => { if (!Labs.On(l.Id) && l.Risky) Confirm(h, T(l.Name), Labs.WarnText(l), T("이해했고 켭니다"), () => Labs.Set(l.Id, true)); else Labs.Set(l.Id, !Labs.On(l.Id)); };
                        s.Keep(new Opt { Label = LabName(l), Sub = T(l.Desc), Value = () => OnOff(Labs.On(l.Id)), Change = d => flip(), Run = flip });
                    }
                    break;
                default:
                    desc = T("설정 › 일반 › '처음 설정 다시' 로 언제든 다시 볼 수 있습니다. 바꾼 것은 설정에서 하나씩 바꿀 수 있습니다.");
                    s.Keep(new Opt { Glyph = Style.ITheme, Label = T("홈 스타일"), Value = () => HomeThemeName(CurrentHomeTheme()), Run = () => { } });
                    s.Keep(new Opt { Glyph = Style.ILang, Label = T("언어 · Language"), Value = () => LangName(Kit.Get("lang", "auto")), Run = () => { } });
                    s.Keep(new Opt { Glyph = Style.IPower, Label = T("Windows 가 켜지면"), Value = () => Boot.ModeName(LogonRemote.Read().BootMode), Run = () => { } });
                    s.Keep(new Opt { Glyph = Style.IMouse, Label = T("데스크톱 마우스 모드"), Value = () => OnOff(Mapper.DesktopOn), Run = () => { } });
                    s.Keep(new Opt { Label = T("홈 배경 음악"), Value = () => OnOff(HomeMusic.On), Run = () => { } });
                    s.Keep(new Opt { Label = T("실험실"), Value = () => I18n.F("{0}개 켜짐", Labs.All.Count(x => Labs.On(x.Id))), Run = () => { } });
                    break;
            }
            s.Desc = desc;
            if (i < FirstRunSteps - 1) s.Add(T("다음") + " : " + StepName(i + 1), () => FirstRunStep(h, i + 1), Style.IRight);
            else s.Add(T("시작하기"), () => h.Toast(T("준비 끝 — 가이드 버튼 · Back + Start = 메뉴")), Style.ICheck);
            if (i > 0) s.Add(T("이전"), () => FirstRunStep(h, i - 1), Style.ILeft);
            if (i < FirstRunSteps - 1) s.Add(T("건너뛰기 (처음 설정 끝내기)"), null, Style.IClose, T("지금까지 바꾼 것만 남고 나머지는 기본값"));
            h.PushLayer(s);
        }

        // ── 기기 권한 ──
        static HostLink.ClientState _cl; static DateTime _clT = DateTime.MinValue;
        static HostLink.ClientState Clients(bool fresh = false)
        {
            if (fresh || (DateTime.Now - _clT).TotalSeconds > 4) { _cl = HostLink.Clients(); _clT = DateTime.Now; }
            return _cl;
        }
        static string PermSummary(uint p, uint all) =>
            (p & all) == all ? T("모든 권한") : (p & 0x1F1F00) == 0 ? T("보기만") : I18n.F("{0}개 허용", HostLink.PermBits.Count(b => (p & b.bit) != 0));

        public static void DevicePerms(PadForm host)
        {
            var st = Clients(true);
            if (st == null) { host.Toast(T("PlayNow Host 0.1.5 이상이 켜져 있어야 합니다")); return; }
            var s = new Sheet(T("기기 권한"), T("짝지은 기기를 골라 권한을 바꿉니다. 바꾸면 연결 중인 기기에도 바로 적용됩니다.")) { W = 940 };
            if (st.Clients.Count == 0) s.Add(T("짝지은 기기가 없습니다"), null, Style.IInfo);
            foreach (var c in st.Clients) { var cc = c; s.Sub(cc.Name, () => DevicePerm(host, cc.Uuid), Style.IRemote, PermSummary(cc.Perm, st.All)); }
            s.Keep(new Opt { Label = T("새 기기에 모든 권한"), Value = () => OnOff(Clients()?.NewFull == true), Change = d => ToggleNewFull(host) });
            host.PushLayer(s);
        }

        static void DevicePerm(PadForm host, string uuid)
        {
            HostLink.Client Me() => Clients()?.Clients.FirstOrDefault(x => x.Uuid == uuid);
            var c = Me();
            if (c == null) return;
            var s = new Sheet(c.Name, T("켜고 끌 권한을 고르세요 (좌우 · A)")) { W = 900 };
            void Set(uint p) { var r = HostLink.SetPerm(uuid, p); if (r == null) host.Toast(T("바꾸지 못했습니다")); else { _cl = r; _clT = DateTime.Now; } }
            s.Keep(new Opt { Glyph = Style.ICheck, Label = T("모든 권한 주기"), Run = () => Set(Clients()?.All ?? 0x071F1F00) });
            s.Keep(new Opt { Glyph = Style.IRefresh, Label = T("보기만 (기본)"), Run = () => Set(HostLink.PermDefault) });
            foreach (var b in HostLink.PermBits)
            {
                var bb = b;
                s.Keep(new Opt { Label = T(bb.ko), Value = () => OnOff(((Me()?.Perm ?? 0) & bb.bit) != 0),
                    Change = d => { var m = Me(); if (m != null) Set(m.Perm ^ bb.bit); },
                    Run = () => { var m = Me(); if (m != null) Set(m.Perm ^ bb.bit); } });
            }
            s.Add(T("짝 끊기 (이 기기 삭제)"), () => Confirm(host, T("이 기기와 짝을 끊을까요?"), T("다시 쓰려면 PIN 으로 다시 연결해야 합니다."), T("짝 끊기"),
                () => { var r = HostLink.Unpair(uuid); if (r != null) { _cl = r; _clT = DateTime.Now; host.Toast(T("짝을 끊었습니다")); } }), Style.IClose, null, true);
            host.PushLayer(s);
        }

        /// <summary>켜기: 경고 → 확인 문구를 직접 입력해야 켜짐. 끄기: 바로</summary>
        public static void ToggleNewFull(PadForm host)
        {
            var st = Clients(true);
            if (st == null) { host.Toast(T("PlayNow Host 0.1.5 이상이 켜져 있어야 합니다")); return; }
            if (st.NewFull) { _cl = HostLink.SetNewFull(false) ?? st; _clT = DateTime.Now; host.Toast(T("새 기기는 '보기만' 권한으로 시작합니다")); return; }
            string phrase = T("모든 권한에 동의합니다");
            Confirm(host, T("새 기기에 모든 권한을 줄까요?"),
                T("앞으로 PIN 으로 짝지은 기기는 이 PC 를 완전히 제어합니다: 키보드 · 마우스 · 컨트롤러 입력, 클립보드 읽기 · 쓰기, 파일 올리기 · 받기, PC 명령 실행, 앱 실행 · 끝내기. PIN 을 아는 사람이 짝지으면 이 PC 를 마음대로 쓸 수 있습니다. 믿을 수 있는 내 기기만 짝지으세요.")
                + "\n\n" + I18n.F("켜려면 다음 문구를 그대로 입력하세요: {0}", phrase),
                T("확인 문구 입력"), () => Prompt(host, T("확인 문구"), phrase, "", t =>
                {
                    if ((t ?? "").Trim() != phrase) { host.Toast(T("문구가 맞지 않아 켜지 않았습니다")); return; }
                    var r = HostLink.SetNewFull(true);
                    if (r == null) host.Toast(T("바꾸지 못했습니다"));
                    else { _cl = r; _clT = DateTime.Now; host.Toast(T("새 기기에 모든 권한: 켬")); }
                }));
        }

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
                new Opt { Label = T("주사율"), Sub = T("지금 해상도에서 고를 수 있는 화면 주사율 (프레임)"), Show = () => Display.Rates().Count > 1,
                    Value = () => Display.Current.Hz + " Hz",
                    Change = d => { var rs = Display.Rates(); var c = Display.Current; int i = rs.IndexOf(c.Hz); i = Math.Max(0, Math.Min(rs.Count - 1, (i < 0 ? 0 : i) - d)); if (rs[i] == c.Hz) return;
                        var err = Display.Set(new Display.Mode { W = c.W, H = c.H, Hz = rs[i] }); if (err != null) h.Toast(err); } },
                new Opt { Glyph = Style.IDisplay, Label = T("화면 배율"), Sub = T("Windows 배율 · 바로 적용 · PlayNow 화면도 같이 커지고 작아짐"), Show = () => Display.Scale() != null,
                    Value = () => { var sc = Display.Scale(); return sc == null ? "" : sc.Value.cur + "%" + (sc.Value.cur == sc.Value.rec ? "  " + T("(권장)") : ""); },
                    Change = d => { var sc = Display.Scale(); if (sc == null) return; var st = sc.Value.steps; int i = Math.Max(0, Math.Min(st.Count - 1, st.IndexOf(sc.Value.cur) + d)); if (st[i] == sc.Value.cur) return;
                        var err = Display.SetScale(st[i]); if (err != null) h.Toast(err); else h.BeginInvoke(new Action(() => { System.Threading.Thread.Sleep(300); Ui.Restyle(); })); } },
                new Opt { Label = T("PlayNow 화면 크기"), Sub = T("자동 = Windows 배율을 따라감"),
                    Value = () => { int p = (int)Kit.GetNum("ui.scale", 0); return p == 0 ? I18n.F("자동 ({0}%)", (int)Math.Round(Display.UiScale() * 100)) : p + "%"; },
                    Change = d => { int[] ch = { 0, 70, 80, 90, 100, 110, 125, 150, 175, 200 }; int i = Array.IndexOf(ch, (int)Kit.GetNum("ui.scale", 0)); i = Math.Max(0, Math.Min(ch.Length - 1, (i < 0 ? 0 : i) + d));
                        if (ch[i] == 0) Kit.Set("ui.scale", (string)null); else Kit.Set("ui.scale", ch[i]); Ui.Restyle(); } },
                new Opt { Glyph = Style.IMouse, Label = T("홈에서 마우스 커서 숨기기"), Sub = T("움직이면 잠깐 보였다가 3초 뒤 다시 숨김"), Value = () => OnOff(HomeForm.HideCursor), Change = d => { HomeForm.HideCursor = !HomeForm.HideCursor; } },
                new Opt { Glyph = Style.IRefresh, Label = T("원래 해상도로"), Sub = T("Windows 설정에 저장된 해상도"), Show = () => Display.Changed, Run = () => { Display.Restore(); Ui.Restyle(); } },
                new Opt { Label = T("연결이 끊기면 해상도 원래대로"), Sub = T("기본 켜짐 · 다시 연결해서 이어 하면 스트리밍 해상도로 다시 맞춤"), Value = () => OnOff(Display.RestoreAfterRemote), Change = d => Display.RestoreAfterRemote = !Display.RestoreAfterRemote },
                BrightOpt(),
            }},
            // 창 모드: 화면 설정에서 따로 — 모드마다 한 줄, 설명은 줄 아래에 다 보임
            new Category { Name = T("창 모드"), Glyph = Style.IDisplay, Build = h => WinMode.Modes.Select(m => new Opt
            {
                Label = WinMode.Name(m), Sub = WinMode.Desc(m),
                Value = () => WinMode.Mode == m ? T("✓ 사용 중") : "",
                Run = () => { WinMode.Mode = m; if (Ui.HomeVisible) Ui.Home.Refit(true); h.Toast(I18n.F("창 모드: {0}", WinMode.Name(m))); },
            }).ToList() },
            new Category { Name = T("소리"), Glyph = Style.IVolume, Build = h => new List<Opt> { VolumeOpt(), MuteOpt() } },
            new Category { Name = T("컨트롤러"), Glyph = Style.IGame, Build = h => new List<Opt>
            {
                new Opt { Glyph = Style.IGame, Label = T("연결된 컨트롤러"), Value = () => Hub.Pads == 0 ? T("없음") : I18n.F("{0}개 · 배터리 {1}", Hub.Pads, BatteryText(Hub.Battery)) },
                new Opt { Glyph = Style.IMouse, Label = T("키 맵핑"), Sub = T("데스크톱 마우스 모드 · 게임별 키보드 · 마우스"), Run = () => Profiles(h) },
                new Opt { Label = T("데스크톱 마우스 모드"), Sub = T("게임이 앞에 없으면 스틱 = 마우스, A = 클릭"), Value = () => OnOff(Mapper.DesktopOn), Change = d => Mapper.DesktopOn = !Mapper.DesktopOn },
                new Opt { Glyph = Style.IInfo, Label = T("가이드 버튼 충돌 검사"), Sub = T("Steam · Xbox Game Bar 등 가이드 버튼 · 단축키를 가로채는 프로그램"), Run = () => GuideCheck(h, false) },
                new Opt { Label = T("게임 프로필 키 맵핑"), Value = () => OnOff(Mapper.GamesOn), Change = d => Mapper.GamesOn = !Mapper.GamesOn },
                new Opt { Label = T("마우스 빠르기"), Level = () => (int)((Mapper.Speed - 200) / 38), Value = () => ((int)Mapper.Speed).ToString(), Change = d => Mapper.Speed = Math.Max(200, Math.Min(4000, Mapper.Speed + d * 100)) },
                new Opt { Label = T("스크롤 빠르기"), Level = () => (int)(Mapper.ScrollSpeed * 2.5), Value = () => ((int)Mapper.ScrollSpeed).ToString(), Change = d => Mapper.ScrollSpeed = Math.Max(2, Math.Min(40, Mapper.ScrollSpeed + d)) },
                new Opt { Label = T("데드존"), Level = () => (int)(Mapper.Deadzone * 250), Value = () => ((int)Math.Round(Mapper.Deadzone * 100)) + "%", Change = d => Mapper.Deadzone = Math.Max(0.05, Math.Min(0.4, Mapper.Deadzone + d * 0.01)) },
                new Opt { Label = T("가이드 버튼 쓰기"), Sub = T("Steam 이 가이드 버튼을 가져가면 끄고 Back + Start 를 쓰세요"), Value = () => OnOff(Hub.GuideButton), Change = d => Hub.GuideButton = !Hub.GuideButton },
                new Opt { Label = T("진동"), Value = () => OnOff(Hub.RumbleOn), Change = d => Hub.RumbleOn = !Hub.RumbleOn },
                Opt.H(T("단축 조합")),
                new Opt { Label = T("가이드 짧게 · Back + Start"), Value = () => T("가이드 메뉴"), Run = () => { } },
                new Opt { Label = T("가이드 꾹 (0.8초)"), Value = () => T("홈"), Run = () => { } },
                new Opt { Label = "Back + Y", Value = () => T("화상 키보드"), Run = () => { } },
            }},
            new Category { Name = T("게임 목록"), Glyph = Style.ILibrary, Build = h => new[] {
                new Opt { Glyph = Style.IGame, Label = T("게임이 끝나면"), Sub = T("기억하기 = 게임을 연 곳 (PlayNow 홈 · Steam) 으로"),
                    Value = () => GameWatch.Name(GameWatch.Action),
                    Change = d => { int i = Array.IndexOf(GameWatch.Actions, GameWatch.Action); GameWatch.Action = GameWatch.Actions[(i + d + GameWatch.Actions.Length) % GameWatch.Actions.Length]; } },
                Opt.H(T("목록에 보일 스토어")) }.Concat(Stores.All.Select(st => new Opt
            {
                Label = st.name, Value = () => OnOff(Stores.On(st.id)), Change = d => { Stores.Set(st.id, !Stores.On(st.id)); Library.All(true); },
            })).ToList() },
            new Category { Name = T("키보드"), Glyph = Style.IKeyboard, Build = h => new List<Opt>
            {
                new Opt { Glyph = Style.ILang, Label = T("처음 언어"), Value = () => Kit.Get("osk.lang", I18n.En ? "en" : "ko") == "ko" ? "한국어" : "English", Change = d => Kit.Set("osk.lang", Kit.Get("osk.lang", I18n.En ? "en" : "ko") == "ko" ? "en" : "ko") },
                new Opt { Label = T("투명도"), Level = () => (OskForm.OpacityPct - 30) * 100 / 70, Value = () => OskForm.OpacityPct + "%", Change = d => { OskForm.OpacityPct += d * 5; Ui.RefitKeyboard(); } },
                new Opt { Label = T("위치"), Sub = T("키보드에서 RS · 위쪽 막대를 끌어도 옮겨짐"), Value = () => OskForm.PositionName(OskForm.Position), Change = d => { int i = Array.IndexOf(OskForm.Positions, OskForm.Position); OskForm.Position = OskForm.Positions[(i + d + 4) % 4]; Ui.RefitKeyboard(); } },
                new Opt { Label = T("크기"), Sub = T("글자 · 키 전체 크기"), Level = () => (OskForm.SizePct - 60) * 100 / 90, Value = () => OskForm.SizePct + "%", Change = d => { OskForm.SizePct += d * 5; Ui.RefitKeyboard(); } },
                new Opt { Label = T("너비"), Level = () => (OskForm.WidthPct - 40) * 100 / 60, Value = () => OskForm.WidthPct + "%", Change = d => { OskForm.WidthPct += d * 5; Ui.RefitKeyboard(); } },
                new Opt { Label = T("높이"), Level = () => (OskForm.HeightPct - 60) * 100 / 100, Value = () => OskForm.HeightPct + "%", Change = d => { OskForm.HeightPct += d * 5; Ui.RefitKeyboard(); } },
                new Opt { Glyph = Style.IRefresh, Label = T("키보드 모양 처음대로"), Run = () => { foreach (var k in new[] { "osk.opacity", "osk.size", "osk.width", "osk.height", "osk.pos", "osk.x", "osk.y" }) Kit.Set(k, (string)null); Ui.RefitKeyboard(); h.Toast(T("처음대로 돌렸습니다")); } },
                new Opt { Glyph = Style.IKeyboard, Label = T("화상 키보드 써 보기"), Run = () => Prompt(h, T("화상 키보드 써 보기"), T("A 입력 · B 지우기 · X 띄어쓰기 · Y 대문자 · LS 한/영 · RT 확인"), "", t => h.Toast(t)) },
            }},
            new Category { Name = T("Windows"), Glyph = Style.ISettings, Build = h => new List<Opt>
            {
                Opt.H(T("전원")),
                new Opt { Glyph = Style.IPower, Label = T("전원 관리 옵션"), Value = WinSettings.PlanName, Change = d => WinSettings.NextPlan(d) },
                new Opt { Label = T("화면 끄기"), Sub = T("지금 전원 (전원 연결 · 배터리) 기준"), Value = () => WinSettings.MinText(WinSettings.ScreenOff()), Change = d => WinSettings.ScreenOff(d) },
                new Opt { Label = T("절전 모드"), Value = () => WinSettings.MinText(WinSettings.Sleep()), Change = d => WinSettings.Sleep(d) },
                new Opt { Label = T("전원 · 배터리 설정"), Value = () => "›", Run = () => WinSettings.Open("powersleep") },
                Opt.H(T("디스플레이")),
                BrightOpt(),
                new Opt { Label = T("HDR 켜기 · 끄기"), Sub = T("Win + Alt + B · HDR 모니터에서"), Run = WinSettings.ToggleHdr },
                new Opt { Label = T("야간 모드"), Value = () => "›", Run = () => WinSettings.Open("nightlight") },
                new Opt { Label = T("그래픽 · 디스플레이 설정"), Value = () => "›", Run = () => WinSettings.Open("display") },
                Opt.H(T("소리")),
                VolumeOpt(), MuteOpt(),
                new Opt { Glyph = Style.IVolume, Label = T("출력 · 입력 장치"), Value = () => "›", Run = () => WinSettings.Open("sound") },
                Opt.H(T("네트워크")),
                new Opt { Glyph = Style.IGlobe, Label = T("연결"), Value = WinSettings.NetworkText, Run = () => WinSettings.Open("network-status") },
                new Opt { Label = "Wi-Fi", Value = () => "›", Run = () => WinSettings.Open("network-wifi") },
                new Opt { Label = T("블루투스 · 장치"), Value = () => "›", Run = () => WinSettings.Open("bluetooth") },
                Opt.H(T("시스템")),
                new Opt { Label = T("어두운 모드"), Value = () => OnOff(WinSettings.DarkMode), Change = d => WinSettings.DarkMode = !WinSettings.DarkMode },
                new Opt { Label = T("투명 효과"), Value = () => OnOff(WinSettings.Transparency), Change = d => WinSettings.Transparency = !WinSettings.Transparency },
                new Opt { Label = T("게임 모드"), Value = () => OnOff(WinSettings.GameMode), Change = d => WinSettings.GameMode = !WinSettings.GameMode },
                new Opt { Label = T("알림 배너"), Sub = T("끄면 게임 중에 알림이 뜨지 않습니다"), Value = () => OnOff(WinSettings.Notifications), Change = d => WinSettings.Notifications = !WinSettings.Notifications },
                new Opt { Glyph = Style.IUpdate, Label = T("Windows 업데이트"), Value = () => "›", Run = () => WinSettings.Open("windowsupdate") },
                new Opt { Label = T("저장 공간"), Value = () => "›", Run = () => WinSettings.Open("storagesense") },
                new Opt { Label = T("앱"), Value = () => "›", Run = () => WinSettings.Open("appsfeatures") },
                new Opt { Glyph = Style.IInfo, Label = T("PC 정보"), Value = () => Environment.MachineName, Run = () => WinSettings.Open("about") },
            }},
            new Category { Name = T("원격"), Glyph = Style.IRemote, Build = h => RemoteOpts(h) },
            new Category { Name = T("성능 · 호환"), Glyph = Style.IStar, Build = h => TuneOpts(h) },
            new Category { Name = T("실험실"), Glyph = Style.IStar, Build = h => new[] { new Opt { Label = T("⚠ 주의"), Sub = T(Labs.Warning), Run = () => { } } }
                .Concat(Labs.All.Select(lb => new Opt
                {
                    Label = LabName(lb), Sub = T(lb.Desc), Value = () => OnOff(Labs.On(lb.Id)),
                    Change = d =>
                    {
                        if (!Labs.On(lb.Id) && lb.Risky) Confirm(h, T(lb.Name), Labs.WarnText(lb), T("이해했고 켭니다"), () => Labs.Set(lb.Id, true));
                        else Labs.Set(lb.Id, !Labs.On(lb.Id));
                    },
                })).Concat(new[] { new Opt { Glyph = Style.IRefresh, Label = T("모두 되돌리기"), Sub = T("실험실이 바꿔 둔 Windows 설정을 원래 값으로 돌리고, 시스템을 건드리는 실험 기능을 끔"), Run = () => Confirm(h, T("모두 되돌리기"), T("실험실이 바꿔 둔 Windows 설정을 원래 값으로 돌리고, 시스템을 건드리는 실험 기능을 끕니다."), T("되돌리기"), Labs.RestoreAll) } }).ToList() },
            new Category { Name = T("일반"), Glyph = Style.ISettings, Build = h => new List<Opt>
            {
                new Opt { Glyph = Style.ITheme, Label = T("테마"), Sub = T("다크 · 라이트 · 크로스 · 메트로 · 하이브리드 · 컴팩트 · 스포트라이트"), Value = () => HomeThemeName(CurrentHomeTheme()), Change = d => { int i = Array.IndexOf(HomeThemes, CurrentHomeTheme()); SetHomeTheme(HomeThemes[(i + d + HomeThemes.Length) % HomeThemes.Length]); Ui.Restyle(); } },
                new Opt { Label = T("다크 · 라이트"), Sub = T("크로스 · 메트로 · 하이브리드 · 컴팩트에도 적용"), Value = () => ThemeName(Kit.Get("theme", "auto")), Change = d => { var ch = new[] { "auto", "light", "dark" }; int i = Array.IndexOf(ch, Kit.Get("theme", "auto")); Kit.Set("theme", ch[(i + d + 3) % 3]); Kit.ApplyTheme(); Ui.Restyle(); } },
                new Opt { Label = T("부팅 애니메이션"), Sub = T("홈을 처음 열 때 테마별 애니메이션"), Value = () => OnOff(Style.BootAnim), Change = d => Style.BootAnim = !Style.BootAnim },
                new Opt { Label = T("부팅 애니메이션 미리 보기"), Run = () => BootIntro.Play(true) },
                new Opt { Label = T("화면 프레임"), Sub = T("자동 = 모니터 주사율(60 · 120 · 144Hz)에 맞춤. 노트북 배터리를 아끼려면 30 · 60"), Value = () => Pacer.Cap == 0 ? T("자동") + (Pacer.Fps > 0 ? " (" + Pacer.Fps + " fps)" : "") : Pacer.Cap + " fps", Change = d => { var ch = new[] { 0, 30, 60, 90, 120 }; int i = Math.Max(0, Array.IndexOf(ch, Pacer.Cap)); Pacer.Cap = ch[(i + d + ch.Length) % ch.Length]; } },
                new Opt { Label = T("애니메이션 줄이기"), Sub = T("화면 전환 · 스크롤 · 패널이 움직이지 않고 바로 바뀜"), Value = () => OnOff(Pacer.Reduce), Change = d => Pacer.Reduce = !Pacer.Reduce },
                new Opt { Label = T("효과음"), Sub = T("메뉴 이동 · 선택 · 실행 · 부팅 (테마마다 다른 소리)"), Value = () => OnOff(Sfx.On), Change = d => Sfx.On = !Sfx.On },
                new Opt { Label = T("효과음 크기"), Level = () => Sfx.Volume, Value = () => Sfx.Volume + "%", Change = d => { Sfx.Volume = Math.Max(10, Math.Min(100, Sfx.Volume + d * 10)); Sfx.Play("select"); } },
                new Opt { Label = T("홈 배경 음악"), Sub = T("홈이 보이는 동안 잔잔한 음악 (게임을 열거나 홈을 닫으면 천천히 멈춤)"), Value = () => OnOff(HomeMusic.On), Change = d => HomeMusic.On = !HomeMusic.On },
                new Opt { Label = T("음악"), Value = () => HomeMusic.Name(HomeMusic.Track), Change = d => { int i = Array.IndexOf(HomeMusic.Tracks, HomeMusic.Track); HomeMusic.Track = HomeMusic.Tracks[((i < 0 ? 0 : i) + d + HomeMusic.Tracks.Length) % HomeMusic.Tracks.Length]; } },
                new Opt { Label = T("음악 크기"), Level = () => HomeMusic.Volume, Value = () => HomeMusic.Volume + "%", Change = d => HomeMusic.Volume = Math.Max(5, Math.Min(100, HomeMusic.Volume + d * 5)) },
                new Opt { Glyph = Style.ILang, Label = T("언어 · Language"), Value = () => LangName(Kit.Get("lang", "auto")), Change = d => { var ch = new[] { "auto", "ko", "en" }; int i = Array.IndexOf(ch, Kit.Get("lang", "auto")); Kit.Set("lang", ch[(i + d + 3) % 3]); I18n.Init(Kit.Get("lang", "auto")); Ui.Restyle(); } },
                new Opt { Glyph = Style.IPower, Label = T("Windows 가 켜지면"), Sub = T("실행 안 함 · 자동 실행 · 관리자 권한 · 서비스(잠금 화면에서도). 관리자 권한은 확인 창이 뜹니다"), Value = () => Boot.ModeName(Boot.Mode), Run = () => StartupModes(h) },
                new Opt { Glyph = Style.IRestart, Label = T("처음 설정 다시"), Sub = T("모양 · 시작 · 원격 · 컨트롤러 · 홈 · 실험실을 차례로"), Run = () => FirstRun(h, true) },
                new Opt { Glyph = Style.ISettings, Label = T("PC 설정 창 열기"), Sub = T("게임 추가 · 키 맵핑을 마우스로"), Run = () => { Ui.HideHome(); Ui.ShowSettingsWindow(); } },
                new Opt { Glyph = Style.IClose, Label = T("PlayNow 끝내기"), Danger = true, Run = () => Confirm(h, T("PlayNow 를 끝낼까요?"), T("홈 · 가이드 · 화상 키보드 · 키 맵핑이 모두 멈춥니다."), T("끝내기"), Ui.Quit) },
            }.Concat(StartOpts(h)).ToList() },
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
                new Opt { Glyph = Style.IStar, Label = Extreme.On ? T("극한 성능 되돌리기") : T("극한 성능 프리셋"), Danger = !Extreme.On,
                    Sub = Extreme.On ? T("극한 성능으로 바꾸기 전 설정으로") : T("지연 · 응답 · 화면 전환 최우선. 전기 · 발열 · 화질 · 안정성을 희생합니다"),
                    Run = () =>
                    {
                        if (Extreme.On) Confirm(h, T("극한 성능을 되돌릴까요?"), T("바꾸기 전 설정으로 돌아갑니다. 관리자 확인 창이 한 번 뜨고, PlayNow Host 가 다시 시작됩니다."), T("되돌리기"),
                            () => System.Threading.Tasks.Task.Run(() => { var e = Extreme.Undo(); Hub.Post(() => h.Toast(e ?? T("되돌렸습니다"))); }), false);
                        else Confirm(h, T("⚠ 극한 성능 프리셋"), Extreme.Warning, T("위험을 알고 적용"),
                            () => System.Threading.Tasks.Task.Run(() => { var e = Extreme.Apply(); Hub.Post(() => h.Toast(e ?? T("극한 성능을 적용했습니다"))); }), true);
                    } },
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
                new Opt { Glyph = Style.IClose, Label = T("스트리밍 연결 끊기"), Sub = T("연결된 기기의 스트리밍을 끝냄 · 게임은 PC 에서 그대로"), Show = () => Hub.RemoteNow.Active, Run = () => Disconnect(h) },
                new Opt { Glyph = Style.IKeyboard, Label = T("기기 연결 (PIN)"), Sub = T("PlayNow for Android 에 보이는 4자리 숫자"), Show = () => Remote.HostInfo().dir.Length > 0, Run = HostLink.AskPin },
                new Opt { Glyph = Style.ISettings, Label = T("기기 권한"), Sub = T("짝지은 기기마다 입력 · 클립보드 · 파일 · 실행 권한 (웹 관리 화면 대신)"), Show = () => Remote.HostInfo().running, Run = () => DevicePerms(h) },
                new Opt { Label = T("새 기기에 모든 권한"), Sub = T("새로 짝지은 기기가 PC 를 바로 완전히 제어 · 켜기 전에 확인"), Show = () => Remote.HostInfo().running,
                    Value = () => { var c = Clients(); return c == null ? T("Host 0.1.5 이상 필요") : OnOff(c.NewFull); },
                    Change = d => ToggleNewFull(h) },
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
            l.AddRange(LogonOpts(h));
            l.AddRange(UpnpOpts(h));
            l.AddRange(P2pUi.Opts(h));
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

        // ── 재부팅 후 잠금 화면에서도 원격 ──
        static List<Opt> LogonOpts(PadForm h)
        {
            LogonRemote.Read();
            return new List<Opt>
            {
                Opt.H(T("재부팅 후 · 잠금 화면")),
                new Opt { Glyph = Style.ILock, Label = T("재부팅 후 잠금 화면에서도 원격 접속 켜기"), Sub = T("PlayNow Host 서비스 자동 시작 + PlayNow 서비스(잠금 화면 패드 조작). 바꿀 것이 있을 때만 관리자 확인 창"),
                    Value = () => { var st = LogonRemote.Read(); return st.NeedsFix ? T("켜짐 · 고칠 것 있음") : OnOff(st.On); }, Change = d => ToggleLogon(h) },
                new Opt { Label = T("PlayNow Host 서비스"), Sub = T("설치 · 시작 유형 · 실행"), Value = () => LogonRemote.HostText(LogonRemote.Read()), Run = () => { } },
                new Opt { Label = T("PlayNow 실행 방식"), Value = () => Boot.ModeName(LogonRemote.Read().BootMode), Run = () => StartupModes(h) },
                new Opt { Label = T("잠금 화면에서"), Sub = T("스트리밍 = Host 서비스 자동 시작 · 패드 조작 = PlayNow 실행 방식 '서비스'"), Value = () => LogonRemote.LogonText(LogonRemote.Read()), Run = () => { } },
            };
        }
        static void ToggleLogon(PadForm h)
        {
            var st = LogonRemote.Read(true);
            void Go(bool on) => System.Threading.Tasks.Task.Run(() => { var e = LogonRemote.Set(on); Hub.Post(() => h.Toast(e ?? (on ? T("재부팅 후 잠금 화면에서도 원격 접속: 켬") : T("재부팅 후 잠금 화면 원격: 끔")))); });
            if (st.On && !st.NeedsFix)
                Confirm(h, T("잠금 화면 원격을 끌까요?"), T("PlayNow 실행 방식을 '로그인하면 자동 실행' 으로 돌립니다 (잠금 화면 패드 조작 꺼짐). PlayNow Host 서비스는 그대로 둡니다. 관리자 확인 창이 뜹니다."), T("끄기"), () => Go(false), false);
            else
                Confirm(h, T("재부팅 후 잠금 화면에서도 원격 접속"),
                    (st.HostInstalled ? T("PlayNow Host 서비스를 '자동' 시작으로 두고 켭니다 (부팅하면 로그인 전부터 스트리밍). ") : T("PlayNow Host 가 없어 잠금 화면 스트리밍은 Host 를 설치한 뒤에 됩니다. "))
                    + T("PlayNow 실행 방식을 '서비스' 로 바꿔 잠금 화면 · UAC 창에서도 패드로 마우스 · 화상 키보드를 씁니다. 짝지은 기기만 연결할 수 있는 것은 그대로입니다. 관리자 확인 창이 뜹니다."),
                    T("켜기"), () => Go(true), false);
        }

        // ── UPnP ──
        static List<Opt> UpnpOpts(PadForm h)
        {
            if (Upnp.Last == null || (DateTime.Now - Upnp.Last.At).TotalMinutes > 2) Upnp.Refresh();
            return new List<Opt>
            {
                Opt.H(T("밖에서 연결 (UPnP)")),
                new Opt { Glyph = Style.IGlobe, Label = T("UPnP 로 공유기 포트 자동 열기"), Sub = T("PlayNow Host 가 공유기에 스트리밍 포트를 열어 밖에서도 연결 · 기본 꺼짐 · 켤 때 경고"), Show = () => Upnp.On != null,
                    Value = () => OnOff(Upnp.On == true), Change = d => ToggleUpnp(h) },
                new Opt { Label = T("공유기"), Sub = T("공유기에 열린 Host 포트 · 바깥 IP (읽기만) · A = 다시 확인"), Value = () => Upnp.StatusText(Upnp.Last), Run = () => UpnpPorts(h) },
            };
        }
        static void ToggleUpnp(PadForm h)
        {
            bool on = Upnp.On != true;
            void Go() => System.Threading.Tasks.Task.Run(() => { var e = Upnp.Set(on); Hub.Post(() => { h.Toast(e ?? (on ? T("UPnP 켬 — PlayNow Host 를 다시 시작했습니다") : T("UPnP 끔 — 열어 둔 포트를 닫습니다"))); Upnp.Refresh(); }); });
            if (on) Confirm(h, T("⚠ UPnP 로 포트를 열까요?"), T(Upnp.Warning), T("위험을 알고 켜기"), Go, true);
            else Confirm(h, T("UPnP 를 끌까요?"), T("PlayNow Host 를 다시 시작하며 공유기에 열어 둔 포트를 닫습니다 (지금 스트리밍이 끊김). 관리자 확인 창이 뜹니다."), T("끄기"), Go, false);
        }
        static void UpnpPorts(PadForm h)
        {
            var st = Upnp.Last;
            var s = new Sheet(T("공유기 (UPnP)"), Upnp.StatusText(st)) { W = 980 };
            if (st != null) foreach (var p in st.Ports) s.Add(p, null, Style.IGlobe);
            s.Add(T("다시 확인"), () => { Upnp.Refresh(); h.Toast(T("공유기 확인 중…")); }, Style.IRefresh);
            h.PushLayer(s);
        }

        // ── 시작 상태 (서비스 · 작업 · 자동 실행 점검 · 복구) ──
        static List<Opt> StartOpts(PadForm h)
        {
            Boot.CheckAsync();
            return new List<Opt>
            {
                Opt.H(T("시작 상태")),
                new Opt { Glyph = Style.IInfo, Label = T("시작 설정 점검"), Sub = T("서비스 · 관리자 작업 · 자동 실행이 지금 PlayNow 를 가리키는지"),
                    Value = () => { var x = Boot.LastHealth; return x == null ? T("확인 중…") : x.Broken ? I18n.F("⚠ 문제 {0}개", x.Problems.Count) : T("정상"); }, Run = () => BootHealth(h) },
                new Opt { Glyph = Style.IRefresh, Label = T("시작 설정 복구"), Sub = T("지금 PlayNow 로 서비스 · 작업 · 자동 실행을 다시 등록 (관리자 확인 창)"), Show = () => Boot.LastHealth?.Broken == true, Run = () => RepairBoot(h) },
            };
        }
        public static void BootHealth(PadForm h)
        {
            var x = Boot.LastHealth;
            if (x == null) { Boot.CheckAsync(); h.Toast(T("확인 중…")); return; }
            var desc = x.Broken ? string.Join("\n", x.Problems.Select(p => "⚠ " + p)) : T("문제 없음");
            if (x.Notes.Count > 0) desc += "\n" + string.Join("\n", x.Notes.Select(n => "ⓘ " + n));
            var s = new Sheet(T("시작 상태"), desc) { W = 1100 };
            s.Add(T("PlayNow 실행 방식"), null, Style.IPower, Boot.ModeName(x.Mode));
            if (x.SvcInstalled) s.Add(T("PlayNow 서비스"), null, Style.ILock, x.SvcExe + "  ·  " + (x.SvcExeExists ? "v" + x.SvcVersion : T("파일 없음")) + "  ·  " + (x.SvcRunning ? T("실행 중") : T("멈춤")));
            if (x.Task) s.Add(T("관리자 자동 실행 작업"), null, Style.ISettings, x.TaskExe + (x.TaskExeExists ? "" : "  ·  " + T("파일 없음")));
            s.Add(T("자동 실행 (로그인)"), null, Style.IPlay, x.Run ? x.RunExe + (x.RunExeExists ? "" : "  ·  " + T("파일 없음")) : T("없음"));
            s.Add(T("PlayNow Host 서비스"), null, Style.IRemote, LogonRemote.HostText(LogonRemote.Read()));
            s.Add(T("지금 PlayNow"), null, Style.IInfo, Kit.ExePath + "  ·  v" + x.MyVersion);
            if (x.Broken) s.Add(T("복구 (관리자 확인 창)"), () => RepairBoot(h), Style.IRefresh);
            s.Add(T("다시 점검"), () => { Boot.CheckAsync(); h.Toast(T("확인 중…")); }, Style.IRefresh);
            h.PushLayer(s);
        }
        static void RepairBoot(PadForm h)
        {
            Confirm(h, T("시작 설정을 복구할까요?"), T("지금 실행한 PlayNow 로 서비스 · 관리자 작업 · 자동 실행을 다시 등록합니다 (방식은 그대로). 관리자 확인 창이 뜹니다."), T("복구"),
                () => System.Threading.Tasks.Task.Run(() => { var e = Boot.Repair(); Hub.Post(() => h.Toast(e ?? T("시작 설정을 복구했습니다"))); }), false);
        }

        public static readonly string[] HomeThemes = { "dark", "light", "auto", "cross", "metro", "hybrid", "compact", "spotlight" };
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
                case "spotlight": return T("스포트라이트");
                default: return ThemeName(k);
            }
        }
        public static string ThemeName(string k) => k == "light" ? T("심플 라이트") : k == "dark" ? T("심플 다크") : T("자동 (Windows 따라감)");
        public static string LangName(string k) => k == "ko" ? "한국어" : k == "en" ? "English" : T("자동");
        public static string BatteryText(int b) => b < 0 ? T("유선 · 모름") : new[] { T("비었음"), T("낮음"), T("보통"), T("가득") }[Math.Max(0, Math.Min(3, b))];
    }
}
