using System;
using System.Collections.Generic;
using System.IO;
using SkiaSharp;

// The characters' stars, hearts, toys and pointers (src/Fx.cs, src/Toys.cs, src/Pointer.cs) are painted with System.Drawing, which only exists on Windows.
// These are the parts of it that they use, painted by Skia, so that both versions share one set of drawings.
namespace System.Drawing
{
    enum FontStyle { Regular = 0, Bold = 1 }
    sealed class FontFamily : IDisposable { public FontFamily(string name) { } public void Dispose() { } }
    sealed partial class StringFormat { public static readonly StringFormat GenericTypographic = new StringFormat(); }

    static class Paints
    {
        public static SKColor Sk(this Color c) { return new SKColor(c.R, c.G, c.B, c.A); }
        public static SKPoint Sk(this PointF p) { return new SKPoint(p.X, p.Y); }
        public static SKRect Sk(this RectangleF r) { return new SKRect(r.Left, r.Top, r.Right, r.Bottom); }
    }

    abstract class Brush : IDisposable { internal readonly SKPaint Paint = new SKPaint { IsAntialias = true }; internal virtual void Ready() { } public virtual void Dispose() { Paint.Dispose(); } }
    sealed class SolidBrush : Brush { public SolidBrush(Color c) { Paint.Color = c.Sk(); } }
    sealed class Pen : IDisposable
    {
        internal readonly SKPaint Paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeJoin = SKStrokeJoin.Miter, StrokeMiter = 10 };
        public Pen(Color c, float w = 1) { Paint.Color = c.Sk(); Paint.StrokeWidth = w; }
        // Skia has one kind of end for both ends of a line; nothing here uses two
        public Drawing2D.LineCap StartCap { set { Paint.StrokeCap = value == Drawing2D.LineCap.Round ? SKStrokeCap.Round : SKStrokeCap.Butt; } }
        public Drawing2D.LineCap EndCap { set { StartCap = value; } }
        public Drawing2D.LineJoin LineJoin { set { Paint.StrokeJoin = value == Drawing2D.LineJoin.Round ? SKStrokeJoin.Round : SKStrokeJoin.Miter; } }
        public void Dispose() { Paint.Dispose(); }
    }

    sealed partial class Bitmap : IDisposable
    {
        internal readonly SKBitmap Sk;
        public int Width { get { return Sk.Width; } }
        public int Height { get { return Sk.Height; } }
        public IntPtr Bits { get { return Sk.GetPixels(); } }
        static SKImageInfo Info(int w, int h) { return new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul); }
        public Bitmap(int w, int h) { Sk = new SKBitmap(Info(w, h)); Sk.Erase(SKColors.Transparent); }
        public Bitmap(int w, int h, Imaging.PixelFormat f) : this(w, h) { }
        /// <summary>Paints into memory that belongs to somebody else.</summary>
        public Bitmap(int w, int h, int stride, Imaging.PixelFormat f, IntPtr bits) { Sk = new SKBitmap(); Sk.InstallPixels(Info(w, h), bits, stride); }
        public Color GetPixel(int x, int y) { var c = Sk.GetPixel(x, y); return Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue); }
        public void Save(Stream to) { using (var image = SKImage.FromBitmap(Sk)) using (var d = image.Encode(SKEncodedImageFormat.Png, 100)) d.SaveTo(to); }
        public void Save(string path) { using (var f = File.Create(path)) Save(f); }
        public void Dispose() { Sk.Dispose(); }
    }

    sealed partial class Graphics : IDisposable
    {
        readonly Bitmap onto; readonly SKCanvas c; int clipped = -1;
        static readonly SKPaint Plain = new SKPaint();
        Graphics(Bitmap b) { onto = b; c = new SKCanvas(b.Sk); }
        public static Graphics FromImage(Bitmap b) { return new Graphics(b); }
        public Drawing2D.SmoothingMode SmoothingMode { set { } }          // always smooth
        public Drawing2D.PixelOffsetMode PixelOffsetMode { set { } }
        public void Clear(Color to) { c.Clear(to.Sk()); }
        public void Flush() { c.Flush(); }
        public void Dispose() { c.Dispose(); }

        public int Save() { return c.Save(); }
        public void Restore(int state) { c.RestoreToCount(state); }
        public void TranslateTransform(float x, float y) { c.Translate(x, y); }
        public void RotateTransform(float degrees) { c.RotateDegrees(degrees); }
        public void ScaleTransform(float x, float y) { c.Scale(x, y); }
        /// <summary>Until ResetClip. Not to be mixed with Save and Restore.</summary>
        public void SetClip(RectangleF r) { ResetClip(); clipped = c.Save(); c.ClipRect(r.Sk(), SKClipOperation.Intersect, true); }
        public void ResetClip() { if (clipped >= 0) c.RestoreToCount(clipped); clipped = -1; }
        /// <summary>Until the next Restore.</summary>
        public void SetClip(RectangleF r, Drawing2D.CombineMode m) { c.ClipRect(r.Sk(), m == Drawing2D.CombineMode.Exclude ? SKClipOperation.Difference : SKClipOperation.Intersect, true); }
        public void SetClip(Drawing2D.GraphicsPath p, Drawing2D.CombineMode m) { c.ClipPath(p.Sk, m == Drawing2D.CombineMode.Exclude ? SKClipOperation.Difference : SKClipOperation.Intersect, true); }

        public void DrawImageUnscaled(Bitmap b, int x, int y) { b.Sk.NotifyPixelsChanged(); c.DrawBitmap(b.Sk, x, y, Plain); }
        public void DrawLine(Pen p, float x0, float y0, float x1, float y1) { c.DrawLine(x0, y0, x1, y1, p.Paint); }
        public void DrawArc(Pen p, float x, float y, float w, float h, float from, float sweep) { using (var a = new SKPath()) { a.AddArc(new SKRect(x, y, x + w, y + h), from, sweep); c.DrawPath(a, p.Paint); } }
        public void DrawEllipse(Pen p, float x, float y, float w, float h) { c.DrawOval(new SKRect(x, y, x + w, y + h), p.Paint); }
        public void DrawPath(Pen p, Drawing2D.GraphicsPath path) { c.DrawPath(path.Sk, p.Paint); }
        public void DrawPolygon(Pen p, PointF[] pts) { using (var g = new Drawing2D.GraphicsPath()) { g.AddPolygon(pts); DrawPath(p, g); } }
        public void FillEllipse(Brush b, float x, float y, float w, float h) { b.Ready(); c.DrawOval(new SKRect(x, y, x + w, y + h), b.Paint); }
        public void FillPath(Brush b, Drawing2D.GraphicsPath path) { b.Ready(); c.DrawPath(path.Sk, b.Paint); }
        public void FillPolygon(Brush b, PointF[] pts) { using (var g = new Drawing2D.GraphicsPath()) { g.AddPolygon(pts); FillPath(b, g); } }
        public void FillRectangle(Brush b, float x, float y, float w, float h) { b.Ready(); c.DrawRect(x, y, w, h, b.Paint); }
    }
}

