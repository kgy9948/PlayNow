// 에뮬레이터 · 가상화 · 원격 탭의 메뉴: 옵션(X) · 바로가기 추가 (VM · 배포판 · 게임 파일 · 접속 주소 · 프로그램)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    public static class AppMenus
    {
        static string T(string s) => I18n.T(s);
        static string Q(string s) => AppScan.Q(s);

        /// <summary>항목 옵션 (X): 실행 · 고정 · 바로가기 만들기 · 이름 바꾸기 · 지우기 / 숨기기</summary>
        public static void Tool(PadForm host, Game g, Action play, List<Game> items, Action changed)
        {
            var desc = AppScan.GroupName(g.Source) + (string.IsNullOrEmpty(g.Note) ? "" : " · " + g.Note) + (g.Admin ? " · " + T("관리자 권한") : "");
            var s = new Sheet(g.Name, desc) { W = 960 };
            s.Add(T("실행"), play, Style.IPlay, g.Kind == "vm" ? T("가상 머신 켜기") : null);
            bool pinned = AppScan.IsPinned(g);
            s.Add(pinned ? T("홈 첫 줄에서 고정 풀기") : T("홈 첫 줄에 고정"), () => { AppScan.Pin(g, !pinned); changed(); host.Toast(pinned ? T("고정을 풀었습니다") : T("홈 첫 줄에 고정했습니다")); }, Style.IStar);
            AddFor(host, s, g, items, changed, true);
            s.Sub(T("이름 바꾸기"), () => Menus.Prompt(host, T("이름 바꾸기"), null, g.Name, n => { if (string.IsNullOrWhiteSpace(n)) return; AppScan.Rename(g, n.Trim()); changed(); }), Style.IKeyboard);
            if (!string.IsNullOrEmpty(g.Folder) && Directory.Exists(g.Folder)) s.Add(T("설치 폴더 열기"), () => { Ui.HideHome(); Kit.Open(g.Folder); }, Style.IFolder);
            if (g.Kind == "user")
                s.Add(T("바로가기 지우기"), () => Menus.Confirm(host, T("이 바로가기를 지울까요?"), g.Name, T("지우기"), () => { AppScan.RemoveUser(g); changed(); }), Style.IClose, null, true);
            else
                s.Add(T("홈에서 숨기기"), () => { AppScan.Pin(g, false); Library.Hide(g); changed(); host.Toast(T("숨겼습니다 — 설정 창 › 게임 › 숨긴 게임 모두 보이기로 되돌림")); }, Style.IHide, null, true);
            host.PushLayer(s);
        }

        /// <summary>라이브러리 · 크로스 홈의 '바로가기 추가' 칸</summary>
        public static void Add(PadForm host, string group, List<Game> items, Action changed)
        {
            var s = new Sheet(T("바로가기 추가") + " · " + AppScan.GroupName(group), T("찾은 프로그램 · 가상 머신 · 배포판은 이 탭에 저절로 보입니다. 여기서는 게임 파일 · 접속 주소 · 다른 프로그램을 바로가기로 더합니다.")) { W = 1000 };
            foreach (var app in items.Where(x => x.Source == group && x.Kind != "user" && x.Kind != "vm" && x.Kind != "distro"))
                AddFor(host, s, app, items, changed, false);
            if (group == "virt")
            {
                if (!items.Any(x => x.Kind == "hyperv"))
                    s.Sub(T("Hyper-V VM (vmconnect)"), () => HyperV(host, changed), Style.IWindow, T("VM 이름 · 관리자 권한"));
                s.Sub(T("WSL 배포판"), () => Menus.Prompt(host, T("WSL 배포판 이름"), T("예: Ubuntu · archlinux"), "", d =>
                {
                    if (!Ok(d)) return;
                    var wsl = Environment.ExpandEnvironmentVariables(@"%WINDIR%\System32\wsl.exe");
                    Save(host, changed, "virt", d.Trim(), Q(wsl) + " -d " + Q(d.Trim()) + " --cd ~", wsl);
                }), Style.IWindow, "wsl -d");
            }
            if (group == "remote")
                s.Sub(T("웹 주소"), () => Menus.Prompt(host, T("웹 주소"), T("예: https://192.168.0.10:47990"), "https://", u =>
                {
                    u = (u ?? "").Trim();
                    if (!Uri.TryCreate(u, UriKind.Absolute, out var uri) || uri.Scheme != "http" && uri.Scheme != "https") { host.Toast(T("http:// 또는 https:// 로 시작하는 주소를 넣으세요")); return; }
                    AskName(host, uri.Host, n => Save(host, changed, group, n, u, null));
                }), Style.IGlobe, T("웹 원격 · 서버 관리 화면"));
            s.Sub(T("프로그램 직접 고르기"), () => PickFile(host, T("프로그램 고르기"), T("프로그램") + " (*.exe;*.lnk;*.bat;*.cmd;*.url)|*.exe;*.lnk;*.bat;*.cmd;*.url|" + T("모든 파일") + "|*.*", f =>
                Menus.Prompt(host, T("실행 인자 (없으면 비워 둠)"), T("예: 게임 파일 경로 · --fullscreen"), "", a =>
                    AskName(host, Path.GetFileNameWithoutExtension(f), n => Save(host, changed, group, n, Q(f) + (string.IsNullOrWhiteSpace(a) ? "" : " " + a.Trim()), f)))), Style.IAdd, T("실행 파일 + 인자"));
            host.PushLayer(s);
        }

        /// <summary>그 앱으로 만들 수 있는 바로가기 줄 (파일 · 코어 · 주소 · VM)</summary>
        static void AddFor(PadForm host, Sheet s, Game app, List<Game> items, Action changed, bool own)
        {
            string exe = app.Exe, name = app.Name, grp = app.Source;
            string Label(string what) => own ? what : name + " · " + what;
            if (exe == null && app.Kind != "hyperv") return;
            switch (app.Kind)
            {
                case "retroarch":
                    s.Sub(Label(T("코어 + 게임 파일")), () => Cores(host, app, changed), Style.IGame, T("코어를 고르고 롬 · 이미지 파일"));
                    s.Sub(Label(T("게임 파일만")), () => PickFile(host, T("게임 파일 고르기"), null, f => AskName(host, Path.GetFileNameWithoutExtension(f), n => Save(host, changed, grp, n, Q(exe) + " " + Q(f), exe))), Style.IGame, T("코어는 RetroArch 가 고름"));
                    return;
                case "hyperv":
                    s.Sub(Label(T("VM 바로가기 (vmconnect)")), () => HyperV(host, changed), Style.IWindow, T("VM 이름 · 관리자 권한"));
                    return;
                case "vbox":
                    s.Sub(Label(T("VM 이름으로 바로가기")), () => Menus.Prompt(host, T("VirtualBox VM 이름"), T("등록된 VM 은 이 탭에 저절로 보입니다"), "", v =>
                    {
                        if (!Ok(v)) return;
                        var vm = Path.Combine(Path.GetDirectoryName(exe), "VirtualBoxVM.exe");
                        var launch = File.Exists(vm) ? Q(vm) + " --startvm " + Q(v.Trim()) : Q(Path.Combine(Path.GetDirectoryName(exe), "VBoxManage.exe")) + " startvm " + Q(v.Trim());
                        Save(host, changed, "virt", v.Trim(), launch, exe);
                    }), Style.IWindow, "VBoxManage startvm");
                    return;
                case "vmware":
                    s.Sub(Label(T("VM 파일 (.vmx)")), () => PickFile(host, T("VMware VM 고르기"), "VMware VM (*.vmx)|*.vmx", f =>
                    {
                        bool player = Path.GetFileName(exe).Equals("vmplayer.exe", StringComparison.OrdinalIgnoreCase);
                        AskName(host, Path.GetFileNameWithoutExtension(f), n => Save(host, changed, "virt", n, Q(exe) + (player ? " " : " -x ") + Q(f), exe));
                    }), Style.IWindow, T("켜면서 열기"));
                    return;
            }
            if (app.FileArg != null)
                s.Sub(Label(T("게임 파일로 바로가기")), () => PickFile(host, T("게임 파일 고르기"), null, f =>
                    AskName(host, Path.GetFileNameWithoutExtension(f), n => Save(host, changed, grp, n, Q(exe) + " " + string.Format(app.FileArg, f), exe))), Style.IGame, T("롬 · 이미지 · 디스크 파일"));
            if (app.Addr != null)
                s.Sub(Label(T("접속 주소로 바로가기")), () => Menus.Prompt(host, I18n.F("{0} 접속 주소", name), T("PC 이름 · IP · ID"), "", a =>
                {
                    if (!Ok(a)) return;
                    a = a.Trim();
                    AskName(host, name + " · " + a, n => Save(host, changed, grp, n, Q(exe) + " " + string.Format(app.Addr, a), exe));
                }), Style.IRemote, T("이 PC 이름 · IP · ID 로 바로 연결"));
        }

        static void HyperV(PadForm host, Action changed)
        {
            Menus.Prompt(host, T("Hyper-V VM 이름"), T("Hyper-V 관리자에 보이는 이름 그대로"), "", v =>
            {
                if (!Ok(v)) return;
                var vc = Environment.ExpandEnvironmentVariables(@"%WINDIR%\System32\vmconnect.exe");
                Save(host, changed, "virt", v.Trim(), Q(vc) + " localhost " + Q(v.Trim()), vc, true);
            });
        }

        /// <summary>RetroArch 코어 고르기 → 게임 파일</summary>
        static void Cores(PadForm host, Game ra, Action changed)
        {
            var dir = Path.Combine(Path.GetDirectoryName(ra.Exe), "cores");
            List<string> cores;
            try { cores = Directory.Exists(dir) ? Directory.GetFiles(dir, "*_libretro.dll").OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList() : new List<string>(); } catch { cores = new List<string>(); }
            if (cores.Count == 0) { host.Toast(T("설치된 코어가 없습니다 — RetroArch › 온라인 업데이터 › 코어 받기")); return; }
            var s = new Sheet(T("코어 고르기"), I18n.F("{0}개", cores.Count)) { W = 900 };
            foreach (var c in cores.Take(80))
            {
                var core = c; var cname = Path.GetFileNameWithoutExtension(core).Replace("_libretro", "");
                s.Add(cname, () => PickFile(host, T("게임 파일 고르기"), null, f =>
                    AskName(host, Path.GetFileNameWithoutExtension(f), n => Save(host, changed, "emu", n, Q(ra.Exe) + " -L " + Q(core) + " " + Q(f), ra.Exe))), Style.IGame);
            }
            host.PushLayer(s);
        }

        // ── 공통 ──
        static bool Ok(string s) => !string.IsNullOrWhiteSpace(s) && s.IndexOf('"') < 0 && s.IndexOf('\t') < 0;

        static void AskName(PadForm host, string def, Action<string> done) =>
            Menus.Prompt(host, T("홈에 보일 이름"), null, def, n => done(string.IsNullOrWhiteSpace(n) ? def : n.Trim()));

        static void Save(PadForm host, Action changed, string group, string name, string launch, string icon, bool admin = false)
        {
            AppScan.AddUser(group, name, launch, icon, admin);
            changed();
            host.Toast(I18n.F("'{0}' 바로가기를 {1} 탭에 넣었습니다", name, AppScan.GroupName(group)));
        }

        /// <summary>파일 고르기: 마우스로 창에서 · 패드로 경로 입력</summary>
        static void PickFile(PadForm host, string title, string filter, Action<string> done)
        {
            var s = new Sheet(title) { W = 820 };
            s.Add(T("창에서 고르기 (마우스)"), () =>
            {
                using (var d = new OpenFileDialog { Title = title, Filter = filter ?? T("모든 파일") + "|*.*", CheckFileExists = true })
                    if (d.ShowDialog(host) == DialogResult.OK) done(d.FileName);
            }, Style.IFolder);
            s.Add(T("경로 입력 (화상 키보드)"), () => Menus.Prompt(host, title, T("예: 게임 파일의 전체 경로"), "", p =>
            {
                p = (p ?? "").Trim().Trim('"');
                if (!File.Exists(p)) { host.Toast(T("파일을 찾지 못했습니다")); return; }
                done(p);
            }), Style.IKeyboard);
            host.PushLayer(s);
        }
    }
}
