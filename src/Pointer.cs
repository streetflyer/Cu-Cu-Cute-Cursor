using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;

namespace MeowCursor
{
    /// <summary>Swaps the Windows arrow for a red laser dot or a little pencil. It stays a real hardware pointer, so it never lags and always clicks true.
    /// Text, resize and other helpful pointers are left alone. A second tiny process puts everything back if this one dies.</summary>
    static partial class Pointer
    {
#if !MAC                                     // mac/MacPointer.cs does this part on a Mac
        const uint Arrow = 32512, Wait = 32514, Hand = 32649, AppStarting = 32650, SPI_SETCURSORS = 0x57;
        static PointerStyle style; static Process guard; static readonly object gate = new object();
#endif
        /// <summary>What a pencil comes with: a small hat over links, stars while Windows is busy.</summary>
        public enum Extra { None, Hat, Stars }

#if !MAC
        public static PointerStyle Style
        {
            get { return style; }
            set
            {
                lock (gate)
                {
                    if (value == style) return;
                    if (value == PointerStyle.Normal) { Restore(); return; }
                    if (guard == null || guard.HasExited)
                        guard = Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--guard " + Process.GetCurrentProcess().Id) { UseShellExecute = false });
                    style = value; int size = Math.Max(32, Native.GetSystemMetrics(13));
                    foreach (uint id in new[] { Arrow, Wait, AppStarting, Hand })      // Windows takes ownership
                    {
                        if (value == PointerStyle.Laser) using (var b = Draw(size, id == Hand)) Native.SetSystemCursor(ToCursor(b, size / 2, size / 2), id);
                        else { int big = size * 3 / 2; using (var b = Pencil(big, id == Hand ? Extra.Hat : id == Arrow ? Extra.None : Extra.Stars)) Native.SetSystemCursor(ToCursor(b, big * 3 / 64, big * 3 / 64), id); }
                    }
                }
            }
        }
        public static void Restore() { style = PointerStyle.Normal; Native.SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, 0); }

        /// <summary>Runs in the helper process: wait for the cat to leave, then bring the normal pointer back.</summary>
        public static void Guard(int pid)
        {
            try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(); } catch (ArgumentException) { }
            Restore();
        }
