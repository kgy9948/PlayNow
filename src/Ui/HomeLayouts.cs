// 테마마다 홈의 구성과 조작이 바뀜 (모바일 PlayNow 의 스킨과 같은 생각, 모두 원래 디자인)
//  playnow (다크 · 라이트 · 자동) = 탭 + 큰 최근 줄 + 빠른 메뉴 줄  (HomeForm.DrawHome)
//  cross   = 가로 아이콘 줄 + 고른 아이콘 아래 세로 목록
//  metro   = 글자 탭 + 크게 고정된 칸 하나 + 정사각 칸 두 줄
//  hybrid  = 큰 정사각 칸 한 줄 (위에 고른 이름) + 아래 둥근 버튼 줄 (탭 없음)
//  compact = 왼쪽 가는 메뉴 줄 + 넓은 최근 줄 + 촘촘한 칸
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using NowKit;

namespace PlayNow
{
    public sealed partial class HomeForm
    {
        string K => St.Kind;
        /// <summary>위쪽 탭 줄을 쓰는 테마</summary>
        bool TopTabs => K == "playnow" || K == "metro";
        float RailW => K == "compact" ? St.P(112) : 0;

        // ── 고른 게임 (배경 그림) ──
        Game KindSelected()
        {
            switch (K)
            {
                case "cross": { var it = XItemsCached(_xCat); int i = XIdx; return i < it.Count ? it[i].game : null; }
                case "metro": return HubGame(_hubIdx);
                case "hybrid": return _shRow == 0 && _shIdx < Recent.Count ? Recent[_shIdx] : null;
                case "compact": return CompactGame();
                case "spotlight": return _spRow == 1 && _spIdx < Recent.Count ? Recent[_spIdx] : null;
            }
            return null;
        }

        // 맨 아래 안내
        void KindHints(Graphics g, RectangleF hr)
        {
            switch (K)
            {
                case "cross": St.Hints(g, hr, ("◀▶", T("분류")), ("▲▼", T("고르기")), ("A", T("선택")), ("X", T("게임 옵션")), ("B", T("메뉴"))); break;
                case "hybrid": St.Hints(g, hr, ("A", T("선택")), ("X", T("게임 옵션")), ("Y", T("새로 고침")), ("B", T("메뉴"))); break;
                default: St.Hints(g, hr, ("A", T("선택")), ("X", T("게임 옵션")), ("Y", T("새로 고침")), ("LB RB", T("탭")), ("B", T("메뉴"))); break;
            }
        }

        bool PadKind(Pad b, bool repeat)
        {
            switch (K)
            {
                case "cross": PadXmb(b, repeat); return true;
                case "metro": PadHub(b, repeat); return true;
                case "hybrid": PadShelf(b, repeat); return true;
                case "compact": PadCompact(b, repeat); return true;
                case "spotlight": PadSpot(b, repeat); return true;
            }
            return false;
        }

        bool DrawKind(Graphics g, Rectangle R)
        {
            switch (K)
            {
                case "cross": DrawXmb(g, R); return true;
                case "metro": DrawHub(g, R); return true;
                case "hybrid": DrawShelf(g, R); return true;
                case "compact": DrawCompact(g, R); return true;
                case "spotlight": DrawSpot(g, R); return true;
            }
            return false;
        }

        /// <summary>탭이 없는 테마의 위쪽: 로고 · 시계 · 상태만</summary>
        void DrawStatus(Graphics g, Rectangle R)
        {
            float y = St.P(34), h = St.P(60);
            var lr = new RectangleF(RailW + St.P(60), y + St.P(6), St.P(48), St.P(48));
            using (var p = Style.Round(lr, St.P(13))) using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(lr, Color.FromArgb(0xFF, 0x5F, 0xA2), Color.FromArgb(0x7B, 0x3D, 0xFF), 45f)) g.FillPath(b, p);
            St.Icon(g, Style.IPlay, 24, Color.White, lr);
            var clock = DateTime.Now.ToString(I18n.En ? "h:mm tt" : "tt h:mm", I18n.En ? System.Globalization.CultureInfo.GetCultureInfo("en-US") : System.Globalization.CultureInfo.GetCultureInfo("ko-KR"));
            St.Str(g, clock, St.F(30, true), St.Text, new RectangleF(R.Width - St.P(360), y, St.P(300), h), Style.Right);
            if (Hub.RemoteNow.Active) St.Str(g, Hub.RemoteNow.Host, St.F(23), St.Sub, new RectangleF(R.Width - St.P(760), y, St.P(380), h), Style.Right);
        }

