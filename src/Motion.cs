using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

namespace MeowCursor
{
    /// <summary>Turns what the brain decides into a pose. Steps follow the distance covered, one movement melts into the next, the head looks first and the tail swings behind.</summary>
    sealed class Motion
    {
        sealed class Layer { public Clip C; public double T, W; public bool Leaving; }
        Body body; float[] a, b; readonly List<Layer> layers = new List<Layer>(); double phase, idle, run, going, look, lookV, sway, swayV, lastX = double.NaN, lastY;
        readonly double[] plume = new double[6], plumeSpeed = new double[6];
        public Body Body { get { return body; } }
        public float[] Pose; public double Angle; public float HeadX, HeadY;       // HeadX, HeadY: middle of her head from the floor point, on screen, in art units
        public Motion(Body body) { Use(body); }
        public void Use(Body next)
        {
            if (body == next) return;
            body = next; Pose = new float[body.PoseSize]; a = new float[body.PoseSize]; b = new float[body.PoseSize];
            Array.Clear(plume,0,6); Array.Clear(plumeSpeed,0,6);
            layers.Clear(); body.Sample("idle", 0, Pose);
        }

        public static double Wrap(double v) { return v - 2 * Math.PI * Math.Floor(v / (2 * Math.PI) + .5); }
        /// <summary>A soft spring that settles without swinging past.</summary>
        public static void Spring(ref double x, ref double v, double to, double speed, double dt) { double e = Math.Exp(-speed * dt), d = x - to, k = (v + speed * d) * dt; v = (v - speed * k) * e; x = to + (d + k) * e; }
        static double Ease(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
        static double Limit(double v, double m) { return Math.Max(-m, Math.Min(m, v)); }

        /// <summary>Where a point fixed to a bone is on screen, from the floor point, in art units; false when that bone is not showing.</summary>
        public bool Spot(string bone, float x, float y, float z, out float sx, out float sy)
        {
            sx = sy = 0; int o = Array.IndexOf(body.Bones, bone) * 10; if (o < 0 || Pose[o + 7] < .3f) return false;
            x *= Pose[o + 7]; y *= Pose[o + 8]; z *= Pose[o + 9]; float X = Pose[o + 3], Y = Pose[o + 4], Z = Pose[o + 5], W = Pose[o + 6], tx = 2 * (Y * z - Z * y), ty = 2 * (Z * x - X * z), tz = 2 * (X * y - Y * x);
            float px = Pose[o] + x + W * tx + Y * tz - Z * ty, py = Pose[o + 1] + y + W * ty + Z * tx - X * tz, pz = Pose[o + 2] + z + W * tz + X * ty - Y * tx, c = (float)Math.Cos(Angle), s = (float)Math.Sin(Angle);
            sx = px * c - py * s; sy = -((px * s + py * c) * (float)Body.Tilt + pz * .8910065f); return true;
        }

        /// <summary>u: px per art unit.</summary>
        public void Step(double dt, Brain n, double u)
        {
            if (double.IsNaN(lastX)) { lastX = n.X; lastY = n.Y; } double gx = (n.X - lastX) / dt / u, gy = (n.Y - lastY) / dt / u / Body.Tilt; lastX = n.X; lastY = n.Y;
            double turn = Wrap(n.Aim - n.Angle), gaze = Math.Abs(n.Gaze) < 1.9 ? Limit(n.Gaze, .6) : 0;
            Go(dt, Math.Sqrt(gx * gx + gy * gy), n.Name, n.T, false, n.Angle, n.Spin, Math.Abs(turn) > .15 ? Limit(turn * .55, .7) : gaze);
        }
        /// <summary>For the settings window: one movement at an exact moment, seen from any side.</summary>
        public void Preview(double dt, string clip, double t, double angle, double spin) { Go(dt, 0, clip, t, true, angle, spin, 0); }

        void Go(double dt, double v, string name, double t, bool all, double angle, double spin, double lookTo)
        {
            Angle = angle; Spring(ref look, ref lookV, lookTo, 12, dt); Spring(ref sway, ref swayV, Limit(-spin * .16, 1.3), 11, dt);
            double r0 = Ease((v - .9) / 1.6), m0 = Ease((v - .04) / .4); run += (r0 - run) * (1 - Math.Exp(-dt / .07)); going += (m0 - going) * (1 - Math.Exp(-dt / .06));
            double step = Math.Max(.7 * going, Math.Min(2.6 + 1.5 * run, v / (body.Id=="shin" ? .535 + .39 * run : .284 + .60 * run)));
            if (body.Id == "rera") step += (1.15 - step) * run;         // on the broom: she glides, there are no steps to match
            phase += dt * step; idle += dt / body.Clips["idle"].Seconds;
            body.Sample("idle", idle, Pose); if (going > .001) { body.Sample("walk", phase, a); if (run > .001) { body.Sample("run", phase, b); body.Mix(a, b, 0, (float)run); } body.Mix(Pose, a, 0, (float)going); }

            var top = layers.Count > 0 ? layers[layers.Count - 1] : null;
            if (!all && (name == "idle" || name == "walk" || name == "run")) foreach (var l in layers) l.Leaving = true;
            else
            {
                double hop = top == null || top.C.Name != name ? 99 : t - top.T; if (hop < 99 && top.C.Loop) hop -= top.C.Frames * Math.Round(hop / top.C.Frames);
                if (top == null || top.Leaving || Math.Abs(hop) > 3.5) { if (top != null && layers.Count > 5) layers.RemoveAt(0); layers.Add(top = new Layer { C = body.Clips[name] }); }
                // The tuck endpoint and roll seam share the same pose. Crossfading
                // a spinning layer into a stationary one would shrink the mesh.
                if (body.Id=="shin" && layers.Count>1) {
                    string old=layers[layers.Count-2].C.Name;
                    if ((old=="tuck" && name=="roll") || (old=="roll" && name=="tuck")) top.W=1;
                }
                top.T = t;
            }
            for (int i = 0; i < layers.Count; i++)
            {
                var l = layers[i]; if (l != top || l.Leaving) l.T += dt * l.C.Fps * (l.C.Loop ? 1 : 0);                      // what she is leaving behind keeps breathing
                l.W = Math.Max(0, Math.Min(1, l.W + dt / (l.Leaving ? -.24 : l.C.Loop || layers.Count > 1 || l.C.Name == "startle" ? .32 : .16))); if (l.W <= 0) continue;
                body.Sample(l.C.Name, l.C.Loop ? l.T / l.C.Frames : l.T / (l.C.Frames - 1), a); body.Mix(Pose, a, 0, (float)Ease(l.W));
            }
            layers.RemoveAll(l => l.Leaving && l.W <= 0); int full = layers.FindLastIndex(l => l.W >= 1 && !l.Leaving); if (full > 0) layers.RemoveRange(0, full);

            bool fixedFace = name=="iyada" || (body.Id=="pikachu" && name=="stalk");
            double calm = fixedFace ? 0 : layers.Count == 0 ? 1 : 1 - layers.Max(l => Ease(l.W) * (l.C.Name == "sit_loop" || l.C.Name == "loaf" ? .15 : .85)); body.Turn(Pose, "neck", look * .4 * calm, 0, 0, 1); body.Turn(Pose, "head", look * .6 * calm, 0, 0, 1);
            if (body.Id=="momonga")
            {
                // Turn inertia propagates along the plume. The sampled gait supplies footfall motion.
                double target = Limit(-spin*.032,.21);
                for(int i=0;i<6;i++)
                {
                    Spring(ref plume[i],ref plumeSpeed[i],target,36-2*i,dt);
                    target=plume[i];
                    body.Turn(Pose,"tail"+(i+1),target*calm,0,0,1);
                    body.Turn(Pose,"tail"+(i+1),target*.34*calm,0,1,0);
                }
            }
            else for (int i = 1; i <= 6; i++) body.Turn(Pose, "tail" + i, sway * .19 * calm, 0, 0, 1);
            int h = body.Head * 10; float x = Pose[h + 3], y = Pose[h + 4], z = Pose[h + 5], w = Pose[h + 6], px = Pose[h] + .11f * 2 * (x * y - z * w), py = Pose[h + 1] + .11f * (1 - 2 * (x * x + z * z)), pz = Pose[h + 2] + .11f * 2 * (y * z + x * w), c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            HeadX = px * c - py * s; HeadY = -((px * s + py * c) * (float)Body.Tilt + pz * .8910065f);
        }
    }

