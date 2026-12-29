// What Rera can put on: hair styles and costumes, the witch's robe and hat she is born with among them.
// Under a hood only the front of the hair shows, so long styles have a part for each case; hats leave the hair alone.
import { clamp, lerp, ell, smin, capsule, surface, line, oval, poly, curve, any, mirror, tube } from '../kit/shape.mjs';
import { HOOD, BARE, HOODED } from '../kit/look.mjs';
import { C, rgb, blend, soft, decal, past, along, S1, S2, S3 } from './model.mjs';
import { shoe, star5, hood, hoodOuter, opening, brim, coat, earShape, earSpace } from '../iora/model.mjs';

const { sin, cos, min, max, abs, hypot, atan2, PI } = Math;
const chain = (pts, r0, r1, k = 0.012) => (x, y, z) => { let d = 9; for (let i = 0; i < pts.length - 1; i++) { const n = pts.length - 1; d = smin(d, capsule(x, y, z, pts[i], pts[i + 1], lerp(r0, r1, i / n), lerp(r0, r1, (i + 1) / n)), k); } return d; };
const both = (f) => (x, y, z) => f(abs(x), y, z);
/** The same drawing seen from behind. */
export const backDecal = (shape, box, step, lift, field) => { const d = decal(shape, box, step, lift, (x, y, z) => field(x, -y, z)); for (const p of d.V) p[1] = -p[1]; for (let i = 0; i < d.T.length; i += 3) [d.T[i], d.T[i + 1]] = [d.T[i + 1], d.T[i]]; return d; };

// ---------------------------------------------------------------- the hat, also worn by the bird
const slope = (x, y) => 0.978 - 0.20 * y - 0.42 * x * x;                 // the brim: up in front, hanging at the sides
const crown = (x, y, z) => chain([[0, 0.020, 0.985], [0.010, 0.030, 1.130], [0.050, 0.040, 1.270]], 0.206, 0.088, 0.05)(x, y, max(z, 0.985 - 0.2 * (0.985 - z)));
const tip = chain([[0.050, 0.040, 1.270], [0.120, 0.042, 1.335], [0.215, 0.038, 1.305], [0.262, 0.034, 1.215]], 0.086, 0.015, 0.03);
const cone = (x, y, z) => smin(crown(x, y, z), tip(x, y, z), 0.05);
/** put(mesh, colour, zone) adds a piece. */
export function hatOn(put, main, low, inside, band, bandLow, goggles = false) {
  const felt = ['outfit', main], ribbon = ['trim', band];
  const flat = (x, y, z) => { const e = (hypot(x / 0.430, (y - 0.005) / 0.360) - 1) * 0.38, h = abs(z - slope(x, y)) - 0.008; return hypot(max(e, 0), max(h, 0)) + min(max(e, h), 0) - 0.006; };
  const above = (x, y, z) => max(cone(x, y, z), slope(x, y) - z);
  put(surface((x, y, z) => smin(flat(x, y, z), above(x, y, z), 0.035), [-0.48, -0.43, 0.84], [0.48, 0.43, 1.44], 0.0105), (x, y, z) => (z < slope(x, y) - 0.001 ? inside : blend(main, low, 0.55 * soft(x, 0.02, 0.16) + 0.5 * soft(z, 1.20, 1.34))), felt);
  const ring = (x, y, z) => max(cone(x, y, z) - 0.010, abs(z - slope(x, y) * 0.5 - 0.5 * 0.975 - 0.056) - 0.030);
  put(surface(ring, [-0.26, -0.25, 0.94], [0.27, 0.28, 1.12], 0.0085), (x, y, z) => blend(band, bandLow, 0.6 * soft(x, 0.05, 0.2)), ribbon);
  if (!goggles) { bow(put, [0.112, -0.212, 1.045], 1.35, band, bandLow, ribbon, 0.45); return; }
  const brass = rgb(176, 128, 66), glass = rgb(150, 182, 206);
  for (const s of [1, -1]) { const c = [s * 0.072, -0.205 + 0.03 * 1, 1.050], disc = (r, d) => (x, y, z) => max(hypot(x - c[0], z - c[2]) - r, abs(y - c[1] + 0.012) - d) - 0.004; put(surface(disc(0.052, 0.022), [c[0] - 0.08, c[1] - 0.06, 0.98], [c[0] + 0.08, c[1] + 0.05, 1.12], 0.0070), brass, null); put(surface(disc(0.038, 0.028), [c[0] - 0.06, c[1] - 0.06, 0.99], [c[0] + 0.06, c[1] + 0.05, 1.11], 0.0065), (x, y, z) => blend(glass, C.white, 0.7 * soft(0.014 - abs((x - c[0]) - (z - c[2])), 0, 0.006)), null); }
}
/** A ribbon bow. turn: which way it looks, around the up axis. */
export function bow(put, at, k, colour, low, zone, turn = 0) {
  const c = cos(turn), s = sin(turn), f = (x, y, z) => {
    const X = ((x - at[0]) * c + (y - at[1]) * s) / k, Y = (-(x - at[0]) * s + (y - at[1]) * c) / k, Z = (z - at[2]) / k, a = abs(X);
    const wing = max(ell(a, Y, Z, 0.052, 0, 0.004, 0.052, 0.024, 0.050 * clamp(a / 0.055, 0.35, 1)), -0.02 - a), tail = capsule(a, Y, Z, [0.008, 0.002, -0.010], [0.046, 0.004, -0.068], 0.010, 0.017);
    return min(smin(wing, tail, 0.008), ell(X, Y, Z, 0, -0.010, 0, 0.019, 0.021, 0.021)) * k;
  };
  put(surface(f, at.map((v) => v - 0.125 * k), at.map((v) => v + 0.125 * k), 0.0062 * max(k, 0.8)), (x, y, z) => blend(colour, low, 0.75 * soft(0.026 * k - hypot(x - at[0], z - at[2]), 0, 0.012)), zone);
}

