using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Forms = System.Windows.Forms;

namespace MeowCursor
{
    /// <summary>LiveCheck.exe OUTDIR [short] - runs the real app over a blank window of its own and drives the real mouse for about 25 seconds (short: only shaking and chasing, 12 seconds).</summary>
    static class LiveCheck
    {
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, int d, IntPtr e);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
        [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int w, int h, int s, IntPtr b, int f);

        [StructLayout(LayoutKind.Sequential)] struct LASTINPUT { public int Size; public uint Tick; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUT i);
        /// <summary>Time of the last real input. Moving the pointer from code does not count, so this shows whether a person touched anything.</summary>
        static uint Touched() { var i = new LASTINPUT { Size = 8 }; GetLastInputInfo(ref i); return i.Tick; }
        static void Quiet()
        {
            var w = Stopwatch.StartNew(); while ((uint)Environment.TickCount - Touched() < 2500 && w.ElapsedMilliseconds < 30000) Pump(50);
            if ((uint)Environment.TickCount - Touched() < 2500) throw new InvalidOperationException("Somebody is using the mouse or keyboard; try again when the computer is free.");
        }

        static Forms.Form pad; static int clicks, wheels; static string dir; static int bad; static Rectangle area;
        static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) bad++; }
        static void Pump(int ms) { var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { Forms.Application.DoEvents(); Thread.Sleep(3); } }
        static void Glide(int x, int y, int ms) { var a = Forms.Cursor.Position; var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { double t = w.ElapsedMilliseconds / (double)ms; SetCursorPos((int)(a.X + (x - a.X) * t), (int)(a.Y + (y - a.Y) * t)); Pump(4); } SetCursorPos(x, y); }
        /// <summary>Only ever photographs the blank test window; if anything else covers it, no picture is taken.</summary>
        static void Shot(string n)
        {
            for (int y = 5; y < area.Height; y += 30) for (int x = 5; x < area.Width; x += 30) if (!Over(new Point(area.X + x, area.Y + y))) { Console.WriteLine("      no picture " + n + ": another window is in front"); return; }
            using (var b = new Bitmap(area.Width, area.Height)) using (var g = Graphics.FromImage(b)) { g.CopyFromScreen(area.Location, Point.Empty, area.Size); b.Save(Path.Combine(dir, n + ".png"), ImageFormat.Png); }
        }
        static int Red()
        {
            var ci = new CURSORINFO { cbSize = Marshal.SizeOf(typeof(CURSORINFO)) }; Native.GetCursorInfo(ref ci); int n = 0;
            using (var b = new Bitmap(64, 64)) { using (var g = Graphics.FromImage(b)) { g.Clear(Color.White); var dc = g.GetHdc(); DrawIconEx(dc, 0, 0, ci.hCursor, 0, 0, 0, IntPtr.Zero, 3); g.ReleaseHdc(dc); } for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { var c = b.GetPixel(x, y); if (c.R > 200 && c.G < 80 && c.B < 90) n++; } }
            return n;
        }
        static bool Over(Point p) { return GetAncestor(WindowFromPoint(new POINT(p.X, p.Y)), 2) == pad.Handle; }
        static Process Launch(bool laser) { var s = new Settings { Toys = false, Sound = false, Laser = laser, HideFullscreen = false }; s.Save(Settings.DefaultPath); return Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Cu-Cu-Cute-Cursor.exe"), "--tray"); }
        static RECT Cat() { RECT r; Native.GetWindowRect(FindWindow("MeowCursorCat", "Cu-Cu-Cute-Cursor"), out r); return r; }

        static int CharacterDesktop(string output, bool slash, bool shin)
        {
            Directory.CreateDirectory(output);
            var screen = Forms.Screen.PrimaryScreen.WorkingArea;
            if (screen.Width < 970 || screen.Height < 500) return 2;
            var cast = Body.LoadCast();
            var overlay = new Overlay(cast, new Settings { Character=shin ? "shin" : "usagiGreen", Size=174, Laser=false, Sound=false, Toys=false, HideFullscreen=false });

            area = new Rectangle(screen.X+(screen.Width-960)/2,screen.Y+(screen.Height-480)/2,960,480);
            pad = new Forms.Form { FormBorderStyle=Forms.FormBorderStyle.None, StartPosition=Forms.FormStartPosition.Manual,
                Bounds=area, TopMost=true, BackColor=Color.FromArgb(202,222,219), ShowInTaskbar=false };
            var target = new Point(area.Left+170,area.Top+305);
            overlay.ProbeTarget = delegate { lock(pad) return new POINT(target.X,target.Y); };
            var shots=new List<Bitmap>();
            try
            {
                pad.Show(); pad.Activate(); Pump(120);

                overlay.Start(); Pump(900);
                var watch=Stopwatch.StartNew();
                for (int i=0;i<150;i++)
                {
                    while(watch.ElapsedMilliseconds < i*40) Pump(2);

                    if(!Over(new Point(area.Left+10,area.Top+10))) return 4;
                    int x=i<65 ? 170+i*8 : i<84 ? 690+(i-65)*7 : i<100 ? 823-(i-84)*43 : i<120 ? 135+(i-100)*34 : 815-(i-120)*18;
                    int y=305+(int)(45*Math.Sin(i*.08));
                    if(shin && i>=97)
                    {
                        x=668; y=372;
                        if(i==99) overlay.Ask("victory");
                    }
                    if(slash)
                    {
                        x=i<50 ? 460 : i<100 ? 655 : 342;
                        y=389;
                        if(i%50==22) Interlocked.Exchange(ref overlay.ProbeClick,1);
                    }
                    lock(pad) target=new Point(area.Left+x,area.Top+y);
                    for(int v=12;v<480;v+=36) for(int u=12;u<960;u+=36)
                        if(!Over(new Point(area.Left+u,area.Top+v))) return 4;
                    var shot=new Bitmap(960,480);
                    shots.Add(shot);
                    using(var g=Graphics.FromImage(shot))
                    {
                        g.CopyFromScreen(area.Location,Point.Empty,area.Size);
                        g.FillEllipse(Brushes.Coral,x-5,y-5,10,10);
                        if(slash && i%50>=22 && i%50<28) g.DrawEllipse(Pens.Coral,x-12,y-12,24,24);
                    }
                    if(i%10==0) Console.WriteLine("{0} {1} x={2:F0} y={3:F0}",i,overlay.Brain.Name,overlay.Brain.X-area.Left,overlay.Brain.Y-area.Top);
                }
                Console.WriteLine("elapsed={0} ms, pictures={1}, error={2}",watch.ElapsedMilliseconds,overlay.Pictures,overlay.Error);
            }
            finally
            {
                overlay.Stop(); pad.Close();

            }
            for(int i=0;i<shots.Count;i++) using(shots[i]) shots[i].Save(Path.Combine(output,"d"+i.ToString("D3")+".png"),ImageFormat.Png);
            return 0;
        }

        [STAThread]
        static int Main(string[] a)
        {
            if (a[0] == "green" || a[0] == "shin") return CharacterDesktop(a[1],a.Length>2 && a[2]=="slash",a[0]=="shin");
            if (a[0] == "windows") return Windows();
            if (a[0] == "text") return OffText(a[1], a.Length > 2 ? a[2] : Settings.DefaultCharacter, a.Length > 3 && a[3] == "fade");
            dir = a[0]; Directory.CreateDirectory(dir); string keep = File.Exists(Settings.DefaultPath) ? File.ReadAllText(Settings.DefaultPath) : null; var home = Forms.Cursor.Position; Process app = null;
            if (Process.GetProcessesByName("Cu-Cu-Cute-Cursor").Length > 0) { Console.WriteLine("Close Cu-Cu-Cute-Cursor first."); return 2; }
            var scr = Forms.Screen.PrimaryScreen.WorkingArea; area = new Rectangle(scr.X + scr.Width / 2 - 450, scr.Y + scr.Height / 2 - 260, 900, 520);
            pad = new Forms.Form { Text = "Cu-Cu-Cute-Cursor test pad", FormBorderStyle = Forms.FormBorderStyle.None, StartPosition = Forms.FormStartPosition.Manual, Bounds = area, TopMost = true, BackColor = Color.FromArgb(217, 226, 220), ShowInTaskbar = false };
            pad.MouseDown += delegate { clicks++; }; pad.MouseWheel += delegate { wheels++; };
            try
            {
                Quiet(); bool full = a.Length < 2; pad.Show(); pad.Activate(); int cx = area.X + 250, cy = area.Y + 200; SetCursorPos(cx, cy); Pump(300); Check(Red() == 0, "normal pointer before start");
                app = Launch(true); Pump(2200); var r = Cat();
                Check(r.R > r.L, "the cat window exists"); Check(Red() > 20, "laser dot is on (" + Red() + " red px)"); Shot("1-idle");
                if (full) {
                Glide(cx + 330, cy + 10, 1500); Shot("2-walk"); Glide(cx, cy, 260); Shot("3-run"); Pump(500);
                var body = new Point((Cat().L + Cat().R) / 2, Cat().T + (int)((Cat().B - Cat().T) * .60)); Check(Over(body), "the window under the cat's body gets the mouse");
                SetCursorPos(body.X, body.Y); Pump(120); int c0 = clicks; mouse_event(2, 0, 0, 0, IntPtr.Zero); mouse_event(4, 0, 0, 0, IntPtr.Zero); Pump(230); Shot("4-click"); Check(clicks == c0 + 1, "a click goes through"); Pump(500);
                mouse_event(8, 0, 0, 0, IntPtr.Zero); mouse_event(16, 0, 0, 0, IntPtr.Zero); Pump(200); Shot("5-right-click"); Pump(500);
                for (int i = 0; i < 8; i++) { mouse_event(0x800, 0, 0, -120, IntPtr.Zero); Pump(50); } Shot("6-scroll"); Check(wheels > 0, "scrolling goes through"); Pump(600);
                }
                Pump(400); uint seen = Touched(); var h = Forms.Cursor.Position; var sw = Stopwatch.StartNew(); while (sw.ElapsedMilliseconds < 1300) { SetCursorPos(h.X + (int)(35 * Math.Sin(sw.ElapsedMilliseconds / 1000.0 * 3.5 * 2 * Math.PI)), h.Y); Pump(8); } Pump(150); Shot("7-purr");
                Console.WriteLine("      hands off while shaking: " + (seen == Touched())); Pump(2300);
                if (full) {
                app.Refresh(); var t0 = app.TotalProcessorTime; var w = Stopwatch.StartNew(); Glide(cx, cy, 1200); Glide(cx + 300, cy + 40, 1200); app.Refresh(); double busy = (app.TotalProcessorTime - t0).TotalMilliseconds / w.ElapsedMilliseconds * 100;
                app.Refresh(); t0 = app.TotalProcessorTime; w.Restart(); Pump(2500); app.Refresh(); double rest = (app.TotalProcessorTime - t0).TotalMilliseconds / w.ElapsedMilliseconds * 100;
                Check(busy < 60, "one-core load: moving " + busy.ToString("0") + "%, resting " + rest.ToString("0") + "%, memory " + app.WorkingSet64 / (1 << 20) + " MB");
                }
                app.Kill(); app.WaitForExit(); Pump(900); SetCursorPos(cx + 1, cy); Pump(100); Check(Red() == 0, "pointer comes back even when the app is killed");

                SetCursorPos(cx - 100, cy); app = Launch(false); Pump(2000); Check(Red() == 0, "normal pointer mode keeps the arrow"); Quiet(); seen = Touched(); double x0 = Cat().L; SetCursorPos(cx + 420, cy + 90); Pump(240); Shot("8-chase"); double x1 = Cat().L; Pump(1800); Shot("9-arrived"); double x2 = Cat().L;
                bool alone = seen == Touched() && Forms.Cursor.Position.X == cx + 420; Console.WriteLine("      hands off while chasing: " + alone);
                Check(x1 > x0 + 10 && x1 < x2 - 10, "chasing: starts, travels, arrives (" + x0 + ", " + x1 + ", " + x2 + ")");
            }
            catch (InvalidOperationException e) { Console.WriteLine(e.Message); bad++; }
            finally
            {
                if (app != null && !app.HasExited) { app.Kill(); app.WaitForExit(); }
                Thread.Sleep(500); Pointer.Restore(); SetCursorPos(home.X, home.Y); pad.Close();
                if (keep != null) File.WriteAllText(Settings.DefaultPath, keep); else File.Delete(Settings.DefaultPath);
            }
            Console.WriteLine(bad == 0 ? "ALL GOOD" : bad + " PROBLEMS"); return bad;
        }
        /// <summary>LiveCheck.exe windows - puts a cat and each toy on the real desktop without touching the mouse, and asks Windows who would get a click there.</summary>
        static int Windows()
        {
            var o = new Overlay(Body.FromResource(), new Settings { Laser = false, HideFullscreen = false, Sound = false, Toys = false }); o.Start(); Pump(1500);
            Check(o.Error == null && Native.IsWindowVisible(o.CatWindow), "the cat is on the desktop " + o.Error); Check(!Native.IsWindowVisible(o.ToyWindow), "no toy yet"); var fg = Native.GetForegroundWindow();
            foreach (var t in MainWindow.ToyList)
            {
                o.Ask(t[0]); var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 6000 && !(o.Brain.Toy != null && o.Brain.Toy.Kind.ToString() == t[0] && o.Brain.Toy.Pop >= 1)) Pump(20); Pump(60);
                var b = o.Brain.Toy; int lift = (int)(.16 * 128 * 88 * Native.GetDpiForSystem() / 96 / 150); IntPtr toy = WindowFromPoint(new POINT((int)b.X, (int)b.Y - lift)), cat = WindowFromPoint(new POINT((int)o.Brain.X, (int)o.Brain.Y - 30));
                Check(Native.IsWindowVisible(o.ToyWindow), t[0] + " is on the desktop"); Check(t[0] == "Yarn" ? toy == o.ToyWindow : toy != o.ToyWindow && toy != o.CatWindow, t[0] + (t[0] == "Yarn" ? " can be picked up" : " lets clicks through")); Check(cat != o.CatWindow, "so does the cat");
            }
            var me = Process.GetCurrentProcess(); me.Refresh(); var t0 = me.TotalProcessorTime; int n0 = o.Pictures; var c = Stopwatch.StartNew(); Pump(5000); double rate = (o.Pictures - n0) / c.Elapsed.TotalSeconds; Check(rate > 50, "pictures a second on the desktop: " + rate.ToString("0")); me.Refresh(); Check(true, "one-core load with a toy out: " + ((me.TotalProcessorTime - t0).TotalMilliseconds / c.ElapsedMilliseconds * 100).ToString("0") + "%, memory " + me.WorkingSet64 / (1 << 20) + " MB");
            Check(o.Error == null, "no errors " + o.Error); o.Stop(); Pump(300); Console.WriteLine(bad == 0 ? "ALL GOOD" : bad + " PROBLEMS"); return bad;
        }
        /// <summary>LiveCheck.exe text OUTDIR [character] [fade] - fills the screen with a blank page, then with a page of text, and checks that she notices it and jumps clear.</summary>
        static int OffText(string output, string who, bool fade)
        {
            Directory.CreateDirectory(output); area = Forms.Screen.PrimaryScreen.WorkingArea; bool written = false; int k = 0; var column = new Rectangle(area.Width / 5, 60, area.Width * 3 / 5, area.Height - 120);
            pad = new Page { FormBorderStyle = Forms.FormBorderStyle.None, StartPosition = Forms.FormStartPosition.Manual, Bounds = area, TopMost = true, BackColor = Color.White, ShowInTaskbar = false };
            pad.Paint += delegate(object o, Forms.PaintEventArgs e)
            {
                if (!written) return; using (var font = new Font(FontFamily.GenericSansSerif, 15, GraphicsUnit.Pixel)) for (int y = column.Top; y < column.Bottom; y += 23)
                    e.Graphics.DrawString("Once upon a time there was a small companion who lived on a desktop and never, ever wanted to stand in the way of a good story. It went on for many pages and nobody minded at all.", font, Brushes.Black, new RectangleF(column.X, y, column.Width, 22), new StringFormat(StringFormatFlags.NoWrap));
            };
            var spot = new POINT(area.X + area.Width / 2, area.Y + area.Height / 2); var overlay = new Overlay(Body.LoadCast(), new Settings { Character = who, JumpOffText = !fade, FadeOnText = fade, Laser = false, Sound = false, Toys = false, HideFullscreen = false }) { ProbeTarget = delegate { return spot; } };
            var b = overlay.Brain; Action<string> shot = delegate(string n) { using (var p = new Bitmap(480, 360)) using (var g = Graphics.FromImage(p)) { g.CopyFromScreen((int)b.X - 240, (int)b.Y - 230, 0, 0, p.Size); p.Save(Path.Combine(output, n + (k++).ToString("D3") + ".png"), ImageFormat.Png); } };
            try
            {
                pad.Show(); pad.Activate(); Pump(400); overlay.Start(); int fuss = 0; for (int i = 0; i < 160; i++) { Pump(50); if (b.Doing == "notice" && fuss++ == 0) { shot("fuss"); Console.WriteLine("      " + overlay.TextCells() + " cells at " + (int)b.X + ", " + (int)b.Y); } }
                Check(fuss == 0, "stays calm on an empty page (" + fuss + ")"); Check(overlay.TextCells() == 0, "nothing on it is taken for text, her own outline included (" + overlay.TextCells() + " cells)");
                for (int round = 0; round < 2; round++)
                {
                    written = false; pad.Refresh(); Pump(6500); Func<bool> inside = delegate { return b.Doing != "notice" && b.X > area.X + column.X + 150 && b.X < area.X + column.Right - 150 && b.Doing != "wander" && b.Doing != "zoomies"; };
                    for (int tries = 0; tries < 8 && !inside(); tries++) { for (int i = 0; i < 25; i++) { spot.X = area.X + area.Width / 2 + i * 8 - 100; spot.Y = area.Y + area.Height / 2; Pump(20); } Pump(1200); }
                    written = true; pad.Refresh();
                    if (fade) { Check(overlay.Solid == 1, "round " + round + ": solid on an empty page"); Pump(2000); Check(Math.Abs(overlay.Solid - .35) < .01 && b.Doing != "notice", "round " + round + ": see-through on text, " + overlay.Solid + " " + b.Doing); shot("fade"); continue; } var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 6000 && b.Doing != "notice") Pump(5); Check(b.Doing == "notice", "round " + round + ": notices the text after " + w.ElapsedMilliseconds + " ms, " + b.Doing + ", " + overlay.TextCells() + " cells");
                    while (w.ElapsedMilliseconds < 12000 && b.Doing == "notice") { shot("jump" + round + "-"); Pump(60); }
                    Pump(1500); double u = b.X - area.X; Check(u < column.X || u > column.Right || b.Y - area.Y < column.Top + 20 || b.Y - area.Y > column.Bottom + 60, "round " + round + ": stands clear of it at " + (int)u + ", " + (int)(b.Y - area.Y)); shot("clear" + round + "-");
                }
                double sum = 0, most = 0; for (int i = 0; i < 40; i++) { Pump(100); sum += overlay.TextCost; most = Math.Max(most, overlay.TextCost); } Console.WriteLine("      one glance at the screen costs {0:0.0} ms, {1:0.0} ms at most", sum / 40, most); Check(overlay.Error == null && overlay.TextError == null, "no errors " + overlay.Error + overlay.TextError);
            }
            finally { overlay.Stop(); pad.Close(); }
            Console.WriteLine(bad == 0 ? "ALL GOOD" : bad + " PROBLEMS"); return bad;
        }
        sealed class Page : Forms.Form { public Page() { DoubleBuffered = true; } }
        static double Dpi() { uint x, y; Native.GetDpiForMonitor(Native.MonitorFromPoint(new POINT(area.X + 9, area.Y + 9), 2), 0, out x, out y); return x / 96.0; }
    }
}
