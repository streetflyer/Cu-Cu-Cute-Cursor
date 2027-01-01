using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Gdi = System.Drawing;

namespace MeowCursor
{
    /// <summary>The settings window on a Mac; it follows src/MainWindow.cs. Every change applies at once; there is no OK button.</summary>
    sealed partial class MainWindow : Window
    {
        static readonly Dictionary<PointerStyle, string> PtrCards = new Dictionary<PointerStyle, string> { { PointerStyle.Laser, "PtrLaser" }, { PointerStyle.Pencil, "PtrPencil" }, { PointerStyle.Normal, "PtrNormal" } };

        readonly Settings s; readonly Dictionary<string, Body> cast; Body body; readonly Motion motion; readonly Studio studio; readonly Action changed; readonly List<Button> toyButtons = new List<Button>();
        readonly Dictionary<string, RadioButton> poseButtons = new Dictionary<string, RadioButton>(); readonly List<RadioButton> compass = new List<RadioButton>(), chars = new List<RadioButton>(); readonly Dictionary<string, CheckBox> dittoChecks = new Dictionary<string, CheckBox>();
        readonly Image cat; WriteableBitmap surface; Gdi.Bitmap canvas; Gdi.Graphics gfx; readonly Action<string> request;
        int priorDir, dir = 7; bool cueWiggle, playing = true, loading = true, scrubbing, dragging, moved, asked; string anim = "sit_loop", dittoPreview = "ditto", tab = "TabCat";         // tab: the open one; while tabs change, two of them are checked for a moment
        double t, clock, speed = 1, petting, poofAt = -9, angle = -Math.PI / 4, aim = -Math.PI / 4, spin, dragAim; TimeSpan last; Point dragFrom;

        readonly Dictionary<string, Control> found = new Dictionary<string, Control>();
        T F<T>(string n) where T : Control { Control c; if (!found.TryGetValue(n, out c)) found[n] = c = this.FindControl<Control>(n); if (c == null) throw new InvalidOperationException("no " + n + " in the window"); return (T)c; }
        ControlTheme Themed(string n) { return (ControlTheme)Resources[n]; }
        IBrush Brush(string n) { return (IBrush)Resources[n]; }
        Body PickBody(string id) { Body b; return cast.TryGetValue(id, out b) ? b : cast[Settings.DefaultCharacter]; }
        /// <summary>The words were written for Windows.</summary>
        static string ForMac(string text) { return text.Replace("เมื่อ Windows กำลังโหลด", "ดูได้ที่นี่เท่านั้น").Replace("While Windows is busy", "Only to be seen here"); }

