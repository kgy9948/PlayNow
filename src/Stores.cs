using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    /// <summary>
    /// 게임 목록에 보일 스토어 (ESD). 스토어마다 켜기/끄기 (설정 "lib.src.&lt;id&gt;"), 기본은 Steam 만 켜짐.
    /// 설치된 게임은 각 런처가 남기는 레지스트리 · 파일에서 읽고, 실행은 런처의 주소 (없으면 exe) 로.
    /// </summary>
    public static class Stores
    {
        public static readonly (string id, string name)[] All =
        {
            ("steam", "Steam"), ("epic", "Epic Games"), ("gog", "GOG GALAXY"), ("ubisoft", "Ubisoft Connect"),
            ("ea", "EA app"), ("battlenet", "Battle.net"), ("xbox", "Xbox (PC)"),
        };
        public static bool On(string id) => Kit.GetBool("lib.src." + id, id == "steam");
        public static void Set(string id, bool on) => Kit.Set("lib.src." + id, on);
        public static string Name(string source) => All.FirstOrDefault(x => x.id == source).name ?? (source == "manual" ? I18n.T("직접 추가") : source);

        public static IEnumerable<Game> Read(string id)
        {
            switch (id)
            {
                case "steam": return Library.Steam();
                case "epic": return Library.Epic();
                case "gog": return Gog();
                case "ubisoft": return Ubisoft();
                case "ea": return Uninstalls("ea", k => Has(k, "UninstallString", "EA Desktop", "EAInstaller", "Origin") || Has(k, "Publisher", "Electronic Arts"));
                case "battlenet": return Uninstalls("battlenet", k => Has(k, "UninstallString", "Battle.net") && !Has(k, "DisplayName", "Battle.net"));
                case "xbox": return Xbox();
            }
            return Enumerable.Empty<Game>();
        }

        static bool Has(RegistryKey k, string v, params string[] what)
        {
            var s = k.GetValue(v) as string ?? "";
            return what.Any(w => s.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        static IEnumerable<RegistryKey> Keys(RegistryHive hive, string path)
        {
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                RegistryKey root = null, k = null;
                try { root = RegistryKey.OpenBaseKey(hive, view); k = root.OpenSubKey(path); } catch { }
                if (k == null) { root?.Dispose(); continue; }
                foreach (var n in k.GetSubKeyNames())
                {
                    RegistryKey s = null;
                    try { s = k.OpenSubKey(n); } catch { }
                    if (s != null) yield return s;
                }
                k.Dispose(); root.Dispose();
            }
        }

        // ── GOG GALAXY: HKLM\SOFTWARE\GOG.com\Games\<id> ──
        static IEnumerable<Game> Gog()
        {
            var seen = new HashSet<string>();
            foreach (var k in Keys(RegistryHive.LocalMachine, @"SOFTWARE\GOG.com\Games"))
                using (k)
                {
                    var id = k.GetValue("gameID") as string ?? Path.GetFileName(k.Name);
                    var name = k.GetValue("gameName") as string; var dir = k.GetValue("path") as string; var exe = k.GetValue("exe") as string;
                    if (string.IsNullOrEmpty(name) || !seen.Add(id) || k.GetValue("dependsOn") is string dep && dep.Length > 0) continue;
                    string galaxy = GalaxyExe();
                    yield return new Game
                    {
                        Id = "gog:" + id, Name = name, Source = "gog", Folder = dir,
                        Launch = galaxy != null ? "\"" + galaxy + "\" /command=runGame /gameId=" + id + (dir != null ? " /path=\"" + dir + "\"" : "") : exe,
                        Exe = exe,
                    };
                }
        }
        static string GalaxyExe()
        {
            foreach (var k in Keys(RegistryHive.LocalMachine, @"SOFTWARE\GOG.com"))
                using (k) { var c = k.GetValue("client") as string; var p = k.GetValue("clientExecutable") as string; if (c != null && p != null && File.Exists(Path.Combine(c, p))) return Path.Combine(c, p); }
            var def = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "GOG Galaxy", "GalaxyClient.exe");
            return File.Exists(def) ? def : null;
        }

        // ── Ubisoft Connect: HKLM\SOFTWARE\Ubisoft\Launcher\Installs\<id>\InstallDir ──
        static IEnumerable<Game> Ubisoft()
        {
            var seen = new HashSet<string>();
            foreach (var k in Keys(RegistryHive.LocalMachine, @"SOFTWARE\Ubisoft\Launcher\Installs"))
                using (k)
                {
                    var id = Path.GetFileName(k.Name); var dir = (k.GetValue("InstallDir") as string ?? "").Replace('/', '\\').TrimEnd('\\');
                    if (dir.Length == 0 || !Directory.Exists(dir) || !seen.Add(id)) continue;
                    var name = UninstallName("Uplay Install " + id) ?? Path.GetFileName(dir);
                    yield return new Game { Id = "ubisoft:" + id, Name = name, Source = "ubisoft", Folder = dir, Launch = "uplay://launch/" + id + "/0" };
                }
        }
        static string UninstallName(string key)
        {
            foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
                foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                    try { using (var r = RegistryKey.OpenBaseKey(hive, view)) using (var k = r.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + key)) { var n = k?.GetValue("DisplayName") as string; if (!string.IsNullOrEmpty(n)) return n; } } catch { }
            return null;
        }

        // ── EA app · Battle.net: 제거 목록 (Uninstall) 의 게임 → 게임 exe 로 실행 (런처가 알아서 이어받음) ──
        static IEnumerable<Game> Uninstalls(string src, Func<RegistryKey, bool> match)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
                foreach (var k in Keys(hive, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                    using (k)
                    {
                        var name = k.GetValue("DisplayName") as string;
                        if (string.IsNullOrEmpty(name) || !match(k) || Has(k, "DisplayName", "EA app", "Origin", "Battle.net", "Redistributable", "Runtime", "DirectX")) continue;
                        var dir = (k.GetValue("InstallLocation") as string ?? "").Trim('"').TrimEnd('\\');
                        var exe = GameExe(k.GetValue("DisplayIcon") as string, dir);
                        if (exe == null || !seen.Add(name)) continue;
                        var launch = exe;
                        if (src == "battlenet" && Bnet() is string bn && BnetCode(k.GetValue("UninstallString") as string) is string code) launch = "\"" + bn + "\" --exec=\"launch " + code + "\"";
                        yield return new Game { Id = src + ":" + Path.GetFileName(k.Name), Name = name, Source = src, Folder = dir.Length > 0 ? dir : Path.GetDirectoryName(exe), Launch = launch, Exe = exe };
                    }
        }
        // Battle.net: 제거 명령의 --uid=… → 실행 코드 (Battle.net.exe --exec="launch Pro")
        static readonly Dictionary<string, string> BnetCodes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "prometheus", "Pro" }, { "s1", "S1" }, { "s2", "S2" }, { "wow", "WoW" }, { "wow_classic", "WoWC" }, { "hs_beta", "WTCG" }, { "d3", "D3" },
            { "fenris", "Fen" }, { "hero", "Hero" }, { "w3", "W3" }, { "odin", "ODIN" }, { "viper", "VIPR" }, { "lazarus", "LAZR" }, { "zeus", "ZEUS" },
            { "rtro", "RTRO" }, { "wlby", "WLBY" }, { "anbs", "ANBS" }, { "osi", "OSI" }, { "aqua", "AQUA" }, { "auks", "AUKS" }, { "spot", "SPOT" },
        };
        static string BnetCode(string uninst)
        {
            var m = System.Text.RegularExpressions.Regex.Match(uninst ?? "", "--uid=([A-Za-z0-9_]+)");
            return m.Success && BnetCodes.TryGetValue(m.Groups[1].Value, out var c) ? c : null;
        }
        static string Bnet()
        {
            foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) })
            { var p = Path.Combine(root, "Battle.net", "Battle.net.exe"); if (File.Exists(p)) return p; }
            foreach (var k in Keys(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                using (k) if (Has(k, "DisplayName", "Battle.net") && k.GetValue("InstallLocation") is string d && File.Exists(Path.Combine(d, "Battle.net.exe"))) return Path.Combine(d, "Battle.net.exe");
            return null;
        }

        static string GameExe(string icon, string dir)
        {
            var p = (icon ?? "").Split(',')[0].Trim('"');
            if (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(p) && Path.GetFileName(p).IndexOf("unins", StringComparison.OrdinalIgnoreCase) < 0 && Path.GetFileName(p).IndexOf("cleanup", StringComparison.OrdinalIgnoreCase) < 0) return p;
            if (dir.Length > 0 && Directory.Exists(dir))
                try { return Directory.GetFiles(dir, "*.exe").Where(f => !Regex(f)).OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault(); } catch { }
            return null;
        }
        static bool Regex(string f) { var n = Path.GetFileName(f).ToLowerInvariant(); return n.Contains("unins") || n.Contains("crash") || n.Contains("setup") || n.Contains("cleanup") || n.Contains("redist") || n.Contains("touchup"); }

        // ── Xbox (PC) · Microsoft Store 게임: <드라이브>\XboxGames\*\Content\MicrosoftGame.config → shell:AppsFolder\<AUMID> ──
        static List<Game> _xbox; static DateTime _xboxAt;
        static IEnumerable<Game> Xbox()
        {
            if (_xbox != null && (DateTime.Now - _xboxAt).TotalMinutes < 10) return _xbox;
            var list = new List<Game>();
            var ps = @"$ErrorActionPreference='SilentlyContinue'
$o=@()
foreach($d in [IO.DriveInfo]::GetDrives()){ if($d.DriveType -ne 'Fixed'){continue}
  $root=Join-Path $d.RootDirectory.FullName 'XboxGames'; if(-not (Test-Path $root)){continue}
  foreach($c in Get-ChildItem $root -Directory){ $cfg=Join-Path $c.FullName 'Content\MicrosoftGame.config'; if(-not (Test-Path $cfg)){continue}
    [xml]$x=Get-Content $cfg -Raw; $id=$x.Game.Identity.Name; $exe=@($x.Game.ExecutableList.Executable)[0].Id
    $name=$x.Game.ShellVisuals.DefaultDisplayName; if(-not $name){$name=$c.Name}
    $p=Get-AppxPackage -Name $id | Select-Object -First 1; if(-not $p){continue}
    $o+= ($name + [char]9 + $p.PackageFamilyName + '!' + $exe + [char]9 + $c.FullName) } }
$o -join [char]10";
            try
            {
                var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command -") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
                using (var p = Process.Start(psi))
                {
                    p.StandardInput.WriteLine("[Console]::OutputEncoding=[Text.Encoding]::UTF8"); p.StandardInput.WriteLine(ps); p.StandardInput.Close();
                    var outp = p.StandardOutput.ReadToEnd(); p.WaitForExit(20000);
                    foreach (var line in outp.Split('\n'))
                    {
                        var f = line.Trim('\r').Split('\t');
                        if (f.Length < 3 || f[1].IndexOf('!') < 0) continue;
                        list.Add(new Game { Id = "xbox:" + f[1], Name = f[0], Source = "xbox", Folder = f[2], Launch = "shell:AppsFolder\\" + f[1] });
                    }
                }
            }
            catch (Exception ex) { Kit.Log("Xbox 목록 오류: " + ex.Message); }
            _xboxAt = DateTime.Now;
            return _xbox = list;
        }
    }
}