        // ═════════════ cross: 가로 아이콘 줄 + 세로 목록 ═════════════
        // 분류: 게임 · [에뮬레이터 · 가상화 · 원격 — 찾은 것이 있을 때만] · PC · 설정 · 전원
        const int XMax = 8;
        int _xCat; readonly int[] _xIdxs = new int[XMax]; float _xCatA, _xListA;
        List<string> _xKeys = new List<string> { "games", "pc", "settings", "power" };
        int XN => _xKeys.Count;
        int XIdx { get => _xIdxs[_xCat]; set => _xIdxs[_xCat] = value; }
        string XKey(int c) => _xKeys[Math.Max(0, Math.Min(_xKeys.Count - 1, c))];
        string XGlyphOf(int c) { var k = XKey(c); return k == "games" ? Style.IGame : k == "pc" ? Style.IDesktop : k == "settings" ? Style.ISettings : k == "power" ? Style.IPower : AppScan.GroupGlyph(k); }
        string XName(int c) { var k = XKey(c); return k == "games" ? T("게임") : k == "pc" ? T("PC") : k == "settings" ? T("설정") : k == "power" ? T("전원") : AppScan.GroupName(k); }
        void BuildXKeys()
        {
            var keys = new List<string> { "games" };
            keys.AddRange(AppScan.Groups.Where(gr => _tools.Any(t => t.Source == gr)));
            keys.AddRange(new[] { "pc", "settings", "power" });
            if (keys.SequenceEqual(_xKeys)) return;
            var cur = XKey(_xCat);
            _xKeys = keys; Array.Clear(_xIdxs, 0, _xIdxs.Length);
            _xCat = Math.Max(0, _xKeys.IndexOf(cur)); _xCatA = _xCat; _xListA = 0;
        }

        sealed class XItem { public string label, sub, glyph; public Game game; public Action run; }

        List<XItem> XItems(int c)
        {
            var l = new List<XItem>();
            switch (XKey(c))
            {
                case "emu": case "virt": case "remote":
                    {
                        var grp = XKey(c);
                        foreach (var t in _tools.Where(x => x.Source == grp)) { var tt = t; l.Add(new XItem { label = tt.Name, sub = SourceName(tt), game = tt, run = () => Play(tt) }); }
                        l.Add(new XItem { label = T("바로가기 추가"), sub = T("VM · 파일 · 주소"), glyph = Style.IAdd, run = () => AppMenus.Add(this, grp, _tools, ReloadTools) });
                    }
                    break;
                case "games":
                    foreach (var gm in _games) l.Add(new XItem { label = gm.Name, sub = SourceName(gm), game = gm, run = () => Play(gm) });
                    l.Add(new XItem { label = T("게임 추가"), sub = T("열린 창에서"), glyph = Style.IAdd, run = () => Menus.Windows(this) });
                    break;
                case "pc":
                    foreach (var q in _quick.Where(q => q.id != "settings" && q.id != "power" && q.id != "exit"))
                    { var id = q.id; l.Add(new XItem { label = q.label, sub = QuickSubCached(id), glyph = q.glyph, run = () => Quick(id) }); }
                    break;
                case "settings":
                    for (int i = 0; i < _catList.Count; i++)
                    { int ci = i; l.Add(new XItem { label = _catList[i].Name, glyph = _catList[i].Glyph, run = () => { _tab = 2; _cats.Index = ci; _catIdx = ci; LoadOpts(); _setPane = 1; } }); }
                    break;
                default:
                    l.Add(new XItem { label = T("전원"), sub = QuickSubCached("power"), glyph = Style.IPower, run = () => Menus.Power(this) });
                    if (Hub.RemoteNow.Active) l.Add(new XItem { label = T("스트리밍 연결 끊기"), sub = QuickSubCached("disconnect"), glyph = Style.IRemote, run = () => Menus.Disconnect(this) });
                    l.Add(new XItem { label = T("데스크톱으로"), sub = T("홈을 숨김 · 가이드 버튼으로 다시 열기"), glyph = Style.IDesktop, run = Ui.HideHome });
                    l.Add(new XItem { label = T("PlayNow 종료"), sub = QuickSubCached("exit"), glyph = Style.IClose, run = () => Ui.ExitToWindows(this) });
                    break;
            }
            return l;
        }

        void PadXmb(Pad b, bool repeat)
        {
            var it = XItemsCached(_xCat);
            switch (b)
            {
                case Pad.Left: _xCat = (_xCat + XN - 1) % XN; break;
                case Pad.Right: _xCat = (_xCat + 1) % XN; break;
                case Pad.Up: XIdx = Math.Max(0, XIdx - 1); break;
                case Pad.Down: XIdx = Math.Min(Math.Max(0, it.Count - 1), XIdx + 1); break;
                case Pad.A: if (!repeat && XIdx < it.Count) it[XIdx].run?.Invoke(); break;
                case Pad.X: if (!repeat && XIdx < it.Count && it[XIdx].game != null) GameMenu(it[XIdx].game); break;
                case Pad.Y: if (!repeat) { Reload(true); Toast(T("게임 목록을 새로 읽었습니다")); } break;
                case Pad.B: if (!repeat) Menus.Power(this, true); break;
            }
        }

