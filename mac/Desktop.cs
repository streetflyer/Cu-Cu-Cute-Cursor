using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;

namespace MeowCursor
{
    /// <summary>A see-through window over the whole of one screen that lets every click pass, and the pictures that move about in it.
    /// Picture and place change in one go, so she glides without a tremble.</summary>
    sealed class Glasspane : IDisposable
    {
        /// <summary>One picture in the window.</summary>
        public sealed class Sheet : IDisposable
        {
            public Bitmap Canvas; public Graphics Gfx; public int AX, AY; public readonly IntPtr Layer; int w, h; bool shown;       // AX, AY: where the floor point sits in the picture
            public bool Shown { get { return shown; } }
            public Sheet(IntPtr root) { Layer = Mac.New("CALayer"); Mac.Set(Layer, "setAnchorPoint:", new CGPoint(0, 0)); Mac.Set(Layer, "setHidden:", true); Mac.Send(root, "addSublayer:", Layer); }
            /// <summary>Returns true when the picture is new and empty.</summary>
            public bool Fit(int side, int up, int down)
            {
                if (Canvas != null && w == side * 2 && h == up + down) return false; Free(); w = side * 2; h = up + down; AX = side; AY = up; Canvas = new Bitmap(w, h); Gfx = Graphics.FromImage(Canvas); return true;
            }
            /// <summary>x, y: the floor point from the top left of the window, in pixels; tall: the height of the window in points.</summary>
            public void Put(double x, double y, bool redrawn, double alpha, double scale, double tall)
            {
                if (redrawn) { Gfx.Flush(); var i = Mac.Image(Canvas); Mac.Send(Layer, "setContents:", i); Mac.CGImageRelease(i); Mac.Set(Layer, "setContentsScale:", scale); Mac.Set(Layer, "setBounds:", new CGRect(0, 0, w / scale, h / scale)); }
                Mac.Set(Layer, "setPosition:", new CGPoint((Math.Floor(x) - AX) / scale, tall - (Math.Floor(y) - AY + h) / scale)); Mac.SetFloat(Layer, "setOpacity:", (float)alpha);
                if (!shown) { Mac.Set(Layer, "setHidden:", false); shown = true; }
            }
            public void Hide() { if (shown) { Mac.Set(Layer, "setHidden:", true); shown = false; } }
            void Free() { if (Canvas == null) return; Gfx.Dispose(); Canvas.Dispose(); Canvas = null; }
            public void Dispose() { Free(); Mac.Send(Layer, "release"); }
        }

        readonly IntPtr window, root; public readonly Sheet Toy, Cat; bool shown, solid;
        public uint Number { get { return (uint)Mac.Send(window, "windowNumber"); } }
        public Glasspane()
        {
            window = Mac.NewPanel(new CGRect(0, 0, 100, 100)); Mac.Set(window, "setReleasedWhenClosed:", false); Mac.Set(window, "setOpaque:", false); Mac.Send(window, "setBackgroundColor:", Mac.Send(Mac.Class("NSColor"), "clearColor"));
            Mac.Set(window, "setHasShadow:", false); Mac.Set(window, "setIgnoresMouseEvents:", true); Mac.Set(window, "setHidesOnDeactivate:", false); Mac.Set(window, "setAnimationBehavior:", 2L);
            Mac.Set(window, "setLevel:", 102L);                          // just above menus
            Mac.Set(window, "setCollectionBehavior:", 1L | 1 << 4 | 1 << 6 | 1 << 8);      // on every desktop, stays put, not in the window switcher, also over full-screen programs
            var view = Mac.NewView(new CGRect(0, 0, 100, 100)); root = Mac.New("CALayer"); Mac.Send(view, "setLayer:", root); Mac.Set(view, "setWantsLayer:", true); Mac.Send(window, "setContentView:", view); Mac.Send(view, "release");
            Mac.Send(window, "setTitle:", Mac.Text("Cu-Cu-Cute-Cursor companion")); Toy = new Sheet(root); Cat = new Sheet(root);
        }
        public void Cover(CGRect cocoa) { Mac.SetFrame(window, cocoa); }
        public void Show() { if (!shown) { Mac.Send(window, "orderFrontRegardless"); shown = true; } }
        public void Hide() { if (shown) { Mac.Send(window, "orderOut:", IntPtr.Zero); shown = false; } }
        /// <summary>Whether it catches clicks. Only while the pointer is right on the yarn ball.</summary>
        public bool Solid { set { if (solid != value) { solid = value; Mac.Set(window, "setIgnoresMouseEvents:", !value); } } }
        public static void Begin() { Mac.Send(Mac.Class("CATransaction"), "begin"); Mac.Set(Mac.Class("CATransaction"), "setDisableActions:", true); }
        public static void End() { Mac.Send(Mac.Class("CATransaction"), "commit"); }
        public void Dispose() { Hide(); Toy.Dispose(); Cat.Dispose(); Mac.Send(window, "close"); Mac.Send(window, "release"); }
    }

