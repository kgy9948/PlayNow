// 콘솔 화면(홈 · 가이드 · 키보드) 공용 모양: 색 · 글꼴 · 그리기. 1080p 기준 크기에 화면 높이 비율(S)을 곱한다
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using NowKit;
using NowKit.UI;

namespace PlayNow
{
    public sealed class Style
    {
        public float S;
        public bool Dark;
        /// <summary>홈 테마: playnow (다크 · 라이트) · cross · metro · hybrid · compact</summary>
        public string Kind = "playnow";
        /// <summary>칸 모서리 (1080p px) · 칸 크기 배율</summary>
        public float Radius = 14, Tile = 1f;
        /// <summary>개발용 미리 보기 (--shot-home): 저장된 테마 대신</summary>
        public static string KindOverride;
        public static string HomeKind { get => Kit.Get("home.kind", "playnow"); set => Kit.Set("home.kind", value); }
        public static bool BootAnim { get => Kit.GetBool("home.bootanim", true); set => Kit.Set("home.bootanim", value); }
        public Color Bg1, Bg2, Surface, Surface2, Line, Text, Sub, Accent, Accent2, OnAccent, Focus, Dim;
        readonly Dictionary<string, Font> _fonts = new Dictionary<string, Font>();
        public readonly string Family, IconFamily;

        public static readonly Color Brand = Color.FromArgb(0xB6, 0x27, 0x79), Brand2 = Color.FromArgb(0xE0, 0x6D, 0xAF);
        static Bitmap _logo;
        /// <summary>앱 아이콘 (큰 그림)</summary>
        public static Bitmap Logo { get { if (_logo == null) using (var s = typeof(Style).Assembly.GetManifestResourceStream("app.ico")) using (var i = new Icon(s, new Size(256, 256))) _logo = i.ToBitmap(); return _logo; } }

