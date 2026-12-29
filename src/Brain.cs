using System;
using System.Collections.Generic;
using System.Linq;

namespace MeowCursor
{
    /// <summary>What happened since the last tick.</summary>
    sealed class Senses
    {
        public double X, Y;                              // pointer
        public double Height = 88, Dpi = 1;              // cat height in px; screen scaling
        public double Left = -1e9, Top = -1e9, Right = 1e9, Bottom = 1e9;    // the screen she is on
        public bool Busy;                                // Windows shows its waiting pointer
        public bool Typing;                              // some key was pressed; never which one
        public bool Toys = true;                         // may toys pop up
        public bool LeftDown, RightDown, MiddleDown;     // pressed this tick
        public bool LeftHeld;
        public int Wheel;                                // notches * 120, + is away from you
        public bool Dark;                                // it is evening or night outside
        public bool Volume;                              // system volume just changed
        public TextMap Text;                             // where the text is on her screen; null when she is not to jump off it
    }

    /// <summary>A toy lying, rolling or flying about. Speeds are px per second.</summary>
    sealed class ToyState
    {
        public Toy Kind; public double X, Y, VX, VY, Turn, Pop, Life = 8, Age; public bool Held, Leaving, FacesLeft;
        internal double AimX, AimY, Think; internal bool Alive;       // Alive: the wind-up mouse still runs, the butterfly still flutters
    }

    /// <summary>Decides where the cat is, which way she faces and what she is doing. She runs after a moving pointer; the rest of the time she
    /// does as she likes. Every activity is a little script that yields once per tick. No Windows calls, so it can be tested.</summary>
    sealed class Brain
    {
        public double X, Y;                              // ground point between the paws
        public double Angle, Aim, Spin;                  // where she faces and wants to face: 0 is towards you, + turns to screen right
        public double Gaze;                              // where the interesting thing is, seen from where she faces
        public int Dir { get { return ((int)Math.Round(Angle / (Math.PI / 4)) % 8 + 8) % 8; } }      // the same in steps of 45 degrees
        public string Name = "idle";
        public double T;                                 // position in the animation, in frames
        public double Clock;
        public bool Bird; double birdUntil;              // Rera has turned into a raven, for a while
        public string Doing = "";                        // the script that is running
        public ToyState Toy;
        public bool InBox; public double Sink;           // sitting in the box; how deep she ducks (art units)
        public readonly List<string> Sounds = new List<string>();     // emptied by whoever plays them

        Dictionary<string, Clip> anims; readonly Random rnd; readonly Queue<string> recent = new Queue<string>();
        Senses s = new Senses(); IEnumerator<int> script; double dt, h = 88;
        double lastX, lastY, vx, vy, stillFor = 9, travel, ignored, userIdle, typedAgo = 99, catV, catX, catY, loopRate = 1;
        double rollLeft, rollSpeed, purrLeft, busyFor, dragDist, toyWait = 12, meowIn, quietFor = 99;
        double textFor, textRest; double[] glance;      // glance: the text she is looking at
        int posture; bool started, stubborn, moved;               // posture: 0 stands, 1 sits, 2 lies, 3 sleeps

        // shake detector
        double swing, swingSign, swingTime; readonly Queue<double[]> swings = new Queue<double[]>();

        public Brain(Dictionary<string, Clip> a, int seed) { anims = a; rnd = new Random(seed); meowIn = Rand(60, 180); }
        public void Use(Dictionary<string, Clip> a) { anims = a; if (!anims.ContainsKey("bird_idle")) Bird = false; if (!anims.ContainsKey(Name)) { Name = "idle"; T = 0; Doing = ""; script = null; } }
        public int Frame { get { var a = anims[Name]; int f = (int)Math.Floor(T); return a.Loop ? ((f % a.Frames) + a.Frames) % a.Frames : Math.Max(0, Math.Min(f, a.Frames - 1)); } }
        public int Length { get { return anims[Name].Frames; } }
        public bool Asleep { get { return Name == "sleep" && (Toy == null || Toy.Kind == MeowCursor.Toy.Cushion && Toy.Pop >= 1 && !Toy.Leaving); } }

        static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
        static double Clamp(double v, double a, double b) { return v < a ? a : v > b ? b : v; }
        static double Hyp(double x, double y) { return Math.Sqrt(x * x + y * y); }
        double Rand(double a, double b) { return a + rnd.NextDouble() * (b - a); }
        bool Chance(double p) { return rnd.NextDouble() < p; }
        double Unit { get { return h / Body.Standing; } }             // px per art unit
        /// <summary>Which way she must face to walk like this on screen; the floor is seen at an angle, so up and down count for more.</summary>
        static double AngleOf(double dx, double dy) { return Math.Atan2(dx, dy / Body.Tilt); }
        int want { get { return ((int)Math.Round(Aim / (Math.PI / 4)) % 8 + 8) % 8; } set { Aim = value * Math.PI / 4; } }
        double PointerDist { get { return Hyp(s.X - X, s.Y + .25 * h - Y); } }
        bool Near { get { return PointerDist < 2.6 * h; } }
        bool Calm { get { return Doing == "chase" || Doing == "sit" || Doing == "wander" || Doing == "visit" || Doing == "stare" || Doing == "tap" || Doing == "roll"; } }