    /// <summary>A small invisible place on the graphics card where the cat is drawn; the result is an ordinary see-through bitmap. Belongs to the thread that made it.</summary>
    sealed class Studio : IDisposable
    {
        [ThreadStatic] static Studio current; readonly IntPtr hwnd, dc, rc; readonly Dictionary<Body, LiveCat> cats = new Dictionary<Body, LiveCat>(); readonly int fb; int tex, w, h; IntPtr bits;
        public Bitmap Picture; public int AX, AY;                       // AX, AY: the floor point in the picture
        public Studio(Body body)
        {
#if !MAC
            hwnd = Native.CreateWindowEx(0, "STATIC", "", unchecked((int)0x80000000), 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); dc = Native.GetDC(hwnd);
#endif
            rc = GL.Start(dc); current = this; cats[body] = new LiveCat(body); GL.GenFb(1, out fb);
        }
        /// <summary>fx, fy: fractions of a pixel, so even a slow walk glides.</summary>
        public Bitmap Draw(Motion m, Coat coat, float u, double fx, double fy, bool dittoFace = false, bool shading = true)
        {
            if (current != this) { Use(rc); current = this; }
            LiveCat cat; if (!cats.TryGetValue(m.Body, out cat)) cats[m.Body] = cat = new LiveCat(m.Body);
            int side = (int)Math.Ceiling(LiveCat.Side * u) + 2, up = (int)Math.Ceiling(LiveCat.Up * u) + 2, down = (int)Math.Ceiling(LiveCat.Down * u) + 2;
            if (w != side * 2 || h != up + down)
            {
                Free(); w = side * 2; h = up + down; AX = side; AY = up; bits = Marshal.AllocHGlobal(w * h * 4); Picture = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits); LiveCat.Tex(ref tex, 0x8058, w, h, 0x1401, false, false); GL.BindFb(0x8D40, fb); GL.FbTexture(0x8D40, 0x8CE0, 0xDE1, tex, 0);
            }
            GL.BindFb(0x8D40, fb); GL.glClearColor(0, 0, 0, 0); GL.glClear(0x4000); cat.Draw(m.Pose, m.Angle, coat, u, AX + fx, AY + fy, fb, h, dittoFace, shading); GL.glReadPixels(0, 0, w, h, 0x80E1, 0x1401, bits); return Picture;
        }
        void Free() { if (Picture == null) return; Picture.Dispose(); Picture = null; Marshal.FreeHGlobal(bits); }
#if MAC
        static void Use(IntPtr context) { Glass.Use(context); }
        public void Dispose() { Free(); Use(IntPtr.Zero); current = null; Glass.Close(rc); }
#else
        void Use(IntPtr context) { GL.wglMakeCurrent(context == IntPtr.Zero ? IntPtr.Zero : dc, context); }
        public void Dispose() { Free(); Use(IntPtr.Zero); current = null; GL.wglDeleteContext(rc); Native.ReleaseDC(hwnd, dc); Native.DestroyWindow(hwnd); }
#endif
    }
}
