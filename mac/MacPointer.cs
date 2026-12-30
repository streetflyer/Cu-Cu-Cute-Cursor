using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

namespace MeowCursor
{
    /// <summary>macOS has no public way to change the pointer of every program. This uses the same private one as Mousecape; should Apple take it away, the normal pointer simply stays.
    /// It remains the real pointer, so it never lags and always clicks true, and text and resize pointers are left alone. A second tiny process puts everything back if this one dies.</summary>
    static unsafe partial class Pointer
    {
        [StructLayout(LayoutKind.Sequential)] struct Size2 { public double W, H; }
        static PointerStyle style; static Process guard; static bool looked;
        static delegate* unmanaged<int> connection;
        static delegate* unmanaged<int, IntPtr, byte, byte, Size2, CGPoint, nuint, double, IntPtr, int*, int> register;
        static delegate* unmanaged<int, int> forget;
        public static string Trouble;                    // why the pointer could not be changed, or null

        static IntPtr Symbol(params string[] names)
        {
            foreach (var lib in new[] { "/System/Library/PrivateFrameworks/SkyLight.framework/SkyLight", "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics", "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices" })
            { IntPtr h, p; if (NativeLibrary.TryLoad(lib, out h)) foreach (var n in names) if (NativeLibrary.TryGetExport(h, n, out p)) return p; }
            return IntPtr.Zero;
        }
        /// <summary>True when this version of macOS lets the pointer be changed.</summary>
        public static bool Possible
        {
            get
            {
                if (!OperatingSystem.IsMacOS()) return false;
                if (!looked)
                {
                    looked = true; connection = (delegate* unmanaged<int>)Symbol("CGSMainConnectionID", "SLSMainConnectionID"); forget = (delegate* unmanaged<int, int>)Symbol("CoreCursorUnregisterAll");
                    register = (delegate* unmanaged<int, IntPtr, byte, byte, Size2, CGPoint, nuint, double, IntPtr, int*, int>)Symbol("CGSRegisterCursorWithImages", "SLSRegisterCursorWithImages");
                    if (connection == null || register == null || forget == null) Trouble = "missing: " + (connection == null ? "connection " : "") + (register == null ? "register " : "") + (forget == null ? "forget" : "");
                }
                return connection != null && register != null && forget != null;
            }
        }

        public static PointerStyle Style
        {
            get { return style; }
            set
            {
                if (value == style) return; if (value == PointerStyle.Normal) { Restore(); return; }
                if (!Possible) { style = value; return; }
                if (guard == null || guard.HasExited) guard = Process.Start(new ProcessStartInfo(Environment.ProcessPath, "--guard " + Environment.ProcessId) { UseShellExecute = false });
                if (style != PointerStyle.Normal) forget(connection()); style = value; var pool = Mac.objc_autoreleasePoolPush();
                try
                {
                    // the arrow and its newer twin; the hand over links; the two that mean "wait"
                    foreach (var n in new[] { "com.apple.coregraphics.Arrow", "com.apple.coregraphics.ArrowS" }) Put(n, value, Extra.None);
                    Put("com.apple.cursor.13", value, Extra.Hat);
                    foreach (var n in new[] { "com.apple.coregraphics.Wait", "com.apple.cursor.4" }) Put(n, value, Extra.Stars);
                }
                finally { Mac.objc_autoreleasePoolPop(pool); }
            }
        }
        static void Put(string name, PointerStyle style, Extra extra)
        {
            int size = style == PointerStyle.Laser ? 32 : 48; double hot = style == PointerStyle.Laser ? 16 : 48 * 3 / 64.0; var images = Mac.Send(Mac.Class("NSMutableArray"), "array");
            foreach (int k in new[] { 1, 2 }) using (var b = style == PointerStyle.Laser ? Draw(size * k, extra == Extra.Hat) : Pencil(size * k, extra)) { var i = Mac.RedFirst(b); Mac.Send(images, "addObject:", i); Mac.CGImageRelease(i); }
            var n = Marshal.StringToCoTaskMemUTF8(name); int seed = 0;
            int e = register(connection(), n, 1, 1, new Size2 { W = size, H = size }, new CGPoint(hot, hot), 1, 0, images, &seed); if (e != 0) Trouble = name + ": " + e; Marshal.FreeCoTaskMem(n);
        }
        public static void Restore() { bool was = style != PointerStyle.Normal; style = PointerStyle.Normal; if (was && Possible) forget(connection()); }

        /// <summary>Runs in the helper process: wait for the character to leave, then bring the normal pointer back.</summary>
        public static void Guard(int pid)
        {
            try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(); } catch (ArgumentException) { }
            if (Possible) forget(connection());
        }
    }
}
