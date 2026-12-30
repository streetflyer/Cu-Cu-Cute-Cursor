using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Diagnostics;

namespace MeowCursor
{
#if !MAC                                     // the Mac version has windows of its own: mac/Desktop.cs
    /// <summary>One see-through window and the picture shown in it.</summary>
    sealed class Layer : IDisposable
    {
        public IntPtr Hwnd; public Bitmap Canvas; public Graphics Gfx; public int AX, AY;      // AX, AY: where the floor point sits in the picture
        IntPtr dc, dib, old, bits; int w, h, px = int.MinValue, py; bool shown;
        public bool Shown { get { return shown; } }
        /// <summary>Returns true when the picture is new and empty.</summary>
        public bool Fit(int side, int up, int down)
        {
            if (Canvas != null && w == side * 2 && h == up + down) return false;
            Free(); w = side * 2; h = up + down; AX = side; AY = up;
            var bi = new BITMAPINFO { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 };
            var screen = Native.GetDC(IntPtr.Zero); dc = Native.CreateCompatibleDC(screen); dib = Native.CreateDIBSection(screen, ref bi, 0, out bits, IntPtr.Zero, 0); Native.ReleaseDC(IntPtr.Zero, screen);
            if (dib == IntPtr.Zero) throw new OutOfMemoryException("canvas");
            old = Native.SelectObject(dc, dib); Canvas = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits); Gfx = Graphics.FromImage(Canvas); return true;
        }
        public void Put(double x, double y, bool redrawn, byte alpha)
        {
            int nx = (int)Math.Floor(x) - AX, ny = (int)Math.Floor(y) - AY;
            if (redrawn || px == int.MinValue)
            {
                Gfx.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
                var pos = new POINT(nx, ny); var size = new SIZE(w, h); var zero = new POINT(0, 0); var bl = new BLENDFUNCTION { Alpha = alpha, Format = 1 };
                Native.UpdateLayeredWindow(Hwnd, IntPtr.Zero, ref pos, ref size, dc, ref zero, 0, ref bl, 2);
            }
            else if (nx != px || ny != py) Native.SetWindowPos(Hwnd, IntPtr.Zero, nx, ny, 0, 0, 0x1 | 0x4 | 0x10 | 0x400);
            px = nx; py = ny; if (!shown) { Native.ShowWindow(Hwnd, 8); shown = true; }
        }
        /// <summary>The part of the screen that anything is painted on, to within two pixels.</summary>
        public RECT Ink()
        {
            if (!shown || Canvas == null) return new RECT(); int t = 0, b = h - 1, l = 0, r = w - 1;
            while (t < h && !Any(0, w, t, true)) t += 2; if (t >= h) return new RECT(); while (b > t && !Any(0, w, b, true)) b -= 2; while (l < w && !Any(t, b + 1, l, false)) l += 2; while (r > l && !Any(t, b + 1, r, false)) r -= 2;
            return new RECT { L = px + l - 2, T = py + t - 2, R = px + r + 3, B = py + b + 3 };
        }
        bool Any(int from, int to, int at, bool row) { for (int i = from; i < to; i += 2) if (Marshal.ReadInt32(bits, (row ? at * w + i : i * w + at) * 4) != 0) return true; return false; }
        public void Hide() { if (shown) { Native.ShowWindow(Hwnd, 0); shown = false; } }
        void Free() { if (Canvas == null) return; Gfx.Dispose(); Canvas.Dispose(); Canvas = null; Native.SelectObject(dc, old); Native.DeleteObject(dib); Native.DeleteDC(dc); px = int.MinValue; }
        public void Dispose() { if (Hwnd != IntPtr.Zero) Native.DestroyWindow(Hwnd); Free(); }
    }

