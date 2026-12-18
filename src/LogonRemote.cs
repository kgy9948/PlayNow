// 재부팅 후 잠금 화면에서도 원격 접속: PlayNow Host 서비스(스트리밍) = 자동 시작 · 실행 중 + PlayNow 실행 방식 = 서비스(잠금 화면 패드 조작)
//  읽기는 언제나 그냥 (관리자 필요 없음). 바꿀 것이 있을 때만 관리자 확인 창(UAC) 한 번: PlayNow.exe --logon-remote on|off
//  끄기는 PlayNow 실행 방식만 '로그인하면 자동 실행' 으로 돌림 — Host 서비스는 그대로 둠 (평소 원격이 끊기지 않게)
using System;
using System.ServiceProcess;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    public static class LogonRemote
    {
        static string T(string s) => I18n.T(s);

        public sealed class State
        {
            public bool HostInstalled, HostRunning, HostAuto, HostDelayed;
            public string HostStart = "";     // auto · delayed · manual · disabled · ""
            public string BootMode = "off";
            public bool BootRunning, BootStale;
            /// <summary>잠금 화면에서 스트리밍 (Host 서비스가 부팅 때 켜짐)</summary>
            public bool StreamAtLogon => HostInstalled && HostAuto;
            /// <summary>잠금 화면에서 패드 = 마우스 · 화상 키보드 (PlayNow 서비스)</summary>
            public bool PadAtLogon => BootMode == "service";
            /// <summary>설정이 켜진 상태</summary>
            public bool On => PadAtLogon && (!HostInstalled || HostAuto);
            /// <summary>켜 두었지만 고칠 것이 있음 (멈춤 · 예전 버전)</summary>
            public bool NeedsFix => On && (HostInstalled && !HostRunning || !BootRunning || BootStale);
        }

        static State _st; static DateTime _at = DateTime.MinValue; static int _busy;
        /// <summary>지금 상태 (읽기만). 그릴 때마다 묻지 않게: 처음 한 번만 바로 읽고, 그 뒤 3초가 지나면 뒤에서 다시 읽음</summary>
        public static State Read(bool fresh = false)
        {
            if (!fresh && _st != null)
            {
                if ((DateTime.Now - _at).TotalSeconds > 3 && System.Threading.Interlocked.Exchange(ref _busy, 1) == 0)
                    System.Threading.Tasks.Task.Run(() => { try { ReadNow(); } finally { System.Threading.Interlocked.Exchange(ref _busy, 0); } });
                return _st;
            }
            return ReadNow();
        }
        static State ReadNow()
        {
            var s = new State();
            try
            {
                using (var sc = new ServiceController(HostSetup.Service))
                {
                    var status = sc.Status; s.HostInstalled = true;
                    s.HostRunning = status == ServiceControllerStatus.Running || status == ServiceControllerStatus.StartPending;
                    var st = sc.StartType;
                    s.HostAuto = st == ServiceStartMode.Automatic;
                    s.HostStart = st == ServiceStartMode.Automatic ? "auto" : st == ServiceStartMode.Manual ? "manual" : st == ServiceStartMode.Disabled ? "disabled" : st.ToString().ToLowerInvariant();
                }
                if (s.HostAuto)
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + HostSetup.Service))
                        if (k?.GetValue("DelayedAutostart") is int d && d == 1) { s.HostDelayed = true; s.HostStart = "delayed"; }
            }
            catch { s.HostInstalled = false; }
            try { s.BootMode = Boot.Mode; s.BootRunning = Boot.ServiceRunning; s.BootStale = Boot.ServiceStale; } catch { }
            _st = s; _at = DateTime.Now;
            return s;
        }

        public static string StartName(string st) => st == "auto" ? T("자동") : st == "delayed" ? T("자동 (지연된 시작)") : st == "manual" ? T("수동") : st == "disabled" ? T("사용 안 함") : st;
        public static string HostText(State s) => !s.HostInstalled ? T("설치 안 됨") : StartName(s.HostStart) + " · " + (s.HostRunning ? T("실행 중") : T("멈춤"));
        public static string LogonText(State s) =>
            s.StreamAtLogon && s.PadAtLogon ? T("스트리밍 + 패드 조작") : s.PadAtLogon ? T("패드 조작만") : s.StreamAtLogon ? T("스트리밍만") : T("안 됨 (로그인한 뒤부터)");

        /// <summary>켜기 · 끄기. 바꿀 것이 없으면 확인 창 없이 그냥 끝남. 오류 문자열 또는 null</summary>
        public static string Set(bool on)
        {
            var s = Read(true);
            if (!Needs(s, on)) return null;
            if (!Kit.IsAdmin)
            {
                if (!Kit.RelaunchElevated("--logon-remote " + (on ? "on" : "off"), true)) return T("관리자 권한을 허용해야 바꿀 수 있습니다");
                s = Read(true);
                return Needs(s, on) ? T("바꾸지 못했습니다. 로그를 확인하세요") : null;
            }
            return Apply(on);
        }
        static bool Needs(State s, bool on) => on ? !s.On || s.NeedsFix : s.PadAtLogon;

        /// <summary>관리자 프로세스: PlayNow.exe --logon-remote on|off</summary>
        public static int Elevated(bool on) => Apply(on) == null ? 0 : 1;

        static string Apply(bool on)
        {
            try
            {
                var s = Read(true);
                if (on)
                {
                    if (s.HostInstalled)
                    {
                        if (!s.HostAuto) Kit.Run("sc.exe", "config " + HostSetup.Service + " start= auto", 20000);
                        if (!s.HostRunning) Kit.Run("sc.exe", "start " + HostSetup.Service, 20000);
                    }
                    if (s.BootMode != "service" || s.BootStale || !s.BootRunning)
                    {
                        var err = Boot.Apply("service");
                        if (err != null) return err;
                    }
                    Kit.Log("잠금 화면 원격: 켬");
                }
                else
                {
                    if (s.BootMode == "service") { var err = Boot.Apply("logon"); if (err != null) return err; }
                    Kit.Log("잠금 화면 원격: 끔 (Host 서비스는 그대로)");
                }
                _at = DateTime.MinValue;
                return null;
            }
            catch (Exception ex) { Kit.Log("잠금 화면 원격 바꾸기 실패: " + ex); return ex.Message; }
        }
    }
}
