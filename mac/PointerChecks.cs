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
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr WithPoint(IntPtr o, IntPtr s, IntPtr a, CGPoint p);
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr Next(IntPtr o, IntPtr s, IntPtr mask, IntPtr until, IntPtr mode, IntPtr take);
        static void Go(double x, double y) { for (int i = 10; i >= 0; i--) { var e = CGEventCreateMouseEvent(IntPtr.Zero, 5, new CGPoint(x + i * 6, y + i * 3), 0); CGEventPost(0, e); Mac.CFRelease(e); Thread.Sleep(15); } Thread.Sleep(500); }
        /// <summary>Tries the pointer alone, with pictures of the whole screen after each step.</summary>
        public static int Try(string dir)
        {
            Directory.CreateDirectory(dir); int step = 0; Mac.Send(Mac.Class("NSApplication"), "sharedApplication");
            Action<string> shot = delegate(string n) { foreach (var at in new[] { new[] { 600.0, 400.0 }, new[] { 300.0, 12.0 } }) { Go(at[0], at[1]); using (var p = Process.Start("/usr/sbin/screencapture", "-x -C " + Path.Combine(dir, (++step).ToString("00") + "-" + n + ".png"))) p.WaitForExit(); } };
            Func<string> all = delegate { var t = ""; foreach (var name in new[] { "Arrow", "ArrowS", "ArrowCtx", "Wait", "IBeam" }) t += State("com.apple.coregraphics." + name); foreach (var name in core) t += State(name); return t; };
            Console.WriteLine("  possible " + Possible + " " + Trouble); string before = all(), now; int failed = 0; Action<bool, string> check = delegate(bool ok, string what) { Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what); if (!ok) failed++; };
            Console.WriteLine(before); if (Array.IndexOf(Environment.GetCommandLineArgs(), "state") > 0) return 0; if (Array.IndexOf(Environment.GetCommandLineArgs(), "die") > 0) { Style = PointerStyle.Laser; shot("before-kill"); Process.GetCurrentProcess().Kill(); } shot("before");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "colours") > 0)
            {
                // an ordinary cursor of an ordinary window: if this one looks blue too, it is the machine and not the pointer code
                var app = Mac.Send(Mac.Class("NSApplication"), "sharedApplication"); Mac.Send(app, "setActivationPolicy:", IntPtr.Zero); Mac.Send(app, "finishLaunching"); using (var b = Draw(32, true))
                {
                    var picture = WithPoint(Mac.Send(Mac.Class("NSImage"), "alloc"), Mac.Sel("initWithCGImage:size:"), Mac.Image(b), new CGPoint(32, 32)); var cursor = WithPoint(Mac.Send(Mac.Class("NSCursor"), "alloc"), Mac.Sel("initWithImage:hotSpot:"), picture, new CGPoint(16, 16));
                    var w = Mac.NewPanel(new CGRect(400, 400, 500, 400)); Mac.Send(w, "orderFrontRegardless"); Mac.Send(app, "activateIgnoringOtherApps:", (IntPtr)1); Go(600, 400);
                    for (int i = 0; i < 60; i++) { var e = Next(app, Mac.Sel("nextEventMatchingMask:untilDate:inMode:dequeue:"), (IntPtr)(-1), IntPtr.Zero, Mac.Text("kCFRunLoopDefaultMode"), (IntPtr)1); if (e != IntPtr.Zero) Mac.Send(app, "sendEvent:", e); Mac.Send(cursor, "set"); Thread.Sleep(20); }
                    Console.WriteLine("  in front: " + ((long)Mac.Send(app, "isActive") & 255)); shot("own-cursor");
                }
                Style = PointerStyle.Laser; var n = Marshal.StringToCoTaskMemUTF8("com.apple.cursor.4"); var s = default(Size2); var h = default(CGPoint); nuint f = 0; double d = 0; var a = IntPtr.Zero; look(connection(), n, &s, &h, &f, &d, &a);
                var rep = Mac.Send(Mac.Send(Mac.Class("NSBitmapImageRep"), "alloc"), "initWithCGImage:", Mac.Send(a, "objectAtIndex:", IntPtr.Zero)); var data = Mac.Send(rep, "TIFFRepresentation"); Mac.Send(data, "writeToFile:atomically:", Mac.Text(Path.Combine(dir, "stored.tiff")), (IntPtr)1); Style = PointerStyle.Normal; return 0;
            }Style = PointerStyle.Pencil; shot("pencil"); check(all() != before && Trouble == null, "the pencil is there " + Trouble); Style = PointerStyle.Laser; shot("laser"); Style = PointerStyle.Normal; shot("normal"); now = all(); check(now == before, "the normal pointer is back"); if (now != before) Console.WriteLine(now);
            Style = PointerStyle.Pencil; Style = PointerStyle.Normal; now = all(); check(now == before, "and back a second time"); foreach (var n in named) check(!Exists(Kept + n), "nothing is left behind of " + n);
            return failed;
        }
        static string State(string name)
        {
            var n = Marshal.StringToCoTaskMemUTF8(name); var s = default(Size2); var h = default(CGPoint); nuint f = 0; double d = 0; var a = IntPtr.Zero; int e = look(connection(), n, &s, &h, &f, &d, &a);
            string t = "  " + name + ": " + (e != 0 ? "error " + e : s.W + "x" + s.H + " at " + h.X + "," + h.Y + ", " + f + " frames of " + d.ToString("0.000") + " s, " + (int)Mac.Send(a, "count") + " images") + "\n"; if (a != IntPtr.Zero) Mac.CFRelease(a); return t;
        }
    }
}
