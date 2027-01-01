using System;
using System.Collections.Generic;
using System.Drawing;

namespace MeowCursor
{
    /// <summary>Drives the cat's brain with a scripted mouse, no screen needed.</summary>
    static class Tests
    {
        static int failed, passed; static Body body;
        static void Check(bool ok, string what) { if (ok) passed++; else { failed++; Console.WriteLine("  FAIL  " + what); } }

        sealed class Rig
        {
            public Brain B; public Rig(int seed = 1) { B = new Brain(body.Clips, seed); }
            public int Meows; public double Top; public HashSet<string> Did = new HashSet<string>(), Toys = new HashSet<string>(); public bool Inside = true;
            public Senses S = new Senses { X = 800, Y = 500, Left = 0, Top = 0, Right = 1920, Bottom = 1080 };
            public List<string> Seen = new List<string>();
            public void Tick()
            {
                double x = B.X, y = B.Y; bool first = B.Clock == 0; B.Step(1 / 60.0, S); if (!first) Top = Math.Max(Top, Math.Sqrt((B.X - x) * (B.X - x) + (B.Y - y) * (B.Y - y)) * 60 / S.Height);
                Did.Add(B.Doing); if (B.Toy != null) Toys.Add(B.Toy.Kind.ToString()); foreach (var n in B.Sounds) if (n == "meow") Meows++; B.Sounds.Clear(); Inside &= B.X > S.Left && B.X < S.Right && B.Y > S.Top && B.Y <= S.Bottom;
                S.LeftDown = S.RightDown = S.MiddleDown = S.Volume = false; S.Wheel = 0; if (Seen.Count == 0 || Seen[Seen.Count - 1] != B.Name) Seen.Add(B.Name);
            }
            public Rig Type(double sec) { for (int i = 0; i < sec * 60; i++) { S.Typing = i % 20 == 0; Tick(); } S.Typing = false; return this; }
            public Rig Until(Func<Rig, bool> ok, double sec) { for (int i = 0; i < sec * 60 && !ok(this); i++) Tick(); return this; }
            public double Gap { get { return Math.Sqrt(Math.Pow(B.X - S.X, 2) + Math.Pow(B.Y - S.Y - .25 * S.Height, 2)) / S.Height; } }
            /// <summary>Beside the pointer, standing and calm.</summary>
            public Rig Meet() { Move(300, 0, .5); for (int i = 0; i < 300 && !(B.Name == "idle" && Gap < 1.3); i++) { S.X += i % 2 == 0 ? 1 : -1; Tick(); } return this; }
            public Rig Wait(double sec) { for (int i = 0; i < sec * 60; i++) Tick(); return this; }
            public Rig Move(double vx, double vy, double sec) { for (int i = 0; i < sec * 60; i++) { S.X += vx / 60; S.Y += vy / 60; Tick(); } return this; }
            public Rig Shake(double amp, double hz, double sec) { double x0 = S.X; for (int i = 0; i < sec * 60; i++) { S.X = x0 + Math.Round(amp * Math.Sin(i / 60.0 * hz * 2 * Math.PI)); Tick(); } return this; }
            public bool Saw(string n) { return Seen.Contains(n); }
        }

