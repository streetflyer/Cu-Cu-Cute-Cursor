// The wardrobe: which corners and triangles belong to a choice (a hair style, a costume, a nose ...) and which can change colour.
// The look a buddy is born with stays in the main triangle list; everything else waits after it, so a plain reader sees no difference.
const LAST = 255;
export const HOOD = 1, BARE = 2, HOODED = 4;                         // HOOD: this costume covers the head. BARE / HOODED: hair that shows only without / only under one.
export const ALONG = 1, ABOVE = 2;                                    // how a part goes along when the eyes change size: grows with them, or only makes room

export class Wardrobe {
  constructor(defaults) { this.defaults = defaults; this.zones = []; this.parts = []; this.base = []; this.zoneOf = []; this.now = null; }
  /** A colour that can be changed. The same name may come with several colours; ref is the one that turns into the chosen colour. */
  zone(name, ref) {
    const rgb = ref.map((v) => Math.round(v * 255)), i = this.zones.findIndex((z) => z.name === name && z.rgb.join() === rgb.join());
    return i >= 0 ? i : this.zones.push({ name, rgb }) - 1;
  }
  /** Everything added inside fn belongs to this choice. option '*' shows with every choice of the slot, so only its size changes.
      at: the middle of the part (of the left one when twin), about which it grows; eye: the middle of the eye it goes along with. */
  part(slot, option, how, fn) {
    this.now = { slot, option, flags: 0, follow: 0, twin: false, at: [0, 0, 0], eye: [0, 0, 0], ...how, first: this.zoneOf.length, tris: [] };
    fn(); this.now.count = this.zoneOf.length - this.now.first; this.parts.push(this.now); this.now = null;
  }
  corner(zone) { this.zoneOf.push(zone ?? LAST); }
  triangle(t) { (this.now ? this.now.tris : this.base).push(t); }
  /** Default choices first, then the others. */
  finish() {
    const tris = this.base.slice(), later = [], isDefault = (p) => p.option === '*' || this.defaults[p.slot] === p.option, away = this.parts.some((p) => isDefault(p) && p.flags & HOOD) ? BARE : HOODED;
    for (const p of this.parts) if (isDefault(p) && !(p.flags & away)) { p.start = tris.length; for (const t of p.tris) tris.push(t); }
    for (const p of this.parts) if (p.start === undefined) { p.start = tris.length + later.length; for (const t of p.tris) later.push(t); }
    return { tris, later, zones: this.zones, parts: this.parts, zoneOf: this.zoneOf, defaults: this.defaults };
  }
}
