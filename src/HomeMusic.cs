using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using NowKit;

namespace PlayNow
{
    /// <summary>
    /// 홈 배경 음악 (홈 설정 › 일반): 콘솔 홈처럼 홈이 보이는 동안 잔잔한 음악을 반복 재생.
    /// 홈이 숨겨지면(게임 실행 · 닫기) 천천히 줄이며 멈추고, 다시 보이면 이어서 재생.
    /// Windows MCI 로 MP3 를 재생 (추가 라이브러리 없음). 곡: Pixabay 음악 (SOUNDS.md)
    /// </summary>
    static class HomeMusic
    {
        public static readonly string[] Tracks = { "glass", "pads", "piano" };
        public static bool On { get => Kit.GetBool("music", true); set { Kit.Set("music", value); if (value) { if (_want) Start(); } else Stop(); } }
        public static string Track { get => Kit.Get("music.track", "glass"); set { Kit.Set("music.track", value); if (_open != null) { Close(); if (_want) Start(); } } }
        public static int Volume { get => int.TryParse(Kit.Get("music.volume", "20"), out int v) ? v : 20; set { Kit.Set("music.volume", value.ToString()); _target = value * 10; Ramp(); } }

        public static string Name(string t) => t == "pads" ? I18n.T("부드러운 패드") : t == "piano" ? I18n.T("잔잔한 피아노") : I18n.T("유리 정원 (잔잔한 반복)");

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int mciSendString(string cmd, StringBuilder ret, int len, IntPtr cb);
        static int Mci(string cmd) { try { return mciSendString(cmd, null, 0, IntPtr.Zero); } catch { return -1; } }

        const string Alias = "pnhomemusic";
        static string _open;          // 열린 곡
        static bool _want, _playing;  // 홈이 보이는지 · 재생 중인지
        static int _vol, _target;     // 0 ~ 1000
        static System.Windows.Forms.Timer _t;

        /// <summary>홈이 보이게 됨 / 숨겨짐 (UI 스레드에서)</summary>
        public static void Home(bool visible)
        {
            _want = visible;
            if (visible) { if (On) Start(); } else FadeOut();
        }

        static string FileFor(string track)
        {
            string dir = Path.Combine(Kit.DataDir, "music");
            string f = Path.Combine(dir, track + ".mp3");
            try
            {
                if (File.Exists(f)) return f;
                Directory.CreateDirectory(dir);
                using (var s = typeof(HomeMusic).Assembly.GetManifestResourceStream("music." + track + ".mp3"))
                {
                    if (s == null) return null;
                    using (var o = File.Create(f)) s.CopyTo(o);
                }
                return f;
            }
            catch { return null; }
        }

        static void Start()
        {
            string tr = Track;
            if (_open != tr)
            {
                Close();
                string f = FileFor(tr);
                if (f == null || Mci("open \"" + f + "\" type mpegvideo alias " + Alias) != 0) return;
                _open = tr;
                _vol = 0;
                Mci("setaudio " + Alias + " volume to 0");
                Mci("play " + Alias + " repeat");
            }
            else if (!_playing) Mci("resume " + Alias);
            _playing = true;
            _target = Math.Max(0, Math.Min(100, Volume)) * 10;
            Ramp();
        }

        static void FadeOut() { if (_open == null) return; _target = 0; Ramp(); }

        public static void Stop() { _target = 0; Close(); }

        static void Close()
        {
            if (_open != null) { Mci("stop " + Alias); Mci("close " + Alias); }
            _open = null; _playing = false; _vol = 0;
        }

        static void Ramp()
        {
            if (_open == null) return;
            if (_t == null)
            {
                _t = new System.Windows.Forms.Timer { Interval = 40 };
                _t.Tick += (s, e) =>
                {
                    if (_open == null) { _t.Stop(); return; }
                    _vol = _vol < _target ? Math.Min(_target, _vol + 20) : Math.Max(_target, _vol - 40);
                    Mci("setaudio " + Alias + " volume to " + _vol);
                    if (_vol == _target)
                    {
                        _t.Stop();
                        if (_target == 0 && _playing) { Mci("pause " + Alias); _playing = false; }
                    }
                };
            }
            _t.Start();
        }
    }
}
