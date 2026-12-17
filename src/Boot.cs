// 실행 방식: 실행 안 함 · 로그인하면 자동 실행 · 관리자 권한으로 자동 실행 · 서비스(부팅부터 · 잠금 화면에서도)
//
// 서비스 방식
//   PlayNowService (SYSTEM, 세션 0) ── 콘솔 세션에 ──▶ PlayNow --lockwatch (SYSTEM, winsta0\Default)
//   lockwatch 는 입력 데스크톱을 보다가 잠금 화면 · UAC · Ctrl+Alt+Del(보안 데스크톱)이 되면
//   그 데스크톱에 PlayNow --lockui 를 띄운다: 패드 = 마우스, A = 클릭, Back + Y = 화상 키보드 (PIN · 암호 입력)
//   보통 데스크톱으로 돌아오면 lockui 를 끝낸다 (로그인한 사용자의 PlayNow 가 이어받음).
//   서비스용 exe 는 관리자만 쓸 수 있는 ProgramData\NAMU.LABS\PlayNow\bin 에 복사해서 쓴다 (권한 상승 막기).
using System;
using System.ComponentModel;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using NowKit;

namespace PlayNow
{
    public static class Boot
    {
        public const string ServiceName = "PlayNowService", TaskName = "PlayNow Admin";
        public static string ServiceDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "NAMU.LABS", "PlayNow");
        public static string ServiceExe => Path.Combine(ServiceDir, "bin", "PlayNow.exe");
        static string OwnerFile => Path.Combine(ServiceDir, "owner.txt");   // 등록한 앱 exe (지워지면 서비스가 스스로 해제)

        static string T(string s) => I18n.T(s);

        // ── 지금 방식 ──
        /// <summary>off · logon · admin · service</summary>
        public static string Mode
        {
            get
            {
                bool run = RunKey, task = TaskExists, svc = ServiceInstalled;
                return svc ? "service" : task ? "admin" : run ? "logon" : "off";
            }
        }
        public static string ModeName(string m) => m == "service" ? T("서비스 (부팅부터 · 잠금 화면에서도)") : m == "admin" ? T("관리자 권한으로 자동 실행") : m == "logon" ? T("로그인하면 자동 실행") : T("실행 안 함");
        public static readonly string[] Modes = { "off", "logon", "admin", "service" };
        public static string ModeDesc(string m) => m == "service"
            ? T("Windows 가 켜지면 로그인 전부터. 잠금 화면 · UAC 확인 창에서도 패드로 마우스 · 화상 키보드(PIN 입력). 로그인하면 알림 영역에서도 시작. 관리자 권한 필요")
            : m == "admin" ? T("로그인하면 관리자 권한으로 (UAC 창 없이). 관리자 권한 창 · 게임도 패드로 조작. 관리자 권한 필요")
            : m == "logon" ? T("로그인하면 알림 영역에서 시작. 원격이 연결되면 홈") : T("직접 실행할 때만");

        /// <summary>방식 바꾸기 (관리자가 필요하면 UAC). 오류 문자열 또는 null</summary>
        public static string SetMode(string m)
        {
            if (m == Mode) return null;
            bool needAdmin = m == "service" || m == "admin" || ServiceInstalled || TaskExists;
            if (needAdmin && !Kit.IsAdmin)
            {
                if (!Kit.RelaunchElevated("--startup " + m, true)) return T("관리자 권한을 허용해야 바꿀 수 있습니다");
                return Mode == m ? null : T("바꾸지 못했습니다. 로그를 확인하세요");
            }
            return Apply(m);
        }

        /// <summary>(관리자 프로세스 또는 off/logon 은 일반) 실제로 바꾸기</summary>
        public static string Apply(string m)
        {
            try
            {
                if (m != "service" && ServiceInstalled) UninstallService();
                if (m != "admin" && TaskExists) Run("schtasks.exe", "/Delete /F /TN \"" + TaskName + "\"");
                if (m == "service") { if (!InstallService()) return T("서비스를 등록하지 못했습니다"); }
                if (m == "admin") { if (!CreateTask()) return T("작업을 만들지 못했습니다"); }
                RunKey = m == "logon" || m == "service";   // 서비스 방식도 로그인하면 알림 영역 화면은 사용자 쪽에서
                Kit.Log("실행 방식 → " + m);
                return null;
            }
            catch (Exception ex) { Kit.Log("실행 방식 바꾸기 실패: " + ex); return ex.Message; }
        }

