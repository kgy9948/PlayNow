// 패드로 다루는 화면의 바탕: 직접 그리기 · 위에 얹는 층(목록 고르기 · 확인 · 알림) · 키보드/마우스로도 조작
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    /// <summary>설정 한 줄: 값(◀ ▶ 로 바꿈) · 막대(0..100) · 실행(A)</summary>
    public sealed class Opt
    {
        public string Glyph, Label, Sub;
        public Func<string> Value;
        public Func<int> Level;
        public Action<int> Change;
        public Action Run;
        public Func<bool> Show;
        public bool Header, Danger;
        public object Tag;
        public static Opt H(string label) => new Opt { Label = label, Header = true };
        public bool Visible => Show == null || Cached(ref _show, Show);

        // 값 · 막대 · 보이기는 그리는 프레임마다 묻지 않고 잠깐 (0.4초) 기억 — 해상도 목록 · 밝기 · 레지스트리를
        // 프레임마다 읽으면 설정 화면 한 프레임이 수십 ms. 무엇이든 바꾸면 (Gen) 바로 다시 읽음.
        public static int Gen;
        sealed class Memo<T> { public T V; public int Gen, At; }
        Memo<bool> _show; Memo<string> _val; Memo<int> _lvl;
        static T Cached<T>(ref Memo<T> m, Func<T> f)
        {
            int now = Environment.TickCount;
            if (m == null || m.Gen != Gen || now - m.At > 400) m = new Memo<T> { V = f(), Gen = Gen, At = now };
            return m.V;
        }
        public string ValueNow() => Value == null ? null : Cached(ref _val, Value);
        public int LevelNow() => Cached(ref _lvl, Level);
        public bool Focusable => !Header && (Run != null || Change != null);
    }

    /// <summary>세로 목록 (가이드 · 설정 · 고르기 공용)</summary>
    public sealed class OptList
    {
        public List<Opt> Items = new List<Opt>();
        public int Index;
        float _scroll, _scrollTo;
        public float RowH = 84, HeadH = 58;
        public bool Compact;
        public Action OnMove;

        List<Opt> Vis => Items.Where(o => o.Visible).ToList();
        public Opt Current { get { var v = Vis; return Index >= 0 && Index < v.Count ? v[Index] : null; } }

        public void Fix()
        {
            var v = Vis; if (v.Count == 0) { Index = 0; return; }
            Index = Math.Max(0, Math.Min(v.Count - 1, Index));
            if (!v[Index].Focusable) { int i = v.FindIndex(Index, o => o.Focusable); if (i < 0) i = v.FindLastIndex(o => o.Focusable); Index = Math.Max(0, i); }
        }

        /// <summary>처리했으면 true</summary>
        public bool Pad(Pad b)
        {
            var v = Vis; if (v.Count == 0) return false;
            Fix();
            switch (b)
            {
                case PlayNow.Pad.Up: { int i = v.FindLastIndex(Math.Max(0, Index - 1), Math.Max(0, Index), o => o.Focusable); if (i >= 0 && i < Index) { Index = i; OnMove?.Invoke(); return true; } return false; }
                case PlayNow.Pad.Down: { int i = Index + 1 < v.Count ? v.FindIndex(Index + 1, o => o.Focusable) : -1; if (i >= 0) { Index = i; OnMove?.Invoke(); return true; } return false; }
                case PlayNow.Pad.Left: if (v[Index].Change != null) { v[Index].Change(-1); Opt.Gen++; return true; } return false;
                case PlayNow.Pad.Right: if (v[Index].Change != null) { v[Index].Change(1); Opt.Gen++; return true; } return false;
                case PlayNow.Pad.A:
                    if (v[Index].Run != null) { v[Index].Run(); Opt.Gen++; return true; }
                    if (v[Index].Change != null) { v[Index].Change(1); Opt.Gen++; return true; }
                    return false;
            }
            return false;
        }

        public bool Animating => Math.Abs(_scroll - _scrollTo) > 0.5f;
        public void Tick() { _scroll += (_scrollTo - _scroll) * Pacer.Ease(0.45f); if (!Animating) _scroll = _scrollTo; }

        /// <summary>마우스 클릭: 그 줄을 고르고 실행</summary>
        public bool Click(Style st, RectangleF area, Point p)
        {
            var v = Vis; float y = area.Y - _scroll;
            for (int i = 0; i < v.Count; i++)
            {
                float h = st.P(v[i].Header ? HeadH : RowH);
                if (v[i].Focusable && p.Y >= y && p.Y < y + h && p.X >= area.X && p.X < area.Right)
                {
                    Index = i;
                    if (v[i].Change != null && v[i].Run == null) v[i].Change(p.X > area.X + area.Width * 0.75f ? 1 : p.X > area.X + area.Width * 0.5f ? -1 : 1);
                    else v[i].Run?.Invoke();
                    Opt.Gen++;
                    return true;
                }
                y += h;
            }
            return false;
        }

        /// <summary>The row of the given item as last drawn (with the scroll); null when it is out of view</summary>
        public RectangleF? RowRect(Style st, RectangleF area, int idx)
        {
            var v = Vis; float y = area.Y - _scroll;
            for (int i = 0; i < v.Count; i++)
            {
                float h = st.P(v[i].Header ? HeadH : RowH);
                if (i == idx)
                {
                    var r = new RectangleF(area.X, y + st.P(4), area.Width, h - st.P(8));
                    return r.Bottom < area.Y || r.Y > area.Bottom ? (RectangleF?)null : r;
                }
                y += h;
            }
            return null;
        }

        public void Draw(Graphics g, Style st, RectangleF area, bool focused)
        {
            var v = Vis; Fix();
            // 고른 줄이 보이도록 스크롤
            float y0 = 0, total = 0;
            for (int i = 0; i < v.Count; i++) { float h = st.P(v[i].Header ? HeadH : RowH); if (i == Index) y0 = total; total += h; }
            float rowH = st.P(RowH);
            if (y0 - _scrollTo < rowH * 0.5f) _scrollTo = Math.Max(0, y0 - rowH * 1.2f);
            if (y0 + rowH - _scrollTo > area.Height - rowH * 0.5f) _scrollTo = Math.Min(Math.Max(0, total - area.Height), y0 + rowH * 2.2f - area.Height);
            if (total <= area.Height) _scrollTo = 0;

            var st0 = g.Save();
            g.SetClip(RectangleF.Inflate(area, st.P(14), 0));
            float y = area.Y - _scroll;
            for (int i = 0; i < v.Count; i++)
            {
                var o = v[i];
                float h = st.P(o.Header ? HeadH : RowH);
                if (y + h < area.Y - 10 || y > area.Bottom + 10) { y += h; continue; }
                if (o.Header)
                {
                    st.Str(g, o.Label, st.F(22, true), st.Sub, new RectangleF(area.X + st.P(8), y + st.P(14), area.Width, h - st.P(14)));
                    y += h; continue;
                }
                var r = new RectangleF(area.X, y + st.P(4), area.Width, h - st.P(8));
                bool sel = focused && i == Index;
                st.Fill(g, r, sel ? st.Surface2 : st.Surface, 12);
                if (sel) st.FocusRing(g, r, 12);
                float x = r.X + st.P(22);
                if (!string.IsNullOrEmpty(o.Glyph)) { st.Icon(g, o.Glyph, 30, o.Danger ? Color.FromArgb(0xE5, 0x4B, 0x4B) : sel ? st.Accent : st.Text, new RectangleF(x - st.P(4), r.Y, st.P(44), r.Height)); x += st.P(56); }
                string val = o.ValueNow();
                float valW = 0;
                if (o.Level != null)
                {
                    int lv = Math.Max(0, Math.Min(100, o.LevelNow()));
                    string vt = val ?? lv.ToString();
                    var vf = st.F(24, true);
                    // "100%" 이 잘리지 않게: 실제로 그리는 방식(Right 정렬, 여백 포함)으로 잼
                    float tw = Math.Max(st.P(72), g.MeasureString(vt, vf, 4000, Style.Right).Width + st.P(8));
                    valW = st.P(200) + tw;
                    var bar = new RectangleF(r.Right - st.P(24) - valW, r.Y + r.Height / 2 - st.P(5), valW - tw - st.P(8), st.P(10));
                    st.Fill(g, bar, st.Line, 5);
                    if (lv > 0) st.Fill(g, new RectangleF(bar.X, bar.Y, bar.Width * lv / 100f, bar.Height), st.Accent, 5);
                    st.Str(g, vt, vf, st.Text, new RectangleF(bar.Right + st.P(8), r.Y, tw, r.Height), Style.Right);
                }
                else if (!string.IsNullOrEmpty(val))
                {
                    var f = st.F(24);
                    valW = Math.Min(r.Width * 0.5f, st.Measure(g, val, f) + st.P(o.Change != null ? 80 : 30));
                    var vr = new RectangleF(r.Right - st.P(24) - valW, r.Y, valW, r.Height);
                    if (o.Change != null)
                    {
                        st.Icon(g, Style.ILeft, 18, sel ? st.Text : st.Sub, new RectangleF(vr.X, r.Y, st.P(26), r.Height));
                        st.Icon(g, Style.IRight, 18, sel ? st.Text : st.Sub, new RectangleF(vr.Right - st.P(26), r.Y, st.P(26), r.Height));
                        st.Str(g, val, f, st.Text, new RectangleF(vr.X + st.P(28), r.Y, vr.Width - st.P(56), r.Height), Style.Center);
                    }
                    else st.Str(g, val, f, st.Sub, vr, Style.Right);
                }
                else if (o.Run != null) st.Icon(g, Style.IRight, 20, st.Sub, new RectangleF(r.Right - st.P(54), r.Y, st.P(30), r.Height));
                var tr = new RectangleF(x, r.Y, r.Right - x - valW - st.P(40), r.Height);
                if (!string.IsNullOrEmpty(o.Sub) && !Compact)
                {
                    st.Str(g, o.Label, st.F(27, sel), o.Danger ? Color.FromArgb(0xE5, 0x4B, 0x4B) : st.Text, new RectangleF(tr.X, r.Y + r.Height * 0.12f, tr.Width, r.Height * 0.46f));
                    st.Str(g, o.Sub, st.F(20), st.Sub, new RectangleF(tr.X, r.Y + r.Height * 0.52f, tr.Width, r.Height * 0.38f));
                }
                else st.Str(g, o.Label, st.F(27, sel), o.Danger ? Color.FromArgb(0xE5, 0x4B, 0x4B) : st.Text, tr);
                y += h;
            }
            g.Restore(st0);
        }
    }

    /// <summary>화면 위에 얹는 층</summary>
    public abstract class Layer
    {
        public PadForm Host;
        public Style St => Host.St;
        public abstract void Draw(Graphics g, Rectangle r);
        public abstract void Pad(Pad b, bool repeat);
        public virtual bool Animating => false;
        public virtual void Tick() { }
        public virtual void Click(Point p) { }
        public virtual void OnClosed() { }
        public void Close() => Host.PopLayer(this);
        public void Redraw() => Host.Invalidate();
    }

    /// <summary>가운데 창 + 목록 (고르기 · 확인 · 하위 메뉴)</summary>
    public class Sheet : Layer
    {
        public string Title, Desc;
        public readonly OptList List = new OptList();
        public float W = 820;
        public Action OnBack;
        RectangleF _listArea;

        public Sheet(string title, string desc = null) { Title = title; Desc = desc; }

        public Sheet Add(string label, Action run, string glyph = null, string sub = null, bool danger = false)
        {
            List.Items.Add(new Opt { Label = label, Run = () => { Close(); run?.Invoke(); }, Glyph = glyph, Sub = sub, Danger = danger });
            return this;
        }
        /// <summary>하위 메뉴를 여는 줄 (이 창은 열어 둠 → B 로 돌아옴)</summary>
        public Sheet Sub(string label, Action run, string glyph = null, string sub = null)
        {
            List.Items.Add(new Opt { Label = label, Run = run, Glyph = glyph, Sub = sub });
            return this;
        }
        /// <summary>닫지 않고 실행하는 줄</summary>
        public Sheet Keep(Opt o) { List.Items.Add(o); return this; }

        public override void Draw(Graphics g, Rectangle r)
        {
            using (var b = new SolidBrush(St.Dim)) g.FillRectangle(b, r);
            int rows = List.Items.Count(o => o.Visible);
            float listH = Math.Min(St.P(List.RowH) * Math.Max(1, rows) + St.P(8), r.Height * 0.62f);
            float descH = string.IsNullOrEmpty(Desc) ? 0 : St.P(Desc.Length > 60 ? 96 : 56);
            float w = Math.Min(St.P(W), r.Width - St.P(80)), h = St.P(110) + descH + listH + St.P(90);
            var box = new RectangleF(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
            St.Fill(g, box, St.Bg2, 20);
            St.Stroke(g, box, St.Line, 20, 1.5f);
            St.Str(g, Title, St.F(36, true), St.Text, new RectangleF(box.X + St.P(36), box.Y + St.P(26), box.Width - St.P(72), St.P(60)));
            if (descH > 0) St.Str(g, Desc, St.F(23), St.Sub, new RectangleF(box.X + St.P(36), box.Y + St.P(92), box.Width - St.P(72), descH), Style.Wrap);
            _listArea = new RectangleF(box.X + St.P(30), box.Y + St.P(100) + descH, box.Width - St.P(60), listH);
            List.Draw(g, St, _listArea, true);
            St.Hints(g, new RectangleF(box.X, box.Bottom - St.P(70), box.Width - St.P(36), St.P(50)), ("A", I18n.T("선택")), ("B", I18n.T("뒤로")));
        }
        public override void Pad(Pad b, bool repeat)
        {
            if (b == PlayNow.Pad.B) { if (repeat) return; Close(); OnBack?.Invoke(); return; }
            if (List.Pad(b)) Redraw();
        }
        public override void Click(Point p) { if (_listArea.Contains(p)) { List.Click(St, _listArea, p); Redraw(); } else { Close(); OnBack?.Invoke(); } }
        public override bool Animating => List.Animating;
        public override void Tick() => List.Tick();
    }

    public abstract class PadForm : Form, IPadTarget
    {
        /// <summary>그릴 화면 (사이트용 화면 찍기에서는 1920×1080 고정)</summary>
        public static Rectangle? ShotScreen;
        public static Rectangle Scr => ShotScreen ?? WinMode.Monitor();
        public Style St;
        readonly List<Layer> _layers = new List<Layer>();
        readonly Action _frame;
        string _toast; DateTime _toastUntil;
        protected bool Captures = true;

        protected PadForm()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Text = "CouchOn";
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            // 화면 주사율에 맞춘 프레임 (Pacer): 움직이는 게 있을 때만 다시 그림
            _frame = () => { if (!Visible || IsDisposed) return; bool anim = AnimTick(); foreach (var l in _layers.ToList()) { if (l.Animating) { l.Tick(); anim = true; } } if (anim || _toast != null) { Invalidate(); Update(); Pacer.Count(); } if (_toast != null && DateTime.Now > _toastUntil) _toast = null; };
            Pacer.Frame += _frame;
            HandleDestroyed += (s, e) => { if (RecreatingHandle) return; Pacer.Frame -= _frame; };
            St = new Style(1);
            BackColor = St.Bg1;   // 아직 안 그린 곳도 흰색이 아니라 배경색
        }

        // ── 흰 화면 깜빡임 막기: 보일 때마다 DWM 으로 숨긴 채(cloak) 한 번 다 그린 다음 보여 줌 ──
        [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
        void Cloak(bool on) { try { int v = on ? 1 : 0; DwmSetWindowAttribute(Handle, 13 /* DWMWA_CLOAK */, ref v, 4); } catch { } }

        protected override void SetVisibleCore(bool value)
        {
            if (!value || Visible || IsDisposed) { base.SetVisibleCore(value); return; }
            BackColor = St.Bg1;
            Cloak(true);                 // Handle 을 여기서 만들기도 함
            base.SetVisibleCore(true);
            try { Update(); } catch { }  // 숨긴 채로 첫 화면을 그림
            var t = new Timer { Interval = 15 };   // 그린 결과가 화면에 올라간 뒤 보이기
            t.Tick += (s, e) => { t.Stop(); t.Dispose(); if (!IsDisposed && IsHandleCreated) Cloak(false); };
            t.Start();
        }

        /// <summary>화면 크기가 정해지면 모양을 다시 만든다</summary>
        protected void Restyle(float h) { St = new Style(h / 1080f * (ShotScreen == null ? Display.UiScale() : 1f)); }

        public void PushLayer(Layer l) { l.Host = this; _layers.Add(l); Invalidate(); }
        public void PopLayer(Layer l) { if (_layers.Remove(l)) l.OnClosed(); Invalidate(); }
        public Layer TopLayer => _layers.Count > 0 ? _layers[_layers.Count - 1] : null;
        public void ClearLayers() { foreach (var l in _layers.ToList()) PopLayer(l); }

        public void Toast(string s, int ms = 2600) { _toast = s; _toastUntil = DateTime.Now.AddMilliseconds(ms); Invalidate(); }

        protected abstract void DrawBase(Graphics g);
        protected abstract void PadBase(Pad b, bool repeat);
        /// <summary>지금 고른 것의 이름 (실험실 › 읽어 주기)</summary>
        protected virtual string FocusLabel() => null;
        /// <summary>움직이는 중이면 true (계속 다시 그림)</summary>
        protected virtual bool AnimTick() => false;
        protected virtual void ClickBase(Point p) { }

        public void OnPad(Pad b, bool repeat)
        {
            if (!Visible) return;
            Sfx.Pad(b, repeat);
            Labs.Moved(b, repeat);
            var top = TopLayer;
            if (top != null) top.Pad(b, repeat); else PadBase(b, repeat);
            Labs.Speak(top is Sheet sh ? sh.List.Current?.Label : FocusLabel());
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Style.HQ(g);
            DrawBase(g);
            foreach (var l in _layers.ToList()) l.Draw(g, ClientRectangle);
            if (_toast != null)
            {
                var f = St.F(26);
                float w = Math.Min(ClientSize.Width - St.P(80), St.Measure(g, _toast, f) + St.P(80));
                var r = new RectangleF((ClientSize.Width - w) / 2, ClientSize.Height - St.P(190), w, St.P(70));
                St.Fill(g, r, St.Dark ? Color.FromArgb(240, 40, 46, 58) : Color.FromArgb(245, 30, 34, 42), 35);
                St.Str(g, _toast, f, Color.White, r, Style.Center);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Captures) return;
            if (Visible) Hub.Push(this); else { Hub.Pop(this); ClearLayers(); }
        }

        // 키보드 · 리모컨 · 마우스로도
        protected override bool ProcessCmdKey(ref Message msg, System.Windows.Forms.Keys k)
        {
            Pad p = Pad.None;
            switch (k)
            {
                case System.Windows.Forms.Keys.Up: p = Pad.Up; break; case System.Windows.Forms.Keys.Down: p = Pad.Down; break;
                case System.Windows.Forms.Keys.Left: p = Pad.Left; break; case System.Windows.Forms.Keys.Right: p = Pad.Right; break;
                case System.Windows.Forms.Keys.Enter: case System.Windows.Forms.Keys.Space: p = Pad.A; break;
                case System.Windows.Forms.Keys.Escape: case System.Windows.Forms.Keys.Back: case System.Windows.Forms.Keys.BrowserBack: p = Pad.B; break;
                case System.Windows.Forms.Keys.PageUp: case System.Windows.Forms.Keys.Q: p = Pad.LB; break;
                case System.Windows.Forms.Keys.PageDown: case System.Windows.Forms.Keys.E: p = Pad.RB; break;
                case System.Windows.Forms.Keys.X: p = Pad.X; break; case System.Windows.Forms.Keys.Y: p = Pad.Y; break;
                case System.Windows.Forms.Keys.Tab: p = Pad.Start; break;
            }
            if (p != Pad.None) { OnPad(p, false); return true; }
            return base.ProcessCmdKey(ref msg, k);
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Right) { OnPad(Pad.B, false); return; }
            var top = TopLayer;
            if (top != null) top.Click(e.Location); else ClickBase(e.Location);
            Invalidate();
        }

        protected override void Dispose(bool disposing) { if (disposing) Pacer.Frame -= _frame; base.Dispose(disposing); }
    }
}
