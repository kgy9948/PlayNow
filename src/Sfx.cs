// 효과음: 메뉴 이동 · 선택 · 뒤로 · 실행 · 오류 · 부팅. PlayNow 용으로 합성한 소리 (외부 소리 없음)
// 테마마다 음색이 다름: PlayNow(통통) · 크로스(유리) · 메트로(딸깍) · 하이브리드(톡) · 컴팩트(잔잔)
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using NowKit;

namespace PlayNow
{
    public static class Sfx
    {
        [DllImport("winmm.dll")] static extern bool PlaySound(IntPtr data, IntPtr hmod, uint flags);
        const uint SND_ASYNC = 0x1, SND_MEMORY = 0x4, SND_NODEFAULT = 0x2;

        public static bool On { get => Kit.GetBool("sfx", true); set => Kit.Set("sfx", value); }
        public static int Volume { get => int.TryParse(Kit.Get("sfx.volume", "70"), out int v) ? v : 70; set { Kit.Set("sfx.volume", value.ToString()); _cache.Clear(); } }

        static readonly Dictionary<string, GCHandle> _cache = new Dictionary<string, GCHandle>();
        static readonly List<GCHandle> _old = new List<GCHandle>();
        static DateTime _lastMove;

        /// <summary>패드 버튼에 맞는 소리</summary>
        public static void Pad(Pad b, bool repeat)
        {
            switch (b)
            {
                case PlayNow.Pad.Up: case PlayNow.Pad.Down: case PlayNow.Pad.Left: case PlayNow.Pad.Right:
                case PlayNow.Pad.LB: case PlayNow.Pad.RB:
                    if ((DateTime.Now - _lastMove).TotalMilliseconds < 45) return;
                    _lastMove = DateTime.Now; Play("move"); break;
                case PlayNow.Pad.A: Play("select"); break;
                case PlayNow.Pad.B: Play("back"); break;
                case PlayNow.Pad.X: case PlayNow.Pad.Y: Play("toggle"); break;
            }
        }

        static string Theme()
        {
            var k = Style.HomeKind;
            return k == "cross" || k == "metro" || k == "hybrid" || k == "compact" ? k : "playnow";
        }

        public static void Play(string kind)
        {
            if (!On) return;
            try
            {
                string key = Theme() + "_" + kind;
                if (!_cache.TryGetValue(key, out var h))
                {
                    var data = Load("sfx.sfx_" + key + ".wav");
                    if (data == null) return;
                    h = GCHandle.Alloc(data, GCHandleType.Pinned);
                    _cache[key] = h; _old.Add(h);   // 소리가 나는 동안 메모리를 붙잡아 둠 (작음)
                }
                var d = (byte[])h.Target;
                System.Threading.ThreadPool.QueueUserWorkItem(_ => Out(d));
            }
            catch { }
        }

        // ── 재생: 소리마다 '지금의' 기본 출력 장치를 새로 엶 ──
        // PlaySound 는 출력 장치를 한동안 열어 두어서, 스트리밍이 시작되며 Host 가 기본 출력을 가상 스피커로 바꿔도
        // 예전 스피커로 계속 나갈 수 있음 → 폰에서 PlayNow 효과음이 안 들림. 소리마다 WAVE_MAPPER 를 새로 열고 닫음 (겹쳐서도 남).
        [StructLayout(LayoutKind.Sequential)] struct WaveFormat { public short Tag, Channels; public int Rate, BytesPerSec; public short Align, Bits, Extra; }
        [StructLayout(LayoutKind.Sequential)] struct WaveHdr { public IntPtr Data; public int Length, Recorded; public IntPtr User; public int Flags, Loops; public IntPtr Next, Reserved; }
        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int dev, ref WaveFormat f, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
        const int WAVE_MAPPER = -1, WHDR_DONE = 1;

