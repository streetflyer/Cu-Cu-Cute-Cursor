using System;
using SkiaSharp;

// What only tests/Tests.cs draws with.
namespace System.Drawing.Text { enum TextRenderingHint { AntiAlias } }
namespace System.Drawing
{
    enum GraphicsUnit { Pixel }
    enum StringFormatFlags { NoWrap }
    sealed partial class StringFormat { public StringFormat() { } public StringFormat(StringFormatFlags f) { } }
    sealed class Font : IDisposable { internal readonly SKFont Sk; public Font(string family, float size, GraphicsUnit unit) { Sk = new SKFont(SKTypeface.FromFamilyName(family), size) { Edging = SKFontEdging.Antialias }; } public void Dispose() { Sk.Dispose(); } }
    sealed partial class Bitmap { public void SetPixel(int x, int y, Color c) { Sk.SetPixel(x, y, c.Sk()); } }
    sealed partial class Graphics
    {
        public Text.TextRenderingHint TextRenderingHint { set { } }
        public void DrawString(string s, Font f, Brush b, RectangleF at, StringFormat how) { c.DrawText(s, at.X, at.Y - f.Sk.Metrics.Ascent, SKTextAlign.Left, f.Sk, b.Paint); }
        public void FillRectangle(Brush b, Rectangle r) { FillRectangle(b, r.X, r.Y, r.Width, r.Height); }
    }
}
namespace System.Drawing.Drawing2D
{
    sealed class LinearGradientBrush : Brush
    {
        public LinearGradientBrush(Rectangle r, Color from, Color to, float angle) { Paint.Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top), new SKPoint(r.Right, r.Bottom), new[] { from.Sk(), to.Sk() }, SKShaderTileMode.Clamp); }
    }
}
