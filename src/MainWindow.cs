using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Gdi = System.Drawing;

namespace MeowCursor
{
    /// <summary>The settings window. Every change applies at once; there is no OK button.</summary>
    sealed class MainWindow
    {
        // name, Thai, English, what triggers it (Thai, English)
        static readonly string[][] PoseList =
        {
            new[] { "pikadance", "ปิก๊ะ ปิก๊ะ", "Pika steps", "ยกเท้าสลับตามจังหวะ", "Quick alternating steps" },
            new[] { "pokeball", "เต้นโปเกบอล", "Poké Ball dance", "เท้าเอว ส่ายแล้วหมุนตัว", "Sway and spin with a bouncing ball" },
            new[] { "iyada", "ส่ายก้น", "Iya yada yada", "ส่ายก้นแล้วหันมามอง", "Wiggle and look back" },
            new[] { "please", "ชูสองนิ้ว", "Peace signs", "ชูสองนิ้วข้างแก้มแล้วแลบลิ้น", "Pose with both paws" },
            new[] { "cry", "ร้องไห้", "Cry", "หูลู่ น้ำตาคลอ ตัวสั่น", "Tear up and tremble" },
            new[] { "wave", "โบกมือ", "Wave", "โบกมือทักทายแล้วเท้าเอว", "Wave with a hand on the hip" },
            new[] { "victory", "ชูสองนิ้ว", "Double peace", "ชูสองนิ้วทั้งสองมือ", "Two peace signs" },
            new[] { "hipdance", "เต้นส่ายก้น", "Hip dance", "หันหลัง กางแขน แล้วส่ายตามจังหวะ", "Turn, spread arms and sway" },
            new[] { "cheer", "ชูสองแขน", "Cheer", "กระโดดชูสองแขน", "Both paws up, hopping" },
            new[] { "giggle", "หัวเราะคิกคัก", "Giggle", "ทำหน้าเจ้าเล่ห์แล้วหัวเราะคิกคัก", "A sly look, then giggling behind both hands" },
            new[] { "silly", "ทำหน้าทะเล้น", "Silly face", "แลบลิ้นแล้วทำมือเป็นหูกระต่าย", "Tongue out, hands wiggling like bunny ears" },
            new[] { "idea", "คิดออกแล้ว", "Idea", "คิดอยู่ครู่หนึ่งแล้วก็นึกออก", "Thinks it over, then the idea pops up" },
            new[] { "smelly", "เหม็นจัง", "Strong smell", "ปิดจมูก โบกมือไล่กลิ่น แล้ววิ่งหนี", "Holds the nose, fans the smell away and runs off" },
            new[] { "spooked", "กลัวความมืด", "Afraid of the dark", "วิ่งมาหาเมาส์แล้วนั่งตัวสั่น เกิดบ่อยขึ้นหลังหนึ่งทุ่ม", "Runs to the pointer and huddles, more often after 7 pm" },
            new[] { "hero", "ฮีโร่", "Hero", "ตั้งท่าฮีโร่แล้วเชิดหน้า", "Strike a heroic pose" },
            new[] { "groove", "เต้นโยก", "Side step", "ก้าวข้างแล้วสลับไหล่", "Step and sway" },
            new[] { "idle", "ยืนเล่น", "Idle", "เมื่อเมาส์หยุด", "When the mouse stops" },
            new[] { "walk", "เดิน", "Walk", "เดินเล่นเอง หรือตามเมาส์ใกล้ๆ", "Strolling, or following a mouse that is close" },
            new[] { "run", "วิ่ง", "Run", "ไล่ตามเมาส์ หรือคึกขึ้นมาเอง", "Chasing the mouse, or a sudden mad dash" },
            new[] { "slash", "ฟันดาบ", "Sword swing", "คลิกซ้ายเพื่อฟันดาบลง", "Left click to swing the sword down" },
            new[] { "tap_l", "แตะซ้าย", "Left paw", "คลิกซ้ายใกล้ๆ แมว", "Left click near her" },
            new[] { "tap_r", "แตะขวา", "Right paw", "คลิกขวาใกล้ๆ แมว", "Right click near her" },
            new[] { "both", "ตบสองมือ", "Both paws", "คลิกปุ่มกลางใกล้ๆ แมว", "Middle click near her" },
            new[] { "grab", "ตะครุบ", "Grab", "ลากเมาส์ใกล้ๆ แมว หรือเล่นไหมพรม", "Dragging near her, or holding a toy" },
            new[] { "roll", "กลิ้ง", "Roll", "หมุนล้อเมาส์ใกล้ๆ แมว", "Scrolling near her" },
            new[] { "meow", "ร้องเหมียว", "Meow", "ทุกๆ สองสามนาที หรือเมื่อปรับเสียงเครื่อง", "Every few minutes, or when you change the volume" },
            new[] { "purr", "คราง", "Purr", "ส่ายเมาส์เบาๆ ซ้ายขวา", "Shaking the mouse gently" },
            new[] { "dizzy", "หมุนจนล้ม", "Spin and fall", "เขย่าเมาส์แรงๆ", "Shaking the mouse hard" },
            new[] { "load", "รอโหลด", "Loading", "เมื่อ Windows กำลังโหลด", "While Windows is busy" },
            new[] { "groom", "เลียขน", "Wash", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "scratch", "เกาหู", "Scratch", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "yawn", "หาว", "Yawn", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "loaf", "นั่งขนมปัง", "Loaf", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "stare", "จ้องความว่างเปล่า", "Stare at nothing", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "stretch", "บิดขี้เกียจ", "Stretch", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "stalk", "ส่ายก้น", "Wiggle", "ก่อนกระโจนใส่ของเล่นหรือเมาส์", "Before pouncing on a toy or your mouse" },
            new[] { "pounce", "กระโจน", "Pounce", "ใส่ของเล่นหรือเมาส์", "On a toy or your mouse" },
            new[] { "leap", "กระโดดตะปบ", "Leap", "ตะปบผีเสื้อ หรือโดดเข้ากล่อง", "After the butterfly, or into the box" },
            new[] { "tail", "ไล่หางตัวเอง", "Chase her tail", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "belly", "หงายพุง", "Show belly", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "startle", "ตกใจ", "Startled", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "sneeze", "จาม", "Sneeze", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "sit_loop", "นั่ง", "Sit", "เมื่ออยากทำ", "Whenever she likes" },
            new[] { "lie_loop", "หมอบ", "Lie down", "ก่อนงีบ", "Before a nap" },
            new[] { "sleep", "หลับ", "Sleep", "งีบเมื่ออยากงีบ และหลับยาวเมื่อคุณไม่อยู่", "Naps when she likes, longer while you are away" },
            new[] { "wake", "ตื่น", "Wake up", "หลังงีบ หรือเมื่อเมาส์ขยับ", "After a nap, or when the mouse moves" },
            new[] { "dance", "เต้นอู้อูนานายะฮ่า", "U-una-na dance", "ท่าเต้นเวลาว่างของอุซางิพร้อมเสียงร้อง", "Usagi's chaotic idle dance with voice" },
        };
        public static readonly string[][] ToyList =
        {
            new[] { "Yarn", "ไหมพรม", "Yarn ball" }, new[] { "Mouse", "หนูไขลาน", "Toy mouse" }, new[] { "Butterfly", "ผีเสื้อ", "Butterfly" }, new[] { "Box", "กล่อง", "Box" }, new[] { "Cushion", "เบาะ", "Cushion" },
        };