    /// <summary>The characters and their toys on the desktop of a Mac. What src/Overlay.cs is on Windows: it feeds the brain with what happens and paints what comes out.
    /// Lives on the main thread, in step with the monitor. The brain counts in points, the pictures in pixels.</summary>
    sealed class Overlay
    {
        readonly Dictionary<string, Body> cast; Body body; readonly Motion motion; Studio studio; readonly Brain brain; readonly VolumeWatch volume = new VolumeWatch(); readonly TextWatch text = new TextWatch(); readonly Voice voice = new Voice();
        Settings settings; Glasspane pane; Mac.Beat beat; Mac.Screen[] screens = new Mac.Screen[0]; Mac.Screen screen; readonly Senses s = new Senses();
        readonly Stopwatch clock = Stopwatch.StartNew(); readonly Queue<string> wishes = new Queue<string>();
        double dt = .01, last, screensAt = -1, checkAt, toyDrawn = -1; bool full, holding, placed; uint left, right, middle, keys; bool counted;
        string dittoForm = "ditto"; double dittoNext = -1, poofAt = -9; readonly Random dittoRng = new Random();
        public event Action ToggleRequested;
        public string Error { get; private set; }
        public Brain Brain { get { return brain; } }
        public int Pictures;                                             // drawn so far
        public bool HotKey { get; private set; }
        public bool InStep { get { return beat.InStep; } }
        public TextMap Text { get { return text.Map; } }
        public string TextError { get { return text.Error; } }
        /// <summary>Asks her for a toy by name, or for a "meow".</summary>
        public void Ask(string what) { wishes.Enqueue(what); }

        public Overlay(Dictionary<string, Body> cast, Settings st)
        {
            this.cast = cast; settings = st.Clone(); body = PickBody(st.Character); motion = new Motion(body); brain = new Brain(body.Clips, Environment.TickCount);
        }
        Body PickBody(string id)
        {
            Body b; if (cast.TryGetValue(id, out b) || cast.TryGetValue(Settings.DefaultCharacter, out b)) return b;
            foreach (var v in cast.Values) return v; throw new InvalidOperationException("No character models loaded.");
        }
        public void Apply(Settings st) { settings = st.Clone(); }
        public void Start()
        {
            studio = new Studio(body); pane = new Glasspane(); Mac.WatchWheel(); HotKey = Mac.HotKey(delegate { var t = ToggleRequested; if (t != null) t(); });
            volume.Start(); voice.Start(); text.Start(); beat = new Mac.Beat(Step); beat.Pace(0, 0);
        }
        public void Stop()
        {
            if (beat == null) return; beat.Dispose(); beat = null; text.Dispose(); volume.Stop(); voice.Stop(); Pointer.Style = PointerStyle.Normal; pane.Dispose(); studio.Dispose();
        }

        void Step()
        {
            if (Error != null) return;
            try { Turn(); }
            catch (Exception e) { Error = e.ToString(); Console.Error.WriteLine(Error); Pointer.Style = PointerStyle.Normal; pane.Hide(); }
        }