        void DrawXmb(Graphics g, Rectangle R)
        {
            float rowY = R.Height * 0.25f, step = St.P(230), cx = R.Width * 0.24f;
            for (int c = 0; c < XN; c++)
            {
                float x = cx + (c - _xCatA) * step;
                bool sel = c == _xCat;
                float sz = sel ? St.P(120) : St.P(84);
                var r = new RectangleF(x - sz / 2, rowY - sz / 2, sz, sz);
                if (r.X < St.P(40) || r.Right > R.Width - St.P(40)) continue;   // 화면 가장자리에 걸치는 아이콘은 그리지 않음
                int cc = c;
                _hits.Add((r, () => _xCat = cc));
                St.Icon(g, XGlyphOf(c), sel ? 66 : 46, sel ? St.Text : Color.FromArgb(150, St.Text), r);
                if (sel) St.Str(g, XName(c), St.F(28, true), St.Text, new RectangleF(x - St.P(160), rowY + St.P(62), St.P(320), St.P(44)), Style.Center);
            }
            // 세로 목록: 고른 줄이 늘 같은 자리 (아이콘 아래), 앞의 것들은 아이콘 줄 위로
            var it = XItemsCached(_xCat);
            if (XIdx >= it.Count) XIdx = Math.Max(0, it.Count - 1);
            float baseY = rowY + St.P(140), ih = St.P(118), left = cx - St.P(60);
            // 목록은 분류 이름 아래 칸 안에서만 움직임 (위로 지나간 줄은 잘려 사라짐 — 이름 · 아이콘을 덮지 않게)
            var clipSt = g.Save();
            g.SetClip(new RectangleF(0, baseY - St.P(6), R.Width, R.Height - St.P(110) - baseY));
            for (int i = 0; i < it.Count; i++)
            {
                float y = baseY + (i - _xListA) * ih;
                if (y < baseY - ih || y > R.Height - St.P(120)) continue;
                bool sel = i == XIdx;
                var row = new RectangleF(left, y, R.Width - left - St.P(80), ih - St.P(14));
                int ii = i;
                _hits.Add((row, () => { if (XIdx == ii) it[ii].run?.Invoke(); else XIdx = ii; }));
                if (sel) { St.Fill(g, row, Color.FromArgb(St.Dark ? 60 : 40, St.Accent), 16); }
                var ic = new RectangleF(row.X + St.P(12), row.Y + St.P(8), row.Height - St.P(16), row.Height - St.P(16));
                if (it[i].game != null)
                {
                    using (var p = Style.Round(ic, St.P(10)))
                    {
                        var s = g.Save(); g.SetClip(p, System.Drawing.Drawing2D.CombineMode.Intersect);
                        var img = it[i].game.Image ?? it[i].game.Hero;
                        if (img != null) Style.Cover(g, img, ic); else St.Fill(g, ic, Style.NameColor(it[i].game.Name), 10);
                        g.Restore(s);
                    }
                }
                else St.Icon(g, it[i].glyph ?? Style.IPlay, 40, sel ? St.Accent : St.Text, ic);
                float tx = ic.Right + St.P(22);
                St.Str(g, it[i].label, St.F(sel ? 32 : 27, sel), sel ? St.Text : Color.FromArgb(200, St.Text), new RectangleF(tx, row.Y + St.P(8), row.Right - tx - St.P(16), St.P(48)));
                if (!string.IsNullOrEmpty(it[i].sub) && sel) St.Str(g, it[i].sub, St.F(22), St.Sub, new RectangleF(tx, row.Y + St.P(54), row.Right - tx - St.P(16), St.P(36)));
            }
            g.Restore(clipSt);
            if (it.Count == 0) St.Str(g, T("게임을 찾지 못했습니다"), St.F(26), St.Sub, new RectangleF(left, baseY, St.P(900), St.P(60)));
        }

        /// <summary>테마별 움직임을 한 프레임만큼 (그리는 횟수와 상관없이 고른 속도)</summary>
        bool TickKind()
        {
            bool a = false;
            void E(ref float v, float to, float rate, float eps) { if (Math.Abs(v - to) > eps) { v += (to - v) * Pacer.Ease(rate); a = true; if (Math.Abs(v - to) <= eps) v = to; } else v = to; }
            E(ref _xCatA, _xCat, 0.3f, 0.005f);
            E(ref _xListA, _xIdxs[_xCat], 0.35f, 0.005f);
            E(ref _hubScroll, _hubScrollTo, 0.38f, 0.5f);
            E(ref _shScroll, _shScrollTo, 0.38f, 0.5f);
            E(ref _cScrollY, _cScrollYTo, 0.38f, 0.5f);
            E(ref _spScroll, _spScrollTo, 0.38f, 0.5f);
            E(ref _spGrow, 1f, 0.3f, 0.004f);
            return a;
        }