        // ------------------------------------------------------------------ one tick
        public void Step(double delta, Senses now)
        {
            s = now; dt = Clamp(delta, 0.0005, .1); Clock += dt; h = s.Height; moved = false;
            if (!started) { started = true; lastX = s.X; lastY = s.Y; X = s.X + .9 * h; Y = s.Y + .5 * h; Keep(ref X, ref Y); }
            double dx = s.X - lastX, dy = s.Y - lastY; lastX = s.X; lastY = s.Y;
            double k = 1 - Math.Exp(-dt / .05); vx = Lerp(vx, dx / dt, k); vy = Lerp(vy, dy / dt, k);
            bool click = s.LeftDown || s.RightDown || s.MiddleDown;
            stillFor = dx != 0 || dy != 0 ? 0 : stillFor + dt;
            travel = stillFor > .7 ? 0 : travel + Hyp(dx, dy);
            typedAgo = s.Typing ? 0 : typedAgo + dt; userIdle = click || s.Typing || s.Wheel != 0 || stillFor == 0 ? 0 : userIdle + dt;
            toyWait -= dt; meowIn -= dt; quietFor += dt; purrLeft -= dt; rollLeft -= dt;
            busyFor = s.Busy ? busyFor + dt : 0;
            if (s.LeftHeld) dragDist += Hyp(dx, dy); else dragDist = 0;
            int shake = Toy != null && Toy.Held ? 0 : Shake(dx, dt, s.Dpi);

            // ---- things that cannot wait
            if (shake == 2 && Doing != "dizzy") Start("dizzy", Dizzy());
            else if (shake == 1 && Doing != "dizzy") { purrLeft = 1.7; if (Doing != "purr") Start("purr", Petted()); }
            else if (s.Volume && Doing != "dizzy") { if (Doing != "meow") Start("meow", MeowNow(true)); }
            else if (Reading()) Start("notice", Notice());
            else if (s.Wheel != 0 && Near && Calm && posture < 2 && !InBox && !OnText(X, Y))
            {
                rollLeft = .32; rollSpeed = Clamp(rollSpeed * .5 - s.Wheel / 120.0 * .8, -2.4, 2.4); if (Math.Abs(rollSpeed) < .7) rollSpeed = s.Wheel > 0 ? -.7 : .7;
                if (Doing != "roll") Start("roll", Rolling());
            }
            else if (s.LeftDown && !s.MiddleDown && !s.RightDown && anims.ContainsKey("slash") && Calm && !InBox && !(Toy != null && Toy.Held))
            {
                if (Name != "slash" || T >= Length * .76) Start("tap", Tap("slash"));
            }
            else if (click && Near && Calm && catV < 1.5 * h && !(Toy != null && Toy.Held)) Start("tap", Tap(s.MiddleDown ? "both" : s.RightDown ? "tap_r" : "tap_l"));
            else if (busyFor > .35 && Near && Calm) Start("load", Waiting());

            // ---- the pointer runs off: usually she drops everything, sometimes she finishes first
            if (Doing != "chase" && Doing != "dizzy" && Doing != "purr" && Doing != "tap" && Doing != "roll" && travel > 90 * s.Dpi && stillFor < .1 && !(Toy != null && Toy.Held))
            {
                ignored += dt;
                if (!stubborn || ignored > 2.5) Start("chase", Chase());
            }

            if (script == null || !script.MoveNext()) { Next(); script.MoveNext(); }
            if (!moved)
            {
                double keep = Math.Exp(-dt / .06); catX *= keep; catY *= keep; if (Name != "pounce" && Name != "leap" && !InBox) { X += catX * dt; Y += catY * dt; } else catX = catY = 0;       // rolls to a stop
                catV = 0;
            }
            StepToy();

            // ---- facing: always the short way round, soft at both ends
            Spring(dt); double tx = glance != null ? glance[0] : Toy != null ? Toy.X : s.X, ty = glance != null ? glance[1] : Toy != null ? Toy.Y : s.Y + .25 * h; Gaze = Hyp(tx - X, ty - Y) < .4 * h ? 0 : Motion.Wrap(AngleOf(tx - X, ty - Y) - Angle);
        }

        void Spring(double t) { double to = Angle + Motion.Wrap(Aim - Angle); Motion.Spring(ref Angle, ref Spin, to, catV > .6 * h ? 15 : 9, t); if (Math.Abs(Angle) > 50) Angle = Motion.Wrap(Angle); }

        void Start(string name, IEnumerable<int> body) { Doing = name; script = body.GetEnumerator(); ignored = 0; stubborn = false; glance = null; }

        /// <summary>The user interface asks for something: a toy's name, "meow", or "dance".</summary>
        public void Ask(string what)
        {
            Toy t; if (what == "meow") { Start("meow", MeowNow(true)); return; }
            if ((what=="pikadance" || what=="pokeball" || what=="iyada" || (what=="startle" && anims.ContainsKey("iyada")) || what=="please" || what=="cry") && anims.ContainsKey(what))
            { Start("tap",DisplayPose(what,true)); return; }
            if (what=="hipdance" && anims.ContainsKey(what)) { Start("tap",HipDance()); return; }
            if ((what=="wave" || what=="victory" || what=="hero" || what=="groove" || what=="cheer" || what=="giggle" || what=="silly" || what=="idea") && anims.ContainsKey(what))
            { Start("tap", Tap(what)); return; }
            if ((what == "smelly" || what == "spooked") && anims.ContainsKey(what)) { Start("tap", what == "smelly" ? Smelly() : Spooked()); return; }
            if (anims.ContainsKey("bird_in"))
            {
                if (what == "cast") { Start("tap", Tap("cast")); return; }
                if (what == "bird" || what == "buggy") { Start("tap", what == "bird" ? Raven() : Buggy()); return; }
                if (what == "draw" || what == "craft" || what == "knit" || what == "scrap") { Start(what, Make(what, 14)); stubborn = true; return; }
            }
            if (what == "dance" && anims.ContainsKey("dance")) { Start("dance", Dance()); return; }
            if (Enum.TryParse(what, out t)) { Toy = null; Start(what.ToLowerInvariant(), Play(t)); }
        }

        // ------------------------------------------------------------------ choosing
        void Next()
        {
            if (stillFor < 1 && typedAgo > 1.5) { Start("chase", Chase()); return; }
            if (Bird) { Start("bird", Clock < birdUntil ? Flutter() : Then(To(0), Hold("idle", 1))); return; }
            if (meowIn < 0 && userIdle < 120) { Start("meow", MeowNow(false)); return; }
            if (userIdle > 150 && Chance(.8)) { Start("nap", Nap(Rand(60, 150))); return; }          // nobody is there: mostly sleep, it also costs nothing
            var list = new List<KeyValuePair<string, double>>(); Action<string, double> add = delegate(string n, double w) { if (!recent.Contains(n)) list.Add(new KeyValuePair<string, double>(n, w)); };
            add("wander", 24); add("zoomies", 4); add("sit", 8); add("groom", 10); add("scratch", 5); add("yawn", 6); add("loaf", 8); add("nap", 6); add("stretch", 5);
            add("tail", 5); add("belly", 6); add("sneeze", 3); add("startle", 2); add("stare", 6); if (!OnText(s.X, s.Y + .25 * h)) { add("visit", 8); add("hunt", 8); }
            if (anims.ContainsKey("dance")) add("dance", 16);
            if (anims.ContainsKey("pikadance")) { add("pikadance",5); add("pokeball",5); }
            if (anims.ContainsKey("iyada")) { add("iyada",7); add("please",6); add("cry",4); }
            if (anims.ContainsKey("hero")) { add("wave",6); add("hero",6); add("victory",5); add("groove",6); add("hipdance",5); }
            if (anims.ContainsKey("cheer")) { add("wave",7); add("cheer",6); }
            if (anims.ContainsKey("giggle")) { add("giggle", 10); add("silly", 7); add("idea", 7); add("smelly", 6); if (!OnText(s.X, s.Y + .25 * h)) add("spooked", s.Dark ? 16 : 2); }
            if (anims.ContainsKey("bird_in")) { add("draw", 12); add("craft", 10); add("knit", 9); add("scrap", 9); add("cast", 11); add("bird", 9); add("wave", 4); add("buggy", 6); }
            if (s.Toys && Toy == null && toyWait < 0) { add("yarn", 11); add("mouse", 9); add("butterfly", 9); add("box", 9); add("cushion", 7); }
            double sum = 0, r; foreach (var p in list) sum += p.Value; r = rnd.NextDouble() * sum; string pick = list[list.Count - 1].Key;
            foreach (var p in list) if ((r -= p.Value) < 0) { pick = p.Key; break; }
            if (pick != "wander") { recent.Enqueue(pick); if (recent.Count > 5) recent.Dequeue(); }
            Start(pick, Activity(pick)); stubborn = Chance(pick == "nap" || pick == "cushion" ? .35 : .22);
        }

