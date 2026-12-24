// 에뮬레이터 · 가상화(SteamOS) · 원격 프로그램 자동 감지 + 사용자 바로가기
//  찾는 곳: 제거 목록(HKLM · HKCU, 32 · 64비트) · App Paths · 시작 메뉴 바로가기 · 알려진 설치 폴더(scoop · winget 포함) · Store 패키지
//  가상 머신: VirtualBox (VirtualBox.xml) · VMware (inventory.vmls · 문서\Virtual Machines) · WSL 배포판 (레지스트리) — 프로그램을 실행하지 않고 파일 · 레지스트리만 읽음
//  결과는 파일에 저장해 두고(홈을 바로 그림) 뒤에서 다시 찾음 — 라이브러리 새로 고침(Y) 때도
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    public static class AppScan
    {
        static string T(string s) => I18n.T(s);
        public static readonly string[] Groups = { "emu", "virt", "remote" };
        public static bool IsGroup(string s) => s != null && Array.IndexOf(Groups, s) >= 0;
        public static string GroupName(string g) => g == "emu" ? T("에뮬레이터") : g == "virt" ? T("가상화 · SteamOS") : g == "remote" ? T("원격") : g;
        public static string GroupGlyph(string g) => g == "emu" ? Style.IGame : g == "virt" ? Style.IWindow : Style.IRemote;
        public const string SteamOsNote = "SteamOS";
        static readonly Regex SteamOsName = new Regex(@"steam\s*os|holo\s*iso|bazzite|chimera\s*os|steamfork|jupiter|batocera|playtron|nobara", RegexOptions.IgnoreCase);

        sealed class Def
        {
            public string Id, Name, Group, Match, Exe = "", Paths = "", Sys, Appx, Url, Addr, FileArg, Kind, Note, Unless, Scoop;
            Regex _rx; public Regex Rx => Match == null ? null : _rx ?? (_rx = new Regex(Match, RegexOptions.IgnoreCase));
            public string[] Exes => Exe.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
        }

        // 순서가 중요: 앞의 것이 먼저 (Unless 는 앞에서 찾았으면 건너뜀)
        static readonly Def[] Defs =
        {
            // ── 에뮬레이터 ──
            new Def { Id = "retroarch", Name = "RetroArch", Group = "emu", Match = @"^RetroArch", Exe = "retroarch.exe", Kind = "retroarch", Note = "libretro",
                Paths = @"C:\RetroArch-Win64\retroarch.exe|C:\RetroArch\retroarch.exe|%APPDATA%\RetroArch\retroarch.exe|%ProgramFiles%\RetroArch\retroarch.exe|%STEAM%\steamapps\common\RetroArch\retroarch.exe" },
            new Def { Id = "dolphin", Name = "Dolphin", Group = "emu", Match = @"^Dolphin\b", Exe = "Dolphin.exe", FileArg = "-e \"{0}\"", Note = "GameCube · Wii", Paths = @"%ProgramFiles%\Dolphin\Dolphin.exe|%ProgramFiles%\Dolphin-x64\Dolphin.exe|%LOCALAPPDATA%\Programs\Dolphin\Dolphin.exe" },
            new Def { Id = "pcsx2", Name = "PCSX2", Group = "emu", Match = @"^PCSX2", Exe = "pcsx2-qt.exe|pcsx2.exe", FileArg = "\"{0}\"", Note = "PS2", Paths = @"%ProgramFiles%\PCSX2\pcsx2-qt.exe" },
            new Def { Id = "rpcs3", Name = "RPCS3", Group = "emu", Match = @"^RPCS3", Exe = "rpcs3.exe", FileArg = "\"{0}\"", Note = "PS3", Paths = @"%ProgramFiles%\RPCS3\rpcs3.exe|C:\RPCS3\rpcs3.exe" },
            new Def { Id = "shadps4", Name = "shadPS4", Group = "emu", Match = @"^shadPS4", Exe = "shadPS4.exe", FileArg = "\"{0}\"", Note = "PS4" },
            new Def { Id = "ppsspp", Name = "PPSSPP", Group = "emu", Match = @"^PPSSPP", Exe = "PPSSPPWindows64.exe|PPSSPPWindows.exe", FileArg = "\"{0}\"", Note = "PSP", Paths = @"%ProgramFiles%\PPSSPP\PPSSPPWindows64.exe" },
            new Def { Id = "duckstation", Name = "DuckStation", Group = "emu", Match = @"^DuckStation", Exe = "duckstation-qt-x64-ReleaseLTCG.exe|duckstation-qt.exe", FileArg = "\"{0}\"", Note = "PS1", Paths = @"%LOCALAPPDATA%\Programs\DuckStation\duckstation-qt-x64-ReleaseLTCG.exe" },
            new Def { Id = "vita3k", Name = "Vita3K", Group = "emu", Match = @"^Vita3K", Exe = "Vita3K.exe", Note = "PS Vita" },
            new Def { Id = "cemu", Name = "Cemu", Group = "emu", Match = @"^Cemu\b", Exe = "Cemu.exe", FileArg = "-g \"{0}\"", Note = "Wii U", Paths = @"%ProgramFiles%\Cemu\Cemu.exe|%LOCALAPPDATA%\Programs\Cemu\Cemu.exe" },
            new Def { Id = "ryujinx", Name = "Ryujinx", Group = "emu", Match = @"^Ryujinx", Exe = "Ryujinx.exe|Ryujinx.Ava.exe", FileArg = "\"{0}\"", Note = "Switch" },
            new Def { Id = "eden", Name = "Eden", Group = "emu", Match = @"^Eden\b", Exe = "eden.exe", FileArg = "-g \"{0}\"", Note = "Switch" },
            new Def { Id = "citron", Name = "Citron", Group = "emu", Match = @"^Citron\b", Exe = "citron.exe", FileArg = "-g \"{0}\"", Note = "Switch" },
            new Def { Id = "sudachi", Name = "Sudachi", Group = "emu", Match = @"^Sudachi\b", Exe = "sudachi.exe", FileArg = "-g \"{0}\"", Note = "Switch" },
            new Def { Id = "yuzu", Name = "yuzu", Group = "emu", Match = @"^yuzu\b", Exe = "yuzu.exe", FileArg = "-g \"{0}\"", Note = "Switch", Paths = @"%LOCALAPPDATA%\yuzu\yuzu-windows-msvc\yuzu.exe" },
            new Def { Id = "suyu", Name = "suyu", Group = "emu", Match = @"^suyu\b", Exe = "suyu.exe", FileArg = "-g \"{0}\"", Note = "Switch" },
            new Def { Id = "azahar", Name = "Azahar", Group = "emu", Match = @"^Azahar", Exe = "azahar.exe", FileArg = "\"{0}\"", Note = "3DS" },
            new Def { Id = "lime3ds", Name = "Lime3DS", Group = "emu", Match = @"^Lime3DS", Exe = "lime3ds.exe|lime3ds-gui.exe|lime3ds-qt.exe", FileArg = "\"{0}\"", Note = "3DS" },
            new Def { Id = "citra", Name = "Citra", Group = "emu", Match = @"^Citra\b", Exe = "citra-qt.exe", FileArg = "\"{0}\"", Note = "3DS" },
            new Def { Id = "melonds", Name = "melonDS", Group = "emu", Match = @"^melonDS", Exe = "melonDS.exe", FileArg = "\"{0}\"", Note = "DS" },
            new Def { Id = "xemu", Name = "xemu", Group = "emu", Match = @"^xemu\b", Exe = "xemu.exe", FileArg = "-dvd_path \"{0}\"", Note = "Xbox", Paths = @"%ProgramFiles%\xemu\xemu.exe" },
            new Def { Id = "xenia", Name = "Xenia", Group = "emu", Match = @"^Xenia", Exe = "xenia_canary.exe|xenia.exe", FileArg = "\"{0}\"", Note = "Xbox 360" },
            new Def { Id = "mgba", Name = "mGBA", Group = "emu", Match = @"^mGBA", Exe = "mGBA.exe", FileArg = "\"{0}\"", Note = "GBA", Paths = @"%ProgramFiles%\mGBA\mGBA.exe" },
            new Def { Id = "project64", Name = "Project64", Group = "emu", Match = @"^Project64", Exe = "Project64.exe", FileArg = "\"{0}\"", Note = "N64", Paths = @"%ProgramFiles(x86)%\Project64 3.0\Project64.exe" },
            new Def { Id = "snes9x", Name = "Snes9x", Group = "emu", Match = @"^Snes9x", Exe = "snes9x-x64.exe|snes9x.exe", FileArg = "\"{0}\"", Note = "SNES" },
            new Def { Id = "mesen", Name = "Mesen", Group = "emu", Match = @"^Mesen", Exe = "Mesen.exe", FileArg = "\"{0}\"", Note = "NES · SNES · GB" },
            new Def { Id = "ares", Name = "ares", Group = "emu", Match = @"^ares\b", Exe = "ares.exe", FileArg = "\"{0}\"" },
            new Def { Id = "flycast", Name = "Flycast", Group = "emu", Match = @"^Flycast", Exe = "flycast.exe", FileArg = "\"{0}\"", Note = "Dreamcast" },
            new Def { Id = "redream", Name = "Redream", Group = "emu", Match = @"^redream", Exe = "redream.exe", FileArg = "\"{0}\"", Note = "Dreamcast" },
            new Def { Id = "mame", Name = "MAME", Group = "emu", Match = @"^MAME\b", Exe = "mame.exe|mame64.exe", FileArg = "\"{0}\"", Note = "Arcade", Paths = @"C:\mame\mame.exe" },
            new Def { Id = "scummvm", Name = "ScummVM", Group = "emu", Match = @"^ScummVM", Exe = "scummvm.exe", Paths = @"%ProgramFiles%\ScummVM\scummvm.exe" },
            new Def { Id = "dosbox", Name = "DOSBox", Group = "emu", Match = @"^DOSBox", Exe = "dosbox.exe|dosbox-x.exe|DOSBox.exe|dosbox-staging.exe", FileArg = "\"{0}\"", Note = "DOS",
                Paths = @"%LOCALAPPDATA%\Programs\DOSBox Staging\dosbox.exe|%ProgramFiles%\DOSBox Staging\dosbox.exe|%ProgramFiles(x86)%\DOSBox-0.74-3\DOSBox.exe|C:\DOSBox-X\dosbox-x.exe" },
            // Android 에뮬레이터
            new Def { Id = "bluestacks", Name = "BlueStacks", Group = "emu", Match = @"^BlueStacks", Exe = "HD-Player.exe", Note = "Android", Paths = @"%ProgramFiles%\BlueStacks_nxt\HD-Player.exe" },
            new Def { Id = "ldplayer", Name = "LDPlayer", Group = "emu", Match = @"^LDPlayer", Exe = "dnplayer.exe", Note = "Android", Paths = @"C:\LDPlayer\LDPlayer9\dnplayer.exe" },
            new Def { Id = "mumu", Name = "MuMu Player", Group = "emu", Match = @"^MuMu", Note = "Android" },
            new Def { Id = "nox", Name = "NoxPlayer", Group = "emu", Match = @"^Nox(Player)?\b", Exe = "Nox.exe", Note = "Android" },
            new Def { Id = "memu", Name = "MEmu", Group = "emu", Match = @"^MEmu", Exe = "MEmu.exe", Note = "Android" },
            new Def { Id = "gpg", Name = "Google Play Games", Group = "emu", Match = @"^Google Play Games", Note = "Android" },
            // 프런트엔드 · 런처
            new Def { Id = "esde", Name = "ES-DE", Group = "emu", Match = @"^(ES-DE|EmulationStation)", Exe = "ES-DE.exe|EmulationStation.exe", Note = "Frontend" },
            new Def { Id = "retrobat", Name = "RetroBat", Group = "emu", Match = @"^RetroBat", Exe = "retrobat.exe", Note = "Frontend", Paths = @"C:\RetroBat\retrobat.exe" },
            new Def { Id = "emudeck", Name = "EmuDeck", Group = "emu", Match = @"^EmuDeck", Exe = "EmuDeck.exe", Note = "Frontend", Paths = @"%LOCALAPPDATA%\Programs\EmuDeck\EmuDeck.exe" },
            new Def { Id = "launchbox", Name = "LaunchBox", Group = "emu", Match = @"^LaunchBox", Exe = "LaunchBox.exe", Note = "Frontend", Paths = @"%USERPROFILE%\LaunchBox\LaunchBox.exe" },
            new Def { Id = "bigbox", Name = "LaunchBox Big Box", Group = "emu", Match = @"^(LaunchBox|Big ?Box)", Exe = "BigBox.exe", Note = "Frontend", Paths = @"%USERPROFILE%\LaunchBox\BigBox.exe" },
            new Def { Id = "playnite", Name = "Playnite", Group = "emu", Match = @"^Playnite", Exe = "Playnite.DesktopApp.exe", Note = "Frontend", Paths = @"%LOCALAPPDATA%\Playnite\Playnite.DesktopApp.exe" },
            new Def { Id = "playnitefs", Name = "Playnite Fullscreen", Group = "emu", Match = @"^Playnite", Exe = "Playnite.FullscreenApp.exe", Note = "Frontend", Paths = @"%LOCALAPPDATA%\Playnite\Playnite.FullscreenApp.exe" },
            new Def { Id = "pegasus", Name = "Pegasus", Group = "emu", Match = @"^Pegasus", Exe = "pegasus-fe.exe", Note = "Frontend" },

            // ── 가상화 · SteamOS ──
            new Def { Id = "hyperv", Name = "Hyper-V", Group = "virt", Sys = @"%WINDIR%\System32\virtmgmt.msc", Kind = "hyperv" },
            new Def { Id = "vmware", Name = "VMware Workstation", Group = "virt", Match = @"^VMware Workstation", Exe = "vmware.exe", Kind = "vmware",
                Paths = @"%ProgramFiles(x86)%\VMware\VMware Workstation\vmware.exe|%ProgramFiles%\VMware\VMware Workstation\vmware.exe" },
            new Def { Id = "vmplayer", Name = "VMware Player", Group = "virt", Match = @"^VMware (Player|Workstation)", Exe = "vmplayer.exe", Kind = "vmware", Unless = "vmware",
                Paths = @"%ProgramFiles(x86)%\VMware\VMware Player\vmplayer.exe|%ProgramFiles(x86)%\VMware\VMware Workstation\vmplayer.exe" },
            new Def { Id = "virtualbox", Name = "VirtualBox", Group = "virt", Match = @"^(Oracle )?(VM )?VirtualBox", Exe = "VirtualBox.exe", Kind = "vbox", Paths = @"%ProgramFiles%\Oracle\VirtualBox\VirtualBox.exe" },
            new Def { Id = "qemu", Name = "QEMU", Group = "virt", Match = @"^QEMU", Exe = "qemu-system-x86_64w.exe|qemu-system-x86_64.exe", FileArg = "-m 4096 \"{0}\"", Paths = @"%ProgramFiles%\qemu\qemu-system-x86_64w.exe" },
            new Def { Id = "sandbox", Name = "Windows Sandbox", Group = "virt", Sys = @"%WINDIR%\System32\WindowsSandbox.exe" },

            // ── 원격 ──
            new Def { Id = "remotenow", Name = "FarHand", Group = "remote", Match = @"^(FarHand|RemoteNow)\b", Exe = "FarHand.exe", Note = "NAMU.LABS",
                Paths = @"%LOCALAPPDATA%\Programs\FarHand\FarHand.exe|%LOCALAPPDATA%\Programs\RemoteNow\FarHand.exe|%ProgramFiles%\FarHand\FarHand.exe|%LOCALAPPDATA%\Programs\RemoteNow\RemoteNow.exe|%ProgramFiles%\RemoteNow\RemoteNow.exe|%ProgramFiles%\NAMU.LABS\RemoteNow\RemoteNow.exe" },
            new Def { Id = "moonlight", Name = "Moonlight", Group = "remote", Match = @"^Moonlight", Exe = "Moonlight.exe", Addr = "stream \"{0}\" \"Desktop\"", Paths = @"%ProgramFiles%\Moonlight Game Streaming\Moonlight.exe" },
            new Def { Id = "parsec", Name = "Parsec", Group = "remote", Match = @"^Parsec\b", Exe = "parsecd.exe", Paths = @"%ProgramFiles%\Parsec\parsecd.exe|%APPDATA%\Parsec\parsecd.exe" },
            new Def { Id = "steamlink", Name = "Steam Link", Group = "remote", Match = @"^Steam Link", Exe = "SteamLink.exe|streaming_client.exe" },
            new Def { Id = "mstsc", Name = "원격 데스크톱 연결", Group = "remote", Sys = @"%WINDIR%\System32\mstsc.exe", Addr = "/v:{0}", Note = "RDP" },
            new Def { Id = "windowsapp", Name = "Windows App", Group = "remote", Appx = "MicrosoftCorporationII.Windows365", Note = "RDP · Cloud PC" },
            new Def { Id = "msrdc", Name = "Remote Desktop (MSRDC)", Group = "remote", Match = @"^Remote Desktop$", Exe = "msrdcw.exe", Paths = @"%ProgramFiles%\Remote Desktop\msrdcw.exe" },
            new Def { Id = "msrdstore", Name = "Microsoft Remote Desktop", Group = "remote", Appx = "Microsoft.RemoteDesktop" },
            new Def { Id = "xbox", Name = "Xbox", Group = "remote", Appx = "Microsoft.GamingApp", Note = "Remote Play · Cloud" },
            new Def { Id = "psremote", Name = "PS Remote Play", Group = "remote", Match = @"^PS Remote Play", Exe = "RemotePlay.exe", Paths = @"%ProgramFiles(x86)%\Sony\PS Remote Play\RemotePlay.exe" },
            new Def { Id = "chiaki", Name = "chiaki-ng", Group = "remote", Match = @"^chiaki", Exe = "chiaki.exe|chiaki-ng.exe", Note = "PS Remote Play" },
            new Def { Id = "geforcenow", Name = "GeForce NOW", Group = "remote", Match = @"^NVIDIA GeForce NOW", Exe = "GeForceNOW.exe", Note = "Cloud", Paths = @"%LOCALAPPDATA%\NVIDIA Corporation\GeForceNOW\CEF\GeForceNOW.exe" },
            new Def { Id = "shadow", Name = "Shadow PC", Group = "remote", Match = @"^Shadow( PC)?\b", Note = "Cloud PC" },
            new Def { Id = "crd", Name = "Chrome Remote Desktop", Group = "remote", Match = @"^Chrome Remote Desktop", Url = "https://remotedesktop.google.com/access" },
            new Def { Id = "rustdesk", Name = "RustDesk", Group = "remote", Match = @"^RustDesk", Exe = "rustdesk.exe", Addr = "--connect {0}", Paths = @"%ProgramFiles%\RustDesk\rustdesk.exe" },
            new Def { Id = "anydesk", Name = "AnyDesk", Group = "remote", Match = @"^AnyDesk", Exe = "AnyDesk.exe", Addr = "{0}", Paths = @"%ProgramFiles(x86)%\AnyDesk\AnyDesk.exe|%ProgramFiles%\AnyDesk\AnyDesk.exe" },
            new Def { Id = "teamviewer", Name = "TeamViewer", Group = "remote", Match = @"^TeamViewer", Exe = "TeamViewer.exe", Addr = "-i {0}", Paths = @"%ProgramFiles%\TeamViewer\TeamViewer.exe|%ProgramFiles(x86)%\TeamViewer\TeamViewer.exe" },
            new Def { Id = "splashtop", Name = "Splashtop", Group = "remote", Match = @"^Splashtop (Business|Personal|Remote Client)" },
            new Def { Id = "nomachine", Name = "NoMachine", Group = "remote", Match = @"^NoMachine", Exe = "nxplayer.exe", Paths = @"%ProgramFiles%\NoMachine\bin\nxplayer.exe|%ProgramFiles(x86)%\NoMachine\bin\nxplayer.exe" },
            new Def { Id = "realvnc", Name = "RealVNC Viewer", Group = "remote", Match = @"^(RealVNC )?VNC Viewer", Exe = "vncviewer.exe", Addr = "{0}", Paths = @"%ProgramFiles%\RealVNC\VNC Viewer\vncviewer.exe" },
            new Def { Id = "tightvnc", Name = "TightVNC Viewer", Group = "remote", Match = @"^TightVNC", Exe = "tvnviewer.exe", Addr = "{0}", Paths = @"%ProgramFiles%\TightVNC\tvnviewer.exe" },
        };

        // ═════════ 목록 (홈 · 설정 창이 씀) ═════════
        static List<Game> _found; static int _scanning; static readonly object _lock = new object();
        /// <summary>뒤에서 다시 찾은 결과가 바뀌면 (UI 스레드에서)</summary>
        public static event Action Changed;
        /// <summary>사이트 · 개발용 화면: 예시 목록</summary>
        public static bool Demo => Library.Demo;
        static string CacheFile => Path.Combine(Kit.DataDir, "apps-cache.tsv");

        /// <summary>보이는 항목 (찾은 것 + 직접 추가, 숨긴 것 빼고). 처음엔 저장해 둔 결과를 바로 쓰고 뒤에서 다시 찾음</summary>
        public static List<Game> Items()
        {
            if (Demo) return DemoList();
            EnsureLoaded();
            var hidden = new HashSet<string>(Kit.Get("games.hidden", "").Split('\n'));
            List<Game> l; lock (_lock) l = new List<Game>(_found);
            l.AddRange(User());
            var names = Names();
            foreach (var g in l) { if (g.BaseName == null) g.BaseName = g.Name; if (g.Kind != "user") g.Name = names.TryGetValue(g.Id, out var n) ? n : g.BaseName; }
            return l.Where(g => !hidden.Contains(g.Id)).GroupBy(g => g.Id).Select(x => x.First())
                .OrderBy(g => Array.IndexOf(Groups, g.Source)).ThenBy(Rank).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        static int Rank(Game g) => g.Note == SteamOsNote ? 0 : g.Kind == "vm" || g.Kind == "distro" ? 2 : g.Kind == "web" ? 3 : g.Kind == "user" ? 4 : 1;

        static void EnsureLoaded()
        {
            if (_found != null) return;
            List<Game> cached = null; bool stale = true;
            try
            {
                if (File.Exists(CacheFile))
                {
                    cached = File.ReadAllLines(CacheFile, Encoding.UTF8).Select(Parse).Where(g => g != null).ToList();
                    stale = (DateTime.Now - File.GetLastWriteTime(CacheFile)).TotalHours > 6;
                }
            }
            catch { cached = null; }
            lock (_lock) if (_found == null) _found = cached ?? new List<Game>();
            if (cached == null || stale) Refresh();
        }

        /// <summary>뒤에서 다시 찾기 (이미 찾는 중이면 그대로)</summary>
        public static void Refresh()
        {
            if (Demo || Interlocked.Exchange(ref _scanning, 1) == 1) return;
            Task.Run(() =>
            {
                try
                {
                    var l = Scan();
                    bool changed; lock (_lock) { changed = _found == null || Sig(_found) != Sig(l); _found = l; }
                    Save(l);
                    if (changed) Hub.Post(() => Changed?.Invoke());
                }
                catch (Exception ex) { Kit.Log("앱 찾기 오류: " + ex.Message); }
                finally { Interlocked.Exchange(ref _scanning, 0); }
            });
        }
        /// <summary>지금 바로 찾기 (이 스레드에서, 개발 · 설정 창용)</summary>
        public static List<Game> ScanNow()
        {
            var l = Scan(); lock (_lock) _found = l; Save(l); return Items();
        }
        public static bool Scanning => _scanning == 1;

        static string Sig(List<Game> l) => string.Join("\n", l.Select(Line));
        static void Save(List<Game> l)
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(CacheFile)); File.WriteAllLines(CacheFile, l.Select(Line), new UTF8Encoding(false)); } catch { }
        }
        static string Esc(string s) => (s ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
        static string Line(Game g) => string.Join("\t", new[] { g.Id, g.Source, g.Name, g.Launch, g.Exe, g.Folder, g.IconSrc, g.Note, g.Kind, g.Addr, g.FileArg, g.Admin ? "1" : "0" }.Select(Esc));
        static Game Parse(string line)
        {
            var p = line.Split('\t'); if (p.Length < 12 || !IsGroup(p[1])) return null;
            string N(string s) => s.Length == 0 ? null : s;
            return new Game { Id = p[0], Source = p[1], Name = p[2], Launch = p[3], Exe = N(p[4]), Folder = N(p[5]), IconSrc = N(p[6]), Note = N(p[7]), Kind = N(p[8]), Addr = N(p[9]), FileArg = N(p[10]), Admin = p[11] == "1" };
        }

        // ═════════ 직접 추가한 바로가기 (설정에 저장: id \t 분류 \t 이름 \t 실행 \t 아이콘 \t 관리자) ═════════
        public static List<Game> User()
        {
            var l = new List<Game>();
            foreach (var line in Kit.Get("apps.user", "").Split('\n'))
            {
                var p = line.Split('\t'); if (p.Length < 6 || !IsGroup(p[1])) continue;
                var exe = ExeOf(p[3]);
                l.Add(new Game { Id = "user:" + p[0], Source = p[1], Name = p[2], Launch = p[3], Exe = exe, Folder = SafeDir(exe), IconSrc = p[4].Length > 0 ? p[4] : exe, Admin = p[5] == "1", Kind = "user", Note = T("바로가기") });
            }
            return l;
        }
        /// <summary>바로가기 추가. launch = "exe" 인자 · URL · 파일</summary>
        public static void AddUser(string group, string name, string launch, string icon = null, bool admin = false)
        {
            var lines = Kit.Get("apps.user", "").Split('\n').Where(x => x.Contains('\t')).ToList();
            lines.Add(string.Join("\t", Guid.NewGuid().ToString("N").Substring(0, 10), group, Esc(name), Esc(launch), Esc(icon), admin ? "1" : "0"));
            Kit.Set("apps.user", string.Join("\n", lines));
        }
        public static void RemoveUser(Game g) => EditUser(g, null);
        public static void RenameUser(Game g, string name) => EditUser(g, name);
        static void EditUser(Game g, string rename)
        {
            if (g?.Id == null || !g.Id.StartsWith("user:")) return;
            var id = g.Id.Substring(5);
            var lines = Kit.Get("apps.user", "").Split('\n').Where(x => x.Contains('\t')).Select(x =>
            {
                var p = x.Split('\t'); if (p[0] != id) return x;
                if (rename == null) return null;
                p[2] = Esc(rename); return string.Join("\t", p);
            }).Where(x => x != null);
            Kit.Set("apps.user", string.Join("\n", lines));
            Unpin(g.Id);
        }
        /// <summary>찾은 항목의 이름 바꾸기 (원래 이름은 그대로 두고 따로 기억)</summary>
        public static void Rename(Game g, string name)
        {
            if (g.Kind == "user") { RenameUser(g, name); return; }
            var d = Names(); if (string.IsNullOrWhiteSpace(name)) d.Remove(g.Id); else d[g.Id] = name.Trim();
            Kit.Set("apps.names", string.Join("\n", d.Select(x => x.Key + "\t" + Esc(x.Value))));
        }
        static Dictionary<string, string> Names()
        {
            var d = new Dictionary<string, string>();
            foreach (var line in Kit.Get("apps.names", "").Split('\n')) { var p = line.Split('\t'); if (p.Length == 2 && p[1].Length > 0) d[p[0]] = p[1]; }
            return d;
        }
        /// <summary>실행 문자열에서 실행 파일 ("exe" 인자 → exe)</summary>
        public static string ExeOf(string launch)
        {
            if (string.IsNullOrEmpty(launch)) return null;
            var s = Environment.ExpandEnvironmentVariables(launch.Trim());
            if (s.StartsWith("\"")) { int q = s.IndexOf('"', 1); s = q > 0 ? s.Substring(1, q - 1) : s.Trim('"'); }
            return s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(s) ? s : null;
        }
        static string SafeDir(string p) { try { return p != null && File.Exists(p) ? Path.GetDirectoryName(p) : null; } catch { return null; } }
        public static string Q(string s) => "\"" + s + "\"";

        // ═════════ 홈 첫 줄에 고정 ═════════
        static List<string> PinIds() => Kit.Get("apps.pins", "").Split('\n').Where(x => x.Length > 0).ToList();
        public static bool IsPinned(Game g) => g != null && PinIds().Contains(g.Id);
        public static void Pin(Game g, bool on)
        {
            var l = PinIds(); l.Remove(g.Id); if (on) l.Insert(0, g.Id);
            Kit.Set("apps.pins", string.Join("\n", l.Take(12)));
        }
        static void Unpin(string id) { var l = PinIds(); if (l.Remove(id)) Kit.Set("apps.pins", string.Join("\n", l)); }
        /// <summary>고정한 항목 (고정한 순서)</summary>
        public static List<Game> Pinned(List<Game> items)
        {
            var ids = PinIds();
            return ids.Select(id => items.FirstOrDefault(g => g.Id == id)).Where(g => g != null).ToList();
        }

        // ═════════ 찾기 ═════════
        sealed class Uninst { public string Name, Icon, Loc, Uninstall; }

        static List<Game> Scan()
        {
            var sw = Stopwatch.StartNew();
            var un = ReadUninstall();
            List<string> lnks = null;
            var appx = AppxNames();
            string steam = null; try { steam = Library.SteamPath(); } catch { }
            var found = new List<Game>();
            var ids = new HashSet<string>(); var exes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in Defs)
            {
                if (d.Unless != null && ids.Contains(d.Unless)) continue;
                Game g;
                try { g = Resolve(d, un, () => lnks ?? (lnks = StartMenu()), appx, steam); } catch (Exception ex) { Kit.Log("앱 찾기 " + d.Id + ": " + ex.Message); continue; }
                if (g == null) continue;
                if (g.Exe != null && !exes.Add(g.Exe)) continue;
                ids.Add(d.Id); found.Add(g);
            }
            try { found.AddRange(SunshineWeb()); } catch { }
            try { found.AddRange(Wsl()); } catch { }
            try { found.AddRange(VBoxVms(found.FirstOrDefault(x => x.Id == "tool:virtualbox"))); } catch { }
            try { found.AddRange(VmwareVms(found.FirstOrDefault(x => x.Id == "tool:vmware") ?? found.FirstOrDefault(x => x.Id == "tool:vmplayer"))); } catch { }
            Kit.Log("앱 찾기: " + found.Count + "개 · " + sw.ElapsedMilliseconds + " ms");
            return found;
        }

        static string X(string p, string steam)
        {
            if (p.Contains("%STEAM%")) { if (steam == null) return null; p = p.Replace("%STEAM%", steam); }
            return Environment.ExpandEnvironmentVariables(p);
        }
        static bool Has(string p) { try { return !string.IsNullOrEmpty(p) && File.Exists(p); } catch { return false; } }

        static Game Make(Def d, string exe, string launch = null)
        {
            var g = new Game
            {
                Id = "tool:" + d.Id, Name = d.Sys != null || d.Id == "mstsc" ? T(d.Name) : d.Name, Source = d.Group, Exe = exe, IconSrc = exe,
                Launch = launch ?? (d.Url ?? Q(exe)), Folder = d.Sys != null ? null : SafeDir(exe),
                Note = d.Note == "Frontend" ? T("프런트엔드") : d.Note, Kind = d.Kind ?? "app", Addr = d.Addr, FileArg = d.FileArg,
            };
            return g;
        }

        static Game Resolve(Def d, List<Uninst> un, Func<List<string>> lnks, List<string> appx, string steam)
        {
            if (d.Sys != null) { var p = X(d.Sys, steam); return Has(p) ? Make(d, p, p.EndsWith(".msc", StringComparison.OrdinalIgnoreCase) ? p : Q(p)) : null; }
            if (d.Appx != null) return Appx(d, appx);
            var exes = d.Exes;
            string exe = null;
            // 1) 알려진 자리
            foreach (var p in d.Paths.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)) { var x = X(p, steam); if (Has(x)) { exe = x; break; } }
            // 2) App Paths
            if (exe == null) foreach (var e in exes) { exe = AppPath(e); if (exe != null) break; }
            // 3) 제거 목록
            if (exe == null && d.Rx != null)
                foreach (var u in un) if (d.Rx.IsMatch(u.Name)) { exe = FromUninstall(u, exes); if (exe != null) break; }
            // 4) 시작 메뉴 바로가기
            if (exe == null && d.Rx != null)
                foreach (var l in lnks())
                {
                    if (!d.Rx.IsMatch(Path.GetFileNameWithoutExtension(l))) continue;
                    var t = ShellLink.Target(l);
                    if (Has(t) && t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && (exes.Length == 0 ? !Junk(t) : exes.Contains(Path.GetFileName(t), StringComparer.OrdinalIgnoreCase))) { exe = t; break; }
                }
            // 5) scoop · winget
            if (exe == null)
                foreach (var e in exes)
                {
                    var s1 = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\scoop\apps\" + (d.Scoop ?? d.Id) + @"\current\" + e);
                    var s2 = Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Microsoft\WinGet\Links\" + e);
                    if (Has(s1)) { exe = s1; break; }
                    if (Has(s2)) { exe = s2; break; }
                }
            return exe == null ? null : Make(d, exe);
        }
        static bool Junk(string exe) => Regex.IsMatch(Path.GetFileName(exe), "unins|uninstall|setup|update|crash|helper|install", RegexOptions.IgnoreCase);

        static string FromUninstall(Uninst u, string[] exes)
        {
            string icon = Clean(u.Icon);
            bool ok(string p) => Has(p) && p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
            if (ok(icon) && (exes.Length == 0 ? !Junk(icon) : exes.Contains(Path.GetFileName(icon), StringComparer.OrdinalIgnoreCase))) return icon;
            var dirs = new List<string>();
            if (!string.IsNullOrEmpty(u.Loc)) dirs.Add(u.Loc.Trim().Trim('"'));
            if (icon != null) dirs.Add(SafeParent(icon));
            var us = Clean(u.Uninstall); if (us != null) dirs.Add(SafeParent(us));
            foreach (var dir in dirs.Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase))
                foreach (var e in exes)
                    foreach (var c in new[] { Path.Combine(dir, e), Path.Combine(dir, "bin", e) })
                        if (ok(c)) return c;
            return null;
        }
        static string SafeParent(string p) { try { return Path.GetDirectoryName(p); } catch { return null; } }
        /// <summary>"C:\x\a.exe",0 → C:\x\a.exe · "C:\x\u.exe" /S → C:\x\u.exe</summary>
        static string Clean(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = s.Trim();
            if (s.StartsWith("\"")) { int q = s.IndexOf('"', 1); return q > 0 ? s.Substring(1, q - 1) : s.Trim('"'); }
            int e = s.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (e > 0) return s.Substring(0, e + 4);
            int c = s.LastIndexOf(','); return c > 0 ? s.Substring(0, c) : s;
        }

        static List<Uninst> ReadUninstall()
        {
            var l = new List<Uninst>();
            foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
                foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                {
                    try
                    {
                        using (var b = RegistryKey.OpenBaseKey(hive, view))
                        using (var k = b.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                        {
                            if (k == null) continue;
                            foreach (var n in k.GetSubKeyNames())
                                try
                                {
                                    using (var s = k.OpenSubKey(n))
                                    {
                                        var name = s?.GetValue("DisplayName") as string; if (string.IsNullOrWhiteSpace(name)) continue;
                                        l.Add(new Uninst { Name = name.Trim(), Icon = s.GetValue("DisplayIcon") as string, Loc = s.GetValue("InstallLocation") as string, Uninstall = s.GetValue("UninstallString") as string });
                                    }
                                }
                                catch { }
                        }
                    }
                    catch { }
                }
            return l;
        }

        static string AppPath(string exe)
        {
            foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
                try
                {
                    using (var k = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + exe))
                    {
                        var p = Clean(k?.GetValue("") as string);
                        if (p != null) { p = Environment.ExpandEnvironmentVariables(p); if (Has(p)) return p; }
                    }
                }
                catch { }
            return null;
        }

        static List<string> StartMenu()
        {
            var l = new List<string>();
            foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), Environment.GetFolderPath(Environment.SpecialFolder.Programs), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) })
                try { if (Directory.Exists(root)) l.AddRange(Directory.EnumerateFiles(root, "*.lnk", root.EndsWith("Desktop", StringComparison.OrdinalIgnoreCase) ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories).Take(3000)); } catch { }
            return l;
        }

        // ── Store 패키지 ──
        const string PkgRoot = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";
        static List<string> AppxNames()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(PkgRoot)) return k?.GetSubKeyNames().ToList() ?? new List<string>(); } catch { return new List<string>(); }
        }
        static Game Appx(Def d, List<string> names)
        {
            // 주 패키지만 (Name_Version_Arch__PublisherId) — 리소스 조각(_split.scale-150_) 은 빼고
            var full = names.Where(n => n.StartsWith(d.Appx + "_", StringComparison.OrdinalIgnoreCase) && n.Contains("__")).OrderBy(n => n, StringComparer.Ordinal).LastOrDefault();
            if (full == null) return null;
            string root = null;
            try { using (var k = Registry.CurrentUser.OpenSubKey(PkgRoot + "\\" + full)) root = k?.GetValue("PackageRootFolder") as string; } catch { }
            string family = d.Appx + "_" + full.Substring(full.LastIndexOf('_') + 1), app = "App", exe = null;
            try
            {
                var man = root == null ? null : Path.Combine(root, "AppxManifest.xml");
                if (Has(man))
                {
                    var m = Regex.Match(File.ReadAllText(man), "<Application\\s[^>]*>", RegexOptions.IgnoreCase);
                    var id = Regex.Match(m.Value, "\\bId=\"([^\"]+)\""); if (id.Success) app = id.Groups[1].Value;
                    var ex = Regex.Match(m.Value, "\\bExecutable=\"([^\"]+)\""); if (ex.Success) exe = Path.Combine(root, ex.Groups[1].Value);
                }
            }
            catch { }
            var aumid = @"shell:AppsFolder\" + family + "!" + app;
            var g = Make(d, null, aumid);
            g.IconSrc = aumid; g.Exe = null; g.Folder = null; g.Kind = "store";
            return g;
        }

        // ── Sunshine · Apollo 웹 설정 ──
        static IEnumerable<Game> SunshineWeb()
        {
            foreach (var h in Remote.SunshineHosts().Where(x => x.name != "StreamOn"))
            {
                var exe = Path.Combine(h.dir, "sunshine.exe");
                yield return new Game { Id = "tool:web:" + h.name.ToLowerInvariant(), Source = "remote", Name = I18n.F("{0} 웹 설정", h.name), Launch = "https://localhost:47990", IconSrc = Has(exe) ? exe : null, Kind = "web", Note = T("서버 · 웹 관리") };
            }
        }

        // ── WSL 배포판 ──
        static IEnumerable<Game> Wsl()
        {
            var wsl = Environment.ExpandEnvironmentVariables(@"%WINDIR%\System32\wsl.exe");
            if (!Has(wsl)) yield break;
            var list = new List<string>();
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Lxss"))
                    if (k != null)
                        foreach (var n in k.GetSubKeyNames())
                            using (var s = k.OpenSubKey(n)) { var dn = s?.GetValue("DistributionName") as string; if (!string.IsNullOrEmpty(dn)) list.Add(dn); }
            }
            catch { }
            foreach (var dn in list.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (dn.StartsWith("docker-desktop", StringComparison.OrdinalIgnoreCase)) continue;   // 도커 내부용
                yield return new Game
                {
                    Id = "tool:wsl:" + dn.ToLowerInvariant(), Source = "virt", Name = dn, Launch = Q(wsl) + " -d " + Q(dn) + " --cd ~", Exe = wsl, IconSrc = wsl, Kind = "distro",
                    Note = SteamOsName.IsMatch(dn) ? SteamOsNote : "WSL",
                };
            }
        }

        // ── VirtualBox VM ──
        static IEnumerable<Game> VBoxVms(Game vbox)
        {
            if (vbox?.Exe == null) yield break;
            var home = Environment.GetEnvironmentVariable("VBOX_USER_HOME");
            if (string.IsNullOrEmpty(home)) home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".VirtualBox");
            var xml = Path.Combine(home, "VirtualBox.xml"); if (!Has(xml)) yield break;
            string text; try { text = File.ReadAllText(xml); } catch { yield break; }
            var dir = Path.GetDirectoryName(vbox.Exe);
            var vm = Path.Combine(dir, "VirtualBoxVM.exe"); var manage = Path.Combine(dir, "VBoxManage.exe");
            foreach (Match m in Regex.Matches(text, "<MachineEntry\\s[^>]*>"))
            {
                var uuid = Regex.Match(m.Value, "uuid=\"\\{?([0-9a-fA-F-]+)\\}?\"").Groups[1].Value;
                var src = System.Net.WebUtility.HtmlDecode(Regex.Match(m.Value, "src=\"([^\"]+)\"").Groups[1].Value);
                if (uuid.Length == 0 || src.Length == 0) continue;
                if (!Path.IsPathRooted(src)) src = Path.Combine(home, src);
                string name = Path.GetFileNameWithoutExtension(src);
                try { if (Has(src)) { var head = ReadHead(src, 8192); var nm = Regex.Match(head, "<Machine\\s[^>]*\\bname=\"([^\"]+)\""); if (nm.Success) name = System.Net.WebUtility.HtmlDecode(nm.Groups[1].Value); } } catch { }
                string launch = Has(vm) ? Q(vm) + " --startvm " + Q("{" + uuid + "}") : Has(manage) ? Q(manage) + " startvm " + Q("{" + uuid + "}") : null;
                if (launch == null) continue;
                yield return new Game { Id = "tool:vbox:" + uuid.ToLowerInvariant(), Source = "virt", Name = name, Launch = launch, Exe = vbox.Exe, IconSrc = vbox.Exe, Kind = "vm", Note = SteamOsName.IsMatch(name) ? SteamOsNote : "VirtualBox" };
            }
        }
        static string ReadHead(string path, int n)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            { var b = new byte[Math.Min(n, (int)Math.Min(int.MaxValue, fs.Length))]; int r = fs.Read(b, 0, b.Length); return Encoding.UTF8.GetString(b, 0, r); }
        }

        // ── VMware VM (.vmx) ──
        static IEnumerable<Game> VmwareVms(Game vmw)
        {
            if (vmw?.Exe == null) yield break;
            var paths = new List<string>();
            try
            {
                var inv = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VMware", "inventory.vmls");
                if (Has(inv)) foreach (Match m in Regex.Matches(File.ReadAllText(inv), "^vmlist\\d+\\.config\\s*=\\s*\"([^\"]+\\.vmx)\"", RegexOptions.Multiline | RegexOptions.IgnoreCase)) paths.Add(m.Groups[1].Value);
                var pref = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VMware", "preferences.ini");
                if (Has(pref)) foreach (Match m in Regex.Matches(File.ReadAllText(pref), "^pref\\.mruVM\\d+\\.filename\\s*=\\s*\"([^\"]+\\.vmx)\"", RegexOptions.Multiline | RegexOptions.IgnoreCase)) paths.Add(m.Groups[1].Value);
                var docs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Virtual Machines");
                if (Directory.Exists(docs)) foreach (var d in Directory.GetDirectories(docs)) paths.AddRange(Directory.GetFiles(d, "*.vmx"));
            }
            catch { }
            bool player = Path.GetFileName(vmw.Exe).Equals("vmplayer.exe", StringComparison.OrdinalIgnoreCase);
            foreach (var p in paths.Where(Has).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string name = Path.GetFileNameWithoutExtension(p);
                try { var m = Regex.Match(ReadHead(p, 65536), "^displayName\\s*=\\s*\"([^\"]+)\"", RegexOptions.Multiline | RegexOptions.IgnoreCase); if (m.Success) name = m.Groups[1].Value; } catch { }
                yield return new Game
                {
                    Id = "tool:vmx:" + p.ToLowerInvariant(), Source = "virt", Name = name, Launch = Q(vmw.Exe) + (player ? " " : " -x ") + Q(p), Exe = vmw.Exe, IconSrc = vmw.Exe, Folder = Path.GetDirectoryName(p), Kind = "vm",
                    Note = SteamOsName.IsMatch(name) ? SteamOsNote : "VMware",
                };
            }
        }

        /// <summary>찾은 앱 (Id = tool:&lt;id&gt;) 중 kind 인 것</summary>
        public static Game Find(List<Game> items, string kind) => items.FirstOrDefault(g => g.Kind == kind);

        // ═════════ 예시 (사이트 · 개발용 화면) ═════════
        public static List<Game> DemoItems() => DemoList();
        static List<Game> DemoList() => new List<Game>
        {
            new Game { Id = "demo:ra", Source = "emu", Name = "RetroArch", Launch = "", Kind = "retroarch", Note = "libretro" },
            new Game { Id = "demo:dolphin", Source = "emu", Name = "Dolphin", Launch = "", Kind = "app", Note = "GameCube · Wii" },
            new Game { Id = "demo:pcsx2", Source = "emu", Name = "PCSX2", Launch = "", Kind = "app", Note = "PS2" },
            new Game { Id = "demo:eden", Source = "emu", Name = "Eden", Launch = "", Kind = "app", Note = "Switch" },
            new Game { Id = "demo:esde", Source = "emu", Name = "ES-DE", Launch = "", Kind = "app", Note = T("프런트엔드") },
            new Game { Id = "demo:steamos", Source = "virt", Name = "SteamOS 3.7", Launch = "", Kind = "vm", Note = SteamOsNote },
            new Game { Id = "demo:vbox", Source = "virt", Name = "VirtualBox", Launch = "", Kind = "vbox" },
            new Game { Id = "demo:hyperv", Source = "virt", Name = "Hyper-V", Launch = "", Kind = "hyperv" },
            new Game { Id = "demo:ubuntu", Source = "virt", Name = "Ubuntu", Launch = "", Kind = "distro", Note = "WSL" },
            new Game { Id = "demo:remotenow", Source = "remote", Name = "FarHand", Launch = "", Kind = "app", Note = "NAMU.LABS" },
            new Game { Id = "demo:moonlight", Source = "remote", Name = "Moonlight", Launch = "", Kind = "app", Addr = "{0}" },
            new Game { Id = "demo:parsec", Source = "remote", Name = "Parsec", Launch = "", Kind = "app" },
            new Game { Id = "demo:mstsc", Source = "remote", Name = T("원격 데스크톱 연결"), Launch = "", Kind = "app", Note = "RDP" },
        };
    }

    /// <summary>파일 · 앱의 큰 아이콘 (탐색기와 같은 그림, 투명 배경 유지)</summary>
    public static class ShellIcon
    {
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm); }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
        [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int size, ref DIBSECTION ds);
        [StructLayout(LayoutKind.Sequential)]
        struct DIBSECTION
        {
            public int bmType, bmWidth, bmHeight, bmWidthBytes; public ushort bmPlanes, bmBitsPixel; public IntPtr bmBits;
            public uint biSize; public int biWidth, biHeight; public ushort biPlanes, biBitCount; public uint biCompression, biSizeImage; public int biXPels, biYPels; public uint biClrUsed, biClrImportant;
            public uint bf0, bf1, bf2; public IntPtr dshSection; public uint dsOffset;
        }

        /// <summary>경로 · shell:AppsFolder\... 의 아이콘 (실패하면 null)</summary>
        public static Bitmap Get(string path, int size = 128)
        {
            if (string.IsNullOrEmpty(path)) return null;
            IShellItemImageFactory f = null;
            try
            {
                var iid = typeof(IShellItemImageFactory).GUID;
                if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out f) != 0 || f == null) return null;
                if (f.GetImage(new SIZE { cx = size, cy = size }, 0x4 /* ICONONLY */, out var h) != 0 || h == IntPtr.Zero) return null;
                try { return FromDib(h); } finally { DeleteObject(h); }
            }
            catch { return null; }
            finally { if (f != null) Marshal.ReleaseComObject(f); }
        }

        static Bitmap FromDib(IntPtr h)
        {
            var ds = new DIBSECTION();
            if (GetObject(h, Marshal.SizeOf(typeof(DIBSECTION)), ref ds) == 0 || ds.bmBitsPixel != 32 || ds.bmBits == IntPtr.Zero) return Image.FromHbitmap(h);
            int w = ds.bmWidth, ht = ds.bmHeight, stride = ds.bmWidthBytes;
            bool bottomUp = ds.biHeight > 0;
            var bmp = new Bitmap(w, ht, PixelFormat.Format32bppPArgb);
            var bd = bmp.LockBits(new Rectangle(0, 0, w, ht), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try
            {
                var row = new byte[stride]; int n = Math.Min(stride, bd.Stride);
                for (int y = 0; y < ht; y++)
                {
                    Marshal.Copy(IntPtr.Add(ds.bmBits, (bottomUp ? ht - 1 - y : y) * stride), row, 0, stride);
                    Marshal.Copy(row, 0, IntPtr.Add(bd.Scan0, y * bd.Stride), n);
                }
            }
            finally { bmp.UnlockBits(bd); }
            return bmp;
        }
    }
}