        // ── 무거운 값은 잠깐 기억 (열린 창 수 · 볼륨 · 해상도를 프레임마다 묻지 않게) ──
        readonly Dictionary<string, (string v, int at)> _subMemo = new Dictionary<string, (string, int)>();
        string QuickSubCached(string id)
        {
            if (_subMemo.TryGetValue(id, out var m) && Environment.TickCount - m.at < 1000) return m.v;
            var v = QuickSub(id); _subMemo[id] = (v, Environment.TickCount); return v;
        }
        readonly List<XItem>[] _xMemo = new List<XItem>[XMax]; readonly int[] _xMemoAt = new int[XMax];
        List<XItem> XItemsCached(int c)
        {
            if (_xMemo[c] != null && Environment.TickCount - _xMemoAt[c] < 1000 && _xMemo[c].Count > 0) return _xMemo[c];
            _xMemoAt[c] = Environment.TickCount; return _xMemo[c] = XItems(c);
        }
        void ForgetMemos() { _subMemo.Clear(); for (int i = 0; i < XMax; i++) _xMemo[i] = null; }

        // ═════════════ metro: 크게 고정된 칸 + 정사각 칸 두 줄 ═════════════
        int _hubIdx; float _hubScroll, _hubScrollTo;
        // 0 = 고정 칸 (가장 최근 게임 · 없으면 라이브러리), 그 뒤로 최근 게임 · 빠른 메뉴 (두 줄, 위에서 아래 → 옆으로)
        int HubCount => 1 + Math.Max(0, Recent.Count - 1) + _quick.Count;
        Game HubGame(int i)
        {
            if (i == 0) return Recent.Count > 0 ? Recent[0] : null;
            int gi = i; return gi < Recent.Count ? Recent[gi] : null;
        }
        (string id, string glyph, string label)? HubQuick(int i) { int q = i - Math.Max(1, Recent.Count); return q >= 0 && q < _quick.Count ? _quick[q] : ((string, string, string)?)null; }

        void PadHub(Pad b, bool repeat)
        {
            int n = HubCount;
            switch (b)
            {
                case Pad.Left: if (_hubIdx == 0) break; if (_hubIdx <= 2) _hubIdx = 0; else _hubIdx -= 2; break;
                case Pad.Right: if (_hubIdx == 0) _hubIdx = Math.Min(n - 1, 1); else _hubIdx = Math.Min(n - 1, _hubIdx + 2); break;
                case Pad.Up: if (_hubIdx > 0 && (_hubIdx - 1) % 2 == 1) _hubIdx--; break;
                case Pad.Down: if (_hubIdx > 0 && (_hubIdx - 1) % 2 == 0 && _hubIdx + 1 < n) _hubIdx++; break;
                case Pad.A: if (repeat) return; HubOpen(_hubIdx); break;
                case Pad.X: if (!repeat && HubGame(_hubIdx) is Game gx) GameMenu(gx); break;
                case Pad.Y: if (!repeat) { Reload(true); Toast(T("게임 목록을 새로 읽었습니다")); } break;
                case Pad.B: if (!repeat) Menus.Power(this, true); break;
            }
        }
        void HubOpen(int i)
        {
            if (HubGame(i) is Game gm) { Play(gm); return; }
            if (i == 0) { _tab = 1; return; }
            if (HubQuick(i) is var q && q != null) Quick(q.Value.id);
        }