        IEnumerable<int> Activity(string n)
        {
            switch (n)
            {
                case "wander": return Wander();
                case "zoomies": return Zoomies();
                case "sit": return Then(To(1), Hold("sit_loop", Rand(2.5, 6)));
                case "groom": return Then(Turn(1, 7), To(1), Hold("groom", Rand(5, 10)));
                case "scratch": return Then(Turn(0, 1), To(1), Hold("scratch", Rand(1.5, 3)), Hold("sit_loop", Rand(.6, 1.5)));
                case "yawn": return Then(Turn(0, 1, 7), To(1), Say("yawn", "yawn", .3, false), Hold("sit_loop", Rand(.8, 2)));
                case "loaf": return Then(Turn(7, 0, 1), To(anims.ContainsKey("hero") ? 1 : 2), Hold("loaf", Rand(8, 18)));
                case "nap": return Nap(Rand(18, 45));
                case "stretch": return Then(To(0), Once("stretch"));
                case "tail": return Then(To(0), Hold("tail", Rand(2, 4)), Hold("idle", .8));
                case "belly": return Then(Turn(7), To(0), Once("belly"));
                case "sneeze": return Then(Turn(0, 1, 7), To(0), Say("sneeze", "sneeze", .52, false), Hold("idle", .7));
                case "startle": return Startle();
                case "stare": return Then(Turn(1, 7, 2, 6, 3), To(1), Hold("stare", Rand(4, 9)));
                case "visit": return Visit();
                case "hunt": return Hunt();
                case "pikadance": case "pokeball": case "iyada": case "please": case "cry": return DisplayPose(n,false);
                case "hipdance": return HipDance();
                case "wave": case "hero": case "victory": case "groove": case "cheer": case "giggle": case "silly": case "idea": return Tap(n);
                case "smelly": return Smelly();
                case "draw": case "craft": case "knit": case "scrap": return Make(n, Rand(9, 18));
                case "cast": return Then(Turn(0, 1, 7), Tap("cast"));
                case "bird": return Raven();
                case "buggy": return Buggy();
                case "spooked": return Spooked();
                case "dance": return Dance();
                default: return Play((Toy)Enum.Parse(typeof(Toy), n, true));
            }
        }
        IEnumerable<int> Dance()
        {
            foreach (int q in Turn(0, 1, 7)) yield return q;
            Voice("dance", true);
            foreach (int q in Once("dance")) yield return q;
            foreach (int q in Hold("idle", .6)) yield return q;
        }

        // ------------------------------------------------------------------ building blocks
        static IEnumerable<int> Then(params IEnumerable<int>[] parts) { foreach (var p in parts) foreach (int q in p) yield return q; }

        IEnumerable<int> Once(string n, double rate = 1)
        {
            var a = anims[n]; Name = n; T = rate > 0 ? 0 : a.Frames - .01; yield return 0;
            while (rate > 0 ? T + dt * a.Fps * rate < a.Frames : T > 0) { T += dt * a.Fps * rate; if (T < 0) T = 0; yield return 0; if (rate < 0 && T <= 0) break; }
        }
        IEnumerable<int> Hold(string n, double sec) { for (double end = Clock + sec; Clock < end;) { Loop(n, 1); yield return 0; } }
        /// <summary>A one-shot with a sound at part 'at' of it. Unasked sounds keep their distance from each other.</summary>
        IEnumerable<int> Say(string n, string sound, double at, bool always)
        {
            bool said = false; foreach (int q in Once(n)) { if (!said && T >= at * anims[n].Frames) { said = true; Voice(sound, always); } yield return q; }
        }
        void Voice(string sound, bool always) { if (always || quietFor > 40) { Sounds.Add(sound); quietFor = 0; } }

        void Loop(string n, double rate)
        {
            if (Bird && !n.StartsWith("bird")) n = n == "walk" || n == "run" ? "bird_fly" : "bird_idle";
            // walk <-> run keep their stride instead of restarting
            if (Name != n) { T = (n == "run" && Name == "walk" || n == "walk" && Name == "run") ? T / anims[Name].Frames % 1 * anims[n].Frames : 0; Name = n; loopRate = rate; }
            loopRate = Lerp(loopRate, rate, 1 - Math.Exp(-dt / .08)); T += dt * anims[n].Fps * loopRate;
        }

        /// <summary>Gets into a posture from whatever she is doing, box and naps included.</summary>
        IEnumerable<int> To(int p, double pace = 1)
        {
            if (InBox && p != -1) foreach (int q in LeaveBox()) yield return q;
            if (Bird) { Bird = false; foreach (int q in Once("bird_out", Math.Min(pace, 1.5))) yield return q; }
            while (posture > p)
            {
                if (posture == 3) { posture = 0; if (Chance(.4)) Voice("mew", false); foreach (int q in Once("wake", pace)) yield return q; }
                else { string n = posture == 2 ? "lie" : "sit"; posture--; foreach (int q in Once(n, -1.4 * pace)) yield return q; }
            }
            while (posture < p) { string n = posture == 0 ? "sit" : posture == 1 ? "lie" : "sleep_in"; posture++; foreach (int q in Once(n, pace)) yield return q; }
        }
        /// <summary>Turns, standing, to the nearest of these directions.</summary>
        IEnumerable<int> Turn(params int[] dirs)
        {
            foreach (int q in To(0)) yield return q;
            int best = dirs[0], cost = 9; foreach (int d in dirs) { int c = ((d - Dir) % 8 + 8) % 8; c = Math.Min(c, 8 - c); if (c < cost) { cost = c; best = d; } }
            want = best; for (double end = Clock + 1; Dir != want && Clock < end;) { Loop("idle", 1); yield return 0; }
        }
        void Face(double x, double y) { if (Hyp(x - X, y - Y) > .25 * h) Aim = AngleOf(x - X, y - Y); }