#endif

        public static Bitmap Draw(int size, bool ring)
        {
            var b = new Bitmap(size, size); float c = size / 2f, k = size / 32f;
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (var p = new GraphicsPath())
                {
                    float r = 11 * k; p.AddEllipse(c - r, c - r, 2 * r, 2 * r);
                    using (var glow = new PathGradientBrush(p) { CenterColor = Color.FromArgb(190, 255, 30, 30), SurroundColors = new[] { Color.FromArgb(0, 255, 30, 30) } }) g.FillPath(glow, p);
                }
                Disc(g, c, 4.6f * k, Color.FromArgb(255, 255, 28, 34)); Disc(g, c, 2.1f * k, Color.FromArgb(255, 255, 214, 208));
                if (ring) using (var pen = new Pen(Color.FromArgb(240, 255, 28, 34), 1.8f * k)) g.DrawEllipse(pen, c - 9 * k, c - 9 * k, 18 * k, 18 * k);
            }
            return b;
        }
        static void Disc(Graphics g, float c, float r, Color col) { using (var b = new SolidBrush(col)) g.FillEllipse(b, c - r, c - r, 2 * r, 2 * r); }

        /// <summary>A blue and yellow pencil with a small face; the tip, at (3, 3) of 64, is what points.</summary>
        public static Bitmap Pencil(int size, Extra extra)
        {
            var b = new Bitmap(size, size); Color ink = Color.FromArgb(52, 38, 40), blue = Color.FromArgb(62, 112, 190), deep = Color.FromArgb(40, 78, 148), sun = Color.FromArgb(246, 190, 74);
            using (var g = Graphics.FromImage(b)) using (var outline = new GraphicsPath())
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.ScaleTransform(size / 64f, size / 64f);
                var flat = g.Save(); g.TranslateTransform(3.6f, 3.6f); g.RotateTransform(47);                  // from here on the pencil lies along x, tip first
                const float W = 9.5f; outline.AddPolygon(new[] { new PointF(0, 0), new PointF(19, -W), new PointF(66, -W), new PointF(70, -W + 4), new PointF(70, W - 4), new PointF(66, W), new PointF(19, W) });
                using (var white = new Pen(Color.White, 6.4f) { LineJoin = LineJoin.Round }) g.DrawPath(white, outline); using (var line = new Pen(ink, 3.0f) { LineJoin = LineJoin.Round }) g.DrawPath(line, outline);
                Fill(g, Color.FromArgb(246, 212, 168), 0, 0, 20, -W, 24, -W, 24, W, 20, W); Fill(g, ink, 0, 0, 7.4f, -3.7f, 8.4f, 0, 7.4f, 3.7f);
                Fill(g, deep, 19, -W, 54, -W, 54, W, 19, W, 22.5f, 6.5f, 19.5f, 3.2f); Fill(g, blue, 19, -W, 54, -W, 54, 0, 20, 0, 19.5f, -3.2f, 22.5f, -6.5f); Fill(g, sun, 19.5f, -4.2f, 54, -4.2f, 54, 4.2f, 19.5f, 4.2f, 17.5f, 0);
                Fill(g, Color.FromArgb(222, 170, 78), 53, -W, 61, -W, 61, W, 53, W); using (var rib = new Pen(Color.FromArgb(150, 100, 44), 1.1f)) { g.DrawLine(rib, 55.6f, -W, 55.6f, W); g.DrawLine(rib, 58.4f, -W, 58.4f, W); }
                Fill(g, Color.FromArgb(244, 164, 170), 61, -W, 66, -W, 70, -W + 4, 70, 0, 61, 0); Fill(g, blue, 61, 0, 70, 0, 70, W - 4, 66, W, 61, W);
                foreach (int s in new[] { -1, 1 }) { Spot(g, ink, 33, s * 5.6f, 2.1f); Spot(g, Color.White, 32.2f, s * 5.6f - .5f, .75f); Spot(g, Color.FromArgb(244, 140, 140), 37.4f, s * 7.0f, 1.7f); }
                using (var smile = new Pen(ink, 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(smile, 32.6f, -2.4f, 4.8f, 4.8f, -62, 124);
                g.Restore(flat);
                if (extra == Extra.Hat) Hat(g, blue); else if (extra == Extra.Stars) { Twinkle(g, 32, 9, 8, sun); Twinkle(g, 10, 34, 7, Color.FromArgb(120, 196, 255)); Twinkle(g, 46, 20, 5, Color.FromArgb(120, 196, 255)); Twinkle(g, 20, 48, 5, sun); }
            }
            return b;
        }
        static void Hat(Graphics g, Color band)
        {
            Color felt = Color.FromArgb(58, 60, 74); g.TranslateTransform(29, 15); g.RotateTransform(26);
            using (var p = new GraphicsPath { FillMode = FillMode.Winding })
            {
                p.AddEllipse(-15, -4, 30, 8); p.AddPolygon(new[] { new PointF(-9, 0), new PointF(-3.5f, -13), new PointF(3, -18), new PointF(10, -14), new PointF(4.5f, -12), new PointF(9, 0) });
                using (var white = new Pen(Color.White, 4.6f) { LineJoin = LineJoin.Round }) g.DrawPath(white, p); using (var b = new SolidBrush(felt)) g.FillPath(b, p);
            }
            Fill(g, band, -8.8f, -.8f, -7.4f, -4.6f, 7.4f, -4.6f, 8.8f, -.8f);
        }
        static void Twinkle(Graphics g, float x, float y, float r, Color c)
        {
            var pts = new PointF[8]; for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; float q = i % 2 == 0 ? r : r * .30f; pts[i] = new PointF(x + (float)Math.Cos(a) * q, y + (float)Math.Sin(a) * q); }
            using (var white = new Pen(Color.White, 2.6f) { LineJoin = LineJoin.Round }) g.DrawPolygon(white, pts); using (var b = new SolidBrush(c)) g.FillPolygon(b, pts);
        }
        static void Fill(Graphics g, Color c, params float[] xy) { var pts = new PointF[xy.Length / 2]; for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[2 * i], xy[2 * i + 1]); using (var b = new SolidBrush(c)) g.FillPolygon(b, pts); }
        static void Spot(Graphics g, Color c, float x, float y, float r) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }

#if !MAC
        static IntPtr ToCursor(Bitmap b, int x, int y)
        {
            IntPtr icon = b.GetHicon(); ICONINFO i; Native.GetIconInfo(icon, out i);
            i.fIcon = false; i.xHotspot = x; i.yHotspot = y;
            IntPtr cur = Native.CreateIconIndirect(ref i);
            Native.DeleteObject(i.hbmColor); Native.DeleteObject(i.hbmMask); Native.DestroyIcon(icon);
            return cur;
        }
#endif
    }
}