        void DrawHub(Graphics g, Rectangle R)
        {
            float left = St.P(60), top = St.P(170), areaH = R.Height - top - St.P(130), gap = St.P(20);
            float sq = (areaH - gap) / 2, bigW = Math.Min(R.Width * 0.42f, areaH * 1.5f);
            var pin = new RectangleF(left, top, bigW, areaH);
            _hits.Add((pin, () => { if (_hubIdx == 0) HubOpen(0); else _hubIdx = 0; }));
            if (HubGame(0) is Game g0) DrawTile(g, pin, g0, _hubIdx == 0, true);
            else DrawIconTile(g, pin, Style.ILibrary, T("모든 게임"), _hubIdx == 0, I18n.F("게임 {0}개", _games.Count));
            float x0 = pin.Right + gap;
            int col = _hubIdx == 0 ? 0 : (_hubIdx - 1) / 2;
            float fx = col * (sq + gap);
            float viewW = R.Width - x0 - left;
            if (fx - _hubScrollTo > viewW - sq) _hubScrollTo = fx - (viewW - sq);
            if (fx - _hubScrollTo < 0) _hubScrollTo = fx;
            var st = g.Save(); g.SetClip(new RectangleF(x0 - St.P(8), top - St.P(14), R.Width - left - x0 + St.P(16), areaH + St.P(28)));   // 큰 칸 옆으로는 넘어오지 않게
            for (int i = 1; i < HubCount; i++)
            {
                int c = (i - 1) / 2, rr = (i - 1) % 2;
                var r = new RectangleF(x0 + c * (sq + gap) - _hubScroll, top + rr * (sq + gap), sq, sq);
                if (r.X > R.Width || r.Right < x0 - sq) continue;
                bool f = _hubIdx == i; int ii = i;
                _hits.Add((r, () => { if (_hubIdx == ii) HubOpen(ii); else _hubIdx = ii; }));
                if (HubGame(i) is Game gm) DrawTile(g, r, gm, f, false);
                else if (HubQuick(i) is var q && q != null) DrawIconTile(g, r, q.Value.glyph, q.Value.label, f);
            }
            g.Restore(st);
            // 고른 것의 이름
            string title = HubGame(_hubIdx)?.Name ?? (_hubIdx == 0 ? T("라이브러리") : HubQuick(_hubIdx)?.label ?? "");
            St.Str(g, title, St.F(34, true), St.Text, new RectangleF(left, top - St.P(64), R.Width - left * 2, St.P(52)));
        }

        // ═════════════ hybrid: 큰 정사각 칸 한 줄 + 둥근 버튼 ═════════════
        int _shRow, _shIdx, _shBtn; float _shScroll, _shScrollTo;
        List<(string id, string glyph, string label)> ShelfButtons()
        {
            var l = new List<(string, string, string)> { ("library", Style.ILibrary, T("라이브러리")) };
            l.AddRange(_quick.Where(q => q.id == "windows" || q.id == "desktop" || q.id == "remote" || q.id == "settings" || q.id == "power" || q.id == "exit"));
            if (Hub.RemoteNow.Active) l.Insert(l.Count - 2, ("disconnect", Style.IRemote, T("연결 끊기")));
            return l;
        }
        int ShelfCount => Recent.Count + 1;   // + 모든 게임

        void PadShelf(Pad b, bool repeat)
        {
            var btn = ShelfButtons();
            switch (b)
            {
                case Pad.Left: if (_shRow == 0) _shIdx = Math.Max(0, _shIdx - 1); else _shBtn = Math.Max(0, _shBtn - 1); break;
                case Pad.Right: if (_shRow == 0) _shIdx = Math.Min(ShelfCount - 1, _shIdx + 1); else _shBtn = Math.Min(btn.Count - 1, _shBtn + 1); break;
                case Pad.Down: _shRow = 1; break;
                case Pad.Up: _shRow = 0; break;
                case Pad.A: if (repeat) return; if (_shRow == 0) { if (_shIdx < Recent.Count) Play(Recent[_shIdx]); else _tab = 1; } else ShelfRun(btn[_shBtn].id); break;
                case Pad.X: if (!repeat && _shRow == 0 && _shIdx < Recent.Count) GameMenu(Recent[_shIdx]); break;
                case Pad.Y: if (!repeat) { Reload(true); Toast(T("게임 목록을 새로 읽었습니다")); } break;
                case Pad.B: if (!repeat) Menus.Power(this, true); break;
            }
        }
        void ShelfRun(string id) { if (id == "library") _tab = 1; else Quick(id); }