// ---------------------------------------------------------------- hair
export function hairStyles(wear, add) {
  const zone = ['hair', C.hair], down = [[0.180, 0.80], [0.180, 0.55]], start = [[-0.180, 0.55], [-0.180, 0.80]];
  /** Dark at the top, golden towards the ends, in uneven strands. */
  const ombre = (from, to) => (x, y, z) => {
    const a = atan2(x, y), t = soft(from + 0.022 * sin(23 * a) + 0.014 * sin(41 * a + 1) - z, 0, from - to);
    const top = blend(blend(C.hair, C.hairLow, 0.7 * soft(z, 0.955, 1.01)), C.hairLit, 0.85 * soft(0.016 - abs(z - 0.945 + 0.10 * abs(x)), 0, 0.014) * soft(0.6 + sin(46 * x), 0, 0.7));
    return blend(top, blend(C.gold, C.goldLow, 0.8 * soft(sin(31 * a), 0.2, 0.9)), t);
  };
  const long = ombre(0.690, 0.590), swing = (x, y, z) => { const t = soft(0.80 - z, 0, 0.16); return [['head', 1 - t], ['head.hair', t]]; };
  const cap = (window) => (x, y, z) => {
    let d = ell(x, y, z, 0, -0.030, 0.850, 0.224, 0.214, 0.184); const s = abs(x);
    d = smin(d, capsule(s, y, z, [0.198, -0.085, 0.86], [0.186, -0.110, 0.690], 0.036, 0.026), 0.03);
    return max(d, -max(window(x, z), y + 0.02));
  };
  const front = (name, top) => wear('hair', name, {}, () => add(surface(cap(poly([...start, ...top, ...down], 0.002)), [-0.27, -0.27, 0.62], [0.27, 0.21, 1.05], 0.0076), long, 'head', false, zone));
  const part = (name, flags, field, box, bone = swing, colour = long, step = 0.0092) => wear('hair', name, { flags }, () => add(surface(field, ...box, step), colour, bone, false, zone));
  const tie = (name, flags, at, r, bone) => wear('hair', name, { flags }, () => { for (const s of [1, -1]) add(surface((a, b, c) => ell(a, b, c, s * at[0], at[1], at[2], r, r, r * 0.75), [s * at[0] - 0.05, at[1] - 0.05, at[2] - 0.05], [s * at[0] + 0.05, at[1] + 0.05, at[2] + 0.05], 0.0065), C.blue, bone, false, ['trim', C.blue]); });
  const blunt = [[-0.176, 0.846], [-0.140, 0.858], [-0.128, 0.888], [-0.116, 0.862], [-0.062, 0.864], [-0.050, 0.898], [-0.038, 0.864], [0.022, 0.866], [0.036, 0.902], [0.050, 0.864], [0.104, 0.862], [0.118, 0.890], [0.130, 0.858], [0.176, 0.846]];

  // Down the back, wider towards the ends. ends: the height of the hem at an angle.
  const sheet = (ends, wide = 1) => (x, y, z) => {
    const t = clamp((0.87 - z) / 0.36, 0, 1), rx = lerp(0.222, 0.282 * wide, t), ry = lerp(0.172, 0.150, t), cy = 0.030 + 0.050 * t, a = atan2(x, y);
    return max(ell(x, y - cy, 0, 0, 0, 0, rx, ry, 1) + 0.006 * sin(15 * a) * t, ends(a) - z, z - 0.88, -0.030 - y);
  };
  const locks = (to, r = 0.042) => both(chain([[0.200, -0.070, 0.850], [0.222, -0.085, 0.730], [0.240, -0.100, 0.630], to], r, 0.018, 0.018));
  const BACK = [[-0.36, -0.20, 0.42], [0.36, 0.30, 0.92]], tuck = (name) => part(name, HOODED, both(chain([[0.158, -0.175, 0.72], [0.160, -0.205, 0.62], [0.150, -0.195, 0.52], [0.140, -0.190, 0.45]], 0.028, 0.012)), [[-0.22, -0.26, 0.41], [0.22, -0.11, 0.77]], swing, long, 0.0075);

  front('own', blunt); tuck('own');
  const jag = (a) => 0.500 + 0.022 * sin(13 * a) + 0.012 * sin(29 * a) + 0.05 * abs(a) / PI;
  part('own', BARE, (x, y, z) => smin(sheet(jag)(x, y, z), locks([0.250, -0.105, 0.530])(x, y, z), 0.022), BACK);

  front('wavy', [[-0.172, 0.800], [-0.150, 0.850], [-0.105, 0.888], [-0.050, 0.918], [-0.008, 0.955], [0.008, 0.955], [0.050, 0.918], [0.105, 0.888], [0.150, 0.850], [0.172, 0.800]]); tuck('wavy');
  part('wavy', BARE, (x, y, z) => { const w = 0.018 * sin(38 * z), X = x + (x > 0 ? -w : w); return smin(sheet((a) => 0.480 + 0.024 * sin(9 * a), 1.10)(X, y - 0.4 * w, z), both(chain([[0.200, -0.075, 0.850], [0.232, -0.100, 0.740], [0.206, -0.128, 0.640], [0.232, -0.130, 0.530]], 0.036, 0.018, 0.02))(x, y, z), 0.022); }, [[-0.38, -0.20, 0.42], [0.38, 0.32, 0.92]]);

  front('bob', blunt);
  part('bob', BARE, (x, y, z) => { const t = clamp((0.90 - z) / 0.26, 0, 1); return max(ell(x, y, 0, 0, 0.030, 0, lerp(0.222, 0.252, t), lerp(0.190, 0.196, t), 1), 0.665 + 0.008 * sin(17 * atan2(x, y)) - z, z - 0.90, -0.115 - y, -max(abs(x) - 0.176, y + 0.02)); }, [[-0.29, -0.16, 0.62], [0.29, 0.26, 0.94]], 'head', ombre(0.735, 0.670));

  front('ponytail', [[-0.168, 0.872], [-0.140, 0.916], [-0.095, 0.930], [-0.030, 0.922], [0.040, 0.898], [0.100, 0.866], [0.150, 0.826], [0.170, 0.800]]); tuck('ponytail');
  part('ponytail', BARE, chain([[0, 0.170, 0.870], [0, 0.262, 0.840], [0.010, 0.290, 0.720], [0.004, 0.262, 0.600], [0.020, 0.240, 0.480]], 0.052, 0.018, 0.03), [[-0.10, 0.09, 0.44], [0.11, 0.37, 0.95]]);
  wear('hair', 'ponytail', { flags: BARE }, () => bow((m, c, z) => add(m, c, 'head', false, z), [0, 0.232, 0.880], 1.0, C.blue, C.blueLow, ['trim', C.blue], PI));

  front('braids', blunt);
  const beads = (list) => (x, y, z) => { let d = 9; for (const [a, b, c, r] of list) d = smin(d, hypot(x - a, y - b, z - c) - r, 0.006); return d; };
  part('braids', 0, both(beads(curve(8, (t) => [0.190 - 0.030 * t, -0.120 - 0.085 * sin(PI * min(1, t * 0.7)), 0.720 - 0.270 * t, lerp(0.034, 0.021, t)]))), [[-0.25, -0.26, 0.42], [0.25, -0.07, 0.77]], swing, ombre(0.640, 0.560), 0.0072);
  tie('braids', 0, [0.160, -0.185, 0.462], 0.024, 'head.hair');

  front('buns', [[-0.172, 0.810], [-0.140, 0.875], [-0.070, 0.905], [-0.016, 0.910], [0, 0.868], [0.016, 0.910], [0.070, 0.905], [0.140, 0.875], [0.172, 0.810]]);
  part('buns', BARE, both((x, y, z) => ell(x, y, z, 0.205, 0.095, 0.760, 0.076, 0.072, 0.072) + 0.004 * sin(60 * (z + x))), [[-0.30, 0.0, 0.66], [0.30, 0.19, 0.86]], 'head', ombre(0.80, 0.70));
  tie('buns', BARE, [0.172, 0.050, 0.800], 0.036, 'head');
}