        public readonly Window Window;
        readonly Settings s; readonly Dictionary<string, Body> cast; Body body; readonly Motion motion; readonly Studio studio; readonly Action changed; readonly List<Button> toyButtons = new List<Button>();
        readonly Dictionary<string, RadioButton> poseButtons = new Dictionary<string, RadioButton>(); readonly List<RadioButton> compass = new List<RadioButton>(), coats = new List<RadioButton>(), chars = new List<RadioButton>();
        readonly Dictionary<string, CheckBox> dittoChecks = new Dictionary<string, CheckBox>();
        readonly Image cat; WriteableBitmap surface; Gdi.Bitmap canvas; Gdi.Graphics gfx;
        int priorDir;
        bool cueWiggle;
        readonly Action<string> previewRequest;
        string anim = "sit_loop", dittoPreview = "ditto"; double t, clock, speed = 1, petting, poofAt = -9; int dir = 7; double angle = -Math.PI / 4, aim = -Math.PI / 4, spin, dragAim; bool playing = true, loading = true, scrubbing; TimeSpan last; Point dragFrom; bool dragging, moved;

        T F<T>(string n) where T : class { return (T)Window.FindName(n); }
        Body PickBody(string id)
        {
            Body b;
            if (cast.TryGetValue(id, out b)) return b;
            if (cast.TryGetValue(Settings.DefaultCharacter, out b)) return b;
            foreach (var v in cast.Values) return v;
            throw new InvalidOperationException("No character models loaded.");
        }

        public MainWindow(Settings settings, Body b3, Action onChange, Action<string> ask)
            : this(settings, new Dictionary<string, Body> { { b3.Id, b3 } }, onChange, ask) { }

