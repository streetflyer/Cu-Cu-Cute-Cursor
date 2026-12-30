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
        static delegate* unmanaged<int, IntPtr, Size2*, CGPoint*, nuint*, double*, IntPtr*, int> look;
        static delegate* unmanaged<int, int> forget;
        static delegate* unmanaged<int, float*, int> scale;
        static delegate* unmanaged<int, float, int> rescale;
        // macOS can forget the core pointers by itself. The named ones it can't: those are copied first, inside the pointer server, so that the helper process can put them back too.
        // The turning wheel stays as it is: it has more frames than macOS takes back
        static readonly string[] named = { "com.apple.coregraphics.Arrow", "com.apple.coregraphics.ArrowS" }, core = { "com.apple.cursor.4", "com.apple.cursor.13" };
        const int Dot = 32, Big = 48; const double Tip = Big * 3 / 64.0;
        const string Kept = "cu-cu-cute-cursor.";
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
                    looked = true; connection = (delegate* unmanaged<int>)Symbol("CGSMainConnectionID", "SLSMainConnectionID"); forget = (delegate* unmanaged<int, int>)Symbol("CoreCursorUnregisterAll"); scale = (delegate* unmanaged<int, float*, int>)Symbol("CGSGetCursorScale", "SLSGetCursorScale"); rescale = (delegate* unmanaged<int, float, int>)Symbol("CGSSetCursorScale", "SLSSetCursorScale");
                    look = (delegate* unmanaged<int, IntPtr, Size2*, CGPoint*, nuint*, double*, IntPtr*, int>)Symbol("CGSCopyRegisteredCursorImages", "SLSCopyRegisteredCursorImages");
                    register = (delegate* unmanaged<int, IntPtr, byte, byte, Size2, CGPoint, nuint, double, IntPtr, int*, int>)Symbol("CGSRegisterCursorWithImages", "SLSRegisterCursorWithImages");
                    if (connection == null || register == null || forget == null || look == null) Trouble = "missing: " + (connection == null ? "connection " : "") + (register == null ? "register " : "") + (forget == null ? "forget " : "") + (look == null ? "look " : "");
                }
                return connection != null && register != null && forget != null && look != null;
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
                var was = style; style = value; var pool = Mac.objc_autoreleasePoolPush();
                try
                {
                    // the arrow and its newer twin, then the core ones: busy, and the hand over links
                    foreach (var n in named) if ((was != PointerStyle.Normal || Ours(n)) && Exists(Kept + n) || Copy(n, Kept + n)) Put(n, value, Extra.None);
                    foreach (var n in core) Put(n, value, n.EndsWith("13") ? Extra.Hat : Extra.Stars);
                    Refresh();
                }
                finally { Mac.objc_autoreleasePoolPop(pool); }
            }
        }
        static void Put(string name, PointerStyle style, Extra extra)
        {
            int size = style == PointerStyle.Laser ? Dot : Big; double hot = style == PointerStyle.Laser ? Dot / 2 : Tip; var images = Mac.Send(Mac.Class("NSMutableArray"), "array");
            foreach (int k in new[] { 1, 2 }) using (var b = style == PointerStyle.Laser ? Draw(size * k, extra == Extra.Hat) : Pencil(size * k, extra)) { var i = Mac.RedFirst(b); Mac.Send(images, "addObject:", i); Mac.CGImageRelease(i); }
            var n = Marshal.StringToCoTaskMemUTF8(name); int seed = 0;
            int e = register(connection(), n, 1, 1, new Size2 { W = size, H = size }, new CGPoint(hot, hot), 1, 0, images, &seed); if (e != 0) Trouble = name + ": " + e; Marshal.FreeCoTaskMem(n);
        }
        /// <summary>True when this pointer is still a pencil or a laser dot: left over when everything, the helper too, was stopped at once.</summary>
        static bool Ours(string name)
        {
            IntPtr a = Marshal.StringToCoTaskMemUTF8(name), images = IntPtr.Zero; var size = default(Size2); var hot = default(CGPoint); nuint frames = 0; double each = 0; int e = look(connection(), a, &size, &hot, &frames, &each, &images);
            if (images != IntPtr.Zero) Mac.CFRelease(images); Marshal.FreeCoTaskMem(a); return e == 0 && (size.W == Big && Math.Abs(hot.X - Tip) < .01 || size.W == Dot && hot.X == Dot / 2);
        }
        static bool Exists(string name) { return Copy(name, null); }
        /// <summary>Copies a registered pointer to another name. False when there is none.</summary>
        static bool Copy(string from, string to)
        {
            IntPtr a = Marshal.StringToCoTaskMemUTF8(from), b = to == null ? IntPtr.Zero : Marshal.StringToCoTaskMemUTF8(to), images = IntPtr.Zero; var size = default(Size2); var hot = default(CGPoint); nuint frames = 0; double each = 0; int seed = 0;
            bool ok = look(connection(), a, &size, &hot, &frames, &each, &images) == 0 && images != IntPtr.Zero; if (ok && to != null) { int e = register(connection(), b, 1, 1, size, hot, frames, each, images, &seed); if (e != 0) { ok = false; Trouble = to + ": " + e; } }
            if (images != IntPtr.Zero) Mac.CFRelease(images); Marshal.FreeCoTaskMem(a); if (b != IntPtr.Zero) Marshal.FreeCoTaskMem(b); return ok;
        }
        public static void Restore() { bool was = style != PointerStyle.Normal; style = PointerStyle.Normal; if (was && Possible) PutBack(); }
        static void PutBack()
        {
            forget(connection()); foreach (var n in named) Copy(Kept + n, n);
            Refresh();
        }
        /// <summary>The pointer on the screen only changes when its size does, so it changes for a moment.</summary>
        static void Refresh() { float was = 0; if (scale == null || rescale == null || scale(connection(), &was) != 0 || was <= 0) return; rescale(connection(), was + .3f); rescale(connection(), was); }

        /// <summary>Runs in the helper process: wait for the character to leave, then bring the normal pointer back.</summary>
        public static void Guard(int pid)
        {
            try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(); } catch (ArgumentException) { }
            if (Possible) PutBack();
        }
    }
}
