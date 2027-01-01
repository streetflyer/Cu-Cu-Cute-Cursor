using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("Cu-Cu-Cute-Cursor")]
[assembly: AssemblyProduct("Cu-Cu-Cute-Cursor")]
[assembly: AssemblyDescription("Little desktop companions with minds of their own that chase your mouse pointer")]
[assembly: AssemblyVersion("2.3.0.0")]
[assembly: AssemblyFileVersion("2.3.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace MeowCursor
{
    static class Program
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "Cu-Cu-Cute-Cursor", OldRunName = "TheThingCursor";
        static Settings settings; static Overlay overlay; static MainWindow window; static Forms.NotifyIcon tray; static Dictionary<string, Body> cast; static string path;

        [STAThread]
        static int Main(string[] args)
        {
            int pid;
            if (args.Length == 2 && args[0] == "--guard" && int.TryParse(args[1], out pid)) { Pointer.Guard(pid); return 0; }
            if (args.Length == 1 && args[0] == "--restore-pointer") { Pointer.Restore(); return 0; }

            bool first; bool hidden = Array.IndexOf(args, "--tray") >= 0;
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Cu-Cu-Cute-Cursor.Show"))
            using (var one = new Mutex(true, @"Local\Cu-Cu-Cute-Cursor.One", out first))
            {
                if (!first) { show.Set(); return 0; }                // already running: ask it to open its window
                Mutex old;                                           // two copies would fight over the pointer
                if (Mutex.TryOpenExisting(@"Local\TheThingCursor.One", out old))
                {
                    old.Dispose();
                    MessageBox.Show(Settings.Load(Settings.DefaultPath).L("แอปเวอร์ชันเก่า (The Thing Cursor) ยังเปิดอยู่ คลิกขวาที่ไอคอนข้างนาฬิกาแล้วเลือกปิดโปรแกรม จากนั้นเปิดแอปนี้อีกครั้ง", "The older version of this app (The Thing Cursor) is still running. Right-click its icon by the clock, choose Quit, then open this app again."), "Cu-Cu-Cute-Cursor"); return 0;
                }
                MoveAutoStart();
                Pointer.Restore();                                   // in case an earlier run was cut short
                path = Settings.DefaultPath; bool fresh = !File.Exists(path);
                settings = Settings.Load(path); cast = Body.LoadCast();
                try { new Studio(cast[Settings.DefaultCharacter]).Dispose(); }
                catch (NotSupportedException e) { MessageBox.Show(settings.L("โปรแกรมต้องใช้การ์ดจอที่รองรับ OpenGL 3.3 ลองอัปเดตไดรเวอร์การ์ดจอแล้วเปิดใหม่", "Cu-Cu-Cute-Cursor needs a graphics card with OpenGL 3.3. Try updating the graphics driver.") + "\n\n" + e.Message, "Cu-Cu-Cute-Cursor"); return 1; }
                overlay = new Overlay(cast, settings);
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                AppDomain.CurrentDomain.UnhandledException += delegate { Pointer.Restore(); };
                app.SessionEnding += delegate { quitting = true; overlay.Stop(); };
                overlay.ToggleRequested += delegate { app.Dispatcher.BeginInvoke(new Action(delegate { settings.Enabled = !settings.Enabled; Changed(); if (window != null) window.Sync(); })); };
                ThreadPool.RegisterWaitForSingleObject(show, delegate { app.Dispatcher.BeginInvoke(new Action(Show)); }, null, -1, false);
                var cycler = new Cycler(); var ticked = System.Diagnostics.Stopwatch.StartNew(); var turns = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(1) };
                turns.Tick += delegate { double sec = ticked.Elapsed.TotalSeconds; ticked.Restart(); if (!cycler.Tick(settings, sec, window != null && window.Dressing)) return; Changed(); if (window != null) window.Sync(); };
                Tray(app); overlay.Start(); turns.Start();
                if (!hidden || fresh) Show();
                app.Run();
                overlay.Stop(); tray.Dispose(); settings.Save(path);
                GC.KeepAlive(one);
            }
            return 0;
        }

        static void Changed() { overlay.Apply(settings); settings.Save(path); }
        static void Show()
        {
            if (window == null)
            {
                window = new MainWindow(settings, cast, Changed, overlay.Ask);
                window.Window.Closing += delegate(object o, System.ComponentModel.CancelEventArgs e)
                {
                    if (quitting) return;
                    e.Cancel = true; window.Window.Hide();
                    if (!told) { told = true; tray.ShowBalloonTip(4000, "Cu-Cu-Cute-Cursor", settings.L("ตัวละครยังอยู่ คลิกไอคอนข้างนาฬิกาเพื่อตั้งค่าหรือปิด", "Your companion is still here. Click the icon by the clock to change or quit."), Forms.ToolTipIcon.None); }
                };
            }
            window.Sync(); window.Window.Show(); if (window.Window.WindowState == WindowState.Minimized) window.Window.WindowState = WindowState.Normal; window.Window.Activate();
        }
        static bool told, quitting;

        static void Tray(Application app)
        {
            using (var s = typeof(Program).Assembly.GetManifestResourceStream("app.ico")) tray = new Forms.NotifyIcon { Text = "Cu-Cu-Cute-Cursor", Icon = new System.Drawing.Icon(s, Forms.SystemInformation.SmallIconSize), Visible = true };
            var menu = new Forms.ContextMenuStrip(); tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object o, Forms.MouseEventArgs e) { if (e.Button == Forms.MouseButtons.Left) Show(); };
            menu.Opening += delegate(object o, System.ComponentModel.CancelEventArgs e)
            {
                e.Cancel = false; menu.Items.Clear();
                Item(menu.Items, settings.L("ตั้งค่า…", "Settings…"), false, Show);
                Item(menu.Items, Settings.IsPublic ? settings.L("แสดงตัวละคร", "Show companion") : settings.L("แสดงแมว", "Show the cat"), settings.Enabled, delegate { settings.Enabled = !settings.Enabled; });
                menu.Items.Add(new Forms.ToolStripSeparator());
                var toys = new Forms.ToolStripMenuItem(settings.L("ให้ของเล่น", "Give her a toy")); menu.Items.Add(toys);
                foreach (var t in MainWindow.ToyList) { var name = t[0]; Item(toys.DropDownItems, settings.L(t[1], t[2]), false, delegate { overlay.Ask(name); }); }
                if (settings.Character=="pikachu")
                {
                    Item(menu.Items,settings.L("ปิก๊ะ ปิก๊ะ","Pika steps"),false,delegate { overlay.Ask("pikadance"); });
                    Item(menu.Items,settings.L("เต้นโปเกบอล","Poké Ball dance"),false,delegate { overlay.Ask("pokeball"); });
                }
                if (settings.Character=="momonga")
                {
                    Item(menu.Items,settings.L("ส่ายก้น อิยะ ยาดะ ยาดะ","Iya yada yada"),false,delegate { overlay.Ask("iyada"); });
                    Item(menu.Items,settings.L("ตกใจ","Startled"),false,delegate { overlay.Ask("startle"); });
                    Item(menu.Items,settings.L("ร้องไห้","Cry"),false,delegate { overlay.Ask("cry"); });
                    Item(menu.Items,settings.L("ชูสองนิ้ว","Peace signs"),false,delegate { overlay.Ask("please"); });
                }
                if (settings.Character=="usagiGreen")
                    Item(menu.Items,settings.L("ดาร์กลิงก์","Dark Link"),settings.DarkLink,delegate { settings.DarkLink=!settings.DarkLink; });
                if (settings.Character=="shin")
                {
                    Item(menu.Items,settings.L("โบกมือ","Wave"),false,delegate { overlay.Ask("wave"); });
                    Item(menu.Items,settings.L("ชูสองนิ้ว","Double peace"),false,delegate { overlay.Ask("victory"); });
                    Item(menu.Items,settings.L("ท่าฮีโร่","Hero pose"),false,delegate { overlay.Ask("hero"); });
                    Item(menu.Items,settings.L("เต้นส่ายก้น","Hip dance"),false,delegate { overlay.Ask("hipdance"); });
                    Item(menu.Items,settings.L("เต้นโยก","Side step"),false,delegate { overlay.Ask("groove"); });
                }
                if (settings.Character=="ciko")
                {
                    Item(menu.Items,settings.L("โบกมือ","Wave"),false,delegate { overlay.Ask("wave"); });
                    Item(menu.Items,settings.L("ชูสองแขน","Cheer"),false,delegate { overlay.Ask("cheer"); });
                }
                if (settings.Character=="iora")
                {
                    Item(menu.Items,settings.L("โบกมือ","Wave"),false,delegate { overlay.Ask("wave"); });
                    Item(menu.Items,settings.L("ชูสองแขน","Cheer"),false,delegate { overlay.Ask("cheer"); });
                    Item(menu.Items,settings.L("หัวเราะคิกคัก","Giggle"),false,delegate { overlay.Ask("giggle"); });
                    Item(menu.Items,settings.L("ทำหน้าทะเล้น","Silly face"),false,delegate { overlay.Ask("silly"); });
                    Item(menu.Items,settings.L("คิดออกแล้ว","Idea"),false,delegate { overlay.Ask("idea"); });
                    Item(menu.Items,settings.L("เหม็นจัง","Strong smell"),false,delegate { overlay.Ask("smelly"); });
                    Item(menu.Items,settings.L("กลัวความมืด","Afraid of the dark"),false,delegate { overlay.Ask("spooked"); });
                }
                if (settings.Character=="rera")
                {
                    Item(menu.Items,settings.L("ร่ายเวท","Cast a spell"),false,delegate { overlay.Ask("cast"); });
                    Item(menu.Items,settings.L("แปลงร่างเป็นอีกา","Turn into a raven"),false,delegate { overlay.Ask("bird"); });
                    Item(menu.Items,settings.L("วาดรูป","Draw"),false,delegate { overlay.Ask("draw"); });
                    Item(menu.Items,settings.L("งานประดิษฐ์","Craft"),false,delegate { overlay.Ask("craft"); });
                    Item(menu.Items,settings.L("ถักไหมพรม","Knit"),false,delegate { overlay.Ask("knit"); });
                    Item(menu.Items,settings.L("ทำสมุดภาพ","Scrapbook"),false,delegate { overlay.Ask("scrap"); });
                    Item(menu.Items,settings.L("โบกมือ","Wave"),false,delegate { overlay.Ask("wave"); });
                    Item(menu.Items,settings.L("กลัวแมลง","Afraid of bugs"),false,delegate { overlay.Ask("buggy"); });
                }
                if (settings.Character.StartsWith("usagi")) Item(menu.Items, settings.L("เต้นอู้อูนานายะฮ่า!", "U-una-na dance!"), false, delegate { overlay.Ask("dance"); });
                if (settings.Character == "ditto")
                {
                    Item(menu.Items, settings.L("แปลงร่างเลย!", "Transform now!"), false, delegate { overlay.Ask("transform"); });
                    Item(menu.Items, settings.L("กลับเป็นเมตามอน", "Back to Ditto"), false, delegate { overlay.Ask("revert"); });
                }
                Item(menu.Items, settings.L("เปิดเสียง", "Sound"), settings.Sound, delegate { settings.Sound = !settings.Sound; });
                Item(menu.Items, MainWindow.CycleText(settings), settings.Cycle, delegate { settings.Cycle = !settings.Cycle; });
                Item(menu.Items, settings.L("กระโดดหนีตัวหนังสือ", "Jump off text"), settings.JumpOffText, delegate { settings.JumpOffText = !settings.JumpOffText; });
                Item(menu.Items, settings.L("โปร่งใสเมื่อทับตัวหนังสือ", "See-through over text"), settings.FadeOnText, delegate { settings.FadeOnText = !settings.FadeOnText; });
                Item(menu.Items, settings.L("แสงและเงา (ปิดถ้าเครื่องกระตุก)", "Shading (off if PC lags)"), settings.Shading, delegate { settings.Shading = !settings.Shading; });
                menu.Items.Add(new Forms.ToolStripSeparator());
                Item(menu.Items, settings.L("จุดเลเซอร์แดง", "Red laser dot"), settings.Pointing == PointerStyle.Laser, delegate { settings.Pointing = PointerStyle.Laser; });
                Item(menu.Items, settings.L("ดินสอ", "Pencil"), settings.Pointing == PointerStyle.Pencil, delegate { settings.Pointing = PointerStyle.Pencil; });
                Item(menu.Items, settings.L("เมาส์ปกติ", "Normal arrow"), settings.Pointing == PointerStyle.Normal, delegate { settings.Pointing = PointerStyle.Normal; });
                menu.Items.Add(new Forms.ToolStripSeparator());
                var chars = new Forms.ToolStripMenuItem(settings.L("เลือกตัวละคร", "Pick a character")); menu.Items.Add(chars);
                foreach (var ch in CharacterInfo.All)
                {
                    var cid = ch.Id;
                    Item(chars.DropDownItems, settings.L(ch.Th, ch.En), cid == settings.Character, delegate { settings.Character = cid; });
                }
                if (!Settings.IsPublic)
                {
                    var coats = new Forms.ToolStripMenuItem(settings.L("เลือกแมว", "Pick a cat")); menu.Items.Add(coats);
                    foreach (var c in Coat.Presets) { var coat = c; Item(coats.DropDownItems, settings.L(c.Th, c.En), settings.IsCat && c.Id == settings.Coat.Id, delegate { settings.Character = "cat"; settings.Coat = coat.Clone(); }); }
                }
                menu.Items.Add(new Forms.ToolStripSeparator());
                Item(menu.Items, settings.L("ปิดโปรแกรม", "Quit"), false, delegate { quitting = true; app.Shutdown(); });
            };
        }
        public static void OpenUrl(string url)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { }
        }
        static void Item(Forms.ToolStripItemCollection to, string text, bool check, Action act)
        {
            var i = new Forms.ToolStripMenuItem(text) { Checked = check };
            i.Click += delegate { act(); Changed(); if (window != null) window.Sync(); }; to.Add(i);
        }

        /// <summary>Start-with-Windows was saved under the app's earlier name; carry the choice over to this program.</summary>
        static void MoveAutoStart()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (k.GetValue(OldRunName) == null) return;
                k.DeleteValue(OldRunName, false);
            }
            SetAutoStart(true);
        }
        public static bool GetAutoStart() { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null; }
        public static void SetAutoStart(bool on)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                if (on) k.SetValue(RunName, "\"" + Assembly.GetExecutingAssembly().Location + "\" --tray"); else k.DeleteValue(RunName, false);
        }
    }
}