        public MainWindow(Settings settings, Dictionary<string, Body> allBodies, Action onChange, Action<string> ask)
        {
            s = settings; cast = allBodies; body = PickBody(s.Character); changed = onChange; motion = new Motion(body); studio = new Studio(body);
            using (var x = typeof(MainWindow).Assembly.GetManifestResourceStream("MainWindow.xaml")) Window = (Window)XamlReader.Load(x);
            cat = F<Image>("Cat");
            using (var ico = typeof(MainWindow).Assembly.GetManifestResourceStream("app.ico")) Window.Icon = BitmapFrame.Create(ico, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

            previewRequest=ask; BuildChars(); BuildDittoChecks(ask); if (!Settings.IsPublic) BuildCoats(); BuildToys(ask); BuildPoses(); BuildCompass();
            using (var dot = Pointer.Draw(64, false)) F<Image>("LaserPic").Source = ToSource(dot);
            if (Settings.IsPublic)
            {
                F<Border>("PublicCredit").Visibility = Visibility.Visible;
                F<RadioButton>("TabCat").Tag = "ตัวละคร|Buddies";
                F<RadioButton>("TabPose").Tag = "ดูท่าทาง|Poses";
                F<CheckBox>("Enabled").Tag = "ให้ตัวละครออกมาบนหน้าจอ (Ctrl+Alt+M)|Show companion on screen (Ctrl+Alt+M)";
            }
            F<Button>("VisitCatCursor").Click += delegate { Program.OpenUrl(Settings.OriginalUrl); };
            F<Button>("CloseTribute").Click += delegate { F<Border>("CatTributeCard").Visibility = Visibility.Collapsed; };
            F<Button>("CreditOriginal").Click += delegate { Program.OpenUrl(Settings.OriginalUrl); };
            F<Button>("CreditAuthor").Click += delegate { Program.OpenUrl(Settings.AuthorXUrl); };
            F<Button>("Coffee").Click += delegate { Program.OpenUrl(Settings.CoffeeUrl); };

            foreach (var n in new[] { "TabCat", "TabHow", "TabPose" }) F<RadioButton>(n).Checked += delegate { ShowTab(); };
            for (int i = 0; i < 4; i++) { var p = (Pattern)i; F<RadioButton>("Pat" + i).Checked += delegate { if (!loading) { s.Coat.Pattern = p; Custom(); } }; }
            Swatch("ColBase", delegate { return s.Coat.Base; }, delegate(int c) { s.Coat.Base = c; });
            Swatch("ColMark", delegate { return s.Coat.Mark; }, delegate(int c) { s.Coat.Mark = c; });
            Swatch("ColMark2", delegate { return s.Coat.Mark2; }, delegate(int c) { s.Coat.Mark2 = c; });
            Swatch("ColEye", delegate { return s.Coat.Eye; }, delegate(int c) { s.Coat.Eye = c; });
            Bind("DarkLink", delegate(bool v) { s.DarkLink = v; });
            Bind("White", delegate(bool v) { s.Coat.White = v; s.Coat.Id = "custom"; });
            Bind("Enabled", delegate(bool v) { s.Enabled = v; }); Bind("Shading", delegate(bool v) { s.Shading = v; }); Bind("AvoidText", delegate(bool v) { s.AvoidText = v; }); Bind("HideFull", delegate(bool v) { s.HideFullscreen = v; }); Bind("AutoStart", Program.SetAutoStart);
            Bind("Toys", delegate(bool v) { s.Toys = v; }); Bind("Sound", delegate(bool v) { s.Sound = v; }); F<Button>("Hear").Click += delegate { ask("meow"); };
            F<Slider>("Volume").ValueChanged += delegate(object o, RoutedPropertyChangedEventArgs<double> e) { if (loading) return; s.Volume = (int)e.NewValue; Changed(); };
            Bind("PtrLaser", delegate(bool v) { s.Laser = v; });
            F<Slider>("Size").ValueChanged += delegate(object o, RoutedPropertyChangedEventArgs<double> e) { if (loading) return; s.Size = (int)e.NewValue; Changed(); };
            F<Button>("Lang").Click += delegate { s.Thai = !s.Thai; Changed(); };

            F<Button>("Play").Click += delegate { playing = !playing; Texts(); };
            F<Button>("Prev").Click += delegate { StepFrame(-1); }; F<Button>("Next").Click += delegate { StepFrame(1); };
            F<Slider>("Scrub").ValueChanged += delegate(object o, RoutedPropertyChangedEventArgs<double> e) { if (!scrubbing) { playing = false; t = e.NewValue; Texts(); } };
            for (int i = 0; i < 3; i++) { double v = new[] { .25, .5, 1 }[i]; F<RadioButton>("Sp" + i).Checked += delegate { speed = v; }; }

            var stage = F<Grid>("Stage");
            stage.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { if(anim=="hipdance") return; dragging = true; moved = false; dragFrom = e.GetPosition(stage); dragAim = aim; stage.CaptureMouse(); };
            stage.MouseMove += delegate(object o, MouseEventArgs e)
            {
                if (!dragging) return; double dx = e.GetPosition(stage).X - dragFrom.X; if (Math.Abs(dx) > 6) moved = true;
                if (moved) { aim = dragAim + dx / 70; int d = ((int)Math.Round(aim / (Math.PI / 4)) % 8 + 8) % 8; dir = d; compass[d].IsChecked = true; }
            };
            stage.MouseLeftButtonUp += delegate { if (dragging && !moved && !On("TabPose")) { petting = 3; t = 0; } dragging = false; stage.ReleaseMouseCapture(); };

            CompositionTarget.Rendering += delegate(object o, EventArgs e) { Tick(((RenderingEventArgs)e).RenderingTime); };
            Sync();
        }

        bool On(string n) { return ((ToggleButton)Window.FindName(n)).IsChecked == true; }
        void Bind(string name, Action<bool> set)
        {
            var b = F<ToggleButton>(name); RoutedEventHandler h = delegate { if (loading) return; set(b.IsChecked == true); Changed(); };
            b.Checked += h; b.Unchecked += h;
        }
        void Custom() { s.Coat.Id = "custom"; Changed(); }
        void Changed() { Sync(); changed(); }

        /// <summary>Settings -> controls. Also called when the tray menu or the hotkey changed something.</summary>
        public void Sync()
        {
            loading = true;
            if (s.Character != "ditto") dittoPreview = "ditto";
            else if (dittoPreview != "ditto" && !s.DittoForms.Contains(dittoPreview)) dittoPreview = "ditto";
            string activeId = s.Character == "ditto" ? dittoPreview : s.Character;
            var wantBody = PickBody(activeId); if (wantBody != body) { body = wantBody; motion.Use(body); if (!body.Clips.ContainsKey(anim)) SetAnim("idle"); else if (body.Id=="shin" && anim=="lie_loop") SetAnim("sleep"); }
            foreach (var kv in poseButtons) kv.Value.Visibility = body.Clips.ContainsKey(kv.Key) && !(body.Id=="shin" && kv.Key=="lie_loop") && !(kv.Key=="tap_l" && body.Clips.ContainsKey("slash")) ? Visibility.Visible : Visibility.Collapsed;
            F<RadioButton>("Pat" + (int)s.Coat.Pattern).IsChecked = true;
            F<CheckBox>("DarkLink").Visibility = s.Character=="usagiGreen" ? Visibility.Visible : Visibility.Collapsed;
            F<CheckBox>("DarkLink").IsChecked = s.DarkLink;
            F<CheckBox>("White").IsChecked = s.Coat.White; F<CheckBox>("Enabled").IsChecked = s.Enabled; F<CheckBox>("Shading").IsChecked = s.Shading; F<CheckBox>("AvoidText").IsChecked = s.AvoidText; F<CheckBox>("HideFull").IsChecked = s.HideFullscreen; F<CheckBox>("AutoStart").IsChecked = Program.GetAutoStart();
            F<CheckBox>("Toys").IsChecked = s.Toys; F<CheckBox>("Sound").IsChecked = s.Sound; F<Slider>("Volume").Value = s.Volume; F<TextBlock>("VolumeText").Text = s.Volume + "%";
            F<StackPanel>("VolumeBox").IsEnabled = s.Sound; F<StackPanel>("VolumeBox").Opacity = s.Sound ? 1 : .4; foreach (var b in toyButtons) { b.IsEnabled = s.Enabled; b.Opacity = s.Enabled ? 1 : .4; }
            F<RadioButton>(s.Laser ? "PtrLaser" : "PtrNormal").IsChecked = true;
            F<Slider>("Size").Value = s.Size; F<TextBlock>("SizeText").Text = s.Size + " px";
            Paint("ColBase", s.Coat.Base); Paint("ColMark", s.Coat.Mark); Paint("ColMark2", s.Coat.Mark2); Paint("ColEye", s.Coat.Eye);
            F<Button>("ColMark").Visibility = s.Coat.Pattern == Pattern.Solid ? Visibility.Collapsed : Visibility.Visible;
            F<Button>("ColMark2").Visibility = s.Coat.Pattern == Pattern.Calico ? Visibility.Visible : Visibility.Collapsed;
            F<StackPanel>("CatCoatPanel").Visibility = s.IsCat ? Visibility.Visible : Visibility.Collapsed;
            F<Border>("CharNote").Visibility = s.IsCat ? Visibility.Collapsed : Visibility.Visible;
            F<StackPanel>("DittoPanel").Visibility = s.Character == "ditto" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var kv in dittoChecks) kv.Value.IsChecked = s.DittoForms.Contains(kv.Key);
            for (int i = 0; i < chars.Count; i++) chars[i].IsChecked = CharacterInfo.All[i].Id == s.Character;
            for (int i = 0; i < coats.Count; i++) coats[i].IsChecked = Coat.Presets[i].Id == s.Coat.Id;
            Texts(); loading = false;
        }
        void Paint(string n, int rgb) { F<Button>(n).Background = new SolidColorBrush(Rgb(rgb)); }
        static Color Rgb(int c) { return Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c); }

