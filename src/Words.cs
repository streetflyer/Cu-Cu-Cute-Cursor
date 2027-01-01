using System.Collections.Generic;

namespace MeowCursor
{
    /// <summary>The words of the settings window, shared by the Windows and the Mac version.</summary>
    sealed partial class MainWindow
    {
        static string Minutes(Settings s) { return s.L(s.CycleMinutes + " นาที", s.CycleMinutes == 1 ? "1 minute" : s.CycleMinutes + " minutes"); }
        /// <summary>For the menu.</summary>
        public static string CycleText(Settings s) { return s.L("สลับตัวละครทุก ", "Change character every ") + Minutes(s); }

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
            new[] { "cast", "ร่ายเวท", "Cast a spell", "วาดไม้กายสิทธิ์เป็นวงแล้วเสกดาวออกมา", "The wand draws a ring of light that bursts into stars" },
            new[] { "bird_in", "แปลงร่างเป็นอีกา", "Turn into a raven", "หมุนตัวในแสงเวทแล้วกลายเป็นอีกาใส่หมวก", "Spins in a cloud of magic and becomes a raven with a hat" },
            new[] { "bird_fly", "อีกาบิน", "Raven flying", "บินตามเมาส์ตอนเป็นอีกา", "Follows your mouse on the wing" },
            new[] { "bird_idle", "อีกาเกาะ", "Raven resting", "เอียงคอมองแล้วกระโดดเบาๆ", "Looks around and hops" },
            new[] { "bird_out", "กลับร่างเดิม", "Turn back", "ขนนกปลิวแล้วกลับมาเป็นเรร่า", "Feathers fly and Rera is back" },
            new[] { "draw", "วาดรูป", "Draw", "นั่งวาดในสมุดสเก็ตช์ เงยหน้ามองแบบบ้าง", "Sketches, looking up now and then" },
            new[] { "craft", "งานประดิษฐ์", "Craft", "พับดาวกระดาษ มีกาวกับกระดาษวางรอบตัว", "Folds a paper star among glue and paper" },
            new[] { "knit", "ถักไหมพรม", "Knit", "ถักผ้าพันคอลายทาง", "Knits something striped" },
            new[] { "scrap", "ทำสมุดภาพ", "Scrapbook", "ติดรูปกับสติกเกอร์ลงสมุด", "Sticks photos and hearts into an album" },
            new[] { "buggy", "กลัวแมลง", "Afraid of bugs", "เจอแมลงแล้วร้องกรี๊ด จากนั้นขี่ไม้กวาดหนี", "Spots a bug, squeals and flies off on the broom" },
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
    }
}
