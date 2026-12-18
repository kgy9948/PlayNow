// 실험실: 불안정하거나 바뀔 수 있는 기능. 모두 기본 꺼짐, 설정 키 lab.<이름>
using System;
using System.Collections.Generic;
using NowKit;

namespace PlayNow
{
    public static class Labs
    {
        static string T(string s) => I18n.T(s);

        public sealed class Lab { public string Id, Name, Desc; public bool Risky; }

        public static readonly Lab[] All =
        {
            new Lab { Id = "gamepower", Name = "🧪 " + "게임 중 최고 성능 전원", Desc = "PlayNow 에서 연 게임이 켜져 있는 동안만 얼티밋 · 고성능 전원, 끝나면 원래대로" },
            new Lab { Id = "focus", Name = "🧪 " + "게임 중 알림 끄기", Desc = "게임이 켜져 있는 동안 Windows 알림 배너를 끄고, 끝나면 원래대로", Risky = true },
            new Lab { Id = "speak", Name = "🧪 " + "고른 항목 읽어 주기", Desc = "홈 · 메뉴에서 고른 게임 · 메뉴 이름을 소리 내어 읽음 (Windows 음성)" },
            new Lab { Id = "rumble", Name = "🧪 " + "움직일 때 짧은 진동", Desc = "홈 · 메뉴에서 위아래 · 좌우로 움직일 때마다 컨트롤러가 살짝 떨림" },
        };

        public const string Warning = "실험 기능은 불안정하거나 예고 없이 바뀌거나 빠질 수 있습니다. 문제가 생기면 끄세요.";

        public static bool On(string id) => Kit.GetBool("lab." + id, false);
        public static void Set(string id, bool on) => Kit.Set("lab." + id, on);

        // ── 게임 중 최고 성능 전원 · 알림 끄기 (GameWatch 가 부름) ──
        static bool _powerByUs, _toastByUs;
        public static void GameStarted()
        {
            try
            {
                if (On("gamepower") && !(Tune.Get("power")?.IsOn() ?? true)) { if (Tune.Set("power", true) == null) { _powerByUs = true; Kit.Log("실험실: 게임 중 최고 성능 전원 켬"); } }
            }
            catch { }
            try
            {
                if (On("focus") && WinSettings.Notifications) { WinSettings.Notifications = false; _toastByUs = true; Kit.Log("실험실: 게임 중 알림 끔"); }
            }
            catch { }
        }
        public static void GameEnded()
        {
            try { if (_powerByUs) { Tune.Set("power", false); _powerByUs = false; Kit.Log("실험실: 전원 원래대로"); } } catch { }
            try { if (_toastByUs) { WinSettings.Notifications = true; _toastByUs = false; Kit.Log("실험실: 알림 원래대로"); } } catch { }
        }

        // ── 읽어 주기 (System.Speech 를 리플렉션으로: 없으면 조용히 건너뜀) ──
        static object _synth; static string _lastSaid; static bool _speechMissing;
        public static void Speak(string text)
        {
            if (!On("speak") || _speechMissing || string.IsNullOrWhiteSpace(text) || text == _lastSaid) return;
            _lastSaid = text;
            try
            {
                if (_synth == null)
                {
                    var asm = System.Reflection.Assembly.Load("System.Speech, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35");
                    _synth = Activator.CreateInstance(asm.GetType("System.Speech.Synthesis.SpeechSynthesizer"));
                }
                var t = _synth.GetType();
                t.GetMethod("SpeakAsyncCancelAll")?.Invoke(_synth, null);
                t.GetMethod("SpeakAsync", new[] { typeof(string) })?.Invoke(_synth, new object[] { text });
            }
            catch (Exception ex) { _speechMissing = true; Kit.Log("실험실: 읽어 주기 안 됨 — " + ex.Message); }
        }

        // ── 움직일 때 진동 ──
        public static void Moved(Pad b, bool repeat)
        {
            if (!On("rumble") || repeat) return;
            if (b != Pad.Up && b != Pad.Down && b != Pad.Left && b != Pad.Right && b != Pad.LB && b != Pad.RB) return;
            for (int i = 0; i < 4; i++) XInput.Rumble(i, 22, 9000);   // 연결 안 된 자리는 그냥 무시됨
        }
    }
}
