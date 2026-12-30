using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace MeowCursor
{
    static unsafe partial class Pointer
    {
        [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")] static extern IntPtr CGEventCreateMouseEvent(IntPtr s, uint type, CGPoint at, uint button);
        [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")] static extern void CGEventPost(uint tap, IntPtr e);
        static void Go(double x, double y) { for (int i = 10; i >= 0; i--) { var e = CGEventCreateMouseEvent(IntPtr.Zero, 5, new CGPoint(x + i * 6, y + i * 3), 0); CGEventPost(0, e); Mac.CFRelease(e); Thread.Sleep(15); } Thread.Sleep(500); }
        /// <summary>Tries the pointer alone, with pictures of the whole screen after each step.</summary>
        public static int Try(string dir)
        {
            Directory.CreateDirectory(dir); int step = 0; Mac.Send(Mac.Class("NSApplication"), "sharedApplication");
            Action<string> shot = delegate(string n) { foreach (var at in new[] { new[] { 600.0, 400.0 }, new[] { 300.0, 12.0 } }) { Go(at[0], at[1]); using (var p = Process.Start("/usr/sbin/screencapture", "-x -C " + Path.Combine(dir, (++step).ToString("00") + "-" + n + ".png"))) p.WaitForExit(); } };
            Console.WriteLine("  possible " + Possible + " " + Trouble); int c = connection(); var copy = (delegate* unmanaged<int, IntPtr, Size2*, CGPoint*, nuint*, double*, IntPtr*, int>)Symbol("CGSCopyRegisteredCursorImages", "SLSCopyRegisteredCursorImages"); var drop = (delegate* unmanaged<int, IntPtr, byte, int>)Symbol("CGSRemoveRegisteredCursor", "SLSRemoveRegisteredCursor");
            Console.WriteLine("  copy " + (copy != null) + ", drop " + (drop != null) + ", core copy " + (Symbol("CoreCursorCopyImages") != IntPtr.Zero));
            var names = new[] { "com.apple.coregraphics.Arrow", "com.apple.coregraphics.ArrowS", "com.apple.coregraphics.ArrowCtx", "com.apple.coregraphics.Wait", "com.apple.coregraphics.IBeam", "com.apple.cursor.4", "com.apple.cursor.13" };
            Action<string> list = delegate(string when) { foreach (var name in names) { var n = Marshal.StringToCoTaskMemUTF8(name); Size2 s = default(Size2); CGPoint h = default(CGPoint); nuint f = 0; double d = 0; IntPtr a = IntPtr.Zero; int e = copy == null ? -1 : copy(c, n, &s, &h, &f, &d, &a); Console.WriteLine("  " + when + " " + name + ": error " + e + (e == 0 ? ", " + s.W + "x" + s.H + " at " + h.X + "," + h.Y + ", frames " + f + " each " + d + " s, images " + (a == IntPtr.Zero ? 0 : (int)Mac.Send(a, "count")) : "")); } };
            list("before"); shot("before"); Style = PointerStyle.Pencil; Console.WriteLine("  trouble " + Trouble); list("pencil"); shot("pencil"); Console.WriteLine("  forget: " + forget(c)); list("forgotten"); shot("forgotten");
            if (drop != null) foreach (var name in names) Console.WriteLine("  drop " + name + ": " + drop(c, Marshal.StringToCoTaskMemUTF8(name), 0)); list("dropped"); shot("dropped");
            style = PointerStyle.Normal; Style = PointerStyle.Laser; shot("laser"); if (drop != null) foreach (var name in names) drop(c, Marshal.StringToCoTaskMemUTF8(name), 1); forget(c); list("dropped hard"); shot("dropped-hard"); return 0;
        }
    }
}
