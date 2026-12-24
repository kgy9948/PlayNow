// 자체 VPN (P2P) 화면: 연결 코드 QR (패드 화면 · 설정 창), 홈 설정 › 원격 메뉴 줄
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using NowKit;
using PlayNow.P2p;

namespace PlayNow
{
    public static class P2pUi
    {
        static string T(string s) => I18n.T(s);
        static string OnOff(bool b) => b ? T("켜짐") : T("꺼짐");

        /// <summary>QR 그림 (흰 바탕 · 검은 칸, 둘레 4칸)</summary>
        public static Bitmap Qr(string text, int px)
        {
            using (var gen = new QRCoder.QRCodeGenerator())
            using (var data = gen.CreateQrCode(text, QRCoder.QRCodeGenerator.ECCLevel.M))
            {
                var m = data.ModuleMatrix; int n = m.Count;
                int cell = Math.Max(1, px / n); int size = cell * n;
                var bmp = new Bitmap(size, size);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (m[y][x]) g.FillRectangle(Brushes.Black, x * cell, y * cell, cell, cell);
                }
                return bmp;
            }
        }

        // ── 홈 설정 › 원격 ──
        public static List<Opt> Opts(PadForm h) => new List<Opt>
        {
            Opt.H(T("자체 VPN (P2P)")),
            new Opt { Glyph = Style.IGlobe, Label = T("밖에서 연결 (P2P 터널)"), Sub = T("포트를 열지 않고 인터넷 너머의 폰과 직접 연결 · 기본 꺼짐 · 켤 때 경고"), Value = () => OnOff(P2pHost.On), Change = d => Toggle(h), Run = () => Toggle(h) },
            new Opt { Glyph = Style.ILock, Label = T("연결 코드 · QR"), Sub = T("폰 카메라로 찍거나 CouchOn 앱의 '밖에서 연결' 에 입력"), Show = () => P2pHost.On, Run = () => h.PushLayer(new QrLayer()) },
            new Opt { Label = T("P2P 상태"), Sub = T("중계 · NAT · 연결된 기기 · A = 자세히"), Show = () => P2pHost.On, Value = P2pHost.StatusText, Run = () => Status(h) },
            new Opt { Glyph = Style.IRefresh, Label = T("새 연결 코드"), Sub = T("예전 코드를 가진 기기는 더 이상 연결하지 못함"), Show = () => P2pHost.On, Danger = true,
                Run = () => Menus.Confirm(h, T("새 연결 코드를 만들까요?"), T("지금 코드를 넣어 둔 폰은 새 코드를 다시 넣어야 밖에서 연결할 수 있습니다."), T("새 코드"), () => { P2pHost.NewCode(); h.PushLayer(new QrLayer()); }) },
        };

        static void Toggle(PadForm h)
        {
            if (P2pHost.On) Menus.Confirm(h, T("P2P 를 끌까요?"), T("밖에서 터널로 연결할 수 없게 되고, 중계에 남겨 둔 '내 PC 찾기' 알림을 지웁니다. 코드는 그대로 둡니다."), T("끄기"), () => P2pHost.Set(false), false);
            else Menus.Confirm(h, T("⚠ 밖에서 연결 (P2P) 을 켤까요?"), T(P2pHost.Warning) + "\n" + T(P2pHost.Limits), T("위험을 알고 켜기"), () => { P2pHost.Set(true); h.PushLayer(new QrLayer()); }, true);
        }

        static void Status(PadForm h)
        {
            var s = new Sheet(T("P2P 상태"), P2pHost.StatusText()) { W = 1100 };
            s.Add(T("중계 서버"), null, Style.IGlobe, P2pHost.Broker.Length > 0 ? P2pHost.Broker : T("연결 안 됨"));
            s.Add(T("이 PC 의 NAT"), null, Style.IInfo, NatText(P2pHost.Nat));
            var ts = P2pHost.TailscaleIp();
            s.Add("Tailscale", null, Style.IInfo, ts.Length > 0 ? ts : T("없음"));
            s.Add(T("UPnP 직접 연결"), null, Style.IInfo, P2pHost.UpnpNote());
            foreach (var t in P2pHost.Tunnels) s.Add(P2pHost.Describe(t), null, Style.IRemote);
            h.PushLayer(s);
        }
        public static string NatText(string nat) =>
            nat == "open" ? T("열림 (공인 IP)") : nat == "cone" ? T("콘 NAT (구멍 뚫기 잘 됨)") : nat == "symmetric" ? T("대칭 NAT (상대도 대칭이면 연결 안 됨)") : T("모름");

        /// <summary>QR + 코드 (패드 화면)</summary>
        public sealed class QrLayer : Layer
        {
            Bitmap _qr; string _code;
            public override void Draw(Graphics g, Rectangle r)
            {
                if (_code != P2pHost.CodeText) { _qr?.Dispose(); _qr = null; _code = P2pHost.CodeText; }
                if (_qr == null && _code.Length > 0) _qr = Qr(P2pHost.Link, 600);
                using (var b = new SolidBrush(St.Dim)) g.FillRectangle(b, r);
                float w = Math.Min(St.P(1240), r.Width - St.P(80)), hgt = Math.Min(St.P(700), r.Height - St.P(80));
                var box = new RectangleF(r.X + (r.Width - w) / 2, r.Y + (r.Height - hgt) / 2, w, hgt);
                St.Fill(g, box, St.Bg2, 20);
                St.Stroke(g, box, St.Line, 20, 1.5f);
                float q = Math.Min(hgt - St.P(150), St.P(520));
                var qr = new RectangleF(box.X + St.P(40), box.Y + St.P(40), q, q);
                if (_qr != null) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.FillRectangle(Brushes.White, RectangleF.Inflate(qr, St.P(14), St.P(14))); g.DrawImage(_qr, qr); }
                float tx = qr.Right + St.P(50), tw = box.Right - tx - St.P(36);
                St.Str(g, T("밖에서 연결 (P2P) 코드"), St.F(36, true), St.Text, new RectangleF(tx, box.Y + St.P(36), tw, St.P(60)));
                St.Str(g, _code.Length > 14 ? _code.Substring(0, 14) + "\n" + _code.Substring(15) : _code.Length > 0 ? _code : T("코드 없음"), St.F(40, true), St.Accent, new RectangleF(tx, box.Y + St.P(110), tw, St.P(130)));
                St.Str(g, T("폰의 CouchOn 앱: PC 길게 누르기 › 밖에서 연결 (P2P) › 연결 코드. 또는 폰 카메라로 QR 을 찍으면 CouchOn 이 열립니다.") + "\n\n" + T("코드는 짝지은 내 기기에만 주세요. 샜다면 '새 연결 코드' 로 바꾸세요."),
                    St.F(23), St.Sub, new RectangleF(tx, box.Y + St.P(260), tw, hgt - St.P(340)), Style.Wrap);
                St.Hints(g, new RectangleF(box.X, box.Bottom - St.P(70), box.Width - St.P(36), St.P(50)), ("B", T("뒤로")));
            }
            public override void Pad(Pad b, bool repeat) { if ((b == PlayNow.Pad.B || b == PlayNow.Pad.A) && !repeat) Close(); }
            public override void Click(Point p) => Close();
            public override void OnClosed() { _qr?.Dispose(); _qr = null; }
        }
    }
}
