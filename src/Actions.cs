// 버튼에 걸 수 있는 동작: "종류:값" 문자열로 저장 (예: mouse:left, key:ctrl+c, macro:복사 붙여넣기, play:keyboard) — ControlNow 에서 가져와 PlayNow 용으로 줄임
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NowKit;

namespace PlayNow
{
    public static class Actions
    {
        /// <summary>(종류, 화면 이름, 값 설명 · 고를 값). 값 목록이 있으면 콤보로</summary>
        public static readonly (string type, string label, string hint, string[] values)[] Types =
        {
            ("none", "없음", "", null),
            ("mouse", "마우스 버튼", "", new[] { "left", "right", "middle", "back", "forward" }),
            ("key", "키 · 단축키", "예: enter · ctrl+c · alt+tab · win+d · f5 (꾹 누르면 반복)", null),
            ("text", "글자 입력", "누를 때 입력할 글자", null),
            ("macro", "매크로", "매크로 이름", null),
            ("media", "미디어 · 볼륨", "", new[] { "playpause", "next", "prev", "volup", "voldown", "mute" }),
            ("bright", "화면 밝기", "", new[] { "up", "down" }),
            ("system", "Windows", "", new[] { "osk", "taskview", "desktop", "alttab", "lock", "monoff", "explorer", "settings", "screenshot" }),
            ("app", "프로그램 실행", "실행할 파일 · 주소", null),
            ("play", "PlayNow", "", new[] { "guide", "home", "keyboard", "mapping" }),
        };

        public static string ValueLabel(string type, string v)
        {
            switch (type + ":" + v)
            {
                case "mouse:left": return I18n.T("왼쪽 클릭"); case "mouse:right": return I18n.T("오른쪽 클릭"); case "mouse:middle": return I18n.T("가운데 클릭");
                case "mouse:back": return I18n.T("뒤로 (마우스 4)"); case "mouse:forward": return I18n.T("앞으로 (마우스 5)");
                case "media:playpause": return I18n.T("재생 · 일시정지"); case "media:next": return I18n.T("다음 곡"); case "media:prev": return I18n.T("이전 곡");
                case "media:volup": return I18n.T("볼륨 올리기"); case "media:voldown": return I18n.T("볼륨 내리기"); case "media:mute": return I18n.T("음소거");
                case "bright:up": return I18n.T("밝게"); case "bright:down": return I18n.T("어둡게");
                case "system:osk": return I18n.T("화상 키보드"); case "system:taskview": return I18n.T("작업 보기 (Win+Tab)"); case "system:desktop": return I18n.T("바탕 화면 (Win+D)");
                case "system:alttab": return I18n.T("창 전환 (Alt+Tab)"); case "system:lock": return I18n.T("PC 잠금"); case "system:monoff": return I18n.T("모니터 끄기");
                case "system:explorer": return I18n.T("파일 탐색기"); case "system:settings": return I18n.T("Windows 설정"); case "system:screenshot": return I18n.T("화면 캡처 (Win+Shift+S)");
                case "play:guide": return I18n.T("가이드 열기"); case "play:home": return I18n.T("홈 열기"); case "play:keyboard": return I18n.T("화상 키보드");
                case "play:mapping": return I18n.T("키 맵핑 켜기 · 끄기");
            }
            return v;
        }

        public static string Describe(string action)
        {
            Split(action, out var t, out var v);
            var ty = Types.FirstOrDefault(x => x.type == t);
            if (ty.type == null || t == "none") return I18n.T("없음");
            return I18n.T(ty.label) + (v.Length > 0 ? " · " + ValueLabel(t, v) : "");
        }

        public static void Split(string action, out string type, out string value)
        {
            action = action ?? "";
            int i = action.IndexOf(':');
            type = i < 0 ? action : action.Substring(0, i);
            value = i < 0 ? "" : action.Substring(i + 1);
            if (type.Length == 0) type = "none";
        }

        /// <summary>누를 때 · 뗄 때 이어서 하는 동작인가 (마우스 버튼 · 키는 누르는 동안 눌린 채)</summary>
        public static bool IsHold(string action) { Split(action, out var t, out _); return t == "mouse" || t == "key"; }

        // ── 실행 ──
        public static void Press(string action, ISink sink, Mapper eng)
        {
            Split(action, out var t, out var v);
            switch (t)
            {
                case "mouse": sink.MouseButton(v, true); break;
                case "key": { var vks = Keys.Combo(v); if (vks != null) foreach (var k in vks) sink.Key(k, true); break; }
                case "text": if (v.Length > 0) sink.Text(v); break;
                case "macro": Macros.Run(v, sink); break;
                case "media": Tap(sink, Keys.Vk(v)); break;
                case "bright": Brightness(v == "up" ? 10 : -10); break;
                case "system": System(v, sink); break;
                case "app": if (v.Length > 0) Kit.Open(Environment.ExpandEnvironmentVariables(v)); break;
                case "play": Hub.Command(v); break;
            }
        }

        public static void Release(string action, ISink sink)
        {
            Split(action, out var t, out var v);
            if (t == "mouse") sink.MouseButton(v, false);
            else if (t == "key") { var vks = Keys.Combo(v); if (vks != null) foreach (var k in vks.Reverse()) sink.Key(k, false); }
        }

        /// <summary>꾹 누를 때 반복해도 되는 키 (방향키 · 지우기 · 볼륨처럼 한 키짜리)</summary>
        public static bool Repeats(string action)
        {
            Split(action, out var t, out var v);
            if (t == "media") return v == "volup" || v == "voldown";
            if (t == "bright") return true;
            if (t != "key") return false;
            var vks = Keys.Combo(v);
            return vks != null && vks.Length == 1 && vks[0] != 0x5B && vks[0] != 0xA2 && vks[0] != 0xA0 && vks[0] != 0xA4;
        }

