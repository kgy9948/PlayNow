// 게임패드 화상 키보드: 앞 창의 포커스를 뺏지 않고 아래에 떠서 글자를 보낸다 (한글 두벌식 조합 · 영어 · 기호)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using NowKit;

namespace PlayNow
{
    /// <summary>글자를 받을 곳: 앞 창(SendInput) 또는 PlayNow 안의 입력 칸</summary>
    public interface ITextSink
    {
        void Type(string s);
        void Backspace(int n);
        void Key(ushort vk);   // 방향키 · Enter
    }

    public sealed class SendSink : ITextSink
    {
        readonly ISink _s = new SendInputSink();
        public void Type(string s) { if (!string.IsNullOrEmpty(s)) _s.Text(s); }
        public void Backspace(int n) { for (int i = 0; i < n; i++) { _s.Key(0x08, true); _s.Key(0x08, false); } }
        public void Key(ushort vk) { _s.Key(vk, true); _s.Key(vk, false); }
    }

    /// <summary>시험 · 입력 칸용: 글자를 모아 둠</summary>
    public sealed class BufferSink : ITextSink
    {
        public readonly StringBuilder Text = new StringBuilder();
        public Action Enter, Changed;
        public void Type(string s) { Text.Append(s); Changed?.Invoke(); }
        public void Backspace(int n) { Text.Length = Math.Max(0, Text.Length - n); Changed?.Invoke(); }
        public void Key(ushort vk) { if (vk == 0x0D) Enter?.Invoke(); }
    }

    /// <summary>한글 두벌식 조합: 지금 조합 중인 글자를 지우고 새로 쓰는 방식 (앱의 IME 와 상관없이 동작)</summary>
    public sealed class Hangul
    {
        const string CHO = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ", JUNG = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ", JONG = "\0ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ";
        static readonly Dictionary<string, char> V2 = new Dictionary<string, char> { ["ㅗㅏ"] = 'ㅘ', ["ㅗㅐ"] = 'ㅙ', ["ㅗㅣ"] = 'ㅚ', ["ㅜㅓ"] = 'ㅝ', ["ㅜㅔ"] = 'ㅞ', ["ㅜㅣ"] = 'ㅟ', ["ㅡㅣ"] = 'ㅢ' };
        static readonly Dictionary<string, char> C2 = new Dictionary<string, char> { ["ㄱㅅ"] = 'ㄳ', ["ㄴㅈ"] = 'ㄵ', ["ㄴㅎ"] = 'ㄶ', ["ㄹㄱ"] = 'ㄺ', ["ㄹㅁ"] = 'ㄻ', ["ㄹㅂ"] = 'ㄼ', ["ㄹㅅ"] = 'ㄽ', ["ㄹㅌ"] = 'ㄾ', ["ㄹㅍ"] = 'ㄿ', ["ㄹㅎ"] = 'ㅀ', ["ㅂㅅ"] = 'ㅄ' };
        char _cho, _jung, _jong;   // '\0' = 없음
        readonly ITextSink _out;
        int _shown;   // 지금 화면에 쓴 조합 글자 수 (0 또는 1)

        public Hangul(ITextSink o) { _out = o; }
        public static bool IsConsonant(char c) => CHO.IndexOf(c) >= 0 || "ㄳㄵㄶㄺㄻㄼㄽㄾㄿㅀㅄ".IndexOf(c) >= 0;
        public static bool IsVowel(char c) => JUNG.IndexOf(c) >= 0;
        public bool Composing => _cho != 0 || _jung != 0;

        string Cur()
        {
            if (_cho != 0 && _jung != 0)
                return ((char)(0xAC00 + (CHO.IndexOf(_cho) * 21 + JUNG.IndexOf(_jung)) * 28 + Math.Max(0, JONG.IndexOf(_jong == 0 ? '\0' : _jong)))).ToString();
            if (_cho != 0) return _cho.ToString();
            if (_jung != 0) return _jung.ToString();
            return "";
        }
        void Show(string commit)
        {
            _out.Backspace(_shown);
            var c = Cur();
            _out.Type(commit + c);
            _shown = c.Length;
        }
        /// <summary>조합을 끝냄 (이미 쓰여 있으므로 지우지 않음)</summary>
        public void Commit() { _cho = _jung = _jong = '\0'; _shown = 0; }