#endif
    /// <summary>Paints the cat and the toys at a floor point.</summary>
    static class Scene
    {
        public static bool Boxed(Brain b) { return b.InBox && b.Toy != null && b.Toy.Kind == MeowCursor.Toy.Box; }
        public static void Cat(Graphics g, Studio studio, Motion m, Coat coat, Brain b, double x, double y, float u, bool dittoFace = false, float poof = 0f, bool shading = true, double pixels = 1)
        {
            float ox = 0, oy = 0; bool boxed = Boxed(b); double cy = y + b.Sink * u; int ix = (int)Math.Floor(x), iy = (int)Math.Floor(cy);
            if (boxed) { ox = (float)((b.Toy.X - b.X) * pixels); oy = (float)((b.Toy.Y - b.Y) * pixels); if (b.Sink > 0) g.SetClip(new RectangleF((float)x - 4 * u, (float)y - 6 * u, 8 * u, 6 * u + oy)); }
            Fx.Magic(g, m, b.Clock, (float)x, (float)y, u);
            var pic = studio.Draw(m, coat, u, x - ix, cy - iy, dittoFace, shading); g.DrawImageUnscaled(pic, ix - studio.AX, iy - studio.AY);
            if (boxed) { g.ResetClip(); Toys.Draw(g, MeowCursor.Toy.Box, (float)x + ox, (float)y + oy, u, 0, true); }        // the front wall hides her legs
            if (Fx.Has(b.Name)) Fx.Draw(g, b.Name, b.T, b.Length, m, b.Clock, (float)x, (float)y, u);
            if (poof > 0f && poof < 1f) Fx.DrawPoof(g, poof, (float)x, (float)y, u);
        }
        public static void Toy(Graphics g, ToyState t, float x, float y, float u)
        {
            double q = t.Pop, pop = t.Leaving ? q : 1 + 2.7 * Math.Pow(q - 1, 3) + 1.7 * Math.Pow(q - 1, 2);                       // jumps up a little too big, then settles
            if (pop > .05) for (int half = 0; half < 2; half++) Toys.Draw(g, t.Kind, x, y, (float)(u * pop), t.Turn, half == 1, t.FacesLeft);
        }
    }