        static void Out(byte[] wav)
        {
            IntPtr wo = IntPtr.Zero, hdr = IntPtr.Zero;
            var pin = GCHandle.Alloc(wav, GCHandleType.Pinned);
            try
            {
                // RIFF 의 fmt · data 찾기
                int pos = 12, fmt = -1, data = -1, dataLen = 0;
                while (pos + 8 <= wav.Length)
                {
                    int len = BitConverter.ToInt32(wav, pos + 4);
                    string id = System.Text.Encoding.ASCII.GetString(wav, pos, 4);
                    if (id == "fmt ") fmt = pos + 8;
                    else if (id == "data") { data = pos + 8; dataLen = Math.Min(len, wav.Length - data); break; }
                    pos += 8 + len + (len & 1);
                }
                if (fmt < 0 || data < 0) { PlaySound(pin.AddrOfPinnedObject(), IntPtr.Zero, SND_MEMORY | SND_NODEFAULT); return; }
                var wf = new WaveFormat { Tag = BitConverter.ToInt16(wav, fmt), Channels = BitConverter.ToInt16(wav, fmt + 2), Rate = BitConverter.ToInt32(wav, fmt + 4), BytesPerSec = BitConverter.ToInt32(wav, fmt + 8), Align = BitConverter.ToInt16(wav, fmt + 12), Bits = BitConverter.ToInt16(wav, fmt + 14) };
                if (waveOutOpen(out wo, WAVE_MAPPER, ref wf, IntPtr.Zero, IntPtr.Zero, 0) != 0) { wo = IntPtr.Zero; PlaySound(pin.AddrOfPinnedObject(), IntPtr.Zero, SND_MEMORY | SND_NODEFAULT); return; }
                int size = Marshal.SizeOf(typeof(WaveHdr));
                hdr = Marshal.AllocHGlobal(size);
                Marshal.StructureToPtr(new WaveHdr { Data = pin.AddrOfPinnedObject() + data, Length = dataLen }, hdr, false);
                waveOutPrepareHeader(wo, hdr, size);
                waveOutWrite(wo, hdr, size);
                int ms = wf.BytesPerSec > 0 ? dataLen * 1000 / wf.BytesPerSec : 1000;
                var until = DateTime.Now.AddMilliseconds(ms + 400);
                while (DateTime.Now < until && (((WaveHdr)Marshal.PtrToStructure(hdr, typeof(WaveHdr))).Flags & WHDR_DONE) == 0) System.Threading.Thread.Sleep(15);
                waveOutReset(wo);
                waveOutUnprepareHeader(wo, hdr, size);
            }
            catch { }
            finally
            {
                if (wo != IntPtr.Zero) waveOutClose(wo);
                if (hdr != IntPtr.Zero) Marshal.FreeHGlobal(hdr);
                pin.Free();
            }
        }

        /// <summary>WAV 를 읽어 크기(Volume)를 반영 (16비트 PCM, data 청크만)</summary>
        static byte[] Load(string name)
        {
            using (var s = typeof(Sfx).Assembly.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                var ms = new MemoryStream(); s.CopyTo(ms);
                var b = ms.ToArray();
                float g = Math.Max(0, Math.Min(100, Volume)) / 100f;
                // data 청크를 찾아 그 안만 바꿈 (LIST 같은 다른 청크가 있으면 44바이트 뒤가 데이터가 아님)
                int start = 44, end = b.Length, pos = 12;
                while (pos + 8 <= b.Length)
                {
                    int len = BitConverter.ToInt32(b, pos + 4);
                    if (b[pos] == 'd' && b[pos + 1] == 'a' && b[pos + 2] == 't' && b[pos + 3] == 'a') { start = pos + 8; end = (int)Math.Min((long)b.Length, (long)start + Math.Max(0, len)); break; }
                    if (len < 0) break;
                    pos += 8 + len + (len & 1);
                }
                for (int i = start; i + 1 < end; i += 2)
                {
                    short v = (short)(b[i] | (b[i + 1] << 8));
                    v = (short)(v * g);
                    b[i] = (byte)(v & 0xFF); b[i + 1] = (byte)((v >> 8) & 0xFF);
                }
                return b;
            }
        }
    }
}
