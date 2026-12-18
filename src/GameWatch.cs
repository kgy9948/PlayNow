using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    /// <summary>
    /// 게임이 끝나면 할 일: 기억하기 (게임을 연 곳으로) · PlayNow 홈 · Steam 빅 픽처 · Xbox 모드 · 연결 끊기 (스트리밍 중) · 아무것도 안 함.
    /// 감지: PlayNow 에서 연 게임은 그 게임 (Steam 은 RunningAppID, 나머지는 설치 폴더의 프로세스),
    /// PlayNow 밖에서 연 Steam 게임도 RunningAppID 로 (연 곳 = Steam).
    /// </summary>
    public static class GameWatch
    {
        public static readonly string[] Actions = { "remember", "playnow", "steam", "xbox", "disconnect", "none" };
        public static string Action
        {
            get { var a = Kit.Get("game.end", "remember"); return Array.IndexOf(Actions, a) >= 0 ? a : "remember"; }
            set => Kit.Set("game.end", value);
        }
        public static string Name(string a) =>
            a == "playnow" ? I18n.T("PlayNow 홈으로") : a == "steam" ? I18n.T("Steam 전체 화면으로") : a == "xbox" ? I18n.T("Windows 전체 화면 게임 모드로")
            : a == "disconnect" ? I18n.T("연결 끊기 (스트리밍 중일 때)") : a == "none" ? I18n.T("아무것도 안 함") : I18n.T("게임을 연 곳으로 (기억하기)");

        static int _gen;              // 새 게임을 열면 이전 감시는 그만
        static Timer _steamTimer;
        static int _lastSteamApp;
        static int _ownedSteamApp;    // PlayNow 가 연 Steam 게임 (그 끝은 PlayNow 감시가 처리)

        /// <summary>PlayNow 홈에서 게임을 열었을 때</summary>
        public static void Started(Game g)
        {
            if (g == null || g.IsApp || g.Launch == "desktop") return;
            int gen = Interlocked.Increment(ref _gen);
            int steamId = g.Id != null && g.Id.StartsWith("steam:") && int.TryParse(g.Id.Substring(6), out var sid) ? sid : 0;
            _ownedSteamApp = steamId;
            string folder = g.Folder, exe = g.Exe;
            new Thread(() => Watch(gen, steamId, folder, exe, g.Name)) { IsBackground = true, Name = "GameWatch" }.Start();
        }

        static void Watch(int gen, int steamId, string folder, string exe, string name)
        {
            Func<bool> running = steamId > 0 ? (Func<bool>)(() => SteamRunning() == steamId) : () => ProcessIn(folder, exe);
            // 켜지기를 기다림 (스토어 실행기 · 업데이트 때문에 늦을 수 있음)
            var until = DateTime.Now.AddMinutes(3);
            while (!running()) { if (gen != _gen || DateTime.Now > until) return; Thread.Sleep(2000); }
            Kit.Log("게임 감시: " + name + " 실행됨");
            Labs.GameStarted();
            // 꺼지기를 기다림 (재시작 · 실행기 전환은 6초 안에 다시 켜지면 같은 게임)
            int gone = 0;
            while (gen == _gen)
            {
                Thread.Sleep(2000);
                gone = running() ? 0 : gone + 1;
                if (gone >= 3) break;
            }
            if (gen != _gen) return;
            if (steamId > 0) _ownedSteamApp = 0;
            Kit.Log("게임 감시: " + name + " 끝남");
            Labs.GameEnded();
            Ended("playnow");
        }

        /// <summary>PlayNow 밖에서 연 Steam 게임 감시 (시작할 때 한 번)</summary>
        public static void StartSteamWatch()
        {
            if (_steamTimer != null) return;
            _lastSteamApp = SteamRunning();
            _steamTimer = new Timer(_ =>
            {
                int now = SteamRunning();
                int was = _lastSteamApp; _lastSteamApp = now;
                if (was > 0 && now == 0 && was != _ownedSteamApp) { Kit.Log("게임 감시: Steam 게임 끝남 (" + was + ")"); Ended("steam"); }
            }, null, 3000, 3000);
        }

        static void Ended(string from)
        {
            var a = Action;
            if (a == "remember") a = from;
            switch (a)
            {
                case "playnow": Hub.Post(() => Ui.ShowHome(-1)); break;
                case "steam": try { Process.Start(new ProcessStartInfo("steam://open/bigpicture") { UseShellExecute = true }); } catch { } break;
                case "xbox": SystemCtl.KeyCombo(0x5B, 0x7A); break;   // Win+F11 (Windows 11 Xbox 모드)
                case "disconnect": Disconnect(); break;
            }
        }

        /// <summary>스트리밍 중이면 PlayNow Host 의 모든 연결을 끊음</summary>
        public static string Disconnect()
        {
            try
            {
                if (!Remote.Detect().Active) return I18n.T("원격 연결 없음");
                HostLink.ApiCall("/api/playnow/clients", "{\"disconnect_all\":true}");
                Kit.Log("스트리밍 연결 끊음");
                return null;
            }
            catch (Exception ex) { Kit.Log("연결 끊기 실패: " + ex.Message); return I18n.T("연결을 끊지 못했습니다 (PlayNow Host 0.1.6 이상 필요)") + " · " + ex.Message; }
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(IntPtr h, int flags, System.Text.StringBuilder name, ref int size);

        /// <summary>실행 파일 경로 (가벼운 권한으로: 64비트 · 다른 사용자 프로세스도)</summary>
        static string ImagePath(int pid)
        {
            var h = OpenProcess(0x1000, false, pid);   // PROCESS_QUERY_LIMITED_INFORMATION
            if (h == IntPtr.Zero) return null;
            try { var sb = new System.Text.StringBuilder(1024); int n = sb.Capacity; return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null; }
            finally { CloseHandle(h); }
        }

        static int SteamRunning()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) return k?.GetValue("RunningAppID") is int v ? v : 0; }
            catch { return 0; }
        }

        static bool ProcessIn(string folder, string exe)
        {
            string dir = !string.IsNullOrEmpty(folder) && Directory.Exists(folder) ? Path.GetFullPath(folder).TrimEnd('\\') + "\\" : null;
            string exeName = !string.IsNullOrEmpty(exe) ? Path.GetFileNameWithoutExtension(exe) : null;
            if (dir == null && exeName == null) return false;
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (exeName != null && string.Equals(p.ProcessName, exeName, StringComparison.OrdinalIgnoreCase)) return true;
                    if (dir != null)
                    {
                        string path = ImagePath(p.Id);
                        if (path != null && path.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) return true;
                    }
                }
                finally { p.Dispose(); }
            }
            return false;
        }
    }
}