        /// <summary>One tick of walking or running towards a point; returns what is left to go.</summary>
        double Head(double x, double y, double max, double keen = 3.2)
        {
            double gx = x - X, gy = y - Y, dist = Hyp(gx, gy), target = Clamp(dist * keen, Math.Min(.45, max) * h, max * h);
            double k = 1 - Math.Exp(-dt / (dist < .5 * h ? .025 : keen > 4 ? .075 : .12)), n = Math.Max(1e-6, dist); catX = Lerp(catX, gx / n * target, k); catY = Lerp(catY, gy / n * target, k); catV = Hyp(catX, catY); moved = true;
            if (dist <= catV * dt) { X = x; Y = y; dist = 0; } else { X += catX * dt; Y += catY * dt; if (catV > .3 * h) Aim = AngleOf(catX, catY); dist = Hyp(x - X, y - Y); }
            double speed = catV / h; if (speed > 3.2) Loop("run", Clamp(speed / 5, .9, 1.7)); else Loop("walk", Clamp(speed / 1.6, .7, 2));
            return dist;
        }
        IEnumerable<int> Go(Func<double[]> goal, double max, double stop, double limit = 12)
        {
            foreach (int q in To(0)) yield return q;
            for (double end = Clock + limit; Clock < end;) { var g = goal(); double gx = X - g[0], gy = Y - g[1], d = Hyp(gx, gy); if (d <= stop * h + Math.Max(1, .03 * h)) break; double f = stop * h / Math.Max(1, d); Head(g[0] + gx * f, g[1] + gy * f, max); yield return 0; }
        }
        IEnumerable<int> Go(double x, double y, double max) { return Go(delegate { return new[] { x, y }; }, max, 0); }
        double[] Spot(double min, double max)
        {
            for (int i = 0; ; i++)
            {
                double a = rnd.NextDouble() * Math.PI * 2, r = Rand(min, max) * h, x = X + Math.Cos(a) * r, y = Y + Math.Sin(a) * r * .7, x0 = x, y0 = y; Keep(ref x, ref y);
                if (s.Text != null && !ClearWay(x, y)) { if (i > 60) return new[] { X, Y }; continue; }                       // hemmed in by text: stay
                if (i > 20 || Hyp(x - x0, y - y0) < 1 && Hyp(x - s.X, y - .5 * h - s.Y) > .9 * h) return new[] { x, y };      // rather not on top of the pointer
            }
        }
        /// <summary>Inside the screen, with room for ears and tail.</summary>
        void Keep(ref double x, ref double y) { x = Clamp(x, s.Left + .9 * h, Math.Max(s.Left + .9 * h, s.Right - .9 * h)); y = Clamp(y, s.Top + 1.3 * h, Math.Max(s.Top + 1.3 * h, s.Bottom - .25 * h)); }

        // ------------------------------------------------------------------ keeping off the text
        /// <summary>Cells of text she would cover, standing there.</summary>
        int Covers(double x, double y) { return s.Text == null ? 0 : s.Text.Under(x, y, h); }
        bool OnText(double x, double y) { return Covers(x, y) >= 3; }
        /// <summary>Nothing to read on the straight way there.</summary>
        bool ClearWay(double x, double y)
        {
            if (Covers(x, y) > 0) return false; int n = (int)(Hyp(x - X, y - Y) / (.5 * h));
            for (int i = 1; i < n; i++) if (OnText(Lerp(X, x, i / (double)n), Lerp(Y, y, i / (double)n))) return false; return true;
        }
        /// <summary>The nearest place to stand without covering text, with a little air around it if possible. On a screen full of text the emptiest place, or null when no place is much better than this one.</summary>
        double[] Refuge(double px, double py)
        {
            double step = Math.Max(s.Text.Cell, h / 3), best = 1e9, bx = 0, by = 0; int here = Covers(X, Y), least = int.MaxValue;
            double x0 = s.Left + .9 * h, x1 = Math.Max(x0, s.Right - .9 * h), y0 = s.Top + 1.3 * h, y1 = Math.Max(y0, s.Bottom - .25 * h);
            for (double y = y0; ; y = Math.Min(y1, y + step))
            {
                for (double x = x0; ; x = Math.Min(x1, x + step))
                {
                    double far = Hyp(x - px, y - py) / h;
                    if (far < best)
                    {
                        int n = Covers(x, y); double cost = far + 40.0 * n;
                        if (cost < best && x + .6 * h > s.X && x - .6 * h < s.X && y + .12 * h > s.Y && y - 1.12 * h < s.Y) cost += 2;        // rather not on top of the pointer
                        if (cost < best) cost += 1.5 * Math.Min(1, (s.Text.Count(x - .95 * h, y - 1.5 * h, x + .95 * h, y + .5 * h) - n) / 8.0);
                        if (cost < best) { best = cost; least = n; bx = x; by = y; }
                    }
                    if (x >= x1) break;
                }
                if (y >= y1) break;
            }
            return least == 0 || least < here * .6 ? new[] { bx, by } : null;
        }
        /// <summary>True once she has stood on text for a moment and knows a better place.</summary>
        bool Reading()
        {
            textRest -= dt; if (s.Text == null || !OnText(X, Y)) { textFor = 0; return false; }
            textFor += dt; if (textRest > 0 || textFor < (catV < 1.2 * h ? .5 : .9)) return false;
            if (Doing == "notice" || Doing == "dizzy" || Doing == "purr" || Doing == "tap" || Doing == "roll" || Doing == "chase" && (catV > 1.2 * h || stillFor < .6) || Toy != null && Toy.Held) return false;
            if (Refuge(X, Y) != null) return true; textRest = 3; return false;                     // text everywhere: no point in fussing
        }
        /// <summary>Sees that she stands on text, is a little surprised and jumps to where nobody is reading.</summary>
        IEnumerable<int> Notice()
        {
            textRest = 1; foreach (int q in To(0, 2.4)) yield return q; if (Toy != null) Toy.Life = Math.Min(Toy.Life, .3);
            glance = s.Text == null ? null : s.Text.Middle(X - .9 * h, Y - 1.2 * h, X + .9 * h, Y + .5 * h);
            if (glance != null) { int side = glance[0] < X ? -1 : 1; want = side > 0 ? 1 : 7; glance = new[] { X + side * .9 * h, Y + .3 * h }; }      // half turned to you, so that the surprise can be seen
            foreach (int q in Hold("idle", .45)) yield return q; if (s.Text == null || !OnText(X, Y)) { glance = null; yield break; }      // oh, letters... unless a closer look shows that they are gone
            foreach (int q in Once("startle", 1.35)) yield return q; glance = null;
            var p = s.Text == null || !OnText(X, Y) ? null : Refuge(X, Y); if (p == null) { textRest = 8; foreach (int q in Hold("idle", .5)) yield return q; yield break; }
            for (int n = Math.Max(1, (int)Math.Ceiling(Hyp(p[0] - X, p[1] - Y) / (4.5 * h))); n > 0; n--) foreach (int q in Jump(X + (p[0] - X) / n, Y + (p[1] - Y) / n)) yield return q;
            textRest = .5; foreach (int q in Turn(0, 1, 7)) yield return q; foreach (int q in Hold("idle", .8)) yield return q;
        }
        /// <summary>One bound, up and over.</summary>
        IEnumerable<int> Jump(double x, double y)
        {
            double x0 = X, y0 = Y, up = Math.Min(.55 * h, .15 * h + .12 * Hyp(x - X, y - Y)); Aim = AngleOf(x - X, y - Y);
            foreach (int q in Once("leap", 1.15)) { double t = Clamp((T / anims["leap"].Frames - .2) / .58, 0, 1); X = Lerp(x0, x, t); Y = Math.Max(Math.Min(s.Top + 1.3 * h, Math.Min(y0, y)), Lerp(y0, y, t) - 4 * up * t * (1 - t)); yield return q; }
            X = x; Y = y;
        }