        public static void Tap(ISink sink, ushort vk) { if (vk == 0) return; sink.Key(vk, true); sink.Key(vk, false); }
        static void Combo(ISink sink, string combo) { var vks = Keys.Combo(combo); if (vks == null) return; foreach (var k in vks) sink.Key(k, true); foreach (var k in vks.Reverse()) sink.Key(k, false); }

        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool LockWorkStation();

        static void System(string v, ISink sink)
        {
            switch (v)
            {
                case "osk": Hub.Command("keyboard"); break;
                case "taskview": Combo(sink, "win+tab"); break;
                case "desktop": Combo(sink, "win+d"); break;
                case "alttab": Combo(sink, "alt+tab"); break;
                case "lock": LockWorkStation(); break;
                case "monoff": SendMessage((IntPtr)0xFFFF, 0x0112, (IntPtr)0xF170, (IntPtr)2); break;   // SC_MONITORPOWER, 끄기
                case "explorer": Combo(sink, "win+e"); break;
                case "settings": Combo(sink, "win+i"); break;
                case "screenshot": Combo(sink, "win+shift+s"); break;
            }
        }

        /// <summary>노트북 · 일체형 내장 화면 밝기 (WMI). 외장 모니터는 대부분 바뀌지 않음</summary>
        static void Brightness(int delta)
        {
            Task.Run(() =>
            {
                try
                {
                    int cur = 50;
                    using (var s = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                        foreach (ManagementObject o in s.Get()) { cur = Convert.ToInt32(o["CurrentBrightness"]); break; }
                    int next = Math.Max(0, Math.Min(100, cur + delta));
                    using (var s = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightnessMethods"))
                        foreach (ManagementObject o in s.Get()) o.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)next });
                }
                catch (Exception ex) { Kit.Log("밝기 조절 실패 (외장 모니터는 지원하지 않을 수 있음): " + ex.Message); }
            });
        }
    }

    /// <summary>매크로: 한 줄에 하나씩 — key ctrl+c · down shift · up shift · text 안녕 · wait 200 · click left · move 100 0 · wheel -120</summary>
    public static class Macros
    {
        public static Dictionary<string, string> All
        {
            get
            {
                var o = MiniJson.Obj(Kit.GetRaw("macros"));
                if (o == null) return new Dictionary<string, string> { ["복사해서 붙여넣기"] = "key ctrl+c\nwait 100\nkey ctrl+v", ["인사"] = "text 안녕하세요!\nkey enter" };
                return o.ToDictionary(k => k.Key, k => Convert.ToString(k.Value));
            }
            set => Kit.Set("macros", value.ToDictionary(k => k.Key, k => (object)k.Value));
        }

        static int _running;
        public static void Run(string name, ISink sink, bool sync = false)
        {
            if (!All.TryGetValue(name ?? "", out var body)) { Kit.Log("매크로 없음: " + name); return; }
            if (Interlocked.Exchange(ref _running, 1) == 1 && !sync) return;   // 하나씩
            void Go()
            {
                try { foreach (var line in body.Split('\n')) Step(line.Trim(), sink); }
                catch (Exception ex) { Kit.Log("매크로 오류: " + ex.Message); }
                finally { _running = 0; }
            }
            if (sync) Go(); else new Thread(Go) { IsBackground = true, Name = "macro" }.Start();
        }

        /// <summary>한 줄 실행. 알 수 없는 줄이면 false</summary>
        public static bool Step(string line, ISink sink)
        {
            if (line.Length == 0 || line.StartsWith("#")) return true;
            int sp = line.IndexOf(' ');
            string cmd = (sp < 0 ? line : line.Substring(0, sp)).ToLowerInvariant(), arg = sp < 0 ? "" : line.Substring(sp + 1).Trim();
            switch (cmd)
            {
                case "key": { var vks = Keys.Combo(arg); if (vks == null) return false; foreach (var k in vks) sink.Key(k, true); foreach (var k in vks.Reverse()) sink.Key(k, false); Thread.Sleep(15); return true; }
                case "down": { var k = Keys.Vk(arg); if (k == 0) return false; sink.Key(k, true); return true; }
                case "up": { var k = Keys.Vk(arg); if (k == 0) return false; sink.Key(k, false); return true; }
                case "text": sink.Text(arg); return true;
                case "wait": if (int.TryParse(arg, out int ms)) { Thread.Sleep(Math.Max(0, Math.Min(60000, ms))); return true; } return false;
                case "click": { var b = arg.Length == 0 ? "left" : arg; sink.MouseButton(b, true); sink.MouseButton(b, false); return true; }
                case "move": { var p = arg.Split(' '); if (p.Length == 2 && int.TryParse(p[0], out int x) && int.TryParse(p[1], out int y)) { sink.MouseMove(x, y); return true; } return false; }
                case "wheel": if (int.TryParse(arg, out int w)) { sink.Wheel(w, 0); return true; } return false;
            }
            return false;
        }

        /// <summary>틀린 줄 번호들 (편집 창에서 확인)</summary>
        public static List<int> Check(string body)
        {
            var bad = new List<int>(); var sink = new RecordSink(); int n = 0;
            foreach (var raw in body.Split('\n'))
            {
                n++; var line = raw.Trim();
                if (line.StartsWith("wait")) { if (!int.TryParse(line.Substring(4).Trim(), out _)) bad.Add(n); continue; }
                if (!Step(line, sink)) bad.Add(n);
            }
            return bad;
        }
    }
}