        void DrawShelf(Graphics g, Rectangle R)
        {
            float tile = Math.Min(R.Height * 0.36f, St.P(420)), gap = St.P(24), left = St.P(90), ty = R.Height * 0.27f;
            // 고른 칸의 이름 (줄 위)
            string title = _shRow == 0 ? (_shIdx < Recent.Count ? Recent[_shIdx].Name : T("모든 게임")) : ShelfButtons()[Math.Min(_shBtn, ShelfButtons().Count - 1)].label;
            St.Str(g, title, St.F(34, true), St.Accent, new RectangleF(left, ty - St.P(64), R.Width - left * 2, St.P(52)));
            float fx = _shIdx * (tile + gap);
            if (fx - _shScrollTo > R.Width - left * 2 - tile) _shScrollTo = fx - (R.Width - left * 2 - tile);
            if (fx - _shScrollTo < 0) _shScrollTo = fx;
            var st = g.Save(); g.SetClip(new RectangleF(0, ty - St.P(20), R.Width, tile + St.P(40)));
            for (int i = 0; i < ShelfCount; i++)
            {
                var r = new RectangleF(left + i * (tile + gap) - _shScroll, ty, tile, tile);
                if (r.X > R.Width || r.Right < 0) continue;
                bool f = _shRow == 0 && _shIdx == i; int ii = i;
                _hits.Add((r, () => { _shRow = 0; if (_shIdx == ii) PadShelf(Pad.A, false); else _shIdx = ii; }));
                if (i < Recent.Count) DrawTile(g, r, Recent[i], f, false);
                else DrawIconTile(g, r, Style.ILibrary, T("모든 게임"), f, I18n.F("게임 {0}개", _games.Count));
            }
            g.Restore(st);
            // 둥근 버튼 줄 (가운데)
            var btn = ShelfButtons();
            float d = St.P(96), bg = St.P(34), totalW = btn.Count * d + (btn.Count - 1) * bg, bx = (R.Width - totalW) / 2, by = ty + tile + St.P(90);
            for (int i = 0; i < btn.Count; i++)
            {
                var r = new RectangleF(bx + i * (d + bg), by, d, d);
                bool f = _shRow == 1 && _shBtn == i; int ii = i;
                _hits.Add((r, () => { _shRow = 1; _shBtn = ii; ShelfRun(btn[ii].id); }));
                using (var p = new System.Drawing.Drawing2D.GraphicsPath()) { p.AddEllipse(r); using (var br = new SolidBrush(f ? St.Surface2 : Color.FromArgb(St.Dark ? 210 : 235, St.Surface))) g.FillPath(br, p); }
                if (f) using (var pen = new Pen(St.Accent, St.P(4))) g.DrawEllipse(pen, RectangleF.Inflate(r, St.P(4), St.P(4)));
                St.Icon(g, btn[i].glyph, 38, f ? St.Accent : St.Text, r);
                if (f) St.Str(g, btn[i].label, St.F(22, true), St.Text, new RectangleF(r.X - St.P(80), r.Bottom + St.P(10), d + St.P(160), St.P(34)), Style.Center);
            }
        }

        // ═════════════ spotlight: 위 작은 기능 줄 + 가로 칸 줄 (고른 칸이 크게) + 아래 정보 · 버튼 ═════════════
        int _spRow = 1, _spIdx, _spFn; float _spScroll, _spScrollTo, _spGrow = 1f;
        List<(string id, string glyph, string label)> SpotFns() => _quick.Where(q => q.id != "desktop").ToList();
        int SpotCount => Recent.Count + 1;   // + 라이브러리

        void PadSpot(Pad b, bool repeat)
        {
            var fn = SpotFns();
            int before = _spIdx;
            switch (b)
            {
                case Pad.Left: if (_spRow == 1) _spIdx = Math.Max(0, _spIdx - 1); else _spFn = Math.Max(0, _spFn - 1); break;
                case Pad.Right: if (_spRow == 1) _spIdx = Math.Min(SpotCount - 1, _spIdx + 1); else _spFn = Math.Min(fn.Count - 1, _spFn + 1); break;
                case Pad.Up: _spRow = 0; break;
                case Pad.Down: _spRow = 1; break;
                case Pad.A: if (repeat) return; if (_spRow == 1) { if (_spIdx < Recent.Count) Play(Recent[_spIdx]); else _tab = 1; } else Quick(fn[_spFn].id); break;
                case Pad.X: if (!repeat && _spRow == 1 && _spIdx < Recent.Count) GameMenu(Recent[_spIdx]); break;
                case Pad.Y: if (!repeat) { Reload(true); Toast(T("게임 목록을 새로 읽었습니다")); } break;
                case Pad.B: if (!repeat) Menus.Power(this, true); break;
            }
            if (_spIdx != before) _spGrow = 0.8f;   // 새로 고른 칸이 살짝 커지며 나타남
        }

