// PlayNow Host 를 PlayNow 안에서 다루기 (트레이 아이콘 · 웹 설정 없이 한 프로그램처럼)
//   - 상태: <Host>\config\playnow-status.json (state · pairing)
//   - 기기 연결(페어링): 폰이 PIN 을 기다리면 PlayNow 가 바로 PIN 입력 창을 띄우고
//     https://127.0.0.1:<포트+1>/api/playnow/pin 으로 보냄 (이 PC 에서만, <Host>\config\playnow-local.token 필요)
//   - 서비스 다시 시작 · Host 설정(웹) 열기
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    public static class HostLink
    {
        public const string Service = "PlayNowHostService";
        static Timer _watch;
        static bool _asked;

        static string Dir => Remote.HostInfo().dir;

        static string Status()
        {
            try { var d = Dir; if (d.Length == 0) return ""; var p = Path.Combine(d, "config", "playnow-status.json"); return File.Exists(p) ? File.ReadAllText(p) : ""; }
            catch { return ""; }
        }

        /// <summary>폰이 페어링 PIN 을 기다리는 중</summary>
        public static bool PairingWaiting => Regex.IsMatch(Status(), "\"pairing\"\\s*:\\s*true");

        static int WebPort()
        {
            int port = 47989;
            try
            {
                var conf = Path.Combine(Dir, "config", "sunshine.conf");
                if (File.Exists(conf)) { var m = Regex.Match(File.ReadAllText(conf), @"(?m)^\s*port\s*=\s*(\d+)"); if (m.Success) port = int.Parse(m.Groups[1].Value); }
            }
            catch { }
            return port + 1;
        }

        /// <summary>PIN 보내기. 성공이면 null, 아니면 이유</summary>
        public static string SendPin(string pin, string name)
        {
            pin = (pin ?? "").Trim();
            if (!Regex.IsMatch(pin, @"^\d{4}$")) return I18n.T("PIN 은 숫자 4자리입니다");
            string token;
            try { token = File.ReadAllText(Path.Combine(Dir, "config", "playnow-local.token")).Trim(); }
            catch { return I18n.T("PlayNow Host 가 꺼져 있거나 오래된 버전입니다"); }
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create("https://127.0.0.1:" + WebPort() + "/api/playnow/pin");
                req.Method = "POST"; req.ContentType = "application/json"; req.Timeout = 8000;
                req.Headers["X-PlayNow-Token"] = token;
                // 이 PC 의 Host 자체 서명 인증서 (127.0.0.1 요청에만)
                req.ServerCertificateValidationCallback = (s, c, ch, e) => true;
                var body = Encoding.UTF8.GetBytes("{\"pin\":\"" + pin + "\",\"name\":\"" + (name ?? "").Replace("\\", "").Replace("\"", "") + "\"}");
                using (var st = req.GetRequestStream()) st.Write(body, 0, body.Length);
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var rd = new StreamReader(resp.GetResponseStream()))
                    return Regex.IsMatch(rd.ReadToEnd(), "\"status\"\\s*:\\s*true") ? null : I18n.T("PIN 이 맞지 않거나 연결 요청이 끝났습니다");
            }
            catch (Exception ex) { return ex.GetBaseException().Message; }
        }

        /// <summary>페어링 요청을 지켜보다 PIN 창을 띄움 (UI 스레드에서 한 번)</summary>
        public static void StartWatch()
        {
            if (_watch != null) return;
            _watch = new Timer { Interval = 1500 };
            _watch.Tick += (s, e) =>
            {
                if (!Kit.GetBool("host.pinprompt", true) || Dir.Length == 0) return;
                bool w = PairingWaiting;
                if (!w) { _asked = false; return; }
                if (_asked) return;
                _asked = true;
                AskPin();
            };
            _watch.Start();
        }

        /// <summary>PIN 입력 (홈이 열려 있으면 패드 · 화상 키보드로, 아니면 창으로)</summary>
        public static void AskPin()
        {
            Action<string> send = pin =>
            {
                var err = SendPin(pin, "PlayNow");
                if (Ui.HomeVisible) Ui.Home.Toast(err ?? I18n.T("기기를 연결했습니다"));
                else if (err != null) Dialogs.Error(null, err, "PlayNow");
                else Dialogs.Info(null, I18n.T("기기를 연결했습니다"), "PlayNow");
            };
            if (Ui.HomeVisible) Menus.Prompt(Ui.Home, I18n.T("기기 연결 — PIN"), I18n.T("휴대폰 · 태블릿에 보이는 4자리 숫자"), "", send);
            else
            {
                var pin = Dialogs.Input(null, I18n.T("휴대폰 · 태블릿의 PlayNow 에 보이는 4자리 PIN 을 넣으세요."), "", I18n.T("PlayNow — 기기 연결"));
                if (!string.IsNullOrWhiteSpace(pin)) send(pin);
            }
        }

        /// <summary>Host 서비스 다시 시작 (관리자 확인 창)</summary>
        public static void Restart()
        {
            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", "/c sc stop " + Service + " & timeout /t 2 >nul & sc start " + Service)
                { Verb = "runas", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden });
            }
            catch { }
        }

        /// <summary>Host 의 자세한 설정 (인코더 · 화면 · 오디오 · 네트워크) — 웹 화면</summary>
        public static void OpenSettings() => Kit.Open("https://localhost:" + WebPort() + "/");
    }
}
