using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace MeowCursor
{
    /// <summary>Runs the whole app on a real Mac desktop with a scripted mouse and keyboard and takes pictures of the screen.</summary>
    static class DesktopChecks
    {
        const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        [DllImport(CG)] static extern IntPtr CGEventCreateMouseEvent(IntPtr s, uint type, CGPoint at, uint button);
        [DllImport(CG)] static extern IntPtr CGEventCreateKeyboardEvent(IntPtr s, ushort key, [MarshalAs(UnmanagedType.I1)] bool down);
        [DllImport(CG)] static extern IntPtr CGEventCreateScrollWheelEvent2(IntPtr s, uint unit, uint n, int a, int b, int c);
        [DllImport(CG)] static extern void CGEventSetFlags(IntPtr e, ulong f);
        [DllImport(CG)] static extern void CGEventPost(uint tap, IntPtr e);
        static void Post(IntPtr e) { CGEventPost(0, e); Mac.CFRelease(e); }
        static void Mouse(uint type, double x, double y) { Post(CGEventCreateMouseEvent(IntPtr.Zero, type, new CGPoint(x, y), type == 3 || type == 4 ? 1u : 0)); }
        static async Task Glide(double x, double y, double sec, uint type = 5) { var p = Mac.Mouse(); int n = (int)(sec * 60); for (int i = 1; i <= n; i++) { Mouse(type, p.X + (x - p.X) * i / n, p.Y + (y - p.Y) * i / n); await Task.Delay(16); } }
        static void Key(ushort k, ulong flags) { foreach (bool down in new[] { true, false }) { var e = CGEventCreateKeyboardEvent(IntPtr.Zero, k, down); CGEventSetFlags(e, flags); Post(e); } }
        static async Task Tool(string file, params string[] args) { try { var i = new ProcessStartInfo(file) { UseShellExecute = false }; foreach (var a in args) i.ArgumentList.Add(a); using (var p = Process.Start(i)) { var done = p.WaitForExitAsync(); if (await Task.WhenAny(done, Task.Delay(20000)) != done) { p.Kill(); Console.WriteLine("  slow: " + file); } } } catch (Exception e) { Console.WriteLine("  " + file + ": " + e.Message); } }
        static double Near(Overlay o) { var p = Mac.Mouse(); return Math.Sqrt(Math.Pow(o.Brain.X - p.X, 2) + Math.Pow(o.Brain.Y - p.Y, 2)) / 88; }

        /// <summary>This Mac has no graphics card: only see that everything answers.</summary>
        static readonly bool Plain = Environment.GetEnvironmentVariable("PLAIN") != null;
        static readonly int Wait = Plain ? 200 : 20;     // tenths of a second she may take
        static readonly Stopwatch since = Stopwatch.StartNew(); static void Say(string s) { Console.WriteLine("  " + since.ElapsedMilliseconds + " ms: " + s); }
        static int failed; static void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what); if (!ok) failed++; }
        public static int Run(string dir)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Settings.DefaultPath)); App.Hidden = Plain; new Settings { Character = "rera", Thai = false, Size = Plain ? 48 : 88, Shading = !Plain, FanPointer = PointerStyle.Pencil }.Save(Settings.DefaultPath); int code = 1; Say("setting up");
            using (var studio = new Studio(Body.FromResource())) { Say("graphics: " + Marshal.PtrToStringUTF8(GL.glGetString(0x1F01)) + ", " + Marshal.PtrToStringUTF8(GL.glGetString(0x1F02))); var m = new Motion(Body.FromResource()); m.Preview(.05, "idle", 0, 0, 0); foreach (bool shading in Plain ? new[] { false } : new[] { false, true }) for (int i = 0; i < 3; i++) { studio.Draw(m, new Settings().ActiveCoat, 150, 0, 0, false, shading); Say("a picture, shading " + shading); } }
            var b = Program.Build().AfterSetup(delegate { DispatcherTimer.RunOnce(async delegate { try { await Script(dir); } catch (Exception e) { Check(false, e.ToString()); } Console.WriteLine(failed + " failed"); code = failed == 0 ? 0 : 1; ((Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)Application.Current.ApplicationLifetime).Shutdown(code); }, TimeSpan.FromSeconds(3)); });
            b.StartWithClassicDesktopLifetime(new string[0], ShutdownMode.OnExplicitShutdown); return code;
        }
        static async Task Script(string dir)
        {
            Say("running"); var app = (App)Application.Current; var o = app.Overlay; Func<string, Task> shot = n => Tool("/usr/sbin/screencapture", "-x", "-C", Path.Combine(dir, n + ".png")); Action sync = delegate { app.Overlay.Apply(app.Settings); if (app.Main != null) app.Main.Sync(); };
            foreach (var x in Mac.Screens()) Console.WriteLine("  screen " + x.Id + ": " + x.All.X + "," + x.All.Y + " " + x.All.W + "x" + x.All.H + " work " + x.Work.X + "," + x.Work.Y + " " + x.Work.W + "x" + x.Work.H + " scale " + x.Scale + " notch " + x.Notch);
            if (!Plain) Check(app.Main != null && app.Main.IsVisible, "the settings window is open"); Check(o.Error == null, "no trouble so far: " + o.Error); int n = o.Pictures; await Task.Delay(3000); Console.WriteLine("  " + Mac.Beat.Cost * 1000 + " ms for a picture"); Console.WriteLine("  " + (o.Pictures - n) / 3.0 + " pictures a second, in step with the monitor: " + o.InStep); Check(o.Pictures - n > (Plain ? 0 : 30), "it keeps drawing"); await shot("1-start");
            if (!Plain) foreach (var tab in new[] { "TabLook", "TabHow", "TabText", "TabPose" }) { app.Main.Open(tab); await Task.Delay(700); await shot("2-" + tab); } if (!Plain) app.Main.Open("TabCat");

            await Glide(250, 350, 1); for (int i = 0; i < Wait && Near(o) > 1.6; i++) await Task.Delay(100); Check(Near(o) < 1.6, "she follows the pointer, " + Near(o).ToString("0.0") + " of her heights away"); await shot("3-follows");
            var from = o.Brain.X; var g = Glide(900, 300, 1); await Task.Delay(500); await shot("4-on-the-broom"); await g; await Task.Delay(1500); for (int i = 0; i < Wait && Near(o) > 2; i++) await Task.Delay(100); Check(o.Brain.X > from + 300 && Near(o) < 2, "and again across the screen, " + Near(o).ToString("0.0"));

            Console.WriteLine("  pointer: possible " + Pointer.Possible + ", style " + Pointer.Style + ", trouble " + Pointer.Trouble); Check(Pointer.Style == PointerStyle.Pencil, "Rera brings the pencil"); await Tool("/usr/sbin/screencapture", "-x", "-C", "-R", "800,200,240,200", Path.Combine(dir, "5-pencil.png"));
            app.Settings.Character = "ciko"; app.Settings.Pointing = PointerStyle.Normal; sync(); await Task.Delay(800); Check(Pointer.Style == PointerStyle.Normal, "the normal pointer is back with Ciko"); Mouse(5, 902, 302); await Task.Delay(300); await Tool("/usr/sbin/screencapture", "-x", "-C", "-R", "800,200,240,200", Path.Combine(dir, "6-normal.png"));
            app.Settings.Pointing = PointerStyle.Laser; sync(); await Task.Delay(800); await Tool("/usr/sbin/screencapture", "-x", "-C", "-R", "800,200,240,200", Path.Combine(dir, "7-laser.png")); app.Settings.Pointing = PointerStyle.Normal; sync();

            uint l = Mac.Count(Mac.LeftDown), k = Mac.Count(Mac.KeyDown); await Glide(905, 640, .3); await Task.Delay(2500); Mouse(3, 905, 640); await Task.Delay(60); Mouse(4, 905, 640); bool tap = false; for (int i = 0; i < 25; i++) { tap |= o.Brain.Name == "tap_r"; await Task.Delay(40); } Check(tap, "a right click near her makes her tap");
            bool rolled = false; for (int i = 0; i < (Plain ? 150 : 25) && !rolled; i++) { Mouse(5, 905 + i % 2, 640); if (i % 5 == 0) Post(CGEventCreateScrollWheelEvent2(IntPtr.Zero, 1, 1, 3, 0, 0)); rolled |= o.Brain.Name == "roll"; await Task.Delay(60); } Check(rolled, "scrolling near her makes her roll");
            Key(46, 0); await Task.Delay(200); Check(Mac.Count(Mac.KeyDown) != k, "typing is noticed"); Check(o.HotKey, "the hotkey is ours"); Key(46, 0x40000 | 0x80000); await Task.Delay(600); Check(!app.Settings.Enabled, "Ctrl+Option+M hides her"); await shot("8-hidden"); Key(46, 0x40000 | 0x80000); await Task.Delay(600); Check(app.Settings.Enabled, "and brings her back"); app.Settings.Enabled = true; sync();

            o.Ask("Yarn"); await Task.Delay(1800); var toy = o.Brain.Toy; Check(toy != null, "the yarn ball comes"); if (toy != null) { await Glide(toy.X, toy.Y - 12, .2); for (int i = 0; i < 40 && o.Brain.Toy == toy && !toy.Held; i++) { Mouse(5, toy.X, toy.Y - 12); await Task.Delay(40); Mouse(1, toy.X, toy.Y - 12); await Task.Delay(60); if (!toy.Held) Mouse(2, toy.X, toy.Y - 12); } Check(toy.Held, "it can be picked up"); await Glide(700, 400, .5, 6); await shot("9-yarn"); Mouse(2, 700, 400); await Task.Delay(300); Check(!toy.Held, "and let go"); }
            o.Ask("meow"); bool heard = false; for (int i = 0; i < 40; i++) { heard |= Speaker.Playing; await Task.Delay(50); } Check(heard, "she meows"); double loud = Mac.Loudness(); await Tool("/usr/bin/osascript", "-e", "set volume output volume 30"); await Task.Delay(200); Console.WriteLine("  loudness " + loud + " -> " + Mac.Loudness());

            if (!Plain) app.Main.Hide(); var note = Path.Combine(dir, "note.txt"); var words = ""; for (int i = 0; i < 60; i++) words += "The quick brown fox jumps over the lazy dog and sits down to read a long book about cats. "; File.WriteAllText(note, words); await Tool("/usr/bin/open", "-a", "TextEdit", note); await Task.Delay(5000);
            Console.WriteLine("  may look at the screen: " + Mac.MayLook); app.Settings.FadeOnText = true; sync(); await Task.Delay(4000); var map = o.Text; Console.WriteLine("  cells with text: " + (map == null ? -1 : map.Count(-1e6, -1e6, 1e6, 1e6)) + ", solid " + o.Solid + ", " + o.TextError); await shot("10-text");
            if (map != null && Mac.MayLook) { var at = map.Middle(0, 100, 2000, 1000); Check(at != null, "text is found"); if (at != null) { await Glide(at[0], at[1], .5); await Task.Delay(1800); Check(o.Solid < .5, "she turns see-through on it, " + o.Solid); await shot("11-see-through"); } } app.Settings.FadeOnText = false; sync();
            await Tool("/usr/bin/osascript", "-e", "tell application \"System Events\" to tell process \"TextEdit\" to set value of attribute \"AXFullScreen\" of window 1 to true"); await Task.Delay(3500); await shot("12-full-screen"); Console.WriteLine("  full screen noticed: " + Mac.Fullscreen(Mac.Screens())); await Tool("/usr/bin/pkill", "TextEdit"); await Task.Delay(1500); Check(!Mac.Fullscreen(Mac.Screens()), "and not when nothing is");
            Check(o.Error == null, "no trouble at the end: " + o.Error);
        }
    }
}