        void Turn()
        {
            var st = settings; double now = clock.Elapsed.TotalSeconds;
            if (now > screensAt) { screensAt = now + 1; screens = Mac.Screens(); if (screens.Length == 0) return; if (screen != null) screen = Array.Find(screens, x => x.Id == screen.Id); if (screen != null) Cover(screen); }
            if (screens.Length == 0) return;
            if (now > checkAt) { checkAt = now + .5; full = Mac.Fullscreen(screens); }
            bool show = st.Enabled && !(st.HideFullscreen && full);
            Pointer.Style = show ? st.Pointing : PointerStyle.Normal; voice.Character = st.Character; voice.Level = show && st.Sound && !full ? st.Volume : 0;
            if (!show) { wishes.Clear(); pane.Solid = false; pane.Hide(); voice.Purr(false); text.Rest(); counted = false; Mac.TakeWheel(); last = now; beat.Pace(.1, 0); return; }

            var p = Mac.Mouse(); var on = At(placed ? new CGPoint(brain.X, brain.Y - s.Height / 2) : p); placed = true; if (screen == null || on.Id != screen.Id) Cover(on);
            screen = on; double scale = on.Scale, height = Math.Round((double)st.Size);
            s.X = p.X; s.Y = p.Y; s.Height = height; s.Dpi = 1; s.Toys = st.Toys; s.Dark = DateTime.Now.Hour >= 19 || DateTime.Now.Hour < 6;
            s.Left = on.Work.X; s.Top = on.Work.Y; s.Right = on.Work.X + on.Work.W; s.Bottom = on.Work.Y + on.Work.H; s.Text = st.JumpOffText ? text.Map : null;
            uint l = Mac.Count(Mac.LeftDown), r = Mac.Count(Mac.RightDown), m = Mac.Count(Mac.OtherDown), k = Mac.Count(Mac.KeyDown); bool held = Mac.LeftHeld(), pressed = counted && l != left;
            bool ball = Ball(p, height); pane.Solid = ball || holding; bool grab = pressed && ball && held && !holding;
            s.LeftDown = pressed && !grab; s.RightDown = counted && r != right; s.MiddleDown = counted && m != middle; s.Typing = counted && k != keys; s.LeftHeld = held; left = l; right = r; middle = m; keys = k; counted = true;
            s.Wheel = Mac.TakeWheel(); s.Volume = volume.TakeChange(); s.Busy = false;          // macOS does not tell anybody when it shows its waiting pointer

            string wish; if (wishes.TryDequeue(out wish))
            {
                if (wish == "preview-iyada") { if (st.Character == "momonga") voice.Play("iyada"); }
                else if (wish == "transform" && st.Character == "ditto") DittoTransform(st, now, true);
                else if (wish == "revert" && st.Character == "ditto") { if (dittoForm != "ditto") { dittoForm = "ditto"; poofAt = now; } dittoNext = now + 22 + dittoRng.NextDouble() * 18; }
                else if (wish.StartsWith("ditto:") && st.Character == "ditto")
                {
                    var to = wish.Substring(6); if (to == "ditto" || st.DittoForms.Contains(to)) { if (dittoForm != to) { dittoForm = to; poofAt = now; } dittoNext = now + 26 + dittoRng.NextDouble() * 20; }
                }
                else brain.Ask(wish);
            }
            if (grab) { brain.Hold(true); holding = true; } else if (holding && !held) { brain.Hold(false); holding = false; }
            double raw = Math.Min(.1, now - last); last = now; dt += (raw - dt) * (Math.Abs(raw - dt) < .3 * dt ? .06 : .5);      // even steps look smoother than a jittery clock
            if (st.Character != "ditto") { dittoForm = "ditto"; dittoNext = -1; }
            else
            {
                if (dittoNext < 0) dittoNext = now + 12 + dittoRng.NextDouble() * 14;
                if (dittoForm != "ditto" && !st.DittoForms.Contains(dittoForm)) DittoTransform(st, now, false);
                else if (dittoForm != "ditto" && (brain.Name == "startle" || brain.Name == "dizzy")) { dittoForm = "ditto"; poofAt = now; dittoNext = now + 18 + dittoRng.NextDouble() * 18; }
                else if (now > dittoNext && st.DittoForms.Count > 0 && !brain.Asleep && !brain.InBox && brain.Doing != "chase") DittoTransform(st, now, false);
            }
            string id = st.Character == "ditto" ? dittoForm : st.Character; var want = PickBody(id); if (want != body) { body = want; motion.Use(body); brain.Use(body.Clips); }
            float u = (float)(height / Body.Standing); brain.Step(dt, s); motion.Step(dt, brain, u);
            foreach (var sound in brain.Sounds) voice.Play(sound); brain.Sounds.Clear(); voice.Purr(brain.Name == "purr");

            Fade(st, dt, height); Glasspane.Begin(); DrawToy(on, u * (float)scale); DrawCat(on, st, id, now, u * (float)scale); Glasspane.End(); pane.Show(); Pictures++;
            Eyes.Window = pane.Number; if (st.JumpOffText || st.FadeOnText) text.Look(new RECT { L = (int)s.Left, T = (int)s.Top, R = (int)s.Right, B = (int)s.Bottom }, s, brain, brain.Doing == "notice", new RECT()); else text.Rest();      // the watcher looks behind her window, so she is never in the way
            beat.Pace(brain.Asleep ? 1 / 30.0 : 0, on.Id);                                 // a sleeping cat needs very little
        }

