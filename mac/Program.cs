using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;

namespace MeowCursor
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Glass.Prepare(); int pid;
            if (args.Length == 2 && args[0] == "--guard" && int.TryParse(args[1], out pid)) { Pointer.Guard(pid); return 0; }
#if CHECKS
            if (args.Length > 0 && args[0].StartsWith("check-")) return Checks.Run(args);
#endif
            App.Hidden = Array.IndexOf(args, "--tray") >= 0; return Build().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
        }
        public static AppBuilder Build() { return AppBuilder.Configure<App>().UsePlatformDetect().With(new MacOSPlatformOptions { ShowInDock = false }); }

        public static void OpenUrl(string url) { try { Process.Start(new ProcessStartInfo("/usr/bin/open") { ArgumentList = { url }, UseShellExecute = false }); } catch (Exception) { } }

        // ---------------------------------------------------------------- start at login
        const string Label = "com.github.streetflyer.cu-cu-cute-cursor";
        static string Agent { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", Label + ".plist"); } }
        public static bool GetAutoStart() { return File.Exists(Agent); }
        public static void SetAutoStart(bool on)
        {
            try
            {
                if (!on) { File.Delete(Agent); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(Agent));
                File.WriteAllText(Agent, "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n<plist version=\"1.0\"><dict>\n<key>Label</key><string>" + Label +
                    "</string>\n<key>ProgramArguments</key><array><string>" + SecurityElement.Escape(Environment.ProcessPath) + "</string><string>--tray</string></array>\n<key>RunAtLoad</key><true/>\n<key>ProcessType</key><string>Interactive</string>\n</dict></plist>\n");
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    sealed class App : Application
    {
        public static bool Hidden; Settings settings; Overlay overlay; MainWindow window; TrayIcon tray; Dictionary<string, Body> cast; string path; bool quitting;
        public Overlay Overlay { get { return overlay; } }
        public MainWindow Main { get { return window; } }
        public Settings Settings { get { return settings; } }

        public override void Initialize() { AvaloniaXamlLoader.Load(this); }
        public override void OnFrameworkInitializationCompleted()
        {
            var life = ApplicationLifetime as IClassicDesktopStyleApplicationLifetime; if (life != null) Begin(life); base.OnFrameworkInitializationCompleted();
        }
        void Begin(IClassicDesktopStyleApplicationLifetime life)
        {
            path = Settings.DefaultPath; bool fresh = !File.Exists(path); settings = Settings.Load(path); cast = Body.LoadCast();
            overlay = new Overlay(cast, settings); overlay.ToggleRequested += delegate { settings.Enabled = !settings.Enabled; Changed(); if (window != null) window.Sync(); };
            AppDomain.CurrentDomain.UnhandledException += delegate { Pointer.Restore(); };
            life.Exit += delegate { quitting = true; overlay.Stop(); settings.Save(path); };
            life.ShutdownRequested += delegate { quitting = true; };
            // clicking the program again while it runs opens its window
            var active = TryGetFeature(typeof(IActivatableLifetime)) as IActivatableLifetime; if (active != null) active.Activated += delegate(object o, ActivatedEventArgs e) { if (e.Kind == ActivationKind.Reopen) Show(); };
            using (var i = typeof(App).Assembly.GetManifestResourceStream("icon.png")) tray = new TrayIcon { ToolTipText = "Cu-Cu-Cute-Cursor", Icon = new WindowIcon(i), Menu = new NativeMenu(), IsVisible = true };
            TrayIcon.SetIcons(this, new TrayIcons { tray }); Menu();
            var cycler = new Cycler(); var ticked = Stopwatch.StartNew();
            DispatcherTimer.Run(delegate { double sec = ticked.Elapsed.TotalSeconds; ticked.Restart(); if (!quitting && cycler.Tick(settings, sec, window != null && window.Dressing)) { Changed(); if (window != null) window.Sync(); } return !quitting; }, TimeSpan.FromSeconds(1), DispatcherPriority.Normal);
            Dispatcher.UIThread.Post(delegate { overlay.Start(); if (!Hidden || fresh) Show(); });
        }

        void Changed() { overlay.Apply(settings); settings.Save(path); Menu(); }
        public void Show()
        {
            if (window == null)
            {
                window = new MainWindow(settings, cast, Changed, overlay.Ask);
                window.Closing += delegate(object o, WindowClosingEventArgs e) { if (quitting || e.CloseReason == WindowCloseReason.ApplicationShutdown || e.CloseReason == WindowCloseReason.OSShutdown) return; e.Cancel = true; window.Hide(); };
            }
            window.Sync(); window.Show(); if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal; window.Activate(); if (OperatingSystem.IsMacOS()) Mac.Set(Mac.Send(Mac.Class("NSApplication"), "sharedApplication"), "activateIgnoringOtherApps:", true);
        }

        // ---------------------------------------------------------------- the menu behind the icon
        void Item(NativeMenu to, string text, bool? check, Action act)
        {
            var i = new NativeMenuItem(text); if (check != null) { i.ToggleType = MenuItemToggleType.CheckBox; i.IsChecked = check.Value; }
            i.Click += delegate { act(); if (!quitting) { Changed(); if (window != null) window.Sync(); } }; to.Items.Add(i);
        }
        void Menu()
        {
            var m = tray.Menu; m.Items.Clear(); var s = settings; Action<string, string, string> ask = delegate(string th, string en, string what) { Item(m, s.L(th, en), null, delegate { overlay.Ask(what); }); };
            Item(m, s.L("ตั้งค่า…", "Settings…"), null, Show); Item(m, s.L("แสดงตัวละคร", "Show companion") + "  (⌃⌥M)", s.Enabled, delegate { s.Enabled = !s.Enabled; }); m.Items.Add(new NativeMenuItemSeparator());
            var toys = new NativeMenu(); foreach (var t in MainWindow.ToyList) { var name = t[0]; Item(toys, s.L(t[1], t[2]), null, delegate { overlay.Ask(name); }); } m.Items.Add(new NativeMenuItem(s.L("ให้ของเล่น", "Give a toy")) { Menu = toys });
            foreach (var a in MainWindow.Tricks(s.Character)) ask(a[1], a[2], a[0]);
            if (s.Character == "usagiGreen") Item(m, s.L("ดาร์กลิงก์", "Dark Link"), s.DarkLink, delegate { s.DarkLink = !s.DarkLink; });
            Item(m, s.L("เปิดเสียง", "Sound"), s.Sound, delegate { s.Sound = !s.Sound; });
            Item(m, MainWindow.CycleText(s), s.Cycle, delegate { s.Cycle = !s.Cycle; });
            Item(m, s.L("กระโดดหนีตัวหนังสือ", "Jump off text"), s.JumpOffText, delegate { s.JumpOffText = !s.JumpOffText; MainWindow.AskToLook(s); });
            Item(m, s.L("โปร่งใสเมื่อทับตัวหนังสือ", "See-through over text"), s.FadeOnText, delegate { s.FadeOnText = !s.FadeOnText; MainWindow.AskToLook(s); });
            Item(m, s.L("แสงและเงา (ปิดถ้าเครื่องกระตุก)", "Shading (off if your Mac lags)"), s.Shading, delegate { s.Shading = !s.Shading; }); m.Items.Add(new NativeMenuItemSeparator());
            if (Pointer.Possible)
            {
                Item(m, s.L("จุดเลเซอร์แดง", "Red laser dot"), s.Pointing == PointerStyle.Laser, delegate { s.Pointing = PointerStyle.Laser; }); Item(m, s.L("ดินสอ", "Pencil"), s.Pointing == PointerStyle.Pencil, delegate { s.Pointing = PointerStyle.Pencil; });
                Item(m, s.L("เมาส์ปกติ", "Normal arrow"), s.Pointing == PointerStyle.Normal, delegate { s.Pointing = PointerStyle.Normal; }); m.Items.Add(new NativeMenuItemSeparator());
            }
            var who = new NativeMenu(); foreach (var c in CharacterInfo.All) { var id = c.Id; Item(who, s.L(c.Th, c.En), id == s.Character, delegate { s.Character = id; }); } m.Items.Add(new NativeMenuItem(s.L("เลือกตัวละคร", "Pick a character")) { Menu = who }); m.Items.Add(new NativeMenuItemSeparator());
            Item(m, s.L("ปิดโปรแกรม", "Quit"), null, delegate { quitting = true; ((IClassicDesktopStyleApplicationLifetime)ApplicationLifetime).Shutdown(); });
        }
    }
}