#if !MAC
    /// <summary>The cat and her toys on the desktop: see-through, click-through, always on top, redrawn in step with the monitor. Only the yarn ball can be picked up.</summary>
    sealed class Overlay
    {
        const int WS_EX = 0x80000 | 0x20 | 0x8 | 0x80 | 0x08000000;     // layered, transparent to clicks, topmost, no taskbar button, never active
        const uint WM_INPUT = 0xFF, WM_HOTKEY = 0x312;

        readonly Dictionary<string, Body> cast; Body body; readonly Motion motion; Studio studio; readonly Brain brain; readonly VolumeWatch volume = new VolumeWatch(); readonly TextWatch text = new TextWatch();
        volatile Settings settings; volatile bool quit; Thread thread;
        WndProc proc; readonly Layer cat = new Layer(), toy = new Layer(); readonly Voice voice = new Voice();
        bool ldown, rdown, mdown, lheld, hotkeyRegistered, hotkeyHeld; int wheel; string error; double toyDrawn = -1, mouseAt = -9, typedAt = -1; uint lastInput; int toyStyle = -1; bool grabbed, dropped;
        string dittoForm = "ditto"; double dittoNext = -1, poofAt = -9; readonly Random dittoRng = new Random();
        readonly Stopwatch clock = Stopwatch.StartNew(); readonly System.Collections.Concurrent.ConcurrentQueue<string> wishes = new System.Collections.Concurrent.ConcurrentQueue<string>();
        IntPtr busyA, busyB;
        public event Action ToggleRequested;
        public string Error { get { return error; } }
        public Brain Brain { get { return brain; } }
        /// <summary>Asks her for a toy by name, or for a "meow".</summary>
        public void Ask(string what) { wishes.Enqueue(what); }

        public Overlay(Body b, Settings st) : this(new Dictionary<string, Body> { { b.Id, b } }, st) { }
        public Overlay(Dictionary<string, Body> cast, Settings st)
        {
            this.cast = cast; settings = st.Clone();
            body = PickBody(st.Character);
            motion = new Motion(body); brain = new Brain(body.Clips, Environment.TickCount);
        }
        Body PickBody(string id)
        {
            Body b;
            if (cast.TryGetValue(id, out b)) return b;
            if (cast.TryGetValue(Settings.DefaultCharacter, out b)) return b;
            foreach (var v in cast.Values) return v;
            throw new InvalidOperationException("No character models loaded.");
        }
        public void Apply(Settings s) { settings = s.Clone(); }
        public void Start() { volume.Start(); voice.Start(); text.Start(); thread = new Thread(Run) { IsBackground = true, Name = "cat", Priority = ThreadPriority.AboveNormal }; thread.SetApartmentState(ApartmentState.STA); thread.Start(); }
        public void Stop() { quit = true; text.Dispose(); volume.Stop(); voice.Stop(); if (thread != null) thread.Join(1500); Pointer.Style = PointerStyle.Normal; }

        void Run()
        {
            try { Create(); studio = new Studio(body); Loop(); }
            catch (Exception e) { error = e.ToString(); Trace.WriteLine(error); }
            finally { Pointer.Style = PointerStyle.Normal; if (hotkeyRegistered && cat.Hwnd != IntPtr.Zero) Native.UnregisterHotKey(cat.Hwnd, 1); cat.Dispose(); toy.Dispose(); if (studio != null) studio.Dispose(); }
        }

        void Create()
        {
            proc = Proc;
            var c = new WNDCLASSEX { cbSize = Marshal.SizeOf(typeof(WNDCLASSEX)), lpfnWndProc = Marshal.GetFunctionPointerForDelegate(proc), hInstance = Native.GetModuleHandle(null), lpszClassName = "MeowCursorCat" };
            Native.RegisterClassEx(ref c);
            var hwnd = cat.Hwnd = Native.CreateWindowEx(WS_EX, "MeowCursorCat", "Cu-Cu-Cute-Cursor", unchecked((int)0x80000000), 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, c.hInstance, IntPtr.Zero);
            toy.Hwnd = Native.CreateWindowEx(WS_EX, "MeowCursorCat", "Cu-Cu-Cute-Cursor toy", unchecked((int)0x80000000), 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, c.hInstance, IntPtr.Zero);
            if (hwnd == IntPtr.Zero || toy.Hwnd == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
            // raw input only listens; unlike a mouse hook it can never slow the real mouse down
            var d = new[] { new RAWINPUTDEVICE { UsagePage = 1, Usage = 2, Flags = 0x100, Target = hwnd } };
            if (!Native.RegisterRawInputDevices(d, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)))) throw new System.ComponentModel.Win32Exception();
            hotkeyRegistered = Native.RegisterHotKey(hwnd, 1, 0x4000 | 1 | 2, 0x4D);        // Ctrl+Alt+M, no repeat; falls back to GetAsyncKeyState if NVIDIA/Discord holds it
            busyA = Native.LoadCursor(IntPtr.Zero, (IntPtr)32514); busyB = Native.LoadCursor(IntPtr.Zero, (IntPtr)32650);
        }

        readonly byte[] raw = new byte[128];
        IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l)
        {
            if (m == WM_HOTKEY) { var t = ToggleRequested; if (t != null) t(); return IntPtr.Zero; }
            if (h == toy.Hwnd && h != IntPtr.Zero)                        // only the yarn ball ever lets clicks reach this window
            {
                if (m == 0x201) { Native.SetCapture(h); grabbed = true; return IntPtr.Zero; }
                if (m == 0x202 || m == 0x215) { if (m == 0x202) Native.ReleaseCapture(); dropped = true; return IntPtr.Zero; }
                if (m == 0x21) return (IntPtr)3;                          // clicking it never takes the keyboard away from your work
            }
            if (m == WM_INPUT)
            {
                mouseAt = clock.Elapsed.TotalSeconds;
                uint size = (uint)raw.Length; int head = 8 + 2 * IntPtr.Size;
                if (Native.GetRawInputData(l, 0x10000003, raw, ref size, (uint)head) != uint.MaxValue && BitConverter.ToInt32(raw, 0) == 0)
                {
                    int f = BitConverter.ToUInt16(raw, head + 4); short data = BitConverter.ToInt16(raw, head + 6);
                    if ((f & 1) != 0) { ldown = true; lheld = true; }
                    if ((f & 2) != 0) lheld = false;
                    if ((f & 4) != 0) rdown = true;
                    if ((f & 16) != 0) mdown = true;
                    if ((f & 0x400) != 0) wheel += data;
                }
            }
            return Native.DefWindowProc(h, m, w, l);
        }

        void Loop()
        {
            double dt = .01, last = clock.Elapsed.TotalSeconds, topAt = 0, checkAt = 0; bool covered = false, full = false; var s = new Senses();
            IntPtr mon = IntPtr.Zero; double dpi = 1; var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) }; bool placed = false;
            while (!quit)
            {
                MSG m; while (Native.PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) Native.DispatchMessage(ref m);
                if (!hotkeyRegistered)
                {
                    bool down = (Native.GetAsyncKeyState(0x11) & 0x8000) != 0 && (Native.GetAsyncKeyState(0x12) & 0x8000) != 0 && (Native.GetAsyncKeyState(0x4D) & 0x8000) != 0;
                    if (down && !hotkeyHeld) { var t = ToggleRequested; if (t != null) t(); }
                    hotkeyHeld = down;
                }
                var st = settings; double now = clock.Elapsed.TotalSeconds;
                if (now > checkAt) { checkAt = now + .5; full = Fullscreen(); covered = st.HideFullscreen && full; }
                bool show = st.Enabled && !covered;
                Pointer.Style = show ? st.Pointing : PointerStyle.Normal; voice.Character = st.Character; voice.Level = show && st.Sound && !full ? st.Volume : 0;
                if (!show)
                {
                    string gone; while (wishes.TryDequeue(out gone)) { } cat.Hide(); toy.Hide(); voice.Purr(false); text.Rest();
                    ldown = rdown = mdown = false; wheel = 0; last = now;
                    Native.MsgWaitForMultipleObjects(0, IntPtr.Zero, false, hotkeyRegistered ? 200u : 40u, 0x4FF); continue;
                }
                POINT p; if (!Native.GetCursorPos(out p)) { Thread.Sleep(50); last = clock.Elapsed.TotalSeconds; continue; }        // locked screen
#if LIVECHECK
                if (ProbeTarget != null) p = ProbeTarget();
#endif
                var ci = new CURSORINFO { cbSize = Marshal.SizeOf(typeof(CURSORINFO)) }; bool gotCursor = Native.GetCursorInfo(ref ci);
                var at = Native.MonitorFromPoint(placed ? new POINT((int)brain.X, (int)(brain.Y - s.Height / 2)) : p, 2); placed = true;     // the screen she is on
                if (at != mon)
                {
                    mon = at; Native.GetMonitorInfo(mon, ref mi); uint dx, dy;
                    dpi = Native.GetDpiForMonitor(mon, 0, out dx, out dy) == 0 ? dx / 96.0 : 1;
                }
                else if (now > topAt) Native.GetMonitorInfo(mon, ref mi);
                double height = Math.Round(st.Size * dpi);
                s.X = p.X; s.Y = p.Y; s.Height = height; s.Dpi = dpi; s.Toys = st.Toys; s.Dark = DateTime.Now.Hour >= 19 || DateTime.Now.Hour < 6;
                s.Left = mi.Work.L; s.Top = mi.Work.T; s.Right = mi.Work.R; s.Bottom = mi.Work.B;
                s.Busy = gotCursor && (ci.hCursor == busyA || ci.hCursor == busyB);
                s.Typing = Typed(now); s.Text = st.JumpOffText ? text.Map : null;
                s.LeftDown = ldown && !grabbed; s.RightDown = rdown; s.MiddleDown = mdown; s.LeftHeld = lheld; s.Wheel = wheel; s.Volume = volume.TakeChange();
#if LIVECHECK
                if (Interlocked.Exchange(ref ProbeClick,0)==1) s.LeftDown=true;
#endif
                ldown = rdown = mdown = false; wheel = 0;
                string wish; if (wishes.TryDequeue(out wish))
                {
                    if (wish=="preview-iyada" && st.Character=="momonga") voice.Play("iyada");
                    else if (wish == "transform" && st.Character == "ditto") DittoTransform(st, now, true);
                    else if (wish == "revert" && st.Character == "ditto") { if (dittoForm != "ditto") { dittoForm = "ditto"; poofAt = now; } dittoNext = now + 22 + dittoRng.NextDouble() * 18; }
                    else if (wish.StartsWith("ditto:") && st.Character == "ditto")
                    {
                        var tgt = wish.Substring(6);
                        if (tgt == "ditto" || st.DittoForms.Contains(tgt)) { if (dittoForm != tgt) { dittoForm = tgt; poofAt = now; } dittoNext = now + 26 + dittoRng.NextDouble() * 20; }
                    }
                    else brain.Ask(wish);
                }
                if (grabbed) { brain.Hold(true); grabbed = false; }
                if (dropped) { brain.Hold(false); dropped = false; }
                double raw = Math.Min(.1, now - last); last = now; dt += (raw - dt) * (Math.Abs(raw - dt) < .3 * dt ? .06 : .5);      // even steps look smoother than a jittery clock
                // Ditto Transform gimmick: auto-transform among checked forms, revert if startled/dizzy or unchecked!
                if (st.Character != "ditto") { dittoForm = "ditto"; dittoNext = -1; }
                else
                {
                    if (dittoNext < 0) dittoNext = now + 12 + dittoRng.NextDouble() * 14;
                    if (dittoForm != "ditto" && !st.DittoForms.Contains(dittoForm)) DittoTransform(st, now, false);
                    else if (dittoForm != "ditto" && (brain.Name == "startle" || brain.Name == "dizzy")) { dittoForm = "ditto"; poofAt = now; dittoNext = now + 18 + dittoRng.NextDouble() * 18; }
                    else if (now > dittoNext && st.DittoForms.Count > 0 && !brain.Asleep && !brain.InBox && brain.Doing != "chase") DittoTransform(st, now, false);
                }
                string activeId = st.Character == "ditto" ? dittoForm : st.Character;
                var wantBody = PickBody(activeId); if (wantBody != body) { body = wantBody; motion.Use(body); brain.Use(body.Clips); }
                float u = (float)(height / Body.Standing); brain.Step(dt, s); motion.Step(dt, brain, u);
                foreach (var sound in brain.Sounds) voice.Play(sound); brain.Sounds.Clear(); voice.Purr(brain.Name == "purr");

                Fade(st, dt, height); DrawToy(u); DrawCat(st, activeId, now, u); Pictures++;
                if (st.JumpOffText || st.FadeOnText) text.Look(mi.Work, s, brain, brain.Doing == "notice", Painted()); else text.Rest();
                if (now > topAt)                                          // stay above menus that opened later, toy just below the cat
                {
                    topAt = now + .25; Native.SetWindowPos(cat.Hwnd, (IntPtr)(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x400);
                    if (toy.Shown) Native.SetWindowPos(toy.Hwnd, cat.Hwnd, 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x400);
                }

                if (brain.Asleep) Native.MsgWaitForMultipleObjects(0, IntPtr.Zero, false, 33, 0x4FF);            // a sleeping cat needs very little
                else if (Native.DwmFlush() != 0) Thread.Sleep(8);
            }
        }

        /// <summary>What she and her toy cover, so that the text watcher does not take her own outlines for letters.</summary>
        RECT Painted()
        {
            var a = cat.Ink(); if (!toy.Shown) return a; var b = toy.Ink(); if (b.R <= b.L) return a; if (a.R <= a.L) return b;
            return new RECT { L = Math.Min(a.L, b.L), T = Math.Min(a.T, b.T), R = Math.Max(a.R, b.R), B = Math.Max(a.B, b.B) };
        }

        /// <summary>True when something other than the mouse was used. Windows only tells when that was, so the app cannot know which key.</summary>
        bool Typed(double now)
        {
            var i = new LASTINPUTINFO { Size = 8 }; if (!Native.GetLastInputInfo(ref i)) return false;
            if (i.Tick != lastInput) { if (lastInput != 0 && typedAt < 0) typedAt = now; lastInput = i.Tick; }
            if (typedAt < 0 || now - typedAt < .1) return false;                    // a moment for the mouse to own up
            bool mouse = mouseAt > typedAt - .15; typedAt = -1; return !mouse;
        }

        void DittoTransform(Settings st, double now, bool manual)
        {
            var pool = new List<string>();
            foreach (var id in CharacterInfo.DittoTargets) if (st.DittoForms.Contains(id) && id != dittoForm) pool.Add(id);
            string next = "ditto";
            if (pool.Count > 0 && (manual || dittoForm == "ditto" || dittoRng.NextDouble() < 0.72))
                next = pool[dittoRng.Next(pool.Count)];
            else if (st.DittoForms.Count == 0) next = "ditto";
            if (next != dittoForm) { dittoForm = next; poofAt = now; }
            dittoNext = now + 22 + dittoRng.NextDouble() * 20;
        }

        double solid = 1; bool faded;                                    // solid: 1 is not see-through at all
        /// <summary>Lets the text behind her shine through while she is on it.</summary>
        void Fade(Settings st, double dt, double height)
        {
            var m = st.FadeOnText ? text.Map : null; faded = m != null && m.Under(brain.X, brain.Y, height) >= (faded ? 1 : 3);
            double to = faded ? st.TextOpacity / 100.0 : 1; solid += (to - solid) * (1 - Math.Exp(-dt / .07)); if (Math.Abs(to - solid) < .004) solid = to;
        }

        void DrawCat(Settings st, string activeId, double now, float u)
        {
            cat.Fit((int)Math.Ceiling(1.5 * u) + 3, (int)Math.Ceiling(1.75 * u) + 3, (int)Math.Ceiling(.8 * u) + 3); cat.Gfx.Clear(Color.Transparent);
            bool dittoFace = st.Character == "ditto" && activeId != "ditto";
            float poof = (float)((now - poofAt) / .48);
            Scene.Cat(cat.Gfx, studio, motion, st.CoatFor(activeId), brain, cat.AX + brain.X - Math.Floor(brain.X), cat.AY + brain.Y - Math.Floor(brain.Y), u, dittoFace, poof, st.Shading); cat.Put(brain.X, brain.Y, true, (byte)Math.Round(255 * solid));
        }

        void DrawToy(float u)
        {
            var t = brain.Toy; if (t == null) { toy.Hide(); toyDrawn = -1; return; }
            if (toy.Fit((int)Math.Ceiling(.85 * u), (int)Math.Ceiling(1.05 * u), (int)Math.Ceiling(.45 * u))) toyDrawn = -1;
            int style = t.Kind == Toy.Yarn && !t.Leaving ? WS_EX & ~0x20 : WS_EX; if (style != toyStyle) { toyStyle = style; Native.SetWindowLong(toy.Hwnd, -20, style); }
            double fx = t.X - Math.Floor(t.X), fy = t.Y - Math.Floor(t.Y), look = t.Turn * 50 + t.Pop * 1000 + fx * 7 + fy * 11 + (t.FacesLeft ? 1e6 : 0) + (int)t.Kind * 1e7; bool redraw = Math.Abs(look - toyDrawn) > .1;
            if (redraw) { toyDrawn = look; toy.Gfx.Clear(Color.Transparent); Scene.Toy(toy.Gfx, t, toy.AX + (float)fx, toy.AY + (float)fy, u); }
            toy.Put(t.X, t.Y, redraw, 255);
        }