        /// <summary>The screen a point is on, or the nearest one.</summary>
        Mac.Screen At(CGPoint p)
        {
            Mac.Screen best = null; double far = double.MaxValue;
            foreach (var x in screens) { double dx = Math.Max(0, Math.Max(x.All.X - p.X, p.X - x.All.X - x.All.W)), dy = Math.Max(0, Math.Max(x.All.Y - p.Y, p.Y - x.All.Y - x.All.H)), d = dx * dx + dy * dy; if (d < far) { far = d; best = x; } }
            return best;
        }
        void Cover(Mac.Screen x) { pane.Cover(new CGRect(x.All.X, screens[0].All.H - x.All.Y - x.All.H, x.All.W, x.All.H)); toyDrawn = -1; }
        /// <summary>The pointer is right on the yarn ball, the only thing that can be picked up.</summary>
        bool Ball(CGPoint p, double height)
        {
            var t = brain.Toy; if (t == null || t.Kind != Toy.Yarn || t.Leaving || t.Pop < .5) return false; double u = height / Body.Standing, r = .2 * u, dx = p.X - t.X, dy = p.Y - (t.Y - .15 * u); return dx * dx + dy * dy < r * r;
        }

        void DittoTransform(Settings st, double now, bool manual)
        {
            var pool = new List<string>(); foreach (var id in CharacterInfo.DittoTargets) if (st.DittoForms.Contains(id) && id != dittoForm) pool.Add(id);
            string next = pool.Count > 0 && (manual || dittoForm == "ditto" || dittoRng.NextDouble() < 0.72) ? pool[dittoRng.Next(pool.Count)] : "ditto";
            if (next != dittoForm) { dittoForm = next; poofAt = now; } dittoNext = now + 22 + dittoRng.NextDouble() * 20;
        }

        double solid = 1; bool faded;                                    // solid: 1 is not see-through at all
        public double Solid { get { return solid; } }
        /// <summary>Lets the text behind her shine through while she is on it.</summary>
        void Fade(Settings st, double dt, double height)
        {
            var m = st.FadeOnText ? text.Map : null; faded = m != null && m.Under(brain.X, brain.Y, height) >= (faded ? 1 : 3);
            double to = faded ? st.TextOpacity / 100.0 : 1; solid += (to - solid) * (1 - Math.Exp(-dt / .07)); if (Math.Abs(to - solid) < .004) solid = to;
        }
        void DrawCat(Mac.Screen on, Settings st, string id, double now, float u)
        {
            var c = pane.Cat; c.Fit((int)Math.Ceiling(1.5 * u) + 3, (int)Math.Ceiling(1.75 * u) + 3, (int)Math.Ceiling(.8 * u) + 3); c.Gfx.Clear(Color.Transparent); double x = (brain.X - on.All.X) * on.Scale, y = (brain.Y - on.All.Y) * on.Scale;
            Scene.Cat(c.Gfx, studio, motion, st.CoatFor(id), brain, c.AX + x - Math.Floor(x), c.AY + y - Math.Floor(y), u, st.Character == "ditto" && id != "ditto", (float)((now - poofAt) / .48), st.Shading, on.Scale); c.Put(x, y, true, solid, on.Scale, on.All.H);
        }
        void DrawToy(Mac.Screen on, float u)
        {
            var t = brain.Toy; var c = pane.Toy; if (t == null) { c.Hide(); toyDrawn = -1; return; }
            if (c.Fit((int)Math.Ceiling(.85 * u), (int)Math.Ceiling(1.05 * u), (int)Math.Ceiling(.45 * u))) toyDrawn = -1;
            double x = (t.X - on.All.X) * on.Scale, y = (t.Y - on.All.Y) * on.Scale, fx = x - Math.Floor(x), fy = y - Math.Floor(y), look = t.Turn * 50 + t.Pop * 1000 + fx * 7 + fy * 11 + (t.FacesLeft ? 1e6 : 0) + (int)t.Kind * 1e7; bool redraw = Math.Abs(look - toyDrawn) > .1;
            if (redraw) { toyDrawn = look; c.Gfx.Clear(Color.Transparent); Scene.Toy(c.Gfx, t, c.AX + (float)fx, c.AY + (float)fy, u); }
            c.Put(x, y, redraw, 1, on.Scale, on.All.H);
        }
    }
}