        public void Input(char j)
        {
            if (IsVowel(j))
            {
                if (_jong != 0)
                {
                    // 받침이 다음 글자의 첫소리로 (겹받침이면 뒤쪽만)
                    char move = _jong; char keep = '\0';
                    foreach (var kv in C2) if (kv.Value == _jong) { keep = kv.Key[0]; move = kv.Key[1]; }
                    _jong = keep; string prev = Cur();
                    _out.Backspace(_shown); _out.Type(prev); _shown = 0;
                    _cho = move; _jung = j; _jong = '\0'; Show("");
                    return;
                }
                if (_jung != 0)
                {
                    if (V2.TryGetValue(_jung.ToString() + j, out var v)) { _jung = v; Show(""); return; }
                    Commit(); _jung = j; Show(""); return;
                }
                _jung = j; Show(""); return;   // 첫소리만 있거나 비었음
            }
            // 자음
            if (_cho != 0 && _jung != 0)
            {
                if (_jong == 0 && JONG.IndexOf(j) > 0) { _jong = j; Show(""); return; }
                if (_jong != 0 && C2.TryGetValue(_jong.ToString() + j, out var c)) { _jong = c; Show(""); return; }
            }
            Commit(); _cho = CHO.IndexOf(j) >= 0 ? j : '\0';
            if (_cho == 0) { _out.Type(j.ToString()); return; }
            Show("");
        }

        /// <summary>지우기: 조합 중이면 마지막 낱자만, 아니면 진짜 지우기</summary>
        public void Back()
        {
            if (!Composing) { _out.Backspace(1); return; }
            if (_jong != 0) { char keep = '\0'; foreach (var kv in C2) if (kv.Value == _jong) keep = kv.Key[0]; _jong = keep; }
            else if (_jung != 0 && _cho != 0) { char keep = '\0'; foreach (var kv in V2) if (kv.Value == _jung) keep = kv.Key[0]; _jung = keep; }
            else { _cho = '\0'; _jung = '\0'; }
            if (!Composing) { _out.Backspace(_shown); _shown = 0; return; }
            Show("");
        }
    }

    public sealed class OskForm : PadForm
    {
        sealed class K { public string Text, Shift, Act; public float W = 1; public RectangleF R; }
        readonly List<List<K>> _rows = new List<List<K>>();
        int _r = 1, _c = 0;
        string _lang = "ko", _page = "abc";   // abc · sym
        int _shift;                            // 0 끔 · 1 한 번 · 2 고정
        ITextSink _sink = new SendSink();
        Hangul _han;
        public Action Closed;
        public bool Internal { get; private set; }