        // ------------------------------------------------------------------ with the pointer
        IEnumerable<int> Chase()
        {
            if (!Bird) foreach (int q in To(0, 1.8)) yield return q;      // a raven follows as a raven, at once
            bool going = PointerDist > 1.25 * h; double patience = Rand(1.2, 2.6);
            while (stillFor < patience || going)
            {
                if (typedAgo < 1 && stillFor > .6) yield break;                            // busy at the keyboard: off she goes
                double d = PointerDist; if (going ? d < .75 * h : d > 1.25 * h) going = !going;
                if (going) { double gx = X - s.X, gy = Y - s.Y - .25 * h, f = .6 * h / Math.Max(1, d); Head(s.X + gx * f, s.Y + .25 * h + gy * f, 15, 5.5); }
                else if (s.LeftHeld && dragDist > 14 * s.Dpi) { Face(s.X, s.Y + .25 * h); Loop("grab", 1); }
                else { Face(s.X, s.Y + .25 * h); Loop("idle", 1); }
                yield return 0;
            }
        }
        IEnumerable<int> HipDance()
        {
            double previous=Aim;
            foreach(int q in Turn(4)) yield return q;
            while(Math.Abs(Motion.Wrap(Aim-Angle))>.02) { Loop("idle",1); yield return 0; }
            foreach(int q in Once("hipdance")) yield return q;
            Aim=previous;
            foreach(int q in Hold("idle",.48)) yield return q;
        }
        IEnumerable<int> DisplayPose(string n,bool asked)
        {
            return Then(To(0,2),Turn(0),n=="iyada" ? Say(n,n,.12,asked) : Once(n),Hold("idle",.4));
        }
        IEnumerable<int> Tap(string n) { foreach (int q in To(0, 2)) yield return q; if (!anims.ContainsKey(n)) yield break; Face(s.X, s.Y + .25 * h); foreach (int q in Once(n)) yield return q; foreach (int q in Hold("idle", .4)) yield return q; }
        IEnumerable<int> Rolling()
        {
            foreach (int q in To(0, 2)) yield return q;
            if (anims.ContainsKey("tuck"))
            {
                do
                {
                    foreach(int q in Once("tuck")) yield return q;
                    // Stay curled across turn boundaries, only unfolding after the final turn.
                    int direction = Math.Sign(rollSpeed);
                    double frames = anims["roll"].Frames;
                    double boundary = frames;
                    do {
                        double rate = Clamp(Math.Abs(rollSpeed),1,1.65);
                        Loop("roll", direction*rate);
                        if (Math.Abs(T)>=boundary)
                        {
                            if (rollLeft<=0) break;
                            boundary+=frames;
                        }
                        yield return 0;
                    } while (true);
                    foreach(int q in Once("tuck",-1)) yield return q;
                    // Keep the wheel responsive while settling back into idle.
                    if (rollLeft<=0) rollSpeed=0;
                    for(double until=Clock+.4;Clock<until && rollLeft<=0;)
                    {
                        Loop("idle",1);
                        yield return 0;
                    }
                } while(rollLeft>0);
            }
            else while(rollLeft>0) { Loop("roll",rollSpeed); yield return 0; }
            rollSpeed=0;
        }
        IEnumerable<int> Petted()
        {
            foreach (int q in To(0, 2)) yield return q; want = Dir == 1 || Dir == 7 ? Dir : 0;
            Loop("purr", 1); int turns = 1; while (T < turns * anims["purr"].Frames - 1) { Loop("purr", 1); if (purrLeft > 0 && T > turns * anims["purr"].Frames - 2) turns++; yield return 0; }      // always finishes the circle
        }
        IEnumerable<int> Dizzy() { foreach (int q in To(0, 3)) yield return q; foreach (int q in Once("dizzy")) yield return q; swings.Clear(); purrLeft = 0; }
        IEnumerable<int> Waiting() { foreach (int q in To(1)) yield return q; while (busyFor > 0) { Loop("load", 1); yield return 0; } }
        IEnumerable<int> MeowNow(bool asked)
        {
            meowIn = Rand(150, 330); foreach (int q in To(0, asked ? 2 : 1)) yield return q; if (!asked) foreach (int q in Turn(0, 1, 7)) yield return q;
            foreach (int q in Say("meow", "meow", .3, true)) yield return q; foreach (int q in Hold("idle", .5)) yield return q;
        }
        IEnumerable<int> Visit()
        {
            foreach (int q in Go(Pointer, 2.2, .85)) yield return q; Face(s.X, s.Y + .25 * h); foreach (int q in Hold("idle", .4)) yield return q;
            foreach (int q in To(1)) yield return q; foreach (int q in Hold("sit_loop", Rand(2, 4))) yield return q;
            if (quietFor > 60 && Chance(.5)) foreach (int q in MeowNow(false)) yield return q;
        }
        double[] Pointer() { return new[] { s.X, s.Y + .25 * h }; }
        IEnumerable<int> Hunt()
        {
            foreach (int q in Go(Pointer, 3, Rand(2.2, 3))) yield return q; foreach (int q in Stalk(Pointer, Rand(1, 2))) yield return q;
            foreach (int q in Pounce(Pointer)) yield return q;
            if (anims.ContainsKey("giggle")) { foreach (int q in Tap("giggle")) yield return q; yield break; }      // got you!
            for (int i = rnd.Next(1, 4); i > 0; i--) { Face(s.X, s.Y + .25 * h); foreach (int q in Once(i % 2 == 0 ? "tap_l" : "tap_r")) yield return q; }
        }