        void Texts()
        {
            Translate(Window);
            F<Button>("Lang").Content = s.Thai ? "English" : "ไทย"; F<Button>("Play").Content = playing ? s.L("หยุด", "Pause") : s.L("เล่น", "Play");
            F<TextBlock>("Status").Text = !s.Enabled ? s.L("ตอนนี้แมวพักอยู่", "The cat is taking a break") : s.L("อยู่บนหน้าจอ ทำอะไรก็ได้ตามใจ", "Out on your screen, doing as she likes");
            foreach (var p in PoseList) { poseButtons[p[0]].Content = s.L(p[1], p[2]); if (p[0] == anim) F<TextBlock>("PoseHint").Text = s.L(p[3], p[4]); }
            for (int i = 0; i < ToyList.Length; i++) ((TextBlock)((StackPanel)toyButtons[i].Content).Children[1]).Text = s.L(ToyList[i][1], ToyList[i][2]);
            for (int i = 0; i < chars.Count; i++)
            {
                var ci3 = CharacterInfo.All[i];
                string n = !ci3.Playable ? "Cat (Original ↗)" : s.L(ci3.Th, ci3.En);
                ((TextBlock)((StackPanel)chars[i].Content).Children[1]).Text = n;
                System.Windows.Automation.AutomationProperties.SetName(chars[i], n);
            }
            foreach (var kv in dittoChecks) { var ci2 = CharacterInfo.Find(kv.Key); kv.Value.Content = s.L(ci2.Th, ci2.En); }
            var ci = CharacterInfo.Find(s.Character); F<TextBlock>("CharNoteText").Text = s.L(ci.RunTh, ci.RunEn);
            for (int i = 0; i < coats.Count; i++) { string n = s.L(Coat.Presets[i].Th, Coat.Presets[i].En); ((TextBlock)((StackPanel)coats[i].Content).Children[1]).Text = n; System.Windows.Automation.AutomationProperties.SetName(coats[i], n); }
        }
        /// <summary>Tag="ไทย|English" on any text or button supplies both languages.</summary>
        void Translate(DependencyObject o)
        {
            var e = o as FrameworkElement; var tag = e == null ? null : e.Tag as string;
            if (tag != null && tag.IndexOf('|') > 0)
            {
                var w = tag.Split('|'); string v = s.L(w[0], w[1]);
                if (e is TextBlock) ((TextBlock)e).Text = v; else if (e is ContentControl) ((ContentControl)e).Content = v;
            }
            foreach (var c in LogicalTreeHelper.GetChildren(o)) if (c is DependencyObject) Translate((DependencyObject)c);
        }

