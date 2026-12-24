using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    static class Program
    {
        public static bool StartHidden;
        // 세션마다 따로: 다른 세션(다른 사용자 · 잠금 화면 쪽 프로세스)의 PlayNow 에 넘기고 조용히 끝나는 일이 없게
        static readonly string PipeName = "NAMU.LABS.PlayNow." + System.Diagnostics.Process.GetCurrentProcess().SessionId;

        [STAThread]
        static int Main(string[] args)
        {
            Kit.Meta = new AppMeta
            {
                Name = "CouchOn", OldNames = new[] { "PlayNow" }, Repo = "kgy9948/CouchOn", Brand = Style.Brand, BrandDark = Style.Brand2,
                DescKo = "원격 플레이 · 휴대용 게임기를 위한 PC 콘솔 홈 — 게임패드 메뉴 · 화상 키보드 · 키 맵핑", DescEn = "A console home for remote play and handhelds — gamepad menus, on-screen keyboard and key mapping",
                UpdateKo = "플레이 중이거나 원격으로 접속해 있다면 끝낸 뒤 업데이트하세요. 화면과 게임패드 메뉴가 잠깐 꺼집니다.",
                UpdateEn = "Finish your game or remote session first. The home screen and gamepad menus close for a moment.",
                NeedsAdmin = false, ExtraThemes = false, Cli = true, TrayArg = "--tray",
            };
            if (Updater.HandleApplyUpdate(args)) return 0;
            // 옛 이름(PlayNow.exe)으로 불렸으면 새 exe 로 (이미 설치된 Host · 예전에 등록한 작업이 부름). 서비스용 폴더에는 새 이름의 exe 가 없어 그대로 돈다
            if (Renamed.Handover(args, Kit.Meta.Name, Kit.Meta.OldNames, out int rc0, args.Length > 0 && args[0] != "--tray" && args[0] != "--home" && args[0] != "--guide" && args[0] != "--keyboard")) return rc0;
            if (args.Length >= 2 && args[0] == "--shot") { DevShot.Run(args, () => { MainForm.Demo(); return new MainForm(); }); return 0; }
            if (args.Length >= 3 && args[0] == "--console-shot") return ConsoleShot(args);
            if (args.Length >= 2 && args[0] == "--register-sunshine") { var err = Remote.Register(args[1], true); if (err != null) Kit.Log("Sunshine 등록 실패: " + err); return err == null ? 0 : 1; }
            if (args.Length >= 3 && args[0] == "--tune") return Tune.Elevated(args[1], args[2]);
            if (args.Length >= 2 && args[0] == "--tune-extreme") return Extreme.Elevated(args[1] == "on");
            if (args.Length >= 1 && args[0] == "--update-host") return HostUpdate.RunElevated(args.Contains("--force"));
            if (args.Length >= 2 && args[0] == "--shot-home") { HomeForm.ShotKinds(args[1], args.Length >= 4 ? int.Parse(args[2]) : 1920, args.Length >= 4 ? int.Parse(args[3]) : 1080, args.Contains("demo"), args.Contains("en"), args.Contains("dark")); return 0; }
            if (args.Length >= 2 && args[0] == "--scan-apps")
            {   // 개발용: 에뮬레이터 · 가상화 · 원격 찾기 결과 (화면 없음, 읽기만)
                var sw = System.Diagnostics.Stopwatch.StartNew(); var items = AppScan.ScanNow(); var ms = sw.ElapsedMilliseconds;
                var st = LogonRemote.Read(true);
                System.IO.File.WriteAllLines(args[1], new[] { "scan " + ms + " ms, " + items.Count + " items", "logon: host=" + LogonRemote.HostText(st) + " boot=" + st.BootMode + " stream=" + st.StreamAtLogon + " pad=" + st.PadAtLogon + " on=" + st.On + " fix=" + st.NeedsFix }
                    .Concat(new[] { Boot.Check() }.SelectMany(bh => new[] { "boot: mode=" + bh.Mode + " svc=" + bh.SvcExe + " exists=" + bh.SvcExeExists + " v=" + bh.SvcVersion + " run=" + bh.RunExe + " me=" + bh.RunIsMe }.Concat(bh.Problems.Select(x => "  ! " + x)).Concat(bh.Notes.Select(x => "  i " + x))))
                    .Concat(new[] { "upnp: " + Upnp.On })
                    .Concat(items.Select(g => g.Source + "\t" + g.Kind + "\t" + g.Name + "\t" + g.Note + "\t" + g.Launch + "\t" + g.IconSrc)), System.Text.Encoding.UTF8);
                return 0;
            }
            if (args.Length >= 2 && args[0] == "--logon-remote") return LogonRemote.Elevated(args[1] == "on");
            if (args.Length >= 1 && args[0] == "--bench-home")
            {
                int bw = args.Length >= 3 ? int.Parse(args[1]) : 1920, bh = args.Length >= 3 ? int.Parse(args[2]) : 1080;
                System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "playnow-bench.txt"), HomeForm.Bench(bw, bh));
                return 0;
            }
            if (args.Length >= 1 && args[0] == "--install-host") return HostSetup.RunElevated(args.Length >= 2 ? args[1] : null);
            if (args.Length >= 1 && args[0] == "--uninstall-host") return HostSetup.UninstallElevated();
            // 실행 방식 (서비스 · 잠금 화면)
            if (args.Length >= 1 && args[0] == "--service") { System.ServiceProcess.ServiceBase.Run(new Boot.Svc()); return 0; }
            if (args.Length >= 1 && args[0] == "--lockwatch") return Boot.LockWatch();
            if (args.Length >= 1 && args[0] == "--lockui") return Boot.LockUi();
            if (args.Length >= 2 && args[0] == "--startup") return Boot.Apply(args[1]) == null ? 0 : 1;
            if (args.Length >= 1 && args[0] == "--repair-boot") return Boot.RepairElevated();
            if (args.Length >= 2 && args[0] == "--host-upnp") return Upnp.Elevated(args[1] == "on");
            if (args.Length > 0 && !args[0].StartsWith("--") || args.Length > 0 && (args[0] == "--help" || args[0] == "-h")) return CliMain(args);

            // 이미 켜져 있으면 그쪽에 넘기고 끝
            string cmd = args.Contains("--home") ? "home" : args.Contains("--guide") ? "guide" : args.Contains("--keyboard") ? "keyboard" : args.Contains("--tray") ? null : "show";
            // 알림 영역 시작(--tray · 자동 실행)은 서비스 상태와 상관없이 그대로 켜짐 — 이 세션에 켜진 PlayNow 가 있을 때만 넘기고 끝
            if (SendToRunning(cmd ?? "")) { Kit.Log("시작 (" + string.Join(" ", args) + "): 이미 켜진 CouchOn 에 넘김"); return 0; }
            if (!Kit.SingleInstance()) { Kit.Log("시작 (" + string.Join(" ", args) + "): 이미 켜져 있음"); return 0; }
            Kit.Log("시작 v" + Kit.Version + " (" + string.Join(" ", args) + ") " + Kit.ExePath + (Kit.IsAdmin ? " · 관리자" : ""));

            Boot.FromOldName(); OldExe.KeepLater();
            StartHidden = args.Contains("--tray") || args.Contains("--home") || args.Contains("--guide") || args.Contains("--keyboard");
            Control root = null;
            // 컨트롤은 RunGui 가 화면 설정을 마친 뒤에 만들어야 함 (첫 창을 만들 때 한 번)
            Kit.RunGui(() =>
            {
                if (root == null)
                {
                    root = new Control(); root.CreateControl();
                    var r = root;
                    Hub.Post = a => { try { if (!r.IsDisposed) r.BeginInvoke(a); } catch { } };
                    Hub.Start(new SendInputSink());
                    new Thread(PipeLoop) { IsBackground = true, Name = "pipe" }.Start();
                    r.BeginInvoke(new Action(() => { Labs.Recover(); Ui.Init(); HostLink.StartWatch(); P2p.P2pHost.Start(); GameWatch.StartSteamWatch(); if (cmd != null && cmd != "show") Ui.Command(cmd); }));
                    Kit.RebuildRequested += () => r.BeginInvoke(new Action(Ui.Restyle));
                }
                return new MainForm();
            });
            Hub.Stop();
            return 0;
        }

        // ── 켜져 있는 PlayNow 에 명령 넘기기 ──
        static bool SendToRunning(string cmd)
        {
            try
            {
                using (var c = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))
                {
                    c.Connect(250);
                    var b = Encoding.UTF8.GetBytes(cmd + "\n"); c.Write(b, 0, b.Length); c.Flush();
                    return true;
                }
            }
            catch { return false; }
        }
        static void PipeLoop()
        {
            while (true)
            {
                try
                {
                    using (var s = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None))
                    {
                        s.WaitForConnection();
                        using (var r = new StreamReader(s, Encoding.UTF8))
                        {
                            var line = (r.ReadLine() ?? "").Trim();
                            if (line.Length > 0) Hub.Command(line);
                        }
                    }
                }
                catch (Exception ex) { Kit.Log("파이프 오류: " + ex.Message); Thread.Sleep(1000); }
            }
        }

        // ── 명령줄 ──
        /// <summary>창(또는 알림 영역의 앱)이 켜져 있는지</summary>
        static bool IsOpen()
        {
            try { if (!System.Threading.Mutex.TryOpenExisting(@"Local\NAMU.LABS." + Kit.Meta.Name, System.Security.AccessControl.MutexRights.Synchronize, out var m)) return false; m.Dispose(); return true; }
            catch (UnauthorizedAccessException) { return true; }   // 관리자 권한으로 켜져 있음
        }
        /// <summary>안 됨: --json 이면 {"ok":false,…}, 아니면 글</summary>
        static int Fail(string code, string message, int exit = 1)
        {
            if (Cli.Json) Cli.JsonOut(MiniJson.O("ok", false, "error", code, "message", I18n.T(message))); else Cli.Err(message);
            return exit;
        }
        static int CliMain(string[] argv)
        {
            Cli.Begin();
            var a = Cli.Parse(argv);
            string cmd = a.Count > 0 ? a[0].ToLowerInvariant() : "help"; if (a.Count > 0) a.RemoveAt(0);
            try
            {
                switch (cmd)
                {
                    case "p2p": return P2p.P2pHost.Cli(a);
                    case "res":
                    {
                        if (a.Count == 0) { Cli.Out(Display.Current.ToString()); foreach (var m in Display.Modes()) Cli.Out("  " + m + (Display.DeviceHint(m.W, m.H) is string h && h.Length > 0 ? "   " + h : "")); return 0; }
                        if (a[0] == "restore") { Display.StreamMode = null; if (Display.Changed) Display.Restore(); Cli.Out(Display.Current.ToString()); return 0; }   // the game ended
                        if (Compat.On) { Cli.Out(I18n.T("게임 호환 모드라 해상도를 바꾸지 않습니다")); return 0; }
                        // "auto" (or unexpanded %SUNSHINE_CLIENT_*%): the stream's size from the variables the streaming server sets
                        bool fromHost = Environment.GetEnvironmentVariable("SUNSHINE_APP_NAME") != null || Environment.GetEnvironmentVariable("SUNSHINE_CLIENT_WIDTH") != null;
                        string spec = a[0];
                        if (spec == "auto" || spec.Contains("%"))
                            spec = Environment.GetEnvironmentVariable("SUNSHINE_CLIENT_WIDTH") + "x" + Environment.GetEnvironmentVariable("SUNSHINE_CLIENT_HEIGHT") + "@" + Environment.GetEnvironmentVariable("SUNSHINE_CLIENT_FPS");
                        if (!Display.Parse(spec, out int w, out int hh, out int hz))
                        {
                            Cli.Err("CouchOn res <W>x<H>[@Hz] | auto | restore  (" + a[0] + ")");
                            return fromHost ? 0 : 2;   // never block a stream from starting
                        }
                        var best = Display.Best(w, hh, hz);
                        if (best == null) { Cli.Err(I18n.T("해상도 목록을 읽지 못했습니다")); return fromHost ? 0 : 1; }
                        if (fromHost) Display.StreamMode = best.Value.W + "x" + best.Value.H + "@" + best.Value.Hz;   // to set again on reconnect
                        if (best.Value.Equals(Display.Current)) { Cli.Out(best.Value.ToString()); return 0; }
                        var err = Display.Set(best.Value);
                        if (err != null) { Cli.Err(err); return fromHost ? 0 : 1; }
                        Cli.Out(best.Value.ToString()); return 0;
                    }
                    case "xboxmode":
                    {
                        // Windows 11 Xbox 모드 (전체 화면 환경): 공개된 실행 명령이 없어 단축키 Win+F11 을 누름
                        SystemCtl.KeyCombo(0x5B, 0x7A);
                        return 0;
                    }
                    case "disconnect":
                    {
                        var err = GameWatch.Disconnect();
                        if (err != null) return Fail("failed", err);
                        if (Cli.Json) Cli.JsonOut(MiniJson.O("ok", true)); else Cli.Out(I18n.T("스트리밍 연결을 끊었습니다")); return 0;
                    }
                    case "status":
                    {
                        int n = HidPad.ReadAll().Count(); for (int i = 0; i < 4; i++) if (XInput.Read(i).Connected) n++;
                        var r = Remote.Detect();
                        if (Cli.Json)
                        {
                            Cli.JsonOut(MiniJson.O("ok", true, "version", Kit.Version, "running", IsOpen(), "controllers", (double)n, "remote", r.Active, "remoteBy", r.Active ? r.Host : null,
                                "hosts", Remote.SunshineHosts().Select(h => { var own = h.name == "StreamOn"; var ph = own ? Remote.HostInfo() : default; return (object)MiniJson.O("name", h.name, "state", own ? (!ph.running ? "off" : string.IsNullOrEmpty(ph.state) ? "waiting" : ph.state) : null, "registered", own ? null : (object)Remote.IsRegistered(h.dir)); }).ToList(),
                                "resolution", Display.Current.ToString(), "resolutionChanged", Display.Changed, "profiles", (double)Mapper.Profiles.Count, "games", (double)Library.Visible().Count));
                            return 0;
                        }
                        Cli.Out(I18n.F("컨트롤러: {0}개", n));
                        Cli.Out(I18n.T("원격: ") + (r.Active ? r.Host : I18n.T("없음")));
                        foreach (var h in Remote.SunshineHosts())
                        {
                            string s;
                            if (h.name == "StreamOn")
                            {
                                var ph = Remote.HostInfo();
                                s = !ph.running ? I18n.T("설치됨 · 꺼짐") : ph.state == "streaming" ? I18n.T("스트리밍 중") : ph.state == "connected" ? I18n.T("기기 연결됨") : I18n.T("켜짐 · 연결 기다리는 중");
                            }
                            else s = Remote.IsRegistered(h.dir) ? I18n.T("CouchOn 앱 등록됨") : I18n.T("CouchOn 앱 등록 안 됨");
                            Cli.Out(I18n.F("스트리밍 서버: {0} — {1}", h.name, s));
                        }
                        Cli.Out(I18n.T("해상도: ") + Display.Current + (Display.Changed ? " (CouchOn)" : ""));
                        Cli.Out(I18n.T("게임 프로필: ") + (Mapper.Profiles.Count == 0 ? "-" : string.Join(", ", Mapper.Profiles)));
                        Cli.Out(I18n.F("게임 {0}개", Library.Visible().Count));
                        return 0;
                    }
                    case "games": if (Cli.Json) { var gs = Library.Visible(true); Cli.JsonOut(MiniJson.O("ok", true, "count", (double)gs.Count, "list", gs.Select(g => (object)MiniJson.O("source", g.Source.ToString(), "name", g.Name)).ToList())); return 0; } foreach (var g in Library.Visible(true)) Cli.Out($"{g.Source,-7} {g.Name}"); return 0;
                    case "hide": case "quit":
                        if (!SendToRunning(cmd)) { if (Cli.Json) return Fail("not-running", "CouchOn 이 켜져 있지 않습니다", 3); Cli.Out(I18n.T("CouchOn 이 켜져 있지 않습니다")); }
                        else if (Cli.Json) Cli.JsonOut(MiniJson.O("ok", true));
                        return 0;
                    case "home": case "guide": case "keyboard":
                        if (!SendToRunning(cmd)) { System.Diagnostics.Process.Start(Kit.ExePath, "--" + cmd); }
                        return 0;
                    case "selftest": return SelfTest();
                    case "update": return Updater.Command(a);
                    case "version": if (Cli.Json) Cli.JsonOut(MiniJson.O("ok", true, "version", Kit.Version)); else Cli.Out("CouchOn " + Kit.Version); return 0;
                    case "help": case "-h": case "--help": case "/?": Help(); return 0;
                    default: if (Cli.Json) return Fail("unknown-command", I18n.F("알 수 없는 명령: {0}", cmd), 2); Cli.Err(I18n.F("알 수 없는 명령: {0}", cmd)); Help(); return 2;
                }
            }
            catch (Exception ex) { return Fail("failed", ex.GetBaseException().Message); }
        }

        static void Help()
        {
            Cli.Out("CouchOn " + Kit.Version + " — " + I18n.T("원격 플레이 · 휴대용 게임기를 위한 PC 콘솔 홈 — 게임패드 메뉴 · 화상 키보드 · 키 맵핑"));
            Cli.Out("");
            Cli.Out("  home | guide | keyboard        " + I18n.T("콘솔 홈 · 가이드 메뉴 · 화상 키보드 열기"));
            Cli.Out("  hide | quit                    " + I18n.T("콘솔 화면 닫기 · CouchOn 끝내기"));
            Cli.Out("  res [<W>x<H>[@Hz] | restore]   " + I18n.T("해상도 보기 · 바꾸기 · 원래대로 (Sunshine 준비 명령용)"));
            Cli.Out("  status                         " + I18n.T("컨트롤러 · 원격 · 해상도 · 프로필"));
            Cli.Out("  games                          " + I18n.T("찾은 게임 목록"));
            Cli.Out("  selftest                       " + I18n.T("한글 조합 · 버튼 조합 · 키 맵핑 시험"));
        }

        /// <summary>패드 · 화면 없이 시험: 한글 조합 · 버튼 조합 · 키 맵핑 (설정을 바꾸지 않음)</summary>
        static int SelfTest()
        {
            bool ok = true;
            void Check(bool c, string what) { Cli.Out((c ? "PASS " : "FAIL ") + what); ok &= c; }
            // 한글
            string Han(string jamo, string after = null)
            {
                var b = new BufferSink(); var h = new Hangul(b);
                foreach (var ch in jamo) { if (ch == '<') h.Back(); else if (ch == ' ') { h.Commit(); b.Type(" "); } else h.Input(ch); }
                return b.Text.ToString();
            }
            Check(Han("ㅎㅏㄴㄱㅡㄹ") == "한글", "ㅎㅏㄴㄱㅡㄹ → 한글 (" + Han("ㅎㅏㄴㄱㅡㄹ") + ")");
            Check(Han("ㄷㅏㄹㄱㅏ") == "달가", "닭 + ㅏ → 달가 (" + Han("ㄷㅏㄹㄱㅏ") + ")");
            Check(Han("ㅇㅏㄴㄴㅕㅇ ㅎㅏㅅㅔㅇㅛ") == "안녕 하세요", "띄어쓰기 · 받침 넘김 (" + Han("ㅇㅏㄴㄴㅕㅇ ㅎㅏㅅㅔㅇㅛ") + ")");
            Check(Han("ㄱㅗㅏ") == "과" && Han("ㅇㅡㅣㅅㅏ") == "의사", "겹모음 ㅘ · ㅢ");
            Check(Han("ㅂㅏㄹㅂ<") == "발" && Han("ㄱㅏ<<") == "", "지우기는 낱자 단위 (" + Han("ㅂㅏㄹㅂ<") + ")");
            Check(Han("ㅅㅏㄹㅁ") == "삶" && Han("ㄱㅏㅂㅅㅇㅣ") == "값이" && Han("ㄱㅏㅂㅅㅣ") == "갑시", "겹받침 · 겹받침 넘김 (" + Han("ㄱㅏㅂㅅㅣ") + ")");
            Check(Han("ㅃㅏㅇ") == "빵" && Han("ㄲ") == "ㄲ", "된소리");
            // 버튼 조합
            var fired = new List<string>(); var toUi = new List<string>();
            var gate = new Hub.Gate { Fire = c => fired.Add(c), TopTarget = () => null };
            PadState P(Pad b = Pad.None, float lx = 0) => new PadState { Connected = true, Buttons = b, LX = lx };
            void Run(Hub.Gate g, PadState s, double secs) { for (double t = 0; t < secs; t += 0.008) g.Step(s, 0.008); }
            Run(gate, P(Pad.Guide), 0.2); Run(gate, P(), 0.05);
            Check(fired.SequenceEqual(new[] { "guide" }), "가이드 짧게 = 가이드 메뉴");
            fired.Clear(); Run(gate, P(Pad.Guide), 1.0); Run(gate, P(), 0.05);
            Check(fired.SequenceEqual(new[] { "home" }), "가이드 꾹 = 홈 (한 번만)");
            fired.Clear(); Run(gate, P(Pad.Back), 0.05); Run(gate, P(Pad.Back | Pad.Start), 0.7); Run(gate, P(), 0.05);
            Check(fired.SequenceEqual(new[] { "guide" }), "Back + Start 0.5초 = 가이드 메뉴 (한 번만)");
            fired.Clear(); Run(gate, P(Pad.Back), 0.05); Run(gate, P(Pad.Back | Pad.Y), 0.1); Run(gate, P(), 0.05);
            Check(fired.SequenceEqual(new[] { "keyboard" }), "Back + Y = 화상 키보드");
            // 화면으로 가는 입력 (반복)
            var g2 = new Hub.Gate { Fire = c => fired.Add(c), ToUi = (p, rep) => toUi.Add(p + (rep ? "*" : "")) };
            Run(g2, P(Pad.Down), 0.7); Run(g2, P(), 0.05); Run(g2, P(Pad.A), 0.5); Run(g2, P(), 0.05); Run(g2, P(lx: 0.9f), 0.1); Run(g2, P(), 0.05);
            Check(toUi.Count(x => x == "Down") == 1 && toUi.Count(x => x == "Down*") >= 3, $"방향 꾹 = 반복 ({toUi.Count(x => x == "Down*")}번)");
            Check(toUi.Count(x => x.StartsWith("A")) == 1, "A 는 반복하지 않음");
            Check(toUi.Contains("Right"), "왼쪽 스틱 = 방향");
            // 키 맵핑 (기본 데스크톱)
            var sink = new RecordSink(); var m = new Mapper(sink);
            if (Mapper.Binding(Mapper.Desktop, Pad.A) == "mouse:left" && Mapper.Stick(Mapper.Desktop, true) == "mouse")
            {
                m.Use(Mapper.Desktop);
                void RunM(PadState s, double secs) { for (double t = 0; t < secs; t += 0.008) m.Process(s, 0.008); }
                RunM(P(Pad.A), 0.1); RunM(P(), 0.05);
                Check(sink.Log.Contains("mouse left down") && sink.Log.Contains("mouse left up"), "데스크톱: A = 왼쪽 클릭");
                sink.Log.Clear(); RunM(P(lx: 1), 0.5);
                int mx = sink.Log.Where(x => x.StartsWith("move ")).Sum(x => int.Parse(x.Substring(5).Split(',')[0]));
                Check(mx > 300, $"데스크톱: 왼쪽 스틱 = 마우스 ({mx}px)");
                sink.Log.Clear(); m.Use(null); RunM(P(Pad.A), 0.1); RunM(P(), 0.05);
                Check(sink.Log.Count == 0, "쉼(프로필 없음): 아무것도 보내지 않음");
            }
            else Cli.Out("SKIP 데스크톱 기본 배치가 아니라 키 맵핑 시험 생략");
            // 원격 로그
            Check(Remote.LastIsConnect("a\nInfo: CLIENT CONNECTED\n", new[] { "CLIENT CONNECTED" }, new[] { "CLIENT DISCONNECTED" })
                && !Remote.LastIsConnect("Info: CLIENT CONNECTED\nInfo: CLIENT DISCONNECTED\n", new[] { "CLIENT CONNECTED" }, new[] { "CLIENT DISCONNECTED" }), "Sunshine 로그: 마지막이 연결일 때만 원격");
            Check(Display.Parse("1920x1080@60", out int w, out int h, out int hz) && w == 1920 && h == 1080 && hz == 60 && Display.Parse("1280×800", out _, out _, out _) && !Display.Parse("abc", out _, out _, out _), "해상도 글 해석");
            Cli.Out(ok ? "ALL PASS" : "SOME FAILED");
            return ok ? 0 : 1;
        }

        // ── (개발 · 사이트용) 콘솔 화면을 PNG 로: --console-shot <png> <home|library|settings|guide|keyboard> [light|dark] [ko|en] ──
        static int ConsoleShot(string[] args)
        {
            DevShot.On = true;
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            string view = args[2], theme = args.Length > 3 ? args[3] : "dark", lang = args.Length > 4 ? args[4] : "ko";
            I18n.Init(lang);
            string keep = Kit.Get("theme", "auto"), keepKind = Style.HomeKind;
            string kind = args.FirstOrDefault(a => a.StartsWith("kind=")); if (kind != null) Style.HomeKind = kind.Substring(5);
            Kit.Set("theme", theme); Kit.ApplyTheme();
            int W = 1920, H = 1080;
            PadForm.ShotScreen = new Rectangle(-W - 4000, 0, W, H);
            Library.Demo = !args.Contains("real"); Hub.Pads = 1; Hub.RemoteNow = new Remote.Info { Active = true, Host = "Apollo" };   // 화면 밖에서 그림
            try
            {
                var home = new HomeForm();
                home.Open(view == "library" ? 1 : view == "settings" ? 2 : 0);
                PadForm top = null;
                if (view == "guide") { var gf = new GuideForm(); gf.Open(); top = gf; }
                else if (view == "keyboard") { var k = new OskForm(); k.Open(new BufferSink()); top = k; }
                var end = DateTime.Now.AddMilliseconds(900);
                while (DateTime.Now < end) { Application.DoEvents(); Thread.Sleep(15); }
                using (var bmp = new Bitmap(W, H))
                {
                    home.DrawToBitmap(bmp, new Rectangle(0, 0, W, H));
                    if (top != null)
                    {
                        using (var g = Graphics.FromImage(bmp))
                        using (var dim = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(dim, 0, 0, W, H);
                        using (var tb = new Bitmap(top.Width, top.Height))
                        {
                            top.DrawToBitmap(tb, new Rectangle(0, 0, top.Width, top.Height));
                            using (var g = Graphics.FromImage(bmp)) g.DrawImage(tb, view == "guide" ? 0 : (W - top.Width) / 2, view == "guide" ? 0 : H - top.Height - 28);   // 창 위치는 Windows 가 옮길 수 있어 원래 자리에
                        }
                    }
                    bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            finally { Kit.Set("theme", keep); Style.HomeKind = keepKind; }
            return 0;
        }
    }
}