        void DrawSpot(Graphics g, Rectangle R)
        {
            float left = St.P(80);
            // 위: 작은 기능 아이콘 줄
            var fn = SpotFns();
            float fs = St.P(64), fg = St.P(22), fy = St.P(120);
            for (int i = 0; i < fn.Count; i++)
            {
                var r = new RectangleF(left + i * (fs + fg), fy, fs, fs);
                bool f = _spRow == 0 && _spFn == i; int ii = i;
                _hits.Add((r, () => { _spRow = 0; _spFn = ii; Quick(fn[ii].id); }));
                St.Fill(g, r, f ? St.Surface2 : Color.FromArgb(St.Dark ? 120 : 170, St.Surface), 12);
                if (f) St.FocusRing(g, r, 12);
                St.Icon(g, fn[i].glyph, 28, f ? St.Accent : St.Text, r);
            }
            if (_spRow == 0) St.Str(g, fn[_spFn].label, St.F(24, true), St.Text, new RectangleF(left, fy + fs + St.P(8), St.P(700), St.P(40)));
            // 가운데: 가로 칸 줄 — 고른 칸이 크게
            float ty = St.P(260), sq = St.P(200), big = St.P(300), gap = St.P(20);
            float fx = _spIdx * (sq + gap);
            float view = R.Width - left * 2 - big;
            if (fx - _spScrollTo > view) _spScrollTo = fx - view;
            if (fx - _spScrollTo < 0) _spScrollTo = fx;
            var st = g.Save(); g.SetClip(new RectangleF(0, ty - St.P(20), R.Width, big + St.P(40)));
            float x = left - _spScroll;
            for (int i = 0; i < SpotCount; i++)
            {
                bool sel = _spRow == 1 && _spIdx == i;
                float w = sel ? sq + (big - sq) * _spGrow : sq;
                var r = new RectangleF(x, ty + (sel ? 0 : (big - sq) * 0.5f), w, w);
                x += w + gap;
                if (r.Right < 0 || r.X > R.Width) continue;
                int ii = i;
                _hits.Add((r, () => { _spRow = 1; if (_spIdx == ii) PadSpot(Pad.A, false); else _spIdx = ii; }));
                if (i < Recent.Count) DrawTile(g, r, Recent[i], sel, sel);
                else DrawIconTile(g, r, Style.ILibrary, T("라이브러리"), sel, I18n.F("게임 {0}개", _games.Count));
            }
            g.Restore(st);
            // 아래: 고른 게임 정보 + 버튼
            if (_spRow != 1) return;
            float iy = ty + big + St.P(50);
            if (_spIdx < Recent.Count)
            {
                var gm = Recent[_spIdx];
                St.Str(g, gm.Name, St.F(46, true), St.Text, new RectangleF(left, iy, R.Width - left * 2, St.P(64)));
                string sub = SourceName(gm) + (gm.Played > DateTime.MinValue ? "  ·  " + I18n.F("최근 플레이 {0}", I18n.T(Kit.Ago(gm.Played))) : "");
                St.Str(g, sub, St.F(24), St.Sub, new RectangleF(left, iy + St.P(64), R.Width - left * 2, St.P(40)));
                var b1 = new RectangleF(left, iy + St.P(124), St.P(220), St.P(64));
                var b2 = new RectangleF(b1.Right + St.P(18), b1.Y, St.P(220), St.P(64));
                St.Fill(g, b1, St.Accent, 10); St.Str(g, "Ⓐ  " + T("시작"), St.F(26, true), Color.White, b1, Style.Center);
                St.Fill(g, b2, Color.FromArgb(St.Dark ? 150 : 190, St.Surface), 10); St.Str(g, "Ⓧ  " + T("옵션"), St.F(26, true), St.Text, b2, Style.Center);
                _hits.Add((b1, () => Play(gm))); _hits.Add((b2, () => GameMenu(gm)));
            }
            else St.Str(g, T("라이브러리"), St.F(46, true), St.Text, new RectangleF(left, iy, R.Width - left * 2, St.P(64)));
        }

        // ═════════════ compact: 왼쪽 메뉴 줄 + 최근 줄 + 촘촘한 칸 ═════════════
        int _cRow, _cIdx; float _cScrollY, _cScrollYTo;
        static readonly (string glyph, int tab, string label)[] RailItems = { (Style.IHome, 0, "홈"), (Style.ILibrary, 1, "라이브러리"), (Style.ISettings, 2, "설정") };
        int CCols => Math.Max(2, (int)((ClientSize.Width - RailW - St.P(120)) / (St.P(170) + St.P(18))));
        Game CompactGame()
        {
            if (_cRow == 0) return _cIdx < Recent.Count ? Recent[_cIdx] : null;
            int gi = (_cRow - 1) * CCols + _cIdx; return gi < _games.Count ? _games[gi] : null;
        }
        int CRows => 1 + (_games.Count + CCols - 1) / CCols;

        void PadCompact(Pad b, bool repeat)
        {
            int c = CCols;
            int RowLen(int row) => row == 0 ? Math.Min(Recent.Count, 6) : Math.Min(c, _games.Count - (row - 1) * c);
            switch (b)
            {
                case Pad.Left: _cIdx = Math.Max(0, _cIdx - 1); break;
                case Pad.Right: _cIdx = Math.Min(Math.Max(0, RowLen(_cRow) - 1), _cIdx + 1); break;
                case Pad.Up: if (_cRow > 0) { _cRow--; _cIdx = Math.Min(_cIdx, Math.Max(0, RowLen(_cRow) - 1)); } break;
                case Pad.Down: if (_cRow + 1 < CRows) { _cRow++; _cIdx = Math.Min(_cIdx, Math.Max(0, RowLen(_cRow) - 1)); } break;
                case Pad.A: if (!repeat && CompactGame() is Game gm) Play(gm); break;
                case Pad.X: if (!repeat && CompactGame() is Game gx) GameMenu(gx); break;
                case Pad.Y: if (!repeat) { Reload(true); Toast(T("게임 목록을 새로 읽었습니다")); } break;
                case Pad.B: if (!repeat) Menus.Power(this, true); break;
            }
        }

