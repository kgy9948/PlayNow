// 실험실: 불안정하거나 바뀔 수 있는 기능. 모두 기본 꺼짐, 설정 키 lab.<이름>
using System;
using System.Collections.Generic;
using NowKit;

namespace PlayNow
{
    public static class Labs
    {
        static string T(string s) => I18n.T(s);

        public sealed class Lab { public string Id, Name, Desc, Warn; public bool Risky; }

        public static readonly Lab[] All =
        {
            new Lab { Id = "gamepower", Name = "🧪 " + "게임 중 최고 성능 전원", Desc = "PlayNow 에서 연 게임이 켜져 있는 동안만 얼티밋 · 고성능 전원, 끝나면 원래대로" },
            new Lab { Id = "focus", Name = "🧪 " + "게임 중 알림 끄기", Desc = "게임이 켜져 있는 동안 Windows 알림 배너를 끄고, 끝나면 원래대로", Risky = true },
            new Lab { Id = "speak", Name = "🧪 " + "고른 항목 읽어 주기", Desc = "홈 · 메뉴에서 고른 게임 · 메뉴 이름을 소리 내어 읽음 (Windows 음성)" },
            new Lab { Id = "rumble", Name = "🧪 " + "움직일 때 짧은 진동", Desc = "홈 · 메뉴에서 위아래 · 좌우로 움직일 때마다 컨트롤러가 살짝 떨림" },
            // ── 2차: Windows 설정을 잠시 바꾸는 것 (켤 때 경고 · 원래 값 저장 · 끝나면 그대로 복원) ──
            new Lab { Id = "mouseaccel", Name = "🧪 " + "게임 중 마우스 가속 끄기", Desc = "게임이 켜져 있는 동안 '포인터 정확도 향상'(마우스 가속)을 꺼서 패드 · 마우스 조준이 일정하게, 끝나면 원래대로", Risky = true,
                Warn = "바꾸는 것: Windows 마우스 설정의 '포인터 정확도 향상' (SPI_SETMOUSE · HKCU\\Control Panel\\Mouse 의 MouseSpeed · MouseThreshold1/2).\n생길 수 있는 문제: 게임이 켜져 있는 동안 바탕 화면에서도 마우스 느낌이 달라집니다. PlayNow 가 비정상 종료되면 다음 실행 때 원래대로 돌립니다.\n되돌리기: 끄면 저장해 둔 원래 값으로, 또는 실험실 › 모두 되돌리기." },
            new Lab { Id = "effects", Name = "🧪 " + "게임 중 투명 효과 · 창 애니메이션 끄기", Desc = "게임 동안 Windows 투명 효과와 창 애니메이션을 꺼서 GPU · 합성 부담을 줄임, 끝나면 원래대로", Risky = true,
                Warn = "바꾸는 것: HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize 의 EnableTransparency 와 창 최소화 · 최대화 애니메이션 (SPI_SETANIMATION).\n생길 수 있는 문제: 게임 동안 작업 표시줄 · 시작 메뉴가 불투명해지고 창이 애니메이션 없이 열립니다.\n되돌리기: 끄면 저장해 둔 원래 값으로, 또는 실험실 › 모두 되돌리기." },
            new Lab { Id = "awake", Name = "🧪 " + "게임 중 절전 · 화면 꺼짐 막기", Desc = "패드로만 하는 게임이나 스트리밍 중에 PC 가 잠들거나 화면이 꺼지지 않게 (게임이 끝나면 원래대로)" },
        };

        public const string Warning = "실험 기능은 불안정하거나 예고 없이 바뀌거나 빠질 수 있습니다. 문제가 생기면 끄세요.";

        /// <summary>켤 때 보여 줄 경고 (없으면 설명 + 일반 경고)</summary>
        public static string WarnText(Lab lb) => (lb.Warn != null ? T(lb.Warn) : T(lb.Desc)) + "\n\n" + T(Warning);

        public static bool On(string id) => Kit.GetBool("lab." + id, false);
        public static void Set(string id, bool on)
        {
            Kit.Set("lab." + id, on);
            // 끄면 바꿔 둔 Windows 설정을 바로 원래대로
            if (!on && (id == "mouseaccel" || id == "effects" || id == "awake")) { try { SysTweaks.RestoreAll(); } catch { } }
        }

        // ── 게임 중 최고 성능 전원 · 알림 끄기 (GameWatch 가 부름) ──
        static bool _powerByUs, _toastByUs;
        public static void GameStarted()
        {
            try { if (On("mouseaccel")) SysTweaks.MouseAccelOff(); } catch { }
            try { if (On("effects")) SysTweaks.EffectsOff(); } catch { }
            try { if (On("awake")) SysTweaks.Awake(true); } catch { }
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
            try { SysTweaks.RestoreAll(); } catch { }
            try { if (_powerByUs) { Tune.Set("power", false); _powerByUs = false; Kit.Log("실험실: 전원 원래대로"); } } catch { }
            try { if (_toastByUs) { WinSettings.Notifications = true; _toastByUs = false; Kit.Log("실험실: 알림 원래대로"); } } catch { }
        }

        /// <summary>실험실 › 모두 되돌리기: 바꿔 둔 Windows 설정을 모두 원래대로 + 시스템을 건드리는 실험 기능 끄기</summary>
        public static void RestoreAll()
        {
            GameEnded();
            foreach (var lb in All) if (lb.Risky || lb.Id == "gamepower" || lb.Id == "awake") Set(lb.Id, false);
            Kit.Log("실험실: 모두 되돌림");
        }

        /// <summary>시작할 때: 지난번에 게임 중 PlayNow 가 꺼졌다면 저장해 둔 원래 값으로</summary>
        public static void Recover() { try { if (SysTweaks.HasBackup) { SysTweaks.RestoreAll(); Kit.Log("실험실: 지난번 바꾼 설정을 원래대로 돌림"); } } catch { } }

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
