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
            Func<string> all = delegate { var t = ""; foreach (var name in new[] { "Arrow", "ArrowS", "ArrowCtx", "Wait", "IBeam" }) t += State("com.apple.coregraphics." + name); foreach (var name in core) t += State(name); return t; };
            Console.WriteLine("  possible " + Possible + " " + Trouble); string before = all(), now; int failed = 0; Action<bool, string> check = delegate(bool ok, string what) { Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what); if (!ok) failed++; };
            Console.WriteLine(before); shot("before");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "explore") > 0)
            {
                var get = (delegate* unmanaged<int, float*, int>)Symbol("CGSGetCursorScale", "SLSGetCursorScale"); var set = (delegate* unmanaged<int, float, int>)Symbol("CGSSetCursorScale", "SLSSetCursorScale"); int c = connection(); float size = 0; Console.WriteLine("  scale " + (get == null ? -1 : get(c, &size)) + " " + size + " " + (set != null));
                Action nudge = delegate { float was = 0; if (get == null || set == null || get(c, &was) != 0) return; Console.WriteLine("  nudge " + set(c, was + .3f) + " " + set(c, was)); };
                Action click = delegate { foreach (uint t in new uint[] { 1, 2 }) { var e = CGEventCreateMouseEvent(IntPtr.Zero, t, new CGPoint(600, 400), 0); CGEventPost(0, e); Mac.CFRelease(e); Thread.Sleep(100); } };
                Action open = delegate { using (var p = Process.Start("/usr/bin/open", "/Applications")) p.WaitForExit(); Thread.Sleep(4000); };
                Style = PointerStyle.Pencil; shot("a-pencil"); Go(600, 400); click(); shot("b-clicked"); nudge(); shot("c-nudged"); open(); shot("d-finder-window");
                Put("com.apple.cursor.0", PointerStyle.Pencil, Extra.None); shot("e-core-zero"); nudge(); shot("f-core-zero-nudged"); Style = PointerStyle.Normal; shot("g-normal"); nudge(); shot("h-normal-nudged");
                Style = PointerStyle.Laser; nudge(); Process.Start("/usr/bin/open", "-a TextEdit").WaitForExit(); Thread.Sleep(3000); shot("i-laser-other-app"); Style = PointerStyle.Normal; nudge(); shot("j-normal-again"); check(all() == before, "the normal pointer is back"); return failed;
            } Style = PointerStyle.Pencil; shot("pencil"); check(all() != before && Trouble == null, "the pencil is there " + Trouble); Style = PointerStyle.Laser; shot("laser"); Style = PointerStyle.Normal; shot("normal"); now = all(); check(now == before, "the normal pointer is back"); if (now != before) Console.WriteLine(now);
            Style = PointerStyle.Pencil; Style = PointerStyle.Normal; now = all(); check(now == before, "and back a second time"); foreach (var n in named) check(!Exists(Kept + n), "nothing is left behind of " + n);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "die") > 0) { Style = PointerStyle.Laser; Process.GetCurrentProcess().Kill(); } return failed;
        }
        static string State(string name)
        {
            var n = Marshal.StringToCoTaskMemUTF8(name); var s = default(Size2); var h = default(CGPoint); nuint f = 0; double d = 0; var a = IntPtr.Zero; int e = look(connection(), n, &s, &h, &f, &d, &a);
            string t = "  " + name + ": " + (e != 0 ? "error " + e : s.W + "x" + s.H + " at " + h.X + "," + h.Y + ", " + f + " frames of " + d.ToString("0.000") + " s, " + (int)Mac.Send(a, "count") + " images") + "\n"; if (a != IntPtr.Zero) Mac.CFRelease(a); return t;
        }
    }
}