        public MainWindow() { throw new NotSupportedException(); }          // only for the designer of the window
        public MainWindow(Settings settings, Dictionary<string, Body> allBodies, Action onChange, Action<string> ask)
        {
            s = settings; cast = allBodies; body = PickBody(s.Character); changed = onChange; request = ask; motion = new Motion(body); studio = new Studio(body); AvaloniaXamlLoader.Load(this); cat = F<Image>("Cat");
            using (var i = typeof(MainWindow).Assembly.GetManifestResourceStream("icon.png")) Icon = new WindowIcon(i);

            BuildChars(); BuildDittoChecks(); BuildToys(); BuildPoses(); BuildCompass(); BuildLook();
            using (var dot = Pointer.Draw(64, false)) F<Image>("LaserPic").Source = ToSource(dot); using (var pen = Pointer.Pencil(96, Pointer.Extra.None)) F<Image>("PencilPic").Source = ToSource(pen);
            F<Button>("CreditOriginal").Click += delegate { Program.OpenUrl(Settings.OriginalUrl); }; F<Button>("CreditAuthor").Click += delegate { Program.OpenUrl(Settings.AuthorXUrl); };
            F<Button>("LookSettings").Click += delegate { Program.OpenUrl("x-apple.systempreferences:com.apple.preference.security?Privacy_ScreenCapture"); };

            foreach (var n in new[] { "TabCat", "TabLook", "TabHow", "TabText", "TabPose" }) { var to = n; F<RadioButton>(n).IsCheckedChanged += delegate { if (On(to)) { tab = to; ShowTab(); } }; }
            Bind("DarkLink", delegate(bool v) { s.DarkLink = v; }); Bind("Enabled", delegate(bool v) { s.Enabled = v; }); Bind("Shading", delegate(bool v) { s.Shading = v; }); Bind("HideFull", delegate(bool v) { s.HideFullscreen = v; }); Bind("AutoStart", Program.SetAutoStart);
            Bind("Cycle", delegate(bool v) { s.Cycle = v; }); Slide("CycleTime", delegate(double v) { s.CycleMinutes = (int)Math.Round(v); });
            Bind("JumpText", delegate(bool v) { s.JumpOffText = v; AskToLook(s); }); Bind("FadeText", delegate(bool v) { s.FadeOnText = v; AskToLook(s); }); Bind("Toys", delegate(bool v) { s.Toys = v; }); Bind("Sound", delegate(bool v) { s.Sound = v; });
            F<Button>("Hear").Click += delegate { ask("meow"); };
            Slide("Volume", delegate(double v) { s.Volume = (int)v; }); Slide("Opacity", delegate(double v) { s.TextOpacity = (int)v; }); Slide("Size", delegate(double v) { s.Size = (int)v; });
            foreach (var ptr in PtrCards) { var style = ptr.Key; string card = ptr.Value; F<RadioButton>(card).IsCheckedChanged += delegate { if (loading || !On(card)) return; s.Pointing = style; Changed(); }; }

            F<Button>("Play").Click += delegate { playing = !playing; Texts(); }; F<Button>("Prev").Click += delegate { StepFrame(-1); }; F<Button>("Next").Click += delegate { StepFrame(1); };
            F<Slider>("Scrub").ValueChanged += delegate { if (!scrubbing) { playing = false; t = F<Slider>("Scrub").Value; Texts(); } };
            for (int i = 0; i < 3; i++) { double v = new[] { .25, .5, 1 }[i]; string n = "Sp" + i; F<RadioButton>(n).IsCheckedChanged += delegate { if (On(n)) speed = v; }; }

            var stage = F<Grid>("Stage");
            stage.PointerPressed += delegate(object o, PointerPressedEventArgs e) { if (anim == "hipdance" || !e.GetCurrentPoint(stage).Properties.IsLeftButtonPressed) return; dragging = true; moved = false; dragFrom = e.GetPosition(stage); dragAim = aim; e.Pointer.Capture(stage); };
            stage.PointerMoved += delegate(object o, PointerEventArgs e)
            {
                if (!dragging) return; double dx = e.GetPosition(stage).X - dragFrom.X; if (Math.Abs(dx) > 6) moved = true;
                if (moved) { aim = dragAim + dx / 70; dir = ((int)Math.Round(aim / (Math.PI / 4)) % 8 + 8) % 8; compass[dir].IsChecked = true; }
            };
            stage.PointerReleased += delegate(object o, PointerReleasedEventArgs e) { if (dragging && !moved && tab != "TabPose") { petting = 3; t = 0; } dragging = false; e.Pointer.Capture(null); };
            Sync();
        }
        public bool Still;                               // for the tests: Tick only when told to
        protected override void OnOpened(EventArgs e) { base.OnOpened(e); if (!asked && !Still) { asked = true; RequestAnimationFrame(Frame); } }
        void Frame(TimeSpan now) { if (IsVisible) { Tick(now); RequestAnimationFrame(Frame); } else asked = false; }
        /// <summary>macOS wants to be asked before a program may look at the screen, which both text options need.</summary>
        public static void AskToLook(Settings s) { if ((s.JumpOffText || s.FadeOnText) && OperatingSystem.IsMacOS() && !Mac.MayLook) Mac.AskToLook(); }

        /// <summary>Somebody is being dressed just now: not the moment to change who it is.</summary>
        public bool Dressing { get { return IsVisible && WindowState != WindowState.Minimized && tab == "TabLook"; } }
        bool On(string n) { return F<ToggleButton>(n).IsChecked == true; }
        void Bind(string name, Action<bool> set) { F<ToggleButton>(name).IsCheckedChanged += delegate { if (loading) return; set(On(name)); Changed(); }; }
        void Slide(string name, Action<double> set) { F<Slider>(name).ValueChanged += delegate { if (loading) return; set(F<Slider>(name).Value); Changed(); }; }
        void Changed() { Sync(); changed(); }
        void Check(string name, bool on) { F<ToggleButton>(name).IsChecked = on; }