        // ── HKCU Run ──
        const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool RunKey
        {
            get { try { using (var k = Registry.CurrentUser.OpenSubKey(RunPath)) return k?.GetValue("PlayNow") != null; } catch { return false; } }
            set
            {
                try
                {
                    using (var k = Registry.CurrentUser.CreateSubKey(RunPath))
                        if (value) k.SetValue("PlayNow", "\"" + UserExe + "\" --tray"); else k.DeleteValue("PlayNow", false);
                }
                catch (Exception ex) { Kit.Log("자동 실행 설정 실패: " + ex.Message); }
            }
        }
        /// <summary>사용자 쪽 exe (서비스용 복사본이 아니라)</summary>
        static string UserExe => string.Equals(Kit.ExePath, ServiceExe, StringComparison.OrdinalIgnoreCase) && File.Exists(OwnerFile) ? File.ReadAllText(OwnerFile).Trim() : Kit.ExePath;

        static int Run(string file, string args)
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo(file, args) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true }))
                { p.StandardOutput.ReadToEnd(); p.WaitForExit(20000); return p.ExitCode; }
            }
            catch { return -1; }
        }

        // ── 관리자 권한 작업 (로그온 · 가장 높은 권한) ──
        public static bool TaskExists => Run("schtasks.exe", "/Query /TN \"" + TaskName + "\"") == 0;
        static bool CreateTask()
        {
            string E(string s) => System.Security.SecurityElement.Escape(s ?? "");
            var id = WindowsIdentity.GetCurrent();
            string user = id.Name, sid = id.User?.Value;
            string sd = sid == null ? "" : "<SecurityDescriptor>D:(A;;FA;;;BA)(A;;FA;;;SY)(A;;GRGX;;;" + sid + ")</SecurityDescriptor>";
            string exe = Kit.ExePath;
            string xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                "<RegistrationInfo><Description>PlayNow: 로그온하면 관리자 권한으로 실행 (UAC 창 없음)</Description>" + sd + "</RegistrationInfo>" +
                "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + E(user) + "</UserId></LogonTrigger></Triggers>" +
                "<Principals><Principal id=\"Author\"><UserId>" + E(user) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings>" +
                "<Actions Context=\"Author\"><Exec><Command>" + E(exe) + "</Command><Arguments>--tray</Arguments><WorkingDirectory>" + E(Path.GetDirectoryName(exe)) + "</WorkingDirectory></Exec></Actions></Task>";
            string f = Path.Combine(Path.GetTempPath(), "playnow_task_" + Guid.NewGuid().ToString("N") + ".xml");
            try { File.WriteAllText(f, xml, Encoding.Unicode); return Run("schtasks.exe", "/Create /F /TN \"" + TaskName + "\" /XML \"" + f + "\"") == 0; }
            finally { try { File.Delete(f); } catch { } }
        }

        // ── 서비스 ──
        public static bool ServiceInstalled { get { try { using (var s = new ServiceController(ServiceName)) { var _ = s.Status; return true; } } catch { return false; } } }
        public static bool ServiceRunning { get { try { using (var s = new ServiceController(ServiceName)) return s.Status == ServiceControllerStatus.Running; } catch { return false; } } }
        /// <summary>서비스용 복사본이 지금 exe 와 다름 (앱을 업데이트한 뒤) → 다시 등록 필요</summary>
        public static bool ServiceStale
        {
            get
            {
                try { return ServiceInstalled && File.Exists(ServiceExe) && FileVersionInfo.GetVersionInfo(ServiceExe).FileVersion != FileVersionInfo.GetVersionInfo(Kit.ExePath).FileVersion; }
                catch { return false; }
            }
        }
        static int Sc(string a) => Run("sc.exe", a);

        static bool InstallService()
        {
            var dir = ServiceDir;
            Directory.CreateDirectory(Path.Combine(dir, "bin"));
            // SYSTEM · 관리자만 쓰기 (일반 사용자가 exe 를 바꿔 SYSTEM 으로 실행하지 못하게)
            var acl = new DirectorySecurity();
            acl.SetAccessRuleProtection(true, false);
            var inh = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl, inh, PropagationFlags.None, AccessControlType.Allow));
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl, inh, PropagationFlags.None, AccessControlType.Allow));
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.ReadAndExecute, inh, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(dir).SetAccessControl(acl);

            if (ServiceRunning) { Sc("stop " + ServiceName); for (int i = 0; i < 50 && ServiceRunning; i++) Thread.Sleep(200); }
            KillLockProcesses();
            bool copied = false;
            for (int i = 0; i < 20 && !copied; i++) { try { File.Copy(Kit.ExePath, ServiceExe, true); copied = true; } catch { Thread.Sleep(300); } }
            if (!copied) return false;
            File.WriteAllText(OwnerFile, Kit.ExePath);
            string bin = "binPath= \"\\\"" + ServiceExe + "\\\" --service\"";
            if (!ServiceInstalled) Sc("create " + ServiceName + " " + bin + " start= auto DisplayName= \"PlayNow\"");
            else Sc("config " + ServiceName + " " + bin + " start= auto");
            Sc("description " + ServiceName + " \"PlayNow: 잠금 화면 · UAC 창에서도 게임패드로 마우스 · 화상 키보드\"");
            Sc("failure " + ServiceName + " reset= 86400 actions= restart/2000/restart/5000/restart/10000");
            bool ok = Sc("start " + ServiceName) == 0;
            Kit.Log("서비스 등록" + (ok ? "" : " (시작 실패)"));
            return ok;
        }

        static void UninstallService()
        {
            Sc("stop " + ServiceName);
            for (int i = 0; i < 50 && ServiceRunning; i++) Thread.Sleep(200);
            Sc("delete " + ServiceName);
            KillLockProcesses();
            try { File.Delete(ServiceExe); } catch { }
            try { File.Delete(OwnerFile); } catch { }
            Kit.Log("서비스 해제");
        }

        static void KillLockProcesses()
        {
            foreach (var p in Process.GetProcessesByName("PlayNow"))
                try { if (string.Equals(p.MainModule.FileName, ServiceExe, StringComparison.OrdinalIgnoreCase) && p.Id != Process.GetCurrentProcess().Id) p.Kill(); } catch { } finally { p.Dispose(); }
        }

        // ══ 서비스 본체 ══
        public sealed class Svc : ServiceBase
        {
            Thread _t; volatile bool _stop; Proc _watch; uint _session = uint.MaxValue; int _missing;
            public Svc() { ServiceName = Boot.ServiceName; CanStop = true; CanShutdown = true; }
            protected override void OnStart(string[] args) { _stop = false; _t = new Thread(Loop) { IsBackground = true }; _t.Start(); }
            protected override void OnStop() { _stop = true; _watch?.Kill(); }
            protected override void OnShutdown() => OnStop();

            void Loop()
            {
                while (!_stop)
                {
                    // 앱을 지웠는데 서비스만 남지 않게: 등록한 exe 가 2분 넘게 없으면 스스로 해제
                    try
                    {
                        var owner = File.Exists(OwnerFile) ? File.ReadAllText(OwnerFile).Trim() : "";
                        if (owner.Length > 0 && !File.Exists(owner)) { if (++_missing > 120) { Kit.Log("앱이 지워져 서비스를 해제함"); _watch?.Kill(); Boot.Run("sc.exe", "delete " + ServiceName); Stop(); return; } }
                        else _missing = 0;
                    }
                    catch { }
                    try
                    {
                        uint s = WTSGetActiveConsoleSessionId();
                        if (s != uint.MaxValue && (s != _session || _watch == null || _watch.Exited))
                        {
                            _watch?.Kill();
                            _watch = Proc.StartAsSystem(s, ServiceExe, "--lockwatch", "winsta0\\Default");
                            _session = s;
                            Kit.Log("잠금 화면 감시를 세션 " + s + " 에 띄움");
                        }
                    }
                    catch (Exception ex) { Kit.Log("감시 시작 실패: " + ex.Message); Thread.Sleep(4000); }
                    Thread.Sleep(1000);
                }
            }
        }

        // ══ 감시 (SYSTEM · 사용자 세션) : 보안 데스크톱이면 그 데스크톱에 lockui ══
        public static int LockWatch()
        {
            using (var m = new Mutex(true, "Global\\NAMU.LABS.PlayNow.LockWatch." + Process.GetCurrentProcess().SessionId, out bool first))
            {
                if (!first) return 0;
                Proc ui = null; string uiDesk = null;
                while (true)
                {
                    string desk = InputDesktop();
                    bool secure = !string.Equals(desk, "Default", StringComparison.OrdinalIgnoreCase);
                    if (secure && (ui == null || ui.Exited || uiDesk != desk))
                    {
                        ui?.Kill();
                        try { ui = Proc.Start(Kit.ExePath, "--lockui", "winsta0\\" + desk); uiDesk = desk; }
                        catch (Exception ex) { Kit.Log("잠금 화면 UI 시작 실패 (" + desk + "): " + ex.Message); ui = null; Thread.Sleep(3000); }
                    }
                    else if (!secure && ui != null) { ui.Kill(); ui = null; uiDesk = null; }
                    Thread.Sleep(700);
                }
            }
        }

        // ══ 잠금 화면 UI : 패드 = 마우스 · 화상 키보드 ══
        public static bool LockMode;
        public static int LockUi()
        {
            LockMode = true;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Kit.ApplyTheme();
            var root = new Control(); root.CreateControl();
            Hub.Post = a => { try { if (!root.IsDisposed) root.BeginInvoke(a); } catch { } };
            OskForm osk = null;
            var hint = new LockHint();
            Hub.OnCommand = c =>
            {
                if (c != "keyboard") { hint.Flash(); return; }   // 홈 · 가이드 대신 조작 안내만
                if (osk == null) osk = new OskForm();
                if (osk.Visible) osk.CloseKb(); else osk.Open();
                hint.Hide();
            };
            Hub.Start(new SendInputSink());
            root.BeginInvoke(new Action(() => hint.Flash(9000)));
            Application.Run();
            return 0;
        }

        /// <summary>잠금 화면 아래쪽에 잠깐 뜨는 조작 안내 (포커스를 가져가지 않음)</summary>
        sealed class LockHint : Form
        {
            readonly System.Windows.Forms.Timer _t = new System.Windows.Forms.Timer();
            public LockHint()
            {
                FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
                BackColor = Color.FromArgb(24, 24, 30); DoubleBuffered = true;
                _t.Tick += (s, e) => { _t.Stop(); Hide(); };
            }
            protected override bool ShowWithoutActivation => true;
            protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x80 | 0x8; return cp; } }   // NOACTIVATE · TOOLWINDOW · TOPMOST
            string Msg => I18n.T("PlayNow  ·  스틱 = 마우스   A = 클릭   B = 오른쪽 클릭   Y 또는 Back + Y = 화상 키보드   RS = Enter");
            public void Flash(int ms = 5000)
            {
                var scr = Screen.PrimaryScreen.Bounds;
                using (var g = CreateGraphics())
                using (var f = new Font("Segoe UI", 13f, FontStyle.Bold))
                {
                    var sz = g.MeasureString(Msg, f);
                    Size = new Size((int)sz.Width + 48, (int)sz.Height + 24);
                }
                Location = new Point(scr.X + (scr.Width - Width) / 2, scr.Bottom - Height - scr.Height / 12);
                Region = new Region(Rounded(new Rectangle(0, 0, Width, Height), Height / 2));
                if (!Visible) Show();
                Invalidate(); _t.Stop(); _t.Interval = ms; _t.Start();
            }
            static System.Drawing.Drawing2D.GraphicsPath Rounded(Rectangle r, int rad)
            {
                var gp = new System.Drawing.Drawing2D.GraphicsPath(); int d = rad * 2;
                gp.AddArc(r.X, r.Y, d, d, 180, 90); gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90); gp.CloseFigure(); return gp;
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (var f = new Font("Segoe UI", 13f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(240, 240, 245)))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    e.Graphics.DrawString(Msg, f, b, ClientRectangle, sf);
                using (var p = new Pen(Color.FromArgb(0xE8, 0x4A, 0x9A), 2)) e.Graphics.DrawPath(p, Rounded(new Rectangle(1, 1, Width - 3, Height - 3), Height / 2 - 1));
            }
        }

        // ── Win32 ──
        [DllImport("kernel32.dll")] static extern uint WTSGetActiveConsoleSessionId();
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr h, int index, StringBuilder buf, int len, out int needed);

        /// <summary>지금 입력을 받는 데스크톱 (Default · Winlogon …). 열 수 없으면 Winlogon 으로 봄</summary>
        public static string InputDesktop()
        {
            var h = OpenInputDesktop(0, false, 0x0001);
            if (h == IntPtr.Zero) return "Winlogon";
            try { var sb = new StringBuilder(256); return GetUserObjectInformation(h, 2, sb, sb.Capacity * 2, out _) ? sb.ToString() : "Default"; }
            finally { CloseDesktop(h); }
        }

        public sealed class Proc
        {
            IntPtr _h;
            public bool Exited => _h == IntPtr.Zero || WaitForSingleObject(_h, 0) == 0;
            public void Kill() { if (_h == IntPtr.Zero) return; try { TerminateProcess(_h, 0); } catch { } CloseHandle(_h); _h = IntPtr.Zero; }

            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
            struct STARTUPINFO
            {
                public int cb; public string lpReserved, lpDesktop, lpTitle;
                public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
                public short wShowWindow, cbReserved2; public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
            }
            [StructLayout(LayoutKind.Sequential)] struct PI { public IntPtr hProcess, hThread; public int pid, tid; }
            [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
            static extern bool CreateProcessW(string app, StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref STARTUPINFO si, out PI pi);
            [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
            static extern bool CreateProcessAsUserW(IntPtr token, string app, StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref STARTUPINFO si, out PI pi);
            [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr proc, uint access, out IntPtr token);
            [DllImport("advapi32.dll", SetLastError = true)] static extern bool DuplicateTokenEx(IntPtr tok, uint access, IntPtr sa, int level, int type, out IntPtr dup);
            [DllImport("advapi32.dll", SetLastError = true)] static extern bool SetTokenInformation(IntPtr tok, int cls, ref uint info, int len);
            [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
            [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
            [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
            [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h, uint code);

            /// <summary>이 프로세스 권한 그대로, 지정한 데스크톱에</summary>
            public static Proc Start(string exe, string args, string desktop) => Create(IntPtr.Zero, exe, args, desktop);

            /// <summary>(서비스에서) SYSTEM 토큰의 세션만 바꿔 그 세션에 — 그 세션의 잠금 화면 데스크톱까지 다룰 수 있음</summary>
            public static Proc StartAsSystem(uint session, string exe, string args, string desktop)
            {
                if (!OpenProcessToken(GetCurrentProcess(), 0x000F01FF, out var tok)) throw new Win32Exception();
                try
                {
                    if (!DuplicateTokenEx(tok, 0x02000000, IntPtr.Zero, 2, 1, out var dup)) throw new Win32Exception();
                    try
                    {
                        if (!SetTokenInformation(dup, 12, ref session, 4)) throw new Win32Exception();
                        return Create(dup, exe, args, desktop);
                    }
                    finally { CloseHandle(dup); }
                }
                finally { CloseHandle(tok); }
            }

            static Proc Create(IntPtr token, string exe, string args, string desktop)
            {
                var si = new STARTUPINFO { cb = Marshal.SizeOf(typeof(STARTUPINFO)), lpDesktop = desktop };
                var cmd = new StringBuilder("\"" + exe + "\" " + args);
                bool ok = token == IntPtr.Zero
                    ? CreateProcessW(exe, cmd, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, Path.GetDirectoryName(exe), ref si, out var pi)
                    : CreateProcessAsUserW(token, exe, cmd, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, Path.GetDirectoryName(exe), ref si, out pi);
                if (!ok) throw new Win32Exception(Marshal.GetLastWin32Error());
                CloseHandle(pi.hThread);
                return new Proc { _h = pi.hProcess };
            }
        }
    }
}