namespace System.Drawing.Imaging { enum PixelFormat { Format32bppPArgb } }

namespace System.Drawing.Drawing2D
{
    enum LineCap { Flat, Round }
    enum LineJoin { Miter, Round }
    enum SmoothingMode { None, AntiAlias }
    enum PixelOffsetMode { None, HighQuality }
    enum CombineMode { Intersect, Exclude }
    enum FillMode { Alternate, Winding }

    sealed class Matrix : IDisposable
    {
        internal SKMatrix Sk = SKMatrix.Identity;
        public void RotateAt(float degrees, PointF at) { Sk = Sk.PreConcat(SKMatrix.CreateRotationDegrees(degrees, at.X, at.Y)); }
        public void Dispose() { }
    }

    sealed class GraphicsPath : IDisposable
    {
        internal readonly SKPath Sk = new SKPath { FillType = SKPathFillType.EvenOdd }; bool open;
        public FillMode FillMode { set { Sk.FillType = value == FillMode.Winding ? SKPathFillType.Winding : SKPathFillType.EvenOdd; } }
        public void AddEllipse(float x, float y, float w, float h) { Sk.AddOval(new SKRect(x, y, x + w, y + h)); open = false; }
        public void AddPolygon(PointF[] pts) { Sk.AddPoly(Array.ConvertAll(pts, p => p.Sk()), true); open = false; }
        public void AddBezier(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3)
        { if (open) Sk.LineTo(x0, y0); else Sk.MoveTo(x0, y0); Sk.CubicTo(x1, y1, x2, y2, x3, y3); open = true; }
        public void CloseFigure() { Sk.Close(); open = false; }
        public void Transform(Matrix m) { Sk.Transform(m.Sk); }
        static SKTypeface bold;
        public void AddString(string s, FontFamily f, int style, float size, PointF at, StringFormat how)
        {
            if (bold == null) bold = SKTypeface.FromFamilyName(null, SKFontStyle.Bold);
            using (var font = new SKFont(bold, size)) using (var p = font.GetTextPath(s, new SKPoint(at.X, at.Y - font.Metrics.Ascent))) Sk.AddPath(p); open = false;
        }
        public void Dispose() { Sk.Dispose(); }
    }

    /// <summary>A round light: one colour in the middle that turns into another at the edge of the path.</summary>
    sealed class PathGradientBrush : Brush
    {
        readonly SKRect box; SKShader shader;
        public PathGradientBrush(GraphicsPath p) { box = p.Sk.TightBounds; CenterPoint = new PointF(box.MidX, box.MidY); }
        public PointF CenterPoint; public Color CenterColor; public Color[] SurroundColors;
        internal override void Ready() { if (shader == null) Paint.Shader = shader = SKShader.CreateRadialGradient(CenterPoint.Sk(), box.Width / 2, new[] { CenterColor.Sk(), SurroundColors[0].Sk() }, SKShaderTileMode.Clamp); }
        public override void Dispose() { base.Dispose(); if (shader != null) shader.Dispose(); }
    }
}