        void DrawRail(Graphics g, Rectangle R)
        {
            var rail = new RectangleF(0, 0, RailW, R.Height);
            using (var b = new SolidBrush(Color.FromArgb(St.Dark ? 170 : 200, St.Surface))) g.FillRectangle(b, rail);
            float y = St.P(150);
            for (int i = 0; i < RailItems.Length; i++)
            {
                var r = new RectangleF(St.P(16), y + i * St.P(104), RailW - St.P(32), St.P(84));
                bool on = _tab == RailItems[i].tab; int t = RailItems[i].tab;
                _hits.Add((r, () => _tab = t));
                if (on) { St.Fill(g, r, Color.FromArgb(St.Dark ? 60 : 40, St.Accent), 14); St.Fill(g, new RectangleF(0, r.Y + St.P(18), St.P(6), r.Height - St.P(36)), St.Accent, 3); }
                St.Icon(g, RailItems[i].glyph, 34, on ? St.Accent : St.Sub, new RectangleF(r.X, r.Y, r.Width, St.P(56)));
                St.Str(g, T(RailItems[i].label), St.F(17, on), on ? St.Text : St.Sub, new RectangleF(r.X - St.P(8), r.Y + St.P(52), r.Width + St.P(16), St.P(28)), Style.Center);
            }
            St.Glyph(g, "LB", RailW / 2 - St.P(16), y - St.P(40), 26);
            St.Glyph(g, "RB", RailW / 2 - St.P(16), y + RailItems.Length * St.P(104) + St.P(20), 26);
        }

        void DrawCompact(Graphics g, Rectangle R)
        {
            float left = RailW + St.P(50), top = St.P(130), gap = St.P(18);
            // 넓은 최근 줄 (가로 그림 6개까지)
            St.Str(g, T("최근"), St.F(24, true), St.Sub, new RectangleF(left, top, St.P(400), St.P(40)));
            float rw = (R.Width - left - St.P(50) - gap * 2) / 3, rh = rw * 0.42f, ry = top + St.P(46);
            var rec = Recent.Take(6).ToList();
            int startCol = _cRow == 0 ? Math.Max(0, _cIdx - 2) : 0;
            for (int i = 0; i < 3 && startCol + i < rec.Count; i++)
            {
                int gi = startCol + i;
                var r = new RectangleF(left + i * (rw + gap), ry, rw, rh);
                bool f = _cRow == 0 && _cIdx == gi; int ii = gi;
                _hits.Add((r, () => { _cRow = 0; if (_cIdx == ii) PadCompact(Pad.A, false); else _cIdx = ii; }));
                DrawTile(g, r, rec[gi], f, true);
            }
            // 촘촘한 칸
            float gy = ry + rh + St.P(70);
            St.Str(g, I18n.F("모든 게임 · {0}", _games.Count), St.F(24, true), St.Sub, new RectangleF(left, gy - St.P(46), St.P(600), St.P(40)));
            int c = CCols; float tw = (R.Width - left - St.P(50) - (c - 1) * gap) / c, th = tw * 1.35f;
            float areaH = R.Height - gy - St.P(110);
            // 줄 단위로 넘김: 맨 위 줄이 반쯤 잘려 보이지 않게
            int vis = Math.Max(1, (int)((areaH + gap) / (th + gap)));
            int frow = Math.Max(0, _cRow - 1), top0 = (int)Math.Round(_cScrollYTo / (th + gap));
            if (frow < top0) top0 = frow; else if (frow > top0 + vis - 1) top0 = frow - vis + 1;
            _cScrollYTo = top0 * (th + gap);
            var st = g.Save(); g.SetClip(new RectangleF(left - St.P(12), gy - St.P(10), R.Width - left, areaH + St.P(24)));
            for (int i = 0; i < _games.Count; i++)
            {
                int row = i / c + 1, col = i % c;
                var r = new RectangleF(left + col * (tw + gap), gy + (row - 1) * (th + gap) - _cScrollY, tw, th);
                if (r.Y > R.Height || r.Bottom < gy - th) continue;
                bool f = _cRow == row && _cIdx == col; int rr = row, cc = col;
                _hits.Add((r, () => { if (_cRow == rr && _cIdx == cc) PadCompact(Pad.A, false); else { _cRow = rr; _cIdx = cc; } }));
                DrawTile(g, r, _games[i], f, false);
            }
            g.Restore(st);
        }
    }
}
