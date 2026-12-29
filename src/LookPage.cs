using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MeowCursor
{
    /// <summary>The Customise tab: shapes, sizes and colours of the chosen character. What it offers depends on what the character's model brings.</summary>
    sealed partial class MainWindow
    {
        // slot, Thai, English, the colours that belong to it; the slots of the face can also change size
        static readonly string[][] LookList =
        {
            new[] { "costume", "ชุด", "Costume", "outfit", "trim", "trousers", "shoes" },
            new[] { "hair", "ทรงผม", "Hair", "hair" },
            new[] { "eye", "ตา", "Eyes", "eye" },
            new[] { "brow", "คิ้ว", "Eyebrows", "brow" },
            new[] { "lash", "ขนตา", "Eyelashes" },
            new[] { "nose", "จมูก", "Nose", "nose" },
            new[] { "mouth", "ปาก", "Mouth", "mouth" },
        };
        static readonly string[] BodyColours = { "fur", "patch", "pale", "skin", "cheek", "earIn" };
        static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            { "fur", "สีตัว|Body" }, { "patch", "ลาย|Markings" }, { "pale", "ท้องและปาก|Belly" }, { "skin", "สีผิว|Skin" }, { "cheek", "แก้ม|Cheeks" }, { "earIn", "ในหูและอุ้งเท้า|Ears and paws" },
            { "outfit", "ชุด|Outfit" }, { "trim", "ขอบและลาย|Trim" }, { "trousers", "กางเกง|Trousers" }, { "shoes", "รองเท้า|Shoes" }, { "colour", "สี|Colour" },
            { "own", "แบบเดิม|Original" }, { "none", "ไม่มี|None" }, { "ciko costume own", "โบว์|Bow tie" }, { "iora costume own", "กันฝนกระต่าย|Bunny raincoat" }, { "ciko lash own", "เปลือกตาเรียบ|Flat eyelids" },
            { "rera costume own", "ชุดแม่มด|Witch robe" }, { "flyer", "นักบิน|Flying robe" }, { "bunny", "หมวกกระต่าย|Bunny hat" }, { "ballet", "บัลเลต์|Ballet" }, { "tracksuit", "ชุดวอร์ม|Tracksuit" }, { "artist", "จิตรกร|Artist" }, { "pyjamas", "ชุดนอน|Pyjamas" }, { "hoodie", "ฮู้ดดี้|Hoodie" }, { "raincoat", "กันฝนกระต่าย|Bunny raincoat" },
            { "wavy", "ลอน|Wavy" }, { "bob", "บ๊อบ|Bob" }, { "ponytail", "หางม้า|Ponytail" }, { "braids", "ถักเปีย|Braids" },
            { "bell", "กระดิ่ง|Bell collar" }, { "scarf", "ผ้าพันคอ|Scarf" }, { "sweater", "สเวตเตอร์|Sweater" }, { "cape", "ผ้าคลุม|Cape" }, { "frog", "กันฝนกบ|Frog raincoat" }, { "bear", "กันฝนหมี|Bear raincoat" }, { "dress", "เดรสดาว|Star dress" }, { "pinafore", "เอี๊ยมยีนส์|Denim pinafore" },
            { "tuft", "จุก|Tuft" }, { "fringe", "หน้าม้า|Fringe" }, { "swept", "ปัดข้าง|Side-swept" }, { "mohawk", "โมฮอว์ก|Mohawk" }, { "curls", "หยิก|Curls" }, { "long", "ยาว|Long" }, { "parted", "แสกกลาง|Middle parting" }, { "pigtails", "ผมแกละ|Pigtails" }, { "buns", "มวยคู่|Two buns" },
            { "round", "กลมโต|Big and round" }, { "tall", "รี|Tall" }, { "almond", "ตาแมว|Cat eyes" }, { "sleepy", "ง่วง|Sleepy" }, { "star", "ดาว|Starry" },
            { "soft", "นุ่ม|Soft" }, { "arch", "โค้ง|Arched" }, { "flat", "ตรง|Straight" }, { "bold", "หนา|Bold" }, { "cross", "ดุ|Cross" }, { "worried", "กังวล|Worried" }, { "dots", "จุด|Dots" },
            { "wing", "ปีก|Winged" }, { "three", "สามเส้น|Three" }, { "lash long", "ยาวงอน|Long" }, { "lower", "บนและล่าง|Top and bottom" },
            { "button", "กระดุม|Button" }, { "triangle", "สามเหลี่ยม|Triangle" }, { "heart", "หัวใจ|Heart" }, { "dot", "จุดเล็ก|Tiny" }, { "wide", "กว้าง|Wide" },
            { "smile", "ยิ้ม|Smile" }, { "small", "ยิ้มเล็ก|Little smile" }, { "cat", "ปากแมว|Cat mouth" }, { "grin", "ยิ้มกว้าง|Big grin" }, { "pout", "จู๋|Pout" }, { "fang", "เขี้ยว|Little fang" }, { "tongue", "แลบลิ้น|Tongue out" },
        };

        sealed class LookRow { public StackPanel Box; public string Slot; public WrapPanel Chips, Colours; public readonly Dictionary<string, Button> Swatches = new Dictionary<string, Button>(); public Slider Size; public TextBlock Percent; }
        readonly List<LookRow> lookRows = new List<LookRow>(); string lookFor;

        void BuildLook()
        {
            F<Button>("LookReset").Click += delegate { s.SetLook(LookId, null); Changed(); };
            F<StackPanel>("LookRows").Children.Add(LookBox(null, "สี|Colours", false));
            foreach (var l in LookList) F<StackPanel>("LookRows").Children.Add(LookBox(l[0], l[1] + "|" + l[2], l[0] != "costume" && l[0] != "hair"));
        }
        StackPanel LookBox(string slot, string title, bool sized)
        {
            var row = new LookRow { Slot = slot, Box = new StackPanel(), Chips = new WrapPanel(), Colours = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) } }; lookRows.Add(row);
            row.Box.Children.Add(new TextBlock { Style = (Style)Window.FindResource("H"), Margin = new Thickness(0, 18, 0, 10), Tag = title }); row.Box.Children.Add(row.Chips);
            if (sized)
            {
                row.Percent = new TextBlock { Width = 48, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)Window.FindResource("Soft") };
                row.Size = new Slider { Minimum = Look.MinSize, Maximum = Look.MaxSize, SmallChange = 5, LargeChange = 10, IsSnapToTickEnabled = true, TickFrequency = 5 };
                row.Size.ValueChanged += delegate { if (!loading) { var look = s.LookFor(LookId); look.SetSize(slot, (int)Math.Round(row.Size.Value)); s.SetLook(LookId, look); Changed(); } };
                var line = new DockPanel { Margin = new Thickness(0, 2, 0, 0) }; var name = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0), Tag = "ขนาด|Size" };
                DockPanel.SetDock(name, Dock.Left); DockPanel.SetDock(row.Percent, Dock.Right); line.Children.Add(name); line.Children.Add(row.Percent); line.Children.Add(row.Size); row.Box.Children.Add(line);
            }
            var names = new List<string>(); if (slot == null) names.AddRange(BodyColours); else foreach (var l in LookList) if (l[0] == slot) for (int i = 3; i < l.Length; i++) names.Add(l[i]);
            foreach (var z in names) { var b = ColourButton(z, names.Count == 1 ? "colour" : z); row.Swatches[z] = b; row.Colours.Children.Add(b); }
            row.Box.Children.Add(row.Colours); return row.Box;
        }

        /// <summary>The character that is being dressed: the one Ditto turned into, or the chosen one.</summary>
        string LookId { get { return body.Id; } }
        static string Word(params string[] keys) { string v; foreach (var k in keys) if (Words.TryGetValue(k, out v)) return v; return keys[keys.Length - 1]; }
        static string TitleOf(string slot) { foreach (var l in LookList) if (l[0] == slot) return l[1] + "|" + l[2]; return "สี|Colours"; }

        /// <summary>Settings -> controls. Runs while loading is true.</summary>
        void SyncLook()
        {
            var look = s.LookFor(LookId); var w = body.Wardrobe; var info = CharacterInfo.Find(LookId); bool fresh = lookFor != LookId; lookFor = LookId;
            bool dark = LookId == "usagiGreen" && s.DarkLink; var zones = dark || info.FixedCoat == null ? new Dictionary<string, int>() : body.Colours(info.FixedCoat); if (w != null) foreach (var z in w.Zones(look)) zones[z.Key] = z.Value;
            F<TextBlock>("LookName").Text = s.L(info.Th, info.En); F<Button>("LookReset").Visibility = look.Empty ? Visibility.Collapsed : Visibility.Visible;
            F<TextBlock>("LookNote").Visibility = w == null ? Visibility.Visible : Visibility.Collapsed;
            F<TextBlock>("LookNote").Text = dark ? s.L("ปิดดาร์กลิงก์ก่อนเพื่อเปลี่ยนสี", "Turn Dark Link off to change the colours.") : s.L("ตัวละครนี้เปลี่ยนได้เฉพาะสี ซิโกะ ไอโอร่า และเรร่าเปลี่ยนชุด ทรงผม และใบหน้าได้", "Only colours can change on this character. Ciko, Iora and Rera also have costumes, hair and faces to choose from.");
            foreach (var row in lookRows)
            {
                var options = row.Slot == null || w == null ? new List<string>() : w.Options(row.Slot);
                if (fresh) FillChips(row, options);
                if (options.Count > 0) { string now = w.Chosen(row.Slot, look); foreach (RadioButton b in row.Chips.Children) b.IsChecked = (string)b.DataContext == now; }
                if (row.Size != null)
                {
                    row.Size.Value = look.Size(row.Slot); row.Percent.Text = look.Size(row.Slot) + "%"; bool bare = options.Count > 0 && w.Chosen(row.Slot, look) == "none";
                    ((UIElement)row.Size.Parent).Visibility = bare ? Visibility.Collapsed : Visibility.Visible;
                }
                bool any = false;
                foreach (var kv in row.Swatches)
                {
                    int own; bool has = zones.TryGetValue(kv.Key, out own); any |= has; kv.Value.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
                    if (has) { int c = look.Colour(kv.Key) ?? own; kv.Value.DataContext = c; kv.Value.Background = new SolidColorBrush(Rgb(c)); }
                }
                row.Box.Visibility = options.Count > 0 || row.Slot == null && any ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        void FillChips(LookRow row, List<string> options)
        {
            row.Chips.Children.Clear();
            foreach (var o in options)
            {
                string option = o, slot = row.Slot; var b = new RadioButton { Style = (Style)Window.FindResource("Chip"), GroupName = "look " + slot, DataContext = option, Tag = Word(LookId + " " + slot + " " + option, slot + " " + option, option) };
                System.Windows.Automation.AutomationProperties.SetHelpText(b, s.L(TitleOf(slot).Split('|')[0], TitleOf(slot).Split('|')[1]));
                b.Click += delegate { var look = s.LookFor(LookId); look.SetPick(slot, option == body.Wardrobe.Options(slot)[0] ? null : option); s.SetLook(LookId, look); Changed(); };
                row.Chips.Children.Add(b);
            }
        }
        Button ColourButton(string zone, string word)
        {
            var b = new Button { Style = (Style)Window.FindResource("Swatch"), Tag = Word(word) };
            Action<int?> set = delegate(int? c) { var look = s.LookFor(LookId); look.SetColour(zone, c); s.SetLook(LookId, look); Changed(); };
            b.Click += delegate { Pick(b, (int)b.DataContext, delegate(int c) { set(c); }, delegate { set(null); }); };
            return b;
        }
    }
}