        // ------------------------------------------------------------------ by herself
        IEnumerable<int> Wander() { var p = Spot(2, 9); foreach (int q in Go(p[0], p[1], Rand(1.5, 2.5))) yield return q; if (Chance(.6)) foreach (int q in Turn(0, 1, 7)) yield return q; foreach (int q in Hold("idle", Rand(.6, 2.6))) yield return q; }
        IEnumerable<int> Zoomies() { for (int i = rnd.Next(3, 6); i > 0; i--) { var p = Spot(4, 11); foreach (int q in Go(p[0], p[1], Rand(8, 11))) yield return q; } foreach (int q in Hold("idle", 1)) yield return q; }
        IEnumerable<int> Nap(double sec)
        {
            foreach (int q in (anims.ContainsKey("pokeball") ? Turn(0) : Turn(0, 1, 7))) yield return q;
            if (!anims.ContainsKey("hero"))
            {
                foreach (int q in To(2)) yield return q;
                foreach (int q in Hold("lie_loop", Rand(2, 5))) yield return q;
            }
            foreach (int q in To(3)) yield return q; foreach (int q in Hold("sleep", sec)) yield return q; foreach (int q in To(0)) yield return q; if (Chance(.5)) foreach (int q in Once("stretch")) yield return q;
        }
        IEnumerable<int> Startle()
        {
            foreach (int q in Turn(2, 6, 1, 7)) yield return q; foreach (int q in Once("startle")) yield return q;
            if (Chance(.6)) { var p = Spot(4, 8); foreach (int q in Go(p[0], p[1], 10)) yield return q; foreach (int q in Hold("idle", 1)) yield return q; }
        }
        /// <summary>Holds her nose, then gets away from the smell.</summary>
        IEnumerable<int> Smelly()
        {
            foreach (int q in Turn(0)) yield return q; foreach (int q in Once("smelly")) yield return q;
            var p = Spot(4, 7); foreach (int q in Go(p[0], p[1], 8)) yield return q; foreach (int q in Turn(0, 1, 7)) yield return q; foreach (int q in Hold("idle", 1)) yield return q;
        }
        /// <summary>Sits down and makes something for a while.</summary>
        IEnumerable<int> Make(string n, double sec)
        {
            foreach (int q in Turn(0, 1, 7)) yield return q; foreach (int q in To(1)) yield return q; if (!anims.ContainsKey(n)) yield break;
            foreach (int q in Hold(n, sec)) yield return q; foreach (int q in Hold("sit_loop", Rand(.8, 2))) yield return q;
        }
        /// <summary>Sees a bug, squeals and flies off to somewhere without bugs.</summary>
        IEnumerable<int> Buggy()
        {
            foreach (int q in Turn(0)) yield return q; if (!anims.ContainsKey("buggy")) yield break; foreach (int q in Once("buggy")) yield return q; Doing = "buggy";
            var p = Spot(5, 9); foreach (int q in Go(p[0], p[1], 9)) yield return q; foreach (int q in Turn(0, 1, 7)) yield return q; foreach (int q in Hold("idle", 1)) yield return q;
        }
        /// <summary>Turns into a raven and flutters about; she follows the pointer that way too, until the spell wears off or somebody wants something else.</summary>
        IEnumerable<int> Raven()
        {
            foreach (int q in Turn(0, 1, 7)) yield return q; if (!anims.ContainsKey("bird_in")) yield break;
            foreach (int q in Once("bird_in")) { if (!Bird && T > .5 * anims["bird_in"].Frames) { Bird = true; birdUntil = Clock + Rand(16, 28); } yield return q; }
            Doing = "bird"; foreach (int q in Hold("bird_idle", Rand(1, 2))) yield return q; foreach (int q in Flutter()) yield return q;
        }
        IEnumerable<int> Flutter()
        {
            while (Bird && Clock < birdUntil)
            {
                var p = Spot(1.5, 6); double fast = Rand(2.5, 5); for (double end = Clock + 6; Clock < end && Bird && Head(p[0], p[1], fast) > 1;) yield return 0;
                foreach (int q in Hold("bird_idle", Rand(1.5, 4))) yield return q;
            }
            foreach (int q in To(0)) yield return q; foreach (int q in Hold("idle", .8)) yield return q;
        }
        /// <summary>Runs to the pointer for company and makes herself small beside it.</summary>
        IEnumerable<int> Spooked()
        {
            foreach (int q in Go(Pointer, 8, .85)) yield return q; foreach (int q in Turn(0, 1, 7)) yield return q;
            foreach (int q in Once("spooked")) yield return q; foreach (int q in Hold("idle", .8)) yield return q;
        }
        IEnumerable<int> Stalk(Func<double[]> prey, double sec) { foreach (int q in To(0)) yield return q; for (double end = Clock + sec; Clock < end;) { var p = prey(); Face(p[0], p[1]); Loop("stalk", 1); yield return 0; } }
        /// <summary>Flies at the prey and lands with the paws on it.</summary>
        IEnumerable<int> Pounce(Func<double[]> prey)
        {
            var p = prey(); double x0 = X, y0 = Y, dx = p[0] - X, dy = p[1] - Y, d = Hyp(dx, dy), go = Math.Max(0, Math.Min(d - .55 * h, 3.2 * h)) / Math.Max(1, d); Face(p[0], p[1]);
            foreach (int q in Once("pounce")) { double t = Clamp((T / anims["pounce"].Frames - .16) / .54, 0, 1); X = x0 + dx * go * t; Y = y0 + dy * go * t; yield return q; }
        }

        // ------------------------------------------------------------------ toys
        void Bring(Toy kind, double min, double max) { var p = Spot(min, max); Toy = new ToyState { Kind = kind, X = p[0], Y = p[1], AimX = p[0], AimY = p[1], Alive = true, FacesLeft = p[0] < X }; toyWait = Rand(25, 60); }
        double[] ToyAt() { return Toy == null ? new[] { X, Y } : new[] { Toy.X, Toy.Y }; }
        void Kick(double speed) { if (Toy == null || Toy.Held) return; double a = Angle + Rand(-.5, .5); Toy.VX = Math.Sin(a) * speed * h; Toy.VY = Math.Cos(a) * speed * h * .7; }

