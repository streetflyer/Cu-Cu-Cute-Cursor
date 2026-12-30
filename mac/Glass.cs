using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace MeowCursor
{
    /// <summary>A place on the graphics card to draw in, without a window. macOS brings OpenGL 4.1, which is more than the characters need.
    /// The other half, for Linux, is only there to test the drawings without a Mac.</summary>
    static class Glass
    {
        const string Mac = "/System/Library/Frameworks/OpenGL.framework/OpenGL", Egl = "libEGL.so.1";
        [DllImport(Mac)] static extern int CGLChoosePixelFormat(int[] want, out IntPtr format, out int count);
        [DllImport(Mac)] static extern int CGLDestroyPixelFormat(IntPtr format);
        [DllImport(Mac)] static extern int CGLCreateContext(IntPtr format, IntPtr share, out IntPtr context);
        [DllImport(Mac)] static extern int CGLSetCurrentContext(IntPtr context);
        [DllImport(Mac)] static extern IntPtr CGLGetCurrentContext();
        [DllImport(Mac)] static extern int CGLDestroyContext(IntPtr context);
        [DllImport(Egl)] static extern IntPtr eglGetPlatformDisplay(int kind, IntPtr native, IntPtr more);
        [DllImport(Egl)] static extern bool eglInitialize(IntPtr d, out int major, out int minor);
        [DllImport(Egl)] static extern bool eglBindAPI(int api);
        [DllImport(Egl)] static extern IntPtr eglCreateContext(IntPtr d, IntPtr config, IntPtr share, int[] want);
        [DllImport(Egl)] static extern bool eglMakeCurrent(IntPtr d, IntPtr draw, IntPtr read, IntPtr context);
        [DllImport(Egl)] static extern IntPtr eglGetProcAddress(string name);

        static readonly bool mac = OperatingSystem.IsMacOS(); static IntPtr library, display;
        /// <summary>src/Live.cs asks for Windows' opengl32.dll; hand it what this machine has.</summary>
        public static void Prepare()
        {
            NativeLibrary.SetDllImportResolver(typeof(Glass).Assembly, delegate(string name, Assembly a, DllImportSearchPath? how)
            {
                if (name != "opengl32.dll") return IntPtr.Zero;
                if (library == IntPtr.Zero) library = NativeLibrary.Load(mac ? Mac : "libOpenGL.so.0"); return library;
            });
        }
        public static IntPtr Find(string name)
        {
            if (!mac) return eglGetProcAddress(name);
            IntPtr p; if (library == IntPtr.Zero) library = NativeLibrary.Load(Mac); return NativeLibrary.TryGetExport(library, name, out p) ? p : IntPtr.Zero;
        }
        public static IntPtr Open()
        {
            IntPtr context;
            if (!mac)
            {
                int a, b; if (display == IntPtr.Zero) { display = eglGetPlatformDisplay(0x31DD, IntPtr.Zero, IntPtr.Zero); eglInitialize(display, out a, out b); }
                eglBindAPI(0x30A2); context = eglCreateContext(display, IntPtr.Zero, IntPtr.Zero, new[] { 0x3098, 3, 0x30FB, 3, 0x30FD, 1, 0x3038 });
                if (context == IntPtr.Zero) throw new NotSupportedException("no OpenGL"); Use(context); return context;
            }
            IntPtr format; int n;
            // 99: profile, 0x3200: the modern one; 73: accelerated; 96: also cards without a screen
            if ((CGLChoosePixelFormat(new[] { 99, 0x3200, 73, 96, 0 }, out format, out n) != 0 || format == IntPtr.Zero) && (CGLChoosePixelFormat(new[] { 99, 0x3200, 0 }, out format, out n) != 0 || format == IntPtr.Zero)) throw new NotSupportedException("no pixel format");
            int e = CGLCreateContext(format, IntPtr.Zero, out context); CGLDestroyPixelFormat(format);
            if (e != 0 || context == IntPtr.Zero) throw new NotSupportedException("no OpenGL"); Use(context); return context;
        }
        public static void Use(IntPtr context) { if (!mac) eglMakeCurrent(display, IntPtr.Zero, IntPtr.Zero, context); else if (CGLGetCurrentContext() != context) CGLSetCurrentContext(context); }
        public static void Close(IntPtr context) { if (mac) CGLDestroyContext(context); }
    }
}
