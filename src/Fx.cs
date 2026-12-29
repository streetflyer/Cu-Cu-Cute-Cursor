using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MeowCursor
{
    /// <summary>Hearts, Zs, stars and little marks. Everything is worked out from the clock, nothing is remembered.</summary>
    static class Fx
    {
        const double Tau = Math.PI * 2;
        static readonly Color Ink = Color.FromArgb(43, 29, 22);

        public static bool Has(string anim) { return anim == "purr" || anim == "sleep" || anim == "dizzy" || anim == "load" || anim == "both" || anim == "startle" || anim == "sneeze" || anim.StartsWith("tap"); }

        public static void Draw(Graphics g, string anim, double t, int frames, Motion cat, double clock, float x, float y, float u)
        {
            // u: px per art unit (a standing cat is about 1.17 units tall on screen)
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float fx = (float)Math.Sin(cat.Angle), fy = (float)Math.Cos(cat.Angle) * .45f;       // forward, on screen
            float hx = x + cat.HeadX * u, hy = y + Math.Max(-.86f, cat.HeadY - .07f) * u;                             // middle of the head
            float p = (float)(t / frames);
            switch (anim)
            {
                case "tap_l": case "tap_r":
                    if (p > .46f && p < .80f) Ticks(g, x + fx * .36f * u, y + fy * .36f * u + .03f * u, u, (p - .46f) / .34f);
                    break;
                case "both":
                    if (p > .50f && p < .82f) { float q = (p - .50f) / .32f; Ticks(g, x + fx * .34f * u, y + fy * .34f * u + .03f * u, u * 1.35f, q); }
                    break;
                case "purr":
                    for (int i = 0; i < 3; i++)
                    {
                        float q = (float)((clock * .75 + i / 3.0) % 1);
                        Heart(g, hx + (i - 1) * .30f * u + (float)Math.Sin(q * 5 + i) * .04f * u, hy - (.30f + q * .38f) * u, .075f * u * (.7f + .5f * q), Fade(q));
                    }
                    for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 2; i++)
                        using (var pen = Round(Color.FromArgb(120, 90, 84, 80), .018f * u))
                            g.DrawArc(pen, x + s * (.42f + i * .07f + .012f * (float)Math.Sin(clock * 40)) * u - .12f * u, y - .52f * u, .24f * u, .34f * u, s > 0 ? -40 : 140, 80);
                    break;
                case "sleep":
                    for (int i = 0; i < 3; i++)
                    {
                        float q = (float)((clock * .33 + i / 3.0) % 1);
                        Letter(g, "z", hx + (.18f + q * .26f + .03f * (float)Math.Sin(q * 9)) * u, hy + (.02f - q * .52f) * u, (.10f + .10f * q) * u, Fade(q));
                    }
                    break;
                case "startle":
                    if (p > .10f && p < .78f)
                    {
                        float q = Math.Min(1, (p - .10f) / .08f), al = p > .68f ? (.78f - p) / .10f : 1;
                        for (int i = -1; i <= 1; i += 2) using (var path = new GraphicsPath())
                        {
                            float cx = hx + i * .06f * u, top = hy - (.74f + .06f * q) * u, h = .20f * u * q;
                            using (var m = new Matrix()) { path.AddPolygon(new[] { new PointF(cx - .028f * u, top), new PointF(cx + .028f * u, top), new PointF(cx + .012f * u, top + h), new PointF(cx - .012f * u, top + h) }); path.AddEllipse(cx - .022f * u, top + h + .02f * u, .044f * u, .044f * u); m.RotateAt(i * 12, new PointF(cx, top + h)); path.Transform(m); }
                            Outlined(g, path, Color.FromArgb(226, 57, 47), .05f * u, al);
                        }
                    }
                    break;
                case "sneeze":
                    if (p > .54f && p < .86f)
                    {
                        float q = (p - .54f) / .32f;
                        for (int i = 0; i < 5; i++) { float a = (i - 2) * .42f, r = (.16f + q * .34f) * u, z = (.045f - .02f * q) * u, dx = fx * (float)Math.Cos(a) - (float)Math.Sin(a) * .6f, dy = fy + (float)Math.Sin(a) * .35f + .12f; using (var path = new GraphicsPath()) { path.AddEllipse(hx + fx * .18f * u + dx * r - z, hy + .24f * u + dy * r - z, z * 2, z * 2); Outlined(g, path, Color.FromArgb(150, 200, 236), .035f * u, 1 - q); } }
                    }
                    break;
                case "dizzy":
                    if (p > .30f && p < .90f)
                    {
                        float cx = hx, cy = hy - (p < .56f ? .36f : .24f) * u;
                        for (int i = 0; i < 4; i++)
                        {
                            double w = clock * 5 + i * Tau / 4;
                            Star(g, cx + (float)Math.Cos(w) * .27f * u, cy + (float)Math.Sin(w) * .085f * u, .062f * u, (float)w);
                        }
                    }
                    break;
                case "load":
                    for (int i = 0; i < 8; i++)
                    {
                        double w = i * Tau / 8; float q = (float)(((clock * 1.1 - i / 8.0) % 1 + 1) % 1);
                        float cx = hx + (float)Math.Cos(w) * .11f * u, cy = hy - .52f * u + (float)Math.Sin(w) * .11f * u, r = .028f * u;
                        using (var b = new SolidBrush(Color.FromArgb(235, 255, 255, 255))) g.FillEllipse(b, cx - r * 1.5f, cy - r * 1.5f, r * 3, r * 3);
                        using (var b = new SolidBrush(Color.FromArgb((int)(70 + 185 * (1 - q)), 226, 57, 47))) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
                    }
                    break;
            }
        }

        /// <summary>The light of Rera's magic, painted behind her: around the sparks, behind the broom, and all about her while she turns into the raven and back.</summary>
        public static void Magic(Graphics g, Motion m, double clock, float x, float y, float u)
        {
            if (m.Body.Id != "rera") return; float sx, sy, beat = 1 + .08f * (float)Math.Sin(clock * 9); g.SmoothingMode = SmoothingMode.AntiAlias; Color gold = Color.FromArgb(255, 214, 110), ice = Color.FromArgb(120, 196, 255);
            if (m.Spot("feathers", 0, 0, .42f, out sx, out sy)) Glow(g, x + sx * u, y + sy * u, .98f * beat * u, ice, 190);
            if (m.Spot("broom", 0, .62f, 0, out sx, out sy)) { Glow(g, x + sx * u, y + sy * u, .40f * beat * u, gold, 165); if (m.Spot("broom", 0, .88f, 0, out sx, out sy)) Glow(g, x + sx * u, y + sy * u, .26f * beat * u, gold, 110); }
            for (int i = 1; i <= 4; i++) if (m.Spot("spark" + i, 0, 0, 0, out sx, out sy)) Glow(g, x + sx * u, y + sy * u, .23f * beat * u, i % 2 == 1 ? gold : ice, 150);
        }
        /// <summary>A soft round light; two layers make it brighter in the middle.</summary>
        static void Glow(Graphics g, float x, float y, float r, Color c, int al)
        {
            for (int i = 0; i < 2; i++, r *= .6f, al = al * 2 / 3) using (var p = new GraphicsPath())
            {
                p.AddEllipse(x - r, y - r, 2 * r, 2 * r);
                using (var b = new PathGradientBrush(p) { CenterPoint = new PointF(x, y), CenterColor = Color.FromArgb(al, c), SurroundColors = new[] { Color.FromArgb(0, c) } }) g.FillPath(b, p);
            }
        }

        static float Fade(float q) { return Math.Min(1, Math.Min(q / .18f, (1 - q) / .3f)); }
        static Pen Round(Color c, float w) { return new Pen(c, Math.Max(1, w)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }; }

        /// <summary>Little dashes jumping out from under a paw.</summary>
        static void Ticks(Graphics g, float x, float y, float u, float q)
        {
            int al = (int)(255 * (1 - q * q));
            for (int pass = 0; pass < 2; pass++)
                using (var pen = Round(pass == 0 ? Color.FromArgb(al, 255, 255, 255) : Color.FromArgb(al, Ink), (pass == 0 ? .055f : .024f) * u))
                    for (int i = 0; i < 7; i++)
                    {
                        double a = Math.PI * (i / 6.0) ; float c = (float)Math.Cos(a), s = (float)Math.Sin(a) * .5f, r0 = (.13f + .10f * q) * u, r1 = r0 + .065f * u * (1 - q * .5f);
                        g.DrawLine(pen, x + c * r0, y + s * r0, x + c * r1, y + s * r1);
                    }
        }
        static void Outlined(Graphics g, GraphicsPath path, Color fill, float u, float al)
        {
            using (var pen = Round(Color.FromArgb((int)(255 * al), 255, 255, 255), u)) g.DrawPath(pen, path);
            using (var b = new SolidBrush(Color.FromArgb((int)(255 * al), fill))) g.FillPath(b, path);
        }
        static void Heart(Graphics g, float x, float y, float r, float al)
        {
            using (var p = new GraphicsPath())
            {
                p.AddBezier(x, y + r, x - r * 1.7f, y - r * .1f, x - r * .75f, y - r * 1.25f, x, y - r * .4f);
                p.AddBezier(x, y - r * .4f, x + r * .75f, y - r * 1.25f, x + r * 1.7f, y - r * .1f, x, y + r);
                p.CloseFigure(); Outlined(g, p, Color.FromArgb(236, 84, 96), r * .55f, al);
            }
        }
        static void Star(Graphics g, float x, float y, float r, float spin)
        {
            var pts = new PointF[10];
            for (int i = 0; i < 10; i++) { double a = spin + i * Math.PI / 5; float k = i % 2 == 0 ? r : r * .48f; pts[i] = new PointF(x + (float)Math.Cos(a) * k, y + (float)Math.Sin(a) * k); }
            using (var p = new GraphicsPath()) { p.AddPolygon(pts); Outlined(g, p, Color.FromArgb(250, 190, 50), r * .5f, 1); }
        }
        static void Letter(Graphics g, string s, float x, float y, float size, float al)
        {
            using (var f = new FontFamily("Segoe UI")) using (var p = new GraphicsPath())
            { p.AddString(s, f, (int)FontStyle.Bold, size * 1.6f, new PointF(x, y - size), StringFormat.GenericTypographic); Outlined(g, p, Color.FromArgb(92, 104, 140), size * .30f, al); }
        }

        /// <summary>Organic asymmetric lavender sparkle poof when Ditto transforms! Staggered timings, ease-out, warm plum/lavender palette.</summary>
        public static void DrawPoof(Graphics g, float p, float x, float y, float u)
        {
            if (p <= 0f || p >= 1f) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = x, cy = y - .46f * u;
            // Staggered organic teardrop/wisp petals radiating asymmetrically (never rigid circles exploding together!)
            float[] angs = { -.35f, .52f, 1.38f, 2.28f, 3.10f, 4.15f, 5.20f };
            float[] lags = { .00f, .06f, .02f, .09f, .04f, .08f, .01f };
            float[] dists = { .56f, .44f, .62f, .48f, .58f, .46f, .52f };
            for (int i = 0; i < angs.Length; i++)
            {
                float q = Math.Max(0f, Math.Min(1f, (p - lags[i]) / (1f - lags[i])));
                if (q <= 0f || q >= 1f) continue;
                float easeOut = 1f - (1f - q) * (1f - q) * (1f - q);
                float al = q < .2f ? q / .2f : (1f - q) / .8f;
                float r = (.10f + dists[i] * easeOut) * u;
                float px = cx + (float)Math.Cos(angs[i]) * r, py = cy + (float)Math.Sin(angs[i]) * r * .72f;
                float sz = (.09f * (1f - .55f * easeOut) + .03f * (float)Math.Sin(q * Math.PI)) * u;
                using (var path = new GraphicsPath())
                {
                    if (i % 2 == 0)
                    {
                        // 4-point organic twinkle sparkle
                        var pts = new PointF[8];
                        for (int k = 0; k < 8; k++) { double a = angs[i] + q * 1.4 + k * Math.PI / 4; float rad = (k % 2 == 0 ? 1.35f : .34f) * sz; pts[k] = new PointF(px + (float)Math.Cos(a) * rad, py + (float)Math.Sin(a) * rad); }
                        path.AddPolygon(pts);
                        Outlined(g, path, Color.FromArgb(228, 178, 250), .028f * u, al);
                    }
                    else
                    {
                        // Curved lavender transform wisp
                        float dx = (float)Math.Cos(angs[i]) * sz, dy = (float)Math.Sin(angs[i]) * sz;
                        path.AddBezier(px - dx, py - dy, px - dy * .7f, py + dx * .7f, px + dy * .7f, py - dx * .7f, px + dx * 1.2f, py + dy * 1.2f);
                        path.AddBezier(px + dx * 1.2f, py + dy * 1.2f, px + dy * .3f, py - dx * .3f, px - dy * .3f, py + dx * .3f, px - dx, py - dy);
                        path.CloseFigure();
                        Outlined(g, path, Color.FromArgb(182, 134, 232), .030f * u, al * .9f);
                    }
                }
            }
        }
    }
}