// ---------------------------------------------------------------- costumes
export function costumes(wear, add, limbs) {
  /** What goes along with body, chest and legs. leg: how much the front follows the thighs. */
  const drape = (leg, back = 0) => (x, y, z) => {
    const up = soft(z, 0.36, 0.50), l = soft(0.36 - z, 0, 0.12) * soft(-y, -0.06, 0.10) * leg, left = soft(x, -0.07, 0.07), b = back * soft(0.42 - z, 0, 0.16) * soft(y, 0, 0.09), rest = (1 - up) * (1 - l);
    return [['chest', up], ['body', rest * (1 - b)], ['robe', rest * b], ['leg.L', (1 - up) * l * left], ['leg.R', (1 - up) * l * (1 - left)]];
  };
  const skirt = drape(0.80), cape = drape(0.45, 1);
  const shell = (rx, ry, top, low, round = 0.02) => (x, y, z) => { const a = rx(z), b = ry(z), side = (hypot(x / a, (y - 0.008) / b) - 1) * min(a, b); return -smin(-side, -max(low - z, z - top), round); };
  const grow = (z0, r0, z1, r1, e = 1) => (z) => lerp(r0, r1, clamp((z - z0) / (z1 - z0), 0, 1) ** e);
  const ring = (rx, ry, z, r, colour, bone, zone, lean = 0) => add(tube(curve(44, (t) => { const a = 2 * PI * t; return [rx * sin(a), 0.008 - ry * cos(a), z - lean * cos(a)]; }), r, r, 8), colour, bone, false, zone);
  const put = (bone) => (mesh, colour, zone) => add(mesh, colour, bone, false, zone);
  const OUT = (c) => ['outfit', c], TRIM = (c) => ['trim', c], LOW = (c) => ['trousers', c], SHOE = (c) => ['shoes', c];

  // --- pieces
  const top = (field, colour, zone, step = 0.0092) => add(surface(field, [-0.21, -0.20, 0.27], [0.21, 0.20, 0.67], step), colour, skirt, false, zone);
  const pleated = (main, low, z0 = 0.232, r = 0.188, n = 15) => {      // with shorts of the same cloth underneath
    const f = shell(grow(z0, r, 0.37, 0.118, 0.8), grow(z0, r * 0.90, 0.37, 0.106, 0.8), 0.385, z0, 0.010), g = (x, y, z) => f(x, y, z) - 0.006 * soft(0.37 - z, 0, 0.10) * sin(n * atan2(x, y));
    add(surface(g, [-0.23, -0.21, z0 - 0.03], [0.23, 0.22, 0.41], 0.0088), (x, y, z) => (z < z0 + 0.004 ? low : blend(main, low, 0.8 * soft(-sin(n * atan2(x, y)), 0.2, 0.9) * soft(0.38 - z, 0, 0.05))), skirt, false, LOW(main));
  };
  const shorts = (colour) => { add(surface((x, y, z) => ell(x, y, z, 0, 0.010, 0.290, 0.118, 0.104, 0.062), [-0.14, -0.12, 0.21], [0.14, 0.14, 0.37], 0.010), colour, 'body', false, LOW(colour)); for (const { s, k, leg } of limbs) add(surface((x, y, z) => capsule(s * x, y, z, [0.064, 0.01, 0.275], [0.069, 0.007, 0.236], 0.060, 0.057), [leg[0], -0.08, 0.16], [leg[1], 0.09, 0.35], 0.0095), colour, 'leg.' + k, false, LOW(colour)); };
  const sleeves = (r, colour, zone, inner = null, step = 0.0092, end = 0) => { for (const { s, k, bend, arm } of limbs) add(surface((x, y, z) => { const X = s * x, d = smin(capsule(X, y, z, S1, S2, r[0], r[1]), capsule(X, y, z, S2, S3, r[1], r[2]), 0.02); return -smin(-d, -(past(X, y, z) - end), 0.010); }, [arm[0] - 0.02, -0.12, 0.26], [arm[1] + 0.02, 0.10, 0.66], step), (x, y, z) => (inner && past(s * x, y, z) > end - 0.006 ? inner : typeof colour === 'function' ? colour(x, y, z, s) : colour), bend, false, typeof zone === 'function' ? (x, y, z) => zone(x, y, z, s) : zone); };
  const cuffs = (r, colour, zone, back = 0) => { for (const { s, k } of limbs) { const p = (t) => [0, 1, 2].map((i) => (S3[i] + along[i] * t) * (i === 0 ? s : 1)), a = p(-0.016 - back), b = p(0.012 - back); add(surface((x, y, z) => capsule(x, y, z, a, b, r, r), a.map((v, i) => min(v, b[i]) - r - 0.02), a.map((v, i) => max(v, b[i]) + r + 0.02), 0.0072), colour, 'fore.' + k, false, zone); } };
  const legs = (r, colour, zone, z1, shin = false, step = 0.0092) => { for (const { s, k, leg, knee } of limbs) add(surface((x, y, z) => { const X = s * x, d = z1 > 0.17 ? smin(capsule(X, y, z, [0.068, 0.01, 0.28], [0.078, 0.004, 0.165], r[0], r[1]), capsule(X, y, z, [0.078, 0.004, 0.165], [0.084, 0.006, 0.070], r[1], r[2]), 0.01) : capsule(X, y, z, [0.078, 0.004, z1], [0.084, 0.008, 0.055], r[0], r[1]); return -smin(-d, -max(z - z1 - 0.02, 0.040 - z), 0.012); }, [leg[0] - 0.02, -0.12, 0.02], [leg[1] + 0.02, 0.13, z1 + 0.05], step), typeof colour === 'function' ? (x, y, z) => colour(x, y, z, s) : colour, shin ? 'shin.' + k : knee, false, zone); };
  const socks = (colour, z1 = 0.125) => legs([0.050, 0.044], (x, y, z) => blend(colour, C.greyLow, 0.35 * soft(z, z1 - 0.012, z1)), null, z1, true);
  const clogs = (main, low, charms, hole) => { for (const { s, k, leg: [a, b] } of limbs) {
    const f = shoe(s), at = (d, z) => [s * 0.088 + d, z];
    add(surface(f, [a, -0.16, -0.012], [b, 0.12, 0.11], 0.0076), (x, y, z) => (z < 0.0055 ? low : blend(main, low, 0.9 * soft(0.026 - z, 0, 0.006))), 'shin.' + k, true, SHOE(main));
    add(tube(curve(16, (t) => { const q = PI * (t - 0.5) * 1.16; return [s * 0.088 + 0.063 * sin(q), 0.020 + 0.072 * cos(q), 0.066 + 0.012 * cos(q)]; }), 0.0085, 0.0085, 7), low, 'shin.' + k, false, SHOE(main));
    const T = (shape, colour, lift = 0.006) => add(decal(shape, [a, 0.01, b, 0.10], 0.0028, lift, f), colour, 'shin.' + k);
    T(any(...[[-0.040, 0.044], [-0.006, 0.040], [0.034, 0.040]].map(([d, z]) => oval(...at(d, z), 0.0050, 0.0040))), hole);
    charms.forEach((c, i) => { const [d, z] = [[-0.026, 0.058], [0.006, 0.066], [0.034, 0.060]][i]; T(i === 1 ? star5(...at(d, z), 0.0110, 0.1) : oval(...at(d, z), 0.0082, 0.0070), c, 0.009); });
  } };
  const trainers = (main, low, sole = C.white) => { for (const { s, k, leg: [a, b] } of limbs) {
    const f = shoe(s); add(surface(f, [a, -0.16, -0.012], [b, 0.12, 0.11], 0.0076), (x, y, z) => (z < 0.022 ? sole : y < -0.100 ? blend(main, low, 0.8) : main), 'shin.' + k, true, SHOE(main));
    add(decal(any(...[0.052, 0.064, 0.075].map((z) => line([[s * 0.088 - 0.022, z], [s * 0.088 + 0.022, z + 0.004]], 0.0032, 0.2))), [a, 0.03, b, 0.10], 0.0028, 0.007, f), low, 'shin.' + k);
  } };
  const collar = (colour, zone, r = 0.013) => ring(0.082, 0.072, 0.636, r, colour, 'chest', zone, 0.012);
  const crest = (field, bone, x = 0.090, z = 0.500) => {               // her own badge: a feather on a little shield
    const f = (k) => poly([[x - 0.024 * k, z + 0.022 * k], [x + 0.024 * k, z + 0.022 * k], [x + 0.022 * k, z - 0.006 * k], [x, z - 0.030 * k], [x - 0.022 * k, z - 0.006 * k]], 0.003), box = [x - 0.05, z - 0.05, x + 0.05, z + 0.05], D = (s, c, l) => add(decal(s, box, 0.0026, l, field), c, bone);
    D(f(1.18), C.stripe, 0.007); D(f(0.90), C.blue, 0.0095); D(any(line([[x - 0.009, z - 0.016], [x + 0.008, z + 0.012]], 0.0050, 0.6), line([[x - 0.013, z - 0.021], [x + 0.009, z + 0.014]], 0.0014, 0)), C.white, 0.012);
  };

  const robe = (main, low, lining, edge, bone, open = 1) => {
    const t = (z) => clamp((z - 0.165) / 0.48, 0, 1), rx = (z) => lerp(0.262, 0.134, t(z) ** 0.75), ry = (z) => lerp(0.218, 0.122, t(z) ** 0.75), gap = (z) => lerp(0.128, 0.052, t(z)) * open;
    const side = (x, y, z) => (hypot(x / rx(z), (y - 0.010) / ry(z)) - 1) * min(rx(z), ry(z)), f = (x, y, z) => max(abs(side(x, y, z) + 0.009) - 0.0105, 0.165 - z, z - 0.648, min(gap(z) - abs(x), -y));
    const smooth = (x, y, z) => max(side(x, y, z) - 0.0015, 0.165 - z, z - 0.648);
    add(surface(f, [-0.29, -0.25, 0.14], [0.29, 0.26, 0.67], 0.0088), (x, y, z) => (side(x, y, z) < -0.012 ? lining : y < 0 && abs(x) < gap(z) + 0.013 ? edge : blend(main, low, 0.8 * soft(0.25 - z, 0, 0.08) + 0.5 * soft(sin(11 * atan2(x, y)), 0.55, 1) * soft(0.45 - z, 0, 0.15))), bone, false, (x, y, z) => (side(x, y, z) < -0.012 ? null : y < 0 && abs(x) < gap(z) + 0.013 ? TRIM(C.blue) : OUT(main)));
    add(surface((x, y, z) => ell(x, y, z, 0, 0.118, 0.560, 0.105, 0.050, 0.072), [-0.14, 0.04, 0.46], [0.14, 0.19, 0.66], 0.0095), (x, y, z) => blend(main, low, 0.6 * soft(z, 0.55, 0.62)), 'chest', false, OUT(main));
    sleeves([0.054, 0.062, 0.092], (x, y, z, s) => blend(main, low, 0.6 * soft(0.17 - s * x, 0, 0.05)), OUT(main), lining, 0.0098, -0.006);
    return smooth;
  };
  const scarf = (main, low, gold) => {
    const band = (q) => { const f = q - Math.floor(q); return (f > 0.30 && f < 0.44) || (f > 0.58 && f < 0.72); }, zone = TRIM(main);
    const loop = (x, y, z) => { const q = hypot(x, (y - 0.004) * 1.08), a = atan2(x, -y); return hypot(q - 0.104, (z - 0.634 + 0.10 * y * 0.3 + 0.006 * sin(3 * a)) * 0.86) - 0.040; };
    add(surface(loop, [-0.17, -0.17, 0.56], [0.17, 0.17, 0.71], 0.0080), (x, y, z) => (band(atan2(x, -y) * 1.28 + 6 * (z - 0.63) + 9) ? gold : blend(main, low, 0.6 * soft(0.62 - z, 0, 0.03))), 'chest', false, (x, y, z) => (band(atan2(x, -y) * 1.28 + 6 * (z - 0.63) + 9) ? null : zone));
    const A = [-0.074, -0.142, 0.615], E = [-0.108, -0.214, 0.335], end = (x, y, z) => { const t = clamp((A[2] - z) / (A[2] - E[2]), 0, 1), cx = lerp(A[0], E[0], t), cy = lerp(A[1], E[1], t ** 0.7), h = [abs(x - cx) - 0.030, abs(y - cy) - 0.006, max(z - A[2], E[2] + (z < 0.37 ? 0.010 * soft(sin((x - cx) * 330), 0, 0.6) : 0) - z)]; return hypot(...h.map((v) => max(v, 0))) + min(max(...h), 0) - 0.007; };
    add(surface(end, [-0.17, -0.26, 0.31], [-0.02, -0.10, 0.64], 0.0064), (x, y, z) => (z < 0.372 ? low : band((z - 0.36) * 12.5) ? gold : main), 'scarf', false, (x, y, z) => (z >= 0.372 && band((z - 0.36) * 12.5) ? null : zone));
  };
  const hat = (...a) => hatOn(put('head.hat'), ...a);

  // --- the witch's robe
  wear('costume', 'own', {}, () => {
    const knit = shell(grow(0.33, 0.120, 0.64, 0.100), grow(0.33, 0.108, 0.64, 0.090), 0.640, 0.335, 0.012);
    shorts(C.skirtLow); pleated(C.skirt, C.skirtLow); top(knit, (x, y, z) => blend(C.grey, C.greyLow, 0.9 * soft(0.364 - z, 0, 0.004)), null);
    const D = (shape, colour, lift) => add(decal(shape, [-0.07, 0.49, 0.07, 0.62], 0.0036, lift, knit), colour, 'chest');
    D(poly([[-0.050, 0.62], [0, 0.510], [0.050, 0.62]], 0.004), C.blue, 0.006); D(poly([[-0.036, 0.63], [0, 0.535], [0.036, 0.63]], 0.002), C.white, 0.0085); D(any(line([[0, 0.585], [0, 0.530]], 0.0085, 0.1)), C.blueLow, 0.011);
    socks(C.grey); clogs(C.clog, C.clogLow, [C.pink, C.star, C.ice], C.hole); cuffs(0.034, C.grey, null);
    crest(robe(C.cloth, C.clothLow, C.lining, C.blueLow, cape), 'chest'); scarf(C.blue, C.blueLow, C.stripe); hat(C.cloth, C.clothLow, C.lining, C.blue, C.blueLow);
  });

  // --- for flying: a blue robe, boots and goggles
  wear('costume', 'flyer', {}, () => {
    const navy = rgb(52, 92, 164), deep = rgb(36, 66, 128), dusk = rgb(74, 78, 98), night = rgb(54, 57, 76), slate = rgb(116, 132, 160), leather = rgb(112, 76, 56), dark = rgb(80, 52, 40);
    const knit = shell(grow(0.33, 0.120, 0.64, 0.100), grow(0.33, 0.108, 0.64, 0.090), 0.640, 0.335, 0.012), hoops = (z) => { const f = z * 13 - Math.floor(z * 13); return f > 0.36 && f < 0.56; };
    shorts(night); pleated(dusk, night); top(knit, (x, y, z) => (hoops(z) ? C.stripe : C.blueLow), null, 0.0070); collar(C.blueLow, null, 0.020);
    const f = robe(navy, deep, slate, slate, cape, 0.86); crest(f, 'chest'); cuffs(0.036, leather, null);
    for (const z of [0.545, 0.515]) add(tube(curve(8, (t) => [-0.052 + 0.104 * t, -0.122 - 0.006 * sin(PI * t), z + 0.006 * sin(PI * t)]), 0.0055, 0.0055, 6), C.stripe, 'chest');
    legs([0.052, 0.050], (x, y, z) => blend(leather, dark, 0.9 * soft(z, 0.150, 0.156)), SHOE(leather), 0.155, true); trainers(leather, dark, dark); hat(C.cloth, C.clothLow, C.lining, leather, dark, true);
  });

  // --- a fluffy bunny hat and a pink striped jumper
  wear('costume', 'bunny', {}, () => {
    const rose = rgb(246, 170, 186), cream = rgb(255, 238, 236), coal = rgb(86, 84, 98), black = rgb(62, 60, 74), fluff = rgb(255, 251, 247), shade = rgb(236, 224, 226), inner = rgb(247, 178, 190);
    const f = shell(grow(0.31, 0.150, 0.64, 0.104, 1.6), grow(0.31, 0.134, 0.64, 0.094, 1.6), 0.642, 0.318, 0.03), hoops = (z) => sin(z * 78) > 0.1;
    shorts(black); pleated(coal, black); top(f, (x, y, z) => (z < 0.345 || hoops(z) ? rose : cream), (x, y, z) => (z < 0.345 || hoops(z) ? OUT(rose) : null), 0.0072); collar(rose, OUT(rose), 0.019);
    sleeves([0.052, 0.058, 0.056], (x, y, z, s) => (hoops(z - 0.3 * s * x) ? rose : cream), (x, y, z, s) => (hoops(z - 0.3 * s * x) ? OUT(rose) : null), null, 0.0072, -0.010); cuffs(0.036, rose, OUT(rose), 0.004);
    socks(C.grey); clogs(C.clog, C.clogLow, [C.pink, C.star, C.mint], C.hole);
    const wool = (x, y, z) => 0.0045 * (sin(75 * x) + sin(75 * y + 1) + sin(75 * z + 2)), gap = (x, z) => (hypot(x / 0.190, (z - 0.790) / 0.165) - 1) * 0.17;
    add(surface((x, y, z) => -smin(-(ell(x, y, z, 0, 0.000, 0.890, 0.276, 0.262, 0.222) + wool(x, y, z)), max(gap(x, z), y - 0.02), 0.02), [-0.32, -0.31, 0.63], [0.32, 0.30, 1.16], 0.0110), (x, y, z) => blend(fluff, shade, 0.9 * soft(0.80 - z, 0, 0.12)), 'head', false, TRIM(fluff));
    for (const s of [1, -1]) {
      const path = [[0.115, 0.010, 1.070], [0.165, 0.010, 1.205], [0.245, 0.000, 1.245], [0.318, -0.012, 1.160]], ear = (x, y, z) => { const X = s * x, d = chain(path, 0.046, 0.064, 0.03)(X, y * 1.5, z); return d + 0.6 * wool(x, y, z); };
      add(surface(ear, [s > 0 ? 0.03 : -0.42, -0.09, 1.0], [s > 0 ? 0.42 : -0.03, 0.09, 1.34], 0.0100), fluff, 'head.hat', false, TRIM(fluff));
      add(decal((x, z) => chain(path.slice(0, 3).map((p) => [p[0], 0, p[2] - 0.004]), 0.017, 0.026, 0.01)(s * x, 0, z), [s > 0 ? 0.08 : -0.29, 1.09, s > 0 ? 0.29 : -0.08, 1.28], 0.0050, 0.010, ear), inner, 'head.hat', false, ['earIn', inner]);
    }
  });

  // --- a dancer
  wear('costume', 'ballet', {}, () => {
    const lilac = rgb(206, 188, 238), rose = rgb(246, 196, 220), pale = rgb(252, 232, 246), shoeC = rgb(242, 170, 184), shoeLow = rgb(220, 138, 158), tights = rgb(252, 222, 218);
    const f = shell(grow(0.36, 0.106, 0.60, 0.102), grow(0.36, 0.096, 0.60, 0.092), 0.585, 0.352, 0.014); shorts(rose);
    top(f, (x, y, z) => blend(rose, lilac, soft(z, 0.40, 0.55)), OUT(lilac)); ring(0.112, 0.102, 0.372, 0.010, rose, skirt, TRIM(rose));
    const net = (k, z0, z1) => (x, y, z) => { const a = atan2(x, y), r = hypot(x, (y - 0.01) * 1.12), R = 0.275 * k, u = clamp((r - 0.08) / (R - 0.08), 0, 1), h = lerp(z0, z1, u ** 1.2) + 0.016 * u * sin(12 * a + 9 * k); return max(abs(z - h) - lerp(0.016, 0.010, u), r - R - 0.006 * sin(12 * a)) - 0.003; };
    add(surface(net(1, 0.362, 0.300), [-0.31, -0.28, 0.24], [0.31, 0.29, 0.41], 0.0090), (x, y, z) => blend(lilac, pale, soft(hypot(x, y), 0.10, 0.26)), drape(0.35), false, OUT(lilac));
    add(surface(net(0.90, 0.340, 0.262), [-0.29, -0.26, 0.21], [0.29, 0.27, 0.39], 0.0090), (x, y, z) => blend(rose, pale, soft(hypot(x, y), 0.12, 0.26)), drape(0.35), false, TRIM(rose));
    for (const { s, k, arm } of limbs) {
      add(tube(curve(12, (t) => { const a = PI * t; return [s * (0.066 + 0.006 * sin(a)), 0.006 - 0.094 * cos(a), 0.575 + 0.060 * sin(a)]; }), 0.0070, 0.0070, 6), rose, 'chest', false, TRIM(rose));
      add(surface((x, y, z) => ell(x, y, z, s * 0.150, 0.004, 0.545, 0.050, 0.054, 0.044) + 0.004 * sin(16 * atan2(y, z - 0.545)), [s * 0.150 - 0.08, -0.08, 0.47], [s * 0.150 + 0.08, 0.09, 0.62], 0.0085), pale, 'arm.' + k, false, TRIM(rose));
    }
    legs([0.054, 0.046, 0.040], tights, null, 0.30);
    for (const { s, k, leg: [a, b] } of limbs) { const g = (x, y, z) => -smin(-ell(s * x, y, z, 0.086, -0.024, 0.030, 0.050, 0.096, 0.040), z, 0.008); add(surface(g, [a, -0.15, -0.012], [b, 0.10, 0.09], 0.0076), (x, y, z) => blend(shoeC, shoeLow, soft(0.014 - z, 0, 0.004)), 'shin.' + k, true, SHOE(shoeC)); for (const [z, q] of [[0.090, 0.02], [0.112, -0.02], [0.134, 0.012]]) add(tube(curve(20, (t) => { const w = 2 * PI * t; return [s * 0.082 + 0.045 * sin(w), 0.007 - 0.045 * cos(w), z + q * sin(w)]; }), 0.0048, 0.0048, 6), shoeC, 'shin.' + k, false, SHOE(shoeC)); }
    bow(put('head'), [0.165, -0.105, 0.985], 1.25, rose, lilac, TRIM(rose), 0.75);
  });

  // --- a green tracksuit
  wear('costume', 'tracksuit', {}, () => {
    const green = rgb(42, 142, 122), deep = rgb(28, 108, 96), white = C.white, stripe = (s, x, y) => abs(y - 0.006) < 0.012 && s * x > 0.10;
    const f = shell(grow(0.30, 0.142, 0.64, 0.110, 1.4), grow(0.30, 0.126, 0.64, 0.098, 1.4), 0.642, 0.302, 0.022), D = (shape, box, c, lift = 0.007, step = 0.0030) => add(decal(shape, box, step, lift, f), c, skirt);
    top(f, (x, y, z) => blend(green, deep, 0.9 * soft(0.330 - z, 0, 0.004)), OUT(green)); collar(deep, OUT(green), 0.024);
    D(poly([[-0.030, 0.630], [0, 0.578], [0.030, 0.630]], 0.002), [-0.05, 0.56, 0.05, 0.63], white); D(line([[0, 0.580], [0, 0.305]], 0.0040, 0), [-0.01, 0.305, 0.01, 0.59], white); D(oval(0, 0.560, 0.006, 0.010), [-0.02, 0.54, 0.02, 0.58], C.grey, 0.010);
    const digits = { 4: [[[-1, 1], [-1, 0], [1, 0]], [[0.6, 1], [0.6, -1]]], 5: [[[1, 1], [-1, 1], [-1, 0.1], [0.7, 0.1], [1, -0.4], [0.6, -1], [-1, -1]]], 6: [[[0.8, 1], [-0.7, 0.8], [-1, -0.2], [-0.8, -1], [0.8, -1], [1, -0.3], [0.7, 0.1], [-0.9, 0.1]]] };
    const nx = 0.066, nz = 0.505; D(poly([[nx - 0.040, nz + 0.020], [nx + 0.040, nz + 0.020], [nx + 0.040, nz - 0.020], [nx - 0.040, nz - 0.020]], 0.003), [0.01, 0.47, 0.12, 0.54], white, 0.007);
    D(any(...[4, 5, 6].flatMap((n, i) => digits[n].map((l) => line(l.map(([a, b]) => [nx + (i - 1) * 0.0235 + a * 0.0072, nz + b * 0.0115]), 0.0026, 0)))), [0.02, 0.485, 0.112, 0.525], deep, 0.010, 0.0019);
    D(mirror(line([[0.066, 0.410], [0.090, 0.355]], 0.0036, 0.1)), [-0.11, 0.34, 0.11, 0.42], deep);
    sleeves([0.052, 0.056, 0.052], (x, y, z, s) => (abs(y - 0.02 + 0.1 * (0.58 - z)) < 0.011 && s * x > 0.13 && z > 0.52 - (s * x - 0.17) * 1.6 ? white : green), OUT(green), null, 0.0082, -0.012); cuffs(0.036, deep, OUT(green), 0.004);
    shorts(green); legs([0.066, 0.062, 0.058], (x, y, z, s) => (stripe(s, x, y) ? white : blend(green, deep, 0.9 * soft(0.068 - z, 0, 0.004))), LOW(green), 0.295, false, 0.0080); trainers(C.white, C.grey, C.greyLow);
  });

  // --- a painter
  wear('costume', 'artist', {}, () => {
    const canvas = rgb(236, 220, 188), seam = rgb(196, 170, 128), tee = rgb(255, 250, 240), brown = rgb(134, 88, 62), dark = rgb(102, 64, 46), blue = rgb(74, 118, 182), deep = rgb(52, 90, 150), spots = [[C.pink, -0.085, 0.300, 0.012], [C.ice, 0.060, 0.262, 0.013], [C.star, 0.110, 0.330, 0.011], [C.mint, -0.050, 0.262, 0.010], [C.pink, 0.030, 0.480, 0.009], [C.blue, -0.040, 0.505, 0.008], [C.star, -0.020, 0.300, 0.008], [C.blue, 0.115, 0.268, 0.009]];
    const f = shell(grow(0.33, 0.124, 0.64, 0.102), grow(0.33, 0.112, 0.64, 0.092), 0.640, 0.330, 0.014); shorts(dark); top(f, tee, null); collar(tee, null, 0.012);
    const lower = shell(grow(0.205, 0.192, 0.42, 0.128, 0.8), grow(0.205, 0.172, 0.42, 0.116, 0.8), 0.420, 0.205, 0.012), bibShape = poly([[-0.080, 0.38], [0.080, 0.38], [0.066, 0.555], [-0.066, 0.555]], 0.010), g = (x, y, z) => smin(lower(x, y, z), max(f(x, y, z) - 0.013, bibShape(x, z), y + 0.02), 0.010);
    add(surface(g, [-0.23, -0.21, 0.18], [0.23, 0.21, 0.60], 0.0088), (x, y, z) => blend(canvas, seam, 0.8 * soft(0.222 - z, 0, 0.006)), skirt, false, OUT(canvas));
    const D = (shape, box, c, lift = 0.007) => add(decal(shape, box, 0.0032, lift, g), c, skirt), pocket = (cx, cz, w, h) => poly([[cx - w, cz + h], [cx + w, cz + h], [cx + w * 0.92, cz - h * 0.7], [cx + w * 0.7, cz - h], [cx - w * 0.7, cz - h], [cx - w * 0.92, cz - h * 0.7]], 0.003);
    for (const p of [pocket(0, 0.470, 0.040, 0.030), pocket(-0.090, 0.330, 0.032, 0.034)]) D((x, z) => abs(p(x, z)) - 0.0026, [-0.14, 0.28, 0.06, 0.52], seam);
    for (const [c, x, z, r] of spots) D(any(oval(x, z, r, r * 0.8), oval(x + r * 1.3, z - r * 0.8, r * 0.4, r * 0.4), oval(x - r * 1.0, z + r, r * 0.3, r * 0.3)), [x - 0.03, z - 0.03, x + 0.03, z + 0.03], c, 0.009);
    for (const { s } of limbs) { add(tube(curve(14, (t) => { const a = PI * t; return [s * (0.058 + 0.012 * sin(a)), 0.008 - 0.114 * cos(a), 0.550 + 0.098 * sin(a)]; }), 0.0100, 0.0100, 7), canvas, 'chest', false, OUT(canvas)); D(oval(s * 0.056, 0.545, 0.0095, 0.0095), [s * 0.056 - 0.02, 0.525, s * 0.056 + 0.02, 0.565], brown, 0.010); }
    for (const { s, k, arm } of limbs) add(surface((x, y, z) => { const X = s * x, d = capsule(X, y, z, S1, S2, 0.050, 0.054); return max(d, (X - 0.176) * 0.54 - (z - 0.496) * 0.84); }, [arm[0] - 0.02, -0.09, 0.42], [arm[1], 0.09, 0.66], 0.0090), tee, 'arm.' + k);
    socks(C.white, 0.110); trainers(brown, dark, dark);
    const beret = (x, y, z) => { const X = x - 0.030, Z = z - 1.020 + 0.24 * x; return smin(ell(X, y, Z, 0, 0.020, 0.012, 0.262, 0.240, 0.072), ell(X, y, Z, -0.03, 0.010, -0.035, 0.205, 0.200, 0.040), 0.03); };
    add(surface(beret, [-0.28, -0.26, 0.90], [0.33, 0.30, 1.18], 0.0100), (x, y, z) => blend(blue, deep, 0.8 * soft(0.985 - z - 0.24 * x, 0, 0.03)), 'head.hat', false, TRIM(blue));
    add(surface((x, y, z) => capsule(x, y, z, [0.045, 0.020, 1.070], [0.062, 0.020, 1.128], 0.012, 0.015), [0.01, -0.02, 1.04], [0.10, 0.06, 1.16], 0.0070), deep, 'head.hat', false, TRIM(blue));
  });

  // --- starry pyjamas with a little raven in the pocket
  wear('costume', 'pyjamas', {}, () => {
    const sky = rgb(166, 198, 238), low = rgb(132, 168, 220), moon = rgb(255, 232, 148), f = shell(grow(0.30, 0.146, 0.64, 0.108, 1.3), grow(0.30, 0.130, 0.64, 0.096, 1.3), 0.642, 0.300, 0.024), zone = OUT(sky);
    top(f, (x, y, z) => blend(sky, low, 0.8 * soft(0.322 - z, 0, 0.004)), zone); collar(low, zone, 0.026);
    const D = (shape, box, c, lift = 0.007) => add(decal(shape, box, 0.0034, lift, f), c, skirt); D(any(star5(-0.080, 0.545, 0.016, 0.2), star5(0.088, 0.395, 0.016, -0.2), star5(-0.100, 0.355, 0.014, 0)), [-0.13, 0.33, 0.12, 0.57], moon); D(any(star5(0.085, 0.545, 0.012, 0.3), star5(-0.095, 0.450, 0.012, 0.1)), [-0.12, 0.42, 0.11, 0.57], C.white);
    const pocket = poly([[-0.050, 0.452], [0.050, 0.452], [0.046, 0.390], [0.030, 0.378], [-0.030, 0.378], [-0.046, 0.390]], 0.005), p = (x, y, z) => ell(x, y, z, 0, -0.128, 0.462, 0.040, 0.032, 0.040);
    add(surface(p, [-0.06, -0.18, 0.41], [0.06, -0.08, 0.52], 0.0070), C.raven, 'chest'); D(pocket, [-0.07, 0.36, 0.07, 0.47], low, 0.030);
    add(decal(any(oval(-0.015, 0.470, 0.0055, 0.0060), oval(0.015, 0.470, 0.0055, 0.0060)), [-0.03, 0.45, 0.03, 0.49], 0.0022, 0.008, p), C.white, 'chest'); add(surface((x, y, z) => capsule(x, y, z, [0, -0.156, 0.462], [0, -0.178, 0.455], 0.009, 0.003), [-0.02, -0.20, 0.44], [0.02, -0.13, 0.48], 0.0045), C.star, 'chest');
    sleeves([0.054, 0.058, 0.058], sky, zone, null, 0.0092, -0.010); cuffs(0.038, low, zone, 0.004); shorts(sky); legs([0.068, 0.066, 0.064], (x, y, z) => blend(sky, low, 0.8 * soft(0.074 - z, 0, 0.004)), zone, 0.295);
    for (const { s, k, leg: [a, b], knee } of limbs) {
      const g = (x, y, z) => capsule(s * x, y, z, [0.070, 0.01, 0.27], [0.084, 0.006, 0.08], 0.066, 0.064); add(decal(any(star5(s * 0.070, 0.215, 0.014, 0.2), star5(s * 0.105, 0.130, 0.013, -0.2)), [a, 0.10, b, 0.24], 0.0034, 0.009, g), moon, knee);
      const q = (x, y, z) => -smin(-ell(s * x, y, z, 0.088, -0.026, 0.034, 0.064, 0.100, 0.044), z, 0.010); add(surface(q, [a, -0.15, -0.012], [b, 0.11, 0.10], 0.0080), (x, y, z) => blend(sky, C.white, 0.35), 'shin.' + k, true, SHOE(sky));
    }
  });

  // --- a lilac hoodie and headphones
  wear('costume', 'hoodie', {}, () => {
    const lilac = rgb(202, 178, 236), low = rgb(168, 142, 212), taupe = rgb(184, 170, 164), dark = rgb(150, 136, 132), shoeC = rgb(238, 222, 208), f = shell(grow(0.30, 0.152, 0.64, 0.110, 1.4), grow(0.30, 0.136, 0.64, 0.098, 1.4), 0.642, 0.302, 0.030), zone = OUT(lilac);
    shorts(dark); pleated(taupe, dark, 0.226, 0.182); top(f, (x, y, z) => blend(lilac, low, 0.8 * soft(0.332 - z, 0, 0.004)), zone); collar(low, zone, 0.026);
    add(surface((x, y, z) => ell(x, y, z, 0, 0.112, 0.585, 0.118, 0.058, 0.080), [-0.15, 0.03, 0.47], [0.15, 0.19, 0.69], 0.0095), (x, y, z) => blend(lilac, low, 0.7 * soft(z, 0.60, 0.65)), 'chest', false, zone);
    const D = (shape, box, c, lift = 0.007) => add(decal(shape, box, 0.0032, lift, f), c, skirt), pocket = poly([[-0.050, 0.425], [0.050, 0.425], [0.080, 0.365], [0.076, 0.342], [-0.076, 0.342], [-0.080, 0.365]], 0.004);
    D((x, z) => abs(pocket(x, z)) - 0.0030, [-0.10, 0.32, 0.10, 0.44], low); D(mirror(line([[0.024, 0.600], [0.030, 0.505]], 0.0042, 0)), [-0.05, 0.49, 0.05, 0.605], C.white, 0.010);
    sleeves([0.054, 0.060, 0.058], (x, y, z, s) => blend(lilac, low, 0.5 * soft(0.17 - s * x, 0, 0.05)), zone, null, 0.0092, -0.012); cuffs(0.038, low, zone, 0.004);
    add(tube(curve(20, (t) => { const a = PI * (0.16 + 1.68 * t); return [0.128 * sin(a + PI), 0.010 - 0.128 * cos(a), 0.650 + 0.012 * cos(a)]; }), 0.0125, 0.0125, 8), C.ice, 'chest', false, TRIM(C.ice));
    for (const s of [1, -1]) { const c = [s * 0.094, -0.118, 0.606]; add(surface((x, y, z) => ell(x, y, z, ...c, 0.036, 0.026, 0.044), c.map((v) => v - 0.06), c.map((v) => v + 0.06), 0.0075), C.mint, 'chest', false, TRIM(C.ice)); add(surface((x, y, z) => ell(x, y, z, c[0], c[1] - 0.014, c[2], 0.024, 0.020, 0.030), c.map((v) => v - 0.05), c.map((v) => v + 0.05), 0.0070), C.pink, 'chest'); }
    socks(C.white); trainers(shoeC, rgb(208, 180, 164));
  });

  // --- a see-through bunny raincoat
  wear('costume', 'raincoat', { flags: HOOD }, () => {
    const milk = rgb(246, 243, 252), haze = rgb(214, 204, 240), rose = rgb(246, 170, 196), pants = rgb(196, 180, 234), cloth = OUT(milk), edge = TRIM(rose), stars = [C.star, C.ice, rose, rgb(181, 163, 226)];
    const shade = (x, y, z) => blend(milk, haze, 0.8 * soft(0.36 - z, 0, 0.12) + 0.6 * soft(z, 0.60, 0.65) * soft(0.70 - z, 0, 0.02));
    add(surface(hood, [-0.33, -0.30, 0.58], [0.33, 0.33, 1.21], 0.0120), (x, y, z) => (opening(x, z) < 0.012 && hoodOuter(x, y, z) < -0.008 ? haze : shade(x, y, z)), 'head', false, cloth); add(tube(brim, 0.0115, 0.0115, 8), rose, 'head', false, edge);
    add(surface(coat, [-0.27, -0.22, 0.19], [0.27, 0.23, 0.68], 0.0115), shade, skirt, false, cloth); add(tube(curve(56, (t) => { const a = 2 * PI * t; return [0.2335 * sin(a), 0.008 - 0.190 * cos(a), 0.2235]; }), 0.0105, 0.0105, 8), rose, skirt, false, edge);
    const H = (shape, box, c) => add(decal(shape, box, 0.0040, 0.008, hoodOuter), c, 'head'), D = (shape, box, c, lift = 0.007, zone = null) => add(decal(shape, box, 0.0036, lift, coat), c, skirt, false, zone);
    [[-0.115, 1.060, 0.022], [0.150, 1.045, 0.020], [0.030, 1.090, 0.016]].forEach(([x, z, r], i) => H(star5(x, z, r, i), [x - 0.03, z - 0.03, x + 0.03, z + 0.03], stars[i])); [[-0.088, 0.545, 0.016], [0.092, 0.520, 0.018], [-0.120, 0.430, 0.017], [0.100, 0.420, 0.015], [-0.045, 0.400, 0.013], [0.150, 0.262, 0.015]].forEach(([x, z, r], i) => D(star5(x, z, r, i), [x - 0.03, z - 0.03, x + 0.03, z + 0.03], stars[i % 4]));
    D(line([[0, 0.228], [0, 0.590]], 0.0040, 0), [-0.02, 0.225, 0.02, 0.60], rose, 0.0085, edge); D(any(...[0.300, 0.375, 0.450, 0.522].map((z) => oval(0, z, 0.0100, 0.0100))), [-0.03, 0.28, 0.03, 0.54], rose, 0.0110, edge);
    const pocket = (s) => poly([[s * 0.064, 0.366], [s * 0.156, 0.366], [s * 0.160, 0.290], [s * 0.146, 0.274], [s * 0.080, 0.274], [s * 0.064, 0.290]], 0.005); D((x, z) => abs(min(pocket(1)(x, z), pocket(-1)(x, z))) - 0.0032, [-0.19, 0.25, 0.19, 0.38], rose, 0.007, edge);
    for (const s of [1, -1]) { const k = s, E = earShape(s); add(surface(E, [s > 0 ? 0.03 : -0.36, -0.06, 1.04], [s > 0 ? 0.36 : -0.03, 0.06, 1.38], 0.0092), milk, 'head', false, cloth); add(decal((x, z) => { const [u, v] = earSpace(x, z, k); return (hypot(u / 0.030, (v - 0.085) / 0.078) - 1) * 0.03; }, s > 0 ? [0.10, 1.10, 0.32, 1.34] : [-0.32, 1.10, -0.10, 1.34], 0.0045, 0.008, E), rose, 'head', false, edge); }
    sleeves([0.050, 0.056, 0.064], shade, cloth, haze); for (const { s, k } of limbs) { const u = [along[2], 0, -along[0]], v = [along[1] * u[2], along[2] * u[0] - along[0] * u[2], -along[1] * u[0]]; add(tube(curve(28, (t) => { const c = cos(2 * PI * t) * 0.0615, q = sin(2 * PI * t) * 0.0615; return [0, 1, 2].map((i) => (S3[i] - along[i] * 0.006 + u[i] * c + v[i] * q) * (i === 0 ? s : 1)); }), 0.0095, 0.0095, 8), rose, 'fore.' + k, false, edge); }
    shorts(pants); legs([0.066, 0.064, 0.060], (x, y, z) => blend(pants, haze, 0.5 * soft(0.090 - z, 0, 0.004)), LOW(pants), 0.29); clogs(rgb(250, 245, 244), rgb(217, 205, 219), [rose, C.star, C.ice], rgb(170, 150, 176));
  });
}