        /// <summary>Settings -> controls. Also called when the menu or the hotkey changed something.</summary>
        public void Sync()
        {
            loading = true;
            if (s.Character != "ditto" || dittoPreview != "ditto" && !s.DittoForms.Contains(dittoPreview)) dittoPreview = "ditto";
            var want = PickBody(s.Character == "ditto" ? dittoPreview : s.Character); if (want != body) { body = want; motion.Use(body); if (!body.Clips.ContainsKey(anim)) SetAnim("idle"); else if (body.Id == "shin" && anim == "lie_loop") SetAnim("sleep"); }
            foreach (var kv in poseButtons) kv.Value.IsVisible = body.Clips.ContainsKey(kv.Key) && !(body.Id == "shin" && kv.Key == "lie_loop") && !(kv.Key == "tap_l" && body.Clips.ContainsKey("slash"));
            F<CheckBox>("DarkLink").IsVisible = s.Character == "usagiGreen"; Check("DarkLink", s.DarkLink); Check("Enabled", s.Enabled); Check("Shading", s.Shading); Check("JumpText", s.JumpOffText); Check("FadeText", s.FadeOnText); Check("HideFull", s.HideFullscreen); Check("AutoStart", Program.GetAutoStart()); Check("Toys", s.Toys); Check("Sound", s.Sound);
            Check("Cycle", s.Cycle); F<Slider>("CycleTime").Value = s.CycleMinutes; F<TextBlock>("CycleTimeText").Text = Minutes(s); F<StackPanel>("CycleBox").IsEnabled = s.Cycle; F<StackPanel>("CycleBox").Opacity = s.Cycle ? 1 : .4;
            F<Slider>("Opacity").Value = s.TextOpacity; F<TextBlock>("OpacityText").Text = s.TextOpacity + "%"; F<StackPanel>("OpacityBox").IsEnabled = s.FadeOnText; F<StackPanel>("OpacityBox").Opacity = s.FadeOnText ? 1 : .4;
            F<Slider>("Volume").Value = s.Volume; F<TextBlock>("VolumeText").Text = s.Volume + "%"; F<StackPanel>("VolumeBox").IsEnabled = s.Sound; F<StackPanel>("VolumeBox").Opacity = s.Sound ? 1 : .4; foreach (var b in toyButtons) { b.IsEnabled = s.Enabled; b.Opacity = s.Enabled ? 1 : .4; }
            Check(PtrCards[s.Pointing], true); F<TextBlock>("PtrNote").IsVisible = s.Character == Settings.PencilFan && Pointer.Possible; if (OperatingSystem.IsMacOS()) { F<RadioButton>("PtrLaser").IsEnabled = F<RadioButton>("PtrPencil").IsEnabled = Pointer.Possible; F<Border>("LookBox").IsVisible = (s.JumpOffText || s.FadeOnText) && !Mac.MayLook; }
            F<Slider>("Size").Value = s.Size; F<TextBlock>("SizeText").Text = s.Size + " px"; F<StackPanel>("DittoPanel").IsVisible = s.Character == "ditto"; foreach (var kv in dittoChecks) kv.Value.IsChecked = s.DittoForms.Contains(kv.Key); F<Border>("CharNote").IsVisible = true;
            for (int i = 0; i < chars.Count; i++) chars[i].IsChecked = CharacterInfo.All[i].Id == s.Character;
            SyncLook(); Texts(); loading = false;
        }
        static Color Rgb(int c) { return Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c); }

