using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace MeowCursor
{
    /// <summary>Where the text is on one screen: a coarse grid of yes and no. This is all that is ever kept of what was on the screen.</summary>
    sealed class TextMap
    {
        public readonly int Left, Top, Cell, W, H; readonly byte[] cells;        // written by the watcher, read by the brain; one stale byte does no harm
        public TextMap(int left, int top, int right, int bottom, int cell)
        { Left = left; Top = top; Cell = Math.Max(4, cell); W = Math.Max(1, (right - left + Cell - 1) / Cell); H = Math.Max(1, (bottom - top + Cell - 1) / Cell); cells = new byte[W * H]; }
        public bool this[int cx, int cy]
        {
            get { return cx >= 0 && cy >= 0 && cx < W && cy < H && cells[cy * W + cx] != 0; }
            set { if (cx >= 0 && cy >= 0 && cx < W && cy < H) cells[cy * W + cx] = value ? (byte)1 : (byte)0; }
        }
        int Col(double x) { return (int)Math.Floor((x - Left) / Cell); }
        int Row(double y) { return (int)Math.Floor((y - Top) / Cell); }
        /// <summary>How many cells of text lie in this part of the screen.</summary>
        public int Count(double x0, double y0, double x1, double y1)
        {
            int a = Math.Max(0, Col(x0)), b = Math.Min(W - 1, Col(x1)), c = Math.Max(0, Row(y0)), d = Math.Min(H - 1, Row(y1)), n = 0;
            for (int y = c; y <= d; y++) for (int x = a, o = y * W + a; x <= b; x++, o++) n += cells[o];
            return n;
        }
        /// <summary>How many cells of text a character of this height covers, standing at x, y.</summary>
        public int Under(double x, double y, double h) { return Count(x - .6 * h, y - 1.12 * h, x + .6 * h, y + .12 * h); }
        /// <summary>The middle of the text in this part of the screen, or null.</summary>
        public double[] Middle(double x0, double y0, double x1, double y1)
        {
            double sx = 0, sy = 0; int n = 0;
            for (int y = Row(y0); y <= Row(y1); y++) for (int x = Col(x0); x <= Col(x1); x++) if (this[x, y]) { sx += x; sy += y; n++; }
            return n == 0 ? null : new[] { Left + (sx / n + .5) * Cell, Top + (sy / n + .5) * Cell };
        }

        /// <summary>Takes over what was found in w x h cells from cx, cy. The cells hidden behind her (h0..h2, h1..h3, inclusive) cannot be seen, so they keep
        /// what was there before she came, unless the text beside them has just changed: then it has most likely changed behind her as well.</summary>
        public void Learn(int cx, int cy, int w, int h, bool[] found, int h0, int h1, int h2, int h3)
        {
            const int Reach = 3;
            for (int y = 0; y < h; y++)
            {
                int gy = cy + y; bool behind = gy >= h1 && gy <= h3 && h2 >= h0;
                bool seesL = behind && h0 - 1 >= cx && h0 - 1 < cx + w && h0 > 0, seesR = behind && h2 + 1 >= cx && h2 + 1 < cx + w && h2 < W - 1;
                bool wasL = seesL && this[h0 - 1, gy], wasR = seesR && this[h2 + 1, gy], isL = seesL && found[y * w + h0 - 1 - cx], isR = seesR && found[y * w + h2 + 1 - cx];
                for (int x = 0; x < w; x++) { int gx = cx + x; if (!(behind && gx >= h0 && gx <= h2)) this[gx, gy] = found[y * w + x]; }
                if (!behind) continue;
                if (isL && isR) { if (!wasL || !wasR) for (int x = h0; x <= h2; x++) this[x, gy] = true; }
                else if (isL && !wasL) for (int x = h0; x <= Math.Min(h2, h0 + Reach - 1); x++) this[x, gy] = true;
                else if (isR && !wasR) for (int x = h2; x >= Math.Max(h0, h2 - Reach + 1); x--) this[x, gy] = true;
                else if (seesL && seesR && !isL && !isR && (wasL || wasR)) for (int x = h0; x <= h2; x++) this[x, gy] = false;
            }
        }
    }

    /// <summary>Tells text from everything else by its texture: many thin strokes side by side on a plain background. It never works out which letters they are.</summary>
    sealed class TextFinder
    {
        const int Step = 28, Plain = 8;                  // a stroke stands out by this much (0-255); a plain pixel differs by less than that
        public bool[] Found = new bool[0];
        byte[] fine = new byte[0], small = new byte[0]; int[] flat = new int[0]; bool[] raw = new bool[0], busy = new bool[0], coarse = new bool[0];

        static void Room<T>(ref T[] a, int n) { if (a.Length < n) a = new T[n]; }

        /// <summary>px: rows of 0xRRGGBB. w and h are whole numbers of 3 cells. Pixels inside x0..x1, y0..y1 (exclusive) are ignored: she is in the way there.</summary>
        public void Find(int[] px, int w, int h, int cell, int x0, int y0, int x1, int y1)
        {
            int cw = w / cell, ch = h / cell, n = w * h; Room(ref fine, n); Room(ref Found, cw * ch); Room(ref busy, cw * ch); Room(ref small, n / 9); Room(ref coarse, cw * ch / 9);
            for (int i = 0; i < n; i++) { int p = px[i]; fine[i] = (byte)(((p >> 16 & 255) + 2 * (p >> 8 & 255) + (p & 255)) >> 2); }
            Pass(fine, w, h, cell, x0, y0, x1, y1, Found, busy);
            // headlines: the same again with everything a third of the size
            int sw = w / 3, sh = h / 3;
            for (int y = 0, o = 0; y < sh; y++) for (int x = 0; x < sw; x++, o++)
            { int q = y * 3 * w + x * 3; small[o] = (byte)((fine[q] + fine[q + 1] + fine[q + 2] + fine[q + w] + fine[q + w + 1] + fine[q + w + 2] + fine[q + 2 * w] + fine[q + 2 * w + 1] + fine[q + 2 * w + 2]) / 9); }
            Pass(small, sw, sh, cell, x0 / 3, y0 / 3, (x1 + 2) / 3, (y1 + 2) / 3, coarse, null);
            for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) if (busy[y * cw + x] && coarse[y / 3 * (cw / 3) + x / 3]) Found[y * cw + x] = true;
        }

        void Pass(byte[] l, int w, int h, int cell, int x0, int y0, int x1, int y1, bool[] found, bool[] marks)
        {
            int cw = w / cell, ch = h / cell, reach = cell * 3 / 2; Room(ref flat, cw * ch); Room(ref raw, cw * ch); Array.Clear(flat, 0, cw * ch);
            var turns = new int[cw]; var rows = new int[cw * ch];
            for (int y = 0; y < h; y++)
            {
                int o = y * w, up = y == 0 ? 0 : -w, r = y / cell * cw; bool cut = y >= y0 && y < y1; Array.Clear(turns, 0, cw);
                int best = l[o], at = 0, dir = 0, last = -999;
                for (int c = 0, x = 0; c < cw; c++) for (int end = x + cell; x < end; x++)
                {
                    int v = l[o + x];
                    if (cut && x >= x0 && x < x1) { best = v; at = x; dir = 0; last = -999; continue; }
                    int side = x == 0 ? 0 : v - l[o + x - 1], above = v - l[o + x + up]; if (side < Plain && side > -Plain && above < Plain && above > -Plain) flat[r + c]++;
                    // follow the brightness from peak to dip to peak
                    if (dir > 0 && v >= best || dir < 0 && v <= best) { best = v; at = x; }
                    else if (dir == 0) { if (v - best >= Step) { dir = 1; best = v; at = x; } else if (best - v >= Step) { dir = -1; best = v; at = x; } }
                    else if (dir > 0 ? best - v >= Step : v - best >= Step) { if (at - last <= reach) turns[at / cell]++; last = at; dir = -dir; best = v; at = x; }
                }
                if (dir != 0 && at - last <= reach) turns[at / cell]++;
                for (int c = 0; c < cw; c++) if (turns[c] >= 2) rows[r + c]++;
            }
            int need = Math.Max(2, cell / 4), all = cell * cell;
            for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++)
            {
                int i = y * cw + x, sum = 0, cnt = 0; for (int k = Math.Max(0, y - 1); k <= Math.Min(ch - 1, y + 1); k++) { if (Hidden(x, k, cell, x0, y0, x1, y1)) continue; sum += flat[k * cw + x]; cnt++; }
                raw[i] = rows[i] >= need && sum * 4 >= cnt * all && !Hidden(x, y, cell, x0, y0, x1, y1); if (marks != null) marks[i] = flat[i] * 20 < all * 19;
            }
            // one lonely cell is an icon or a line, not a word; a gap of one cell is a space between words
            for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++)
            {
                int i = y * cw + x; bool a = x > 0 && raw[i - 1], b = x < cw - 1 && raw[i + 1];
                found[i] = raw[i] ? a || b || Hidden(x - 1, y, cell, x0, y0, x1, y1) || Hidden(x + 1, y, cell, x0, y0, x1, y1) : a && b;
            }
        }
        static bool Hidden(int cx, int cy, int cell, int x0, int y0, int x1, int y1) { return cx * cell < x1 && (cx + 1) * cell > x0 && cy * cell < y1 && (cy + 1) * cell > y0; }
    }

    /// <summary>Glances at the screen now and then, on a thread of its own, to keep the map of the text fresh: often around her and the pointer, bit by bit elsewhere.
    /// The pixels live in one small buffer that the next glance overwrites. Nothing is saved or sent, and no letter is ever recognised.</summary>
    sealed class TextWatch : IDisposable
    {
        const int Usual = 400, Slow = 2000, Share = 15;                          // ms between glances, awake and asleep; rests 15 times as long as it worked
        struct Sight { public RECT Work; public double Dpi, H, X, Y, PX, PY; public bool Asleep, All; }
        readonly object gate = new object(); readonly AutoResetEvent wake = new AutoResetEvent(false); readonly TextFinder finder = new TextFinder(); Thread thread;
        volatile bool quit, on; volatile TextMap map; Sight sight; RECT her; bool herSeen, wasAll; volatile int frames; int next;
#if !MAC
        IntPtr dc, dib, old, bits; int bw, bh;
#endif
        int[] px = new int[0];
        public volatile string Error; public double LastMs;                                                     // what the last glance cost
        public TextMap Map { get { return on ? map : null; } }

        public void Start() { thread = new Thread(Run) { IsBackground = true, Name = "text", Priority = ThreadPriority.BelowNormal }; thread.Start(); }
        public void Dispose() { quit = true; wake.Set(); if (thread != null) thread.Join(800); }
        /// <summary>She is hidden or does not mind text: do nothing at all.</summary>
        public void Rest() { on = false; map = null; }

        /// <summary>Called for every picture. ink: the part of the screen her picture covers right now.</summary>
        public void Look(RECT work, Senses s, Brain b, bool all, RECT ink)
        {
            lock (gate)
            {
                sight = new Sight { Work = work, Dpi = s.Dpi, H = s.Height, X = b.X, Y = b.Y, PX = s.X, PY = s.Y, Asleep = b.Asleep, All = all };
                if (ink.R > ink.L) { if (!herSeen) { her = ink; herSeen = true; } else { her.L = Math.Min(her.L, ink.L); her.T = Math.Min(her.T, ink.T); her.R = Math.Max(her.R, ink.R); her.B = Math.Max(her.B, ink.B); } }
            }
            frames++; if (!on) { on = true; wake.Set(); } else if (all && !wasAll) wake.Set(); wasAll = all;
        }

        void Run()
        {
            var watch = new Stopwatch();
            try
            {
                int rest = -1;
                while (!quit)
                {
                    wake.WaitOne(on ? rest : -1); if (quit) break; if (!on) { rest = Usual; continue; }
                    Sight s; lock (gate) s = sight; watch.Reset(); Glance(s, watch); LastMs = watch.Elapsed.TotalMilliseconds;
                    rest = (int)Math.Max(s.Asleep ? Slow : Usual, LastMs * Share);
                }
            }
            catch (Exception e) { map = null; Error = e.ToString(); Trace.WriteLine(e); }              // without a map she simply does not mind text
            finally { Free(); }
        }

        void Glance(Sight s, Stopwatch busy)
        {
            int cell = (int)Math.Round(12 * s.Dpi); var m = map; bool fresh = false;
            if (m == null || m.Left != s.Work.L || m.Top != s.Work.T || m.Cell != cell || m.W != (s.Work.R - s.Work.L + cell - 1) / cell || m.H != (s.Work.B - s.Work.T + cell - 1) / cell)
            { m = new TextMap(s.Work.L, s.Work.T, s.Work.R, s.Work.B, cell); fresh = true; next = 0; }
            const int TW = 36, TH = 30; int across = (m.W + TW - 1) / TW, down = (m.H + TH - 1) / TH;      // tiles, in cells
            lock (gate) herSeen = false; if (!Wait(2)) return;
            if (fresh || s.All) for (int i = 0; i < across * down && !quit && on; i++) Read(m, i % across * TW, i / across * TH, TW, TH, busy);
            else
            {
                Around(m, s.X, s.Y - .5 * s.H, s.H, busy); if (!s.Asleep && Math.Abs(s.PX - s.X) + Math.Abs(s.PY - s.Y) > 1.5 * s.H) Around(m, s.PX, s.PY, s.H, busy);
                next = (next + 1) % (across * down); Read(m, next % across * TW, next / across * TH, TW, TH, busy);
            }
            if (on) map = m;
        }
        void Around(TextMap m, double x, double y, double h, Stopwatch busy)
        {
            int w = (int)Math.Ceiling(4.5 * h / m.Cell / 3) * 3, t = (int)Math.Ceiling(3.5 * h / m.Cell / 3) * 3; w = Math.Min(w, 72); t = Math.Min(t, 60);
            Read(m, (int)((x - m.Left) / m.Cell) - w / 2, (int)((y - m.Top) / m.Cell) - t / 2, w, t, busy);
        }
        /// <summary>Waits until she was drawn again, so that it is known where she was during a glance. False when that takes too long: then the glance is worth nothing.</summary>
        bool Wait(int pictures) { int f = frames; var w = Stopwatch.StartNew(); while (frames - f < pictures) { if (quit || !on || w.ElapsedMilliseconds > 400) return false; Thread.Sleep(3); } return true; }

        /// <summary>Reads w x h cells from cx, cy, moved so that they lie on the screen.</summary>
        void Read(TextMap m, int cx, int cy, int w, int h, Stopwatch busy)
        {
            // whole blocks of three cells; the strip past the right or bottom edge of the work area is the taskbar or another screen, which is harmless
            cx = Math.Max(0, Math.Min(cx, m.W - w)) / 3 * 3; cy = Math.Max(0, Math.Min(cy, m.H - h)) / 3 * 3; int c = m.Cell, pw = w * c, ph = h * c, x = m.Left + cx * c, y = m.Top + cy * c;
            busy.Start(); bool ok = Grab(x, y, pw, ph); busy.Stop(); if (!ok) return;
            RECT r; bool seen; lock (gate) { r = her; seen = herSeen; }
            if (seen && r.L - 2 * pw / 3 < x + pw && r.R + 2 * pw / 3 > x && r.T - 2 * ph / 3 < y + ph && r.B + 2 * ph / 3 > y) { if (!Wait(1)) return; lock (gate) { r = her; seen = herSeen; } }      // she may just have moved into the picture
            int pad = Math.Max(4, c / 2); if (!seen) r = new RECT(); else { r.L -= pad + x; r.T -= pad + y; r.R += pad - x; r.B += pad - y; }
            busy.Start(); finder.Find(px, pw, ph, c, r.L, r.T, r.R, r.B);
            int h0 = 0, h1 = 0, h2 = -1, h3 = -1; if (seen) { h0 = Math.Max(0, cx + Down(r.L, c)); h1 = Math.Max(0, cy + Down(r.T, c)); h2 = Math.Min(m.W - 1, cx + Down(r.R - 1, c)); h3 = Math.Min(m.H - 1, cy + Down(r.B - 1, c)); }
            m.Learn(cx, cy, w, h, finder.Found, h0, h1, h2, h3); busy.Stop();
        }
        static int Down(int a, int b) { return (int)Math.Floor(a / (double)b); }

#if MAC
        bool Grab(int x, int y, int w, int h) { return Eyes.Grab(x, y, w, h, ref px); }
        void Free() { }
#else
        bool Grab(int x, int y, int w, int h)
        {
            var screen = Native.GetDC(IntPtr.Zero); if (screen == IntPtr.Zero) return false;
            try
            {
                if (w > bw || h > bh)
                {
                    int nw = Math.Max(w, bw), nh = Math.Max(h, bh); Free(); var bi = new BITMAPINFO { Size = 40, Width = nw, Height = -nh, Planes = 1, BitCount = 32 };
                    dc = Native.CreateCompatibleDC(screen); dib = Native.CreateDIBSection(screen, ref bi, 0, out bits, IntPtr.Zero, 0); if (dib == IntPtr.Zero) { Free(); return false; }
                    old = Native.SelectObject(dc, dib); bw = nw; bh = nh;
                }
                if (!Native.BitBlt(dc, 0, 0, w, h, screen, x, y, 0xCC0020)) return false; Native.GdiFlush();
                if (px.Length < w * h) px = new int[w * h]; for (int r = 0; r < h; r++) Marshal.Copy(new IntPtr(bits.ToInt64() + (long)r * bw * 4), px, r * w, w); return true;
            }
            finally { Native.ReleaseDC(IntPtr.Zero, screen); }
        }
        void Free() { if (dc != IntPtr.Zero) { if (old != IntPtr.Zero) Native.SelectObject(dc, old); Native.DeleteDC(dc); } if (dib != IntPtr.Zero) Native.DeleteObject(dib); dc = dib = old = IntPtr.Zero; bw = bh = 0; }
#endif
    }
}