        public Style(float s)
        {
            S = Math.Max(0.5f, s);
            Dark = T.Cur?.Dark ?? true;
            Accent = Dark ? Color.FromArgb(0xE0, 0x6D, 0xAF) : Color.FromArgb(0xB6, 0x27, 0x79); Accent2 = Brand2;
            OnAccent = Dark ? Color.FromArgb(0x10, 0x11, 0x14) : Color.White;
            if (Dark)
            {
                Bg1 = Color.FromArgb(0x0D, 0x0F, 0x14); Bg2 = Color.FromArgb(0x17, 0x1B, 0x24);
                Surface = Color.FromArgb(0x1D, 0x22, 0x2C); Surface2 = Color.FromArgb(0x27, 0x2D, 0x39);
                Line = Color.FromArgb(0x33, 0x3A, 0x48); Text = Color.FromArgb(0xF3, 0xF5, 0xF9); Sub = Color.FromArgb(0x9C, 0xA5, 0xB4);
                Focus = Color.White; Dim = Color.FromArgb(150, 0, 0, 0);
            }
            else
            {
                Bg1 = Color.FromArgb(0xF3, 0xF5, 0xF8); Bg2 = Color.FromArgb(0xE3, 0xE8, 0xEF);
                Surface = Color.White; Surface2 = Color.FromArgb(0xEC, 0xEF, 0xF4);
                Line = Color.FromArgb(0xD5, 0xDB, 0xE4); Text = Color.FromArgb(0x13, 0x16, 0x1C); Sub = Color.FromArgb(0x5A, 0x63, 0x72);
                Focus = Color.FromArgb(0x13, 0x16, 0x1C); Dim = Color.FromArgb(110, 20, 24, 32);
            }
            Kind = KindOverride ?? HomeKind;
            switch (Kind)
            {
                case "cross":   // 깊은 파랑 + 물결
                    Radius = 10; Accent = Color.FromArgb(0x7F, 0xB2, 0xFF); Accent2 = Color.FromArgb(0xB3, 0x7B, 0xFF);
                    if (Dark) { Bg1 = Color.FromArgb(0x0B, 0x12, 0x30); Bg2 = Color.FromArgb(0x1B, 0x2A, 0x6B); Surface = Color.FromArgb(0x1A, 0x26, 0x55); Surface2 = Color.FromArgb(0x26, 0x35, 0x6E); }
                    else { Bg1 = Color.FromArgb(0xDD, 0xE6, 0xFF); Bg2 = Color.FromArgb(0xB7, 0xC6, 0xF5); Accent = Color.FromArgb(0x2A, 0x3E, 0x9A); }
                    break;
                case "metro":   // 평평한 각진 타일, 초록
                    Radius = 1; Tile = 0.92f; Accent = Color.FromArgb(0x3D, 0xDC, 0x97); Accent2 = Color.FromArgb(0x1E, 0x9E, 0x6A);
                    if (Dark) { Bg1 = Color.FromArgb(0x10, 0x12, 0x13); Bg2 = Color.FromArgb(0x18, 0x1B, 0x1D); Surface = Color.FromArgb(0x1F, 0x23, 0x26); Surface2 = Color.FromArgb(0x2B, 0x30, 0x34); }
                    else { Bg1 = Color.FromArgb(0xF1, 0xF2, 0xF2); Bg2 = Color.FromArgb(0xE4, 0xE6, 0xE6); Accent = Color.FromArgb(0x1E, 0x9E, 0x6A); }
                    break;
                case "hybrid":  // 둥근 칸, 하늘색 · 빨강
                    Radius = 22; Accent = Color.FromArgb(0x00, 0xB4, 0xE6); Accent2 = Color.FromArgb(0xFF, 0x45, 0x54);
                    if (Dark) { Bg1 = Color.FromArgb(0x2D, 0x2D, 0x2D); Bg2 = Color.FromArgb(0x26, 0x26, 0x26); Surface = Color.FromArgb(0x3B, 0x3B, 0x3B); Surface2 = Color.FromArgb(0x48, 0x48, 0x48); }
                    else { Bg1 = Color.FromArgb(0xEB, 0xEB, 0xEB); Bg2 = Color.FromArgb(0xE0, 0xE0, 0xE0); }
                    break;
                case "compact": // 촘촘한 칸, 슬레이트 · 파랑
                    Radius = 8; Tile = 0.8f; Accent = Color.FromArgb(0x3D, 0x9B, 0xF5); Accent2 = Color.FromArgb(0x6B, 0xD0, 0xFF);
                    if (Dark) { Bg1 = Color.FromArgb(0x16, 0x1A, 0x22); Bg2 = Color.FromArgb(0x0E, 0x11, 0x17); Surface = Color.FromArgb(0x23, 0x29, 0x35); Surface2 = Color.FromArgb(0x2D, 0x34, 0x42); }
                    else { Bg1 = Color.FromArgb(0xEE, 0xF1, 0xF6); Bg2 = Color.FromArgb(0xDD, 0xE2, 0xEA); Accent = Color.FromArgb(0x1F, 0x6F, 0xD0); }
                    break;
                case "spotlight": // 깊은 남색 · 하늘색, 고른 칸이 크게
                    Radius = 6; Accent = Color.FromArgb(0x39, 0xA0, 0xFF); Accent2 = Color.FromArgb(0x7C, 0xC4, 0xFF);
                    if (Dark) { Bg1 = Color.FromArgb(0x06, 0x1A, 0x3D); Bg2 = Color.FromArgb(0x00, 0x0C, 0x24); Surface = Color.FromArgb(0x16, 0x2C, 0x55); Surface2 = Color.FromArgb(0x22, 0x3C, 0x6E); }
                    else { Bg1 = Color.FromArgb(0xE6, 0xEF, 0xFB); Bg2 = Color.FromArgb(0xC9, 0xDA, 0xF3); Accent = Color.FromArgb(0x15, 0x6E, 0xD6); }
                    break;
                default: Kind = "playnow"; break;
            }
            var fams = new InstalledFontCollection().Families.Select(f => f.Name).ToList();
            Family = I18n.En && fams.Contains("Segoe UI") ? "Segoe UI" : fams.Contains("Malgun Gothic") ? "Malgun Gothic" : "Segoe UI";
            IconFamily = fams.Contains("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
        }

        public float P(float v) => v * S;
        public int I(float v) => (int)Math.Round(v * S);

        /// <summary>글꼴 (1080p 기준 px)</summary>
        public Font F(float px, bool bold = false) => Get(Family, px, bold ? FontStyle.Bold : FontStyle.Regular);
        public Font Icon(float px) => Get(IconFamily, px, FontStyle.Regular);
        Font Get(string fam, float px, FontStyle st)
        {
            string k = fam + px + st;
            if (!_fonts.TryGetValue(k, out var f)) _fonts[k] = f = new Font(fam, Math.Max(6, px * S), st, GraphicsUnit.Pixel);
            return f;
        }

        public static void HQ(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
        public void Fill(Graphics g, RectangleF r, Color c, float rad) { using (var p = Round(r, P(rad))) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
        public void Stroke(Graphics g, RectangleF r, Color c, float rad, float w) { using (var p = Round(r, P(rad))) using (var pen = new Pen(c, P(w))) g.DrawPath(pen, p); }

        /// <summary>패드로 고른 칸 표시: 바깥 테두리 + 은은한 빛</summary>
        public void FocusRing(Graphics g, RectangleF r, float rad)
        {
            var o = RectangleF.Inflate(r, P(5), P(5));
            for (int i = 3; i >= 1; i--)
            {
                var gl = RectangleF.Inflate(o, P(i * 2.5f), P(i * 2.5f));
                using (var p = Round(gl, P(rad + 5 + i * 2.5f))) using (var pen = new Pen(Color.FromArgb(Dark ? 26 : 18, Accent), P(3))) g.DrawPath(pen, p);
            }
            Stroke(g, o, Focus, rad + 5, 3.5f);
        }

        public static readonly StringFormat Left = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        public static readonly StringFormat Center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        public static readonly StringFormat Fit = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip };
        public static readonly StringFormat Right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        public static readonly StringFormat Wrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisWord };

        public void Str(Graphics g, string s, Font f, Color c, RectangleF r, StringFormat sf = null)
        {
            using (var b = new SolidBrush(c)) g.DrawString(s ?? "", f, b, r, sf ?? Left);
        }
        public float Measure(Graphics g, string s, Font f) => g.MeasureString(s ?? "", f, 4000, StringFormat.GenericTypographic).Width;

        // ── 컨트롤러 버튼 표시 (안내 줄) ──
        public static readonly Dictionary<string, Color> FaceColors = new Dictionary<string, Color>
        {
            ["A"] = Color.FromArgb(0x3F, 0xB9, 0x50), ["B"] = Color.FromArgb(0xE5, 0x4B, 0x4B), ["X"] = Color.FromArgb(0x3B, 0x82, 0xF6), ["Y"] = Color.FromArgb(0xEA, 0xB3, 0x08),
        };
        /// <summary>버튼 표시 하나를 그리고 그 폭을 돌려줌</summary>
        public float Glyph(Graphics g, string b, float x, float cy, float size = 34)
        {
            float h = P(size);
            var f = F(size * (b.Length > 1 ? 0.42f : 0.55f), true);
            if (b.Length == 1)
            {
                var r = new RectangleF(x, cy - h / 2, h, h);
                using (var br = new SolidBrush(FaceColors.TryGetValue(b, out var c) ? c : Surface2)) g.FillEllipse(br, r);
                Str(g, b, f, Color.White, r, Center);
                return h;
            }
            float w = Math.Max(h * 1.3f, Measure(g, b, f) + P(16));
            var rr = new RectangleF(x, cy - h / 2, w, h);
            Fill(g, rr, Surface2, size / 2.6f);
            Stroke(g, rr, Line, size / 2.6f, 1.5f);
            Str(g, b, f, Text, rr, Center);
            return w;
        }
        /// <summary>안내 줄: (버튼, 설명) … 오른쪽 정렬</summary>
        public void Hints(Graphics g, RectangleF area, params (string b, string text)[] items)
        {
            var f = F(24);
            float x = area.Right, cy = area.Y + area.Height / 2;
            foreach (var it in items.Reverse())
            {
                float tw = Measure(g, it.text, f) + P(8);
                x -= tw; if (it.text.Length > 0) Str(g, it.text, f, Sub, new RectangleF(x, area.Y, tw + P(4), area.Height), Fit); else x += tw - P(4);
                float gw = it.b.Length == 1 ? P(34) : Math.Max(P(34) * 1.3f, Measure(g, it.b, F(34 * 0.42f, true)) + P(16));
                x -= gw + P(10); Glyph(g, it.b, x, cy);
                x -= P(34);
            }
        }

        /// <summary>아이콘을 글꼴 줄 높이가 아니라 모양의 실제 경계로 정가운데에 그림 (경로는 글리프 · 크기별 캐시)</summary>
        public void Icon(Graphics g, string glyph, float px, Color c, RectangleF r)
        {
            if (string.IsNullOrEmpty(glyph)) return;
            var f = Icon(px);
            float em = f.SizeInPoints * g.DpiY / 72f;
            string k = glyph + "|" + em.ToString("0.0");
            if (!_iconPaths.TryGetValue(k, out var path))
            {
                path = new GraphicsPath();
                try { path.AddString(glyph, f.FontFamily, (int)f.Style, em, PointF.Empty, StringFormat.GenericTypographic); } catch { }
                var bb = path.GetBounds();
                if (bb.Width <= 0 || bb.Height <= 0) { path.Dispose(); path = null; }
                else using (var m = new Matrix()) { m.Translate(-(bb.X + bb.Width / 2f), -(bb.Y + bb.Height / 2f)); path.Transform(m); }
                if (_iconPaths.Count > 400) { foreach (var v in _iconPaths.Values) v?.Dispose(); _iconPaths.Clear(); }
                _iconPaths[k] = path;
            }
            if (path == null) { Str(g, glyph, f, c, r, Center); return; }
            var st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform((float)Math.Round(r.X + r.Width / 2f), (float)Math.Round(r.Y + r.Height / 2f));
            using (var b = new SolidBrush(c)) g.FillPath(b, path);
            g.Restore(st);
        }
        readonly Dictionary<string, GraphicsPath> _iconPaths = new Dictionary<string, GraphicsPath>();

        // Segoe MDL2 / Fluent 아이콘
        public const string IUnlink = "\uE8CD", IHome = "", IKeyboard = "", ITask = "", IDisplay = "", IVolume = "", IMute = "", IGame = "",
            ISettings = "", IPower = "", ILibrary = "", IFolder = "", IGlobe = "", IAdd = "", IClose = "",
            IMouse = "", IBright = "", ILock = "", ISleep = "", IRestart = "", ISignOut = "", ICamera = "",
            IInfo = "", IRemote = "", IBattery = "", ILang = "", ITheme = "", ICheck = "", IRight = "", ILeft = "",
            IDesktop = "", IBack = "", IRefresh = "", IHide = "", IStar = "", IPlay = "", IWindow = "", IUpdate = "";

        /// <summary>표지가 없는 게임 칸: 이름에서 색을 정해 이니셜</summary>
        public static Color NameColor(string name)
        {
            int h = 0; foreach (char c in name ?? "") h = h * 31 + c;
            var hues = new[] { 0xE84A9A, 0x2563EB, 0x16A34A, 0x9333EA, 0xDB2777, 0x0891B2, 0xCA8A04, 0x4F46E5 };
            return Color.FromArgb(255, Color.FromArgb(hues[Math.Abs(h) % hues.Length]));
        }

        /// <summary>그림을 칸에 꽉 채워 그림 (넘치는 쪽을 잘라냄)</summary>
        public static void Cover(Graphics g, Image img, RectangleF r)
        {
            int cw = (int)Math.Round(r.Width), ch = (int)Math.Round(r.Height);
            var el = g.Transform.Elements;
            bool plain = Math.Abs(el[0] - 1) < 0.001f && Math.Abs(el[3] - 1) < 0.001f && el[1] == 0 && el[2] == 0;
            if (cw <= 0 || ch <= 0) return;
            if (!plain || cw * ch > 4_000_000) { CoverSlow(g, img, r); return; }
            // 프레임마다 큰 그림을 고품질로 다시 줄이면 느림 (1080p 홈 한 장에 수십 ms) → 칸 크기로 한 번 줄여 두고 그대로 찍음
            var d = _scaled.GetOrCreateValue(img);
            long key = ((long)cw << 32) | (uint)ch;
            Bitmap bmp;
            lock (d)
            {
                if (!d.TryGetValue(key, out bmp))
                {
                    if (d.Count >= 4) { foreach (var b in d.Values) b.Dispose(); d.Clear(); }
                    bmp = new Bitmap(cw, ch, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (var bg = Graphics.FromImage(bmp))
                    {
                        bg.InterpolationMode = InterpolationMode.HighQualityBicubic; bg.PixelOffsetMode = PixelOffsetMode.HighQuality; bg.CompositingQuality = CompositingQuality.HighQuality;
                        CoverSlow(bg, img, new RectangleF(0, 0, cw, ch));
                    }
                    d[key] = bmp;
                }
            }
            var st = g.Save();
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(bmp, new Rectangle((int)Math.Round(r.X), (int)Math.Round(r.Y), cw, ch), 0, 0, cw, ch, GraphicsUnit.Pixel);
            g.Restore(st);
        }
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Image, Dictionary<long, Bitmap>> _scaled = new System.Runtime.CompilerServices.ConditionalWeakTable<Image, Dictionary<long, Bitmap>>();

        static void CoverSlow(Graphics g, Image img, RectangleF r)
        {
            float k = Math.Max(r.Width / img.Width, r.Height / img.Height);
            float w = img.Width * k, h = img.Height * k;
            var st = g.Save();
            g.SetClip(r, System.Drawing.Drawing2D.CombineMode.Intersect);
            g.DrawImage(img, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
            g.Restore(st);
        }
    }
}