        void Texts()
        {
            // Tag="ไทย|English" on any text or button supplies both languages
            foreach (var e in this.GetLogicalDescendants())
            {
                var c = e as Control; var tag = c == null ? null : c.Tag as string; if (tag == null || tag.IndexOf('|') <= 0) continue; var w = tag.Split('|'); string v = s.L(w[0], w[1]);
                var text = c as TextBlock; if (text != null) { if (text.Text != v) text.Text = v; } else { var box = c as ContentControl; if (box != null && !(v.Equals(box.Content))) box.Content = v; }
            }
            F<Button>("Play").Content = playing ? s.L("หยุด", "Pause") : s.L("เล่น", "Play"); F<TextBlock>("Status").Text = !s.Enabled ? s.L("ตอนนี้ตัวละครพักอยู่", "Your companion is taking a break") : s.L("อยู่บนหน้าจอ ทำอะไรก็ได้ตามใจ", "Out on your screen, doing as she likes");
            foreach (var p in PoseList) { poseButtons[p[0]].Content = s.L(p[1], p[2]); if (p[0] == anim) F<TextBlock>("PoseHint").Text = ForMac(s.L(p[3], p[4])); }
            for (int i = 0; i < ToyList.Length; i++) Caption(toyButtons[i], s.L(ToyList[i][1], ToyList[i][2])); for (int i = 0; i < chars.Count; i++) Caption(chars[i], s.L(CharacterInfo.All[i].Th, CharacterInfo.All[i].En));
            foreach (var kv in dittoChecks) { var form = CharacterInfo.Find(kv.Key); kv.Value.Content = s.L(form.Th, form.En); } var info = CharacterInfo.Find(s.Character); F<TextBlock>("CharNoteText").Text = s.L(info.RunTh, info.RunEn);
        }
        static void Caption(ContentControl b, string text) { ((TextBlock)((StackPanel)b.Content).Children[1]).Text = text; Avalonia.Automation.AutomationProperties.SetName(b, text); }

        void ShowTab()
        {
            foreach (var n in new[] { "Cat", "How", "Look", "Text", "Pose" }) F<StackPanel>("Page" + n).IsVisible = tab == "Tab" + n;
            petting = 0; playing = true; SetAnim(tab == "TabPose" || (tab == "TabLook") ? "idle" : "sit_loop"); if ((tab == "TabLook")) SetDir(0); Texts();
        }

