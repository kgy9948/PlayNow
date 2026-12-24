// 원격 플레이 감지 (Sunshine · Apollo(Artemis) · Parsec) · Sunshine 계열에 PlayNow 앱 등록
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using NowKit;

namespace PlayNow
{
    public static class Remote
    {
        public sealed class Info
        {
            public bool Active;
            public string Host = "";        // Sunshine · Apollo · Parsec
            public DateTime Since;
        }

        /// <summary>설치된 Sunshine 계열 호스트 (이름, 폴더)</summary>
        public static List<(string name, string dir)> SunshineHosts()
        {
            var list = new List<(string, string)>();
            var pn = HostSetup.Find(); if (pn.Length > 0) list.Add(("StreamOn", pn));
            foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) }.Where(x => x.Length > 0).Distinct())
                foreach (var name in new[] { "Sunshine", "Apollo", "Vibepollo", "Vibeshine" })
                {
                    var d = Path.Combine(root, name);
                    if (File.Exists(Path.Combine(d, "sunshine.exe")) || File.Exists(Path.Combine(d, "playnowhost.exe")) || Directory.Exists(Path.Combine(d, "config"))) list.Add((name, d));
                }
            return list;
        }

        static bool Running(params string[] names) => names.Any(n => { try { var p = Process.GetProcessesByName(n); bool r = p.Length > 0; foreach (var x in p) x.Dispose(); return r; } catch { return false; } });

        /// <summary>로그 끝부분 (큰 로그도 빠르게)</summary>
        static string Tail(string path, int bytes = 262144)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long start = Math.Max(0, fs.Length - bytes);
                    fs.Seek(start, SeekOrigin.Begin);
                    var buf = new byte[fs.Length - start];
                    int n = fs.Read(buf, 0, buf.Length);
                    return Encoding.UTF8.GetString(buf, 0, n);
                }
            }
            catch { return ""; }
        }

        /// <summary>로그에서 마지막 연결 · 끊김을 비교: 연결이 나중이면 지금 연결 중</summary>
        public static bool LastIsConnect(string log, string[] connect, string[] disconnect)
        {
            int c = connect.Select(x => log.LastIndexOf(x, StringComparison.OrdinalIgnoreCase)).DefaultIfEmpty(-1).Max();
            int d = disconnect.Select(x => log.LastIndexOf(x, StringComparison.OrdinalIgnoreCase)).DefaultIfEmpty(-1).Max();
            return c >= 0 && c > d;
        }

        static readonly Dictionary<string, (DateTime at, bool on)> _since = new Dictionary<string, (DateTime, bool)>();

        /// <summary>PlayNow Host: (설치 폴더 · 실행 중 · 상태). 설치 안 됐으면 폴더가 ""</summary>
        public static (string dir, bool running, string state) HostInfo()
        {
            var h = (name: "StreamOn", dir: HostSetup.Find());
            if (h.dir.Length == 0) return ("", false, "");
            bool run = Running("playnowhost"); string state = "";
            try
            {
                var st = Path.Combine(h.dir, "config", "playnow-status.json");
                if (run && File.Exists(st)) { var m = System.Text.RegularExpressions.Regex.Match(Tail(st, 8192), "\"state\"\\s*:\\s*\"(\\w+)\""); if (m.Success) state = m.Groups[1].Value; }
            }
            catch { }
            return (h.dir, run, state);
        }

        public static Info Detect()
        {
            var r = new Info();
            // PlayNow Host: config\playnow-status.json 의 state (connected · streaming)
            if (Running("playnowhost"))
                foreach (var h in new[] { (name: "StreamOn", dir: HostSetup.Find()) }.Where(x => x.dir.Length > 0))
                {
                    var st = Path.Combine(h.dir, "config", "playnow-status.json");
                    if (!File.Exists(st)) continue;
                    var m = System.Text.RegularExpressions.Regex.Match(Tail(st, 8192), "\"state\"\\s*:\\s*\"(\\w+)\"");
                    if (m.Success && (m.Groups[1].Value == "connected" || m.Groups[1].Value == "streaming")) { r.Active = true; r.Host = "StreamOn"; }
                }
            // Sunshine · Apollo: config\sunshine.log 의 "CLIENT CONNECTED" / "CLIENT DISCONNECTED"
            if (!r.Active && Running("sunshine", "apollo", "playnowhost"))
                foreach (var h in SunshineHosts())
                {
                    var log = Path.Combine(h.dir, "config", "sunshine.log");
                    if (!File.Exists(log)) continue;
                    if (LastIsConnect(Tail(log), new[] { "CLIENT CONNECTED" }, new[] { "CLIENT DISCONNECTED", "Sunshine is shutting down", "Process terminated" }))
                    { r.Active = true; r.Host = h.name == "Apollo" ? "Apollo · Artemis" : h.name; break; }
                }
            // Parsec: log.txt 의 "… connected." / "… disconnected."
            if (!r.Active && Running("parsecd"))
                foreach (var log in new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Parsec", "log.txt"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Parsec", "log.txt") })
                {
                    if (!File.Exists(log)) continue;
                    var t = Tail(log, 65536);
                    if (LastIsConnect(t, new[] { " connected." }, new[] { " disconnected." })) { r.Active = true; r.Host = "Parsec"; break; }
                }
            // 개발 · 시험용: 설정 remote.force = true
            if (!r.Active && Kit.GetBool("remote.force", false)) { r.Active = true; r.Host = I18n.T("시험 모드"); }
            if (r.Active)
            {
                if (!_since.TryGetValue(r.Host, out var s) || !s.on) _since[r.Host] = (DateTime.Now, true);
                r.Since = _since[r.Host].at;
            }
            else foreach (var k in _since.Keys.ToList()) _since[k] = (DateTime.MinValue, false);
            return r;
        }

        // ── Sunshine 계열에 'PlayNow' 앱 등록 ──
        //   연결하면: 기기 화면에 맞게 해상도 바꾸기 → PlayNow 홈.  끊으면: 해상도 원래대로
        public static string AppsJson(string dir) => Path.Combine(dir, "config", "apps.json");

        public static bool IsRegistered(string dir)
        {
            try { return File.Exists(AppsJson(dir)) && File.ReadAllText(AppsJson(dir)).Contains("\"PlayNow\""); } catch { return false; }
        }

        /// <summary>apps.json 에 넣기 (관리자 권한 필요: Program Files). 오류 문자열 또는 null</summary>
        public static string Register(string dir, bool restartService)
        {
            try
            {
                var path = AppsJson(dir);
                var root = File.Exists(path) ? MiniJson.Obj(MiniJson.Parse(File.ReadAllText(path))) : null;
                if (root == null) root = new Dictionary<string, object> { ["env"] = new Dictionary<string, object>(), ["apps"] = new List<object>() };
                var apps = MiniJson.Arr(root.TryGetValue("apps", out var a) ? a : null) ?? new List<object>();
                string uuid = apps.Select(x => MiniJson.Str(x, "name") == "PlayNow" ? MiniJson.Str(x, "uuid") : "").FirstOrDefault(u => !string.IsNullOrEmpty(u));
                apps.RemoveAll(x => MiniJson.Str(x, "name") == "PlayNow");
                string exe = "\"" + Kit.ExePath + "\"";
                var icon = Path.Combine(Kit.ExeDir, "playnow-cover.png");
                apps.Add(new Dictionary<string, object>
                {
                    ["name"] = "PlayNow" /* 옛 이름 그대로: 폰 앱이 이 이름의 앱을 골라 엶 */,
                    ["uuid"] = string.IsNullOrEmpty(uuid) ? Guid.NewGuid().ToString().ToUpperInvariant() : uuid,
                    ["output"] = "",
                    ["cmd"] = "",
                    ["detached"] = new List<object> { exe + " --home" },
                    ["prep-cmd"] = new List<object>
                    {
                        new Dictionary<string, object> { ["do"] = exe + " res auto", ["undo"] = exe + " res restore", ["elevated"] = "false" }
                    },
                    ["exclude-global-prep-cmd"] = "false",
                    ["elevated"] = "false",
                    ["auto-detach"] = "true",
                    ["wait-all"] = "true",
                    ["exit-timeout"] = "5",
                    ["image-path"] = File.Exists(icon) ? icon : "",
                });
                // Apollo / PlayNow Host refuse the whole list when an app has no uuid
                foreach (var o in apps)
                    if (o is Dictionary<string, object> d && string.IsNullOrEmpty(MiniJson.Str(d, "uuid"))) d["uuid"] = Guid.NewGuid().ToString().ToUpperInvariant();
                root["apps"] = apps;
                if (File.Exists(path)) File.Copy(path, path + ".playnow-backup", true);
                string text = MiniJson.Write(root);
                var check = MiniJson.Arr(MiniJson.Obj(MiniJson.Parse(text))?["apps"]);   // read it back before writing
                if (check == null || check.Any(x => string.IsNullOrEmpty(MiniJson.Str(x, "uuid")))) return "apps.json check failed";
                File.WriteAllText(path, text, new UTF8Encoding(false));
                if (restartService)
                    foreach (var svc in new[] { "SunshineService", "ApolloService" })
                        if (Kit.Run("sc.exe", "query " + svc, 10000) == 0) { Kit.Run("net.exe", "stop " + svc, 30000); Kit.Run("net.exe", "start " + svc, 30000); }
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
