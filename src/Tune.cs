// 원격 플레이 · 성능 최적화: Windows 설정을 바꾸고, 바꾸기 전 값을 저장해 두었다가 그대로 되돌린다
//  관리자 권한이 필요한 항목은 'PlayNow.exe --tune <id> on|off' 를 관리자로 실행해 처리
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    public static class Tune
    {
        public sealed class Item
        {
            public string Id, Name, Desc;
            public bool Admin, Reboot;
            public Func<bool> IsOn;
            public Action On, Off;
        }

        static string T(string s) => I18n.T(s);

        // 레지스트리 값 한 개 바꾸기 · 되돌리기 (전 값은 설정 tune.backup.<id>.<n> 에)
        static object Read(RegistryKey root, string path, string name) { try { using (var k = root.OpenSubKey(path)) return k?.GetValue(name); } catch { return null; } }
        static void Write(RegistryKey root, string path, string name, object v)
        {
            using (var k = root.CreateSubKey(path))
            {
                if (v == null) k.DeleteValue(name, false);
                else k.SetValue(name, v, v is int ? RegistryValueKind.DWord : RegistryValueKind.String);
            }
        }
        static void Backup(string id, int n, RegistryKey root, string path, string name)
        {
            string key = "tune.backup." + id + "." + n;
            if (Kit.GetRaw(key) != null) return;   // 처음 바꿀 때의 값만
            var v = Read(root, path, name);
            Kit.Set(key, v == null ? "<none>" : v is int i ? "dword:" + i : "str:" + v);
        }
        static void Restore(string id, int n, RegistryKey root, string path, string name)
        {
            string key = "tune.backup." + id + "." + n, b = Kit.Get(key, null);
            if (b == null) return;
            object v = b == "<none>" ? null : b.StartsWith("dword:") ? (object)int.Parse(b.Substring(6)) : b.Substring(4);
            Write(root, path, name, v); Kit.Set(key, null);
        }
        static Item Reg(string id, string name, string desc, bool admin, bool reboot, params (RegistryKey root, string path, string value, int on)[] vals) => new Item
        {
            Id = id, Name = name, Desc = desc, Admin = admin, Reboot = reboot,
            IsOn = () => vals.All(v => Read(v.root, v.path, v.value) is int i && i == v.on),
            On = () => { for (int n = 0; n < vals.Length; n++) { Backup(id, n, vals[n].root, vals[n].path, vals[n].value); Write(vals[n].root, vals[n].path, vals[n].value, vals[n].on); } },
            Off = () => { for (int n = 0; n < vals.Length; n++) Restore(id, n, vals[n].root, vals[n].path, vals[n].value); },
        };

        const string Ultimate = "e9a42b02-d5df-448d-aa00-03f14749eb61", High = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        static string ActivePlan() { Kit.Run("powercfg.exe", "/getactivescheme", out var o, 10000); var m = Regex.Match(o ?? "", "[0-9a-fA-F-]{36}"); return m.Success ? m.Value.ToLowerInvariant() : ""; }

        public static List<Item> All() => new List<Item>
        {
            new Item
            {
                Id = "power", Name = T("최고 성능 전원 관리"), Desc = T("CPU 가 늘 빠르게 (얼티밋 성능 → 없으면 고성능). 끄면 원래 전원 관리 옵션으로"),
                IsOn = () => { var a = ActivePlan(); return a.Length > 0 && Kit.Get("tune.power.prev", "").Length > 0 && a != Kit.Get("tune.power.prev", ""); },
                On = () =>
                {
                    var prev = ActivePlan(); if (Kit.Get("tune.power.prev", "").Length == 0) Kit.Set("tune.power.prev", prev);
                    Kit.Run("powercfg.exe", "/duplicatescheme " + Ultimate + " " + Ultimate, 10000);
                    if (Kit.Run("powercfg.exe", "/setactive " + Ultimate, 10000) != 0) Kit.Run("powercfg.exe", "/setactive " + High, 10000);
                },
                Off = () => { var p = Kit.Get("tune.power.prev", ""); if (p.Length > 0) Kit.Run("powercfg.exe", "/setactive " + p, 10000); Kit.Set("tune.power.prev", null); },
            },
            Reg("gamedvr", T("백그라운드 게임 녹화 끄기"), T("Xbox Game Bar 의 녹화가 스트리밍 인코더와 GPU 를 나눠 쓰지 않게"), false, false,
                (Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0),
                (Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0)),
            Reg("gamemode", T("Windows 게임 모드 켜기"), T("게임 중 백그라운드 작업 · 업데이트를 줄임"), false, false,
                (Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1)),
            Reg("transparency", T("창 투명 효과 끄기"), T("화면 합성 부담을 줄여 프레임이 고르게"), false, false,
                (Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0)),
            Reg("network", T("네트워크 · 멀티미디어 우선"), T("멀티미디어 재생 중 네트워크를 조절하지 않고, 게임 · 스트리밍에 CPU 를 먼저 (NetworkThrottlingIndex · SystemResponsiveness)"), true, true,
                (Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF)),
                (Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 0)),
            Reg("gamesched", T("게임 작업 우선순위 높이기"), T("Multimedia Class Scheduler 의 Games 작업을 GPU · CPU 높은 우선순위로"), true, false,
                (Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "GPU Priority", 8),
                (Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", "Priority", 6)),
            Reg("hags", T("하드웨어 가속 GPU 예약"), T("GPU 가 스스로 메모리 · 작업을 예약 (지연 감소). 다시 시작해야 적용 · 일부 오래된 GPU 는 지원 안 함"), true, true,
                (Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2)),
        };

        /// <summary>원격 플레이에 권하는 묶음</summary>
        public static readonly string[] Recommended = { "power", "gamedvr", "gamemode", "network", "gamesched" };

        public static Item Get(string id) => All().FirstOrDefault(i => i.Id == id);

        /// <summary>켜기 · 끄기. 관리자 항목은 UAC 로 다시 실행. 오류 문자열 또는 null</summary>
        public static string Set(string id, bool on)
        {
            var it = Get(id); if (it == null) return "unknown: " + id;
            try
            {
                if (it.Admin && !Kit.IsAdmin)
                    return Kit.RelaunchElevated("--tune " + id + " " + (on ? "on" : "off"), true) ? null : T("관리자 권한을 허용해야 바꿀 수 있습니다");
                if (on) it.On(); else it.Off();
                Kit.Log("최적화 " + id + " → " + (on ? "켬" : "끔"));
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        /// <summary>관리자로 실행된 --tune 처리 (같은 사용자 설정 폴더를 씀)</summary>
        public static int Elevated(string id, string onoff)
        {
            var it = Get(id); if (it == null) return 2;
            try { if (onoff == "on") it.On(); else it.Off(); return 0; } catch (Exception ex) { Kit.Log("최적화 실패 " + id + ": " + ex.Message); return 1; }
        }
    }

    /// <summary>
    /// 게임 호환 모드: 일부 게임은 원격 플레이 환경(해상도 바뀜 · 알림 · 겹친 창)에서 오작동한다.
    /// 켜면 PlayNow 가 화면에 끼어드는 것을 줄인다: 게임 중 알림 · 진동 끄기, 연결할 때 해상도 바꾸지 않기, 원격 감지로 홈 자동 열기 끄기.
    /// 안티치트 · 게임 서버를 속이거나 숨기는 기능은 넣지 않음 (계정 제재 위험 · 이용 약관 위반).
    /// </summary>
    public static class Compat
    {
        public static bool On { get => Kit.GetBool("compat", false); set => Kit.Set("compat", value); }
        /// <summary>전체 화면 게임 중이면 알림을 띄우지 않음</summary>
        public static bool Quiet => On && Mapper.Foreground().Fullscreen;
    }

    /// <summary>
    /// 극한 성능 프리셋: 지연 · 응답 · 화면 전환을 최우선 — 시스템 최적화 전부 · 최고 주사율 · PlayNow 화면 프레임 최대
    /// · PlayNow Host 인코더 초저지연 (AMD · NVIDIA · Intel) · 오류 정정 줄임. 바꾸기 전 값을 저장해 두고 되돌림.
    /// </summary>
    public static class Extreme
    {
        static string T(string s) => I18n.T(s);
        public static bool On => Kit.GetBool("extreme.on", false);

        public static string Warning => string.Concat(new[]
        {
            "화면 · 입력 지연을 줄이려고 PC 의 성능 관련 설정을 모두 최대로 바꿉니다.\n\n",
            "• 전원: 얼티밋 성능 (CPU 가 늘 최고 속도 → 전기 · 발열 · 소음 증가, 노트북 배터리 빨리 닳음)\n",
            "• 화면: 지금 해상도의 최고 주사율, PlayNow 화면 프레임 최대\n",
            "• Windows: 게임 녹화 끔, 게임 모드, 투명 효과 끔, 네트워크 · 멀티미디어 우선, 게임 작업 우선순위, 하드웨어 가속 GPU 예약 (다시 시작 후 적용)\n",
            "• PlayNow Host: 인코더를 초저지연 · 속도 우선으로 (화질이 조금 떨어질 수 있음), 오류 정정을 줄여 대역폭 절약 (Wi-Fi 가 불안정하면 깨짐 · 끊김이 늘 수 있음), Host 다시 시작 (스트리밍 중이면 끊김)\n\n",
            "관리자 확인 창이 한 번 뜹니다. '극한 성능 되돌리기' 로 바꾸기 전으로 돌아갑니다.",
        }.Select(T));

        static readonly (string k, string v)[] HostTune =
        {
            ("amd_usage", "ultralowlatency"), ("amd_quality", "speed"), ("amd_rc", "cbr"), ("amd_preanalysis", "disabled"), ("amd_vbaq", "disabled"), ("amd_enforce_hrd", "disabled"),
            ("nvenc_preset", "1"), ("nvenc_twopass", "disabled"), ("nvenc_spatial_aq", "disabled"),
            ("qsv_preset", "veryfast"),
            ("fec_percentage", "10"),
        };
        static readonly string[] AdminItems = { "network", "gamesched", "hags" };
        static readonly string[] UserItems = { "power", "gamedvr", "gamemode", "transparency" };

        /// <summary>켜기 (UI 스레드 밖에서 불러도 됨). 오류 문자열 또는 null</summary>
        public static string Apply()
        {
            var errs = new List<string>();
            if (!On)
            {
                Kit.Set("extreme.prev.fps", Pacer.Cap); Kit.Set("extreme.prev.reduce", Pacer.Reduce);
                Kit.Set("extreme.prev.items", string.Join(",", Tune.All().Where(i => { try { return i.IsOn(); } catch { return false; } }).Select(i => i.Id)));
                Kit.Set("extreme.prev.hz", Display.Current.Hz);
                try   // Host 의 지금 값 (되돌리기용)
                {
                    var j = HostLink.ApiCall("/api/playnow/clients", null);
                    Kit.Set("extreme.prev.host", string.Join("\n", HostTune.Select(t => t.k + "=" + Regex.Match(j, "\"" + t.k + "\"\\s*:\\s*\"([^\"]*)\"").Groups[1].Value)));
                }
                catch { }
            }
            Pacer.Cap = 0; Pacer.Reduce = false;
            foreach (var id in UserItems) { var e = Tune.Set(id, true); if (e != null) errs.Add(e); }
            try
            {
                var rs = Display.Rates(); var c = Display.Current;
                if (rs.Count > 0 && rs.Max() > c.Hz) { var e = Display.Set(new Display.Mode { W = c.W, H = c.H, Hz = rs.Max() }); if (e != null) errs.Add(e); }
            }
            catch { }
            try { HostLink.ApiCall("/api/playnow/clients", "{\"tune\":{" + string.Join(",", HostTune.Select(t => "\"" + t.k + "\":\"" + t.v + "\"")) + "}}"); }
            catch (Exception ex) { errs.Add("PlayNow Host: " + ex.Message); }
            // 관리자 항목 + Host 다시 시작: 확인 창 한 번
            if (!Kit.RelaunchElevated("--tune-extreme on", true)) errs.Add(T("관리자 권한을 허용하지 않아 일부 (네트워크 · 우선순위 · GPU 예약 · Host 다시 시작) 는 바뀌지 않았습니다"));
            Kit.Set("extreme.on", true);
            Kit.Log("극한 성능 켬" + (errs.Count > 0 ? " (" + string.Join(" / ", errs) + ")" : ""));
            return errs.Count > 0 ? errs[0] : null;
        }

        /// <summary>바꾸기 전으로</summary>
        public static string Undo()
        {
            if (!On) return null;
            var errs = new List<string>();
            Pacer.Cap = (int)Kit.GetNum("extreme.prev.fps", 0); Pacer.Reduce = Kit.GetBool("extreme.prev.reduce", false);
            var had = new HashSet<string>(Kit.Get("extreme.prev.items", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            foreach (var id in UserItems) if (!had.Contains(id)) { var e = Tune.Set(id, false); if (e != null) errs.Add(e); }
            try
            {
                int hz = (int)Kit.GetNum("extreme.prev.hz", 0); var c = Display.Current;
                if (hz > 0 && hz != c.Hz) Display.Set(new Display.Mode { W = c.W, H = c.H, Hz = hz });
            }
            catch { }
            try
            {
                var prev = Kit.Get("extreme.prev.host", "").Split('\n').Select(l => l.Split(new[] { '=' }, 2)).Where(a => a.Length == 2).ToList();
                if (prev.Count > 0) HostLink.ApiCall("/api/playnow/clients", "{\"tune\":{" + string.Join(",", prev.Select(a => "\"" + a[0] + "\":\"" + a[1].Replace("\"", "") + "\"")) + "}}");
            }
            catch (Exception ex) { errs.Add("PlayNow Host: " + ex.Message); }
            if (!Kit.RelaunchElevated("--tune-extreme off", true)) errs.Add(T("관리자 권한을 허용하지 않아 일부는 되돌리지 못했습니다"));
            Kit.Set("extreme.on", false);
            Kit.Log("극한 성능 되돌림");
            return errs.Count > 0 ? errs[0] : null;
        }

        /// <summary>관리자로: 관리자 항목 켜기 · 끄기 + Host 다시 시작</summary>
        public static int Elevated(bool on)
        {
            var had = new HashSet<string>(Kit.Get("extreme.prev.items", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            foreach (var id in AdminItems)
            {
                if (!on && had.Contains(id)) continue;   // 원래 켜져 있던 것은 그대로
                var it = Tune.Get(id); if (it == null) continue;
                try { if (on) it.On(); else it.Off(); } catch { }
            }
            try
            {
                Kit.Run("sc.exe", "stop " + HostSetup.Service, 15000);
                System.Threading.Thread.Sleep(2000);
                Kit.Run("sc.exe", "start " + HostSetup.Service, 15000);
            }
            catch { }
            return 0;
        }
    }
}