        static Control Pictured(Gdi.Bitmap b, double height, double gap, double size, bool strong)
        {
            var img = new Image { Height = height, HorizontalAlignment = HorizontalAlignment.Center, Source = ToSource(b) }; RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.HighQuality);
            var sp = new StackPanel(); sp.Children.Add(img); sp.Children.Add(new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, FontSize = size, FontWeight = strong ? FontWeight.SemiBold : FontWeight.Normal, Margin = new Thickness(0, gap, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis }); return sp;
        }
        void BuildChars()
        {
            foreach (var info in CharacterInfo.All)
            {
                string id = info.Id; var pose = new Motion(PickBody(id)); for (int i = 0; i < 40; i++) pose.Preview(.05, "idle", 0, 0, 0);
                using (var crop = new Gdi.Bitmap(180, 214)) using (var g = Gdi.Graphics.FromImage(crop))
                {
                    float u = id == "nyaoha" ? 136 : id == "pikachu" ? 126 : id == "momonga" ? 115 : id == "shin" || id == "ciko" ? 122 : id == "iora" || id == "rera" ? 116 : id.StartsWith("usagi") ? 132 : id == "rowlet" ? 152 : 148;
                    int down = id == "nyaoha" ? 178 : id == "shin" || id == "ciko" || id == "iora" || id == "rera" ? 181 : id.StartsWith("usagi") ? 176 : 166;
                    var pic = studio.Draw(pose, info.FixedCoat, u, 0, 0); g.DrawImageUnscaled(pic, 90 - studio.AX, down - studio.AY); g.Flush();
                    var b = new RadioButton { Theme = Themed("Card"), GroupName = "character", Content = Pictured(crop, 76, 4, 13, true), Padding = new Thickness(4, 8, 4, 8), Margin = new Thickness(0, 0, 8, 8), HorizontalContentAlignment = HorizontalAlignment.Center };
                    b.Click += delegate { s.Character = id; Changed(); }; F<UniformGrid>("Chars").Children.Add(b); chars.Add(b);
                }
            }
        }
        void BuildDittoChecks()
        {
            foreach (var id in CharacterInfo.DittoTargets)
            {
                var form = id; var cb = new CheckBox { Margin = new Thickness(0, 2, 12, 2), VerticalContentAlignment = VerticalAlignment.Center };
                cb.IsCheckedChanged += delegate { if (loading) return; if (cb.IsChecked == true) s.DittoForms.Add(form); else s.DittoForms.Remove(form); Changed(); }; F<UniformGrid>("DittoChecks").Children.Add(cb); dittoChecks[form] = cb;
            }
            F<Button>("DittoNow").Click += delegate
            {
                var on = new List<string>(); foreach (var id in CharacterInfo.DittoTargets) if (s.DittoForms.Contains(id)) on.Add(id);
                dittoPreview = on.Count == 0 ? "ditto" : on[(on.IndexOf(dittoPreview) + 1) % on.Count]; poofAt = clock; request("ditto:" + dittoPreview); Sync();
            };
            F<Button>("DittoBack").Click += delegate { dittoPreview = "ditto"; poofAt = clock; request("revert"); Sync(); };
            F<Button>("DittoAll").Click += delegate { bool all = s.DittoForms.Count == CharacterInfo.DittoTargets.Length; s.DittoForms.Clear(); if (!all) foreach (var id in CharacterInfo.DittoTargets) s.DittoForms.Add(id); Changed(); };
        }
        void BuildToys()
        {
            foreach (var toy in ToyList)
            {
                string name = toy[0]; var kind = (Toy)Enum.Parse(typeof(Toy), name);
                using (var pic = new Gdi.Bitmap(200, 170)) using (var g = Gdi.Graphics.FromImage(pic))
                {
                    float u = kind == Toy.Box || kind == Toy.Cushion ? 130 : kind == Toy.Butterfly ? 170 : 190; for (int half = 0; half < 2; half++) Toys.Draw(g, kind, 100, kind == Toy.Butterfly ? 165 : 135, u, .3, half == 1); g.Flush();
                    var b = new Button { Theme = Themed("Plain"), Content = Pictured(pic, 54, 2, 12.5, false), Padding = new Thickness(2, 6, 2, 7), Margin = new Thickness(0, 0, 8, 0), HorizontalAlignment = HorizontalAlignment.Stretch }; b.Click += delegate { request(name); }; F<UniformGrid>("ToyButtons").Children.Add(b); toyButtons.Add(b);
                }
            }
        }
        void BuildPoses()
        {
            foreach (var p in PoseList) { var n = p[0]; var b = new RadioButton { Theme = Themed("Chip"), GroupName = "pose" }; b.Click += delegate { playing = true; SetAnim(n); Texts(); }; poseButtons[n] = b; F<WrapPanel>("Poses").Children.Add(b); }
        }
        void BuildCompass()
        {
            string arrows = "↓↘→↗↑↖←↙"; var by = new RadioButton[8];
            foreach (int d in new[] { 5, 4, 3, 6, -1, 2, 7, 0, 1 })
            {
                if (d < 0) { F<UniformGrid>("Compass").Children.Add(new Border()); continue; }
                int to = d; var b = new RadioButton { Theme = Themed("Chip"), GroupName = "dir", Content = arrows[d].ToString(), Padding = new Thickness(0, 8, 0, 8), Margin = new Thickness(2), HorizontalContentAlignment = HorizontalAlignment.Center }; b.Click += delegate { SetDir(to); }; by[d] = b; F<UniformGrid>("Compass").Children.Add(b);
            }
            compass.AddRange(by); SetDir(dir);
        }
        void SetDir(int d) { dir = d; aim = angle + Motion.Wrap(d * Math.PI / 4 - angle); compass[d].IsChecked = true; }
        void SetAnim(string n)
        {
            if (anim != "hipdance" && n == "hipdance") { priorDir = dir; SetDir(4); } if (anim == "hipdance" && n != "hipdance") SetDir(priorDir);
            foreach (var button in compass) button.IsEnabled = n != "hipdance"; cueWiggle = n == "iyada";
            anim = n; t = 0; poseButtons[n].IsChecked = true; scrubbing = true; F<Slider>("Scrub").Maximum = body.Clips[n].Frames - 1; F<Slider>("Scrub").Value = 0; scrubbing = false;
        }
        void StepFrame(int d) { playing = false; int n = body.Clips[anim].Frames; t = ((Math.Floor(t) + d) % n + n) % n; Texts(); }

        // ---------------------------------------------------------------- live preview
        public void Tick(TimeSpan now)
        {
            double dt = Math.Max(.001, Math.Min(.1, (now - last).TotalSeconds)); last = now; if (WindowState == WindowState.Minimized) return;
            clock += dt; bool poses = (tab == "TabPose"); if (petting > 0) petting -= dt; var a = body.Clips[petting > 0 && !poses && body.Clips.ContainsKey("purr") ? "purr" : anim];
            bool turning = anim == "hipdance" && t == 0 && Math.Abs(Motion.Wrap(aim - angle)) > .025; if ((playing || !poses) && !turning) t += dt * a.Fps * (poses ? speed : 1);
            if (cueWiggle && poses && playing && t >= .12 * a.Frames) { cueWiggle = false; if (s.Sound && s.Volume > 0) request("preview-iyada"); }
            if (t >= a.Frames + (a.Loop ? 0 : a.Fps * .6)) t = a.Loop ? t % a.Frames : 0;         // one-shots pause briefly, then replay
            int f = Math.Min((int)t, a.Frames - 1); if (poses) { scrubbing = true; F<Slider>("Scrub").Value = f; scrubbing = false; F<TextBlock>("FrameText").Text = s.L("เฟรม ", "Frame ") + (f + 1) + " / " + a.Frames; }

            double k = RenderScaling; int w = (int)(500 * k), h = (int)(440 * k), floor = (int)(h * .74);
            if (canvas == null || canvas.Width != w)
            {
                if (canvas != null) { gfx.Dispose(); canvas.Dispose(); } canvas = new Gdi.Bitmap(w, h); gfx = Gdi.Graphics.FromImage(canvas);
                surface = new WriteableBitmap(new PixelSize(w, h), new Vector(96 * k, 96 * k), PixelFormat.Bgra8888, AlphaFormat.Premul); cat.Source = surface; F<Ellipse>("Floor").RenderTransform = new TranslateTransform(0, 440 * .24 - 14);
            }
            Motion.Spring(ref angle, ref spin, aim, 12, dt); motion.Preview(dt, a.Name, Math.Min(t, a.Loop ? t : a.Frames - 1), angle, spin); float u = (float)(((tab == "TabLook") ? 236 : 192) * k);       // closer by while dressing
            string id = s.Character == "ditto" ? dittoPreview : s.Character; var pic = studio.Draw(motion, s.CoatFor(id), u, 0, 0, s.Character == "ditto" && dittoPreview != "ditto", s.Shading);
            gfx.Clear(Gdi.Color.Transparent); Fx.Magic(gfx, motion, clock, w / 2, floor, u); gfx.DrawImageUnscaled(pic, w / 2 - studio.AX, floor - studio.AY); Fx.Draw(gfx, a.Name, Math.Min(t, a.Frames - .01), a.Frames, motion, clock, w / 2, floor, u);
            float poof = (float)((clock - poofAt) / .48); if (poof > 0f && poof < 1f) Fx.DrawPoof(gfx, poof, w / 2, floor, u); gfx.Flush();
            Copy(canvas, surface); cat.InvalidateVisual();
        }
        static unsafe void Copy(Gdi.Bitmap from, WriteableBitmap to)
        {
            using (var l = to.Lock()) for (int y = 0; y < from.Height; y++) Buffer.MemoryCopy((byte*)from.Bits + y * from.Width * 4L, (byte*)l.Address + (long)y * l.RowBytes, l.RowBytes, from.Width * 4);
        }
        static Bitmap ToSource(Gdi.Bitmap b) { using (var m = new MemoryStream()) { b.Save(m); m.Position = 0; return new Bitmap(m); } }

        // ---------------------------------------------------------------- colour picker
        static Color Hsv(double h, double sat, double v)
        {
            Func<double, byte> f = delegate(double n) { double k = (n + h * 6) % 6; return (byte)Math.Round(255 * (v - v * sat * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k))))); }; return Color.FromRgb(f(5), f(3), f(1));
        }
        public static void ToHsv(int c, out double h, out double sat, out double v)
        {
            double r = (c >> 16 & 255) / 255.0, g = (c >> 8 & 255) / 255.0, b = (c & 255) / 255.0, mx = Math.Max(r, Math.Max(g, b)), d = mx - Math.Min(r, Math.Min(g, b));
            h = d == 0 ? 0 : mx == r ? ((g - b) / d + 6) % 6 / 6 : mx == g ? ((b - r) / d + 2) / 6 : ((r - g) / d + 4) / 6; sat = mx == 0 ? 0 : d / mx; v = mx;
        }
        static LinearGradientBrush Blend(bool down, params Color[] colours)
        {
            var b = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(down ? 0 : 1, down ? 1 : 0, RelativeUnit.Relative) }; for (int i = 0; i < colours.Length; i++) b.GradientStops.Add(new GradientStop(colours[i], i / (double)(colours.Length - 1))); return b;
        }
        void Pick(Control at, int start, Action<int> set, Action clear)
        {
            const double W = 224, H = 150; double h, sv, v; ToHsv(start, out h, out sv, out v); var round = new CornerRadius(8); var hue = new Border { CornerRadius = round }; var field = new Grid { Width = W, Height = H, ClipToBounds = true, Cursor = new Cursor(StandardCursorType.Cross), Background = Brushes.Transparent };
            var knob = new Ellipse { Width = 16, Height = 16, Stroke = Brushes.White, StrokeThickness = 3, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            field.Children.Add(hue); field.Children.Add(new Border { CornerRadius = round, Background = Blend(false, Colors.White, Color.FromArgb(0, 255, 255, 255)) }); field.Children.Add(new Border { CornerRadius = round, Background = Blend(true, Color.FromArgb(0, 0, 0, 0), Colors.Black) }); field.Children.Add(knob);
            var rainbow = new Color[7]; for (int i = 0; i <= 6; i++) rainbow[i] = Hsv(i % 6 / 6.0, 1, 1);
            var bar = new Slider { Minimum = 0, Maximum = .9999, Value = h, Margin = new Thickness(-9, 10, -9, 6), Theme = (ControlTheme)Resources[typeof(Slider)] }; var barBox = new Grid { Width = W }; barBox.Children.Add(new Border { Height = 12, CornerRadius = new CornerRadius(6), Background = Blend(false, rainbow), Margin = new Thickness(0, 4, 0, 0) }); barBox.Children.Add(bar);
            var hex = new TextBox { Width = 110, HorizontalAlignment = HorizontalAlignment.Left }; bool busy = false;
            Action<bool> show = delegate(bool push)
            {
                busy = true; hue.Background = new SolidColorBrush(Hsv(h, 1, 1)); var c = Hsv(h, sv, v); knob.Fill = new SolidColorBrush(c); knob.Margin = new Thickness(sv * W - 8, (1 - v) * H - 8, -20, -20);
                int rgb = c.R << 16 | c.G << 8 | c.B; if (!hex.IsFocused) hex.Text = "#" + rgb.ToString("X6"); busy = false; if (push) set(rgb);
            };
            bool held = false; Action<PointerEventArgs> move = delegate(PointerEventArgs e) { var p = e.GetPosition(field); sv = Math.Max(0, Math.Min(1, p.X / W)); v = 1 - Math.Max(0, Math.Min(1, p.Y / H)); show(true); };
            field.PointerPressed += delegate(object o, PointerPressedEventArgs e) { held = true; e.Pointer.Capture(field); field.Focus(); move(e); }; field.PointerMoved += delegate(object o, PointerEventArgs e) { if (held) move(e); }; field.PointerReleased += delegate(object o, PointerReleasedEventArgs e) { held = false; e.Pointer.Capture(null); };
            bar.ValueChanged += delegate { if (!busy) { h = bar.Value; show(true); } };
            hex.TextChanged += delegate { int c; if (!busy && hex.IsFocused && Settings.TryHex(hex.Text ?? "", out c)) { ToHsv(c, out h, out sv, out v); busy = true; bar.Value = h; busy = false; show(true); } };
            var box = new StackPanel { Margin = new Thickness(4) }; box.Children.Add(field); box.Children.Add(barBox); box.Children.Add(hex); show(false);
            var back = new Button { Theme = Themed("Plain"), Content = s.L("สีเดิม", "Original colour"), FontSize = 12.5, Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch }; box.Children.Add(back);
            var pop = new Flyout { Content = box, Placement = PlacementMode.Bottom }; back.Click += delegate { pop.Hide(); clear(); }; pop.ShowAt(at);
        }

        public void Open(string tab) { Check(tab, true); }
    }
}