        IEnumerable<int> Play(Toy kind)
        {
            foreach (int q in To(0, 1.5)) yield return q;
            if (kind == MeowCursor.Toy.Yarn) Bring(kind, 2.5, 5); else if (kind == MeowCursor.Toy.Butterfly) Bring(kind, 1.5, 3); else Bring(kind, 2.5, 6);
            Face(Toy.X, Toy.Y); foreach (int q in Hold("idle", .7)) yield return q;
            var body = kind == MeowCursor.Toy.Yarn ? Yarn(true) : kind == MeowCursor.Toy.Mouse ? Mousing() : kind == MeowCursor.Toy.Butterfly ? Butterfly() : kind == MeowCursor.Toy.Box ? Box() : Bed();
            foreach (int q in body) yield return q;
        }

        IEnumerable<int> Yarn(bool sneak)
        {
            if (sneak) { foreach (int q in Go(ToyAt, 2.5, 2.2)) yield return q; foreach (int q in Stalk(ToyAt, Rand(.8, 1.6))) yield return q; foreach (int q in Pounce(ToyAt)) yield return q; Kick(Rand(3, 5)); }
            for (int i = rnd.Next(3, 7); i > 0 && Toy != null; i--)
            {
                foreach (int q in Go(ToyAt, 7, .62)) yield return q; if (Toy == null) yield break;
                Face(Toy.X, Toy.Y); bool hit = false; string paw = Chance(.2) ? "both" : Chance(.5) ? "tap_l" : "tap_r";
                foreach (int q in Once(paw, 1.15)) { if (!hit && T > anims[paw].Frames * .52) { hit = true; if (Toy != null && Hyp(Toy.X - X, Toy.Y - Y) < 1.1 * h) Kick(Rand(2.5, 6.5)); } yield return q; }
            }
            foreach (int q in Go(ToyAt, 5, .6)) yield return q;
            if (Toy != null && Chance(.6)) { Toy.VX = Toy.VY = 0; Face(Toy.X, Toy.Y); foreach (int q in Hold("grab", Rand(1.5, 3))) yield return q; Kick(1.5); }
            if (Toy != null) Toy.Life = 5;
        }
        IEnumerable<int> Mousing()
        {
            foreach (int q in Stalk(ToyAt, .9)) yield return q;
            for (double end = Clock + Rand(3.5, 7); Clock < end && Toy != null;) { var p = ToyAt(); if (Hyp(p[0] - X, p[1] - Y) > .8 * h) Head(p[0], p[1], 6.2); else { Face(p[0], p[1]); Loop("walk", 1); } yield return 0; }
            if (Toy == null) yield break;
            Toy.Alive = false; foreach (int q in Go(ToyAt, 3, 1.9)) yield return q; foreach (int q in Stalk(ToyAt, Rand(.8, 1.4))) yield return q; foreach (int q in Pounce(ToyAt)) yield return q;       // the spring has run down
            if (Toy != null) { Toy.VX = Toy.VY = 0; foreach (int q in Hold("grab", Rand(1, 2))) yield return q; foreach (int q in Once("tap_l")) yield return q; }
            if (Toy != null) { Toy.Alive = true; Toy.Life = 1.2; foreach (int q in Hold("idle", .8)) yield return q; }
        }
        IEnumerable<int> Butterfly()
        {
            for (int i = rnd.Next(2, 5); i > 0 && Toy != null; i--)
            {
                foreach (int q in Go(ToyAt, 3, .75)) yield return q; for (double end = Clock + Rand(.5, 1.6); Clock < end && Toy != null;) { Face(Toy.X, Toy.Y); if (Hyp(Toy.X - X, Toy.Y - Y) > 1.2 * h) Head(Toy.X, Toy.Y, 2.4); else Loop("idle", 1); yield return 0; }
                if (Toy == null) yield break; Face(Toy.X, Toy.Y); foreach (int q in Once("leap")) yield return q; if (Toy != null) Toy.Think = 0;                        // missed again
            }
            if (Toy != null) Toy.Life = .5; foreach (int q in Turn(0, 1, 7)) yield return q; foreach (int q in To(1)) yield return q; foreach (int q in Hold("stare", Rand(2, 4))) yield return q;
        }
        IEnumerable<int> Box()
        {
            double side = X < Toy.X ? -1 : 1; foreach (int q in Go(Toy.X + side * 1.15 * h, Toy.Y + .05 * h, 2.6)) yield return q; if (Toy == null) yield break;
            Face(Toy.X, Toy.Y); foreach (int q in Hold("idle", Rand(.6, 1.4))) yield return q; if (Toy == null) yield break;
            double x0 = X, y0 = Y; foreach (int q in Once("leap")) { double t = Clamp((T / anims["leap"].Frames - .2) / .58, 0, 1); if (Toy == null) yield break; X = Lerp(x0, Toy.X, t); Y = Lerp(y0, Toy.Y, t); if (t > .55) InBox = true; yield return q; }
            InBox = true; X = Toy.X; Y = Toy.Y; want = 0; while (Dir != 0) { Loop("idle", 1); yield return 0; }
            foreach (int q in Once("sit")) yield return q; posture = 1; foreach (int q in Hold("sit_loop", Rand(2, 4))) yield return q;
            for (int i = rnd.Next(1, 4); i > 0; i--)
            {
                foreach (int q in Duck(.46, .35)) yield return q; foreach (int q in Hold("sit_loop", Rand(1, 2.5))) yield return q;                                    // only the ear tips show
                foreach (int q in Duck(.22, .5)) yield return q; foreach (int q in Hold("sit_loop", Rand(.8, 2))) yield return q;                                        // peeking over the edge
                foreach (int q in Duck(0, .18)) yield return q; foreach (int q in Hold("sit_loop", Rand(1.5, 4))) yield return q;
            }
            foreach (int q in LeaveBox()) yield return q; if (Toy != null) Toy.Life = 2; foreach (int q in Hold("idle", .6)) yield return q;
        }
        IEnumerable<int> Duck(double depth, double sec) { double a = Sink; for (double t = 0; t < 1; t += dt / sec) { Sink = Lerp(a, depth, t * t * (3 - 2 * t)); Loop("sit_loop", 1); yield return 0; } Sink = depth; }
        IEnumerable<int> LeaveBox()
        {
            foreach (int q in Duck(0, .12)) yield return q; if (posture == 1) { posture = 0; foreach (int q in Once("sit", -2)) yield return q; } posture = 0;
            double side = X + 1.3 * h > s.Right - .9 * h ? -1 : X - 1.3 * h < s.Left + .9 * h ? 1 : s.X > X ? 1 : -1, x0 = X, y0 = Y; want = side > 0 ? 1 : 7;
            foreach (int q in Once("leap", 1.2)) { double t = Clamp((T / anims["leap"].Frames - .2) / .58, 0, 1); X = x0 + side * 1.15 * h * t; Y = y0 + .16 * h * t; if (t > .45) InBox = false; yield return q; }
            InBox = false;
        }
        IEnumerable<int> Bed()
        {
            foreach (int q in Go(Toy.X, Toy.Y, 2)) yield return q; if (Toy == null) yield break;
            foreach (int q in Turn(0, 7)) yield return q; for (T = 0, Name = "purr"; T < anims["purr"].Frames - 1;) { Loop("purr", 1); yield return 0; }                     // once around, as cats do
            foreach (int q in Nap(Rand(20, 45))) yield return q; var p = Spot(1.6, 3); foreach (int q in Go(p[0], p[1], 2)) yield return q; if (Toy != null) Toy.Life = 1;
        }

