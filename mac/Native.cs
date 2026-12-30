using System;
using System.Runtime.InteropServices;

namespace MeowCursor
{
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct CGPoint { public double X, Y; public CGPoint(double x, double y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential)] struct CGRect { public double X, Y, W, H; public CGRect(double x, double y, double w, double h) { X = x; Y = y; W = w; H = h; } }
    [StructLayout(LayoutKind.Sequential)] struct AudioAddress { public uint What, Scope, Part; }

    /// <summary>Talks to macOS. Everything here is what Apple documents, except for the pointer; that part is in MacPointer.cs.</summary>
    static unsafe class Mac
    {
        const string Objc = "/usr/lib/libobjc.A.dylib", CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics", CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation",
            CV = "/System/Library/Frameworks/CoreVideo.framework/CoreVideo", Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon", Audio = "/System/Library/Frameworks/CoreAudio.framework/CoreAudio";

        // ---------------------------------------------------------------- Objective-C
        [DllImport(Objc)] public static extern IntPtr objc_getClass(string n);
        [DllImport(Objc)] public static extern IntPtr sel_registerName(string n);
        [DllImport(Objc)] public static extern IntPtr objc_autoreleasePoolPush();
        [DllImport(Objc)] public static extern void objc_autoreleasePoolPop(IntPtr p);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr M(IntPtr o, IntPtr s);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr M(IntPtr o, IntPtr s, IntPtr a);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr M(IntPtr o, IntPtr s, IntPtr a, IntPtr b);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern double MD(IntPtr o, IntPtr s);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void MSetD(IntPtr o, IntPtr s, double v);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void MSetF(IntPtr o, IntPtr s, float v);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void MSetP(IntPtr o, IntPtr s, CGPoint v);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void MSetR(IntPtr o, IntPtr s, CGRect v);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern void MSetRB(IntPtr o, IntPtr s, CGRect v, byte b);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr MInit(IntPtr o, IntPtr s, CGRect r, ulong style, ulong backing, byte defer);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr MInitR(IntPtr o, IntPtr s, CGRect r);
        [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern CGRect MR(IntPtr o, IntPtr s);
        [DllImport(Objc, EntryPoint = "objc_msgSend_stret")] static extern void MRStret(out CGRect r, IntPtr o, IntPtr s);

        static readonly System.Collections.Generic.Dictionary<string, IntPtr> selectors = new System.Collections.Generic.Dictionary<string, IntPtr>();
        public static IntPtr Sel(string n) { lock (selectors) { IntPtr s; if (!selectors.TryGetValue(n, out s)) selectors[n] = s = sel_registerName(n); return s; } }
        public static IntPtr Class(string n) { return objc_getClass(n); }
        public static IntPtr Send(IntPtr o, string s) { return M(o, Sel(s)); }
        public static IntPtr Send(IntPtr o, string s, IntPtr a) { return M(o, Sel(s), a); }
        public static IntPtr Send(IntPtr o, string s, IntPtr a, IntPtr b) { return M(o, Sel(s), a, b); }
        public static void Set(IntPtr o, string s, bool v) { M(o, Sel(s), (IntPtr)(v ? 1 : 0)); }
        public static void Set(IntPtr o, string s, long v) { M(o, Sel(s), (IntPtr)v); }
        public static void Set(IntPtr o, string s, double v) { MSetD(o, Sel(s), v); }
        public static void SetFloat(IntPtr o, string s, float v) { MSetF(o, Sel(s), v); }
        public static void Set(IntPtr o, string s, CGPoint v) { MSetP(o, Sel(s), v); }
        public static void Set(IntPtr o, string s, CGRect v) { MSetR(o, Sel(s), v); }
        public static void SetFrame(IntPtr window, CGRect r) { MSetRB(window, Sel("setFrame:display:"), r, 0); }
        public static double Double(IntPtr o, string s) { return MD(o, Sel(s)); }
        public static CGRect Rect(IntPtr o, string s)
        {
            if (RuntimeInformation.ProcessArchitecture == Architecture.Arm64) return MR(o, Sel(s));
            CGRect r; MRStret(out r, o, Sel(s)); return r;
        }
        public static IntPtr Text(string s) { var p = Marshal.StringToCoTaskMemUTF8(s); try { return Send(Class("NSString"), "stringWithUTF8String:", p); } finally { Marshal.FreeCoTaskMem(p); } }
        public static string String(IntPtr s) { return s == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(Send(s, "UTF8String")); }
        public static IntPtr New(string cls) { return Send(Send(Class(cls), "alloc"), "init"); }
        public static IntPtr NewPanel(CGRect r) { return MInit(Send(Class("NSPanel"), "alloc"), Sel("initWithContentRect:styleMask:backing:defer:"), r, 1 << 7, 2, 0); }      // 1 << 7: a click never takes the keyboard away from your work
        public static IntPtr NewView(CGRect r) { return MInitR(Send(Class("NSView"), "alloc"), Sel("initWithFrame:"), r); }

        // A block without captured variables, as the system's listeners want it
        [StructLayout(LayoutKind.Sequential)] struct Block { public IntPtr Isa; public int Flags, Reserved; public IntPtr Invoke, Descriptor; }
        public static IntPtr MakeBlock(IntPtr function)
        {
            var d = Marshal.AllocHGlobal(16); Marshal.WriteInt64(d, 0, 0); Marshal.WriteInt64(d, 8, sizeof(Block)); var b = Marshal.AllocHGlobal(sizeof(Block));
            Marshal.StructureToPtr(new Block { Isa = NativeLibrary.GetExport(NativeLibrary.Load("/usr/lib/libSystem.B.dylib"), "_NSConcreteGlobalBlock"), Flags = 1 << 28, Invoke = function, Descriptor = d }, b, false); return b;
        }

        // ---------------------------------------------------------------- pointer, buttons, keys
        [DllImport(CG)] static extern IntPtr CGEventCreate(IntPtr source);
        [DllImport(CG)] static extern CGPoint CGEventGetLocation(IntPtr e);
        [DllImport(CG)] static extern uint CGEventSourceCounterForEventType(int state, uint type);
        [DllImport(CG)] [return: MarshalAs(UnmanagedType.I1)] static extern bool CGEventSourceButtonState(int state, uint button);
        /// <summary>Where the pointer is, in points from the top left of the first screen.</summary>
        public static CGPoint Mouse() { var e = CGEventCreate(IntPtr.Zero); if (e == IntPtr.Zero) return new CGPoint(); var p = CGEventGetLocation(e); CFRelease(e); return p; }
        /// <summary>How often something has happened so far. macOS never says which key it was, and needs no permission for this.</summary>
        public static uint Count(uint type) { return CGEventSourceCounterForEventType(0, type); }
        public const uint LeftDown = 1, RightDown = 3, KeyDown = 10, OtherDown = 25;
        public static bool LeftHeld() { return CGEventSourceButtonState(0, 0); }

        // ---------------------------------------------------------------- Core Foundation
        [DllImport(CF)] public static extern void CFRelease(IntPtr o);
        [DllImport(CF)] public static extern IntPtr CFDataCreate(IntPtr alloc, IntPtr bytes, nint length);
        [DllImport(CF)] static extern IntPtr CFRunLoopGetMain();
        [DllImport(CF)] static extern IntPtr CFRunLoopSourceCreate(IntPtr alloc, nint order, IntPtr[] context);
        [DllImport(CF)] static extern void CFRunLoopAddSource(IntPtr loop, IntPtr source, IntPtr mode);
        [DllImport(CF)] static extern void CFRunLoopRemoveSource(IntPtr loop, IntPtr source, IntPtr mode);
        [DllImport(CF)] static extern void CFRunLoopSourceSignal(IntPtr source);
        [DllImport(CF)] static extern void CFRunLoopWakeUp(IntPtr loop);
        [DllImport(CF)] static extern IntPtr CFRunLoopTimerCreate(IntPtr alloc, double at, double every, ulong flags, nint order, IntPtr call, IntPtr context);
        [DllImport(CF)] static extern void CFRunLoopAddTimer(IntPtr loop, IntPtr timer, IntPtr mode);
        [DllImport(CF)] static extern void CFRunLoopTimerInvalidate(IntPtr timer);
        [DllImport(CF)] static extern double CFAbsoluteTimeGetCurrent();
        [DllImport(CV)] static extern int CVDisplayLinkCreateWithActiveCGDisplays(out IntPtr link);
        [DllImport(CV)] static extern int CVDisplayLinkSetCurrentCGDisplay(IntPtr link, uint display);
        [DllImport(CV)] static extern int CVDisplayLinkSetOutputCallback(IntPtr link, IntPtr call, IntPtr user);
        [DllImport(CV)] static extern int CVDisplayLinkStart(IntPtr link);
        [DllImport(CV)] static extern int CVDisplayLinkStop(IntPtr link);
        [DllImport(CV)] static extern void CVDisplayLinkRelease(IntPtr link);

        /// <summary>Calls back on the main thread, once per picture of the monitor or at a slower pace. Goes on while a menu is open.</summary>
        public sealed class Beat : IDisposable
        {
            static IntPtr loop, source, common; static Action act; IntPtr link, timer; double pace = -1; uint display;
            public bool InStep { get { return link != IntPtr.Zero; } }
            public Beat(Action a)
            {
                act = a; loop = CFRunLoopGetMain(); common = Marshal.ReadIntPtr(NativeLibrary.GetExport(NativeLibrary.Load(CF), "kCFRunLoopCommonModes"));
                var context = new IntPtr[10]; context[9] = (IntPtr)(delegate* unmanaged<IntPtr, void>)&Perform; source = CFRunLoopSourceCreate(IntPtr.Zero, 0, context); CFRunLoopAddSource(loop, source, common);
            }
            [UnmanagedCallersOnly] static void Perform(IntPtr info) { Call(); }
            [UnmanagedCallersOnly] static void Tick(IntPtr timer, IntPtr info) { Call(); }
            [UnmanagedCallersOnly] static int Vsync(IntPtr link, IntPtr now, IntPtr at, ulong flags, IntPtr also, IntPtr user) { var s = source; if (s != IntPtr.Zero) { CFRunLoopSourceSignal(s); CFRunLoopWakeUp(loop); } return 0; }
            static long free;                            // until then the rest of the app has its turn, so that a slow graphics card never freezes the menu or the window
            static void Call()
            {
                var a = act; if (a == null) return; long from = System.Diagnostics.Stopwatch.GetTimestamp(); if (from < free) return; var pool = objc_autoreleasePoolPush();
                try { a(); } finally { objc_autoreleasePoolPop(pool); long now = System.Diagnostics.Stopwatch.GetTimestamp(), took = now - from; Cost = took / (double)System.Diagnostics.Stopwatch.Frequency; if (Cost > .012) free = now + took / 2; }
            }
            /// <summary>Seconds that the last picture took.</summary>
            public static double Cost;
            /// <summary>seconds: 0 keeps step with this monitor.</summary>
            public void Pace(double seconds, uint screen)
            {
                if (seconds == pace && (seconds > 0 || screen == display)) return; Halt(); pace = seconds; display = screen;
                if (seconds == 0)
                {
                    if (CVDisplayLinkCreateWithActiveCGDisplays(out link) == 0 && link != IntPtr.Zero)
                    {
                        if (screen != 0) CVDisplayLinkSetCurrentCGDisplay(link, screen);
                        if (CVDisplayLinkSetOutputCallback(link, (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, ulong, IntPtr, IntPtr, int>)&Vsync, IntPtr.Zero) == 0 && CVDisplayLinkStart(link) == 0) return;
                        CVDisplayLinkRelease(link);
                    }
                    link = IntPtr.Zero; seconds = 1 / 60.0;
                }
                timer = CFRunLoopTimerCreate(IntPtr.Zero, CFAbsoluteTimeGetCurrent() + seconds, seconds, 0, 0, (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, void>)&Tick, IntPtr.Zero); CFRunLoopAddTimer(loop, timer, common);
            }
            void Halt()
            {
                if (link != IntPtr.Zero) { CVDisplayLinkStop(link); CVDisplayLinkRelease(link); link = IntPtr.Zero; }
                if (timer != IntPtr.Zero) { CFRunLoopTimerInvalidate(timer); CFRelease(timer); timer = IntPtr.Zero; }
            }
            public void Dispose() { act = null; Halt(); if (source != IntPtr.Zero) CFRunLoopRemoveSource(loop, source, common); }
        }

        // ---------------------------------------------------------------- scroll wheel
        static int wheel;
        /// <summary>Notches * 120 since the last call, + is away from you.</summary>
        public static int TakeWheel() { return System.Threading.Interlocked.Exchange(ref wheel, 0); }
        /// <summary>Listens to scrolling in other programs. macOS asks for no permission for this, only for listening to keys.</summary>
        public static void WatchWheel() { Send(Class("NSEvent"), "addGlobalMonitorForEventsMatchingMask:handler:", (IntPtr)(1 << 22), MakeBlock((IntPtr)(delegate* unmanaged<IntPtr, IntPtr, void>)&Scrolled)); }
        [UnmanagedCallersOnly] static void Scrolled(IntPtr block, IntPtr e)
        {
            double d = Double(e, "scrollingDeltaY"); if ((Send(e, "hasPreciseScrollingDeltas").ToInt64() & 255) != 0) d /= 30;      // a trackpad counts in points
            if ((Send(e, "isDirectionInvertedFromDevice").ToInt64() & 255) != 0) d = -d; System.Threading.Interlocked.Add(ref wheel, (int)Math.Round(d * 120));
        }

        // ---------------------------------------------------------------- Ctrl+Option+M
        [DllImport(Carbon)] static extern IntPtr GetApplicationEventTarget();
        [DllImport(Carbon)] static extern int InstallEventHandler(IntPtr target, IntPtr call, nuint n, uint[] kinds, IntPtr user, out IntPtr handler);
        [DllImport(Carbon)] static extern int RegisterEventHotKey(uint key, uint with, ulong id, IntPtr target, uint options, out IntPtr hotkey);
        static Action hot;
        public static bool HotKey(Action a) { IntPtr h; hot = a; return InstallEventHandler(GetApplicationEventTarget(), (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, int>)&Hot, 1, new uint[] { 0x6B657962, 5 }, IntPtr.Zero, out h) == 0 && RegisterEventHotKey(46, 0x1000 | 0x800, 1, GetApplicationEventTarget(), 0, out h) == 0; }
        [UnmanagedCallersOnly] static int Hot(IntPtr next, IntPtr e, IntPtr user) { var a = hot; if (a != null) a(); return 0; }

        // ---------------------------------------------------------------- screens and windows
        public sealed class Screen { public uint Id; public CGRect All, Work; public double Scale, Notch; }     // points from the top left of the first screen
        public static Screen[] Screens()
        {
            var list = Send(Class("NSScreen"), "screens"); int n = (int)Send(list, "count"); var r = new Screen[n]; double top = 0;
            for (int i = 0; i < n; i++)
            {
                var s = Send(list, "objectAtIndex:", (IntPtr)i); CGRect a = Rect(s, "frame"), w = Rect(s, "visibleFrame"); if (i == 0) top = a.H;       // Cocoa counts upwards from the bottom of the first screen
                r[i] = new Screen { Id = (uint)Send(Send(Send(s, "deviceDescription"), "objectForKey:", Text("NSScreenNumber")), "unsignedIntValue"), Scale = Double(s, "backingScaleFactor"), All = new CGRect(a.X, top - a.Y - a.H, a.W, a.H), Work = new CGRect(w.X, top - w.Y - w.H, w.W, w.H), Notch = Rect(s, "safeAreaInsets").X };
            }
            return r;
        }
        [DllImport(CG)] static extern IntPtr CGWindowListCopyWindowInfo(uint how, uint window);
        [DllImport(CG)] [return: MarshalAs(UnmanagedType.I1)] static extern bool CGRectMakeWithDictionaryRepresentation(IntPtr d, out CGRect r);
        /// <summary>True when the program in front fills a whole screen.</summary>
        public static bool Fullscreen(Screen[] screens)
        {
            var app = Send(Send(Class("NSWorkspace"), "sharedWorkspace"), "frontmostApplication"); if (app == IntPtr.Zero) return false; int pid = (int)Send(app, "processIdentifier"); if (pid == Environment.ProcessId) return false;
            var list = CGWindowListCopyWindowInfo(1 | 16, 0); if (list == IntPtr.Zero) return false;
            try
            {
                IntPtr owner = Text("kCGWindowOwnerPID"), layer = Text("kCGWindowLayer"), bounds = Text("kCGWindowBounds"); int n = (int)Send(list, "count");
                for (int i = 0; i < n; i++)
                {
                    var w = Send(list, "objectAtIndex:", (IntPtr)i); if ((int)Send(Send(w, "objectForKey:", owner), "intValue") != pid || (int)Send(Send(w, "objectForKey:", layer), "intValue") != 0) continue;
                    CGRect r; if (!CGRectMakeWithDictionaryRepresentation(Send(w, "objectForKey:", bounds), out r)) continue;
                    foreach (var s in screens) if (r.W >= s.All.W && r.H >= s.All.H - s.Notch - 1 && Math.Abs(r.X - s.All.X) < 1 && Math.Abs(r.Y + r.H - s.All.Y - s.All.H) < 1 && (r.Y <= s.All.Y || !MenuBar(list, s))) return true;
                }
                return false;
            }
            finally { CFRelease(list); }
        }
        /// <summary>Beside a camera notch a full-screen window starts below it, like a merely large one; then the missing menu bar tells the two apart.</summary>
        static bool MenuBar(IntPtr list, Screen s)
        {
            IntPtr layer = Text("kCGWindowLayer"), bounds = Text("kCGWindowBounds"); int n = (int)Send(list, "count");
            for (int i = 0; i < n; i++)
            {
                var w = Send(list, "objectAtIndex:", (IntPtr)i); CGRect r; if ((int)Send(Send(w, "objectForKey:", layer), "intValue") != 24 || !CGRectMakeWithDictionaryRepresentation(Send(w, "objectForKey:", bounds), out r)) continue;
                if (r.W >= s.All.W && Math.Abs(r.X - s.All.X) < 1 && r.Y >= s.All.Y && r.Y < s.All.Y + 1) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- pictures
        [DllImport(CG)] static extern IntPtr CGColorSpaceCreateWithName(IntPtr name);
        [DllImport(CG)] static extern IntPtr CGColorSpaceCreateDeviceRGB();
        [DllImport(CG)] static extern IntPtr CGDataProviderCreateWithCFData(IntPtr data);
        [DllImport(CG)] static extern void CGDataProviderRelease(IntPtr p);
        [DllImport(CG)] static extern IntPtr CGImageCreate(nint w, nint h, nint bits, nint bpp, nint stride, IntPtr space, uint info, IntPtr provider, IntPtr decode, [MarshalAs(UnmanagedType.I1)] bool smooth, int intent);
        [DllImport(CG)] public static extern void CGImageRelease(IntPtr i);
        [DllImport(CG)] public static extern nint CGImageGetWidth(IntPtr i);
        [DllImport(CG)] public static extern nint CGImageGetHeight(IntPtr i);
        [DllImport(CG)] static extern IntPtr CGBitmapContextCreate(IntPtr data, nint w, nint h, nint bits, nint stride, IntPtr space, uint info);
        [DllImport(CG)] static extern void CGContextDrawImage(IntPtr c, CGRect r, IntPtr image);
        [DllImport(CG)] static extern void CGContextRelease(IntPtr c);
        [DllImport(CG)] static extern IntPtr CGWindowListCreateImage(CGRect r, uint list, uint window, uint how);
        [DllImport(CG)] [return: MarshalAs(UnmanagedType.I1)] static extern bool CGPreflightScreenCaptureAccess();
        [DllImport(CG)] [return: MarshalAs(UnmanagedType.I1)] static extern bool CGRequestScreenCaptureAccess();
        public static bool MayLook { get { return CGPreflightScreenCaptureAccess(); } }
        public static void AskToLook() { CGRequestScreenCaptureAccess(); }

        static readonly Lazy<IntPtr> srgb = new Lazy<IntPtr>(delegate { var s = CGColorSpaceCreateWithName(Marshal.ReadIntPtr(NativeLibrary.GetExport(NativeLibrary.Load(CG), "kCGColorSpaceSRGB"))); return s != IntPtr.Zero ? s : CGColorSpaceCreateDeviceRGB(); });
        /// <summary>A copy of the picture as macOS wants it. To be released.</summary>
        public static IntPtr Image(System.Drawing.Bitmap b)
        {
            var data = CFDataCreate(IntPtr.Zero, b.Bits, b.Width * b.Height * 4); var from = CGDataProviderCreateWithCFData(data); CFRelease(data);
            var i = CGImageCreate(b.Width, b.Height, 8, 32, b.Width * 4, srgb.Value, 0x2002, from, IntPtr.Zero, true, 0); CGDataProviderRelease(from); return i;       // 0x2002: BGRA, alpha already worked in
        }
        /// <summary>The same with red first: the pointer server takes the bytes as they come, whatever order the picture says it has.</summary>
        public static IntPtr RedFirst(System.Drawing.Bitmap b)
        {
            var px = new byte[b.Width * b.Height * 4]; Marshal.Copy(b.Bits, px, 0, px.Length); for (int i = 0; i < px.Length; i += 4) { var t = px[i]; px[i] = px[i + 2]; px[i + 2] = t; }
            IntPtr data; fixed (byte* p = px) data = CFDataCreate(IntPtr.Zero, (IntPtr)p, px.Length); var from = CGDataProviderCreateWithCFData(data); CFRelease(data);
            var made = CGImageCreate(b.Width, b.Height, 8, 32, b.Width * 4, srgb.Value, 0x4001, from, IntPtr.Zero, true, 0); CGDataProviderRelease(from); return made;       // 0x4001: RGBA, alpha already worked in
        }
        /// <summary>The part of the screen behind one window, a pixel per point.</summary>
        public static bool Behind(uint window, int x, int y, int w, int h, int[] px)
        {
            var i = CGWindowListCreateImage(new CGRect(x, y, w, h), 1 << 2, window, 1 | 1 << 4); if (i == IntPtr.Zero) return false;
            fixed (int* p = px) { new Span<int>(p, w * h).Clear(); var c = CGBitmapContextCreate((IntPtr)p, w, h, 8, w * 4, srgb.Value, 0x2006); if (c != IntPtr.Zero) { CGContextDrawImage(c, new CGRect(0, 0, w, h), i); CGContextRelease(c); } CGImageRelease(i); return c != IntPtr.Zero; }
        }

        // ---------------------------------------------------------------- loudness
        [DllImport(Audio)] static extern int AudioObjectGetPropertyData(uint o, ref AudioAddress a, uint q, IntPtr qd, ref uint size, out uint v);
        static bool Ask(uint o, uint what, uint scope, out uint v) { var a = new AudioAddress { What = what, Scope = scope }; uint size = 4; return AudioObjectGetPropertyData(o, ref a, 0, IntPtr.Zero, ref size, out v) == 0; }
        /// <summary>How loud the speakers are, and whether they are muted, as one number that changes when either does; -1 when there is nothing to ask.</summary>
        public static double Loudness()
        {
            uint device, v, m; if (!Ask(1, 0x644F7574, 0x676C6F62, out device) || device == 0) return -1;          // 'dOut', 'glob'
            if (!Ask(device, 0x766D7663, 0x6F757470, out v)) return -1; if (!Ask(device, 0x6D757465, 0x6F757470, out m)) m = 0;      // 'vmvc', 'mute' of 'outp'
            return device * 10.0 + BitConverter.Int32BitsToSingle((int)v) + (m != 0 ? 5 : 0);
        }
    }

    /// <summary>Plays one sound at a time from memory.</summary>
    static class Speaker
    {
        static IntPtr player; static bool ready;
        public static void Play(byte[] wav, bool loop)
        {
            if (!OperatingSystem.IsMacOS()) return; var pool = Mac.objc_autoreleasePoolPush();
            try
            {
                if (!ready) { NativeLibrary.Load("/System/Library/Frameworks/AVFoundation.framework/AVFoundation"); ready = true; }
                if (player != IntPtr.Zero) { Mac.Send(player, "stop"); Mac.Send(player, "release"); player = IntPtr.Zero; } if (wav == null) return;
                var h = GCHandle.Alloc(wav, GCHandleType.Pinned); IntPtr data; try { data = Mac.CFDataCreate(IntPtr.Zero, h.AddrOfPinnedObject(), wav.Length); } finally { h.Free(); }
                player = Mac.Send(Mac.Send(Mac.Class("AVAudioPlayer"), "alloc"), "initWithData:error:", data, IntPtr.Zero); Mac.CFRelease(data); if (player == IntPtr.Zero) return;
                if (loop) Mac.Set(player, "setNumberOfLoops:", -1L); Mac.Send(player, "play");
            }
            finally { Mac.objc_autoreleasePoolPop(pool); }
        }
        public static bool Playing { get { return player != IntPtr.Zero && (Mac.Send(player, "isPlaying").ToInt64() & 255) != 0; } }
    }

    /// <summary>Notices when somebody turns the speakers up or down.</summary>
    sealed class VolumeWatch
    {
        int changed; volatile bool quit;
        public bool TakeChange() { return System.Threading.Interlocked.Exchange(ref changed, 0) != 0; }
        public void Stop() { quit = true; }
        public void Start() { new System.Threading.Thread(Run) { IsBackground = true, Name = "volume" }.Start(); }
        void Run()
        {
            double last = -1;
            while (!quit)
            {
                double now = Mac.Loudness(); bool same = Math.Floor(now / 10) == Math.Floor(last / 10);           // another pair of headphones is not a turn of the knob
                if (last >= 0 && now >= 0 && same && Math.Abs(now - last) > .001) System.Threading.Interlocked.Exchange(ref changed, 1); last = now; System.Threading.Thread.Sleep(now < 0 ? 3000 : 150);
            }
        }
    }

    /// <summary>What the text watcher sees: the screen without the characters themselves.</summary>
    static class Eyes
    {
        public static volatile uint Window;
        public static bool Grab(int x, int y, int w, int h, ref int[] px)
        {
            if (Window == 0 || !Mac.MayLook) return false; if (px.Length < w * h) px = new int[w * h]; var pool = Mac.objc_autoreleasePoolPush();
            try { return Mac.Behind(Window, x, y, w, h, px); } finally { Mac.objc_autoreleasePoolPop(pool); }
        }
    }
}
