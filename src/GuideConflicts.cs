using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    /// <summary>
    /// 가이드(Xbox / PS / 홈) 버튼이나 패드 단축키를 가로채는 프로그램 찾기.
    /// 끌 수 있으면 확인 후 끄고 (Steam · Xbox Game Bar), 못 끄면 직접 끄는 방법을 안내.
    /// </summary>
    public static class GuideConflicts
    {
        public class Conflict
        {
            public string Name, What, How;          // 이름 · 무엇이 겹치는지 · 직접 끄는 방법
            public Func<string> Fix;                // null = 직접 꺼야 함. 실행 결과: null 성공, 아니면 이유
            public string FixNote;                  // 끄기 전에 알릴 것 (예: Steam 이 잠깐 꺼짐)
        }

        static string T(string s) => I18n.T(s);

        public static List<Conflict> Detect()
        {
            var list = new List<Conflict>();
            try { Steam(list); } catch { }
            try { GameBar(list); } catch { }
            try { Others(list); } catch { }
            return list;
        }

        // ── Steam: 설정 › 컨트롤러 › "가이드 버튼으로 Steam 선택" (Controller_CheckGuideButton) · "컨트롤러 가이드 버튼 단축키" (SteamController_Enable_Chord) ──
        static readonly string[] SteamKeys = { "Controller_CheckGuideButton", "SteamController_Enable_Chord" };

        static string SteamDir()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                return (k?.GetValue("SteamPath") as string)?.Replace('/', '\\');
        }

        static IEnumerable<string> SteamConfigs(string dir)
        {
            var ud = Path.Combine(dir, "userdata");
            if (!Directory.Exists(ud)) yield break;
            foreach (var u in Directory.GetDirectories(ud))
            {
                var f = Path.Combine(u, "config", "localconfig.vdf");
                if (File.Exists(f)) yield return f;
            }
        }

        /// <summary>값이 없으면 Steam 기본값 = 켬</summary>
        static bool SteamOn(string text, string key)
        {
            var m = Regex.Match(text, "\"" + key + "\"\\s+\"(\\d+)\"");
            return !m.Success || m.Groups[1].Value != "0";
        }

        static void Steam(List<Conflict> list)
        {
            var dir = SteamDir();
            if (string.IsNullOrEmpty(dir) || !File.Exists(Path.Combine(dir, "steam.exe"))) return;
            var cfgs = SteamConfigs(dir).ToList();
            if (cfgs.Count == 0) return;
            bool guide = false, chord = false;
            // 지금 쓰는 계정 (가장 최근에 바뀐 설정 파일) 기준: 안 쓰는 옛 계정의 빈 설정은 무시
            foreach (var f in cfgs.OrderByDescending(File.GetLastWriteTimeUtc).Take(1))
            {
                var t = File.ReadAllText(f, Encoding.UTF8);
                guide |= SteamOn(t, SteamKeys[0]);
                chord |= SteamOn(t, SteamKeys[1]);
            }
            if (!guide && !chord) return;
            var what = new List<string>();
            if (guide) what.Add(T("가이드 버튼으로 Steam 선택"));
            if (chord) what.Add(T("컨트롤러 가이드 버튼 단축키"));
            list.Add(new Conflict
            {
                Name = "Steam",
                What = string.Join(" · ", what),
                How = T("Steam › 설정 › 컨트롤러 › 외부 게임패드 설정에서 '가이드 버튼으로 Steam 선택'과 '컨트롤러 가이드 버튼 단축키 활성화'를 끄세요."),
                FixNote = T("Steam 이 켜져 있으면 잠깐 끈 뒤 바꾸고 다시 켭니다 (실행 중인 Steam 게임도 함께 꺼질 수 있습니다)."),
                Fix = () => FixSteam(dir, cfgs),
            });
        }

        static string FixSteam(string dir, List<string> cfgs)
        {
            bool wasRunning = Process.GetProcessesByName("steam").Length > 0;
            if (wasRunning)
            {
                try { Process.Start(new ProcessStartInfo(Path.Combine(dir, "steam.exe"), "-shutdown") { UseShellExecute = false }); } catch { }
                var until = DateTime.Now.AddSeconds(30);
                while (Process.GetProcessesByName("steam").Length > 0 && DateTime.Now < until) System.Threading.Thread.Sleep(300);
                if (Process.GetProcessesByName("steam").Length > 0) return T("Steam 이 꺼지지 않았습니다. Steam 을 끈 뒤 다시 해 보세요.");
                System.Threading.Thread.Sleep(800);
            }
            try
            {
                foreach (var f in cfgs)
                {
                    var t = File.ReadAllText(f, Encoding.UTF8);
                    var o = t;
                    foreach (var key in SteamKeys)
                    {
                        var rx = new Regex("(\"" + key + "\"\\s+\")(\\d+)(\")");
                        if (rx.IsMatch(t)) t = rx.Replace(t, "${1}0${3}");
                        else
                        {
                            int i = t.IndexOf('{');   // UserLocalConfigStore 바로 아래
                            if (i >= 0) t = t.Insert(i + 1, "\n\t\"" + key + "\"\t\t\"0\"");
                        }
                    }
                    if (t != o)
                    {
                        File.Copy(f, f + ".playnow-backup", true);
                        File.WriteAllText(f, t, new UTF8Encoding(false));
                    }
                }
            }
            catch (Exception e) { return e.Message; }
            finally
            {
                if (wasRunning) try { Process.Start(new ProcessStartInfo(Path.Combine(dir, "steam.exe"), "-silent") { UseShellExecute = true }); } catch { }
            }
            return null;
        }

        // ── Xbox Game Bar: "컨트롤러의 Xbox 버튼으로 Game Bar 열기" ──
        static void GameBar(List<Conflict> list)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\GameBar"))
            {
                var v = k?.GetValue("UseNexusForGameBarEnabled");
                bool on = v == null ? GameBarInstalled() : Convert.ToInt32(v) != 0;
                if (!on) return;
            }
            list.Add(new Conflict
            {
                Name = "Xbox Game Bar",
                What = T("Xbox 버튼으로 Game Bar 열기"),
                How = T("Windows 설정 › 게임 › Game Bar 에서 '컨트롤러의 이 단추로 Xbox Game Bar 열기'를 끄세요."),
                Fix = () =>
                {
                    try
                    {
                        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"))
                            k.SetValue("UseNexusForGameBarEnabled", 0, RegistryValueKind.DWord);
                        return null;
                    }
                    catch (Exception e) { return e.Message; }
                },
            });
        }
        static bool GameBarInstalled() =>
            Directory.Exists(Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Packages\Microsoft.XboxGamingOverlay_8wekyb3d8bbwe"));

        // ── 그 밖에 (끄는 설정이 파일 · 레지스트리에 없어 직접 꺼야 함): 실행 중인 것만 ──
        static void Others(List<Conflict> list)
        {
            var running = new HashSet<string>(Process.GetProcesses().Select(p => { try { return p.ProcessName.ToLowerInvariant(); } catch { return ""; } }));
            void Add(string proc, string name, string what, string how) { if (running.Contains(proc)) list.Add(new Conflict { Name = name, What = T(what), How = T(how) }); }
            Add("ds4windows", "DS4Windows", "PS 버튼 · 터치패드 단축키", "DS4Windows › Settings 에서 'Use Xinput Ports' 와 PS 버튼 단축키(특수 동작)를 끄거나, PlayNow 를 쓸 때 DS4Windows 를 끄세요.");
            Add("playnite.fullscreenapp", "Playnite", "가이드 버튼으로 Playnite 전체 화면 열기", "Playnite › 설정 › 입력에서 '가이드 버튼으로 Playnite 열기'를 끄세요.");
            Add("playnite.desktopapp", "Playnite", "가이드 버튼으로 Playnite 전체 화면 열기", "Playnite › 설정 › 입력에서 '가이드 버튼으로 Playnite 열기'를 끄세요.");
            Add("armourycrate", "Armoury Crate", "컨트롤러 단축키 · 가이드 버튼", "Armoury Crate › 설정에서 컨트롤러 단축키(가이드 버튼 동작)를 끄세요.");
            var seen = new HashSet<string>();
            list.RemoveAll(c => !seen.Add(c.Name));
        }
    }
}
