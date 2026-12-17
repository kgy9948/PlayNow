// 가이드 메뉴: 게임 위로 왼쪽에서 나오는 패널 (가이드 버튼 · Back + Start)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    public sealed class GuideForm : PadForm
    {
        static string T(string s) => I18n.T(s);
        readonly OptList _list = new OptList { RowH = 80 };
        IntPtr _prev; string _prevExe = "", _prevTitle = "";
        float _slide = 1;      // 1 = 숨음 → 0 = 다 나옴
        RectangleF _listArea;

        public GuideForm()
        {
            TopMost = true;
            Deactivate += (s, e) => BeginInvoke(new Action(async () =>
            {
                await Task.Delay(200);
                if (Visible && Form.ActiveForm == null && !Ui.Osk.Visible) HideGuide(false);
            }));
        }

        public void Open()
        {
            var fg = Mapper.Foreground();
            if (!fg.Ours && fg.Hwnd != IntPtr.Zero) { _prev = fg.Hwnd; _prevExe = fg.Exe; _prevTitle = WinTitle(fg.Hwnd); }
            else if (!Ui.HomeVisible) { _prev = IntPtr.Zero; _prevExe = ""; _prevTitle = ""; }
            var scr = PadForm.Scr;
            Restyle(scr.Height);
            int w = (int)Math.Min(scr.Width * 0.9f, St.P(640));
            Bounds = new Rectangle(scr.X, scr.Y, w, scr.Height);
            Build();
            _slide = 1;
            if (!Visible) Show();
            SystemCtl.Front(Handle); Activate();
            Hub.Push(this);   // 패드 입력은 항상 이 사이드 메뉴로 (홈이 뒤에 있어도)
            if (Hub.RumbleOn && !Compat.On) XInput.Rumble(0, 60, 14000);
        }

        static string WinTitle(IntPtr h) => SystemCtl.Windows().FirstOrDefault(x => x.H == h)?.Title ?? "";
        bool HasGame => _prev != IntPtr.Zero && SystemCtl.IsWindow(_prev) && _prevExe.Length > 0;

        void Build()
        {
            _list.Items = new List<Opt>
            {
                new Opt { Glyph = Style.IHome, Label = T("홈"), Run = () => { HideGuide(false); Ui.ShowHome(0); } },
                new Opt { Glyph = Style.IPlay, Label = T("게임으로 돌아가기"), Sub = _prevTitle, Show = () => HasGame, Run = () => HideGuide(true) },
                new Opt { Glyph = Style.IKeyboard, Label = T("화상 키보드"), Sub = T("Back + Y 로도 열고 닫습니다"), Run = () => { HideGuide(true); Ui.ShowKeyboard(); } },
                Menus.VolumeOpt(),
                Menus.BrightOpt(),
                new Opt { Glyph = Style.IDisplay, Label = T("해상도"), Value = () => Display.Current.W + "×" + Display.Current.H, Run = () => Menus.Resolution(this) },
                new Opt { Glyph = Style.IMouse, Label = T("이 게임 키 맵핑"), Sub = _prevExe, Show = () => HasGame, Run = () => Menus.Mapping(this, _prevExe) },
                new Opt { Glyph = Style.IMouse, Label = T("데스크톱 마우스 모드"), Value = () => Mapper.DesktopOn ? T("켜짐") : T("꺼짐"), Change = d => Mapper.DesktopOn = !Mapper.DesktopOn },
                new Opt { Glyph = Style.ITask, Label = T("열린 창"), Run = () => Menus.Windows(this, () => HideGuide(false)) },
                new Opt { Glyph = Style.ICamera, Label = T("스크린샷"), Sub = T("사진 › 스크린샷 폴더에 저장"), Run = Screenshot },
                new Opt { Glyph = Style.IClose, Label = T("게임 닫기"), Sub = _prevTitle, Danger = true, Show = () => HasGame, Run = CloseGame },
                new Opt { Glyph = Style.IRemote, Label = T("스트리밍 연결 끊기"), Sub = T("게임은 PC 에서 그대로"), Show = () => Hub.RemoteNow.Active, Run = () => Menus.Disconnect(this) },
                new Opt { Glyph = Style.IPower, Label = T("전원"), Run = () => Menus.Power(this) },
                new Opt { Glyph = Style.ISettings, Label = T("설정"), Run = () => { HideGuide(false); Ui.ShowHome(2); } },
                new Opt { Glyph = Style.IClose, Label = T("PlayNow 종료"), Sub = T("Windows 로 돌아가기"), Danger = true, Run = () => Ui.ExitToWindows(this) },
            };
            _list.Index = 0; _list.Fix();
        }

        public void HideGuide(bool backToGame)
        {
            if (!Visible) return;
            Hide();
            if (backToGame && HasGame) SystemCtl.Front(_prev);
        }

        void Screenshot()
        {
            HideGuide(true);
            Task.Delay(450).ContinueWith(_ =>
            {
                var s = new SendInputSink();
                s.Key(0x5B, true); s.Key(0x2C, true); s.Key(0x2C, false); s.Key(0x5B, false);   // Win + PrtScn
            });
        }

        void CloseGame()
        {
            Menus.Confirm(this, I18n.F("'{0}' 을(를) 닫을까요?", _prevTitle.Length > 0 ? _prevTitle : _prevExe), T("저장하지 않은 진행이 사라질 수 있습니다."), T("닫기"), () =>
            {
                var h = _prev; int pid = SystemCtl.PidOf(h);
                SystemCtl.Close(h);
                HideGuide(false);
                Task.Delay(4000).ContinueWith(_ => { if (SystemCtl.IsWindow(h)) Ui.Notify(T("게임이 닫히지 않았습니다. 가이드 › 열린 창에서 '강제로 끝내기'를 고르세요.")); });
                _prev = IntPtr.Zero;
            });
        }

        protected override void PadBase(Pad b, bool repeat)
        {
            if ((b == Pad.B || b == Pad.Start) && !repeat) { HideGuide(true); return; }
            if (b == Pad.Y && !repeat) { HideGuide(false); Ui.ShowHome(0); return; }
            _list.Pad(b);
        }
        protected override void ClickBase(Point p) { if (_listArea.Contains(p)) _list.Click(St, _listArea, p); }

        protected override bool AnimTick()
        {
            bool a = false;
            if (_slide > 0.001f) { _slide *= Pacer.Decay(0.42f); a = true; } else _slide = 0;
            if (_list.Animating) { _list.Tick(); a = true; }
            return a;
        }

        protected override void DrawBase(Graphics g)
        {
            var R = ClientRectangle;
            g.TranslateTransform(-_slide * R.Width, 0);
            using (var b = new SolidBrush(St.Bg2)) g.FillRectangle(b, R);
            using (var pen = new Pen(St.Line, St.P(2))) g.DrawLine(pen, R.Right - 1, 0, R.Right - 1, R.Height);
            float pad = St.P(36);
            // 머리: 로고 · 시계 · 배터리
            var lr = new RectangleF(pad, St.P(36), St.P(46), St.P(46));
            using (var p = Style.Round(lr, St.P(12))) using (var b = new LinearGradientBrush(lr, Color.FromArgb(0xFF, 0x5F, 0xA2), Color.FromArgb(0x7B, 0x3D, 0xFF), 45f)) g.FillPath(b, p);
            St.Icon(g, Style.IPlay, 22, Color.White, lr);
            St.Str(g, "PlayNow", St.F(30, true), St.Text, new RectangleF(lr.Right + St.P(16), lr.Y, St.P(260), lr.Height));
            var clock = DateTime.Now.ToString(I18n.En ? "h:mm tt" : "tt h:mm", System.Globalization.CultureInfo.GetCultureInfo(I18n.En ? "en-US" : "ko-KR"));
            St.Str(g, clock, St.F(28, true), St.Text, new RectangleF(R.Width - pad - St.P(220), lr.Y, St.P(220), lr.Height), Style.Right);
            // 상태 줄
            var info = new List<string>();
            info.Add(Hub.Pads == 0 ? T("컨트롤러 없음") : I18n.F("컨트롤러 {0} · {1}", Hub.Pads, Menus.BatteryText(Hub.Battery)));
            var bat = SystemCtl.Battery(); if (bat != null) info.Add("PC " + bat);
            if (Hub.RemoteNow.Active) info.Add(Hub.RemoteNow.Host);
            St.Str(g, string.Join("  ·  ", info), St.F(21), St.Sub, new RectangleF(pad, St.P(96), R.Width - pad * 2, St.P(36)));
            // 지금 앞에 있던 것
            float y = St.P(146);
            if (HasGame)
            {
                var card = new RectangleF(pad, y, R.Width - pad * 2, St.P(86));
                St.Fill(g, card, St.Surface, 14);
                St.Icon(g, Style.IGame, 34, St.Accent, new RectangleF(card.X + St.P(14), card.Y, St.P(56), card.Height));
                St.Str(g, T("지금"), St.F(19), St.Sub, new RectangleF(card.X + St.P(82), card.Y + St.P(10), card.Width - St.P(100), St.P(30)));
                St.Str(g, _prevTitle.Length > 0 ? _prevTitle : _prevExe, St.F(26, true), St.Text, new RectangleF(card.X + St.P(82), card.Y + St.P(38), card.Width - St.P(100), St.P(40)));
                y = card.Bottom + St.P(16);
            }
            _listArea = new RectangleF(pad, y, R.Width - pad * 2, R.Height - y - St.P(110));
            _list.Draw(g, St, _listArea, TopLayer == null);
            St.Hints(g, new RectangleF(pad, R.Height - St.P(84), R.Width - pad * 2, St.P(56)), ("A", T("선택")), ("Y", T("홈")), ("B", T("닫기")));
            g.ResetTransform();
        }
    }
}