#if LIVECHECK
        internal Func<POINT> ProbeTarget;
        internal int ProbeClick;
        internal double Solid { get { return solid; } }
        internal double TextCost { get { return text.LastMs; } }
        internal string TextError { get { return text.Error; } }
        internal int TextCells() { var m = text.Map; return m == null ? -1 : m.Count(-1e6, -1e6, 1e6, 1e6); }
#endif
        public volatile int Pictures;                                    // drawn so far
        public IntPtr CatWindow { get { return cat.Hwnd; } }
        public IntPtr ToyWindow { get { return toy.Hwnd; } }

        static bool Fullscreen()
        {
            var f = Native.GetForegroundWindow(); RECT r; if (f == IntPtr.Zero || !Native.GetWindowRect(f, out r)) return false;
            var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) }; if (!Native.GetMonitorInfo(Native.MonitorFromWindow(f, 2), ref mi)) return false;
            if (r.L > mi.Monitor.L || r.T > mi.Monitor.T || r.R < mi.Monitor.R || r.B < mi.Monitor.B) return false;
            if (Native.IsZoomed(f) && (Native.GetWindowLong(f, -16) & 0xC00000) == 0xC00000) return false;      // merely maximised over a hidden taskbar
            var n = new StringBuilder(64); Native.GetClassName(f, n, 64); var c = n.ToString();
            return c != "Progman" && c != "WorkerW" && c != "XamlExplorerHostIslandWindow" && c != "Windows.UI.Core.CoreWindow" && c != "MultitaskingViewFrame";
        }
    }
#endif
}
