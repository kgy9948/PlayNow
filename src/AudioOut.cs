// Windows 기본 소리 출력 장치: 스트리밍 전 장치를 기억했다가 스트림이 끝나거나 PlayNow 가 끝나면 되돌림
// (스트리밍 서버는 가상 스피커 "Steam Streaming Speakers" 로 바꿔 두는데, 깔끔하게 안 끝나면 그대로 남아 PC 가 조용해짐)
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    static class AudioOut
    {
        const string Key = "audio.pcdefault";

        public static bool IsVirtual(string name) => name != null && name.IndexOf("Steam Streaming", StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>지금 켜져 있는 출력 장치 (id, 이름, 기본 여부)</summary>
        public static List<(string id, string name, bool def)> List()
        {
            var r = new List<(string, string, bool)>();
            try
            {
                var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                string defId = null;
                try { en.GetDefaultAudioEndpoint(0, 1, out var d); d.GetId(out defId); Marshal.ReleaseComObject(d); } catch { }
                en.EnumAudioEndpoints(0, 1 /* active */, out var col);
                col.GetCount(out int n);
                for (int i = 0; i < n; i++)
                {
                    col.Item(i, out var dev);
                    dev.GetId(out string id);
                    r.Add((id, Name(dev), id == defId));
                    Marshal.ReleaseComObject(dev);
                }
                Marshal.ReleaseComObject(col);
                Marshal.ReleaseComObject(en);
            }
            catch { }
            return r;
        }

        public static bool SetDefault(string id)
        {
            try
            {
                var pc = (IPolicyConfig)new PolicyConfigClient();
                bool ok = true;
                for (int role = 0; role < 3; role++) ok &= pc.SetDefaultEndpoint(id, role) == 0;
                Marshal.ReleaseComObject(pc);
                return ok;
            }
            catch { return false; }
        }

        /// <summary>스트리밍 중이 아닐 때: 기본 장치가 진짜 스피커면 기억</summary>
        public static void Remember()
        {
            foreach (var d in List())
                if (d.def && !IsVirtual(d.name) && Kit.Get(Key) != d.id) Kit.Set(Key, d.id);
        }

        /// <summary>기본 장치가 가상 스피커로 남아 있으면 기억해 둔 장치로 되돌림. 되돌렸으면 true</summary>
        public static bool RestoreIfVirtual()
        {
            var all = List();
            var cur = all.Find(d => d.def);
            if (cur.id == null || !IsVirtual(cur.name)) return false;
            string saved = Kit.Get(Key);
            if (saved.Length == 0 || !all.Exists(d => d.id == saved)) return false;
            return SetDefault(saved);
        }

        // ── 스트림 끝 감시 (Ui 시작 때 한 번) ──
        static Timer _t; static bool _was; static int _endTicks = -1;
        public static void Watch()
        {
            if (_t != null) return;
            try { if (Remote.HostInfo().state != "streaming") { RestoreIfVirtual(); Remember(); } } catch { }
            _t = new Timer { Interval = 3000 };
            _t.Tick += (s, e) =>
            {
                bool now;
                try { now = Remote.HostInfo().state == "streaming"; } catch { return; }
                if (_was && !now) _endTicks = 2;            // 끝나고 몇 초 뒤 (서버가 먼저 되돌릴 시간)
                _was = now;
                if (now) return;
                if (_endTicks > 0 && --_endTicks == 0) { RestoreIfVirtual(); _endTicks = -1; }
                else Remember();
            };
            _t.Start();
        }

        /// <summary>PlayNow 를 끝낼 때</summary>
        public static void OnQuit()
        {
            try { if (Remote.HostInfo().state != "streaming") RestoreIfVirtual(); } catch { }
        }

        static string Name(IMMDevice dev)
        {
            try
            {
                dev.OpenPropertyStore(0, out var ps);
                var k = new PropertyKey { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
                ps.GetValue(ref k, out var v);
                string s = v.vt == 31 ? Marshal.PtrToStringUni(v.p) : "";
                PropVariantClear(ref v);
                Marshal.ReleaseComObject(ps);
                return s;
            }
            catch { return ""; }
        }

        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant v);

        [StructLayout(LayoutKind.Sequential)] struct PropertyKey { public Guid fmtid; public int pid; }
        [StructLayout(LayoutKind.Sequential)] struct PropVariant { public ushort vt; public ushort r1, r2, r3; public IntPtr p; public IntPtr p2; }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
        [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class PolicyConfigClient { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection col);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice dev);
        }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out int n);
            [PreserveSig] int Item(int i, out IMMDevice dev);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
            [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore ps);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }
        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            [PreserveSig] int GetCount(out int n);
            [PreserveSig] int GetAt(int i, out PropertyKey k);
            [PreserveSig] int GetValue(ref PropertyKey k, out PropVariant v);
        }
        [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPolicyConfig
        {
            void GetMixFormat(); void GetDeviceFormat(); void ResetDeviceFormat(); void SetDeviceFormat();
            void GetProcessingPeriod(); void SetProcessingPeriod(); void GetShareMode(); void SetShareMode();
            void GetPropertyValue(); void SetPropertyValue();
            [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
        }
    }
}
