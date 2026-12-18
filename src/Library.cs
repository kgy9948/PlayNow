// 게임 목록: Steam · Epic 자동 + 직접 추가 + 기본 앱(바탕 화면 · 탐색기 · 브라우저 · Steam 빅 픽처)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    public sealed class Game
    {
        public string Id, Name, Source, Launch, Exe, Art, Folder;   // Source: steam · epic · manual · app · emu · virt · remote (AppScan)
        /// <summary>AppScan 항목: 설명(플랫폼 · SteamOS …) · 종류(app · vm · distro · user · retroarch …) · 주소 인자 · 파일 인자 · 아이콘 출처</summary>
        public string Note, Kind, Addr, FileArg, IconSrc, BaseName;
        /// <summary>관리자 권한으로 실행 (Hyper-V vmconnect 등)</summary>
        public bool Admin;
        public bool IsTool => AppScan.IsGroup(Source);
        public DateTime Played;
        public bool IsApp => Source == "app";
        Image _img; bool _tried;
        /// <summary>표지 (없으면 exe 아이콘, 그것도 없으면 null)</summary>
        public Image Image
        {
            get
            {
                if (_tried) return _img; _tried = true;
                try
                {
                    if (!string.IsNullOrEmpty(Art) && File.Exists(Art)) using (var s = new MemoryStream(File.ReadAllBytes(Art))) _img = new Bitmap(Image.FromStream(s));
                    else if (!string.IsNullOrEmpty(IconSrc)) _img = ShellIcon.Get(IconSrc);   // 큰 아이콘 (Store 앱은 shell:AppsFolder\…)
                    if (_img == null && string.IsNullOrEmpty(Art) && !string.IsNullOrEmpty(Exe) && File.Exists(Exe)) _img = ShellIcon.Get(Exe) ?? IconOf(Exe);
                }
                catch { }
                return _img;
            }
        }
        static Image IconOf(string exe) { using (var ic = Icon.ExtractAssociatedIcon(exe)) return ic?.ToBitmap(); }
        public bool Portrait => _img != null && _img.Height > _img.Width * 1.2;
        /// <summary>가로 큰 그림 (Steam library_hero). 넓은 칸 · 배경에 씀</summary>
        public string HeroArt;
        Image _hero; bool _heroTried;
        public Image Hero
        {
            get
            {
                if (_heroTried) return _hero; _heroTried = true;
                try { if (!string.IsNullOrEmpty(HeroArt) && File.Exists(HeroArt)) using (var s = new MemoryStream(File.ReadAllBytes(HeroArt))) _hero = new Bitmap(Image.FromStream(s)); } catch { }
                return _hero;
            }
        }
    }

    public static class Library
    {
        static List<Game> _cache; static DateTime _at;
        /// <summary>사이트용 화면 찍기: 실제 라이브러리 대신 예시 게임</summary>
        public static bool Demo;
        internal static List<Game> DemoList()
        {
            var names = new[] { ("Starfall Odyssey", "steam"), ("Neon Drift", "steam"), ("Pixel Kingdom", "epic"), ("Deep Sea Rescue", "steam"), ("Skyline Racer", "epic"),
                ("Moonlit Garden", "steam"), ("Mecha Tactics", "steam"), ("Frost Harbor", "epic"), ("Lantern Quest", "steam"), ("RetroArch", "manual"), ("Dolphin", "manual"), ("Cloud Arena", "steam") };
            var now = DateTime.Now;
            return names.Select((n, i) => new Game { Id = "demo" + i, Name = n.Item1, Source = n.Item2, Launch = "", Played = i < 6 ? now.AddHours(-(i * 9 + 2)) : DateTime.MinValue }).ToList();
        }

        public static List<Game> All(bool refresh = false)
        {
            if (Demo) return _cache = DemoList();
            if (!refresh && _cache != null && (DateTime.Now - _at).TotalMinutes < 2) return _cache;
            var list = new List<Game>();
            foreach (var st in Stores.All)   // 켠 스토어만 (기본: Steam)
                if (Stores.On(st.id))
                    try { list.AddRange(Stores.Read(st.id)); } catch (Exception ex) { Kit.Log(st.name + " 목록 오류: " + ex.Message); }
            list.AddRange(Manual());
            var played = Played();
            foreach (var g in list) if (played.TryGetValue(g.Id, out var t) && t > g.Played) g.Played = t;
            _cache = list.GroupBy(g => g.Id).Select(x => x.First()).OrderByDescending(g => g.Played).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            _at = DateTime.Now;
            return _cache;
        }

        /// <summary>홈 아래 줄의 기본 앱</summary>
        public static List<Game> Apps()
        {
            var l = new List<Game>
            {
                new Game { Id = "app:desktop", Name = I18n.T("바탕 화면"), Source = "app", Launch = "desktop" },
                new Game { Id = "app:explorer", Name = I18n.T("파일 탐색기"), Source = "app", Launch = "explorer.exe", Exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe") },
                new Game { Id = "app:browser", Name = I18n.T("웹 브라우저"), Source = "app", Launch = "https://www.google.com" },
            };
            if (SteamPath() is string sp) l.Add(new Game { Id = "app:bigpicture", Name = I18n.T("Steam 전체 화면"), Source = "app", Launch = "steam://open/bigpicture", Exe = Path.Combine(sp, "steam.exe") });
            return l;
        }

        // ── 실행 기록 (PlayNow 에서 실행한 것) ──
        static Dictionary<string, DateTime> Played()
        {
            var d = new Dictionary<string, DateTime>();
            foreach (var line in Kit.Get("played", "").Split('\n'))
            {
                var p = line.Split('\t');
                if (p.Length == 2 && long.TryParse(p[1], out var t)) d[p[0]] = DateTime.FromFileTimeUtc(t).ToLocalTime();
            }
            return d;
        }
        public static void MarkPlayed(Game g)
        {
            var d = Played(); d[g.Id] = DateTime.Now; g.Played = DateTime.Now;
            Kit.Set("played", string.Join("\n", d.OrderByDescending(x => x.Value).Take(200).Select(x => x.Key + "\t" + x.Value.ToUniversalTime().ToFileTimeUtc())));
            _cache = _cache?.OrderByDescending(x => x.Played).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>실행. 오류 문자열 또는 null</summary>
        public static string Launch(Game g)
        {
            try
            {
                if (!g.IsApp) MarkPlayed(g);
                if (g.Launch == "desktop") return null;   // 홈만 닫음
                var cmd = Environment.ExpandEnvironmentVariables(g.Launch); string args = "";
                if (cmd.StartsWith("\"")) { int q = cmd.IndexOf('"', 1); if (q > 0) { args = cmd.Substring(q + 1).Trim(); cmd = cmd.Substring(1, q - 1); } }   // "exe" 인자
                var psi = new System.Diagnostics.ProcessStartInfo(cmd, args) { UseShellExecute = true };
                if (!string.IsNullOrEmpty(g.Folder) && Directory.Exists(g.Folder)) psi.WorkingDirectory = g.Folder;
                if (g.Admin) psi.Verb = "runas";   // 확인 창 (UAC) — 취소하면 오류 문구
                System.Diagnostics.Process.Start(psi);
                Kit.Log("실행: " + g.Name);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        // ── Steam ──
        public static string SteamPath()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    var p = (k?.GetValue("SteamPath") as string)?.Replace('/', '\\');
                    if (p != null && Directory.Exists(p)) return p;
                }
            }
            catch { }
            var def = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
            return Directory.Exists(def) ? def : null;
        }

        static readonly Regex KV = new Regex("\"([^\"]+)\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\"");
        static Dictionary<string, string> Acf(string text)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in KV.Matches(text)) if (!d.ContainsKey(m.Groups[1].Value)) d[m.Groups[1].Value] = m.Groups[2].Value.Replace("\\\\", "\\");
            return d;
        }

        static readonly HashSet<string> SteamTools = new HashSet<string> { "228980", "1070560", "1391110", "1628350", "1493710", "2180100", "1826330", "250820" };

        public static IEnumerable<Game> Steam()
        {
            var sp = SteamPath(); if (sp == null) yield break;
            var libs = new List<string> { Path.Combine(sp, "steamapps") };
            var vdf = Path.Combine(sp, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
                foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                    libs.Add(Path.Combine(m.Groups[1].Value.Replace("\\\\", "\\"), "steamapps"));
            foreach (var lib in libs.Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists))
                foreach (var f in Directory.GetFiles(lib, "appmanifest_*.acf"))
                {
                    Dictionary<string, string> a;
                    try { a = Acf(File.ReadAllText(f)); } catch { continue; }
                    if (!a.TryGetValue("appid", out var id) || !a.TryGetValue("name", out var name)) continue;
                    if (SteamTools.Contains(id) || Regex.IsMatch(name, "Redistributable|Proton|Steam Linux Runtime|Steamworks|SteamVR", RegexOptions.IgnoreCase)) continue;
                    var g = new Game { Id = "steam:" + id, Name = name, Source = "steam", Launch = "steam://rungameid/" + id, Art = SteamArt(sp, id), HeroArt = SteamArt(sp, id, "library_hero.jpg") };
                    if (a.TryGetValue("installdir", out var dir)) g.Folder = Path.Combine(lib, "common", dir);
                    if (a.TryGetValue("LastPlayed", out var lp) && long.TryParse(lp, out var t) && t > 0) g.Played = DateTimeOffset.FromUnixTimeSeconds(t).LocalDateTime;
                    yield return g;
                }
        }

        /// <summary>Steam 이 받아 둔 표지 (세로 600×900 먼저, 없으면 가로 머리 그림)</summary>
        static string SteamArt(string sp, string id, params string[] pats)
        {
            var cache = Path.Combine(sp, "appcache", "librarycache");
            if (pats.Length == 0) pats = new[] { "library_600x900.jpg", "library_capsule.jpg", "header.jpg", "library_header.jpg" };
            try
            {
                foreach (var pat in pats)
                {
                    var flat = Path.Combine(cache, id + "_" + pat);
                    if (File.Exists(flat)) return flat;
                    var dir = Path.Combine(cache, id);
                    if (Directory.Exists(dir))
                    {
                        // 언어별 그림도 (library_600x900_koreana.jpg 등). library_hero_blur 같은 다른 그림은 빼고
                        string stem = Path.GetFileNameWithoutExtension(pat), ext = Path.GetExtension(pat);
                        var hit = Directory.GetFiles(dir, stem + "*" + ext, SearchOption.AllDirectories)
                            .Select(f => (f, rest: Path.GetFileNameWithoutExtension(f).Substring(stem.Length)))
                            .Where(x => x.rest.Length == 0 || x.rest[0] == '_' && x.rest.IndexOf('_', 1) < 0)
                            .OrderBy(x => x.rest.Length).Select(x => x.f).FirstOrDefault();
                        if (hit != null) return hit;
                    }
                }
            }
            catch { }
            return null;
        }

        // ── Epic ──
        public static IEnumerable<Game> Epic()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "EpicGamesLauncher", "Data", "Manifests");
            if (!Directory.Exists(dir)) yield break;
            foreach (var f in Directory.GetFiles(dir, "*.item"))
            {
                object o; try { o = MiniJson.Parse(File.ReadAllText(f)); } catch { continue; }
                var name = MiniJson.Str(o, "DisplayName"); var app = MiniJson.Str(o, "AppName");
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(app)) continue;
                var cats = MiniJson.Arr(MiniJson.Get(o, "AppCategories"));
                if (cats != null && !cats.Any(c => (c as string) == "games")) continue;
                var loc = MiniJson.Str(o, "InstallLocation") ?? ""; var exe = MiniJson.Str(o, "LaunchExecutable") ?? "";
                string ns = MiniJson.Str(o, "CatalogNamespace") ?? "", item = MiniJson.Str(o, "CatalogItemId") ?? "";
                yield return new Game
                {
                    Id = "epic:" + app, Name = name, Source = "epic", Folder = loc,
                    Launch = "com.epicgames.launcher://apps/" + Uri.EscapeDataString(ns + ":" + item + ":" + app) + "?action=launch&silent=true",
                    Exe = exe.Length > 0 ? Path.Combine(loc, exe) : null,
                };
            }
        }

        // ── 직접 추가 ──
        public static List<Game> Manual()
        {
            var list = new List<Game>();
            foreach (var line in Kit.Get("games.manual", "").Split('\n'))
            {
                var p = line.Split('\t'); if (p.Length < 2) continue;
                list.Add(new Game { Id = "manual:" + p[1].ToLowerInvariant(), Name = p[0], Source = "manual", Launch = p[1], Exe = p[1].EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? p[1] : null, Folder = SafeDir(p[1]), Art = p.Length > 2 && p[2].Length > 0 ? p[2] : null });
            }
            return list;
        }
        static string SafeDir(string p) { try { return File.Exists(p) ? Path.GetDirectoryName(p) : null; } catch { return null; } }

        public static void AddManual(string name, string path)
        {
            var lines = Kit.Get("games.manual", "").Split('\n').Where(l => l.Contains('\t') && !l.Split('\t')[1].Equals(path, StringComparison.OrdinalIgnoreCase)).ToList();
            lines.Add(name.Replace('\t', ' ') + "\t" + path);
            Kit.Set("games.manual", string.Join("\n", lines)); _cache = null;
        }
        public static void RemoveManual(string path)
        {
            Kit.Set("games.manual", string.Join("\n", Kit.Get("games.manual", "").Split('\n').Where(l => l.Contains('\t') && !l.Split('\t')[1].Equals(path, StringComparison.OrdinalIgnoreCase))));
            _cache = null;
        }
        public static void Hide(Game g)
        {
            if (g.Source == "manual") { RemoveManual(g.Launch); return; }
            Kit.Set("games.hidden", (Kit.Get("games.hidden", "") + "\n" + g.Id).Trim()); _cache = null;
        }
        public static List<Game> Visible(bool refresh = false)
        {
            var hidden = new HashSet<string>(Kit.Get("games.hidden", "").Split('\n'));
            return All(refresh).Where(g => !hidden.Contains(g.Id)).ToList();
        }

        /// <summary>게임 폴더 안의 실행 파일 이름 (키 맵핑 프로필용). 가장 큰 exe</summary>
        public static string GuessExe(Game g)
        {
            if (!string.IsNullOrEmpty(g.Exe)) return Mapper.Norm(g.Exe);
            try
            {
                if (string.IsNullOrEmpty(g.Folder) || !Directory.Exists(g.Folder)) return null;
                var bad = new Regex("unins|setup|crash|redist|vc_|dxsetup|launcher|helper|report|install", RegexOptions.IgnoreCase);
                return Directory.EnumerateFiles(g.Folder, "*.exe", SearchOption.AllDirectories).Take(400)
                    .Where(f => !bad.IsMatch(Path.GetFileName(f))).OrderByDescending(f => new FileInfo(f).Length).Select(Mapper.Norm).FirstOrDefault();
            }
            catch { return null; }
        }
    }
}
