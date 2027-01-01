using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace MeowCursor
{
    enum PointerStyle { Normal, Laser, Pencil }
    enum Pattern { Solid, Tabby, Calico, Points }

    /// <summary>Everything needed to paint a cat. Colours are 0xRRGGBB.</summary>
    sealed class Coat
    {
        public string Id, Th, En;
        public Pattern Pattern;
        public int Base, Mark, Mark2, Eye;
        public bool White;
        public Look Look;                             // shapes, sizes and colours from the Customise tab; null for none

        public Coat(string id, string th, string en, Pattern p, int b, int m, int m2, int eye, bool white)
        { Id = id; Th = th; En = en; Pattern = p; Base = b; Mark = m; Mark2 = m2; Eye = eye; White = white; }

        public Coat Clone() { return (Coat)MemberwiseClone(); }

        public static readonly Coat[] Presets =
        {
            new Coat("black",   "ดำ",          "Black",         Pattern.Solid,  0x0B0A0B, 0x3A3638, 0x3A3638, 0xE8B13A, false),
            new Coat("orange",  "ส้มลาย",      "Ginger",        Pattern.Tabby,  0xF2953D, 0xB9591B, 0x37302F, 0xFFF6E4, false),
            new Coat("tuxedo",  "ดำถุงเท้าขาว", "Tuxedo",        Pattern.Solid,  0x161416, 0x3A3638, 0x3A3638, 0xA6CF4F, true),
            new Coat("white",   "ขาว",         "White",         Pattern.Solid,  0xF7F1E8, 0xE4DACB, 0x9A8F86, 0x4FA3E0, false),
            new Coat("calico",  "สามสี",       "Calico",        Pattern.Calico, 0xFBF3E6, 0xEE9440, 0x2B2624, 0xE0A030, false),
            new Coat("siamese", "วิเชียรมาศ",   "Siamese",       Pattern.Points, 0xEFE0CA, 0x4E3A30, 0x37302F, 0x5DB4F2, false),
            new Coat("grey",    "เทาสวาด",     "Korat grey",    Pattern.Solid,  0x7D8998, 0x5F6A79, 0x37302F, 0xD4E37A, false),
            new Coat("silver",  "เทาลาย",      "Silver tabby",  Pattern.Tabby,  0xB4BBC2, 0x59616C, 0x37302F, 0xFFF6E4, true),
            new Coat("brown",   "น้ำตาลลาย",    "Brown tabby",   Pattern.Tabby,  0x9C7350, 0x4A3222, 0x37302F, 0xF3D57A, false),
            new Coat("cream",   "ครีม",        "Cream",         Pattern.Tabby,  0xF4D8AC, 0xD9A566, 0x37302F, 0xFFFFFF, false),
        };
    }

    /// <summary>Selectable character metadata.</summary>
    sealed class CharacterInfo
    {
        public readonly string Id, Th, En, Resource, RunTh, RunEn;
        public readonly bool InkRim;
        public readonly Coat FixedCoat;

        public CharacterInfo(string id, string th, string en, string res, bool inkRim, Coat fixedCoat, string runTh, string runEn)
        { Id = id; Th = th; En = en; Resource = res; InkRim = inkRim; FixedCoat = fixedCoat; RunTh = runTh; RunEn = runEn; }

        public static readonly CharacterInfo[] All =
        {
#if !PUBLIC_RELEASE
            new CharacterInfo("cat", "แมว", "Cat", "cat3d.bin", false, null,
                "วิ่งสี่ขาสุดพริ้ว เลือกสีและลายขนได้เอง", "Agile cat run with 10 coats and custom colour mixer"),
#endif
            new CharacterInfo("chiikawa", "ชิอิคาวะ", "Chiikawa", "chiikawa3d.bin", true,
                new Coat("chiikawa", "ชิอิคาวะ", "Chiikawa", Pattern.Solid, 0xFFFDF9, 0xFFFDF9, 0x372218, 0x372218, false),
                "วิ่งเตาะแตะขี้กลัว ยกแขนโบกข้างแก้มพร้อมสีหน้าร้องไห้/ตกใจ",
                "Timid rapid waddle with flailing arms and classic crying/panic/happy faces"),
            new CharacterInfo("hachiware", "ฮาจิวาเระ", "Hachiware", "hachiware3d.bin", true,
                new Coat("hachiware", "ฮาจิวาเระ", "Hachiware", Pattern.Calico, 0xFFFDF9, 0x86B1C8, 0x372218, 0x372218, false),
                "วิ่งกระฉับกระเฉงแกว่งแขนและหางฟ้า พร้อมตาเป็นประกายและรอยยิ้มสดใส",
                "Eager rhythmic trot with pumping arms, wagging blue tail, and sparkle/happy faces"),
            new CharacterInfo("usagiGreen", "อุซางิ • ลิงก์", "Usagi • Link", "usagiGreen3d.bin", true,
                new Coat("usagiGreen", "ลิงก์", "Link", Pattern.Calico, 0xF9F1BE, 0xF9C6CE, 0x372218, 0x372218, false),
                "สกินชุดเขียวพร้อมหมวก ดาบ และโล่ เลือกอุซางิเพื่อกลับชุดเดิม", "Green tunic, cap, sword and shield. Select Usagi to switch back."),
            new CharacterInfo("usagi", "อุซางิ", "Usagi", "usagi3d.bin", true,
                new Coat("usagi", "อุซางิ", "Usagi", Pattern.Calico, 0xF9F1BE, 0xF9C6CE, 0x372218, 0x372218, false),
                "กระโดดพุ่งสุดป่วน กางแขนไปข้างหลัง หูกระต่ายปลิวลม พร้อมสีหน้าอุซางิครบ 5 แบบ",
                "Chaotic springy bunny bound with streaming ears and all 5 official Usagi expressions"),
            new CharacterInfo("nyaoha", "เนียวฮะ", "Nyaoha", "nyaoha3d.bin", true,
                new Coat("nyaoha", "เนียวฮะ", "Nyaoha", Pattern.Solid, 0xD5EFBF, 0x65B13C, 0x2A581B, 0xE04B8B, false),
                "แมวใบไม้สุดน่ารัก วิ่งสี่ขาพริ้วเหมือนแมว พร้อมหน้ากากใบไม้และตาชมพูแวววาว",
                "Playful grass kitten with agile cat movement, 4-petal leaf mask, and glossy pink eyes"),
            new CharacterInfo("rowlet", "โมคุโร่", "Rowlet", "rowlet3d.bin", true,
                new Coat("rowlet", "โมคุโร่", "Rowlet", Pattern.Solid, 0xEBC8A6, 0x25AC79, 0xE47C41, 0x2E2522, false),
                "นกฮูกกลมเดินเตาะแตะ กางปีกเขียวมรกตบินไล่เมาส์ หมุนหัว 180 องศา และงีบสังเคราะห์แสง",
                "Round owl orb that waddles, spreads emerald wings to fly, swivels its head 180°, and naps"),
            new CharacterInfo("pikachu", "พิคาชู", "Pikachu", "pikachu3d.bin", true,
                new Coat("pikachu","พิคาชู","Pikachu",Pattern.Solid,0xFFEA49,0x7D4221,0xDC163B,0x171216,false),
                "ยกเท้าสลับ หรือเท้าเอวหมุนตัวพร้อมโปเกบอลเด้งบนหัว",
                "Quick steps or a hip sway with a bouncing Poké Ball."),
            new CharacterInfo("momonga", "โมมองกะ", "Momonga", "momonga3d.bin", true,
                new Coat("momonga","โมมองกะ","Momonga",Pattern.Solid,0xFFFFFF,0xB4DDFA,0xFFC2D0,0x382127,false),
                "หางฟูเด้งตามจังหวะก้าว เลือกส่ายก้น ตกใจ ชูสองนิ้ว หรือร้องไห้ที่เมนูข้างนาฬิกา",
                "A bouncing tail. Choose the wiggle, startled pose, peace signs or crying from the tray."),
            new CharacterInfo("shin", "ชินจัง", "Shin-chan", "shin3d.bin", true,
                new Coat("shin", "ชินจัง", "Shin-chan", Pattern.Solid, 0xF5B88A, 0xD62835, 0xFFDA60, 0x211B23, false),
                "เดินโยกไหล่ วิ่งยกเข่า คลิกซ้ายเพื่อโบกมือ หรือเลือกท่าโพสในหน้าท่าทาง",
                "Bouncy steps and high knees. Left click nearby to wave, or choose a pose."),
            new CharacterInfo("ciko", "ซิโกะ", "Ciko", "ciko3d.bin", true,
                new Coat("ciko", "ซิโกะ", "Ciko", Pattern.Calico, 0xDDD1F1, 0x9182BD, 0xFAF6FD, 0x2A2433, false),
                "แมวม่วงหน้านิ่งผูกโบว์แดง เดินสองขา ย่องสี่ขา คลิกขวาที่ไอคอนเพื่อให้โบกมือหรือชูสองแขน",
                "Cool lilac cat in a red bow tie. Walks tall, stalks on all fours, waves and cheers."),
            new CharacterInfo("iora", "ไอโอร่า", "Iora", "iora3d.bin", true,
                new Coat("iora", "ไอโอร่า", "Iora", Pattern.Solid, 0xFDD8BD, 0xF198B2, 0xCBB9EB, 0x322126, false),
                "เด็กหญิงในเสื้อกันฝนกระต่ายสีมุก ขี้เล่น หัวเราะคิกคัก กลัวความมืด และไม่ชอบกลิ่นแรง",
                "A girl in a pearly bunny raincoat. Giggles, sneaks up on you, has bright ideas, fears the dark and flees strong smells."),
            new CharacterInfo("rera", "เรร่า", "Rera", "rera3d.bin", true,
                new Coat("rera", "เรร่า", "Rera", Pattern.Solid, 0xFBD5B8, 0x3E404C, 0x3569C4, 0x2B1E22, false),
                "แม่มดน้อยช่างประดิษฐ์ ขี่ไม้กวาดตามเมาส์ ร่ายเวท แปลงร่างเป็นอีกา ชอบวาดรูปและถักไหมพรม แต่กลัวแมลง เมาส์กลายเป็นดินสอเมื่ออยู่กับเธอ",
                "A young witch who loves making things. Follows you on a broom, casts spells, turns into a raven, and is afraid of bugs. Your pointer becomes a pencil."),
            new CharacterInfo("ditto", "เมตามอน", "Ditto", "ditto3d.bin", true,
                new Coat("ditto", "เมตามอน", "Ditto", Pattern.Solid, 0xB68EE4, 0x986FD0, 0xF18377, 0x342118, false),
                "เยลลี่ม่วงเด้งดึ๋งสไตล์ Pokopia แปลงร่างเป็นตัวละครอื่นที่ติ๊กเลือกไว้ได้ แต่ยังเป็นหน้าเมตามอน •‿•",
                "Squishy Pokopia jelly that transforms into any checked character while keeping Ditto's •‿• face"),
        };

#if PUBLIC_RELEASE
        public static readonly string[] DittoTargets = { "chiikawa", "hachiware", "usagi", "usagiGreen", "nyaoha", "rowlet", "pikachu", "momonga", "shin", "ciko", "iora", "rera" };
#else
        public static readonly string[] DittoTargets = { "cat", "chiikawa", "hachiware", "usagi", "usagiGreen", "nyaoha", "rowlet", "pikachu", "momonga", "shin", "ciko", "iora", "rera" };
#endif

        public static CharacterInfo Find(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            for (int i = 0; i < All.Length; i++) if (All[i].Id == Settings.DefaultCharacter) return All[i];
            return All[0];
        }
    }

    /// <summary>Gives every character a turn, in the order of the settings window.</summary>
    sealed class Cycler
    {
        double waited; string who; int minutes;
        /// <summary>True when the next character was just chosen. A turn starts again when somebody is picked by hand or the time is changed, and stands still while nobody is out. "Hold" puts off the change.</summary>
        public bool Tick(Settings s, double seconds, bool hold)
        {
            if (!s.Cycle || who != s.Character || minutes != s.CycleMinutes) { waited = 0; who = s.Character; minutes = s.CycleMinutes; return false; }
            if (!s.Enabled) return false;
            waited += seconds; if (waited < minutes * 60 || hold) return false;
            var all = CharacterInfo.All; int i = Array.FindIndex(all, delegate(CharacterInfo c) { return c.Id == who; });
            s.Character = who = all[(i + 1) % all.Length].Id; waited = 0; return true;
        }
    }

    sealed class Settings
    {
#if PUBLIC_RELEASE
        public static readonly bool IsPublic = true;
        public const string DefaultCharacter = "usagiGreen";
#else
        public static readonly bool IsPublic = false;
        public const string DefaultCharacter = "cat";
#endif
        public const string OriginalUrl = "https://www.catcursor.space/";
        public const string AuthorXUrl = "https://x.com/0xbobaa";

        public bool DarkLink;
        static readonly Coat Shadow = new Coat("darkLink","ดาร์กลิงก์","Dark Link",Pattern.Calico,0x4B5458,0x41494D,0x121418,0xFF243B,false);
        public bool Enabled = true, Toys = true, Sound = true, Laser = true, HideFullscreen = true, JumpOffText = false, FadeOnText = false, Shading = true, Thai = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "th";
        public const string PencilFan = "rera";       // who brings a pointer of her own
        public bool Pencil = false;                   // the pencil for everybody else; goes before Laser
        public PointerStyle FanPointer = PointerStyle.Pencil;       // kept apart, so that the other choice is still there when she leaves
        /// <summary>The pointer that goes with the chosen character.</summary>
        public PointerStyle Pointing
        {
            get { return Character == PencilFan ? FanPointer : Pencil ? PointerStyle.Pencil : Laser ? PointerStyle.Laser : PointerStyle.Normal; }
            set { if (Character == PencilFan) FanPointer = value; else { Pencil = value == PointerStyle.Pencil; if (!Pencil) Laser = value == PointerStyle.Laser; } }
        }
        public bool Cycle = false;                    // everybody gets a turn
        public int CycleMinutes = 10;                 // how long a turn lasts
        public int TextOpacity = 35;                  // in percent, while she stands on text and FadeOnText is on
        public int Volume = 50;                       // of her voice, 0-100
        public int Size = 88;                         // height of a standing cat in px at 100% scaling
        public string Character = DefaultCharacter;
        public HashSet<string> DittoForms = new HashSet<string>(CharacterInfo.DittoTargets);
        public Coat Coat = Coat.Presets[0].Clone();

        public const int MinSize = 48, MaxSize = 200, MinOpacity = 10, MaxOpacity = 90, MinCycle = 1, MaxCycle = 120;
        public bool IsCat { get { return Character == "cat"; } }
        public Coat ActiveCoat { get { return CoatFor(Character); } }
        public Coat CoatFor(string id) { if (DarkLink && id=="usagiGreen") return Shadow; var info = CharacterInfo.Find(id); return info.FixedCoat == null ? Coat : looks.ContainsKey(id) ? Dressed(info) : info.FixedCoat; }

        Dictionary<string, Look> looks = new Dictionary<string, Look>(); Dictionary<string, Coat> dressed = new Dictionary<string, Coat>();       // by character
        /// <summary>A copy that may be changed; SetLook puts it back. Null or an empty look means as the character was made.</summary>
        public Look LookFor(string id) { Look l; return looks.TryGetValue(id, out l) ? l.Clone() : new Look(); }
        public void SetLook(string id, Look look) { dressed.Remove(id); if (look == null || look.Empty) looks.Remove(id); else looks[id] = look.Clone(); }
        Coat Dressed(CharacterInfo info)
        {
            Coat c; if (dressed.TryGetValue(info.Id, out c)) return c;
            var l = looks[info.Id]; c = info.FixedCoat.Clone(); c.Look = l; c.Base = l.Colour("fur") ?? c.Base; c.Mark = l.Colour("patch") ?? c.Mark; c.Mark2 = l.Colour("pale") ?? c.Mark2;
            return dressed[info.Id] = c;
        }
        public Settings Clone() { var s = (Settings)MemberwiseClone(); s.looks = new Dictionary<string, Look>(looks); s.dressed = new Dictionary<string, Coat>(); s.Coat = Coat.Clone(); s.DittoForms = new HashSet<string>(DittoForms); return s; }
        public string L(string th, string en) { return Thai ? th : en; }

        public static string DefaultPath
        { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Cu-Cu-Cute-Cursor", "settings.ini"); } }

        public string Serialize()
        {
            var df = new List<string>();
            foreach (var id in CharacterInfo.DittoTargets) if (DittoForms.Contains(id)) df.Add(id);
            var lines = new List<string>(new[] {
                "darkLink=" + DarkLink, "enabled=" + Enabled, "toys=" + Toys, "sound=" + Sound, "volume=" + Volume, "laser=" + Laser, "pencil=" + Pencil, "fanPointer=" + FanPointer, "hideFullscreen=" + HideFullscreen, "jumpOffText=" + JumpOffText, "fadeOnText=" + FadeOnText, "textOpacity=" + TextOpacity, "cycle=" + Cycle, "cycleMinutes=" + CycleMinutes, "shading=" + Shading, "thai=" + Thai, "size=" + Size,
                "character=" + Character, "dittoForms=" + string.Join(",", df.ToArray()),
                "coat=" + Coat.Id, "pattern=" + Coat.Pattern, "base=" + Coat.Base.ToString("X6"), "mark=" + Coat.Mark.ToString("X6"),
                "mark2=" + Coat.Mark2.ToString("X6"), "eye=" + Coat.Eye.ToString("X6"), "white=" + Coat.White });
            foreach (var c in CharacterInfo.All) if (looks.ContainsKey(c.Id)) lines.Add("look." + c.Id + "=" + looks[c.Id]);
            return string.Join("\r\n", lines.ToArray());
        }

        /// <summary>Unknown or broken lines are ignored, so a damaged file just falls back to defaults.</summary>
        public static Settings Parse(string text)
        {
            var s = new Settings();
            var d = new Dictionary<string, string>();
            foreach (var line in text.Split('\n'))
            {
                int i = line.IndexOf('=');
                if (i > 0) d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
            }
            Bool(d, "darkLink", ref s.DarkLink); Bool(d, "enabled", ref s.Enabled); Bool(d, "toys", ref s.Toys); Bool(d, "sound", ref s.Sound); Bool(d, "laser", ref s.Laser); Bool(d, "pencil", ref s.Pencil);
            Bool(d, "jumpOffText", ref s.JumpOffText); Bool(d, "fadeOnText", ref s.FadeOnText);       // an earlier avoidText=True is ignored on purpose: both start switched off
            Bool(d, "cycle", ref s.Cycle); Bool(d, "hideFullscreen", ref s.HideFullscreen); Bool(d, "shading", ref s.Shading); Bool(d, "thai", ref s.Thai); Bool(d, "white", ref s.Coat.White);
            string v; int n; Pattern p; PointerStyle ps;
            if (d.TryGetValue("fanPointer", out v) && Enum.TryParse(v, out ps) && Enum.IsDefined(typeof(PointerStyle), ps)) s.FanPointer = ps;
            if (d.TryGetValue("size", out v) && int.TryParse(v, out n)) s.Size = Math.Max(MinSize, Math.Min(MaxSize, n));
            if (d.TryGetValue("textOpacity", out v) && int.TryParse(v, out n)) s.TextOpacity = Math.Max(MinOpacity, Math.Min(MaxOpacity, n));
            if (d.TryGetValue("cycleMinutes", out v) && int.TryParse(v, out n)) s.CycleMinutes = Math.Max(MinCycle, Math.Min(MaxCycle, n));
            if (d.TryGetValue("volume", out v) && int.TryParse(v, out n)) s.Volume = Math.Max(0, Math.Min(100, n));
            if (d.TryGetValue("character", out v)) s.Character = CharacterInfo.Find(v).Id;
            if (d.TryGetValue("dittoForms", out v))
            {
                s.DittoForms.Clear();
                foreach (var part in v.Split(','))
                {
                    var p2 = part.Trim();
                    if (Array.IndexOf(CharacterInfo.DittoTargets, p2) >= 0) s.DittoForms.Add(p2);
                }
            }
            if (d.TryGetValue("coat", out v)) s.Coat.Id = v;
            if (d.TryGetValue("pattern", out v) && Enum.TryParse(v, out p) && Enum.IsDefined(typeof(Pattern), p)) s.Coat.Pattern = p;
            foreach (var c in CharacterInfo.All) if (d.TryGetValue("look." + c.Id, out v)) s.SetLook(c.Id, Look.Parse(v));
            Hex(d, "base", ref s.Coat.Base); Hex(d, "mark", ref s.Coat.Mark); Hex(d, "mark2", ref s.Coat.Mark2); Hex(d, "eye", ref s.Coat.Eye);
            return s;
        }
        static void Bool(Dictionary<string, string> d, string k, ref bool b) { string v; bool r; if (d.TryGetValue(k, out v) && bool.TryParse(v, out r)) b = r; }
        static void Hex(Dictionary<string, string> d, string k, ref int c) { string v; int r; if (d.TryGetValue(k, out v) && TryHex(v, out r)) c = r; }
        public static bool TryHex(string v, out int rgb)
        {
            v = v.Trim().TrimStart('#');
            return int.TryParse(v, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb) && v.Length == 6;
        }

        public static Settings Load(string path)
        {
            try
            {
                if (File.Exists(path)) return Parse(File.ReadAllText(path));
                // Seamless migration if upgrading from the earlier names of the app
                if (path == DefaultPath)
                {
                    var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                    foreach (var old in new[] { "TheThingCursor", "MeowCursorGreen", "MeowCursor" })
                    {
                        var p = Path.Combine(appData, old, "settings.ini");
                        if (File.Exists(p)) return Parse(File.ReadAllText(p));
                    }
                }
                return new Settings();
            }
            catch (IOException) { return new Settings(); }
            catch (UnauthorizedAccessException) { return new Settings(); }
        }
        public void Save(string path)
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, Serialize()); }
            catch (IOException) { }                      // losing a preference is better than crashing a cursor
            catch (UnauthorizedAccessException) { }
        }
    }
}
