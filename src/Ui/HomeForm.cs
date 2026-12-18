// 콘솔 홈: 전체 화면 · 패드 친화 (홈 · 라이브러리 · 설정 탭을 LB/RB 로)
//  홈 = 최근 게임 큰 칸 한 줄 + 빠른 메뉴 한 줄, 뒤에는 고른 게임의 그림을 흐리게
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    public sealed partial class HomeForm : PadForm
    {
        static string T(string s) => I18n.T(s);
        int _tab;                                   // 0 홈 · 1 라이브러리 · 2 설정
        int _shownTab, _tabDir = 1; DateTime _tabT0 = DateTime.MinValue;
        static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
        double _tabT0Ms = -1e9;
        float TabAnim() => Pacer.Reduce ? 1f : Math.Min(1f, (float)(Clock.Elapsed.TotalMilliseconds - _tabT0Ms) / 220f);   // 정밀한 시계 (DateTime 은 15 ms 단위로 튐)
        int _row, _col0, _col1, _libIdx, _setPane, _catIdx;
        float _scroll0, _scroll0To, _scroll1, _scroll1To, _libScroll, _libScrollTo;
        List<Game> _games = new List<Game>(), _lib = new List<Game>();
        /// <summary>에뮬레이터 · 가상화 · 원격 (AppScan) · 홈 첫 줄 (고정 + 최근 게임)</summary>
        List<Game> _tools = new List<Game>(), _recent = new List<Game>();
        string _filter = "all";
        readonly OptList _cats = new OptList { RowH = 80 }, _opts = new OptList { RowH = 88 };
        List<Menus.Category> _catList;
        readonly Dictionary<string, Bitmap> _blur = new Dictionary<string, Bitmap>();
        readonly List<(string id, string glyph, string label)> _quick = new List<(string, string, string)>();
        RectangleF[] _tabRects = new RectangleF[3];
        readonly List<(RectangleF r, Action a)> _hits = new List<(RectangleF, Action)>();
        Timer _clock = new Timer { Interval = 15000 };

        public HomeForm()
        {
            TopMost = false; BackColor = Color.Black;
            _clock.Tick += (s, e) => { if (Visible) Invalidate(); };
            _clock.Start();
            AppScan.Changed += OnToolsChanged;
            Boot.HealthChanged += OnStatusChanged; Upnp.Changed += OnStatusChanged;
            Deactivate += (s, e) => BeginInvoke(new Action(async () =>
            {
                await System.Threading.Tasks.Task.Delay(250);
                if (Visible && !Mapper.Foreground().Ours && Form.ActiveForm == null) Ui.HideHome();   // 다른 프로그램이 앞으로 오면 홈은 비켜 줌
            }));
        }

        public void Open(int tab = -1)
        {
            var scr = PadForm.ShotScreen ?? WinMode.Apply(this);
            Restyle(scr.Height); _fitFor = scr;
            if (tab >= 0) _tab = tab;
            Reload();
            if (!Visible) Show();
            if (PadForm.ShotScreen == null) WinMode.Apply(this); else Bounds = scr;
            SystemCtl.Front(Handle); Activate();
            Invalidate();
            WatchSize();
            HideCursorSoon(true);
            if (!Kit.GetBool("setup.v2", false)) BeginInvoke(new Action(() => Menus.FirstRun(this)));
        }

        // ── 마우스 커서 가리기 (설정 › 화면, 기본 켬): 열리면 바로 숨기고, 마우스를 움직이면 보였다가 3초 뒤 다시 숨김 ──
        public static bool HideCursor { get => Kit.GetBool("ui.hidecursor", true); set => Kit.Set("ui.hidecursor", value); }
        static readonly Cursor Blank = MakeBlank();
        static Cursor MakeBlank()
        {
            try { using (var b = new Bitmap(32, 32)) return new Cursor(b.GetHicon()); } catch { return Cursors.Default; }
        }
        Timer _cursorT; Point _lastMouse;
        void HideCursorSoon(bool now)
        {
            if (!HideCursor) { if (Cursor == Blank) Cursor = Cursors.Default; return; }
            if (_cursorT == null) { _cursorT = new Timer { Interval = 3000 }; _cursorT.Tick += (s, e) => { _cursorT.Stop(); if (HideCursor && Visible) Cursor = Blank; }; }
            _cursorT.Stop();
            if (now) Cursor = Blank; else _cursorT.Start();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.Location == _lastMouse) return;   // 창이 바뀌며 생기는 가짜 이동은 무시
            _lastMouse = e.Location;
            if (Cursor == Blank) Cursor = Cursors.Default;
            HideCursorSoon(false);
        }

        // 스트리밍이 막 시작되면 호스트가 해상도를 바꾸는 중일 수 있음: 몇 초 동안 빠르게 다시 맞춤
        Rectangle _fitFor; Timer _watch; DateTime _watchUntil;
        void WatchSize()
        {
            _watchUntil = DateTime.Now.AddSeconds(6);
            if (_watch == null) { _watch = new Timer { Interval = 60 }; _watch.Tick += (s, e) => { Refit(); if (DateTime.Now > _watchUntil) _watch.Stop(); }; }
            _watch.Start();
        }
        /// <summary>개발용: 화면에 띄우지 않고 한 프레임 그리는 시간 (ms) — PlayNow.exe --bench-home [w h]</summary>
        public static string Bench(int w, int h)
        {
            var f = new HomeForm();
            f.ClientSize = new Size(w, h);
            f.Restyle(h); f.Reload();
            var sb = new System.Text.StringBuilder();
            using (var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                foreach (var tab in new[] { 1, 2 })
                {
                    f._tab = tab; f._shownTab = tab;
                    var tt = new List<double>();
                    for (int i = 0; i < 20; i++) { var sw = System.Diagnostics.Stopwatch.StartNew(); f.OnPaint(new PaintEventArgs(g, new Rectangle(0, 0, w, h))); tt.Add(sw.Elapsed.TotalMilliseconds); }
                    tt = tt.Skip(3).OrderBy(x => x).ToList();
                    sb.AppendLine("tab " + tab + $": median {tt[tt.Count / 2]:0.0} ms");
                }
                f._tab = 0; f._shownTab = 0;
                foreach (var anim in new[] { false, true })
                {
                    var times = new List<double>();
                    for (int i = 0; i < 40; i++)
                    {
                        if (anim) { f._tabT0Ms = Clock.Elapsed.TotalMilliseconds - 100; f._shownTab = f._tab; }
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        f.OnPaint(new PaintEventArgs(g, new Rectangle(0, 0, w, h)));
                        times.Add(sw.Elapsed.TotalMilliseconds);
                    }
                    times = times.Skip(5).OrderBy(x => x).ToList();
                    sb.AppendLine((anim ? "tab-anim" : "still") + $": median {times[times.Count / 2]:0.0} ms, p90 {times[times.Count * 9 / 10]:0.0} ms, max {times.Last():0.0} ms");
                }
                var R = new Rectangle(0, 0, w, h);
                Action<string, Action> part = (name, act) =>
                {
                    var t = new List<double>();
                    for (int i = 0; i < 15; i++) { Style.HQ(g); var sw = System.Diagnostics.Stopwatch.StartNew(); act(); t.Add(sw.Elapsed.TotalMilliseconds); }
                    t.Sort(); sb.AppendLine($"  {name}: {t[t.Count / 2]:0.0} ms");
                };
                part("gradient", () => f.BaseGradient(g, R));
                part("waves", () => f.Waves(g, R, 0.3f));
                var sel = f.Selected;
                if ((sel?.Hero ?? sel?.Image) != null) part("backdrop", () => f.DrawBackdrop(g, sel, R));
                part("top", () => f.DrawTop(g, R));
                part("home", () => f.DrawHome(g, R));
                part("hints", () => f.St.Hints(g, new RectangleF(100, h - 84, w - 200, 56), ("A", "x"), ("X", "y"), ("Y", "z"), ("LB RB", "t"), ("B", "c")));
                sb.AppendLine("skin=" + f.St.Kind);
            }
            return sb.ToString();
        }

        /// <summary>개발용: 테마별 홈을 그림 파일로 (화면에 띄우지 않음) — PlayNow.exe --shot-home 폴더</summary>
        public static void ShotKinds(string dir, int w, int h, bool demo = false, bool en = false, bool dark = false)
        {
            Library.Demo = demo;
            if (en) I18n.Init("en");
            if (dark) { Kit.ApplyTheme(); var t = NowKit.UI.Theme.All[1].Clone(); t.Accent = Kit.Mix(Kit.Meta.Brand, Color.White, 0.08); NowKit.UI.T.Cur = t; }
            if (!demo) AppScan.ScanNow();   // 찾은 앱 탭까지 그리게 (이 스레드에서)
            foreach (var kind in new[] { "playnow", "cross", "metro", "hybrid", "compact", "spotlight" })
                foreach (var tab in Enumerable.Range(0, 10 + Menus.FirstRunSteps))
                {
                    Style.KindOverride = kind;
                    var f = new HomeForm { ClientSize = new Size(w, h) };
                    f.Restyle(h); f.Reload(); f._tab = Math.Min(tab, 2); f._shownTab = f._tab;
                    if (tab >= 10) { f._tab = f._shownTab = 0; Menus.FirstRunStep(f, tab - 10); }   // 10~ = 처음 설정 단계마다
                    else if (tab >= 8)
                    {   // 8 = 설정 › 원격 (잠금 화면 · UPnP), 9 = 설정 › 일반 (시작 상태) — 맨 아래까지
                        f._tab = f._shownTab = 2;
                        int ci = tab == 8 ? f._catList.FindIndex(c => c.Glyph == Style.IRemote) : f._catList.FindIndex(c => c.Name == T("일반"));
                        f._cats.Index = ci; f._catIdx = ci; f.LoadOpts(); f._setPane = 1; f._opts.Index = Math.Max(0, f._opts.Items.Count - 1); f._opts.Fix();
                    }
                    else if (tab >= 4)
                    {   // 4 · 5 · 6 = 라이브러리의 에뮬레이터 · 가상화 · 원격 탭 (크로스는 홈의 그 분류), 7 = 홈 (고정한 첫 칸 포함)
                        if (tab == 7) { f._tab = f._shownTab = 0; var any = f._tools.FirstOrDefault(); if (any != null) f._recent.Insert(0, any); }
                        else
                        {
                            var grp = AppScan.Groups[tab - 4];
                            if (!f._tools.Any(t => t.Source == grp)) { f.Dispose(); continue; }
                            if (kind == "cross") { f._tab = f._shownTab = 0; f._xCat = f._xKeys.IndexOf(grp); f._xCatA = f._xCat; f.XIdx = 1; }
                            else { f._tab = f._shownTab = 1; f._filter = grp; f.ApplyFilter(); f._libIdx = 1; }
                        }
                    }
                    else if (tab >= 2)
                    {   // 설정: 2 = 키보드 카테고리, 3 = 마지막 카테고리 (목록이 스크롤된 상태)
                        int ci = tab == 2 ? Math.Max(0, f._catList.FindIndex(c => c.Glyph == Style.IKeyboard)) : f._catList.Count - 1;
                        f._cats.Index = ci; f._catIdx = ci; f.LoadOpts(); f._setPane = 1;
                    }
                    using (var bmp = new Bitmap(w, h))
                    using (var g = Graphics.FromImage(bmp))
                    {
                        f.OnPaint(new PaintEventArgs(g, new Rectangle(0, 0, w, h)));   // 한 번 그려야 스크롤 목표가 정해짐
                        for (int i = 0; i < 60; i++) { f.AnimTick(); }
                        f.OnPaint(new PaintEventArgs(g, new Rectangle(0, 0, w, h)));
                        bmp.Save(System.IO.Path.Combine(dir, kind + "-" + tab + ".png"));
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        for (int i = 0; i < 20; i++) f.OnPaint(new PaintEventArgs(g, new Rectangle(0, 0, w, h)));
                        System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "times.txt"), kind + "-" + tab + ": " + (sw.Elapsed.TotalMilliseconds / 20).ToString("0.0") + " ms\n");
                    }
                }
            Style.KindOverride = null;
        }


        /// <summary>홈 배경 음악: 홈이 보이는 동안만</summary>
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (PadForm.ShotScreen == null && Style.KindOverride == null) HomeMusic.Home(Visible);
        }

        protected override string FocusLabel()
        {
            if (Selected is Game gm) return gm.Name;
            if (_tab == 2) return _setPane == 0 ? _cats.Current?.Label : _opts.Current?.Label;
            if (_tab == 0 && K == "playnow") return _row == 0 ? T("모든 게임") : _quick[Math.Min(_col1, _quick.Count - 1)].label;
            if (_tab == 0 && K == "cross") { var it = XItemsCached(_xCat); return XIdx < it.Count ? it[XIdx].label : null; }
            return null;
        }

        public void Refit() => Refit(false);
        public void Refit(bool force)
        {
            if (!Visible || PadForm.ShotScreen != null) return;
            var mon = WinMode.Mode == "focus" || WinMode.Mode == "window" ? WinMode.Monitor(true) : WinMode.Monitor();
            if (!force && mon == _fitFor && (WinMode.Mode == "window" || Bounds == mon)) return;
            _fitFor = mon;
            var r = WinMode.Apply(this);
            Restyle(r.Height); Reload(); Invalidate();
        }
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x7E /* WM_DISPLAYCHANGE */ || (m.Msg == 0x1A /* WM_SETTINGCHANGE: 작업 영역 */ && (int)m.WParam == 0x2F))
            { BeginInvoke(new Action(Refit)); WatchSize(); }
        }
        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            if (WinMode.Mode == "window") { Restyle(ClientSize.Height); Reload(); Invalidate(); }
        }

        public void Reload(bool refresh = false)
        {
            ForgetMemos();
            _games = Library.Visible(refresh);
            _tools = AppScan.Items(); if (refresh) AppScan.Refresh();
            RebuildRecent();
            if (Array.IndexOf(Filters(), _filter) < 0) _filter = "all";
            ApplyFilter();
            BuildXKeys();
            _quick.Clear();
            _quick.Add(("desktop", Style.IDesktop, T("바탕 화면")));
            _quick.Add(("windows", Style.ITask, T("열린 창")));
            _quick.Add(("res", Style.IDisplay, T("해상도")));
            _quick.Add(("sound", Style.IVolume, T("소리")));
            _quick.Add(("mapping", Style.IMouse, T("키 맵핑")));
            _quick.Add(("remote", Style.IRemote, T("원격")));
            _quick.Add(("disconnect", Style.IUnlink, T("연결 끊기")));
            _quick.Add(("settings", Style.ISettings, T("설정")));
            _quick.Add(("power", Style.IPower, T("전원")));
            _quick.Add(("exit", Style.IClose, T("PlayNow 종료")));
            _catList = Menus.Categories();
            _cats.Items = _catList.Select((c, i) => new Opt { Glyph = c.Glyph, Label = c.Name, Run = () => { _catIdx = _cats.Index; _setPane = 1; LoadOpts(); } }).ToList();
            LoadOpts();
        }
        void LoadOpts() { _catIdx = Math.Max(0, Math.Min(_catList.Count - 1, _cats.Index)); _opts.Items = _catList[_catIdx].Build(this); _opts.Index = 0; _opts.Fix(); }
        void ApplyFilter() => _lib = AppScan.IsGroup(_filter) ? _tools.Where(t => t.Source == _filter).ToList() : _games.Where(g => _filter == "all" || g.Source == _filter).ToList();
        /// <summary>라이브러리 분류 탭: 모든 게임 · 스토어 · 직접 추가 + 찾은 것이 있는 에뮬레이터 · 가상화 · 원격</summary>
        string[] Filters() => new[] { "all" }.Concat(Stores.All.Select(x => x.id).Where(id => _games.Any(x => x.Source == id))).Concat(new[] { "manual" })
            .Concat(AppScan.Groups.Where(g => _tools.Any(t => t.Source == g))).ToArray();
        void CycleFilter(int d)
        {
            var f = Filters(); _filter = f[(Array.IndexOf(f, _filter) + d + f.Length) % f.Length]; ApplyFilter(); _libIdx = 0;
        }
        void RebuildRecent()
        {
            var pins = AppScan.Pinned(_tools);
            _recent = pins.Concat(_games.Take(12)).ToList();
        }
        /// <summary>뒤에서 앱을 다시 찾았거나 바로가기를 바꿨을 때: 앱 목록만 (설정 화면 위치 등은 그대로)</summary>
        void OnToolsChanged() { if (!IsDisposed) ReloadTools(); }
        void OnStatusChanged() { if (!IsDisposed && Visible) Invalidate(); }
        void ReloadTools()
        {
            ForgetMemos();
            _tools = AppScan.Items(); RebuildRecent();
            if (Array.IndexOf(Filters(), _filter) < 0) { _filter = "all"; _libIdx = 0; }
            ApplyFilter(); _libIdx = Math.Min(_libIdx, _lib.Count);
            BuildXKeys();
            Invalidate();
        }

        List<Game> Recent => _recent;
        int Row0Count => Recent.Count + 1;   // + 라이브러리 칸

        Game Selected
        {
            get
            {
                if (_tab == 0 && K != "playnow") return KindSelected();
                if (_tab == 0 && _row == 0 && _col0 < Recent.Count) return Recent[_col0];
                if (_tab == 1 && _libIdx > 0 && _libIdx - 1 < _lib.Count) return _lib[_libIdx - 1];
                return null;
            }
        }

        // ── 입력 ──
        protected override void PadBase(Pad b, bool repeat)
        {
            if ((b == Pad.LB || b == Pad.RB) && K == "cross" && _tab == 0) { if (!repeat) PadXmb(b == Pad.RB ? Pad.Right : Pad.Left, false); return; }   // 크로스: 분류 이동
            if (b == Pad.LB || b == Pad.RB) { if (repeat) return; _tab = (_tab + (b == Pad.RB ? 1 : 2)) % 3; if (_tab == 2) { _setPane = 0; } return; }
            if (b == Pad.Start && !repeat) { Ui.ShowGuide(); return; }
            if (_tab == 0 && PadKind(b, repeat)) return;
            if (_tab == 0) PadHome(b, repeat);
            else if (_tab == 1) PadLib(b, repeat);
            else PadSettings(b, repeat);
        }

        void PadHome(Pad b, bool repeat)
        {
            switch (b)
            {
                case Pad.Left: if (_row == 0) _col0 = Math.Max(0, _col0 - 1); else _col1 = Math.Max(0, _col1 - 1); break;
                case Pad.Right: if (_row == 0) _col0 = Math.Min(Row0Count - 1, _col0 + 1); else _col1 = Math.Min(_quick.Count - 1, _col1 + 1); break;
                case Pad.Down: if (_row == 0) _row = 1; break;
                case Pad.Up: if (_row == 1) _row = 0; break;
                case Pad.A: if (repeat) return; if (_row == 0) { if (_col0 < Recent.Count) Play(Recent[_col0]); else _tab = 1; } else Quick(_quick[_col1].id); break;
                case Pad.X: if (!repeat && _row == 0 && _col0 < Recent.Count) GameMenu(Recent[_col0]); break;
                case Pad.Y: if (!repeat) { Reload(true); Toast(T("게임 목록을 새로 읽었습니다")); } break;
                case Pad.B: if (!repeat) Menus.Power(this, true); break;   // 바로 닫지 않고 메뉴
            }
        }

        int Cols => Math.Max(1, (int)((ClientSize.Width - RailW - St.P(120) + St.P(28)) / (St.P(220) + St.P(28))));
        void PadLib(Pad b, bool repeat)
        {
            int n = _lib.Count + 1, c = Cols;
            switch (b)
            {
                case Pad.Left: if (_libIdx % c > 0) _libIdx--; break;
                case Pad.Right: if (_libIdx % c < c - 1 && _libIdx + 1 < n) _libIdx++; break;
                case Pad.Up: if (_libIdx - c >= 0) _libIdx -= c; break;
                case Pad.Down: _libIdx = Math.Min(n - 1, _libIdx + c); break;
                case Pad.A: if (repeat) return; if (_libIdx == 0) { if (AppScan.IsGroup(_filter)) AppMenus.Add(this, _filter, _tools, ReloadTools); else Menus.Windows(this); } else Play(_lib[_libIdx - 1]); break;
                case Pad.X: if (!repeat && _libIdx > 0) GameMenu(_lib[_libIdx - 1]); break;
                case Pad.Y: case Pad.RT: if (repeat) return; CycleFilter(1); break;
                case Pad.LT: if (repeat) return; CycleFilter(-1); break;
                case Pad.B: if (!repeat) _tab = 0; break;
            }
        }
        static string FilterName(string f) => f == "all" ? T("모든 게임") : AppScan.IsGroup(f) ? AppScan.GroupName(f) : Stores.Name(f);

        void PadSettings(Pad b, bool repeat)
        {
            if (_setPane == 0)
            {
                if (b == Pad.B) { if (!repeat) _tab = 0; return; }
                if (b == Pad.Right) { _cats.Current?.Run(); return; }
                int before = _cats.Index;
                _cats.Pad(b);
                if (_cats.Index != before) { _catIdx = _cats.Index; LoadOpts(); }
                return;
            }
            if (b == Pad.B && !repeat) { _setPane = 0; return; }
            if (b == Pad.Left && _opts.Current?.Change == null) { _setPane = 0; return; }
            _opts.Pad(b);
        }

        void Quick(string id)
        {
            switch (id)
            {
                case "desktop": Ui.HideHome(); Toast(T("데스크톱 — 스틱 = 마우스")); break;
                case "windows": Menus.Windows(this, () => Ui.HideHome()); break;
                case "res": Menus.Resolution(this); break;
                case "sound": Menus.Sound(this); break;
                case "mapping": Menus.Profiles(this); break;
                case "disconnect": Menus.Disconnect(this); break;
                case "remote": _tab = 2; _cats.Index = _catList.FindIndex(c => c.Glyph == Style.IRemote); _catIdx = _cats.Index; LoadOpts(); _setPane = 1; break;
                case "settings": _tab = 2; _setPane = 0; break;
                case "power": Menus.Power(this); break;
                case "exit": Ui.ExitToWindows(this); break;
            }
        }

        void Play(Game g)
        {
            if (g.Launch == "desktop") { Ui.HideHome(); return; }
            var err = Library.Launch(g);
            if (err != null) { Toast(err); return; }
            Ui.HideHome();
            if (!g.IsTool || g.Source == "emu" && g.Kind != "web") GameWatch.Started(g);   // 가상 머신 · 원격 프로그램은 '게임이 끝나면' 감시 안 함
            Ui.Notify(I18n.F("{0} 실행 중… 가이드 버튼(또는 Back + Start)으로 메뉴", g.Name));
        }

        void GameMenu(Game g)
        {
            if (g.IsTool) { AppMenus.Tool(this, g, () => Play(g), _tools, ReloadTools); return; }
            var s = new Sheet(g.Name, g.Source == "manual" ? g.Launch : Stores.Name(g.Source)) { W = 900 };
            s.Add(T("실행"), () => Play(g), Style.IPlay);
            s.Sub(T("키 맵핑"), () =>
            {
                var exe = Library.GuessExe(g);
                if (exe == null) Toast(T("실행 파일을 찾지 못했습니다. 게임을 켠 뒤 가이드 › 이 게임 키 맵핑에서 만드세요."));
                else Menus.Mapping(this, exe);
            }, Style.IMouse, T("패드를 지원하지 않는 게임을 키보드 · 마우스로"));
            if (!string.IsNullOrEmpty(g.Folder)) s.Add(T("설치 폴더 열기"), () => { Ui.HideHome(); Kit.Open(g.Folder); }, Style.IFolder);
            s.Add(g.Source == "manual" ? T("목록에서 지우기") : T("홈에서 숨기기"), () => { Library.Hide(g); Reload(); }, Style.IHide, null, true);
            PushLayer(s);
        }

        protected override void ClickBase(Point p)
        {
            for (int i = 0; i < 3; i++) if (_tabRects[i].Contains(p)) { _tab = i; return; }
            foreach (var h in _hits.ToList()) if (h.r.Contains(p)) { h.a(); return; }
        }

        int _waveT;
        protected override bool AnimTick()
        {
            bool a = false;
            void L(ref float v, float to) { if (Math.Abs(v - to) > 0.5f) { v += (to - v) * Pacer.Ease(0.38f); a = true; } else v = to; }
            L(ref _scroll0, _scroll0To); L(ref _scroll1, _scroll1To); L(ref _libScroll, _libScrollTo);
            if (_cats.Animating) { _cats.Tick(); a = true; }
            if (_opts.Animating) { _opts.Tick(); a = true; }
            if (TabAnim() < 1f) a = true;
            // 크로스 테마의 물결은 시간에 따라 흐름: 버튼을 누를 때만이 아니라 계속 (30 fps 면 충분, CPU 아낌)
            // 프레임 수로 세어 늘 같은 간격 (시간으로 자르면 4 · 5 프레임마다 번갈아 튐)
            if (St.Kind == "cross" && !Pacer.Reduce && ++_waveT >= Math.Max(1, (int)Math.Round(33.3 / Pacer.FrameMs))) { _waveT = 0; a = true; }
            if (_tab == 0 && TickKind()) a = true;
            return a;
        }

        // ── 그리기 ──
        protected override void DrawBase(Graphics g)
        {
            _hits.Clear();
            var R = ClientRectangle;
            var sel = Selected;
            bool backdrop = (sel?.Hero ?? sel?.Image) != null && _tab < 2;
            if (!backdrop) BaseGradient(g, R);   // 배경 그림이 있으면 화면 전체를 덮으니 생략
            if (St.Kind == "cross" && !backdrop) Waves(g, R, 0.3f);
            if (backdrop) DrawBackdrop(g, sel, R);
            if (St.Kind == "cross" && backdrop) Waves(g, R, 0.3f);
            if (TopTabs) DrawTop(g, R); else DrawStatus(g, R);
            if (K == "compact") DrawRail(g, R);
            // 탭 전환: 위 줄 · 배경은 그대로, 내용만 진행 방향에서 미끄러져 들어옴 (끊김 없이)
            if (_tab != _shownTab) { _tabDir = _tab > _shownTab ? 1 : -1; _tabT0Ms = Clock.Elapsed.TotalMilliseconds; _shownTab = _tab; }
            float te = TabAnim(), ease = 1f - (1f - te) * (1f - te) * (1f - te);
            var gs = g.Save();
            if (te < 1f && SystemInformation.UIEffectsEnabled) g.TranslateTransform(_tabDir * St.P(70) * (1f - ease), 0);
            if (_tab == 0) { if (!DrawKind(g, R)) DrawHome(g, R); }
            else if (RailW > 0)
            {   // 왼쪽 메뉴 줄 옆에: 좁힌 화면에 그리고, 누를 곳도 그만큼 옮김
                int h0 = _hits.Count;
                g.TranslateTransform(RailW, 0);
                var R2 = new Rectangle(0, 0, R.Width - (int)RailW, R.Height);
                if (_tab == 1) DrawLib(g, R2); else DrawSettings(g, R2);
                for (int i = h0; i < _hits.Count; i++) { var h = _hits[i]; var rr = h.r; rr.X += RailW; _hits[i] = (rr, h.a); }
            }
            else if (_tab == 1) DrawLib(g, R);
            else DrawSettings(g, R);
            g.Restore(gs);
            var hr = new RectangleF(RailW + St.P(60), R.Height - St.P(84), R.Width - RailW - St.P(120), St.P(56));
            if (_tab == 0 && K != "playnow") KindHints(g, hr);
            else if (_tab == 0) St.Hints(g, hr, ("A", T("선택")), ("X", T("게임 옵션")), ("Y", T("새로 고침")), ("LB RB", T("탭")), ("B", T("메뉴")));
            else if (_tab == 1) St.Hints(g, hr, ("A", T("실행")), ("X", T("옵션")), ("Y", T("분류")), ("B", T("홈")));
            else St.Hints(g, hr, ("A", T("선택")), ("◀▶", T("바꾸기")), ("B", T("뒤로")));
            St.Str(g, T("가이드 버튼 · Back + Start = 메뉴    Back + Y = 키보드"), St.F(21), St.Sub, new RectangleF(hr.X, hr.Y, St.P(900), hr.Height));
        }

        /// <summary>크로스 테마 배경의 흐르는 물결 (시간에 따라 천천히 움직임)</summary>
        void Waves(Graphics g, Rectangle R, float phase)
        {
            double t = Environment.TickCount / 4000.0 + phase;
            for (int i = 0; i < 3; i++)
            {
                var pts = new List<PointF>();
                float amp = R.Height * (0.05f + i * 0.025f), baseY = R.Height * (0.62f + i * 0.06f);
                for (int x = 0; x <= R.Width; x += 12)
                    pts.Add(new PointF(x, baseY + (float)Math.Sin(x / (double)R.Width * Math.PI * 2 * (1 + i * 0.3) + t * (1 + i * 0.2)) * amp));
                using (var pen = new Pen(Color.FromArgb(St.Dark ? 40 - i * 8 : 70 - i * 12, 255, 255, 255), St.P(3 + i * 2))) g.DrawCurve(pen, pts.ToArray());
            }
        }

        Bitmap _grad; string _gradKey;
        /// <summary>배경 그러데이션도 한 장으로 만들어 두고 그대로 찍음 (프레임마다 ~4 ms → ~0.7 ms)</summary>
        void BaseGradient(Graphics g, Rectangle R)
        {
            string key = R.Size + "|" + St.Bg1.ToArgb() + "|" + St.Bg2.ToArgb();
            if (_gradKey != key)
            {
                _grad?.Dispose();
                _grad = new Bitmap(Math.Max(1, R.Width), Math.Max(1, R.Height), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (var bg = Graphics.FromImage(_grad)) using (var b = new LinearGradientBrush(R, St.Bg1, St.Bg2, 90f)) bg.FillRectangle(b, R);
                _gradKey = key;
            }
            var st = g.Save();
            g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(_grad, new Rectangle(0, 0, R.Width, R.Height), 0, 0, R.Width, R.Height, GraphicsUnit.Pixel);
            g.Restore(st);
        }

        Bitmap _back; string _backKey;
        void DrawBackdrop(Graphics g, Game sel, Rectangle R)
        {
            if (!_blur.TryGetValue(sel.Id, out var bmp))
            {
                bmp = new Bitmap(32, 18);
                using (var bg = Graphics.FromImage(bmp)) { bg.InterpolationMode = InterpolationMode.HighQualityBilinear; Style.Cover(bg, sel.Hero ?? sel.Image, new RectangleF(0, 0, 32, 18)); }
                _blur[sel.Id] = bmp;
            }
            // 늘린 흐린 그림 + 위 그러데이션을 화면 크기 한 장으로 만들어 두고 그대로 찍음 (프레임마다 늘리면 ~20 ms)
            string key = sel.Id + "|" + R.Size + "|" + St.Bg1.ToArgb() + "|" + St.Dark;
            if (_backKey != key)
            {
                _back?.Dispose();
                _back = new Bitmap(R.Width, R.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (var bg = Graphics.FromImage(_back))
                {
                    bg.InterpolationMode = InterpolationMode.HighQualityBilinear; bg.PixelOffsetMode = PixelOffsetMode.Half;
                    bg.DrawImage(bmp, new Rectangle(-R.Width / 20, -R.Height / 20, R.Width * 11 / 10, R.Height * 11 / 10));
                    using (var b = new LinearGradientBrush(R, Color.FromArgb(St.Dark ? 150 : 170, St.Bg1), Color.FromArgb(St.Dark ? 235 : 240, St.Bg1), 90f)) bg.FillRectangle(b, R);
                }
                _backKey = key;
            }
            var st = g.Save();
            g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(_back, new Rectangle(0, 0, R.Width, R.Height), 0, 0, R.Width, R.Height, GraphicsUnit.Pixel);
            g.Restore(st);
        }

        void DrawTop(Graphics g, Rectangle R)
        {
            float y = St.P(34), h = St.P(60);
            // 로고
            var lr = new RectangleF(St.P(60), y + St.P(6), St.P(48), St.P(48));
            using (var p = Style.Round(lr, St.P(13))) using (var b = new LinearGradientBrush(lr, Color.FromArgb(0xFF, 0x5F, 0xA2), Color.FromArgb(0x7B, 0x3D, 0xFF), 45f)) g.FillPath(b, p);
            St.Icon(g, Style.IPlay, 24, Color.White, lr);
            float x = lr.Right + St.P(40);
            // 탭
            string[] tabs = { T("홈"), T("라이브러리"), T("설정") };
            x += St.Glyph(g, "LB", x, y + h / 2, 30) + St.P(18);
            for (int i = 0; i < 3; i++)
            {
                var f = St.F(30, _tab == i);
                float w = St.Measure(g, tabs[i], f) + St.P(36);
                var r = new RectangleF(x, y, w, h);
                _tabRects[i] = r;
                if (_tab == i) St.Fill(g, r, St.Dark ? Color.FromArgb(40, 255, 255, 255) : Color.FromArgb(28, 0, 0, 0), 30);
                St.Str(g, tabs[i], f, _tab == i ? St.Text : St.Sub, r, Style.Center);
                x += w + St.P(8);
            }
            St.Glyph(g, "RB", x + St.P(10), y + h / 2, 30);
            // 오른쪽: 원격 · 패드 · 배터리 · 시계
            float rx = R.Width - St.P(60);
            var clock = DateTime.Now.ToString(I18n.En ? "h:mm tt" : "tt h:mm", I18n.En ? System.Globalization.CultureInfo.GetCultureInfo("en-US") : System.Globalization.CultureInfo.GetCultureInfo("ko-KR"));
            var cf = St.F(30, true); float cw = St.Measure(g, clock, cf) + St.P(28);
            rx -= cw; St.Str(g, clock, cf, St.Text, new RectangleF(rx, y, cw + St.P(20), h));
            void Chip(string glyph, string text, Color? col = null)
            {
                var f = St.F(23); float tw = text == null ? 0 : St.Measure(g, text, f) + St.P(8);
                float w = St.P(40) + tw;
                rx -= w + St.P(28);
                St.Icon(g, glyph, 26, col ?? St.Text, new RectangleF(rx, y, St.P(36), h));
                if (text != null) St.Str(g, text, f, St.Sub, new RectangleF(rx + St.P(40), y, tw + St.P(4), h));
            }
            var bat = SystemCtl.Battery(); if (bat != null) Chip(Style.IBattery, bat);
            Chip(Style.IGame, Hub.Pads == 0 ? T("없음") : Hub.Battery >= 0 ? Menus.BatteryText(Hub.Battery) : Hub.Pads.ToString(), Hub.Pads == 0 ? St.Sub : (Color?)null);
            if (Hub.RemoteNow.Active) Chip(Style.IRemote, Hub.RemoteNow.Host, Style.FaceColors["A"]);
        }

        void DrawHome(Graphics g, Rectangle R)
        {
            float left = St.P(60);
            // 제목: 고른 칸
            string title, sub;
            if (_row == 0 && _col0 < Recent.Count) { var gm = Recent[_col0]; title = gm.Name; sub = SourceName(gm) + (gm.Played > DateTime.MinValue ? "  ·  " + I18n.F("최근 플레이 {0}", I18n.T(Kit.Ago(gm.Played))) : ""); }
            else if (_row == 0) { title = T("라이브러리"); sub = I18n.F("게임 {0}개", _games.Count); }
            else { title = _quick[_col1].label; sub = QuickSub(_quick[_col1].id); }
            St.Str(g, title, St.F(54, true), St.Text, new RectangleF(left, St.P(140), R.Width - left * 2, St.P(80)));
            St.Str(g, sub, St.F(25), St.Sub, new RectangleF(left, St.P(218), R.Width - left * 2, St.P(40)));

            // 1줄: 최근 게임
            float ty = St.P(290), th = St.P(420 * St.Tile), tw = St.P(280 * St.Tile), gap = St.P(26);
            var rec = Recent;
            float wide = St.P(500 * St.Tile);   // 첫 칸은 넓게 (가로 그림)
            float FocusX(int i) => i == 0 ? 0 : wide + gap + (i - 1) * (tw + gap);
            float fx = FocusX(_col0);
            if (fx - _scroll0To > R.Width - left * 2 - tw - St.P(40)) _scroll0To = fx - (R.Width - left * 2 - tw - St.P(40));
            if (fx - _scroll0To < 0) _scroll0To = Math.Max(0, fx - St.P(40));
            if (_col0 == 0) _scroll0To = 0;
            var st = g.Save(); g.SetClip(new RectangleF(0, ty - St.P(30), R.Width, th + St.P(60)));
            for (int i = 0; i < Row0Count; i++)
            {
                float x = left + FocusX(i) - _scroll0, w = i == 0 ? wide : tw;
                if (x > R.Width || x + w < 0) continue;
                var r = new RectangleF(x, ty, w, th);
                bool f = _row == 0 && _col0 == i;
                int ii = i;
                _hits.Add((r, () => { _row = 0; if (_col0 == ii) PadHome(Pad.A, false); else _col0 = ii; }));
                if (i < rec.Count) DrawTile(g, r, rec[i], f, true);
                else DrawIconTile(g, r, Style.ILibrary, T("모든 게임"), f, (I18n.En ? _games.Count.ToString() : _games.Count + "개"));
            }
            g.Restore(st);
            if (rec.Count == 0) St.Str(g, T("게임을 찾지 못했습니다. Steam · Epic 게임은 저절로 보이고, 다른 게임은 '라이브러리 › 게임 추가'로 넣습니다."), St.F(24), St.Sub, new RectangleF(left + wide + gap * 2, ty, R.Width - left * 3 - wide - gap * 2, th), Style.Wrap);

            // 2줄: 빠른 메뉴
            float qy = St.P(770), qw = St.P(196), qh = St.P(150);
            float qfx = _col1 * (qw + gap);
            if (qfx - _scroll1To > R.Width - left * 2 - qw) _scroll1To = qfx - (R.Width - left * 2 - qw);
            if (qfx - _scroll1To < 0) _scroll1To = qfx;
            for (int i = 0; i < _quick.Count; i++)
            {
                var r = new RectangleF(left + i * (qw + gap) - _scroll1, qy, qw, qh);
                bool f = _row == 1 && _col1 == i;
                int ii = i;
                _hits.Add((r, () => { _row = 1; _col1 = ii; Quick(_quick[ii].id); }));
                St.Fill(g, r, f ? St.Surface2 : Color.FromArgb(St.Dark ? 200 : 230, St.Surface), 14);
                if (f) St.FocusRing(g, r, 14);
                St.Icon(g, _quick[i].glyph, 40, f ? St.Accent : St.Text, new RectangleF(r.X, r.Y + St.P(18), r.Width, St.P(64)));
                St.Str(g, _quick[i].label, St.F(24, f), St.Text, new RectangleF(r.X + St.P(8), r.Y + St.P(90), r.Width - St.P(16), St.P(40)), Style.Center);
            }
        }

        static string SourceName(Game g) => g.IsApp ? "" : (g.IsTool ? AppScan.GroupName(g.Source) : Stores.Name(g.Source)) + (string.IsNullOrEmpty(g.Note) ? "" : "  ·  " + g.Note);
        string QuickSub(string id)
        {
            switch (id)
            {
                case "desktop": return T("홈을 닫고 패드를 마우스처럼");
                case "windows": return I18n.F("{0}개 열려 있음 · 전환 · 닫기", SystemCtl.Windows().Count);
                case "res": return Display.Current + (Display.Changed ? "  ·  " + T("바꿈") : "");
                case "sound": { int v = SystemCtl.Volume; return v < 0 ? T("소리 장치 없음") : SystemCtl.Muted ? T("음소거") : I18n.F("볼륨 {0}", v); }
                case "mapping": return T("데스크톱 마우스") + " " + (Mapper.DesktopOn ? T("켜짐") : T("꺼짐")) + "  ·  " + I18n.F("게임 프로필 {0}개", Mapper.Profiles.Count);
                case "remote": return Hub.RemoteNow.Active ? I18n.F("{0} 연결됨", Hub.RemoteNow.Host) : T("원격 연결 없음");
                case "disconnect": return Hub.RemoteNow.Active ? I18n.F("{0} 스트리밍 끝내기 · 게임은 그대로", Hub.RemoteNow.Host) : T("원격 연결 없음");
                case "settings": return T("화면 · 소리 · 컨트롤러 · 키보드 · 원격 · 테마 · 언어");
                case "power": return T("잠금 · 잠자기 · 다시 시작 · 끄기");
                case "exit": return T("Windows 로 돌아가기 (해상도 복원 · PlayNow 끄기)");
            }
            return "";
        }

        void DrawTile(Graphics g, RectangleF r, Game gm, bool focus, bool big)
        {
            float rad = St.Radius;
            if (focus) r = RectangleF.Inflate(r, St.P(6), St.P(9));
            using (var p = Style.Round(r, St.P(rad)))
            {
                var stt = g.Save(); g.SetClip(p, CombineMode.Intersect);
                var img = gm.Image;
                if (gm.Hero != null && (r.Width > r.Height || img == null || img.Width < 200 && img.Height < 200)) img = gm.Hero;   // 넓은 칸 · 표지가 없을 때는 가로 그림
                if (img != null && (img.Width >= 200 || !gm.IsApp && img.Height >= 200)) { Style.Cover(g, img, r); }
                else
                {
                    var c = Style.NameColor(gm.Name);
                    using (var b = new LinearGradientBrush(r, c, St.Dark ? Color.FromArgb(c.R / 3, c.G / 3, c.B / 3) : Color.FromArgb(Math.Min(255, c.R + 60), Math.Min(255, c.G + 60), Math.Min(255, c.B + 60)), 60f)) g.FillRectangle(b, r);
                    if (img != null) g.DrawImage(img, r.X + r.Width / 2 - St.P(48), r.Y + r.Height * 0.32f - St.P(48), St.P(96), St.P(96));
                    else St.Str(g, (gm.Name ?? "?").Substring(0, 1).ToUpperInvariant(), St.F(110, true), Color.FromArgb(220, 255, 255, 255), new RectangleF(r.X, r.Y, r.Width, r.Height * 0.66f), Style.Center);
                }
                // 아래 이름 띠
                var band = new RectangleF(r.X, r.Bottom - St.P(84), r.Width, St.P(84));
                using (var b = new LinearGradientBrush(band, Color.FromArgb(0, 0, 0, 0), Color.FromArgb(200, 0, 0, 0), 90f)) g.FillRectangle(b, band);
                bool small = r.Width < St.P(200);
                if (gm.Note == AppScan.SteamOsNote)
                {   // SteamOS 를 돌리는 가상 머신 · 배포판 표시
                    var bf = St.F(small ? 15 : 18, true); var bw = St.Measure(g, "SteamOS", bf) + St.P(20);
                    var br = new RectangleF(r.X + St.P(10), r.Y + St.P(10), bw, St.P(small ? 26 : 32));
                    St.Fill(g, br, Color.FromArgb(230, 0x1A, 0x9F, 0xFF), 8); St.Str(g, "SteamOS", bf, Color.White, br, Style.Center);
                }
                St.Str(g, gm.Name, St.F(big ? 25 : small ? 17 : 21, true), Color.White, new RectangleF(r.X + St.P(small ? 10 : 16), r.Bottom - St.P(small ? 46 : 54), r.Width - St.P(small ? 20 : 32), St.P(small ? 38 : 44)));
                g.Restore(stt);
            }
            if (focus) St.FocusRing(g, r, rad);
        }

        void DrawIconTile(Graphics g, RectangleF r, string glyph, string label, bool focus, string sub = null)
        {
            if (focus) r = RectangleF.Inflate(r, St.P(6), St.P(9));
            St.Fill(g, r, focus ? St.Surface2 : Color.FromArgb(St.Dark ? 210 : 235, St.Surface), St.Radius);
            if (focus) St.FocusRing(g, r, St.Radius);
            St.Icon(g, glyph, 64, focus ? St.Accent : St.Text, new RectangleF(r.X, r.Y + r.Height * 0.28f, r.Width, St.P(90)));
            var lf = St.F(26, true);
            if (St.Measure(g, label, lf) > r.Width - St.P(24)) lf = St.F(21, true);
            St.Str(g, label, lf, St.Text, new RectangleF(r.X + St.P(10), r.Y + r.Height * 0.28f + St.P(100), r.Width - St.P(20), St.P(44)), Style.Center);
            if (sub != null) St.Str(g, sub, St.F(21), St.Sub, new RectangleF(r.X + St.P(10), r.Y + r.Height * 0.28f + St.P(146), r.Width - St.P(20), St.P(36)), Style.Center);
        }

        void DrawLib(Graphics g, Rectangle R)
        {
            float left = St.P(60), top = St.P(150), tw = St.P(220), th = St.P(330), gap = St.P(28);
            int c = Cols; int n = _lib.Count + 1;
            bool grp = AppScan.IsGroup(_filter);
            var title = Selected?.Name ?? (grp ? T("바로가기 추가") : T("열린 창에서 추가"));
            float chipsW = DrawChips(g, new RectangleF(left, top - St.P(40), R.Width - left * 2, St.P(50)));
            float titleX = left + chipsW + St.P(30);
            if (R.Width - left - titleX > St.P(160)) St.Str(g, title, St.F(26, true), St.Text, new RectangleF(titleX, top - St.P(36), R.Width - left - titleX, St.P(44)), Style.Right);
            float areaTop = top + St.P(30), areaH = R.Height - areaTop - St.P(110);
            int row = _libIdx / c;
            // 줄 단위로 넘김: 맨 위 줄이 반쯤 잘려 보이지 않게
            int vis = Math.Max(1, (int)((areaH - St.P(20) + gap) / (th + gap)));
            int top0 = (int)Math.Round(_libScrollTo / (th + gap));
            if (row < top0) top0 = row; else if (row > top0 + vis - 1) top0 = row - vis + 1;
            _libScrollTo = top0 * (th + gap);
            float gridW = c * tw + (c - 1) * gap, x0 = (R.Width - gridW) / 2;
            var st = g.Save(); g.SetClip(new RectangleF(0, areaTop - St.P(20), R.Width, areaH + St.P(40)));
            for (int i = 0; i < n; i++)
            {
                float x = x0 + (i % c) * (tw + gap), y = areaTop + St.P(10) + (i / c) * (th + gap) - _libScroll;
                if (y > R.Height || y + th < areaTop - St.P(30)) continue;
                var r = new RectangleF(x, y, tw, th);
                bool f = i == _libIdx; int ii = i;
                _hits.Add((r, () => { if (_libIdx == ii) PadLib(Pad.A, false); else _libIdx = ii; }));
                if (i == 0) DrawIconTile(g, r, Style.IAdd, grp ? T("바로가기 추가") : T("게임 추가"), f, grp ? T("VM · 파일 · 주소") : T("열린 창에서"));
                else DrawTile(g, r, _lib[i - 1], f, false);
            }
            g.Restore(st);
        }

        /// <summary>라이브러리 분류 탭 줄 (LT RT · Y 로 바꿈, 눌러도 됨). 그린 너비를 돌려줌</summary>
        float DrawChips(Graphics g, RectangleF area)
        {
            var fs = Filters();
            var f = St.F(22, true);
            var items = fs.Select(id =>
            {
                int cnt = id == "all" ? _games.Count : AppScan.IsGroup(id) ? _tools.Count(t => t.Source == id) : _games.Count(x => x.Source == id);
                var label = FilterName(id) + "  " + cnt;
                return (id, label, w: St.Measure(g, label, f) + St.P(34));
            }).ToList();
            float gap = St.P(10), total = items.Sum(x => x.w) + gap * (items.Count - 1);
            // 다 안 들어가면 고른 탭이 보이게 앞쪽을 건너뜀
            int first = 0; int sel = Math.Max(0, items.FindIndex(x => x.id == _filter));
            while (first < sel && items.Skip(first).Take(sel - first + 1).Sum(x => x.w + gap) > area.Width - St.P(60)) first++;
            float x0 = area.X, used = 0;
            if (first > 0) { St.Str(g, "‹", St.F(26, true), St.Sub, new RectangleF(x0, area.Y, St.P(24), area.Height), Style.Center); x0 += St.P(28); }
            x0 += St.Glyph(g, "LT", x0, area.Y + area.Height / 2, 30) + St.P(12);
            for (int i = first; i < items.Count; i++)
            {
                var it = items[i];
                if (x0 + it.w > area.Right - St.P(50)) { St.Str(g, "›", St.F(26, true), St.Sub, new RectangleF(x0, area.Y, St.P(24), area.Height), Style.Center); x0 += St.P(28); break; }
                var r = new RectangleF(x0, area.Y, it.w, area.Height);
                bool on = it.id == _filter; var id = it.id;
                if (on) St.Fill(g, r, St.Accent, 25); else St.Fill(g, r, Color.FromArgb(St.Dark ? 60 : 30, St.Dark ? Color.White : Color.Black), 25);
                St.Str(g, it.label, f, on ? Color.White : St.Text, r, Style.Center);
                _hits.Add((r, () => { _filter = id; ApplyFilter(); _libIdx = 0; }));
                x0 += it.w + gap;
            }
            x0 += St.Glyph(g, "RT", x0 + St.P(2), area.Y + area.Height / 2, 30);
            used = x0 - area.X;
            return used;
        }

        void DrawSettings(Graphics g, Rectangle R)
        {
            float left = St.P(60), top = St.P(150);
            St.Str(g, T("설정"), St.F(48, true), St.Text, new RectangleF(left, top - St.P(10), St.P(600), St.P(70)));
            var cr = new RectangleF(left, top + St.P(80), St.P(420), R.Height - top - St.P(200));
            var or = new RectangleF(cr.Right + St.P(50), top + St.P(80), Math.Min(St.P(1100), R.Width - cr.Right - St.P(110)), cr.Height);
            _cats.Index = _catIdx;
            _cats.Draw(g, St, cr, _setPane == 0);
            // 지금 열린 카테고리 옆 막대: 목록이 실제로 그린 그 줄 위치 (스크롤 · 줄 높이 반영)
            if (_setPane == 1 && _cats.RowRect(St, cr, _catIdx) is RectangleF row)
            {
                var st0 = g.Save(); g.SetClip(cr);
                St.Fill(g, new RectangleF(cr.X, row.Y + St.P(8), St.P(6), row.Height - St.P(16)), St.Accent, 3);
                g.Restore(st0);
            }
            _opts.Draw(g, St, or, _setPane == 1);
            _hits.Add((cr, () => { var p = PointToClient(Cursor.Position); if (_cats.Click(St, cr, p)) { _catIdx = _cats.Index; } }));
            _hits.Add((or, () => { var p = PointToClient(Cursor.Position); _setPane = 1; _opts.Click(St, or, p); }));
        }

        protected override void Dispose(bool disposing) { if (disposing) { AppScan.Changed -= OnToolsChanged; Boot.HealthChanged -= OnStatusChanged; Upnp.Changed -= OnStatusChanged; _clock.Dispose(); foreach (var b in _blur.Values) b.Dispose(); } base.Dispose(disposing); }
    }
}