        /// <summary>The user picks up or lets go of the yarn ball.</summary>
        public void Hold(bool down)
        {
            if (Toy == null || Toy.Kind != MeowCursor.Toy.Yarn || Toy.Held == down) return; Toy.Held = down; Toy.Life = 8;
            if (down) return;
            double v = Hyp(vx, vy), max = 22 * h, f = v > max ? max / v : 1; Toy.VX = vx * f; Toy.VY = vy * f; Start("yarn", Yarn(false)); travel = 0; stubborn = true;
        }

        void StepToy()
        {
            var t = Toy; if (t == null) return;
            bool used = Doing == t.Kind.ToString().ToLowerInvariant(); t.Age += dt;
            if (InBox && t.Kind == MeowCursor.Toy.Box) t.Life = Math.Max(t.Life, 1);
            if (!t.Held && (!used || t.Life < 8)) t.Life -= dt; if (t.Life < 0) t.Leaving = true;
            t.Pop = Clamp(t.Pop + (t.Leaving ? -dt / .35 : dt / .3), 0, 1); if (t.Leaving && t.Pop <= 0) { Toy = null; return; }
            double r = .165 * Unit;
            if (t.Held) { double ox = t.X; t.X = s.X; t.Y = s.Y + r; t.Turn += (t.X - ox) / r; return; }
            if (t.Kind == MeowCursor.Toy.Yarn)
            {
                double slow = Math.Exp(-dt * 1.5); t.VX *= slow; t.VY *= slow; if (Hyp(t.VX, t.VY) < .12 * h) t.VX = t.VY = 0; t.X += t.VX * dt; t.Y += t.VY * dt; t.Turn += (t.VX + t.VY * .3) * dt / r;
                double lx = s.Left + r, rx = s.Right - r * 1.2, ty = s.Top + 2 * r, by = s.Bottom - r * .4;
                if (t.X < lx) { t.X = lx; t.VX = Math.Abs(t.VX) * .7; } if (t.X > rx) { t.X = rx; t.VX = -Math.Abs(t.VX) * .7; } if (t.Y < ty) { t.Y = ty; t.VY = Math.Abs(t.VY) * .7; } if (t.Y > by) { t.Y = by; t.VY = -Math.Abs(t.VY) * .7; }
            }
            else if (t.Kind == MeowCursor.Toy.Mouse && t.Alive)
            {
                double away = Hyp(t.X - X, t.Y - Y); t.Think -= dt;
                if (t.Think < 0 || Hyp(t.AimX - t.X, t.AimY - t.Y) < .3 * h)
                {
                    t.Think = Rand(.5, 1.3); double a = Math.Atan2(t.Y - Y, t.X - X) + Rand(-1.2, 1.2); t.AimX = t.X + Math.Cos(a) * 4 * h; t.AimY = t.Y + Math.Sin(a) * 3 * h;
                    double x = t.AimX, y = t.AimY; Keep(ref x, ref y); if (Hyp(x - t.AimX, y - t.AimY) > 2 * h) { t.AimX = Lerp(s.Left, s.Right, Rand(.25, .75)); t.AimY = Lerp(s.Top, s.Bottom, Rand(.35, .8)); } else { t.AimX = x; t.AimY = y; }
                }
                double d = Math.Max(1, Hyp(t.AimX - t.X, t.AimY - t.Y)), v = (away < 2.2 * h ? 5.4 : 2.6) * h, k = 1 - Math.Exp(-dt / .12); t.VX = Lerp(t.VX, (t.AimX - t.X) / d * v, k); t.VY = Lerp(t.VY, (t.AimY - t.Y) / d * v, k);
                t.X += t.VX * dt; t.Y += t.VY * dt; Keep(ref t.X, ref t.Y); t.Turn += dt; if (Math.Abs(t.VX) > .4 * h) t.FacesLeft = t.VX < 0;
            }
            else if (t.Kind == MeowCursor.Toy.Butterfly)
            {
                t.Think -= dt; if (t.Think < 0) { t.Think = Rand(1.2, 2.6); double a = rnd.NextDouble() * 6.28; t.AimX = X + Math.Cos(a) * Rand(.9, 2.2) * h; t.AimY = Y + Math.Sin(a) * Rand(.5, 1.4) * h; Keep(ref t.AimX, ref t.AimY); }
                double k = 1 - Math.Exp(-dt / .5); t.VX = Lerp(t.VX, (t.AimX - t.X) * 1.6 + Math.Sin(t.Age * 5) * .7 * h, k); t.VY = Lerp(t.VY, (t.AimY - t.Y) * 1.6, k); t.X += t.VX * dt; t.Y += t.VY * dt; if (t.Leaving) t.Y -= 3 * h * dt; t.Turn += dt;
            }
        }

        /// <summary>Counts quick left-right reversals. 0 none, 1 gentle, 2 hard.</summary>
        int Shake(double dx, double dt, double dpi)
        {
            swingTime += dt; int found = 0;
            if (dx != 0)
            {
                int sg = Math.Sign(dx);
                if (sg != swingSign)
                {
                    if (Math.Abs(swing) > 18 * dpi && swingTime < .4) swings.Enqueue(new[] { Clock, Math.Abs(swing) / dpi });
                    else swings.Clear();
                    swing = 0; swingTime = 0; swingSign = sg;
                    while (swings.Count > 0 && Clock - swings.Peek()[0] > 1.1) swings.Dequeue();
                    if (swings.Count >= 5)
                    {
                        double sum = swings.Sum(w => w[1]), v = sum / Math.Max(.2, Clock - swings.Peek()[0] + .1);
                        found = v > 2400 && swings.Count >= 6 ? 2 : v < 2400 ? 1 : 0;
                    }
                }
                swing += dx;
            }
            return found;
        }
    }
}
