// PC 설정 창 (마우스 · 키보드용): 상태 · 게임 · 키 맵핑 · 원격 · 화면 · 성능 · 설정
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace PlayNow
{
    public sealed class MainForm : KitForm
    {
        public static MainForm Current;
        static bool _demo;
        readonly Timer _live = new Timer { Interval = 250 };
        Action _liveAction;
        string _profile = Mapper.Desktop;

        public MainForm() : base(1120, 780)
        {
            Current = this;
            AddPage("home", "상태", "", BuildHome);
            AddPage("games", "게임", "", BuildGames);
            AddPage("mapping", "키 맵핑", "", BuildMapping);
            AddPage("remote", "원격 · 화면", "", BuildRemote);
            AddPage("tune", "성능 · 호환", "", BuildTune);
            AddSettingsPage();
            ExtraSettings = BuildExtraSettings;
            _live.Tick += (s, e) => _liveAction?.Invoke();
            FormClosed += (s, e) => { _live.Dispose(); if (Current == this) Current = null; };
        }
        public static void Demo() { _demo = true; }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Program.StartHidden && !DevShot.On) { Program.StartHidden = false; BeginInvoke(new Action(Hide)); }
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!Ui.Quitting && !Rebuilding && !DevShot.On && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; Hide();
                if (!Kit.GetBool("tray.told", false)) { Kit.Set("tray.told", true); Ui.Notify(I18n.T("알림 영역에서 계속 동작합니다. 컨트롤러의 가이드 버튼(또는 Back + Start)으로 메뉴를 엽니다.")); }
                return;
            }
            base.OnFormClosing(e);
        }
        // PlayNow Host 버전 · 업데이트 · 폰 앱 버전
        void HostVersionRows(TCard hc, bool running)
        {
            if (_demo) return;
            string inst = HostUpdate.Installed();
            var lr = HostUpdate.LastResult();
            var status = L.Text("", true);
            void Show(string latest)
            {
                string t = inst.Length == 0 ? I18n.T("버전을 모릅니다 (Host 를 켜 주세요)") : "v" + inst;
                if (!string.IsNullOrEmpty(latest)) t += HostUpdate.Cmp(latest, inst) > 0 ? "  →  " + I18n.F("새 버전 v{0}", latest) : "  · " + I18n.T("최신");
                if (inst.Length > 0 && HostUpdate.InstalledCompat() < HostUpdate.NeedCompat) t += "\n" + I18n.T("이 Host 는 오래되어 스트리밍 소리 · 시작 화면 고르기 · 폰 컨트롤러 수정 · 원격 업데이트가 안 됩니다. 업데이트하세요.");
                if (lr.state == "failed") t += "\n" + I18n.T("지난 업데이트 실패: ") + lr.message;
                status.Text = t;
            }
            Show(HostUpdate.Found?.Version);
            var chk = new TButton("업데이트 확인", BtnKind.Normal, "");
            var go = new TButton("업데이트", BtnKind.Primary, "");
            go.Visible = HostUpdate.Found != null && HostUpdate.Cmp(HostUpdate.Found.Version, inst) > 0;
            chk.Click += (s, e) =>
            {
                chk.Enabled = false; status.Text = I18n.T("확인하는 중…");
                new System.Threading.Thread(() =>
                {
                    var r = HostUpdate.Latest(out string err);
                    BeginInvoke(new Action(() =>
                    {
                        chk.Enabled = true;
                        if (r == null) { status.Text = I18n.T("확인하지 못했습니다: ") + err; return; }
                        HostUpdate.Found = r; Show(r.Version);
                        go.Visible = HostUpdate.Cmp(r.Version, inst) > 0;
                    }));
                }) { IsBackground = true }.Start();
            };
            go.Click += (s, e) => UpdateHost(status, go, chk);
            Row(hc, "Host 버전", L.Row(status, chk, go));
            var phone = HostUpdate.Phone();
            if (phone.name.Length > 0)
            {
                string pt = phone.name + " · PlayNow for Android " + (phone.version.Length > 0 ? "v" + phone.version : "?");
                bool old = phone.compat < HostUpdate.PhoneCompat;
                if (old) pt += "\n" + I18n.T("폰 앱이 오래되었습니다. 다음 연결 때 업데이트를 묻게 할 수 있습니다.");
                var ask = new TButton("폰에 업데이트 요청", old ? BtnKind.Primary : BtnKind.Normal, "");
                ask.Click += (s, e) => Dialogs.Info(this, HostUpdate.AskPhoneUpdate(true) ? I18n.T("폰이 다음에 연결하면 업데이트를 묻습니다 (설치는 폰에서 확인)") : I18n.T("PlayNow Host 0.1.4 이상에서 쓸 수 있습니다"));
                Row(hc, "폰 앱", L.Row(L.Text(pt, true), ask));
            }
        }

        void UpdateHost(Control status, TButton go, TButton chk)
        {
            var hi = Remote.HostInfo();
            bool streaming = hi.state == "streaming";
            if (streaming && !Dialogs.Confirm(this, I18n.T("지금 스트리밍 중입니다. 업데이트하면 연결이 끊깁니다. 계속할까요?"), "업데이트")) return;
            go.Enabled = chk.Enabled = false;
            if (HostUpdate.HostCanSelfUpdate)
            {
                // Host 서비스가 스스로 (관리자 확인 없음). 1초마다 진행 상황
                var r = HostUpdate.HostStart("install", streaming);
                string startErr = System.Text.RegularExpressions.Regex.Match(r, "\"error\"\\s*:\\s*\"([^\"]*)\"").Groups[1].Value;
                if (startErr.Length > 0) { status.Text = I18n.T("시작하지 못했습니다: ") + startErr; go.Enabled = chk.Enabled = true; return; }
                string before = HostUpdate.Installed(); int n = 0;
                var t = new Timer { Interval = 1000 };
                t.Tick += (s, e) =>
                {
                    n++;
                    var j = HostUpdate.HostState(); var st = HostUpdate.State(j);
                    var last = HostUpdate.LastResult();
                    bool finished = (last.state == "done" || last.state == "failed") && n > 3 && (HostUpdate.Installed() != before || last.state == "failed");
                    if (finished || n > 300)
                    {
                        t.Stop();
                        status.Text = last.state == "done" ? I18n.F("업데이트했습니다: v{0}", HostUpdate.Installed()) : I18n.T("업데이트 실패: ") + last.message;
                        go.Enabled = chk.Enabled = true; go.Visible = last.state != "done";
                        return;
                    }
                    if (j.Length == 0 || last.state == "installing") status.Text = I18n.T("PlayNow Host 를 바꿔 넣는 중… ") + last.message;
                    else if (st == "downloading") status.Text = I18n.F("받는 중… {0}%", HostUpdate.Progress(j));
                    else if (st == "failed") { t.Stop(); status.Text = I18n.T("업데이트 실패: ") + HostUpdate.Message(j); go.Enabled = chk.Enabled = true; }
                    else status.Text = I18n.T("업데이트 중… ") + HostUpdate.Message(j);
                };
                t.Start();
                return;
            }
            // 오래된 Host: 관리자 확인 한 번
            if (!Dialogs.Confirm(this, I18n.T("이 Host 는 스스로 업데이트하지 못해 관리자 권한을 한 번 묻습니다 (Windows 의 '예'). 설정 · 앱 목록 · 페어링은 그대로입니다."), "업데이트")) { go.Enabled = chk.Enabled = true; return; }
            status.Text = I18n.T("업데이트 중… (관리자 확인 창을 확인하세요)");
            new System.Threading.Thread(() =>
            {
                bool ok = Kit.RelaunchElevated("--update-host" + (streaming ? " --force" : ""), true);
                var last = HostUpdate.LastResult();
                BeginInvoke(new Action(() =>
                {
                    status.Text = last.state == "done" ? I18n.F("업데이트했습니다: v{0}", HostUpdate.Installed()) : !ok && last.state == "" ? I18n.T("관리자 확인을 하지 않아 업데이트하지 않았습니다") : I18n.T("업데이트 실패: ") + last.message;
                    go.Enabled = chk.Enabled = true; go.Visible = last.state != "done";
                }));
            }) { IsBackground = true }.Start();
        }

        // ── PlayNow Host 관리: 설치 · 찾기 · 권한 · 삭제 ──
        void InstallHost(bool again)
        {
            if (!Dialogs.Confirm(this, I18n.F("PlayNow Host 최신 버전을 받아 PlayNow 폴더 ({0}) 에 설치합니다. 압축 해제 · 서비스 · 방화벽 · 가상 패드 드라이버까지 자동이며, 관리자 권한을 한 번 묻습니다.", HostSetup.HomeDir) + (again ? "\n\n" + I18n.T("설정 · 앱 목록 · 짝지은 기기는 그대로 둡니다.") : ""), again ? "다시 설치" : "설치")) return;
            HostSetup.Result("", "");
            bool ok = false;
            Dialogs.Progress(this, I18n.T("PlayNow Host 설치"), async (report, ct) =>
            {
                var t = System.Threading.Tasks.Task.Run(() => ok = Kit.RelaunchElevated("--install-host", true));
                while (!t.IsCompleted)
                {
                    var r = HostSetup.LastResult();
                    report(-1, r.state == "" ? I18n.T("관리자 확인 창을 확인하세요") : I18n.T(r.state == "downloading" ? "받는 중… " : "설치하는 중… ") + r.message);
                    await System.Threading.Tasks.Task.Delay(400);
                }
            }, false);
            var last = HostSetup.LastResult();
            HostSetup.Refresh();
            if (last.state == "done") Dialogs.Info(this, I18n.T("PlayNow Host 를 설치했습니다. 이제 기기를 연결 (PIN) 하세요."));
            else Dialogs.Error(this, !ok && last.state == "" ? I18n.T("관리자 확인을 하지 않아 설치하지 않았습니다") : I18n.T("설치 실패: ") + last.message);
            RefreshPage();
        }

        void ScanHost()
        {
            List<string> found = null;
            Dialogs.Progress(this, I18n.T("PlayNow Host 찾는 중"), async (report, ct) => { report(-1, I18n.T("디스크를 살펴보는 중…")); found = await System.Threading.Tasks.Task.Run(() => HostSetup.Scan()); }, false);
            if (found == null || found.Count == 0) { Dialogs.Info(this, I18n.T("playnowhost.exe 를 찾지 못했습니다. '직접 지정' 으로 폴더를 고르거나 '받아서 설치' 하세요.")); return; }
            int i = found.Count == 1 ? (Dialogs.Confirm(this, I18n.F("여기서 찾았습니다:\n{0}\n\n이 Host 를 쓸까요?", found[0]), "쓰기") ? 0 : -1) : Dialogs.Pick(this, I18n.T("쓸 PlayNow Host 를 고르세요"), found);
            if (i < 0) return;
            HostSetup.SetManual(found[i]);
            OfferMove(found[i]);
            RefreshPage();
        }

        void PickHost()
        {
            using (var d = new OpenFileDialog { Title = I18n.T("playnowhost.exe 고르기"), Filter = "PlayNow Host|playnowhost.exe", CheckFileExists = true })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (!HostSetup.SetManual(d.FileName)) { Dialogs.Error(this, I18n.T("PlayNow Host 가 아닙니다")); return; }
                OfferMove(Path.GetDirectoryName(d.FileName));
            }
            RefreshPage();
        }

        // Host 는 PlayNow 와 같은 폴더에 있어야 함: 다른 곳이면 옮기기 (설정은 가져감)
        void OfferMove(string dir)
        {
            if (HostSetup.InPlace(dir)) return;
            if (Dialogs.Confirm(this, I18n.F("PlayNow Host 는 PlayNow 폴더 ({0}) 안에 있어야 업데이트 · 삭제 · 연결이 맞게 됩니다. 지금 옮길까요? (최신 버전으로 다시 설치하고 설정 · 짝지은 기기는 가져옵니다)", HostSetup.HomeDir), "옮기기", "나중에"))
                InstallHost(true);
        }

        void RemoveHost()
        {
            if (!Dialogs.Confirm(this, I18n.T("PlayNow Host 와 그 데이터 (설정 · 앱 목록 · 짝지은 기기 · 로그) 를 모두 지웁니다. 기기는 다시 연결해야 합니다. 관리자 권한을 한 번 묻습니다."), "삭제", "취소", true)) return;
            bool ok = Kit.RelaunchElevated("--uninstall-host", true);
            HostSetup.Refresh();
            Dialogs.Info(this, ok && HostSetup.Find(true).Length == 0 ? I18n.T("PlayNow Host 를 지웠습니다") : I18n.T("지우지 못했습니다"));
            RefreshPage();
        }

        void DevicePerms()
        {
            var st = HostLink.Clients();
            if (st == null) { Dialogs.Error(this, I18n.T("PlayNow Host 에 연결하지 못했습니다. Host 가 켜져 있는지 확인하세요.")); return; }
            Dialogs.Custom(this, I18n.T("기기 권한"), I18n.T("기기마다 할 수 있는 일을 고릅니다. 바꾸면 바로 저장됩니다."), new[] { "닫기" }, box =>
            {
                var nf = new TCheck("새로 연결하는 기기에 모든 권한 주기") { Checked = st.NewFull };
                nf.CheckedChanged += (s, e) =>
                {
                    if (nf.Checked && !st.NewFull)
                    {
                        var typed = Dialogs.Input(box, I18n.F("⚠ 새로 연결하는 기기가 이 PC 의 모든 제어권 (키보드 · 마우스 · 클립보드 · 파일 · 명령 실행 · 앱 실행) 을 갖습니다. 아는 기기만 연결하세요.\n\n동의하면 '{0}' 를 그대로 입력하세요.", I18n.T("모든 권한에 동의합니다")));
                        if (typed == null || typed.Trim() != I18n.T("모든 권한에 동의합니다")) { nf.Checked = false; return; }
                    }
                    var r = HostLink.SetNewFull(nf.Checked); if (r != null) st.NewFull = r.NewFull;
                };
                box.Body.Controls.Add(nf);
                if (st.Clients.Count == 0) box.Body.Controls.Add(L.Text(I18n.T("짝지은 기기가 없습니다"), true));
                foreach (var c in st.Clients)
                {
                    var card = new TCard(c.Name);
                    foreach (var b in HostLink.PermBits)
                    {
                        var cb = new TCheck(b.ko) { Checked = (c.Perm & b.bit) != 0 };
                        var bit = b.bit; var cl = c;
                        cb.CheckedChanged += (s, e) => { cl.Perm = cb.Checked ? cl.Perm | bit : cl.Perm & ~bit; HostLink.SetPerm(cl.Uuid, cl.Perm); };
                        Full(card, cb);   // 카드 안 목록 칸에 한 줄씩 (card.Controls 에 바로 넣으면 제목 위에 겹침)
                    }
                    var un = new TButton("연결 해제", BtnKind.Danger, "");
                    var cc = c;
                    un.Click += (s, e) => { if (Dialogs.Confirm(box, I18n.F("{0} 의 연결을 지웁니다. 다시 쓰려면 PIN 으로 연결해야 합니다.", cc.Name), "해제", "취소", true)) { HostLink.Unpair(cc.Uuid); card.Visible = false; } };
                    Full(card, un);
                    box.Body.Controls.Add(card);
                }
            }, 620);
        }

        protected override void OnLeavePage(string key) { _live.Stop(); _liveAction = null; base.OnLeavePage(key); }

        // ── 상태 ──
        void BuildHome(FlowLayoutPanel f)
        {
            Header(f, "콘솔처럼, 게임패드로 PC 를", "원격 플레이(Sunshine · Apollo · Parsec)나 TV 앞에서 패드 하나로 게임 · 메뉴 · 글자 입력 · 설정까지. 원격이 연결되고 패드가 있으면 콘솔 홈이 저절로 열립니다.");
            var c = new TCard("지금");
            var pads = L.Text(""); var remote = L.Text(""); var res = L.Text(""); var map = L.Text("", true);
            Row(c, "컨트롤러", pads); Row(c, "원격 플레이", remote); Row(c, "해상도", res); Row(c, "키 맵핑", map);
            f.Controls.Add(c);
            void Tick()
            {
                if (pads.IsDisposed) return;
                if (_demo) { pads.Text = I18n.T("1개 연결됨 · 배터리 보통"); remote.Text = I18n.F("{0} 연결됨", "Apollo · Artemis"); res.Text = "1920×1080 · 60Hz"; map.Text = I18n.T("데스크톱 프로필 (스틱 = 마우스)"); return; }
                pads.Text = Hub.Pads == 0 ? I18n.T("연결된 컨트롤러가 없습니다") : I18n.F("{0}개 연결됨 · 배터리 {1}", Hub.Pads, Menus.BatteryText(Hub.Battery));
                remote.Text = Hub.RemoteNow.Active ? I18n.F("{0} 연결됨", Hub.RemoteNow.Host) : I18n.T("원격 연결 없음");
                res.Text = Display.Current + (Display.Changed ? "  ·  " + I18n.T("PlayNow 가 바꿈") : "");
                var p = Hub.Map?.Profile;
                map.Text = p == null ? I18n.T("쉼 (PlayNow 화면이 열려 있거나, 전체 화면 게임 · 꺼짐)") : p == Mapper.Desktop ? I18n.T("데스크톱 프로필 (스틱 = 마우스)") : I18n.F("게임 프로필: {0}", p);
            }
            _liveAction = Tick; _live.Start(); Tick();

            var o = new TCard("열기", "패드: 가이드 버튼 짧게 = 가이드 메뉴 · 꾹 = 홈 · Back + Start = 가이드 메뉴 · Back + Y = 화상 키보드");
            var home = new TButton("콘솔 홈 열기", BtnKind.Primary, ""); home.Click += (s, e) => { if (!_demo) Ui.ShowHome(0); };
            var guide = new TButton("가이드 메뉴", BtnKind.Normal, ""); guide.Click += (s, e) => { if (!_demo) Ui.ShowGuide(); };
            var kb = new TButton("화상 키보드", BtnKind.Normal, ""); kb.Click += (s, e) => { if (!_demo) Ui.ShowKeyboard(); };
            Full(o, L.Row(home, guide, kb));
            f.Controls.Add(o);
            if (!_demo && System.Diagnostics.Process.GetProcessesByName("ControlNow").Length > 0)
            {
                var w = new TCard("ControlNow 가 켜져 있습니다", "둘 다 패드를 마우스로 바꾸면 커서가 두 배로 움직입니다. ControlNow 를 끄거나, 여기 '키 맵핑'에서 데스크톱 마우스 모드를 끄세요.");
                f.Controls.Add(w);
            }
        }

        // ── 게임 ──
        void BuildGames(FlowLayoutPanel f)
        {
            Header(f, "게임", "켠 스토어의 게임은 저절로 보입니다 (기본은 Steam 만). 다른 게임 · 에뮬레이터 · 앱은 실행 파일을 추가하세요. 최근에 한 게임이 홈 앞쪽에 옵니다.");
            var endc = new TCard("게임이 끝나면", "PlayNow 홈 · Steam 전체 화면 · Windows 전체 화면 게임 모드로 돌아가기, 스트리밍 연결 끊기, 아무것도 안 함. 기억하기 = 게임을 연 곳으로.");
            var endPick = new TCombo(360, GameWatch.Actions.Select(a => (object)GameWatch.Name(a)).ToArray()) { SelectedIndex = Array.IndexOf(GameWatch.Actions, GameWatch.Action) };
            endPick.SelectedIndexChanged += (s, e) => { if (!_demo) GameWatch.Action = GameWatch.Actions[Math.Max(0, endPick.SelectedIndex)]; };
            Row(endc, "할 일", endPick);
            f.Controls.Add(endc);
            var stc = new TCard("목록 설정 · 스토어", "게임 목록에 보일 스토어를 고릅니다.");
            foreach (var st in Stores.All)
            {
                var id = st.id;
                var cb = new TCheck(st.name) { Checked = _demo ? id == "steam" : Stores.On(id) };
                cb.CheckedChanged += (s, e) => { if (_demo) return; Stores.Set(id, cb.Checked); Library.All(true); RefreshPage(); };
                Full(stc, cb);
            }
            f.Controls.Add(stc);
            var games = _demo ? Library.DemoList().Take(8).ToList() : Library.Visible(true);
            var c = new TCard(I18n.F("목록 ({0})", games.Count));
            foreach (var g in games.Take(60))
            {
                var gg = g;
                var hide = new TButton(gg.Source == "manual" ? "지우기" : "숨기기", BtnKind.Normal, "");
                hide.Click += (s, e) => { Library.Hide(gg); RefreshPage(); };
                Row(c, Stores.Name(gg.Source), L.Row(L.Text(gg.Name), hide));
            }
            if (games.Count == 0) Full(c, L.Text(_demo ? "Steam · Celeste\nSteam · Hades\nEpic · Rocket League" : I18n.T("찾은 게임이 없습니다."), true));
            f.Controls.Add(c);
            var a = new TCard("추가");
            var add = new TButton("실행 파일 추가…", BtnKind.Primary, "");
            add.Click += (s, e) =>
            {
                using (var d = new OpenFileDialog { Filter = I18n.T("프로그램") + " (*.exe;*.lnk;*.url)|*.exe;*.lnk;*.url", Title = I18n.T("게임 · 앱 고르기") })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    var name = Dialogs.Input(this, I18n.T("홈에 보일 이름"), System.IO.Path.GetFileNameWithoutExtension(d.FileName));
                    if (string.IsNullOrWhiteSpace(name)) return;
                    Library.AddManual(name.Trim(), d.FileName); RefreshPage();
                }
            };
            var unhide = new TButton("숨긴 게임 모두 보이기", BtnKind.Normal, ""); unhide.Click += (s, e) => { Kit.Set("games.hidden", null); Library.All(true); RefreshPage(); };
            Full(a, L.Row(add, unhide));
            f.Controls.Add(a);
            ToolsCard(f);
        }

        // ── 에뮬레이터 · 가상화 · 원격 (자동으로 찾은 것 + 바로가기) ──
        void ToolsCard(FlowLayoutPanel f)
        {
            var items = _demo ? AppScan.DemoItems() : AppScan.Items();
            var c = new TCard("에뮬레이터 · 가상화 · 원격", "설치된 에뮬레이터 · 가상 머신(SteamOS 포함) · WSL · 원격 프로그램을 저절로 찾아 홈 › 라이브러리에 분류 탭으로 보여 줍니다. 패드로는 항목에서 X = 옵션 (고정 · 바로가기 · 이름 · 지우기).");
            foreach (var grp in AppScan.Groups)
            {
                var l = items.Where(x => x.Source == grp).ToList();
                Row(c, AppScan.GroupName(grp), L.Text(l.Count == 0 ? I18n.T("찾은 것 없음") : string.Join(" · ", l.Take(14).Select(x => x.Name)) + (l.Count > 14 ? " …" : ""), l.Count == 0, 640));
            }
            foreach (var u in items.Where(x => x.Kind == "user"))
            {
                var uu = u;
                var del = new TButton("지우기", BtnKind.Normal, "");
                del.Click += (s, e) => { if (_demo) return; AppScan.RemoveUser(uu); RefreshPage(); };
                Row(c, AppScan.GroupName(uu.Source), L.Row(L.Text(uu.Name + "  ·  " + uu.Launch, false, 520), del));
            }
            var rescan = new TButton(AppScan.Scanning ? "찾는 중…" : "다시 찾기", BtnKind.Normal, "");
            rescan.Click += async (s, e) => { if (_demo) return; rescan.Enabled = false; await System.Threading.Tasks.Task.Run(() => AppScan.ScanNow()); RefreshPage(); };
            var addB = new TButton("바로가기 추가…", BtnKind.Primary, "");
            addB.Click += (s, e) =>
            {
                if (_demo) return;
                using (var d = new OpenFileDialog { Filter = I18n.T("프로그램") + " (*.exe;*.lnk;*.bat;*.cmd;*.url)|*.exe;*.lnk;*.bat;*.cmd;*.url", Title = I18n.T("프로그램 고르기") })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    int gi = Dialogs.Pick(this, I18n.T("어느 탭에 넣을까요?"), AppScan.Groups.Select(AppScan.GroupName).ToList());
                    if (gi < 0) return;
                    var args = Dialogs.Input(this, I18n.T("실행 인자 (없으면 비워 둠)"), "");
                    if (args == null) return;
                    var name = Dialogs.Input(this, I18n.T("홈에 보일 이름"), System.IO.Path.GetFileNameWithoutExtension(d.FileName));
                    if (string.IsNullOrWhiteSpace(name)) return;
                    AppScan.AddUser(AppScan.Groups[gi], name.Trim(), AppScan.Q(d.FileName) + (string.IsNullOrWhiteSpace(args) ? "" : " " + args.Trim()), d.FileName);
                    RefreshPage();
                }
            };
            Full(c, L.Row(addB, rescan));
            f.Controls.Add(c);
        }

        // ── 키 맵핑 ──
        void BuildMapping(FlowLayoutPanel f)
        {
            Header(f, "키 맵핑", "패드를 마우스 · 키보드로. '데스크톱'은 게임이 앞에 없을 때, 게임 프로필은 그 프로그램이 앞에 있을 때만 씁니다 (패드를 지원하지 않는 게임용).");
            var top = new TCard(null);
            var on = new TCheck("데스크톱 마우스 모드 (게임이 앞에 없으면 스틱 = 마우스 · A = 클릭)") { Checked = Mapper.DesktopOn };
            on.CheckedChanged += (s, e) => { if (!_demo) Mapper.DesktopOn = on.Checked; };
            var gon = new TCheck("게임 프로필 쓰기") { Checked = Mapper.GamesOn };
            gon.CheckedChanged += (s, e) => { if (!_demo) Mapper.GamesOn = gon.Checked; };
            Full(top, on); Full(top, gon);
            var names = new List<string> { Mapper.Desktop }; names.AddRange(Mapper.Profiles);
            if (!names.Contains(_profile)) _profile = Mapper.Desktop;
            var pick = new TCombo(320, names.Select(n => (object)Menus.ProfileName(n)).ToArray()) { SelectedIndex = names.IndexOf(_profile) };
            pick.SelectedIndexChanged += (s, e) => { _profile = names[Math.Max(0, pick.SelectedIndex)]; RefreshPage(); };
            var add = new TButton("새 게임 프로필…", BtnKind.Normal, "");
            add.Click += (s, e) =>
            {
                var exe = Dialogs.Input(this, I18n.T("게임 실행 파일 이름 (예: eldenring.exe). 게임을 켠 채 패드 가이드 › 이 게임 키 맵핑으로도 만들 수 있습니다."), "");
                if (string.IsNullOrWhiteSpace(exe)) return;
                Mapper.AddProfile(exe); _profile = Mapper.Norm(exe); RefreshPage();
            };
            var del = new TButton("이 프로필 지우기", BtnKind.Normal, ""); del.Visible = _profile != Mapper.Desktop;
            del.Click += (s, e) => { if (Dialogs.Confirm(this, I18n.F("'{0}' 프로필을 지울까요?", _profile), "지우기", "취소", true)) { Mapper.RemoveProfile(_profile); _profile = Mapper.Desktop; RefreshPage(); } };
            Row(top, "프로필", L.Row(pick, add, del));
            f.Controls.Add(top);

            string prof = _profile;
            var roles = Mapper.StickRoles; object[] roleNames = { I18n.T("마우스"), I18n.T("스크롤"), I18n.T("방향키"), "WASD", I18n.T("없음") };
            var c = new TCard(Menus.ProfileName(prof));
            foreach (var left in new[] { true, false })
            {
                bool l = left;
                var cb = new TCombo(200, roleNames) { SelectedIndex = Math.Max(0, Array.IndexOf(roles, Mapper.Stick(prof, l))) };
                cb.SelectedIndexChanged += (s, e) => { if (!_demo) Mapper.SetStick(prof, l, roles[cb.SelectedIndex]); };
                Row(c, l ? "왼쪽 스틱" : "오른쪽 스틱", cb);
            }
            var types = Actions.Types; var macros = Macros.All.Keys.ToList();
            foreach (var p in Mapper.Buttons)
            {
                var pad = p;
                Actions.Split(Mapper.Binding(prof, p), out var ty, out var val);
                var type = new TCombo(190, types.Select(x => (object)I18n.T(x.label)).ToArray()) { SelectedIndex = Math.Max(0, Array.FindIndex(types, x => x.type == ty)) };
                var holder = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = Padding.Empty };
                void Save(string a) { if (!_demo) Mapper.SetBinding(prof, pad, a); }
                void BuildValue(string current)
                {
                    holder.Controls.Clear();
                    var tt = types[Math.Max(0, type.SelectedIndex)];
                    string[] opts = tt.values ?? (tt.type == "macro" ? macros.ToArray() : null);
                    if (opts != null && opts.Length > 0)
                    {
                        var cb = new TCombo(260, opts.Select(o => (object)(tt.type == "macro" ? o : Actions.ValueLabel(tt.type, o))).ToArray()) { SelectedIndex = Math.Max(0, Array.IndexOf(opts, current)) };
                        cb.SelectedIndexChanged += (s, e) => Save(tt.type + ":" + opts[Math.Max(0, cb.SelectedIndex)]);
                        holder.Controls.Add(cb);
                        if (current == null || Array.IndexOf(opts, current) < 0) Save(tt.type + ":" + opts[0]);
                    }
                    else if (tt.type != "none")
                    {
                        var box = new TInput(260) { Text = current ?? "" };
                        box.Box.TextChanged += (s, e) => Save(tt.type + ":" + box.Text.Trim());
                        holder.Controls.Add(box);
                    }
                    else if (current == null) Save("none");
                    if (!string.IsNullOrEmpty(tt.hint)) holder.Controls.Add(L.Text(tt.hint, true, 340));
                }
                type.SelectedIndexChanged += (s, e) => BuildValue(null);
                BuildValue(val);
                Row(c, Menus.PadLabel(p), L.Row(type, holder));
            }
            var reset = new TButton("기본값으로", BtnKind.Normal, "");
            reset.Click += (s, e) => { if (Dialogs.Confirm(this, I18n.T("이 프로필을 기본값으로 되돌릴까요?"), "되돌리기")) { if (!_demo) Mapper.ResetProfile(prof); RefreshPage(); } };
            Full(c, L.Row(reset));
            f.Controls.Add(c);

            var m = new TCard("스틱 · 트리거 (모든 프로필)");
            var sp = new TSlider(200, 4000, 320) { Value = (int)Mapper.Speed, Format = v => v.ToString() };
            sp.ValueChanged += (s, e) => { if (!_demo) Mapper.Speed = sp.Value; };
            Row(m, "마우스 빠르기 (px/초)", sp);
            var cv = new TSlider(10, 40, 320) { Value = (int)Math.Round(Mapper.Curve * 10), Format = v => (v / 10.0).ToString("0.0") };
            cv.ValueChanged += (s, e) => { if (!_demo) Mapper.Curve = cv.Value / 10.0; };
            Row(m, "가속 곡선", cv);
            var dz = new TSlider(5, 40, 320) { Value = (int)Math.Round(Mapper.Deadzone * 100) };
            dz.ValueChanged += (s, e) => { if (!_demo) Mapper.Deadzone = dz.Value / 100.0; };
            Row(m, "데드존", dz);
            var ss = new TSlider(2, 40, 320) { Value = (int)Mapper.ScrollSpeed };
            ss.ValueChanged += (s, e) => { if (!_demo) Mapper.ScrollSpeed = ss.Value; };
            Row(m, "스크롤 빠르기 (칸/초)", ss);
            var ta = new TSlider(10, 95, 320) { Value = (int)Math.Round(Mapper.TriggerAt * 100) };
            ta.ValueChanged += (s, e) => { if (!_demo) Mapper.TriggerAt = ta.Value / 100.0; };
            Row(m, "트리거 누름 깊이", ta);
            f.Controls.Add(m);
        }

        // ── 원격 · 화면 ──
        void BuildRemote(FlowLayoutPanel f)
        {
            Header(f, "원격 · 화면", "UMPC · 레트로이드 · AYN · 앤버닉 같은 기기에서 이 PC 를 원격으로 할 때. PC 에는 Sunshine 이나 Apollo, 기기에는 Moonlight 나 Artemis 를 씁니다 (Parsec 도 감지).");
            var c = new TCard("원격 플레이");
            var st = L.Text(_demo ? I18n.F("{0} 연결됨", "Apollo · Artemis") : Hub.RemoteNow.Active ? I18n.F("{0} 연결됨", Hub.RemoteNow.Host) : I18n.T("원격 연결 없음"));
            Row(c, "지금", st);
            var dcb = new TButton("스트리밍 연결 끊기", BtnKind.Danger, "");
            dcb.Click += async (s, e) =>
            {
                if (_demo || !Dialogs.Confirm(this, I18n.T("스트리밍 연결을 끊을까요? 게임 · 앱은 PC 에서 그대로 실행됩니다."), "연결 끊기", "취소", true)) return;
                var err = await System.Threading.Tasks.Task.Run(() => GameWatch.Disconnect());
                if (err != null) Dialogs.Error(this, err); RefreshPage();
            };
            Full(c, L.Row(dcb));
            var auto = new TCheck("원격이 연결되고 패드가 있으면 콘솔 홈 열기") { Checked = Hub.AutoHome };
            auto.CheckedChanged += (s, e) => { if (!_demo) Hub.AutoHome = auto.Checked; };
            Full(c, auto);
            var awake = new TCheck("원격 중에는 PC · 화면이 잠들지 않게") { Checked = Ui.KeepAwakeOn };
            awake.CheckedChanged += (s, e) => { if (!_demo) Ui.KeepAwakeOn = awake.Checked; };
            Full(c, awake);
            f.Controls.Add(c);

            var hc = new TCard("PlayNow Host · PlayNow for Android", "PlayNow 짝꿍 스트리밍 (Apollo · Artemis 기반, 미리 보기). 부팅 때 서비스로 켜지고 연결을 PlayNow 에 바로 알립니다.");
            var ph = _demo ? ("", false, "") : Remote.HostInfo();
            string hs = _demo ? I18n.T("설치 안 됨") : ph.Item1.Length == 0 ? I18n.T("설치 안 됨") : !ph.Item2 ? I18n.T("설치됨 · 꺼짐") : ph.Item3 == "streaming" ? I18n.T("스트리밍 중") : ph.Item3 == "connected" ? I18n.T("기기 연결됨") : I18n.T("켜짐 · 연결 기다리는 중");
            var getHost = new TButton(ph.Item1.Length == 0 ? "받아서 설치" : "다시 설치", ph.Item1.Length == 0 ? BtnKind.Primary : BtnKind.Normal, "");
            getHost.Click += (s, e) => { if (!_demo) InstallHost(ph.Item1.Length > 0); };
            Row(hc, "PlayNow Host", L.Row(L.Text(hs, ph.Item1.Length == 0), getHost));
            // 감지 못 할 때: 새로 고침 · 스캔 · 직접 지정
            var refB = new TButton("새로 고침", BtnKind.Normal, "");
            refB.Click += (s, e) => { if (_demo) return; HostSetup.Refresh(); RefreshPage(); };
            var scanB = new TButton("스캔", BtnKind.Normal, "");
            scanB.Click += (s, e) => { if (!_demo) ScanHost(); };
            var manB = new TButton("직접 지정", BtnKind.Normal, "");
            manB.Click += (s, e) => { if (!_demo) PickHost(); };
            var dirB = new TButton("폴더 열기", BtnKind.Normal, "");
            dirB.Enabled = ph.Item1.Length > 0;
            dirB.Click += (s, e) => { if (!_demo && ph.Item1.Length > 0) Kit.Open(ph.Item1); };
            Row(hc, "찾기", L.Row(refB, scanB, manB, dirB));
            if (ph.Item1.Length > 0)
            {
                bool home = HostSetup.InPlace(ph.Item1);
                var where = L.Text(ph.Item1 + (home ? "" : "  · " + I18n.T("PlayNow 폴더 밖")), !home);
                if (home) Row(hc, "위치", where);
                else
                {
                    var mv = new TButton("PlayNow 폴더로 옮기기", BtnKind.Primary, "");
                    mv.Click += (s, e) => { if (!_demo) InstallHost(true); };
                    Row(hc, "위치", L.Row(where, mv));
                }
            }
            if (ph.Item1.Length > 0)
            {
                var pinB = new TButton("기기 연결 (PIN)", BtnKind.Primary, "");
                pinB.Click += (s, e) => { if (!_demo) HostLink.AskPin(); };
                var rsB = new TButton("다시 시작", BtnKind.Normal, "");
                rsB.Click += (s, e) => { if (!_demo) HostLink.Restart(); };
                var permB = new TButton("기기 권한", BtnKind.Normal, "");
                permB.Click += (s, e) => { if (!_demo) DevicePerms(); };
                Row(hc, "연결 · 설정", L.Row(pinB, permB, rsB));
                var webB = new TButton("웹에서 설정", BtnKind.Normal, "");
                webB.Click += (s, e) => { if (!_demo) HostLink.OpenSettings(); };
                var rmB = new TButton("Host 삭제", BtnKind.Danger, "");
                rmB.Click += (s, e) => { if (!_demo) RemoveHost(); };
                Row(hc, "관리", L.Row(webB, rmB));
                var pinAuto = new TCheck("폰이 연결을 요청하면 PIN 입력 창을 바로 띄우기") { Checked = Kit.GetBool("host.pinprompt", true) };
                pinAuto.CheckedChanged += (s, e) => Kit.Set("host.pinprompt", pinAuto.Checked);
                Full(hc, pinAuto);
                var aud = _demo || !ph.Item2 ? null : HostLink.GetAudio();
                bool streamingNow = ph.Item3 == "streaming";
                if (aud == null) Row(hc, "스트리밍 소리", L.Text(I18n.T(ph.Item2 ? "PlayNow Host 0.1.3 이상에서 쓸 수 있습니다" : "Host 가 켜져 있을 때 바꿀 수 있습니다"), true));
                else
                {
                    var mode = new TCombo(220, HostLink.AudioModes.Select(m => (object)HostLink.AudioModeName(m)).ToArray()) { SelectedIndex = Math.Max(0, Array.IndexOf(HostLink.AudioModes, aud.Mode)) };
                    var dev = new TCombo(320, aud.Devices.Select(d => (object)(d.name + (d.def ? "  · " + I18n.T("기본") : ""))).ToArray());
                    dev.SelectedIndex = Math.Max(0, aud.Devices.FindIndex(d => d.id == aud.Device));
                    dev.Enabled = aud.Mode == "pcdevice";
                    var note = L.Text(aud.Virtual ? "" : I18n.T("가상 스피커가 없어 '폰에서만' 에서도 PC 에서 소리가 날 수 있습니다"), true);
                    bool busy = false;
                    void Save()
                    {
                        if (busy) return;
                        string m = HostLink.AudioModes[Math.Max(0, mode.SelectedIndex)];
                        string id = dev.SelectedIndex >= 0 && dev.SelectedIndex < aud.Devices.Count ? aud.Devices[dev.SelectedIndex].id : "";
                        dev.Enabled = m == "pcdevice";
                        if (m == "pcdevice" && id.Length == 0) return;
                        var r = HostLink.SetAudio(m, m == "pcdevice" ? id : "");
                        if (r == null) Dialogs.Info(this, I18n.T("PlayNow Host 에 적용하지 못했습니다"));
                    }
                    mode.SelectedIndexChanged += (s, e) => Save();
                    dev.SelectedIndexChanged += (s, e) => Save();
                    Row(hc, "스트리밍 소리", L.Row(mode, dev));
                    if (!aud.Virtual) Full(hc, note);
                    // Windows 기본 출력이 가상 스피커에 남아 있으면 PC 에서 아무 소리도 안 남 (스트림이 깔끔하게 안 끝났을 때)
                    var curDef = aud.Devices.FirstOrDefault(d => d.def);
                    if (!streamingNow && curDef.name != null && curDef.name.IndexOf("Steam Streaming", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var real = aud.Devices.Where(d => d.name.IndexOf("Steam Streaming", StringComparison.OrdinalIgnoreCase) < 0).ToList();
                        var pick = new TCombo(320, real.Select(d => (object)d.name).ToArray()) { SelectedIndex = real.Count > 0 ? 0 : -1 };
                        var fix = new TButton("기본 출력으로", BtnKind.Primary, "");
                        fix.Click += (s, e) =>
                        {
                            if (pick.SelectedIndex < 0) return;
                            bool ok = HostUpdate.SetDefaultOutput(real[pick.SelectedIndex].id);
                            Dialogs.Info(this, ok ? I18n.T("PC 소리를 되돌렸습니다") : I18n.T("바꾸지 못했습니다. Windows 소리 설정에서 출력 장치를 고르세요."));
                            if (ok) RefreshPage();
                        };
                        Full(hc, L.Text(I18n.T("⚠ Windows 기본 출력이 가상 스피커(Steam Streaming Speakers)라 PC 에서 소리가 나지 않습니다. 스트리밍이 깔끔하게 끝나지 않으면 이렇게 남습니다."), false));
                        Row(hc, "PC 스피커", L.Row(pick, fix));
                    }
                }
                HostVersionRows(hc, ph.Item2);
            }
            var getApk = new TButton("Android 앱 받기", BtnKind.Normal, "");
            getApk.Click += (s, e) => { if (!_demo) Kit.Open("https://github.com/kgy9948/PlayNowAndroid/releases"); };
            Row(hc, "기기", L.Row(L.Text(I18n.T("PlayNow for Android — 홈 런처 · 스트리밍 · 듀얼 스크린"), true), getApk));
            f.Controls.Add(hc);

            var hosts = _demo ? new List<(string name, string dir)> { ("Apollo", @"C:\Program Files\Apollo") } : Remote.SunshineHosts().Where(x => x.name != "PlayNow Host").ToList();
            var sc = new TCard("Sunshine · Apollo 에 PlayNow 앱 등록", "Moonlight · Artemis 앱 목록에 'PlayNow' 가 생깁니다. 그것으로 연결하면 기기 화면에 맞게 해상도를 바꾸고 바로 콘솔 홈, 끊으면 해상도를 되돌립니다.");
            foreach (var h in hosts)
            {
                var hh = h;
                bool reg = !_demo && Remote.IsRegistered(hh.dir);
                var b = new TButton(reg ? "다시 등록" : "등록", BtnKind.Primary, "");
                b.Click += (s, e) =>
                {
                    if (_demo || !Dialogs.Confirm(this, I18n.T("관리자 권한을 묻습니다. 등록 뒤 서비스를 다시 시작하므로 지금 원격 연결이 잠깐 끊길 수 있습니다."), "등록")) return;
                    bool ok = Kit.RelaunchElevated("--register-sunshine " + Kit.Quote(hh.dir), true);
                    Dialogs.Info(this, ok && Remote.IsRegistered(hh.dir) ? I18n.T("등록했습니다") : I18n.T("등록하지 못했습니다"));
                    RefreshPage();
                };
                Row(sc, hh.name, L.Row(L.Text(reg ? I18n.T("● 등록됨") : I18n.T("○ 등록 안 됨"), !reg), b));
            }
            if (hosts.Count == 0) Full(sc, L.Text(I18n.T("Sunshine · Apollo 를 찾지 못했습니다. 설치한 뒤 이 페이지를 다시 여세요."), true));
            f.Controls.Add(sc);
            LogonCard(f);
            UpnpCard(f);
            P2pCard(f);

            var dc = new TCard("해상도", "원격 기기 화면과 같게 맞추면 글자가 선명하고 지연이 줄어듭니다.");
            var cur = Display.Current; var modes = _demo ? new List<Display.Mode> { cur } : Display.Modes().GroupBy(m => (m.W, m.H)).Select(g => g.OrderBy(m => Math.Abs(m.Hz - cur.Hz)).First()).ToList();
            var cb = new TCombo(360, modes.Select(m => (object)(m + (Display.DeviceHint(m.W, m.H) is string hnt && hnt.Length > 0 ? "  —  " + hnt : ""))).ToArray()) { SelectedIndex = Math.Max(0, modes.FindIndex(m => m.W == cur.W && m.H == cur.H)) };
            var apply = new TButton("바꾸기", BtnKind.Primary, ""); apply.Click += (s, e) => { if (_demo) return; var err = Display.Set(modes[Math.Max(0, cb.SelectedIndex)]); if (err != null) Dialogs.Error(this, err); RefreshPage(); };
            var restore = new TButton("원래대로", BtnKind.Normal, ""); restore.Click += (s, e) => { if (_demo) return; Display.Restore(); RefreshPage(); };
            Row(dc, "지금", L.Text(cur.ToString()));
            Row(dc, "바꿀 해상도", L.Row(cb, apply, restore));
            var ra = new TCheck("연결이 끊기면 해상도 원래대로") { Checked = Display.RestoreAfterRemote };
            ra.CheckedChanged += (s, e) => { if (!_demo) Display.RestoreAfterRemote = ra.Checked; };
            Full(dc, ra);
            Full(dc, L.Text(I18n.T("명령줄: PlayNow res 1920x1080@60 · PlayNow res restore (Sunshine 의 준비 명령에 써도 됩니다)"), true, 900));
            f.Controls.Add(dc);
        }

        // ── 성능 · 호환 ──
        void BuildTune(FlowLayoutPanel f)
        {
            Header(f, "성능 · 호환", "원격 플레이가 끊기거나 늦을 때. 바꾸기 전 값을 저장해 두고, 끄면 그대로 되돌립니다. '관리자' 항목은 권한을 묻습니다.");
            var xc = new TCard(Extreme.On ? "극한 성능 · 켜져 있음" : "⚠ 극한 성능 프리셋",
                Extreme.On ? "되돌리면 바꾸기 전 설정으로 돌아갑니다." : "지연 · 응답 · 화면 전환을 최우선으로 PC · Windows · PlayNow Host 설정을 모두 최대로. 전기 · 발열 · 화질 · 안정성을 희생합니다.");
            var xb = new TButton(Extreme.On ? "극한 성능 되돌리기" : "극한 성능 적용…", Extreme.On ? BtnKind.Normal : BtnKind.Danger, "");
            xb.Click += async (s, e) =>
            {
                if (_demo) return;
                bool on = Extreme.On;
                if (on ? !Dialogs.Confirm(this, I18n.T("극한 성능으로 바꾸기 전 설정으로 돌아갈까요? 관리자 확인 창이 한 번 뜨고 PlayNow Host 가 다시 시작됩니다."), "되돌리기")
                       : !Dialogs.Confirm(this, Extreme.Warning, "위험을 알고 적용", "취소", true, "⚠ 극한 성능 프리셋")) return;
                xb.Enabled = false;
                var err = await System.Threading.Tasks.Task.Run(() => on ? Extreme.Undo() : Extreme.Apply());
                if (err != null) Dialogs.Error(this, err);
                RefreshPage();
            };
            Full(xc, L.Row(xb));
            f.Controls.Add(xc);
            var lab = new TCard("실험실", Labs.Warning);
            foreach (var lb in Labs.All)
            {
                var it = lb;
                var cb = new TCheck(it.Name + "  —  " + I18n.T(it.Desc)) { Checked = Labs.On(it.Id) };
                cb.CheckedChanged += (s, e) =>
                {
                    if (_demo) return;
                    if (cb.Checked && it.Risky && !Dialogs.Confirm(this, Labs.WarnText(it), "이해했고 켭니다", "취소", true, I18n.T(it.Name))) { cb.Checked = false; return; }
                    Labs.Set(it.Id, cb.Checked);
                };
                Full(lab, cb);
            }
            var undo = new TButton("모두 되돌리기", BtnKind.Normal, "");
            undo.Click += (s, e) => { if (_demo) return; if (Dialogs.Confirm(this, I18n.T("실험실이 바꿔 둔 Windows 설정을 원래 값으로 돌리고, 시스템을 건드리는 실험 기능을 끕니다."), "되돌리기", "취소", false, I18n.T("모두 되돌리기"))) { Labs.RestoreAll(); RefreshPage(); } };
            Full(lab, undo);
            f.Controls.Add(lab);
            var c = new TCard("원격 플레이 최적화");
            var all = new TButton("권장 항목 한 번에 켜기", BtnKind.Primary, "");
            all.Click += (s, e) =>
            {
                if (_demo || !Dialogs.Confirm(this, I18n.T("최고 성능 전원 관리 · 게임 녹화 끄기 · 게임 모드 · 네트워크 우선 · 게임 작업 우선순위를 켤까요? 일부는 관리자 권한을 묻습니다."), "켜기")) return;
                var errs = Tune.Recommended.Select(id => Tune.Set(id, true)).Where(x => x != null).ToList();
                if (errs.Count > 0) Dialogs.Error(this, string.Join("\n", errs.Distinct()));
                RefreshPage();
            };
            Full(c, L.Row(all));
            foreach (var it in Tune.All())
            {
                var item = it;
                bool on = !_demo && SafeOn(item);
                var chk = new TCheck(I18n.T(item.Name) + (item.Admin ? "  · " + I18n.T("관리자") : "") + (item.Reboot ? "  · " + I18n.T("다시 시작 필요") : "")) { Checked = on };
                chk.CheckedChanged += (s, e) =>
                {
                    if (_demo || chk.Checked == SafeOn(item)) return;
                    var err = Tune.Set(item.Id, chk.Checked);
                    if (err != null) Dialogs.Error(this, err);
                    BeginInvoke(new Action(RefreshPage));
                };
                Full(c, L.Stack(chk, L.Text(I18n.T(item.Desc), true, 860)));
            }
            f.Controls.Add(c);

            var cc = new TCard("게임 호환 모드");
            Full(cc, L.Text(I18n.T("일부 게임은 원격 환경(해상도가 바뀜 · 겹친 창 · 알림)에서 오작동합니다. 켜면 PlayNow 가 게임에 끼어드는 것을 줄입니다: 연결할 때 해상도를 바꾸지 않고, 홈을 저절로 열지 않으며, 게임 중 알림 · 진동을 끕니다."), true, 860));
            var cm = new TCheck("게임 호환 모드") { Checked = Compat.On };
            cm.CheckedChanged += (s, e) =>
            {
                if (_demo || cm.Checked == Compat.On) return;
                if (cm.Checked)
                {
                    // 경고 두 번
                    bool ok = Dialogs.Confirm(this, I18n.T("경고 1/2 — 이 모드는 PlayNow 의 동작만 줄입니다. 게임 · 안티치트가 원격 플레이를 감지하지 못하게 숨기지는 않으며, 그런 우회는 계정 제재 · 이용 약관 위반이 될 수 있어 넣지 않았습니다."), "계속", "취소", true, I18n.T("게임 호환 모드"))
                           && Dialogs.Confirm(this, I18n.T("경고 2/2 — 켜면 원격이 연결돼도 해상도가 바뀌지 않고 콘솔 홈이 저절로 열리지 않습니다. 게임 중 알림도 보이지 않습니다. 정말 켤까요?"), "켜기", "취소", true, I18n.T("게임 호환 모드"));
                    if (!ok) { cm.Checked = false; return; }
                }
                Compat.On = cm.Checked;
            };
            Full(cc, cm);
            f.Controls.Add(cc);
        }
        static bool SafeOn(Tune.Item i) { try { return i.IsOn(); } catch { return false; } }

        // ── 재부팅 후 잠금 화면에서도 원격 ──
        void LogonCard(FlowLayoutPanel f)
        {
            var st = _demo ? new LogonRemote.State { HostInstalled = true, HostRunning = true, HostAuto = true, HostStart = "auto", BootMode = "service", BootRunning = true } : LogonRemote.Read(true);
            var c = new TCard("재부팅 후 잠금 화면", "켜면 PC 를 다시 시작한 뒤 로그인하기 전 잠금 화면에서도 원격으로 연결하고(PlayNow Host 서비스 자동 시작) 패드로 PIN · 암호를 넣을 수 있습니다(PlayNow 실행 방식 '서비스'). 바꿀 것이 있을 때만 관리자 확인 창이 뜹니다. 짝지은 기기만 연결할 수 있는 것은 그대로입니다.");
            var on = new TCheck("재부팅 후 잠금 화면에서도 원격 접속 켜기") { Checked = st.On };
            bool busy = false;
            on.CheckedChanged += async (s, e) =>
            {
                if (_demo || busy || on.Checked == st.On && !st.NeedsFix) return;
                string q = on.Checked ? I18n.T("PlayNow Host 서비스를 자동 시작으로 두고, PlayNow 실행 방식을 '서비스' 로 바꿉니다. 관리자 확인 창이 뜹니다.") : I18n.T("PlayNow 실행 방식을 '로그인하면 자동 실행' 으로 돌립니다 (잠금 화면 패드 조작 꺼짐). PlayNow Host 서비스는 그대로 둡니다. 관리자 확인 창이 뜹니다.");
                if (!Dialogs.Confirm(this, q, on.Checked ? "켜기" : "끄기")) { RefreshPage(); return; }
                busy = true; bool want = on.Checked;
                var err = await System.Threading.Tasks.Task.Run(() => LogonRemote.Set(want));
                busy = false;
                if (err != null) Dialogs.Error(this, err);
                RefreshPage();
            };
            Full(c, on);
            Row(c, "PlayNow Host 서비스", L.Text(LogonRemote.HostText(st), !st.HostInstalled));
            Row(c, "PlayNow 실행 방식", L.Text(Boot.ModeName(st.BootMode)));
            Row(c, "잠금 화면에서", L.Text(LogonRemote.LogonText(st), !(st.StreamAtLogon && st.PadAtLogon)));
            if (st.NeedsFix)
            {
                var fix = new TButton("고치기", BtnKind.Primary, "");
                fix.Click += async (s, e) => { if (_demo) return; var err = await System.Threading.Tasks.Task.Run(() => LogonRemote.Set(true)); if (err != null) Dialogs.Error(this, err); RefreshPage(); };
                Row(c, "켜 두었지만 멈춘 것이 있습니다", fix);
            }
            f.Controls.Add(c);
        }

        // ── UPnP ──
        void UpnpCard(FlowLayoutPanel f)
        {
            bool? cur = _demo ? false : Upnp.On;
            var c = new TCard("밖에서 연결 (UPnP)", "PlayNow Host 가 공유기에 스트리밍 포트를 자동으로 열어 집 밖에서도 연결할 수 있게 합니다 (공유기가 UPnP 를 지원해야 함). 기본 꺼짐.");
            if (cur == null) { Full(c, L.Text(I18n.T("PlayNow Host 를 설치하면 쓸 수 있습니다."), true)); f.Controls.Add(c); return; }
            var on = new TCheck("UPnP 로 공유기 포트 자동 열기") { Checked = cur == true };
            on.CheckedChanged += async (s, e) =>
            {
                if (_demo || on.Checked == (Upnp.On == true)) return;
                bool ok = on.Checked ? Dialogs.Confirm(this, I18n.T(Upnp.Warning), "위험을 알고 켜기", "취소", true, I18n.T("⚠ UPnP 로 포트를 열까요?"))
                                     : Dialogs.Confirm(this, I18n.T("PlayNow Host 를 다시 시작하며 공유기에 열어 둔 포트를 닫습니다 (지금 스트리밍이 끊김). 관리자 확인 창이 뜹니다."), "끄기");
                if (!ok) { RefreshPage(); return; }
                bool want = on.Checked;
                var err = await System.Threading.Tasks.Task.Run(() => Upnp.Set(want));
                if (err != null) Dialogs.Error(this, err);
                Upnp.Refresh(); RefreshPage();
            };
            Full(c, on);
            var st = _demo ? new Upnp.State { Supported = true, ExternalIp = "203.0.113.24" } : Upnp.Last;
            var stat = L.Text(Upnp.StatusText(st), st == null || !st.Supported);
            var re = new TButton("다시 확인", BtnKind.Normal, "");
            re.Click += (s, e) => { if (_demo) return; stat.Text = I18n.T("공유기 확인 중…"); Upnp.Refresh(); };
            Row(c, "공유기", L.Row(stat, re));
            if (st != null && st.Ports.Count > 0) Row(c, "열린 포트", L.Text(string.Join("\n", st.Ports), true, 640));
            if (!_demo && (st == null || (DateTime.Now - st.At).TotalMinutes > 2)) Upnp.Refresh();
            Action upd = null; upd = () => { Upnp.Changed -= upd; if (!IsDisposed && !stat.IsDisposed) { stat.Text = Upnp.StatusText(Upnp.Last); } };
            if (!_demo) Upnp.Changed += upd;
            f.Controls.Add(c);
        }

        // ── 자체 VPN (P2P) ──
        void P2pCard(FlowLayoutPanel f)
        {
            var c = new TCard("밖에서 연결 (자체 VPN · P2P)", "포트를 열지 않고 인터넷 너머의 폰과 직접 연결합니다: 공개 중계(MQTT)로 봉한 신호만 주고받고 양쪽 공유기에 구멍을 뚫어 PlayNow Host 의 스트리밍을 암호화한 터널로 나릅니다. PlayNow 가 켜져 있는 동안 동작. 기본 꺼짐.");
            var on = new TCheck("밖에서 연결 (P2P 터널) 켜기") { Checked = _demo || P2p.P2pHost.On };
            on.CheckedChanged += (s, e) =>
            {
                if (_demo || on.Checked == P2p.P2pHost.On) return;
                bool ok = on.Checked ? Dialogs.Confirm(this, I18n.T(P2p.P2pHost.Warning) + "\n\n" + I18n.T(P2p.P2pHost.Limits), "위험을 알고 켜기", "취소", true, I18n.T("⚠ 밖에서 연결 (P2P) 을 켤까요?"))
                                     : Dialogs.Confirm(this, I18n.T("밖에서 터널로 연결할 수 없게 되고, 중계에 남겨 둔 '내 PC 찾기' 알림을 지웁니다. 코드는 그대로 둡니다."), "끄기");
                if (ok) P2p.P2pHost.Set(on.Checked);
                RefreshPage();
            };
            Full(c, on);
            Full(c, L.Text(I18n.T(P2p.P2pHost.Limits), true, 900));
            if (_demo || P2p.P2pHost.On)
            {
                var code = _demo ? "ABCD-EFGH-IJKL-MNOP-QRST-UVWX" : P2p.P2pHost.CodeText;
                var pic = new PictureBox { Image = P2pUi.Qr(_demo ? "playnow://p2p?c=demo" : P2p.P2pHost.Link, T.Dpi(180)), SizeMode = PictureBoxSizeMode.AutoSize, BackColor = Color.White, Padding = new Padding(T.Dpi(8)) };
                var copy = new TButton("코드 복사", BtnKind.Normal, ""); copy.Click += (s, e) => { try { Clipboard.SetText(code); } catch { } };
                var renew = new TButton("새 코드", BtnKind.Normal, "");
                renew.Click += (s, e) => { if (_demo || !Dialogs.Confirm(this, I18n.T("지금 코드를 넣어 둔 폰은 새 코드를 다시 넣어야 밖에서 연결할 수 있습니다."), "새 코드")) return; P2p.P2pHost.NewCode(); RefreshPage(); };
                Row(c, "연결 코드", L.Row(L.Text(code), copy, renew));
                Row(c, "QR", pic);
                Full(c, L.Text(I18n.T("폰의 PlayNow 앱: PC 길게 누르기 › 밖에서 연결 (P2P) › 연결 코드. 또는 폰 카메라로 QR 을 찍으면 PlayNow 가 열립니다. 코드는 짝지은 내 기기에만 주세요."), true, 900));
                var stat = L.Text(_demo ? I18n.T("기다리는 중") : P2p.P2pHost.StatusText());
                Row(c, "상태", stat);
                Row(c, "이 PC 의 NAT", L.Text(P2pUi.NatText(_demo ? "cone" : P2p.P2pHost.Nat)));
                Row(c, "UPnP 직접 연결", L.Text(_demo ? I18n.T("UPnP 꺼짐") : P2p.P2pHost.UpnpNote(), true, 640));
                var tun = _demo ? new List<string>() : P2p.P2pHost.Tunnels.Select(P2p.P2pHost.Describe).ToList();
                if (tun.Count > 0) Row(c, "연결된 기기", L.Text(string.Join("\n", tun), true, 640));
                Action upd = null; upd = () => { if (IsDisposed || stat.IsDisposed) { P2p.P2pHost.Changed -= upd; return; } stat.Text = P2p.P2pHost.StatusText(); };
                if (!_demo) P2p.P2pHost.Changed += upd;
            }
            f.Controls.Add(c);
        }

        // ── 시작 상태 ──
        void StartCard(FlowLayoutPanel f)
        {
            var c = new TCard("시작 상태", "Windows 가 켜질 때 PlayNow 를 띄우는 것들 (서비스 · 관리자 작업 · 자동 실행) 이 지금 PlayNow 를 제대로 가리키는지 봅니다.");
            if (_demo)
            {
                Row(c, "실행 방식", L.Text(Boot.ModeName("logon")));
                Row(c, "자동 실행 (로그인)", L.Text(@"C:\Users\me\AppData\Local\Programs\PlayNow\PlayNow.exe"));
                Row(c, "상태", L.Text(I18n.T("정상")));
                f.Controls.Add(c); return;
            }
            var h = Boot.LastHealth;
            if (h == null || (DateTime.Now - h.At).TotalSeconds > 5) h = Boot.Check();
            Row(c, "실행 방식", L.Text(Boot.ModeName(h.Mode)));
            if (h.SvcInstalled) Row(c, "PlayNow 서비스", L.Text(h.SvcExe + "\n" + (h.SvcExeExists ? "v" + h.SvcVersion : I18n.T("파일 없음")) + " · " + (h.SvcRunning ? I18n.T("실행 중") : I18n.T("멈춤")) + " · " + LogonRemote.StartName(h.SvcStart), !h.SvcExeExists, 640));
            if (h.Task) Row(c, "관리자 자동 실행 작업", L.Text(h.TaskExe + (h.TaskExeExists ? "" : "  · " + I18n.T("파일 없음")), !h.TaskExeExists, 640));
            Row(c, "자동 실행 (로그인)", L.Text(h.Run ? h.RunExe + (h.RunExeExists ? "" : "  · " + I18n.T("파일 없음")) : I18n.T("없음"), h.Run && !h.RunIsMe, 640));
            Row(c, "PlayNow Host 서비스", L.Text(LogonRemote.HostText(LogonRemote.Read(true))));
            Row(c, "지금 PlayNow", L.Text(Kit.ExePath + " · v" + h.MyVersion, true, 640));
            if (h.Broken)
            {
                Full(c, L.Text(string.Join("\n", h.Problems.Select(p => "⚠ " + p)), false, 760));
                var fix = new TButton("복구 (관리자 확인)", BtnKind.Primary, "");
                fix.Click += async (s, e) =>
                {
                    if (!Dialogs.Confirm(this, I18n.T("지금 실행한 PlayNow 로 서비스 · 관리자 작업 · 자동 실행을 다시 등록합니다 (방식은 그대로). 관리자 확인 창이 뜹니다."), "복구")) return;
                    var err = await System.Threading.Tasks.Task.Run(() => Boot.Repair());
                    if (err != null) Dialogs.Error(this, err); else Dialogs.Info(this, I18n.T("시작 설정을 복구했습니다"));
                    RefreshPage();
                };
                Full(c, L.Row(fix));
            }
            else Row(c, "상태", L.Text(I18n.T("정상")));
            foreach (var n in h.Notes) Full(c, L.Text("ⓘ " + n, true, 760));
            f.Controls.Add(c);
        }

        // ── 설정 ──
        void BuildExtraSettings(FlowLayoutPanel f)
        {
            var c = new TCard("PlayNow");
            string mode = _demo ? "logon" : Boot.Mode;
            var modes = new TCombo(380, Boot.Modes.Select(m => (object)Boot.ModeName(m)).ToArray()) { SelectedIndex = Array.IndexOf(Boot.Modes, mode) };
            var mdesc = L.Text(Boot.ModeDesc(mode), true, 640);
            modes.SelectedIndexChanged += (s, e) =>
            {
                var m = Boot.Modes[Math.Max(0, modes.SelectedIndex)];
                mdesc.Text = Boot.ModeDesc(m);
                if (_demo || m == Boot.Mode) return;
                if ((m == "service" || m == "admin") && !Dialogs.Confirm(this, I18n.T("관리자 권한 확인 창이 뜹니다. 계속할까요?"), "계속")) { RefreshPage(); return; }
                var err = Boot.SetMode(m);
                if (err != null) Dialogs.Error(this, err);
                RefreshPage();
            };
            Row(c, "Windows 가 켜지면", L.Stack(modes, mdesc));
            if (!_demo && Boot.ServiceStale)
            {
                var upd = new TButton("서비스 업데이트", BtnKind.Primary, "");
                upd.Click += (s, e) => { var err = Boot.SetMode("logon") ?? Boot.SetMode("service"); if (err != null) Dialogs.Error(this, err); RefreshPage(); };
                Row(c, "서비스가 예전 버전입니다", upd);
            }
            var gb = new TCheck("가이드 버튼 쓰기 — Steam 이 가져가면 끄고 Back + Start 를 쓰세요") { Checked = Hub.GuideButton };
            gb.CheckedChanged += (s, e) => { if (!_demo) Hub.GuideButton = gb.Checked; };
            Full(c, gb);
            var rum = new TCheck("가이드를 열 때 진동") { Checked = Hub.RumbleOn };
            rum.CheckedChanged += (s, e) => { if (!_demo) Hub.RumbleOn = rum.Checked; };
            Full(c, rum);
            var again = new TButton("처음 설정 다시", BtnKind.Normal, "");
            again.Click += (s, e) => { if (_demo) return; Ui.ShowHome(0); BeginInvoke(new Action(() => Menus.FirstRun(Ui.Home, true))); };
            Row(c, "처음 설정", L.Row(again, L.Text(I18n.T("모양 · 시작 · 원격 · 컨트롤러 · 홈 · 실험실을 홈에서 차례로 (패드로)"), true)));
            f.Controls.Add(c);
            StartCard(f);
        }
    }
}
