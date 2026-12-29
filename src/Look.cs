using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MeowCursor
{
    /// <summary>What someone chose for one character: a shape for each slot, sizes in percent and colours. Anything left out stays as the character was made.</summary>
    sealed class Look
    {
        public const int MinSize = 60, MaxSize = 150;
        readonly SortedDictionary<string, string> pick = new SortedDictionary<string, string>(StringComparer.Ordinal);
        readonly SortedDictionary<string, int> size = new SortedDictionary<string, int>(StringComparer.Ordinal), colour = new SortedDictionary<string, int>(StringComparer.Ordinal);
        string text;

        public bool Empty { get { return pick.Count + size.Count + colour.Count == 0; } }
        public string Pick(string slot) { string v; return pick.TryGetValue(slot, out v) ? v : null; }
        public int Size(string slot) { int v; return size.TryGetValue(slot, out v) ? v : 100; }
        public int? Colour(string zone) { int v; return colour.TryGetValue(zone, out v) ? v : (int?)null; }
        public void SetPick(string slot, string option) { text = null; if (option == null) pick.Remove(slot); else pick[slot] = option; }
        public void SetSize(string slot, int percent) { text = null; percent = Math.Max(MinSize, Math.Min(MaxSize, percent)); if (percent == 100) size.Remove(slot); else size[slot] = percent; }
        public void SetColour(string zone, int? rgb) { text = null; if (rgb == null) colour.Remove(zone); else colour[zone] = rgb.Value & 0xFFFFFF; }
        public Look Clone() { return Parse(ToString()); }

        /// <summary>eye=round;eye%120;hair#FFC857. Two looks with the same text are the same look.</summary>
        public override string ToString()
        {
            if (text != null) return text;
            var l = new List<string>();
            foreach (var p in pick) l.Add(p.Key + "=" + p.Value);
            foreach (var p in size) l.Add(p.Key + "%" + p.Value.ToString(CultureInfo.InvariantCulture));
            foreach (var p in colour) l.Add(p.Key + "#" + p.Value.ToString("X6"));
            return text = string.Join(";", l.ToArray());
        }
        /// <summary>Parts that make no sense are skipped.</summary>
        public static Look Parse(string v)
        {
            var look = new Look();
            foreach (var part in v.Split(';'))
            {
                int i = part.IndexOfAny(new[] { '=', '%', '#' }), n; if (i <= 0 || i == part.Length - 1) continue;
                string key = part.Substring(0, i).Trim(), what = part.Substring(i + 1).Trim(); if (!Plain(key)) continue;
                if (part[i] == '=') { if (Plain(what)) look.SetPick(key, what); }
                else if (part[i] == '%') { if (int.TryParse(what, NumberStyles.None, CultureInfo.InvariantCulture, out n)) look.SetSize(key, n); }
                else if (Settings.TryHex(what, out n)) look.SetColour(key, n);
            }
            return look;
        }
        static bool Plain(string s) { if (s.Length == 0) return false; foreach (char c in s) if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z')) return false; return true; }
    }

    /// <summary>One choice: which corners and triangles it brings, and about which points it grows.</summary>
    sealed class Garment
    {
        public string Slot, Option; public int Flags, Follow, First, Count, Start, Tris; public bool Twin; public float[] At, Eye;
        public const int Hood = 1, Bare = 2, Hooded = 4, Along = 1, Above = 2;
        public bool Always { get { return Option == "*"; } }
    }

    /// <summary>A body as it is drawn: only the corners that are in use.</summary>
    sealed class Mesh { public float[] Verts; public byte[] BoneOf; public int[] Tris; }

    /// <summary>All choices of a character. art/kit/look.mjs writes them behind the movements of its .bin file; characters without them have none.</summary>
    sealed class Wardrobe
    {
        const int Own = 56, None = 255;                                  // Own: the material whose colour comes with the corner
        readonly int[] later; readonly string[] zoneName; readonly int[] zoneRgb; readonly byte[] zoneOf; readonly Dictionary<string, string> defaults = new Dictionary<string, string>();
        readonly List<Garment> parts = new List<Garment>(); readonly bool[] baseZones;

        /// <summary>Returns null when nothing follows.</summary>
        public static Wardrobe Read(BinaryReader r, int corners)
        {
            var s = r.BaseStream; if (s.Length - s.Position < 4) return null;
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "LOOK") throw new InvalidDataException("look");
            return new Wardrobe(r, corners);
        }
        Wardrobe(BinaryReader r, int corners)
        {
            later = new int[r.ReadInt32()]; Buffer.BlockCopy(r.ReadBytes(later.Length * 4), 0, later, 0, later.Length * 4);
            int nz = r.ReadInt32(); zoneName = new string[nz]; zoneRgb = new int[nz]; for (int i = 0; i < nz; i++) { zoneName[i] = Name(r); var c = r.ReadBytes(3); zoneRgb[i] = c[0] << 16 | c[1] << 8 | c[2]; }
            zoneOf = r.ReadBytes(corners); for (int n = r.ReadInt32(); n > 0; n--) { var slot = Name(r); defaults[slot] = Name(r); }
            for (int n = r.ReadInt32(); n > 0; n--)
            {
                var g = new Garment { Slot = Name(r), Option = Name(r), Flags = r.ReadByte(), Follow = r.ReadByte(), Twin = r.ReadByte() != 0, At = Three(r), Eye = Three(r) };
                g.First = r.ReadInt32(); g.Count = r.ReadInt32(); g.Start = r.ReadInt32(); g.Tris = r.ReadInt32(); parts.Add(g);
            }
            parts.Sort((a, b) => a.First != b.First ? a.First.CompareTo(b.First) : a.Count.CompareTo(b.Count));
            baseZones = new bool[nz]; int at = 0; foreach (var g in parts) { Note(baseZones, at, g.First); at = g.First + g.Count; } Note(baseZones, at, corners);
        }
        static string Name(BinaryReader r) { return Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())); }
        static float[] Three(BinaryReader r) { return new[] { r.ReadSingle(), r.ReadSingle(), r.ReadSingle() }; }
        void Note(bool[] seen, int from, int to) { for (int i = from; i < to; i++) if (zoneOf[i] != None) seen[zoneOf[i]] = true; }

        /// <summary>The choices of a slot in the order they were made, starting with the character's own.</summary>
        public List<string> Options(string slot)
        {
            var l = new List<string>(); string own; if (!defaults.TryGetValue(slot, out own)) return l;
            l.Add(own); foreach (var g in parts) if (g.Slot == slot && !g.Always && !l.Contains(g.Option)) l.Add(g.Option); return l;
        }
        /// <summary>The choice that shows for a slot. An unknown one falls back to the character's own.</summary>
        public string Chosen(string slot, Look look)
        {
            string own = defaults[slot], want = look == null ? null : look.Pick(slot);
            if (want != null) foreach (var g in parts) if (g.Slot == slot && g.Option == want) return want; return own;
        }
        List<Garment> Worn(Look look)
        {
            var now = new Dictionary<string, string>(); foreach (var slot in defaults.Keys) now[slot] = Chosen(slot, look);
            var l = parts.FindAll(g => g.Always || g.Option == now[g.Slot]); bool hood = l.Exists(g => (g.Flags & Garment.Hood) != 0);
            l.RemoveAll(g => (g.Flags & (hood ? Garment.Bare : Garment.Hooded)) != 0); return l;
        }
        /// <summary>The colours that can be changed in this look, each with the colour it has by itself.</summary>
        public Dictionary<string, int> Zones(Look look)
        {
            // the costume speaks first, so that its trim wins over the trim of a hair ribbon
            var d = new Dictionary<string, int>(); var worn = Worn(look); Collect(d, worn.FindAll(g => g.Slot == "costume"), new bool[zoneName.Length]); Collect(d, worn, (bool[])baseZones.Clone()); return d;
        }
        void Collect(Dictionary<string, int> d, List<Garment> worn, bool[] seen)
        {
            foreach (var g in worn) Note(seen, g.First, g.First + g.Count); for (int i = 0; i < seen.Length; i++) if (seen[i] && !d.ContainsKey(zoneName[i])) d[zoneName[i]] = zoneRgb[i];
        }

        /// <summary>Puts a look on a body.</summary>
        public Mesh Dress(Body body, Look look)
        {
            const int V = Body.Vert; var worn = Worn(look); int corners = zoneOf.Length, all = body.Tris.Length, loose = all;
            // Corners that are in use move together; shift says by how much.
            var shift = new int[corners]; var keep = new bool[corners]; for (int i = 0; i < corners; i++) keep[i] = true;
            foreach (var g in parts) { if (g.Start < all) loose = Math.Min(loose, g.Start); if (!worn.Contains(g)) for (int i = g.First; i < g.First + g.Count; i++) keep[i] = false; }
            int n = 0; for (int i = 0; i < corners; i++) { shift[i] = i - n; if (keep[i]) n++; }
            var m = new Mesh { Verts = new float[n * V], BoneOf = new byte[n * 4] };
            for (int i = 0; i < corners;)
            {
                if (!keep[i]) { i++; continue; }
                int from = i; while (i < corners && keep[i]) i++; int to = from - shift[from];
                Buffer.BlockCopy(body.Verts, from * V * 4, m.Verts, to * V * 4, (i - from) * V * 4); Buffer.BlockCopy(body.BoneOf, from * 4, m.BoneOf, to * 4, (i - from) * 4);
            }
            int count = loose; foreach (var g in worn) count += g.Tris; m.Tris = new int[count]; int at = 0;
            for (; at < loose; at++) { int k = body.Tris[at]; m.Tris[at] = k - shift[k]; }
            foreach (var g in worn) for (int i = 0; i < g.Tris; i++) { int k = g.Start < all ? body.Tris[g.Start + i] : later[g.Start - all + i]; m.Tris[at++] = k - shift[k]; }
            if (look == null || look.Empty) return m;

            foreach (var g in worn)
            {
                float s = look.Size(g.Slot) / 100f, e = g.Follow == 0 ? 1 : look.Size("eye") / 100f; if (s == 1 && e == 1) continue;
                for (int i = g.First; i < g.First + g.Count; i++)
                {
                    int o = (i - shift[i]) * V; float side = g.Twin && m.Verts[o] < 0 ? -1 : 1;
                    for (int k = 0; k < 3; k++)
                    {
                        float mid = k == 0 ? g.At[0] * side : g.At[k], eye = k == 0 ? g.Eye[0] * side : g.Eye[k], v = mid + (m.Verts[o + k] - mid) * s;
                        m.Verts[o + k] = g.Follow == Garment.Along ? eye + (v - eye) * e : g.Follow == Garment.Above ? v + (mid - eye) * (e - 1) * .5f : v;
                    }
                }
            }
            // A new colour keeps the light and shade of the old one: what was darker or lighter than the zone's own colour stays so.
            var want = new int?[zoneName.Length]; for (int z = 0; z < want.Length; z++) want[z] = look.Colour(zoneName[z]);
            for (int i = 0; i < corners; i++)
            {
                int z = zoneOf[i]; if (!keep[i] || z == None || want[z] == null) continue;
                int o = (i - shift[i]) * V; bool own = m.Verts[o + 8] == Own;
                for (int k = 0; k < 3; k++)
                {
                    float was = (zoneRgb[z] >> 16 - 8 * k & 255) / 255f, to = (want[z].Value >> 16 - 8 * k & 255) / 255f, v = own ? m.Verts[o + 3 + k] : was;
                    m.Verts[o + 3 + k] = v <= was ? to * v / Math.Max(was, 1e-4f) : to + (v - was) / (1 - was) * (1 - to);
                }
                m.Verts[o + 6] = m.Verts[o + 7] = 0; m.Verts[o + 8] = Own;
            }
            return m;
        }
    }
}
