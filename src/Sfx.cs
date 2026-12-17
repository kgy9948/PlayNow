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
                PlaySound(h.AddrOfPinnedObject(), IntPtr.Zero, SND_ASYNC | SND_MEMORY | SND_NODEFAULT);
            }
            catch { }
        }

        /// <summary>WAV 를 읽어 크기(Volume)를 반영 (16비트 PCM, 데이터는 44바이트 뒤)</summary>
        static byte[] Load(string name)
        {
            using (var s = typeof(Sfx).Assembly.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                var ms = new MemoryStream(); s.CopyTo(ms);
                var b = ms.ToArray();
                float g = Math.Max(0, Math.Min(100, Volume)) / 100f;
                for (int i = 44; i + 1 < b.Length; i += 2)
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