        public OskForm()
        {
            TopMost = true;
            _lang = Kit.Get("osk.lang", I18n.En ? "en" : "ko");
            _han = new Hangul(_sink);
            Build();
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x8 | 0x80; return p; } }   // 활성화 안 함 · 맨 위 · 작업 표시줄에 없음
        protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } base.WndProc(ref m); }   // 눌러도 포커스 가져오지 않음

        /// <summary>앞 창에 보내기 (sink = null) 또는 PlayNow 입력 칸에</summary>
        public void Open(ITextSink sink = null)
        {
            Internal = sink != null;
            _sink = sink ?? new SendSink(); _han = new Hangul(_sink);
            Place();
            if (!Visible) Show();
            Invalidate();
        }

        // ── 모양: 투명도 · 위치 · 크기 · 너비 · 높이 (설정 › 키보드, 또는 키보드에서 RS · 위쪽 막대 끌기) ──
        public static int OpacityPct { get => Clamp((int)Kit.GetNum("osk.opacity", 100), 30, 100); set => Kit.Set("osk.opacity", Clamp(value, 30, 100)); }
        public static int SizePct { get => Clamp((int)Kit.GetNum("osk.size", 100), 60, 150); set => Kit.Set("osk.size", Clamp(value, 60, 150)); }
        public static int WidthPct { get => Clamp((int)Kit.GetNum("osk.width", 100), 40, 100); set => Kit.Set("osk.width", Clamp(value, 40, 100)); }
        public static int HeightPct { get => Clamp((int)Kit.GetNum("osk.height", 100), 60, 160); set => Kit.Set("osk.height", Clamp(value, 60, 160)); }
        public static readonly string[] Positions = { "bottom", "center", "top", "custom" };
        public static string Position { get { var v = Kit.Get("osk.pos", "bottom"); return Array.IndexOf(Positions, v) >= 0 ? v : "bottom"; } set => Kit.Set("osk.pos", value); }
        public static string PositionName(string p) => p == "center" ? I18n.T("가운데") : p == "top" ? I18n.T("위") : p == "custom" ? I18n.T("직접 옮긴 자리") : I18n.T("아래");
        static int Clamp(int v, int a, int b) => Math.Max(a, Math.Min(b, v));

        /// <summary>설정대로 크기 · 자리 · 투명도를 맞춤 (설정이 바뀌면 바로 다시 부름)</summary>
        public void Place()
        {
            var scr = PadForm.Scr;
            Restyle(scr.Height * SizePct / 100f);
            int w = (int)Math.Min(scr.Width - St.P(20), Math.Min(scr.Width - St.P(40), St.P(1480)) * WidthPct / 100f);
            int h = (int)Math.Min(scr.Height - St.P(20), St.I(470) * HeightPct / 100f);
            int x = scr.X + (scr.Width - w) / 2, y;
            switch (Position)
            {
                case "top": y = scr.Y + St.I(28); break;
                case "center": y = scr.Y + (scr.Height - h) / 2; break;
                case "custom":
                    x = scr.X + (int)((int)Kit.GetNum("osk.x", 50) / 100f * (scr.Width - w));
                    y = scr.Y + (int)((int)Kit.GetNum("osk.y", 100) / 100f * (scr.Height - h));
                    break;
                default: y = scr.Bottom - h - St.I(28); break;
            }
            x = Clamp(x, scr.X, scr.Right - w); y = Clamp(y, scr.Y, scr.Bottom - h);
            Bounds = new Rectangle(x, y, w, h);
            Region?.Dispose();
            using (var p = Style.Round(new RectangleF(0, 0, w, h), St.P(22))) Region = new Region(p);
            Opacity = OpacityPct / 100.0;
            Layout2();
            Invalidate();
        }

        // 위쪽 막대를 끌어 옮기기 → "직접 옮긴 자리"
        Point? _drag; Point _dragOrigin;
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < _hintH) { _drag = Cursor.Position; _dragOrigin = Location; }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_drag == null) return;
            var c = Cursor.Position;
            Location = new Point(_dragOrigin.X + c.X - _drag.Value.X, _dragOrigin.Y + c.Y - _drag.Value.Y);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_drag == null) return;
            bool moved = Math.Abs(Cursor.Position.X - _drag.Value.X) + Math.Abs(Cursor.Position.Y - _drag.Value.Y) > 6;
            _drag = null;
            if (!moved) return;
            var scr = PadForm.Scr;
            Kit.Set("osk.x", Clamp((int)Math.Round(100f * (Left - scr.X) / Math.Max(1, scr.Width - Width)), 0, 100));
            Kit.Set("osk.y", Clamp((int)Math.Round(100f * (Top - scr.Y) / Math.Max(1, scr.Height - Height)), 0, 100));
            Position = "custom";
            Place();
        }
        public void CloseKb() { _han.Commit(); Hide(); Closed?.Invoke(); }

        void Build()
        {
            _rows.Clear();
            List<K> Row(string keys, string shift = null) => keys.Split(' ').Select((k, i) => new K { Text = k, Shift = shift?.Split(' ')[i] }).ToList();
            if (_page == "sym")
            {
                _rows.Add(Row("1 2 3 4 5 6 7 8 9 0")); _rows[0].Add(new K { Text = "⌫", Act = "bs", W = 1.6f });
                _rows.Add(Row("! @ # $ % ^ & * ( )"));
                _rows.Add(Row("- _ = + [ ] { } ; :")); _rows[2].Add(new K { Text = "↵", Act = "enter", W = 1.6f });
                _rows.Add(Row("' \" / \\ | ~ ` < > ?"));
            }
            else if (_lang == "ko")
            {
                _rows.Add(Row("1 2 3 4 5 6 7 8 9 0", "! @ # $ % ^ & * ( )")); _rows[0].Add(new K { Text = "⌫", Act = "bs", W = 1.6f });
                _rows.Add(Row("ㅂ ㅈ ㄷ ㄱ ㅅ ㅛ ㅕ ㅑ ㅐ ㅔ", "ㅃ ㅉ ㄸ ㄲ ㅆ ㅛ ㅕ ㅑ ㅒ ㅖ"));
                _rows.Add(Row("ㅁ ㄴ ㅇ ㄹ ㅎ ㅗ ㅓ ㅏ ㅣ")); _rows[2].Add(new K { Text = "↵", Act = "enter", W = 1.6f });
                _rows.Add(new List<K> { new K { Text = "⇧", Act = "shift", W = 1.5f } }.Concat(Row("ㅋ ㅌ ㅊ ㅍ ㅠ ㅜ ㅡ , . ?", "ㅋ ㅌ ㅊ ㅍ ㅠ ㅜ ㅡ < > !")).ToList());
            }
            else
            {
                _rows.Add(Row("1 2 3 4 5 6 7 8 9 0", "! @ # $ % ^ & * ( )")); _rows[0].Add(new K { Text = "⌫", Act = "bs", W = 1.6f });
                _rows.Add(Row("q w e r t y u i o p"));
                _rows.Add(Row("a s d f g h j k l")); _rows[2].Add(new K { Text = "↵", Act = "enter", W = 1.6f });
                _rows.Add(new List<K> { new K { Text = "⇧", Act = "shift", W = 1.5f } }.Concat(Row("z x c v b n m , . ?", "z x c v b n m < > !")).ToList());
            }
            _rows.Add(new List<K>
            {
                new K { Text = _page == "sym" ? (_lang == "ko" ? "가" : "abc") : "&123", Act = "sym", W = 1.6f },
                new K { Text = _lang == "ko" ? "A" : "한", Act = "lang", W = 1.4f },
                new K { Text = I18n.T("띄어쓰기"), Act = "space", W = 4.6f },
                new K { Text = "◀", Act = "left", W = 1 }, new K { Text = "▶", Act = "right", W = 1 },
                new K { Text = I18n.T("닫기"), Act = "close", W = 1.6f },
            });
            _r = Math.Min(_r, _rows.Count - 1); _c = Math.Min(_c, _rows[_r].Count - 1);
            if (Width > 0) Layout2();
        }

        float _hintH => St.P(62);
        void Layout2()
        {
            float pad = St.P(18), gap = St.P(8);
            float top = _hintH + St.P(6), rowH = (Height - top - pad - gap * (_rows.Count - 1)) / _rows.Count;
            float unit = _rows.Max(r => r.Sum(k => k.W) + 0) ;
            float uw = (Width - pad * 2 - gap * 11) / Math.Max(11.6f, unit);
            for (int i = 0; i < _rows.Count; i++)
            {
                float rw = _rows[i].Sum(k => k.W * uw) + gap * (_rows[i].Count - 1);
                float x = (Width - rw) / 2, y = top + i * (rowH + gap);
                foreach (var k in _rows[i]) { k.R = new RectangleF(x, y, k.W * uw, rowH); x += k.W * uw + gap; }
            }
        }

        protected override void DrawBase(Graphics g)
        {
            var r = new RectangleF(0, 0, Width, Height);
            using (var b = new SolidBrush(St.Bg2)) g.FillRectangle(b, r);
            St.Stroke(g, RectangleF.Inflate(r, -1, -1), St.Line, 22, 1.5f);
            // 안내 줄
            var hr = new RectangleF(St.P(20), St.P(8), Width - St.P(40), _hintH - St.P(6));
            string mode = _page == "sym" ? I18n.T("기호") : _lang == "ko" ? I18n.T("한국어") : "English";
            if (_shift > 0 && _page != "sym") mode += _shift == 2 ? " · ⇧⇧" : " · ⇧";
            St.Str(g, "⌨  " + mode, St.F(24, true), St.Text, new RectangleF(hr.X, hr.Y, St.P(320), hr.Height));
            St.Hints(g, hr, ("B", I18n.T("지우기")), ("X", I18n.T("띄어쓰기")), ("Y", "⇧"), ("LB", "◀"), ("RB", "▶"), ("LT", "&123"), ("RT", I18n.T("입력")), ("LS", I18n.T("한/영")), ("Back", I18n.T("닫기")));
            for (int i = 0; i < _rows.Count; i++)
                for (int j = 0; j < _rows[i].Count; j++)
                {
                    var k = _rows[i][j]; bool sel = i == _r && j == _c;
                    bool special = k.Act != null;
                    var col = sel ? St.Accent : special ? St.Surface2 : St.Surface;
                    if (k.Act == "shift" && _shift > 0) col = St.Dark ? Color.FromArgb(0x4A, 0x3A, 0x33) : Color.FromArgb(0xFF, 0xE2, 0xD6);
                    St.Fill(g, k.R, col, 10);
                    if (sel) St.Stroke(g, RectangleF.Inflate(k.R, St.P(3), St.P(3)), St.Focus, 12, 2.5f);
                    string t = Label(k);
                    St.Str(g, t, St.F(t.Length > 2 ? 24 : 32, special), sel ? St.OnAccent : St.Text, k.R, Style.Center);
                }
        }

        string Label(K k)
        {
            if (k.Act != null) return k.Text;
            if (_shift > 0 && k.Shift != null) return k.Shift;
            if (_shift > 0 && _lang == "en" && _page == "abc") return k.Text.ToUpperInvariant();
            return k.Text;
        }

        protected override void PadBase(Pad b, bool repeat)
        {
            switch (b)
            {
                case Pad.Up: Move(-1); break;
                case Pad.Down: Move(1); break;
                case Pad.Left: _c = (_c - 1 + _rows[_r].Count) % _rows[_r].Count; break;
                case Pad.Right: _c = (_c + 1) % _rows[_r].Count; break;
                case Pad.A: Press(_rows[_r][_c]); break;
                case Pad.B: Do("bs"); break;
                case Pad.X: if (!repeat) Do("space"); break;
                case Pad.Y: Do("shift"); break;
                case Pad.LB: Do("left"); break;
                case Pad.RB: Do("right"); break;
                case Pad.LT: Do("sym"); break;
                case Pad.RT: Do("enter"); break;
                case Pad.LS: Do("lang"); break;
                case Pad.RS: if (!repeat) { int i = Array.IndexOf(Positions, Position); Position = Positions[(i + 1) % 3]; Place(); Toast(I18n.T("키보드 위치") + ": " + PositionName(Position)); } break;
                case Pad.Back: case Pad.Start: Do("close"); break;
            }
        }
        protected override void ClickBase(Point p)
        {
            for (int i = 0; i < _rows.Count; i++) for (int j = 0; j < _rows[i].Count; j++)
                if (_rows[i][j].R.Contains(p)) { _r = i; _c = j; Press(_rows[i][j]); return; }
        }

        void Move(int d)
        {
            float cx = _rows[_r][_c].R.X + _rows[_r][_c].R.Width / 2;
            _r = (_r + d + _rows.Count) % _rows.Count;
            _c = _rows[_r].Select((k, i) => (i, dist: Math.Abs(k.R.X + k.R.Width / 2 - cx))).OrderBy(x => x.dist).First().i;
        }

        void Press(K k)
        {
            if (k.Act != null) { Do(k.Act); return; }
            Type(Label(k));
            if (_shift == 1) { _shift = 0; }
        }

        /// <summary>글자 하나 입력 (selftest 도 씀)</summary>
        public void Type(string s)
        {
            if (s.Length == 1 && (Hangul.IsConsonant(s[0]) || Hangul.IsVowel(s[0]))) { _han.Input(s[0]); return; }
            _han.Commit(); _sink.Type(s);
        }

        void Do(string act)
        {
            switch (act)
            {
                case "bs": _han.Back(); break;
                case "space": _han.Commit(); _sink.Type(" "); break;
                case "enter": _han.Commit(); _sink.Key(0x0D); break;
                case "left": _han.Commit(); _sink.Key(0x25); break;
                case "right": _han.Commit(); _sink.Key(0x27); break;
                case "shift": _shift = (_shift + 1) % 3; break;
                case "sym": _han.Commit(); _page = _page == "sym" ? "abc" : "sym"; Build(); break;
                case "lang": _han.Commit(); _lang = _lang == "ko" ? "en" : "ko"; _page = "abc"; Kit.Set("osk.lang", _lang); Build(); break;
                case "close": CloseKb(); break;
            }
            Invalidate();
        }
    }
}
