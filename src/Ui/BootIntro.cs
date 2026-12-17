// 부팅 애니메이션: 홈을 처음 열 때 테마마다 다른 짧은 애니메이션 (약 2초, 클릭 · 키로 건너뜀)
//   PlayNow — 점이 커지며 고리 두 개가 퍼지고 재생 표시 · 이름
//   크로스 — 물결 띠가 화면을 가로질러 흐르고 이름 · 선
//   메트로 — 네모 칸이 하나씩 떨어져 자리 잡고 이름이 옆으로
//   하이브리드 — 두 조각이 양쪽에서 들어와 '딸깍' 맞물림
//   컴팩트 — 네모 표시가 돌며 바로 서고 가는 진행 줄
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    public sealed class BootIntro : Form
    {
        static bool _played;
        readonly Style St;
        readonly Timer _timer = new Timer { Interval = 15 };
        readonly DateTime _start = DateTime.Now;
        readonly float _dur;
        bool _ending;

        /// <summary>한 번만 (force = 미리 보기)</summary>
        public static void Play(bool force)
        {
            if (!force && (_played || !Style.BootAnim)) return;
            _played = true;
            try { new BootIntro().Show(); Sfx.Play("boot"); } catch { }
        }

        BootIntro()
        {
            var scr = Ui.HomeVisible ? Screen.FromControl(Ui.Home) : Screen.PrimaryScreen;
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; Bounds = scr.Bounds;
            TopMost = true; ShowInTaskbar = false; KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            St = new Style(scr.Bounds.Height / 1080f);
            BackColor = St.Bg1;
            _dur = St.Kind == "compact" ? 1.7f : 2.0f;
            _timer.Tick += (s, e) =>
            {
                // 프레임마다 최대 1/30초만 진행: 시작 중 화면이 바빠도 끝으로 건너뛰지 않고 잠깐 멈춤
                var now = DateTime.Now;
                if (_last != DateTime.MinValue) _t = Math.Min(1f, _t + (float)Math.Min((now - _last).TotalSeconds, 1 / 30.0) / _dur);
                _last = now;
                if (_t >= 1f) End(); Invalidate();
            };
            _timer.Start();
            Click += (s, e) => { if ((DateTime.Now - _start).TotalMilliseconds > 250) End(); };
            KeyDown += (s, e) => { if ((DateTime.Now - _start).TotalMilliseconds > 250) End(); };
        }

        float _t; DateTime _last = DateTime.MinValue;
        float T => _t;

        void End()
        {
            if (_ending) return; _ending = true;
            var fade = new Timer { Interval = 15 };
            fade.Tick += (s, e) => { Opacity = Math.Max(0, Opacity - 0.08); if (Opacity <= 0) { fade.Stop(); fade.Dispose(); _timer.Stop(); Close(); } };
            fade.Start();
        }

        protected override void Dispose(bool disposing) { if (disposing) _timer.Dispose(); base.Dispose(disposing); }

        float Seg(float a, float b) { float x = Math.Max(0, Math.Min(1, (T - a) / (b - a))); return 1 - (1 - x) * (1 - x) * (1 - x); }
        static float Back(float x) { const float s = 1.9f; x -= 1; return x * x * ((s + 1) * x + s) + 1; }
        static Color A(Color c, float a) => Color.FromArgb((int)(Math.Max(0, Math.Min(1, a)) * c.A), c);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Style.HQ(g);
            float w = ClientSize.Width, h = ClientSize.Height, cx = w / 2, cy = h / 2, u = Math.Min(w, h) / 10f;
            switch (St.Kind)
            {
                case "cross": Cross(g, w, h, cx, cy, u); break;
                case "metro": Metro(g, w, h, cx, cy, u); break;
                case "hybrid": Hybrid(g, w, h, cx, cy, u); break;
                case "compact": Compact(g, w, h, cx, cy, u); break;
                default: PlayNowAnim(g, w, h, cx, cy, u); break;
            }
        }

        void Word(Graphics g, float x, float y, float px, float a, Color c, StringAlignment align = StringAlignment.Center)
        {
            using (var f = new Font(St.Family, Math.Max(6, px), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(A(c, a)))
            using (var sf = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center })
                g.DrawString("PlayNow", f, b, new PointF(x, y), sf);
        }

        static void PlayMark(Graphics g, float cx, float cy, float s, Color c)
        {
            using (var b = new SolidBrush(c))
                g.FillPolygon(b, new[] { new PointF(cx - s * 0.35f, cy - s * 0.5f), new PointF(cx + s * 0.55f, cy), new PointF(cx - s * 0.35f, cy + s * 0.5f) });
        }

        void Bg(Graphics g, float w, float h)
        {
            using (var b = new LinearGradientBrush(new RectangleF(0, 0, w, h), St.Bg1, St.Bg2, 45f)) g.FillRectangle(b, 0, 0, w, h);
        }

        void PlayNowAnim(Graphics g, float w, float h, float cx, float cy, float u)
        {
            Bg(g, w, h);
            float dy = cy - u * 0.6f, grow = Back(Seg(0, 0.3f));
            for (int i = 0; i < 2; i++)
            {
                float k = Seg(0.18f + i * 0.12f, 0.7f + i * 0.1f);
                if (k <= 0) continue;
                float r = u * (1.1f + k * 3.2f);
                using (var p = new Pen(A(i == 0 ? Style.Brand : Style.Brand2, 1 - k), Math.Max(1, u * 0.12f * (1 - k))))
                    g.DrawEllipse(p, cx - r, dy - r, r * 2, r * 2);
            }
            if (grow > 0)
            {
                float r = u * 1.1f * grow;
                var rc = new RectangleF(cx - r, dy - r, r * 2, r * 2);
                if (r > 1) using (var b = new LinearGradientBrush(rc, Color.FromArgb(0xFF, 0x5F, 0xA2), Style.Brand2, 45f)) g.FillEllipse(b, rc);
                float m = Seg(0.3f, 0.5f);
                if (m > 0) PlayMark(g, cx + u * 0.08f, dy, u * 0.9f * Back(m), Color.White);
            }
            float a = Seg(0.45f, 0.75f);
            Word(g, cx, dy + u * 2.3f + (1 - a) * u * 0.5f, u * 0.85f, a, St.Text);
        }

        void Cross(Graphics g, float w, float h, float cx, float cy, float u)
        {
            Bg(g, w, h);
            float sweep = Seg(0, 0.6f);
            for (int i = 0; i < 3; i++)
            {
                var pts = new System.Collections.Generic.List<PointF>();
                float amp = u * (0.5f + i * 0.25f), ph = T * 6 + i * 1.3f, by = cy + u * (0.6f + i * 0.35f);
                for (float x = 0; x <= w * sweep; x += 10)
                    pts.Add(new PointF(x, by + (float)Math.Sin(x / w * Math.PI * 2 * (1 + i * 0.3) + ph) * amp));
                if (pts.Count > 1) using (var p = new Pen(Color.FromArgb((int)(255 * (0.18f + 0.12f * (2 - i))), 255, 255, 255), u * (0.05f + i * 0.03f))) g.DrawCurve(p, pts.ToArray());
            }
            Word(g, cx, cy - u * 0.4f, u * 1.0f, Seg(0.35f, 0.7f), St.Text);
            float line = Seg(0.5f, 0.85f);
            using (var b = new SolidBrush(A(St.Accent, 0.9f))) g.FillRectangle(b, cx - u * 3 * line, cy + u * 0.25f, u * 6 * line, Math.Max(2, u * 0.05f));
        }

        void Metro(Graphics g, float w, float h, float cx, float cy, float u)
        {
            using (var b = new SolidBrush(St.Bg1)) g.FillRectangle(b, 0, 0, w, h);
            float s = u * 0.62f, gap = u * 0.08f, gx = cx - u * 2.2f, gy = cy - s - gap / 2, slide = Seg(0.6f, 0.85f);
            Color[] cols = { St.Accent, St.Accent2, A(St.Accent, 0.7f), St.Accent2, St.Accent, A(St.Accent2, 0.7f) };
            for (int i = 0; i < 6; i++)
            {
                float k = Seg(0.05f + i * 0.07f, 0.25f + i * 0.07f);
                if (k <= 0) continue;
                float x = gx + (i % 3) * (s + gap) - slide * u * 0.6f, y = gy + (i / 3) * (s + gap) - (1 - k) * u * 0.8f;
                using (var b = new SolidBrush(A(cols[i], k))) g.FillRectangle(b, x, y, s, s);
            }
            Word(g, gx + 3 * (s + gap) + u * 0.2f - slide * u * 0.6f, cy, u * 0.9f, slide, St.Text, StringAlignment.Near);
        }

        void Hybrid(Graphics g, float w, float h, float cx, float cy, float u)
        {
            using (var b = new SolidBrush(St.Bg1)) g.FillRectangle(b, 0, 0, w, h);
            float k = Seg(0.05f, 0.42f), bw = u * 0.9f, bh = u * 2.4f, gap = u * 0.06f, off = (1 - k) * (w / 2), top = cy - bh / 2 - u * 0.4f;
            using (var p = Style.Round(new RectangleF(cx - gap - bw - off, top, bw, bh), bw / 2)) using (var b = new SolidBrush(St.Accent)) g.FillPath(b, p);
            using (var p = Style.Round(new RectangleF(cx + gap + off, top, bw, bh), bw / 2)) using (var b = new SolidBrush(St.Accent2)) g.FillPath(b, p);
            float f = Seg(0.42f, 0.62f);
            if (f > 0 && f < 1) { float r = u * (1.2f + f * 2); using (var p = new Pen(A(St.Focus, 1 - f), u * 0.08f)) g.DrawEllipse(p, cx - r, cy - u * 0.4f - r, r * 2, r * 2); }
            Word(g, cx, top + bh + u * 0.6f, u * 0.7f, Seg(0.5f, 0.8f), St.Text);
        }

        void Compact(Graphics g, float w, float h, float cx, float cy, float u)
        {
            using (var b = new SolidBrush(St.Bg1)) g.FillRectangle(b, 0, 0, w, h);
            float pulse = 0.5f + 0.5f * (float)Math.Sin(T * Math.PI * 3);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(cx - u * 3.5f, cy - u * 4, u * 7, u * 7);
                using (var pb = new PathGradientBrush(path) { CenterColor = A(St.Accent, 0.1f + 0.1f * pulse), SurroundColors = new[] { Color.FromArgb(0, St.Accent) } }) g.FillPath(pb, path);
            }
            float k = Seg(0, 0.45f), s = u * 0.7f * (0.6f + 0.4f * k);
            var st = g.Save();
            g.TranslateTransform(cx, cy - u * 0.5f); g.RotateTransform(135 * (1 - k));
            using (var p = Style.Round(new RectangleF(-s, -s, s * 2, s * 2), u * 0.18f)) using (var b = new SolidBrush(A(St.Accent, Math.Max(0.2f, k)))) g.FillPath(b, p);
            g.Restore(st);
            if (k > 0.6f) PlayMark(g, cx + u * 0.06f, cy - u * 0.5f, u * 0.6f, A(Color.White, (k - 0.6f) / 0.4f));
            float lw = u * 3, lp = Seg(0.15f, 0.95f), ly = cy + u * 1.1f, lh = Math.Max(2, u * 0.03f);
            using (var b = new SolidBrush(A(St.Sub, 0.3f))) g.FillRectangle(b, cx - lw / 2, ly, lw, lh);
            using (var b = new SolidBrush(St.Accent)) g.FillRectangle(b, cx - lw / 2, ly, lw * lp, lh);
            Word(g, cx, cy + u * 1.9f, u * 0.45f, Seg(0.3f, 0.6f), St.Sub);
        }
    }
}