        static string Only;                              // "id=rera" keeps Cast and Wardrobes to one character
        /// <summary>Runs everything, or only the parts named on the command line.</summary>
        static int Main(string[] only)
        {
            foreach (var o in only) if (o.StartsWith("id=")) Only = o.Substring(3); only = Array.FindAll(only, o => !o.StartsWith("id="));
            body = Body.FromResource();
            foreach (var part in new Action[] { Looks, Smooth, Cast, Sounds, Chasing, Near, Shaking, Will, Moods, ToyBox, Ball, Prefs, Wardrobes, Noise, FindsText, MapsText, AvoidsText })
                if (only.Length == 0 || Array.IndexOf(only, part.Method.Name) >= 0) part();
            Console.WriteLine(passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }

        static void Looks()
        {
            foreach (var n in new[] { "idle", "walk", "run", "sit", "sit_loop", "load", "lie", "lie_loop", "sleep_in", "sleep", "wake", "tap_l", "tap_r", "both", "roll", "dizzy", "purr", "stretch", "meow", "grab", "groom", "scratch", "yawn", "loaf", "stalk", "pounce", "leap", "tail", "belly", "startle", "sneeze", "stare" })
                Check(body.Clips.ContainsKey(n), "sheet has " + n);
            using (var studio = new Studio(body)) foreach (var a in body.Clips.Values) for (int d = 0; d < 8; d++)
            {
                var m = new Motion(body); for (int i = 0; i < 20; i++) m.Preview(.05, a.Name, a.Frames / 2, d * Math.PI / 4, 0); var pic = studio.Draw(m, Coat.Presets[(a.Frames + d) % Coat.Presets.Length], 100, .3, .7); int solid = 0, edge = 0;
                for (int y = 0; y < pic.Height; y++) for (int x = 0; x < pic.Width; x++) { var bits = pic.GetPixel(x, y); if (bits.A == 255) solid++; if (bits.A > 250 && (x == 0 || y == 0 || x == pic.Width - 1 || y == pic.Height - 1)) edge++; } Check(solid > 1800, a.Name + " " + d + " shows a cat (" + solid + ")"); Check(edge == 0, a.Name + " " + d + " is not cut off (" + edge + ")");
            }
        }
        /// <summary>Between two pictures nothing may hop, whatever she is doing.</summary>
        static void Smooth()
        {
            double turn = 0, hop = 0, start = 0; string where = "", what = ""; var was = new float[body.PoseSize]; int cat = body.Bones.Length;
            for (int seed = 0; seed < 6; seed++)
            {
                var r = new Rig(seed); var m = new Motion(body); var q = new Random(seed); double u = 88 / Body.Standing, lastSpeed = 0;
                for (int i = 0; i < 100 * 120; i++)
                {
                    if (i % 700 < 60) { r.S.X = Math.Max(0, Math.Min(1900, r.S.X + (seed % 2 == 0 ? 22 : -22) * (i / 700 % 2 == 0 ? 1 : -1))); r.S.Y = 500 + 200 * Math.Sin(i * .02); } r.S.Typing = i % 90 == 0; if (i % 2000 == 1500) r.B.Ask(MainWindow.ToyList[q.Next(5)][0]); r.S.LeftDown = i % 1100 == 90;
                    double angle = r.B.Angle, x = r.B.X, y = r.B.Y; r.B.Step(.01, r.S); r.B.Sounds.Clear(); Array.Copy(m.Pose, was, was.Length); m.Step(.01, r.B, u); if (i < 5) continue; turn = Math.Max(turn, Math.Abs(Motion.Wrap(r.B.Angle - angle)) * 180 / Math.PI);
                    double speed = Math.Sqrt(Math.Pow(r.B.X - x, 2) + Math.Pow(r.B.Y - y, 2)) / .01 / 88; if (Math.Abs(speed - lastSpeed) > start) { start = Math.Abs(speed - lastSpeed); where = r.B.Doing + "/" + r.B.Name; } lastSpeed = speed;
                    for (int b = 0; b < cat; b++) { if (body.Bones[b].StartsWith("eye") || body.Bones[b].StartsWith("pup") || body.Bones[b].StartsWith("mouth")) continue; double d = 0; for (int k = 0; k < 3; k++) d += Math.Pow(m.Pose[b * 10 + k] - was[b * 10 + k], 2); if (d > hop * hop) { hop = Math.Sqrt(d); what = body.Bones[b] + " in " + r.B.Doing + "/" + r.B.Name; } }
                }
            }
            Console.WriteLine("  smoothness at 100 pictures/s: turns {0:0.0} deg at most, a part of her moves {1:0.000} units at most ({2}), speed changes {3:0.0} cat heights/s at most ({4})", turn, hop, what, start, where);
            Check(turn < 13, "turns smoothly, " + turn); Check(hop < .16, "no part of her hops, " + hop + " " + what);
        }
        /// <summary>Verifies Chiikawa, Hachiware, and Usagi: all 32 clips, zero clipping across 8 angles, and 100 Hz smoothness.</summary>
        static void Cast()
        {
            var cast = Body.LoadCast();
            string[] req = { "idle", "walk", "run", "sit", "sit_loop", "load", "lie", "lie_loop", "sleep_in", "sleep", "wake", "tap_l", "tap_r", "both", "roll", "dizzy", "purr", "stretch", "meow", "grab", "groom", "scratch", "yawn", "loaf", "stalk", "pounce", "leap", "tail", "belly", "startle", "sneeze", "stare" };
            using (var studio = new Studio(cast[Settings.DefaultCharacter]))
            {
                if (Settings.IsPublic)
                {
                    Check(typeof(Tests).Assembly.GetManifestResourceStream("cat3d.bin") == null, "public build omits cat3d.bin resource");
                    Check(!cast.ContainsKey("cat"), "public cast never contains cat");
                    Check(Array.FindIndex(CharacterInfo.All, c => c.Id == "cat") < 0, "the character picker has no cat");
                    Check(Settings.DefaultCharacter == "usagiGreen", "public default character is usagiGreen");
                    Check(Array.IndexOf(CharacterInfo.DittoTargets, "cat") < 0, "public ditto cannot transform into cat");
                }
                foreach (var info in CharacterInfo.All)
                {
                    if (info.Id == Settings.DefaultCharacter || Only != null && info.Id != Only) continue;
                    var cb = cast[info.Id];
                    foreach (var n in req) Check(cb.Clips.ContainsKey(n), info.Id + " has " + n);
                    foreach (var a in cb.Clips.Values) for (int d = 0; d < 8; d++)
                    {
                        var m = new Motion(cb); for (int i = 0; i < 20; i++) m.Preview(.05, a.Name, a.Frames / 2, d * Math.PI / 4, 0);
                        var pic = studio.Draw(m, info.FixedCoat, 100, .3, .7); int solid = 0, edge = 0;
                        for (int y = 0; y < pic.Height; y++) for (int x = 0; x < pic.Width; x++)
                        {
                            var bits = pic.GetPixel(x, y); if (bits.A == 255) solid++;
                            if (bits.A > 250 && (x == 0 || y == 0 || x == pic.Width - 1 || y == pic.Height - 1)) edge++;
                        }
                        Check(solid > 1800, info.Id + " " + a.Name + " " + d + " shows character (" + solid + ")");
                        Check(edge == 0, info.Id + " " + a.Name + " " + d + " is not cut off (" + edge + ")");
                    }
                    Check(cb.Clips.ContainsKey("slash") == (info.Id=="usagiGreen"), info.Id+" sword skin");
                    if (info.Id=="pikachu")
                    {
                        foreach(var action in new[]{"pikadance","pokeball"}) {
                            var pika=new Rig(7);
                            pika.B.Use(cb.Clips);
                            pika.Meet();
                            pika.B.Ask(action);
                            pika.Until(z=>z.B.Name==action,2);
                            Check(pika.B.Name==action,"Pikachu performs "+action);
                            pika.Wait(cb.Clips[action].Seconds+.25);
                            Check(pika.B.Name!=action,"Pikachu exits "+action);
                        }
                    }
                    if (info.Id=="momonga")
                    {
                        var idleActor=new Rig(5);
                        idleActor.B.Use(cb.Clips);
                        idleActor.Type(1800);
                        Check(idleActor.Did.Contains("cry") && idleActor.Saw("cry"),"Momonga cries spontaneously");
                        Check(!cb.Clips.ContainsKey("shout"),"Momonga has one startled pose");
                        foreach (var action in new[]{"iyada","startle","please","cry"})
                        {
                            var actor=new Rig(7);
                            actor.B.Use(cb.Clips);
                            actor.Meet();
                            actor.B.Ask(action);
                            actor.Until(z=>z.B.Name==action,2);
                            Check(actor.B.Name==action,"Momonga performs "+action);
                            actor.Wait(cb.Clips[action].Seconds+.25);
                            Check(actor.B.Name!=action,"Momonga exits "+action);
                        }
                    }
                    if (info.Id=="shin")
                    {
                        foreach(int wheel in new[]{-120,120})
                        {
                            var rolling=new Rig(8);
                            rolling.B.Use(cb.Clips);
                            rolling.Meet();
                            rolling.S.Wheel=wheel;
                            rolling.Wait(.6);
                            Check(rolling.B.Name=="roll","Shin finishes a somersault on a single wheel notch");
                            rolling.Wait(.85);
                            Check(rolling.B.Name!="roll","Shin returns to standing");
                            for(int i=0;i<25;i++) {
                                rolling.S.Wheel=wheel;
                                rolling.Wait(.12);
                                if(i>2) Check(rolling.B.Name=="roll","Continuous Shin roll");
                            }
                            Check(Math.Abs(rolling.B.T)>cb.Clips["roll"].Frames*2,"No phase reset");
                            rolling.Wait(1.65);
                            Check(rolling.B.Name!="roll" && rolling.B.Name!="tuck","Unfold after scroll");
                            var repeat=new Rig(8);
                            repeat.B.Use(cb.Clips);
                            repeat.Meet();
                            repeat.S.Wheel=wheel;
                            repeat.Until(z=>z.B.Name=="roll",1);
                            repeat.Until(z=>z.B.Name=="tuck",1.5);
                            repeat.S.Wheel=wheel;
                            repeat.Wait(.65);
                            Check(repeat.B.Name=="roll" && Math.Abs(repeat.B.T)>1,"Scroll while unfolding");
                            repeat.Wait(1.55);
                            Check(repeat.B.Name!="roll","Second turn completes");
                        }
                        var nap=new Rig(4);
                        nap.B.Use(cb.Clips);
                        nap.Meet().Until(z=>z.Saw("sleep"),500);
                        Check(nap.Saw("sleep") && !nap.Saw("lie_loop"),"Shin naps without an awake lying hold");
                        foreach (var action in new[]{"hero","wave","victory","groove","hipdance"})
                        {
                            var actor=new Rig(4);
                            actor.B.Use(cb.Clips);
                            actor.Meet();
                            actor.B.Ask(action);
                            actor.Until(z=>z.B.Name==action,action=="hipdance"?2:.6);
                            if(action=="hipdance") Check(actor.B.Dir==4 && Math.Abs(Motion.Wrap(actor.B.Angle+Math.PI))<.025,"Shin settles before dancing");
                            Check(actor.B.Name==action,"Shin can perform "+action);
                            actor.Wait(cb.Clips[action].Seconds+.15);
                            Check(actor.B.Name!=action,"Shin recovers from "+action);
                        }
                    }
                    if (info.Id=="ciko")
                    {
                        var idleActor=new Rig(5);
                        idleActor.B.Use(cb.Clips);
                        idleActor.Type(1800);
                        Check(idleActor.Saw("wave") && idleActor.Saw("cheer"),"Ciko waves and cheers spontaneously");
                        foreach (var action in new[]{"wave","cheer"})
                        {
                            var actor=new Rig(7);
                            actor.B.Use(cb.Clips);
                            actor.Meet();
                            actor.B.Ask(action);
                            actor.Until(z=>z.B.Name==action,2);
                            Check(actor.B.Name==action,"Ciko performs "+action);
                            actor.Wait(cb.Clips[action].Seconds+.25);
                            Check(actor.B.Name!=action,"Ciko exits "+action);
                        }
                    }
                    if (info.Id=="iora")
                    {
                        var evening=new Rig(5);
                        evening.B.Use(cb.Clips);
                        evening.S.Dark=true;
                        evening.Type(1800);
                        foreach (var action in new[]{"giggle","silly","idea","smelly","spooked"}) Check(evening.Saw(action),"Iora does "+action+" by herself");
                        int night=0, day=0;
                        for (int seed=0;seed<4;seed++) foreach (bool dark in new[]{true,false})
                        {
                            var hours=new Rig(seed+20);
                            hours.B.Use(cb.Clips);
                            hours.S.Dark=dark;
                            hours.Type(1500);
                            int times=hours.Seen.FindAll(n=>n=="spooked").Count;
                            if (dark) night+=times; else day+=times;
                        }
                        Check(night>day,"Iora is spooked more often in the dark ("+night+" against "+day+")");
                        foreach (var action in new[]{"wave","cheer","giggle","silly","idea","smelly","spooked"})
                        {
                            var actor=new Rig(7);
                            actor.B.Use(cb.Clips);
                            actor.Meet();
                            actor.B.Ask(action);
                            actor.Until(z=>z.B.Name==action,5);
                            Check(actor.B.Name==action,"Iora performs "+action);
                            actor.Wait(cb.Clips[action].Seconds+.25);
                            Check(actor.B.Name!=action,"Iora exits "+action);
                        }
                    }
                    if (info.Id=="rera")
                    {
                        var day=new Rig(5);
                        day.B.Use(cb.Clips);
                        day.Type(2400);
                        foreach (var action in new[]{"cast","draw","craft","knit","scrap","wave","buggy","bird_in","bird_fly","bird_idle","bird_out"}) Check(day.Saw(action),"Rera does "+action+" by herself");
                        foreach (var pair in new[]{"cast","draw","craft","knit","scrap","wave","buggy","bird:bird_in"})
                        {
                            var ask=pair.Split(':'); string action=ask[ask.Length-1];
                            var actor=new Rig(7);
                            actor.B.Use(cb.Clips);
                            actor.Meet();
                            actor.B.Ask(ask[0]);
                            actor.Until(z=>z.B.Name==action,5);
                            Check(actor.B.Name==action,"Rera performs "+action);
                            actor.Until(z=>z.B.Name!=action,25);
                            Check(actor.B.Name!=action,"Rera exits "+action);
                        }
                        // as a raven: follows at once and without turning back first, a click ends the spell
                        var raven=new Rig(7);
                        raven.B.Use(cb.Clips);
                        raven.Meet();
                        raven.B.Ask("bird");
                        raven.Until(z=>z.B.Bird && z.B.Name=="bird_idle",8);
                        Check(raven.B.Bird,"Rera is a raven");
                        double from=raven.B.X;
                        raven.Move(700,0,.4);
                        Check(raven.B.Bird && raven.B.Doing=="chase" && raven.B.Name=="bird_fly" && raven.B.X>from+88,"the raven follows at once, "+raven.B.Doing+" "+raven.B.Name+" "+(raven.B.X-from));
                        raven.Until(z=>z.Gap<1.2,4);
                        Check(raven.Gap<1.2,"the raven catches up, "+raven.Gap);
                        raven.Wait(.3);
                        raven.S.LeftDown=true;
                        raven.Tick();
                        raven.Until(z=>z.B.Name=="tap_l",3);
                        Check(!raven.B.Bird && raven.B.Name=="tap_l","a click turns the raven back into Rera, "+raven.B.Name);
                        raven=new Rig(7);
                        raven.B.Use(cb.Clips);
                        raven.Meet();
                        raven.B.Ask("bird");
                        raven.Until(z=>z.B.Bird,8);
                        raven.B.Use(cast["ciko"].Clips);
                        raven.Wait(5);
                        Check(!raven.B.Bird && cast["ciko"].Clips.ContainsKey(raven.B.Name),"another character is no raven");
                        // following is as quick as Iora's
                        double hers=0, others=0;
                        for (int seed=0;seed<20;seed++) foreach (var who in new[]{"rera","iora"})
                        {
                            var race=new Rig(seed); race.B.Use(cast[who].Clips); race.Meet(); race.Move(2400,0,.35); double began=race.B.Clock; race.Until(z=>z.Gap<1.2,6);
                            if (who=="rera") hers+=race.B.Clock-began; else others+=race.B.Clock-began;
                        }
                        Check(hers<others*1.05,"Rera follows as quickly as Iora, "+hers/20+" s against "+others/20+" s");
                    }
                    if (info.Id=="usagiGreen")
                    {
                        var swing = new Rig();
                        swing.B.Use(cb.Clips);
                        swing.Meet();
                        swing.S.LeftDown=true;
                        swing.Tick();
                        swing.Until(z=>z.B.Name=="slash",.3);
                        Check(swing.B.Name=="slash","left click swings sword");
                        swing.Wait(.2);
                        double before = swing.B.T;
                        swing.S.LeftDown=true;
                        swing.Tick();
                        Check(swing.B.Name=="slash" && swing.B.T>before,"double click preserves downstroke");
                        swing.Wait(.55);
                        Check(swing.B.Name!="slash","swing finishes");
                    }
                    // 100 Hz smoothness check across 2 seeds (60 seconds each)
                    double hop = 0; string what = ""; var was = new float[cb.PoseSize]; int nb = cb.Bones.Length;
                    for (int seed = 0; seed < 2; seed++)
                    {
                        var r = new Rig(seed + 10); r.B.Use(cb.Clips); var m = new Motion(cb); var q = new Random(seed + 10); double u = 88 / Body.Standing;
                        for (int i = 0; i < 100 * 60; i++)
                        {
                            if (i % 700 < 60) { r.S.X = Math.Max(0, Math.Min(1900, r.S.X + (seed % 2 == 0 ? 22 : -22) * (i / 700 % 2 == 0 ? 1 : -1))); r.S.Y = 500 + 200 * Math.Sin(i * .02); }
                            r.S.Typing = i % 90 == 0; if (i % 1800 == 900) r.B.Ask(MainWindow.ToyList[q.Next(5)][0]); r.S.LeftDown = i % 1100 == 90;
                            if (info.Id == "usagi" && i == 2500) { r.B.Use(cb.Clips); r.B.Ask("dance"); }
                            r.B.Step(.01, r.S); r.B.Sounds.Clear(); Array.Copy(m.Pose, was, was.Length); m.Step(.01, r.B, u); if (i < 5) continue;
                            for (int b = 0; b < nb; b++)
                            {
                                if (cb.Bones[b].StartsWith("eye") || cb.Bones[b].StartsWith("pup") || cb.Bones[b].StartsWith("mouth")) continue;
                                if (m.Pose[b * 10 + 7] < .01f || was[b * 10 + 7] < .01f || cb.Bones[b].StartsWith("spark")) continue;      // not to be seen, or a spark of magic
                                double d = 0; for (int k = 0; k < 3; k++) d += Math.Pow(m.Pose[b * 10 + k] - was[b * 10 + k], 2);
                                if (d > hop * hop) { hop = Math.Sqrt(d); what = cb.Bones[b] + " in " + r.B.Doing + "/" + r.B.Name; }
                            }
                        }
                    }
                    Console.WriteLine("  {0} smoothness at 100 pictures/s: max bone move {1:0.000} units ({2})", info.Id, hop, what);
                    Check(hop < .16, info.Id + " moves smoothly, " + hop + " " + what);
                }
                // Verify Ditto Transform renders cleanly across all playable target characters
                int wantTargets = Settings.IsPublic ? 12 : 13;
                Check(CharacterInfo.DittoTargets.Length == wantTargets, "ditto has all " + wantTargets + " transform targets (" + CharacterInfo.DittoTargets.Length + ")");
                foreach (var tid in CharacterInfo.DittoTargets)
                {
                    var tb = cast[tid]; var m = new Motion(tb); for (int i = 0; i < 20; i++) m.Preview(.05, "idle", 0, .2, 0);
                    var coat = CharacterInfo.Find(tid).FixedCoat ?? Coat.Presets[1];
                    var pic = studio.Draw(m, coat, 120, 0, 0, true, true); int solid = 0, edge = 0;
                    for (int y = 0; y < pic.Height; y++) for (int x = 0; x < pic.Width; x++)
                    {
                        var bits = pic.GetPixel(x, y); if (bits.A == 255) solid++;
                        if (bits.A > 250 && (x == 0 || y == 0 || x == pic.Width - 1 || y == pic.Height - 1)) edge++;
                    }
                    Check(solid > 2000 && edge == 0, "ditto transformed as " + tid + " draws cleanly (" + solid + ", edge " + edge + ")");
                }
                // Verify Shading OFF (low-lag mode) renders cleanly without artifacts or cutoff
                foreach (var sid in new[] { Settings.DefaultCharacter, "usagiGreen", "pikachu", "shin", "ciko", "iora", "rera", "ditto" })
                {
                    var sb = cast[sid]; var m = new Motion(sb); for (int i = 0; i < 20; i++) m.Preview(.05, "idle", 0, -.2, 0);
                    var coat = CharacterInfo.Find(sid).FixedCoat ?? Coat.Presets[0];
                    var pic = studio.Draw(m, coat, 110, 0, 0, false, false); int solid = 0, edge = 0;
                    for (int y = 0; y < pic.Height; y++) for (int x = 0; x < pic.Width; x++)
                    {
                        var bits = pic.GetPixel(x, y); if (bits.A == 255) solid++;
                        if (bits.A > 250 && (x == 0 || y == 0 || x == pic.Width - 1 || y == pic.Height - 1)) edge++;
                    }
                    Check(solid > 1800 && edge == 0, sid + " shading=false draws cleanly (" + solid + ", edge " + edge + ")");
                }
            }
        }
        /// <summary>Every costume, hair style and face of the Customise tab can be put on, and settings keep them.</summary>
        static void Wardrobes()
        {
            var look = Look.Parse("eye=round;eye%120;hair#ffc857;nose%999;mouth%x;bad;=;brow=a b;trim#12"); Check(look.ToString() == "eye=round;eye%120;nose%150;hair#FFC857", "a look reads what makes sense: " + look);
            Check(Look.Parse(look.ToString()).ToString() == look.ToString(), "a look survives writing and reading"); look.SetSize("eye", 100); look.SetSize("nose", 100); look.SetPick("eye", null); look.SetColour("hair", null); Check(look.Empty, "a look can go back to nothing");
            var s = new Settings(); Check(s.CoatFor("ciko") == CharacterInfo.Find("ciko").FixedCoat, "nobody is dressed to begin with"); s.SetLook("ciko", Look.Parse("costume=cape;fur#112233")); s.SetLook("shin", Look.Parse("fur#445566"));
            var t = Settings.Parse(s.Serialize()); Check(t.LookFor("ciko").ToString() == "costume=cape;fur#112233" && t.CoatFor("ciko").Base == 0x112233 && t.CoatFor("ciko").Look != null && t.CoatFor("shin").Base == 0x445566, "settings keep every look");
            var u = t.Clone(); t.SetLook("ciko", null); Check(u.CoatFor("ciko").Base == 0x112233 && t.CoatFor("ciko").Look == null, "a copy of the settings keeps its own looks"); u.LookFor("ciko").SetColour("fur", 0); Check(u.CoatFor("ciko").Base == 0x112233, "a look only changes when it is put back");
            foreach (var id in new[] { "ciko", "iora", "rera" })
            {
                if (Only != null && id != Only) continue; var b = Body.FromResource(id + "3d.bin", true, id); var w = b.Wardrobe; Check(w != null, id + " has a wardrobe"); var plain = w.Dress(b, null); Check(plain.Tris.Length == b.Tris.Length, id + " is born in the first choices"); int looks = 0;
                Check(w.Dress(b, Look.Parse("costume=nothingLikeThis;hair=neither")).Tris.Length == plain.Tris.Length, id + " ignores an unknown choice");
                using (var studio = new Studio(b)) foreach (var slot in new[] { "costume", "hair", "eye", "brow", "lash", "nose", "mouth" })
                {
                    var options = w.Options(slot); Check(options.Count >= 5, id + " can choose a " + slot + " (" + options.Count + ")"); string was = null;
                    foreach (var o in options)
                    {
                        var l = Look.Parse(slot + "=" + o + ";" + slot + "%150;outfit#2A9D8F;hair#FFC857"); var m = w.Dress(b, l); int max = 0; bool fine = true; foreach (int k in m.Tris) { max = Math.Max(max, k); fine &= k >= 0; } foreach (float v in m.Verts) fine &= !float.IsNaN(v) && Math.Abs(v) < 100;
                        Check(fine && max < m.Verts.Length / Body.Vert && m.BoneOf.Length / 4 == m.Verts.Length / Body.Vert, id + " " + slot + " " + o + " is sound"); looks++;
                        var set = new Settings(); set.SetLook(id, l); string face = "";
                        foreach (var clip in new[] { "idle", "run", "roll", "sleep" })
                        {
                            var mo = new Motion(b); for (int i = 0; i < 10; i++) mo.Preview(.05, clip, b.Clips[clip].Frames / 2, .3, 0); var pic = studio.Draw(mo, set.CoatFor(id), 100, 0, 0); int solid = 0, edge = 0, sum = 0;
                            for (int y = 0; y < pic.Height; y++) for (int x = 0; x < pic.Width; x++) { var c = pic.GetPixel(x, y); if (c.A == 255) solid++; if (c.A > 250 && (x == 0 || y == 0 || x == pic.Width - 1 || y == pic.Height - 1)) edge++; sum = unchecked(sum * 31 + c.ToArgb()); }
                            Check(solid > 1800 && edge == 0, id + " " + slot + " " + o + " " + clip + " draws cleanly (" + solid + ", edge " + edge + ")"); if (clip == "idle") face = sum.ToString();
                        }
                        Check(face != was, id + " " + slot + " " + o + " looks different"); was = face;
                    }
                }
                Console.WriteLine("  {0} has {1} choices", id, looks);
            }
        }
        static void Sounds()
        {
            var v = new Voice(); var names = new List<string>(v.Names);
            foreach (var n in new[] { "meow", "mew", "yawn", "sneeze", "purr", "usagi:meow", "usagi:mew", "usagi:yawn", "usagi:sneeze", "usagi:dance", "momonga:iyada" }) Check(names.Contains(n), "voice has " + n);
            using (var r = new System.IO.BinaryReader(typeof(Tests).Assembly.GetManifestResourceStream("voice.bin")))
                for (int n = r.ReadUInt16(); n > 0; n--)
                {
                    string name = r.ReadString(); var w = r.ReadBytes(r.ReadInt32()); int peak = 0, ends = Math.Max(Math.Abs((int)BitConverter.ToInt16(w, 44)), Math.Abs((int)BitConverter.ToInt16(w, w.Length - 2))); for (int i = 44; i + 1 < w.Length; i += 2) peak = Math.Max(peak, Math.Abs((int)BitConverter.ToInt16(w, i)));
                    Check(BitConverter.ToInt32(w, 40) == w.Length - 44 && peak > 9000 && peak < 32000, name + " is a sound, peak " + peak); if (name != "purr") Check(ends < 400, name + " starts and ends without a click, " + ends);
                    var q = Voice.Scale(w, 0); bool silent = true; for (int i = 44; i < q.Length; i++) silent &= q[i] == 0; Check(silent, name + " can be silent");
                }
        }
        static void Chasing()
        {
            var r = new Rig(); r.Wait(.2); double x = r.B.X; r.Move(1800, 0, .4); Check(r.B.Doing == "chase" && r.B.Name == "run" && r.B.Dir == 2, "runs after a fast pointer, " + r.B.Doing + " " + r.B.Name + " " + r.B.Dir); Check(r.Top < 15, "never jumps, " + r.Top);
            r.Until(q => q.Gap < 1.2, 3); Check(r.Gap < 1.2 && r.Gap > .3, "stops beside it, " + r.Gap);
            // from anything she might be doing: usually at once, always in the end
            int quick = 0, always = 0, all = 60; for (int i = 0; i < all; i++) { r = new Rig(i); r.Wait(8 + i); r.Until(q => q.B.Doing != "purr", 5); for (int k = 0; k < 60; k++) { r.S.X += k % 60 < 30 ? 14 : -14; r.Tick(); } if (r.Did.Contains("chase") && r.B.Doing == "chase") quick++; for (int k = 0; k < 240; k++) { r.S.X += k % 60 < 30 ? 14 : -14; r.Tick(); } if (r.B.Doing == "chase" && r.Gap < 9) always++; }
            Check(quick > all * .6 && quick < all, "usually comes at once: " + quick + " of " + all); Check(always > all * .9, "comes in the end: " + always + " of " + all);
            r = new Rig(); r.Wait(.2); r.Move(900, 0, .5); r.Until(q => q.B.Doing != "chase", 8); Check(r.B.Doing != "chase", "goes her own way when the mouse rests, " + r.B.Doing);
            r = new Rig(); r.Move(900, 0, .5); r.Type(2.5); Check(r.B.Doing != "chase", "and while you type, " + r.B.Doing);
        }
        static void Near()
        {
            var r = new Rig(); r.Meet(); r.S.LeftDown = true; r.Wait(.1); Check(r.B.Name == (body.Clips.ContainsKey("slash") ? "slash" : "tap_l"), "left click, is " + r.B.Name); r.Wait(1.6); r.Meet(); r.S.RightDown = true; r.Wait(.1); Check(r.B.Name == "tap_r", "right click, is " + r.B.Name);
            r.Wait(1.6); r.Meet(); r.S.MiddleDown = true; r.Wait(.1); Check(r.B.Name == "both", "middle click, is " + r.B.Name); r.Wait(1.6);
            r.Meet(); r.S.LeftHeld = true; r.Move(60, 0, .6); r.Move(-60, 0, .4); Check(r.Saw("grab"), "dragging near her grabs: " + string.Join(",", r.Seen)); r.S.LeftHeld = false;
            r = new Rig(); r.Meet(); r.S.Wheel = -120; r.Wait(.15); Check(r.B.Name == "roll", "scrolling rolls, is " + r.B.Name); r.Wait(1); Check(r.B.Name != "roll", "stops rolling");
            r = new Rig(); r.Meet(); r.S.X += 900; r.S.LeftDown = true; r.Tick(); r.Wait(.05); Check(!r.B.Name.StartsWith("tap"), "a click far away is none of her business");
            r = new Rig(); r.Meet(); r.S.Busy = true; r.Wait(1.6); Check(r.B.Name == "load", "waits while Windows is busy, is " + r.B.Name); r.S.Busy = false; r.Wait(.2); Check(r.B.Name != "load", "stops waiting");
            r = new Rig(); r.Wait(3); r.S.Volume = true; r.Until(q => q.B.Name == "meow", 3); Check(r.B.Name == "meow", "volume meows, is " + r.B.Name); r.Wait(1); Check(r.Meows == 1, "with one sound, " + r.Meows);
        }
        static void Shaking()
        {
            var r = new Rig(); r.Meet(); r.Shake(35, 3.5, 1.2); Check(r.Saw("purr") && !r.Saw("dizzy"), "gentle shake purrs: " + string.Join(",", r.Seen)); r.Until(q => q.B.Name != "purr", 8); Check(r.B.Name != "purr", "purr ends");
            r = new Rig(); r.Shake(260, 5, 1.2); Check(r.Did.Contains("dizzy"), "hard shake makes her dizzy: " + string.Join(",", r.Seen)); r.Wait(5); Check(r.B.Doing != "dizzy", "she recovers");
            r = new Rig(); r.Move(900, 200, .5); r.Move(-900, 100, .5); r.Move(700, -200, .5); Check(!r.Saw("purr") && !r.Saw("dizzy"), "ordinary movement is not shaking: " + string.Join(",", r.Seen));
        }
        static void Will()
        {
            var r = new Rig(5); r.S.X = 960; r.Type(1200); double min = 1200 / 60.0;                     // twenty minutes at the keyboard
            foreach (var n in new[] { "wander", "groom", "nap", "tail", "belly", "loaf", "yawn", "visit", "hunt", "stare", "scratch", "stretch" }) Check(r.Did.Contains(n), "of her own accord: " + n);
            foreach (var n in body.Clips.Keys) if (n != "dizzy" && n != "roll" && n != "load" && n != "tap_l" && n != "tap_r" && n != "both" && n != "slash" && n != "startle" && n != "sneeze" && n != "meow") Check(r.Saw(n), "uses " + n);
            Check(!r.Did.Contains("chase"), "typing is not chasing"); Check(r.Inside, "stays on the screen"); Check(r.Toys.Count == 5, "all toys turn up: " + string.Join(",", r.Toys)); Check(r.Meows >= 3 && r.Meows <= min, "meows now and then: " + r.Meows + " in 20 min"); Check(r.Top < 15, "never jumps, " + r.Top);
            var a = new Rig(1); a.Type(120); var b = new Rig(2); b.Type(120); Check(string.Join(",", a.Seen) != string.Join(",", b.Seen), "no two days are the same");
            r = new Rig(3); r.Wait(160); int asleep = 0; for (int i = 0; i < 60 * 600; i++) { r.Tick(); if (r.B.Name == "sleep") asleep++; } Check(asleep > 60 * 600 * .5, "sleeps most of the time when nobody is there: " + asleep / 360 + "%");
            r = new Rig(4); r.S.Toys = false; r.Type(900); Check(r.Toys.Count == 0, "no toys when they are switched off");
            r = new Rig(6); r.S.Left = -1280; r.S.Right = 0; r.S.X = -600; r.Type(300); Check(r.Inside, "keeps to a screen on the left, too");
        }
        /// <summary>Everything she can do ends by itself and leaves nothing behind.</summary>
        static void Moods()
        {
            for (int seed = 0; seed < 12; seed++) { var r = new Rig(100 + seed); string last = ""; double since = 0, longest = 0; string what = ""; for (int i = 0; i < 60 * 240; i++) { r.S.Typing = i % 60 == 0; r.Tick(); if (r.B.Doing != last) { last = r.B.Doing; since = 0; } since += 1 / 60.0; if (since > longest) { longest = since; what = last; } } Check(longest < 110, "nothing goes on for ever, seed " + seed + ": " + what + " " + (int)longest + " s"); }
        }
        static void ToyBox()
        {
            foreach (var t in MainWindow.ToyList) for (int seed = 0; seed < 6; seed++)
            {
                var r = new Rig(seed); r.Wait(1); r.B.Ask(t[0]); r.S.Toys = false; r.Until(q => q.B.Toy != null, 4); Check(r.B.Toy != null && r.B.Toy.Kind.ToString() == t[0], t[0] + " arrives"); r.Until(q => q.B.Toy == null, 120); Check(r.B.Toy == null, t[0] + " goes away again, seed " + seed); Check(r.Top < 15 && r.Inside, t[0] + " no jumps, " + r.Top);
                if (t[0] == "Box") { Check(!r.B.InBox && r.B.Sink == 0, "she is out of the box"); Check(r.Saw("leap") && r.Saw("sit_loop"), "she was in it"); }
                if (t[0] == "Mouse" || t[0] == "Yarn") Check(r.Saw("stalk") && r.Saw("pounce"), "hunts the " + t[0]); if (t[0] == "Cushion") Check(r.Saw("sleep"), "sleeps on the cushion"); if (t[0] == "Butterfly") Check(r.Saw("leap"), "leaps at the butterfly");
                // interrupted at any moment she comes back out and the toy still leaves
                r = new Rig(seed + 50); r.Wait(1); r.B.Ask(t[0]); r.S.Toys = false; r.Wait(3 + seed * 1.7); for (int k = 0; k < 600; k++) { r.S.X += k % 60 < 30 ? 14 : -14; r.Tick(); } Check(r.B.Doing == "chase" && !r.B.InBox && r.B.Sink == 0, "leaves the " + t[0] + " to run after you, " + r.B.Doing); r.Wait(60); Check(r.B.Toy == null, "a forgotten " + t[0] + " goes away");
            }
        }
        static void Ball()
        {
            var r = new Rig(); r.B.Hold(true); r.Wait(1); Check(r.B.Toy == null, "nothing to pick up"); r.B.Ask("Yarn"); r.Until(q => q.B.Toy != null && q.B.Toy.Pop >= 1, 5); r.S.X = r.B.Toy.X; r.S.Y = r.B.Toy.Y; r.B.Hold(true); r.Move(-200, 0, 1);
            Check(Math.Abs(r.B.Toy.X - r.S.X) < 1, "the ball sticks to the hand"); r.Move(2500, -300, .2); r.B.Hold(false); double x = r.B.Toy.X; r.Wait(.5); Check(r.B.Toy.X > x + 200, "and flies when thrown, " + (r.B.Toy.X - x)); Check(r.B.Doing == "yarn", "she goes after it, " + r.B.Doing);
            bool inside = true; for (int i = 0; i < 300; i++) { r.Tick(); if (r.B.Toy != null) inside &= r.B.Toy.X > 0 && r.B.Toy.X < 1920 && r.B.Toy.Y > 0 && r.B.Toy.Y < 1080; } Check(inside, "it bounces off the edge of the screen"); r.Until(q => q.B.Toy == null, 90); Check(r.B.Toy == null, "and is tidied away");
        }
        static void Prefs()
        {
            var dark=Settings.Parse(new Settings{DarkLink=true, Character="usagiGreen"}.Serialize());
            Check(dark.DarkLink && dark.ActiveCoat.Id=="darkLink" && dark.ActiveCoat.Eye==0xff243b,"Dark Link persists");
            Check(dark.CoatFor("usagi").Id=="usagi" && !Settings.Parse("character=usagiGreen").DarkLink,"Link colours isolated");
            var s = new Settings { Toys = false, Sound = false, Volume = 15, Laser = false, JumpOffText = true, FadeOnText = true, TextOpacity = 60, Shading = false, Size = 120, Character = "ditto" };
            s.DittoForms = new HashSet<string>(new[] { "rowlet", "usagi", "pikachu", "shin" });
            s.Coat = Coat.Presets[4].Clone(); s.Coat.Eye = 0x123456; var b = Settings.Parse(s.Serialize());
            Check(b.Serialize() == s.Serialize() && !b.Shading && b.JumpOffText && b.FadeOnText && b.TextOpacity == 60 && b.Character == "ditto" && b.DittoForms.Count == 4 && b.DittoForms.Contains("pikachu") && b.DittoForms.Contains("shin") && !b.DittoForms.Contains("nyaoha"), "settings + shading + dittoForms survive a round trip");
            Check(Settings.Parse("follow=False\nsize=90").Shading && Settings.Parse("follow=False\nsize=90").Size == 90 && Settings.Parse("follow=False\nsize=90").Character == Settings.DefaultCharacter && Settings.Parse("follow=False\nsize=90").DittoForms.Count == CharacterInfo.DittoTargets.Length, "version 1/2 settings still load with shading on and all ditto forms enabled");
            var fresh = Settings.Parse("avoidText=True\ntextOpacity=0"); Check(!fresh.JumpOffText && !fresh.FadeOnText && fresh.TextOpacity == Settings.MinOpacity && !new Settings().JumpOffText && !new Settings().FadeOnText, "minding text is off until it is chosen, also after the earlier version");
            Check(!new Settings().Cycle && Settings.Parse("cycleMinutes=0").CycleMinutes == Settings.MinCycle && Settings.Parse("cycleMinutes=9999").CycleMinutes == Settings.MaxCycle, "taking turns is off until it is chosen, and its time is tamed");
            var turn = Settings.Parse(new Settings { Cycle = true, CycleMinutes = 3, Character = CharacterInfo.All[0].Id }.Serialize()); Check(turn.Cycle && turn.CycleMinutes == 3, "taking turns survives a round trip");
            var cycler = new Cycler(); Func<int, int> after = delegate(int most) { for (int i = 1; i <= most; i++) if (cycler.Tick(turn, 1, false)) return i; return -1; }; cycler.Tick(turn, 1, false); var met = new HashSet<string>(); bool onTime = true;
            foreach (var c in CharacterInfo.All) { met.Add(turn.Character); onTime &= after(1000) == 180; } Check(onTime && met.Count == CharacterInfo.All.Length && turn.Character == CharacterInfo.All[0].Id, "everybody gets three minutes, then it starts over");
            after(100); turn.Character = "ciko"; Check(after(1000) == 181 && turn.Character == "iora", "picking somebody starts the turn again"); after(170); turn.CycleMinutes = 1; Check(after(1000) == 61, "so does another time");
            after(50); turn.Enabled = false; Check(after(1000) == -1, "nobody changes while hidden"); turn.Enabled = true; Check(after(1000) == 10, "and the turn goes on afterwards");
            after(59); var still = turn.Character; for (int i = 0; i < 100; i++) cycler.Tick(turn, 1, true); Check(turn.Character == still && after(5) == 1, "the change waits while somebody is being dressed"); turn.Cycle = false; Check(after(1000) == -1, "switched off, everybody stays");
            var pen = new Settings { Character = "ciko" }; Check(pen.Pointing == PointerStyle.Laser, "the laser is the usual pointer"); pen.Character = "rera"; Check(pen.Pointing == PointerStyle.Pencil, "Rera brings the pencil"); pen.Character = "ciko"; Check(pen.Pointing == PointerStyle.Laser, "and takes it with her");
            pen.Pointing = PointerStyle.Normal; pen.Character = "rera"; Check(pen.Pointing == PointerStyle.Pencil, "the pencil comes whatever was chosen before"); pen = Settings.Parse(pen.Serialize()); pen.Character = "iora"; Check(pen.Pointing == PointerStyle.Normal, "the plain arrow comes back, also after a restart");
            pen.Character = "rera"; pen.Pointing = PointerStyle.Laser; pen = Settings.Parse(pen.Serialize()); Check(pen.Pointing == PointerStyle.Laser, "Rera may have another pointer"); pen.Character = "shin"; Check(pen.Pointing == PointerStyle.Normal, "which does not touch the others"); pen.Pointing = PointerStyle.Pencil; Check(Settings.Parse(pen.Serialize()).Pointing == PointerStyle.Pencil, "anybody can have the pencil");
            foreach (Pointer.Extra extra in Enum.GetValues(typeof(Pointer.Extra))) foreach (int size in new[] { 48, 72, 96, 144 }) using (var pic = Pointer.Pencil(size, extra)) { int tip = pic.GetPixel(size * 5 / 64, size * 5 / 64).A, paint = 0; for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) if (pic.GetPixel(x, y).A > 200) paint++; Check(tip > 200 && paint > size * size / 6 && paint < size * size * 3 / 4, "pencil " + size + " " + extra + " has its tip at the hot spot (" + tip + ", " + paint + ")"); }
            Check(Settings.Parse("character=bogus").Character == Settings.DefaultCharacter, "bad character is tamed");
            if (Settings.IsPublic) Check(Settings.Parse("character=cat").Character == "usagiGreen", "a saved cat falls back to the default character");
            Check(Settings.Parse("dittoForms=bogus,rowlet").DittoForms.Count == 1, "bad dittoForms are tamed"); Check(Settings.Parse("volume=900").Volume == 100, "bad volume is tamed"); Check(Settings.Parse("size=99999\nbase=zzz\n=\ngarbage\npattern=77").Size == Settings.MaxSize, "bad settings are tamed");
            foreach (var c in Coat.Presets) { double h, sv, v; MainWindow.ToHsv(c.Base, out h, out sv, out v); Check(h >= 0 && h < 1 && sv <= 1 && v <= 1, "hsv " + c.Id); }
        }
        // ------------------------------------------------------------------ keeping off text
        static double Share(Bitmap pic, int cell, Rectangle where)
        {
            int w = pic.Width, h = pic.Height, n = 0, all = 0; var px = new int[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = pic.GetPixel(x, y).ToArgb();
            var f = new TextFinder(); f.Find(px, w, h, cell, 0, 0, 0, 0);
            for (int y = where.Top / cell; y < where.Bottom / cell; y++) for (int x = where.Left / cell; x < where.Right / cell; x++) { all++; if (f.Found[y * (w / cell) + x]) n++; } return n / (double)all;
        }
        /// <summary>Text of many sizes and colours is found; lines, icons, gradients and noisy pictures are not.</summary>
        static void FindsText()
        {
            const string words = "The quick brown fox jumps over the lazy dog and then sits down to read a long book about cats";
            foreach (int size in new[] { 11, 13, 16, 20, 28, 40, 60 }) foreach (var look in new[] { new[] { Color.White, Color.Black }, new[] { Color.FromArgb(30, 30, 30), Color.FromArgb(212, 212, 212) }, new[] { Color.White, Color.FromArgb(120, 120, 120) } })
                using (var pic = new Bitmap(720, 360)) using (var g = Graphics.FromImage(pic)) using (var font = new Font("Arial", size, GraphicsUnit.Pixel)) using (var ink = new SolidBrush(look[1]))
                {
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.Clear(look[0]); int line = (int)(size * 1.5); for (int i = 0; 72 + (i + 1) * line < 290; i++) g.DrawString(words.Substring(i), font, ink, new RectangleF(72, 72 + i * line, 5000, line + 9), new StringFormat(StringFormatFlags.NoWrap));
                    double on = Share(pic, 12, new Rectangle(84, 84, 600, 168)), off = Share(pic, 12, new Rectangle(0, 0, 720, 36)) + Share(pic, 12, new Rectangle(0, 0, 36, 360)); Check(on > .35 && off == 0, "finds " + size + " px text, " + on + " inside, " + off + " outside");
                }
            using (var pic = new Bitmap(720, 360)) using (var g = Graphics.FromImage(pic))
            {
                var all = new Rectangle(0, 0, 720, 360); g.Clear(Color.White); Check(Share(pic, 12, all) == 0, "an empty page has no text");
                using (var pen = new Pen(Color.Black)) { for (int x = 30; x < 720; x += 90) g.DrawLine(pen, x, 0, x, 360); for (int y = 30; y < 360; y += 24) g.DrawLine(pen, 0, y, 720, y); } Check(Share(pic, 12, all) == 0, "an empty table has no text, " + Share(pic, 12, all));
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(all, Color.Navy, Color.Orange, 30f)) g.FillRectangle(b, all); Check(Share(pic, 12, all) == 0, "a gradient has no text");
                var q = new Random(3); for (int y = 0; y < 360; y++) for (int x = 0; x < 720; x++) { int v = q.Next(256); pic.SetPixel(x, y, Color.FromArgb(v, v, v)); } Check(Share(pic, 12, all) < .02, "a noisy picture has no text, " + Share(pic, 12, all));
            }
        }
        /// <summary>What is behind her is remembered, and guessed when the text around her changes.</summary>
        static void MapsText()
        {
            var m = new TextMap(0, 0, 360, 120, 12); var none = new bool[300]; var full = new bool[300]; for (int i = 0; i < 300; i++) full[i] = true; var left = new bool[300]; for (int i = 0; i < 300; i++) left[i] = i % 30 < 10;
            m.Learn(0, 0, 30, 10, none, 10, 2, 15, 7); Check(m.Count(0, 0, 359, 119) == 0, "nothing there");
            m.Learn(0, 0, 30, 10, left, 10, 2, 15, 7); Check(m[10, 4] && m[12, 4] && !m[14, 4] && !m[20, 4], "typing that reaches her goes on behind her");
            m.Learn(0, 0, 30, 10, full, 10, 2, 15, 7); Check(m[13, 4] && m[14, 4] && m[15, 7], "a page that opens around her is behind her, too"); m.Learn(0, 0, 30, 10, none, 10, 2, 15, 7); Check(m.Count(0, 0, 359, 119) == 0, "and is gone when it closes");
            m = new TextMap(0, 0, 360, 120, 12); m.Learn(0, 0, 30, 10, left, 0, 0, -1, -1); m.Learn(0, 0, 30, 10, left, 10, 2, 15, 7); Check(!m[10, 4], "text that was there before she came does not grow behind her");
            m = new TextMap(-1920, 40, 0, 1080, 12); m[0, 0] = true; Check(m.Count(-1920, 40, -1909, 51) == 1 && m.Count(-1900, 60, -10, 1000) == 0 && m.Middle(-1920, 40, -1800, 90)[0] == -1914, "works on a screen to the left"); m[-1, 999] = true; Check(!m[-1, 999], "outside the map is no text");
        }
        static void Write(TextMap m, int x0, int y0, int x1, int y1, bool on = true) { for (int y = (y0 - m.Top) / m.Cell; y < (y1 - m.Top) / m.Cell; y++) for (int x = (x0 - m.Left) / m.Cell; x < (x1 - m.Left) / m.Cell; x++) m[x, y] = on; }
        static int Under(Rig r) { double h = r.S.Height; return r.S.Text.Count(r.B.X - .6 * h, r.B.Y - 1.12 * h, r.B.X + .6 * h, r.B.Y + .12 * h); }
        static void AvoidsText()
        {
            foreach (var who in Body.LoadCast()) for (int seed = 0; seed < 4; seed++)
            {
                var r = new Rig(seed); r.B.Use(who.Value.Clips); r.S.Text = new TextMap(0, 0, 1920, 1080, 12); r.Type(4 + seed * 9); if (r.B.Toy != null && r.B.Toy.Held) continue; r.Seen.Clear();
                Write(r.S.Text, (int)Math.Max(0, r.B.X - 420), 0, (int)Math.Min(1920, r.B.X + 420), 1080); r.Until(q => q.B.Doing == "notice", 6); Check(r.B.Doing == "notice", who.Key + " notices the text, is " + r.B.Doing);
                r.Until(q => q.B.Doing != "notice", 9); int a = r.Seen.IndexOf("startle"), b = a < 0 ? -1 : r.Seen.IndexOf("leap", a); Check(a >= 0 && b > a, who.Key + " is surprised, then jumps: " + string.Join(",", r.Seen)); Check(Under(r) == 0, who.Key + " lands clear of it, " + Under(r)); Check(!r.B.InBox && r.B.Sink == 0, "not in the box");
            }
            // an ordinary page with clear margins, the pointer often in the text: she may follow it there, but does not stay once it rests
            double on = 0, all = 0; int jumps = 0;
            for (int seed = 0; seed < 6; seed++)
            {
                var r = new Rig(seed); r.S.Text = new TextMap(0, 0, 1920, 1080, 12); Write(r.S.Text, 480, 120, 1440, 960); bool was = false;
                for (int i = 0; i < 60 * 300; i++)
                {
                    if (i % 900 < 40) { r.S.X = Math.Max(5, Math.Min(1900, r.S.X + (i / 900 % 2 == 0 ? 17 : -17))); r.S.Y = 200 + (i / 900 * 173) % 700; } r.S.Typing = i % 900 > 300 && i % 20 == 0; r.Tick(); if (i < 900) continue;
                    if (i % 900 > 340) { all++; if (Under(r) >= 3) on++; } bool now = r.B.Doing == "notice"; if (now && !was) jumps++; was = now;
                }
                Check(r.Inside, "stays on the screen beside a page");
            }
            Console.WriteLine("  five seconds after the pointer stopped she covers some of a page {0:0.0}% of the time; {1} jumps in 30 minutes", on / all * 100, jumps); Check(on / all < .06, "hardly ever stays on the page, " + on / all); Check(jumps > 20, "jumps when the pointer rests, " + jumps);
            // following is just as quick as without any text, also from the middle of the surprise and the jump
            for (int seed = 0; seed < 8; seed++)
            {
                var a = new Rig(seed); var b = new Rig(seed); b.S.Text = new TextMap(0, 0, 1920, 1080, 12); Write(b.S.Text, 600, 0, 1920, 1080); a.S.X = b.S.X = 200; a.Wait(.3); b.Wait(.3); double apart = 0;
                for (int i = 0; i < 240; i++) { a.S.X = b.S.X = 200 + i * 7; a.S.Y = b.S.Y = 500 + 200 * Math.Sin(i * .03); a.Tick(); b.Tick(); apart = Math.Max(apart, Math.Abs(a.B.X - b.B.X) + Math.Abs(a.B.Y - b.B.Y)); } Check(apart == 0, "follows onto text exactly as anywhere else, " + apart);
                b.Until(z => z.B.Doing == "notice", 3); Check(b.B.Doing == "notice", "then notices it, " + b.B.Doing); b.Wait(.3 + seed * .3); double x = b.S.X; int wait = 0; while (wait < 60 && b.B.Doing != "chase") { b.S.X -= 12; b.Tick(); wait++; } Check(wait <= 14, "comes at once from the surprise or the jump, after " + wait + " pictures");
            }
            // nowhere to go: she does not fuss
            var f = new Rig(3); f.S.Text = new TextMap(0, 0, 1920, 1080, 12); Write(f.S.Text, 0, 0, 1920, 1080); f.Type(120); int fuss = f.Seen.FindAll(n => n == "startle").Count; Check(fuss < 4, "a screen full of text does not make her jump about, " + fuss); Check(f.Inside, "stays on that screen, too");
            // the jump itself is smooth
            double hop = 0; string what = ""; foreach (var who in Body.LoadCast()) for (int seed = 0; seed < 2; seed++)
            {
                var r = new Rig(seed); r.B.Use(who.Value.Clips); var m = new Motion(who.Value); r.S.Text = new TextMap(0, 0, 1920, 1080, 12); var was = new float[who.Value.PoseSize];
                for (int i = 0; i < 100 * 40; i++)
                {
                    if (i % 1000 == 300) Write(r.S.Text, (int)Math.Max(0, r.B.X - 300), 0, (int)Math.Min(1920, r.B.X + 300), 1080); if (i % 1000 == 900) Write(r.S.Text, 0, 0, 1920, 1080, false);
                    r.B.Step(.01, r.S); r.B.Sounds.Clear(); Array.Copy(m.Pose, was, was.Length); m.Step(.01, r.B, 88 / Body.Standing); if (i < 5 || r.B.Doing != "notice") continue;
                    for (int b = 0; b < who.Value.Bones.Length; b++) { var n = who.Value.Bones[b]; if (n.StartsWith("eye") || n.StartsWith("pup") || n.StartsWith("mouth") || n.StartsWith("spark") || m.Pose[b * 10 + 7] < .01f || was[b * 10 + 7] < .01f) continue; double d = 0; for (int k = 0; k < 3; k++) d += Math.Pow(m.Pose[b * 10 + k] - was[b * 10 + k], 2); if (d > hop * hop) { hop = Math.Sqrt(d); what = who.Key + " " + n + " in " + r.B.Name; } }
                }
            }
            Check(hop < .16, "notices and jumps smoothly, " + hop + " " + what);
        }
        static void Noise()
        {
            var q = new Random(7);
            for (int seed = 0; seed < 3; seed++)
            {
                var r = new Rig(seed); bool ok = true;
                for (int i = 0; i < 60 * 600; i++)
                {
                    if (q.Next(3) == 0 && i / 1800 % 2 == 0) { r.S.X = Math.Max(0, Math.Min(1919, r.S.X + q.Next(-60, 61))); r.S.Y = Math.Max(0, Math.Min(1079, r.S.Y + q.Next(-60, 61))); }
                    if (q.Next(300) == 0) { r.S.X = q.Next(1920); r.S.Y = q.Next(1080); }
                    r.S.LeftDown = q.Next(50) == 0; r.S.LeftHeld = q.Next(4) == 0; r.S.RightDown = q.Next(90) == 0; r.S.Volume = q.Next(900) == 0; if (q.Next(80) == 0) r.S.Wheel = q.Next(-480, 480); r.S.Busy = q.Next(9) == 0; r.S.Typing = q.Next(30) == 0;
                    if (q.Next(600) == 0) r.B.Ask(MainWindow.ToyList[q.Next(5)][0]); if (q.Next(200) == 0) r.B.Hold(q.Next(2) == 0);
                    r.B.Step(q.NextDouble() * .05, r.S); int f = r.B.Frame; r.B.Sounds.Clear();
                    ok &= body.Clips.ContainsKey(r.B.Name) && f >= 0 && f < body.Clips[r.B.Name].Frames && r.B.Dir >= 0 && r.B.Dir < 8 && !double.IsNaN(r.B.X + r.B.Y) && Math.Abs(r.B.X) < 4000 && Math.Abs(r.B.Y) < 4000;
                }
                Check(ok, "ten minutes of random input, seed " + seed);
            }
        }
    }
}