        void ShowTab()
        {
            F<StackPanel>("PageCat").Visibility = On("TabCat") ? Visibility.Visible : Visibility.Collapsed; F<StackPanel>("PageHow").Visibility = On("TabHow") ? Visibility.Visible : Visibility.Collapsed;
            F<StackPanel>("PagePose").Visibility = On("TabPose") ? Visibility.Visible : Visibility.Collapsed;
            petting = 0; playing = true; SetAnim(On("TabPose") ? "idle" : "sit_loop"); Texts();
        }

        void BuildChars()
        {
            foreach (var ch in CharacterInfo.All)
            {
                var info = ch;
                var img = new Image { Height = 76, HorizontalAlignment = HorizontalAlignment.Center };
                if (!info.Playable)
                {
                    // Stylized tribute icon (no cat3d.bin asset bundled in public build)
                    using (var crop = DrawOriginalCatBadge()) img.Source = ToSource(crop);
                }
                else
                {
                    var b3 = PickBody(info.Id); var pose = new Motion(b3);
                    string clip = info.Id == "cat" ? "sit_loop" : "idle";
                    double ang = info.Id == "cat" ? -Math.PI / 4 : 0;
                    for (int i = 0; i < 40; i++) pose.Preview(.05, clip, 0, ang, 0);
                    var coat = info.FixedCoat ?? Coat.Presets[1];
                    using (var crop = new Gdi.Bitmap(180, 214, Gdi.Imaging.PixelFormat.Format32bppPArgb))
                    {
                        using (var g = Gdi.Graphics.FromImage(crop))
                        {
                            float u = info.Id == "cat" || info.Id == "nyaoha" ? 136 : info.Id=="pikachu" ? 126 : info.Id=="momonga" ? 115 : info.Id=="shin" || info.Id=="ciko" ? 122 : info.Id=="iora" ? 116 : info.Id.StartsWith("usagi") ? 132 : info.Id == "rowlet" ? 152 : 148;
                            int yOff = info.Id == "cat" || info.Id == "nyaoha" ? 178 : info.Id=="shin" || info.Id=="ciko" || info.Id=="iora" ? 181 : info.Id.StartsWith("usagi") ? 176 : 166;
                            var pic = studio.Draw(pose, coat, u, 0, 0);
                            g.DrawImageUnscaled(pic, 90 - studio.AX, yOff - studio.AY);
                        }
                        img.Source = ToSource(crop);
                    }
                }
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                var sp = new StackPanel(); sp.Children.Add(img); sp.Children.Add(new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis });
                var b = new RadioButton { Style = (Style)Window.FindResource("Card"), GroupName = "character", Content = sp, Padding = new Thickness(4, 8, 4, 8), Margin = new Thickness(0, 0, 8, 8), HorizontalContentAlignment = HorizontalAlignment.Center };
                if (!info.Playable)
                {
                    b.Click += delegate
                    {
                        F<Border>("CatTributeCard").Visibility = Visibility.Visible;
                        F<Border>("CatTributeCard").BringIntoView();
                        Sync(); // keep active character selected; Cat can never be activated in public build
                    };
                }
                else
                {
                    b.Click += delegate
                    {
                        F<Border>("CatTributeCard").Visibility = Visibility.Collapsed;
                        s.Character = info.Id; Changed();
                    };
                }
                F<UniformGrid>("Chars").Children.Add(b); chars.Add(b);
            }
        }
        static Gdi.Bitmap DrawOriginalCatBadge()
        {
            var bmp = new Gdi.Bitmap(180, 214, Gdi.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Gdi.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = Gdi.Drawing2D.SmoothingMode.AntiAlias;
                // Warm amber oval mat (homage to catcursor.space)
                using (var mat = new Gdi.SolidBrush(Gdi.Color.FromArgb(233, 181, 58)))
                    g.FillEllipse(mat, 22, 140, 136, 46);
                // Tail curl (white outer sticker rim first, then black ink)
                var tailPts = new[] { new Gdi.PointF(118, 154), new Gdi.PointF(142, 150), new Gdi.PointF(152, 132) };
                using (var tRim = new Gdi.Pen(Gdi.Color.White, 22f) { StartCap = Gdi.Drawing2D.LineCap.Round, EndCap = Gdi.Drawing2D.LineCap.Round })
                    g.DrawCurve(tRim, tailPts);
                // White die-cut sticker outline around all body shapes first, then solid black fill so no white seam cuts across chest
                using (var rim = new Gdi.Pen(Gdi.Color.White, 14f) { LineJoin = Gdi.Drawing2D.LineJoin.Round })
                using (var ink = new Gdi.SolidBrush(Gdi.Color.FromArgb(14, 14, 14)))
                {
                    var earL = new[] { new Gdi.PointF(54, 96), new Gdi.PointF(46, 52), new Gdi.PointF(78, 72) };
                    var earR = new[] { new Gdi.PointF(126, 96), new Gdi.PointF(134, 52), new Gdi.PointF(102, 72) };
                    g.DrawPolygon(rim, earL); g.DrawPolygon(rim, earR);
                    g.DrawEllipse(rim, 48, 68, 84, 72); g.DrawEllipse(rim, 54, 108, 72, 62);
                    using (var tInk = new Gdi.Pen(Gdi.Color.FromArgb(14, 14, 14), 10f) { StartCap = Gdi.Drawing2D.LineCap.Round, EndCap = Gdi.Drawing2D.LineCap.Round })
                        g.DrawCurve(tInk, tailPts);
                    g.FillPolygon(ink, earL); g.FillPolygon(ink, earR);
                    g.FillEllipse(ink, 48, 68, 84, 72); g.FillEllipse(ink, 54, 108, 72, 62);
                }
                // Signature golden ring eyes
                using (var eye = new Gdi.Pen(Gdi.Color.FromArgb(233, 181, 58), 4.2f))
                {
                    g.DrawEllipse(eye, 66, 94, 16, 16);
                    g.DrawEllipse(eye, 98, 94, 16, 16);
                }
            }
            return bmp;
        }
        public void ShowCatTribute() { F<Border>("CatTributeCard").Visibility = Visibility.Visible; F<Border>("CatTributeCard").BringIntoView(); }
        void BuildDittoChecks(Action<string> ask)
        {
            var grid = F<UniformGrid>("DittoChecks");
            foreach (var id in CharacterInfo.DittoTargets)
            {
                var cid = id;
                var cb = new CheckBox { Margin = new Thickness(0, 4, 12, 6), Cursor = Cursors.Hand, VerticalContentAlignment = VerticalAlignment.Center };
                RoutedEventHandler h = delegate
                {
                    if (loading) return;
                    if (cb.IsChecked == true) s.DittoForms.Add(cid); else s.DittoForms.Remove(cid);
                    Changed();
                };
                cb.Checked += h; cb.Unchecked += h;
                grid.Children.Add(cb); dittoChecks[cid] = cb;
            }
            F<Button>("DittoNow").Click += delegate
            {
                var enabled = new List<string>();
                foreach (var id in CharacterInfo.DittoTargets) if (s.DittoForms.Contains(id)) enabled.Add(id);
                if (enabled.Count == 0) dittoPreview = "ditto";
                else
                {
                    int idx = enabled.IndexOf(dittoPreview);
                    dittoPreview = enabled[(idx + 1) % enabled.Count];
                }
                poofAt = clock;
                ask("ditto:" + dittoPreview);
                Sync();
            };
            F<Button>("DittoBack").Click += delegate
            {
                dittoPreview = "ditto"; poofAt = clock; ask("revert"); Sync();
            };
            F<Button>("DittoAll").Click += delegate
            {
                bool all = s.DittoForms.Count == CharacterInfo.DittoTargets.Length;
                s.DittoForms.Clear();
                if (!all) foreach (var id in CharacterInfo.DittoTargets) s.DittoForms.Add(id);
                Changed();
            };
        }
        void BuildCoats()
        {
            var catBody = PickBody("cat"); var pose = new Motion(catBody); for (int i = 0; i < 40; i++) pose.Preview(.05, "sit_loop", 0, -Math.PI / 4, 0);
            foreach (var c in Coat.Presets)
            {
                var coat = c; var img = new Image { Height = 74, HorizontalAlignment = HorizontalAlignment.Center };
                using (var crop = new Gdi.Bitmap(180, 214, Gdi.Imaging.PixelFormat.Format32bppPArgb)) { using (var g = Gdi.Graphics.FromImage(crop)) { var pic = studio.Draw(pose, coat, 140, 0, 0); g.DrawImageUnscaled(pic, 78 - studio.AX, 178 - studio.AY); } img.Source = ToSource(crop); }
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                var sp = new StackPanel(); sp.Children.Add(img); sp.Children.Add(new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, FontSize = 12.5, Margin = new Thickness(0, 4, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis });
                var b = new RadioButton { Style = (Style)Window.FindResource("Card"), GroupName = "coat", Content = sp, Padding = new Thickness(2, 8, 2, 7), Margin = new Thickness(0, 0, 8, 8), HorizontalContentAlignment = HorizontalAlignment.Center };
                b.Click += delegate { s.Coat = coat.Clone(); Changed(); };
                F<UniformGrid>("Coats").Children.Add(b); coats.Add(b);
            }
        }
        void BuildToys(Action<string> ask)
        {
            foreach (var t in ToyList)
            {
                string name = t[0]; var kind = (Toy)Enum.Parse(typeof(Toy), name); var img = new Image { Height = 54, HorizontalAlignment = HorizontalAlignment.Center }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                using (var pic = new Gdi.Bitmap(200, 170, Gdi.Imaging.PixelFormat.Format32bppPArgb)) { using (var g = Gdi.Graphics.FromImage(pic)) { float u = kind == Toy.Box || kind == Toy.Cushion ? 130 : 190; for (int half = 0; half < 2; half++) Toys.Draw(g, kind, 100, kind == Toy.Butterfly ? 165 : 135, kind == Toy.Butterfly ? 170 : u, .3, half == 1); } img.Source = ToSource(pic); }
                var sp = new StackPanel(); sp.Children.Add(img); sp.Children.Add(new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, FontSize = 12.5, Margin = new Thickness(0, 2, 0, 0) });
                var b = new Button { Style = (Style)Window.FindResource("Plain"), Content = sp, Padding = new Thickness(2, 6, 2, 7), Margin = new Thickness(0, 0, 8, 0) }; b.Click += delegate { ask(name); }; F<UniformGrid>("ToyButtons").Children.Add(b); toyButtons.Add(b);
            }
        }
        void BuildPoses()
        {
            foreach (var p in PoseList)
            {
                var n = p[0]; var b = new RadioButton { Style = (Style)Window.FindResource("Chip"), GroupName = "pose" };
                b.Click += delegate { playing = true; SetAnim(n); Texts(); }; poseButtons[n] = b; F<WrapPanel>("Poses").Children.Add(b);
            }
        }
        void BuildCompass()
        {
            int[] order = { 5, 4, 3, 6, -1, 2, 7, 0, 1 }; string arrows = "↓↘→↗↑↖←↙"; var byDir = new RadioButton[8];
            foreach (int d in order)
            {
                if (d < 0) { F<UniformGrid>("Compass").Children.Add(new Border()); continue; }
                int dd = d; var b = new RadioButton { Style = (Style)Window.FindResource("Chip"), GroupName = "dir", Content = arrows[d].ToString(), Padding = new Thickness(0, 8, 0, 8), Margin = new Thickness(2), HorizontalContentAlignment = HorizontalAlignment.Center };
                b.Click += delegate { SetDir(dd); }; byDir[d] = b; F<UniformGrid>("Compass").Children.Add(b);
            }
            compass.AddRange(byDir); SetDir(dir);
        }
        void SetDir(int d) { dir = d; aim = angle + Motion.Wrap(d * Math.PI / 4 - angle); compass[d].IsChecked = true; }
        void SetAnim(string n)
        {
            if(anim!="hipdance" && n=="hipdance") { priorDir=dir; SetDir(4); }
            if(anim=="hipdance" && n!="hipdance") SetDir(priorDir);
            foreach(var button in compass) button.IsEnabled=n!="hipdance";
            cueWiggle=n=="iyada";
            anim = n; t = 0; poseButtons[n].IsChecked = true; scrubbing = true; F<Slider>("Scrub").Maximum = body.Clips[n].Frames - 1; F<Slider>("Scrub").Value = 0; scrubbing = false;
        }
        void StepFrame(int d) { playing = false; int n = body.Clips[anim].Frames; t = ((Math.Floor(t) + d) % n + n) % n; Texts(); }

        // ---------------------------------------------------------------- live preview
        void Tick(TimeSpan now)
        {
            if (now == last) return; double dt = Math.Min(.1, (now - last).TotalSeconds); last = now;
            if (!Window.IsVisible || Window.WindowState == WindowState.Minimized) return;
            clock += dt; bool poses = On("TabPose"); if (petting > 0) petting -= dt;
            var a = body.Clips[petting > 0 && !poses ? "purr" : anim];
            bool turning = anim=="hipdance" && t==0 && Math.Abs(Motion.Wrap(aim-angle))>.025;
            if ((playing || !poses) && !turning) t += dt * a.Fps * (poses ? speed : 1);
            if (cueWiggle && poses && playing && t>=.12*a.Frames)
            {
                cueWiggle=false;
                if(s.Sound && s.Volume>0) previewRequest("preview-iyada");
            }
            if (t >= a.Frames + (a.Loop ? 0 : a.Fps * .6)) t = a.Loop ? t % a.Frames : 0;         // one-shots pause briefly, then replay
            int f = Math.Min((int)t, a.Frames - 1);
            if (poses) { scrubbing = true; F<Slider>("Scrub").Value = f; scrubbing = false; F<TextBlock>("FrameText").Text = s.L("เฟรม ", "Frame ") + (f + 1) + " / " + a.Frames; }

            var src = PresentationSource.FromVisual(Window); double k = src == null ? 1 : src.CompositionTarget.TransformToDevice.M11;
            int w = (int)(500 * k), h = (int)(440 * k);
            if (canvas == null || canvas.Width != w)
            {
                if (canvas != null) { gfx.Dispose(); canvas.Dispose(); }
                canvas = new Gdi.Bitmap(w, h, Gdi.Imaging.PixelFormat.Format32bppPArgb); gfx = Gdi.Graphics.FromImage(canvas);
                surface = new WriteableBitmap(w, h, 96 * k, 96 * k, PixelFormats.Pbgra32, null); cat.Source = surface;
            }
            Motion.Spring(ref angle, ref spin, aim, 12, Math.Max(.001, dt)); motion.Preview(Math.Max(.001, dt), a.Name, Math.Min(t, a.Loop ? t : a.Frames - 1), angle, spin); float u = (float)(192 * k);
            string activeId = s.Character == "ditto" ? dittoPreview : s.Character;
            bool dittoFace = s.Character == "ditto" && dittoPreview != "ditto";
            var pic = studio.Draw(motion, s.CoatFor(activeId), u, 0, 0, dittoFace, s.Shading); gfx.Clear(Gdi.Color.Transparent); gfx.DrawImageUnscaled(pic, w / 2 - studio.AX, (int)(h * .74) - studio.AY);
            Fx.Draw(gfx, a.Name, Math.Min(t, a.Frames - .01), a.Frames, motion, clock, w / 2, (int)(h * .74), u);
            float poof = (float)((clock - poofAt) / .48); if (poof > 0f && poof < 1f) Fx.DrawPoof(gfx, poof, w / 2, (int)(h * .74), u);
            gfx.Flush(Gdi.Drawing2D.FlushIntention.Sync);
            var d = canvas.LockBits(new Gdi.Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, Gdi.Imaging.PixelFormat.Format32bppPArgb);
            surface.WritePixels(new Int32Rect(0, 0, w, h), d.Scan0, d.Stride * h, d.Stride); canvas.UnlockBits(d);
            F<System.Windows.Shapes.Ellipse>("Floor").RenderTransform = new TranslateTransform(0, 440 * .24 - 14);
        }
        static BitmapSource ToSource(Gdi.Bitmap b)
        {
            using (var m = new MemoryStream()) { b.Save(m, ImageFormat.Png); m.Position = 0; return BitmapFrame.Create(m, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); }
        }

        // ---------------------------------------------------------------- colour picker
        void Swatch(string name, Func<int> get, Action<int> set)
        {
            var b = F<Button>(name);
            b.Click += delegate { Pick(b, get(), delegate(int c) { set(c); Custom(); }); };
        }
        static Color Hsv(double h, double sat, double v)
        {
            Func<double, byte> f = delegate(double n) { double k = (n + h * 6) % 6; return (byte)Math.Round(255 * (v - v * sat * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k))))); };
            return Color.FromRgb(f(5), f(3), f(1));
        }
        public static void ToHsv(int c, out double h, out double sat, out double v)
        {
            double r = (c >> 16 & 255) / 255.0, g = (c >> 8 & 255) / 255.0, b = (c & 255) / 255.0, mx = Math.Max(r, Math.Max(g, b)), d = mx - Math.Min(r, Math.Min(g, b));
            h = d == 0 ? 0 : mx == r ? ((g - b) / d + 6) % 6 / 6 : mx == g ? ((b - r) / d + 2) / 6 : ((r - g) / d + 4) / 6; sat = mx == 0 ? 0 : d / mx; v = mx;
        }
        void Pick(UIElement at, int start, Action<int> set)
        {
            const double W = 224, H = 150; double h, sv, v; ToHsv(start, out h, out sv, out v);
            var hue = new Border { CornerRadius = new CornerRadius(8) }; var field = new Grid { Width = W, Height = H, ClipToBounds = true, Cursor = Cursors.Cross, Background = Brushes.Transparent };
            var knob = new System.Windows.Shapes.Ellipse { Width = 16, Height = 16, Stroke = Brushes.White, StrokeThickness = 3, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            field.Children.Add(hue);
            field.Children.Add(new Border { CornerRadius = new CornerRadius(8), Background = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), 0) });
            field.Children.Add(new Border { CornerRadius = new CornerRadius(8), Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90) }); field.Children.Add(knob);
            var rainbow = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; for (int i = 0; i <= 6; i++) rainbow.GradientStops.Add(new GradientStop(Hsv(i % 6 / 6.0, 1, 1), i / 6.0));
            var bar = new Slider { Minimum = 0, Maximum = .9999, Value = h, Margin = new Thickness(-9, 10, -9, 6) }; var barBox = new Grid { Width = W }; barBox.Children.Add(new Border { Height = 12, CornerRadius = new CornerRadius(6), Background = rainbow, Margin = new Thickness(0, 4, 0, 0) }); barBox.Children.Add(bar);
            var hex = new TextBox { Width = 92, Padding = new Thickness(8, 5, 8, 5), BorderBrush = (Brush)Window.FindResource("Hair"), HorizontalAlignment = HorizontalAlignment.Left };
            bool busy = false;
            Action<bool> show = delegate(bool push)
            {
                busy = true; hue.Background = new SolidColorBrush(Hsv(h, 1, 1)); var c = Hsv(h, sv, v); knob.Fill = new SolidColorBrush(c); knob.Margin = new Thickness(sv * W - 8, (1 - v) * H - 8, -20, -20);
                int rgb = c.R << 16 | c.G << 8 | c.B; if (!hex.IsKeyboardFocused) hex.Text = "#" + rgb.ToString("X6"); busy = false; if (push) set(rgb);
            };
            Action<MouseEventArgs> move = delegate(MouseEventArgs e) { var p = e.GetPosition(field); sv = Math.Max(0, Math.Min(1, p.X / W)); v = 1 - Math.Max(0, Math.Min(1, p.Y / H)); show(true); };
            field.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { field.CaptureMouse(); move(e); }; field.MouseMove += delegate(object o, MouseEventArgs e) { if (field.IsMouseCaptured) move(e); };
            field.MouseLeftButtonUp += delegate { field.ReleaseMouseCapture(); };
            bar.ValueChanged += delegate { if (!busy) { h = bar.Value; show(true); } };
            hex.TextChanged += delegate { int c; if (!busy && hex.IsKeyboardFocused && Settings.TryHex(hex.Text, out c)) { ToHsv(c, out h, out sv, out v); busy = true; bar.Value = h; busy = false; show(true); } };
            var box = new StackPanel { Margin = new Thickness(14) }; box.Children.Add(field); box.Children.Add(barBox); box.Children.Add(hex); show(false);
            var pop = new Popup
            {
                PlacementTarget = at, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true, VerticalOffset = 4,
                Child = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(14), BorderBrush = (Brush)Window.FindResource("Hair"), BorderThickness = new Thickness(1), Child = box, Margin = new Thickness(0, 0, 12, 14), Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 16, ShadowDepth = 3, Opacity = .18 } }
            };
            pop.IsOpen = true;
        }

        public void SaveShot(string path)
        {
            var root = (FrameworkElement)Window.Content; var k = 1.5; var r = new RenderTargetBitmap((int)(root.ActualWidth * k), (int)(root.ActualHeight * k), 96 * k, 96 * k, PixelFormats.Pbgra32);
            var v = new DrawingVisual(); using (var c = v.RenderOpen()) { var all = new Rect(0, 0, root.ActualWidth, root.ActualHeight); c.DrawRectangle(Brushes.White, null, all); c.DrawRectangle(new VisualBrush(root), null, all); }
            r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(path)) e.Save(f);
        }
        public void Open(string tab) { F<RadioButton>(tab).IsChecked = true; }
        public void Preview(string a) { SetAnim(a); Texts(); }
    }
}
