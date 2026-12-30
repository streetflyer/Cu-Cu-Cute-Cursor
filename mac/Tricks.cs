using System.Collections.Generic;

namespace MeowCursor
{
    sealed partial class MainWindow
    {
        static readonly string[] Wave = { "wave", "โบกมือ", "Wave" }, Cheer = { "cheer", "ชูสองแขน", "Cheer" }, Dance = { "dance", "เต้นอู้อูนานายะฮ่า!", "U-una-na dance!" };
        static readonly Dictionary<string, string[][]> tricks = new Dictionary<string, string[][]>
        {
            { "pikachu", new[] { new[] { "pikadance", "ปิก๊ะ ปิก๊ะ", "Pika steps" }, new[] { "pokeball", "เต้นโปเกบอล", "Poké Ball dance" } } },
            { "momonga", new[] { new[] { "iyada", "ส่ายก้น อิยะ ยาดะ ยาดะ", "Iya yada yada" }, new[] { "startle", "ตกใจ", "Startled" }, new[] { "cry", "ร้องไห้", "Cry" }, new[] { "please", "ชูสองนิ้ว", "Peace signs" } } },
            { "shin", new[] { Wave, new[] { "victory", "ชูสองนิ้ว", "Double peace" }, new[] { "hero", "ท่าฮีโร่", "Hero pose" }, new[] { "hipdance", "เต้นส่ายก้น", "Hip dance" }, new[] { "groove", "เต้นโยก", "Side step" } } },
            { "ciko", new[] { Wave, Cheer } },
            { "iora", new[] { Wave, Cheer, new[] { "giggle", "หัวเราะคิกคัก", "Giggle" }, new[] { "silly", "ทำหน้าทะเล้น", "Silly face" }, new[] { "idea", "คิดออกแล้ว", "Idea" }, new[] { "smelly", "เหม็นจัง", "Strong smell" }, new[] { "spooked", "กลัวความมืด", "Afraid of the dark" } } },
            { "rera", new[] { new[] { "cast", "ร่ายเวท", "Cast a spell" }, new[] { "bird", "แปลงร่างเป็นอีกา", "Turn into a raven" }, new[] { "draw", "วาดรูป", "Draw" }, new[] { "craft", "งานประดิษฐ์", "Craft" }, new[] { "knit", "ถักไหมพรม", "Knit" }, new[] { "scrap", "ทำสมุดภาพ", "Scrapbook" }, Wave, new[] { "buggy", "กลัวแมลง", "Afraid of bugs" } } },
            { "usagi", new[] { Dance } }, { "usagiGreen", new[] { Dance } },
            { "ditto", new[] { new[] { "transform", "แปลงร่างเลย!", "Transform now!" }, new[] { "revert", "กลับเป็นเมตามอน", "Back to Ditto" } } },
        };
        /// <summary>What a character can be asked for in the menu: request, Thai, English.</summary>
        public static string[][] Tricks(string character) { string[][] t; return tricks.TryGetValue(character, out t) ? t : new string[0][]; }
    }
}
