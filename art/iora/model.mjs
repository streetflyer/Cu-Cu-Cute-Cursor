// Iora, the girl in the bunny raincoat: separate soft pieces (hood, hair, face, coat, sleeves, trousers, clogs) with flat drawings on top.
// Every corner carries its own colour (material 56), so the pearly coat can fade from pink to blue without a texture.
import { clamp, lerp, ell, smin, capsule, surface, line, oval, poly, curve, any, mirror, onto, decal as sheet, tube } from '../kit/shape.mjs';
import { Wardrobe, HOOD, ALONG, ABOVE } from '../kit/look.mjs';
import { EYES, BROWS, LASHES, NOSES, MOUTHS } from '../kit/face.mjs';
import { hairStyles, costumes } from './wardrobe.mjs';

const { sin, cos, min, max, abs, hypot, PI } = Math;
const OWN = 56;
/** Drawings lie close to the surface, so nothing sticks out when she is seen from the side. */
export const decal = (shape, box, step, lift, field) => sheet(shape, box, step, lift * 0.5, field);

// ---------------------------------------------------------------- joints
export const BONES = [
  // name, parent, joint
  ['body', null, [0, 0.01, 0.27]],
  ['chest', 'body', [0, 0.01, 0.42]],
  ['neck', 'chest', [0, 0.01, 0.61]],
  ['head', 'neck', [0, 0.01, 0.65]],
  ['ear.L', 'head', [0.150, 0.0, 1.125]],
  ['ear.R', 'head', [-0.150, 0.0, 1.125]],
  ['arm.L', 'chest', [0.120, 0.005, 0.580]],
  ['arm.R', 'chest', [-0.120, 0.005, 0.580]],
  ['fore.L', 'arm.L', [0.196, -0.004, 0.462]],
  ['fore.R', 'arm.R', [-0.196, -0.004, 0.462]],
  ['leg.L', 'body', [0.080, 0.01, 0.27]],
  ['leg.R', 'body', [-0.080, 0.01, 0.27]],
  ['shin.L', 'leg.L', [0.082, 0.004, 0.165]],
  ['shin.R', 'leg.R', [-0.082, 0.004, 0.165]],
  ['eyes_def', 'head', [0, -0.21, 0.80]],
  ['eyes_wide', 'head', [0, -0.21, 0.80]],
  ['eyes_happy', 'head', [0, -0.21, 0.80]],
  ['eyes_shut', 'head', [0, -0.21, 0.80]],
  ['eyes_worry', 'head', [0, -0.21, 0.80]],
  ['eyes_squint', 'head', [0, -0.21, 0.80]],
  ['eyes_wink', 'head', [0, -0.21, 0.80]],
  ['eyes_dizzy', 'head', [0, -0.21, 0.80]],
  ['mouth_def', 'head', [0, -0.23, 0.74]],
  ['mouth_open', 'head', [0, -0.23, 0.74]],
  ['mouth_o', 'head', [0, -0.23, 0.74]],
  ['mouth_worry', 'head', [0, -0.23, 0.74]],
  ['mouth_smirk', 'head', [0, -0.23, 0.74]],
  ['mouth_tongue', 'head', [0, -0.23, 0.74]],
  ['pillow', null, [0, 0, 0.05]],
  ['smell', null, [0.50, -0.05, 0.72]],
  ['star', null, [-0.40, -0.05, 1.22]],
].map(([name, parent, at]) => ({ name, parent, at }));
const B = Object.fromEntries(BONES.map((b, i) => [b.name, i]));

// ---------------------------------------------------------------- colours
const rgb = (r, g, b) => [r / 255, g / 255, b / 255];
export const C = {
  line: rgb(107, 74, 99), skin: rgb(253, 216, 189), skinLow: rgb(247, 196, 168), blush: rgb(249, 172, 162), hair: rgb(74, 61, 63), hairLit: rgb(110, 92, 92), dark: rgb(50, 33, 38), iris: rgb(104, 66, 55),
  white: rgb(255, 255, 255), mouth: rgb(150, 62, 66), tongue: rgb(238, 128, 128), trim: rgb(241, 152, 178), seam: rgb(243, 178, 198), pink: rgb(252, 221, 234), blue: rgb(211, 230, 249), cream: rgb(254, 243, 220), pearl: rgb(251, 243, 251), lilac: rgb(222, 208, 242),
  bunny: rgb(88, 56, 78), cheek: rgb(248, 170, 188), earIn: rgb(247, 168, 188), earPale: rgb(254, 232, 222), pants: rgb(203, 185, 235), pantsLow: rgb(176, 157, 216), clog: rgb(250, 245, 244), clogLow: rgb(217, 205, 219), hole: rgb(150, 126, 146), gold: rgb(250, 206, 112), violet: rgb(181, 163, 226), rose: rgb(244, 150, 172), stink: rgb(158, 190, 96),
};
export const blend = (a, b, t) => { t = clamp(t, 0, 1); return [0, 1, 2].map((i) => lerp(a[i], b[i], t)); };
export const soft = (v, a, b) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
/** Mother-of-pearl: wide, slow bands of pink, blue and cream over a white coat. */
export function pearl(x, y, z) {
  const a = sin(5.2 * x + 7.1 * z + 2.2 * y + 0.6), b = sin(8.3 * z - 6.0 * x + 3.0 * y + 2.1), c = sin(6.4 * x + 4.2 * y - 9.0 * z + 4.0);
  let q = blend(C.pearl, C.pink, 0.95 * soft(a, -0.1, 1)); q = blend(q, C.blue, 0.9 * soft(b, 0.05, 1)); return blend(q, C.cream, 0.75 * soft(c, 0.25, 1));
}

// ---------------------------------------------------------------- distance functions
const skin = (x, y, z) => smin(ell(x, y, z, 0, -0.045, 0.825, 0.188, 0.180, 0.168), ell(x, y, z, 0, -0.075, 0.755, 0.172, 0.145, 0.108), 0.06);
const lean = (z) => 0.030 - 0.055 * clamp((z - 0.78) / 0.27, 0, 1);              // the brim reaches forward over the face
export const hoodOuter = (x, y, z) => ell(x / (1 - 0.10 * clamp((z - 0.95) / 0.22, 0, 1) ** 2), y - lean(z), z, 0, 0, 0.895, 0.296, 0.272, 0.288);
export const OPEN = { z: 0.815, w: 0.236, up: 0.196, down: 0.186 };
export const opening = (x, z) => (hypot(x / OPEN.w, (z - OPEN.z) / (z > OPEN.z ? OPEN.up : OPEN.down)) - 1) * 0.19;
export const hood = (x, y, z) => -smin(-hoodOuter(x, y, z), max(opening(x, z), y - 0.05), 0.012);
const fringe = [[-0.176, 0.55], [-0.172, 0.80], [-0.158, 0.852], [-0.136, 0.886], [-0.126, 0.862], [-0.088, 0.862], [-0.078, 0.897], [-0.066, 0.856], [-0.022, 0.852], [-0.010, 0.888], [0.002, 0.853], [0.044, 0.856], [0.056, 0.899], [0.068, 0.860], [0.112, 0.862], [0.126, 0.890], [0.138, 0.866], [0.158, 0.850], [0.172, 0.80], [0.176, 0.55]];
const face = poly(fringe, 0.002);
const hair = hairWith(face);
export function hairWith(window) { return (x, y, z) => {
  let d = ell(x, y, z, 0, -0.030, 0.850, 0.222, 0.214, 0.182);
  const s = abs(x); d = smin(d, capsule(s, y, z, [0.196, -0.085, 0.86], [0.180, -0.100, 0.672], 0.036, 0.020), 0.03);
  return max(d, -max(window(x, z), y + 0.02));
}; }
const earAxis = 0.60;
export const earSpace = (x, z, s) => { const dx = s * x - 0.150, dz = z - 1.125; return [dx * cos(earAxis) - dz * sin(earAxis), dx * sin(earAxis) + dz * cos(earAxis)]; };
export const earShape = (s) => (x, y, z) => { const [u, v] = earSpace(x, z, s); return ell(u, y, v, 0, 0.0, 0.098, 0.062 * (1 - 0.25 * clamp(-v / 0.05 + 0.6, 0, 1)), 0.034, 0.142); };
export function coat(x, y, z) {
  const t = clamp((z - 0.21) / 0.44, 0, 1), rx = lerp(0.236, 0.118, t ** 0.85), ry = lerp(0.192, 0.106, t ** 0.85), side = (hypot(x / rx, (y - 0.008) / ry) - 1) * min(rx, ry);
  return -smin(-side, -max(0.212 - z, z - 0.655), 0.03);
}
export const S1 = [0.120, 0.005, 0.580], S2 = [0.196, -0.004, 0.462], S3 = [0.246, -0.018, 0.372], HAND = [0.274, -0.025, 0.318];
const along = (() => { const d = [0, 1, 2].map((i) => S3[i] - S2[i]), l = hypot(...d); return d.map((v) => v / l); })();
export const past = (x, y, z) => (x - S3[0]) * along[0] + (y - S3[1]) * along[1] + (z - S3[2]) * along[2];
export const sleeve = (s) => (x, y, z) => { const d = smin(capsule(s * x, y, z, S1, S2, 0.050, 0.055), capsule(s * x, y, z, S2, S3, 0.055, 0.063), 0.02); return -smin(-d, -past(s * x, y, z), 0.012); };
const across = [-along[2], 0, along[0]];                                           // from the little finger towards the thumb, seen from the front
const finger = (a, b, up = 0) => [0, 1, 2].map((i) => HAND[i] + along[i] * a + across[i] * b + (i === 1 ? up : 0));
export const hand = (s) => (x, y, z) => {
  const X = s * x; let d = smin(capsule(X, y, z, S3, HAND, 0.027, 0.034), ell(X, y, z, ...HAND, 0.036, 0.026, 0.037), 0.02);
  [-0.027, -0.009, 0.009, 0.026].forEach((o, i) => { d = smin(d, capsule(X, y, z, finger(0.018, o * 0.85), finger([0.050, 0.060, 0.059, 0.049][i], o * 1.45), 0.0125, 0.0105), 0.007); });
  return smin(d, capsule(X, y, z, finger(-0.004, -0.024), finger(0.020, -0.056), 0.0135, 0.011), 0.010);
};
const trousers = (s) => (x, y, z) => { const X = s * x; return smin(smin(capsule(X, y, z, [0.080, 0.01, 0.27], [0.082, 0.004, 0.165], 0.072, 0.066), capsule(X, y, z, [0.082, 0.004, 0.165], [0.084, 0.006, 0.118], 0.066, 0.062), 0.01), ell(X, y, z, 0.084, 0.006, 0.098, 0.074, 0.074, 0.026), 0.006); };
export const shoe = (s) => (x, y, z) => { const d = smin(ell(s * x, y, z, 0.088, -0.034, 0.036, 0.069, 0.104, 0.052), ell(s * x, y, z, 0.088, 0.040, 0.026, 0.056, 0.056, 0.036), 0.03); return -smin(-d, z, 0.010); };

// ---------------------------------------------------------------- small drawings
export const star5 = (cx, cz, r, turn = 0) => poly(Array.from({ length: 10 }, (_, i) => { const a = PI / 2 + turn + i * PI / 5, q = i % 2 ? r * 0.50 : r; return [cx + q * cos(a), cz + q * sin(a)]; }), r * 0.10);
const outline = (f, w) => (x, z) => abs(f(x, z)) - w;
const around = (f) => (x, y, z) => f(x, -y, z);

/** The edge of the hood around the face. */
export const brim = curve(60, (t) => { const a = 2 * PI * t, x = OPEN.w * 1.012 * sin(a), z = OPEN.z + (cos(a) > 0 ? OPEN.up : OPEN.down) * 1.012 * cos(a); return [x, (onto(hoodOuter, x, z) ?? 0) + 0.004, z]; });

export function buildModel() {
  const pos = [], fields = [], mats = [], weights = [], softs = [];
  const wardrobe = new Wardrobe({ eye: 'own', brow: 'own', lash: 'own', nose: 'own', mouth: 'own', hair: 'own', costume: 'own' }), wear = (slot, option, how, fn) => wardrobe.part(slot, option, how, fn);
  /** colour: one colour or a function of the place; bone: a name or a function of the place that gives [[name, weight], ...]; zone: [name, colour] when the colour can be changed, or a function that gives that */
  function add(mesh, colour, bone, rests = false, zone = null) {
    const base = pos.length;
    mesh.V.forEach((p, i) => {
      if (rests && i % 5 === 0) softs.push(pos.length);
      const c = typeof colour === 'function' ? colour(...p) : colour, w = typeof bone === 'string' ? [[bone, 1]] : bone(...p), used = w.filter((v) => v[1] > 0.01).sort((a, b) => b[1] - a[1]).slice(0, 4), sum = used.reduce((a, v) => a + v[1], 0);
      pos.push(p); fields.push([c[0], c[1], c[2], 0, 0]); mats.push(OWN); weights.push(used.map(([n, v]) => [B[n], v / sum]));
      const z = typeof zone === 'function' ? zone(...p) : zone; wardrobe.corner(z ? wardrobe.zone(...z) : undefined);
    });
    for (const t of mesh.T) wardrobe.triangle(t + base);
  }
  /** The same drawing seen from behind. */
  const backDecal = (shape, box, step, lift, field) => { const d = decal(shape, box, step, lift, around(field)); for (const p of d.V) p[1] = -p[1]; for (let i = 0; i < d.T.length; i += 3) [d.T[i], d.T[i + 1]] = [d.T[i + 1], d.T[i]]; return d; };

  const CLOTH = ['outfit', C.pearl], TRIM = ['trim', C.trim], SKIN = ['skin', C.skin], HAIR = ['hair', C.hair];
  const coated = (fn) => wear('costume', 'own', {}, fn);

  const inside = blend(C.lilac, C.trim, 0.28);

  // --- hood, with the bunny's face on it
  wear('costume', 'own', { flags: HOOD }, () => {
  add(surface(hood, [-0.33, -0.30, 0.58], [0.33, 0.33, 1.21], 0.0115), (x, y, z) => {
    if (opening(x, z) < 0.012 && hoodOuter(x, y, z) < -0.008) return inside;
    return blend(blend(pearl(x, y, z), C.lilac, 0.75 * soft(0.76 - z, 0, 0.14)), C.white, 0.75 * soft(z, 1.02, 1.12) * soft(-y, -0.02, 0.10));
  }, 'head', true, CLOTH);
  add(tube(brim, 0.0115, 0.0115, 8), C.trim, 'head', false, TRIM);
  const H = (shape, box, colour, lift = 0.008, step = 0.0056, zone) => add(decal(shape, box, step, lift, hoodOuter), colour, 'head', false, zone);
  H(mirror(oval(0.112, 1.078, 0.027, 0.029)), [-0.15, 1.03, 0.15, 1.12], C.bunny);
  H(any(...[-1, 1].map((s) => oval(s * 0.112 + 0.009, 1.088, 0.0085, 0.0085))), [-0.15, 1.06, 0.15, 1.11], C.white, 0.0125, 0.003);
  H(mirror(oval(0.172, 1.024, 0.030, 0.017)), [-0.21, 0.99, 0.21, 1.05], C.cheek);
  H(oval(0, 1.092, 0.0165, 0.0095), [-0.03, 1.07, 0.03, 1.11], C.bunny, 0.009, 0.003);
  H(any(mirror(line(curve(10, (t) => [0.030 * t, 1.066 - 0.010 * sin(PI * t) + 0.006 * t]), 0.0034, 0.2)), line([[0, 1.088], [0, 1.066]], 0.0032, 0)), [-0.05, 1.04, 0.05, 1.10], C.bunny, 0.008, 0.003);
  // the shine, and the seam down the back
  H(any(oval(-0.232, 0.985, 0.012, 0.026), oval(-0.246, 0.930, 0.007, 0.010)), [-0.27, 0.90, -0.20, 1.03], C.white, 0.006, 0.004);
  add(backDecal(line([[0, 0.64], [0, 1.15]], 0.0032, 0.2), [-0.02, 0.62, 0.02, 1.165], 0.004, 0.006, hoodOuter), blend(C.lilac, C.line, 0.35), 'head');
  add(backDecal(any(line(curve(12, (t) => [-0.17 + 0.055 * t, 1.00 + 0.075 * sin(PI * t / 2)]), 0.013), oval(-0.186, 0.965, 0.010, 0.012)), [-0.22, 0.94, -0.08, 1.12], 0.0045, 0.006, hoodOuter), C.white, 'head');
  for (const s of [1, -1]) {
    const k = s > 0 ? 'L' : 'R', E = earShape(s);
    add(surface(E, [s > 0 ? 0.03 : -0.36, -0.06, 1.04], [s > 0 ? 0.36 : -0.03, 0.06, 1.38], 0.0088), (x, y, z) => blend(blend(C.lilac, C.pink, soft(z, 1.08, 1.16)), C.earPale, soft(z, 1.16, 1.28)), 'ear.' + k, false, CLOTH);
    const inner = (scale, up) => (x, z) => { const [u, v] = earSpace(x, z, s); return (hypot(u / (0.031 * scale), (v - up) / (0.080 * scale)) - 1) * 0.03 * scale; };
    const ebox = s > 0 ? [0.10, 1.10, 0.32, 1.34] : [-0.32, 1.10, -0.10, 1.34];
    add(decal(inner(1.12, 0.094), ebox, 0.0045, 0.007, E), blend(C.earIn, C.white, 0.45), 'ear.' + k, false, TRIM);
    add(decal(inner(0.86, 0.082), ebox, 0.0045, 0.0105, E), C.earIn, 'ear.' + k, false, TRIM);
  }
  });

  // --- face and hair
  add(surface(skin, [-0.22, -0.25, 0.62], [0.22, 0.16, 1.01], 0.0095), (x, y, z) => blend(C.skin, C.skinLow, 0.85 * soft(0.695 - z, 0, 0.05) + 0.55 * soft(z, 0.86, 0.90)), 'head', false, SKIN);
  for (const s of [1, -1]) add(surface((x, y, z) => ell(x, y, z, s * 0.200, -0.128, 0.788, 0.026, 0.022, 0.034), [s * 0.2 - 0.04, -0.17, 0.74], [s * 0.2 + 0.04, -0.09, 0.84], 0.006), C.skin, 'head', false, SKIN);
  const strands = (x, y, z) => blend(blend(C.hair, C.dark, 0.6 * soft(z, 0.955, 1.01)), C.hairLit, 0.9 * soft(0.016 - abs(z - 0.945 + 0.10 * abs(x)), 0, 0.014) * soft(0.6 + sin(46 * x), 0, 0.7));
  wear('hair', 'own', {}, () => add(surface(hair, [-0.26, -0.27, 0.62], [0.26, 0.21, 1.05], 0.0074), strands, 'head', false, HAIR));
  const F = (bone, colour, shape, box, lift = 0.007, step = 0.0044, zone = null) => add(decal(shape, box, step, lift, skin), colour, bone, false, zone);
  const EX = 0.096, EZ = 0.800, two = (f) => any(f(-1), f(1)), spot = (x, z) => [x, onto(skin, x, z), z];
  const EYE = ['eye', C.dark], IRIS = ['eye', C.iris], LINE = ['brow', C.dark], LIPS = ['mouth', C.mouth], NOSE = blend(C.skinLow, C.mouth, 0.35), BUTTON = blend(C.blush, C.mouth, 0.35), LIGHT = rgb(172, 112, 80), CHEEK = ['cheek', C.blush];
  F('head', C.blush, mirror(oval(0.128, 0.752, 0.030, 0.0185)), [-0.17, 0.72, 0.17, 0.78], 0.004, 0.0044, CHEEK);
  F('head', blend(C.blush, C.mouth, 0.28), mirror((x, z) => min(...[-0.011, 0.001, 0.013].map((o) => line([[0.125 + o, 0.747], [0.131 + o, 0.757]], 0.0017, 0.3)(x, z)))), [-0.16, 0.74, 0.16, 0.765], 0.006, 0.0022, CHEEK);

  const NB = [-0.04, 0.75, 0.04, 0.80], noseAt = { at: spot(0, 0.774) };
  wear('nose', 'own', noseAt, () => F('head', NOSE, oval(0, 0.774, 0.0085, 0.0052), [-0.02, 0.76, 0.02, 0.785], 0.006, 0.0025, ['nose', NOSE]));
  for (const k in NOSES) wear('nose', k, noseAt, () => { for (const [role, shape, layer] of NOSES[k](0.774, 0.0200)) F('head', role === 'nose' ? BUTTON : blend(BUTTON, C.white, 0.7), shape, NB, 0.006 + 0.0025 * layer, 0.0021, role === 'nose' ? ['nose', BUTTON] : null); });

  // what goes with every pair of eyes: height of the eye, height and tilt of the brow, and the size of the eye for its lashes
  const FACES = { def: [EZ, 0.845, 0, 0.0225, 0.0285], wide: [EZ, 0.856, 0, 0.031, 0.0365], worry: [EZ - 0.004, 0.852, 0.017, 0.0316, 0.0372], happy: [EZ, 0.846, 0], shut: [EZ, 0.843, 0], squint: [EZ, 0.846, -0.010], wink: [EZ, 0.852, 0] };
  const EB = [-0.17, 0.73, 0.17, 0.885], eyeAt = (z) => ({ twin: true, at: spot(EX, z), eye: spot(EX, z) });
  const ownBrow = (z, tilt, x = EX) => mirror(line([[x - 0.020, z + tilt], [x, z + 0.004], [x + 0.021, z - 0.003 - tilt * 0.4]], 0.0028, 0.5));
  wear('brow', 'none', {}, () => {}); wear('lash', 'none', {}, () => {});
  for (const [n, [z, up, tilt, rx, ry]] of Object.entries(FACES)) {
    const bone = 'eyes_' + n, brow = { twin: true, follow: ABOVE, at: spot(EX, up), eye: spot(EX, z) };
    wear('brow', 'own', brow, () => F(bone, C.dark, ownBrow(up, tilt), EB, 0.007, 0.0040, LINE));
    for (const k in BROWS) wear('brow', k, brow, () => F(bone, C.dark, BROWS[k](EX, up + 0.001, 0.023, 0.0034, tilt), EB, 0.007, 0.0036, LINE));
    if (!rx) continue;
    const lash = (low) => ({ twin: true, follow: ALONG, at: spot(EX + 0.7 * rx, z + (low ? -0.5 : 0.62) * ry), eye: spot(EX, z) });
    wear('lash', 'own', lash(), () => F(bone, C.dark, mirror(any(line([[EX + rx * 0.70, z + ry * 0.62], [EX + rx * 1.40, z + ry * 0.86]], 0.0030, 0.6), line([[EX + rx * 0.86, z + ry * 0.30], [EX + rx * 1.50, z + ry * 0.42]], 0.0026, 0.6))), EB, 0.007, 0.0036));
    for (const k in LASHES) wear('lash', k, lash(k === 'lower'), () => F(bone, C.dark, LASHES[k](EX, z, max(rx, 0.026), max(ry, 0.032), 0.0165, 0.0034), EB, 0.0085, 0.0030));
  }
  const downy = mirror(any(line([[EX + 0.020, 0.791], [EX + 0.029, 0.782]], 0.0026, 0.5), line([[EX + 0.030, 0.798], [EX + 0.041, 0.793]], 0.0026, 0.5)));
  for (const k of ['own', ...Object.keys(LASHES)]) wear('lash', k, { twin: true, follow: ALONG, at: spot(EX + 0.028, 0.792), eye: spot(EX, EZ) }, () => F('eyes_shut', C.dark, downy, EB, 0.007, 0.0036));

  wear('eye', 'own', eyeAt(EZ), () => {
    F('eyes_def', C.dark, mirror(oval(EX, EZ, 0.0225, 0.0285)), EB, 0.007, 0.0044, EYE);
    F('eyes_def', C.white, two((s) => oval(s * EX + 0.007, EZ + 0.011, 0.0062, 0.0070)), EB, 0.0105, 0.0026);
    F('eyes_wink', C.dark, oval(-EX, EZ, 0.026, 0.032), EB, 0.007, 0.0044, EYE);
    F('eyes_wink', C.white, oval(-EX + 0.008, EZ + 0.012, 0.0078, 0.0088), EB, 0.0105, 0.0026);
  });
  const round = (bone, z, size) => wear('eye', 'own', eyeAt(z), () => {              // the big sparkling eyes of the pose sheets
    F(bone, C.dark, mirror(oval(EX, z, 0.031 * size, 0.0365 * size)), EB);
    F(bone, C.iris, mirror((x, y) => max(oval(EX, z - 0.004, 0.0235 * size, 0.0270 * size)(x, y), -oval(EX, z, 0.0135 * size, 0.0160 * size)(x, y))), EB, 0.0095, 0.0044, IRIS);
    F(bone, C.white, any(two((s) => oval(s * EX + 0.010, z + 0.0145, 0.0095, 0.0105)), two((s) => oval(s * EX - 0.011, z - 0.015, 0.0048, 0.0052))), EB, 0.0125, 0.0026);
  });
  round('eyes_wide', EZ, 1); round('eyes_worry', EZ - 0.004, 1.02);
  const paint = { dark: [C.dark], eye: [C.dark, EYE], iris: [LIGHT, ['eye', LIGHT]], white: [C.white], mouth: [C.mouth, LIPS], tongue: [C.tongue] };
  for (const k in EYES) for (const [n, z, r, sides] of [['def', EZ, 0.034, [1, -1]], ['wide', EZ, 0.0395, [1, -1]], ['worry', EZ - 0.004, 0.0400, [1, -1]], ['wink', EZ, 0.036, [-1]]]) wear('eye', k, eyeAt(z), () => {
    for (const [role, shape, layer] of EYES[k](EX, z, r, sides)) F('eyes_' + n, paint[role][0], shape, EB, 0.007 + 0.0027 * layer, 0.0032, paint[role][1]);
  });
  wear('eye', '*', eyeAt(EZ), () => {
    F('eyes_happy', C.dark, mirror(line(curve(12, (t) => [EX - 0.031 + 0.062 * t, 0.792 + 0.025 * sin(PI * t)]), 0.0056, 0.4)), EB);
    F('eyes_shut', C.dark, mirror(line(curve(12, (t) => [EX - 0.032 + 0.064 * t, 0.800 - 0.016 * sin(PI * t)]), 0.0052, 0.4)), EB);
    F('eyes_squint', C.dark, mirror(line([[EX + 0.030, 0.822], [EX - 0.022, 0.800], [EX + 0.030, 0.780]], 0.0056, 0.3)), EB);
    F('eyes_wink', C.dark, line(curve(12, (t) => [EX - 0.031 + 0.062 * t, 0.792 + 0.022 * sin(PI * t)]), 0.0058, 0.4), EB);
    F('eyes_dizzy', C.dark, mirror(line(curve(40, (t) => [EX + (0.004 + 0.028 * t) * cos(13 * t), EZ + (0.004 + 0.028 * t) * sin(13 * t)]), 0.0040, 0.1)), EB);
  });

  const MB = [-0.07, 0.67, 0.07, 0.765], mouthAt = { at: spot(0, 0.734) }, smile = line(curve(14, (t) => [-0.029 + 0.058 * t, 0.738 - 0.015 * sin(PI * t)]), 0.0038, 0.4);
  wear('mouth', 'own', mouthAt, () => F('mouth_def', C.mouth, smile, MB, 0.007, 0.0044, LIPS));
  for (const k in MOUTHS) wear('mouth', k, mouthAt, () => { for (const [role, shape, layer] of MOUTHS[k](0.738, 0.034, 0.0040)) F('mouth_def', paint[role][0], shape, MB, 0.007 + 0.0030 * layer, 0.0030, paint[role][1]); });
  const jaw = poly([...curve(10, (t) => [-0.037 + 0.074 * t, 0.744 - 0.004 * sin(PI * t)]), ...curve(14, (t) => [0.037 * cos(PI * t), 0.741 - 0.040 * sin(PI * t)])], 0.002);
  wear('mouth', '*', mouthAt, () => {
    F('mouth_open', C.mouth, jaw, MB, 0.007, 0.003);
    F('mouth_open', C.tongue, (x, z) => max(jaw(x, z) + 0.004, oval(0, 0.704, 0.028, 0.017)(x, z)), MB, 0.0100, 0.003);
    F('mouth_open', C.white, (x, z) => max(jaw(x, z) + 0.0035, 0.7355 - z), MB, 0.0100, 0.003);
    F('mouth_o', C.mouth, oval(0, 0.722, 0.0205, 0.0265), MB, 0.007, 0.003);
    F('mouth_o', C.tongue, (x, z) => max(oval(0, 0.722, 0.0160, 0.0220)(x, z), oval(0, 0.704, 0.020, 0.013)(x, z)), MB, 0.0100, 0.003);
    F('mouth_worry', C.mouth, line(curve(24, (t) => [-0.034 + 0.068 * t, 0.730 + 0.0055 * sin(5 * PI * t) + 0.006 * sin(PI * t)]), 0.0038, 0.3), MB);
    F('mouth_smirk', C.mouth, any(line(curve(14, (t) => [-0.026 + 0.062 * t, 0.732 - 0.010 * sin(PI * t) + 0.016 * t * t]), 0.0040, 0.4), line([[0.030, 0.752], [0.042, 0.744]], 0.0030, 0.4)), MB);
    F('mouth_tongue', C.mouth, any(line(curve(14, (t) => [-0.033 + 0.066 * t, 0.741 - 0.012 * sin(PI * t)]), 0.0042, 0.3), poly([[-0.017, 0.732], [0.019, 0.732], [0.018, 0.708], [0.001, 0.694], [-0.015, 0.708]], 0.0065)), MB);
    F('mouth_tongue', C.tongue, poly([[-0.015, 0.730], [0.017, 0.730], [0.016, 0.709], [0.001, 0.697], [-0.013, 0.709]], 0.0030), MB, 0.0100, 0.003);
  });

  // --- raincoat
  const skirt = (x, y, z) => {
    const up = soft(z, 0.36, 0.50), leg = soft(0.36 - z, 0, 0.12) * soft(-y, -0.06, 0.10) * 0.62, left = soft(x, -0.07, 0.07);
    return [['chest', up], ['body', (1 - up) * (1 - leg)], ['leg.L', (1 - up) * leg * left], ['leg.R', (1 - up) * leg * (1 - left)]];
  };
  const cloth = (x, y, z) => blend(pearl(x, y, z), C.lilac, 0.45 * soft(0.30 - z, 0, 0.09) + 0.7 * soft(z, 0.60, 0.65));
  const hem = curve(56, (t) => { const a = 2 * PI * t; return [0.2335 * sin(a), 0.008 - 0.190 * cos(a), 0.2235]; });
  coated(() => {
  add(surface(coat, [-0.27, -0.22, 0.19], [0.27, 0.23, 0.68], 0.0110), (x, y, z) => (z < 0.2145 && coat(x, y, z + 0.02) < -0.012 ? blend(C.lilac, C.pantsLow, 0.5) : cloth(x, y, z)), skirt, true, CLOTH);
  add(tube(hem, 0.0105, 0.0105, 8), C.trim, skirt, false, TRIM);
  const D = (shape, box, colour, lift = 0.007, step = 0.0044, zone = colour === C.trim ? TRIM : null) => add(decal(shape, box, step, lift, coat), colour, skirt, false, zone);
  D(line([[-0.004, 0.228], [-0.006, 0.44], [0, 0.590]], 0.0046, 0), [-0.03, 0.225, 0.03, 0.60], C.trim);
  D(mirror(line([[0, 0.588], [0.070, 0.640]], 0.0062, 0.1)), [-0.09, 0.57, 0.09, 0.65], C.trim);
  const buttons = [0.300, 0.375, 0.450, 0.522].map((z) => oval(0.022, z, 0.0095, 0.0095));
  D(any(...buttons), [0, 0.28, 0.05, 0.54], blend(C.line, C.trim, 0.35), 0.007, 0.0026);
  D(any(...[0.300, 0.375, 0.450, 0.522].map((z) => oval(0.022, z, 0.0062, 0.0062))), [0, 0.28, 0.05, 0.54], C.white, 0.0100, 0.0026);
  const pocket = (s) => poly([[s * 0.068, 0.366], [s * 0.160, 0.366], [s * 0.166, 0.290], [s * 0.150, 0.272], [s * 0.084, 0.272], [s * 0.068, 0.288]], 0.006);
  D(two(pocket), [-0.19, 0.25, 0.19, 0.38], blend(C.pearl, C.white, 0.6), 0.005, 0.0044, CLOTH);
  D(two((s) => outline(pocket(s), 0.0034)), [-0.19, 0.25, 0.19, 0.38], C.trim, 0.008);
  D(two((s) => line([[s * 0.066, 0.346], [s * 0.163, 0.346]], 0.0030, 0)), [-0.19, 0.33, 0.19, 0.36], C.seam, 0.008, 0.0044, TRIM);
  D(any(star5(-0.082, 0.520, 0.021, 0.15), star5(0.080, 0.418, 0.020, -0.2)), [-0.12, 0.38, 0.12, 0.55], C.rose);
  D(any(star5(-0.095, 0.425, 0.021, -0.1)), [-0.13, 0.39, -0.06, 0.46], C.violet);
  // the little bunny badge
  const bx = 0.082, bz = 0.494, badge = any(oval(bx, bz, 0.028, 0.023), oval(bx - 0.013, bz + 0.032, 0.0085, 0.020), oval(bx + 0.013, bz + 0.032, 0.0085, 0.020)), bb = [bx - 0.05, bz - 0.04, bx + 0.05, bz + 0.07];
  D((x, z) => badge(x, z) - 0.0045, bb, C.trim, 0.0065, 0.0028); D(badge, bb, C.white, 0.0095, 0.0028);
  D(any(oval(bx - 0.010, bz + 0.002, 0.0030, 0.0036), oval(bx + 0.010, bz + 0.002, 0.0030, 0.0036), line([[bx - 0.004, bz - 0.005], [bx, bz - 0.008], [bx + 0.004, bz - 0.005]], 0.0014, 0)), bb, C.bunny, 0.0125, 0.0018);
  D(any(oval(bx - 0.017, bz - 0.007, 0.0045, 0.0030), oval(bx + 0.017, bz - 0.007, 0.0045, 0.0030)), bb, C.cheek, 0.0125, 0.0018);
  add(backDecal(any(line([[-0.10, 0.54], [-0.13, 0.36]], 0.008), line([[0.11, 0.42], [0.125, 0.33]], 0.006)), [-0.16, 0.30, 0.16, 0.57], 0.0045, 0.006, coat), C.white, skirt);
  });

  // --- sleeves, hands, legs, clogs
  const limbs = [];
  for (const s of [1, -1]) {
    const k = s > 0 ? 'L' : 'R', arm = sleeve(s), box = (a, b, m = 0) => (s > 0 ? [a - m, b + m] : [-b - m, -a + m]);
    const bend = (x, y, z) => { const t = soft((s * x - S2[0]) * along[0] + (y - S2[1]) * along[1] + (z - S2[2]) * along[2], -0.035, 0.035); return [['arm.' + k, 1 - t], ['fore.' + k, t]]; };
    const [x0, x1] = box(0.05, 0.34);
    coated(() => add(surface(arm, [x0, -0.10, 0.30], [x1, 0.09, 0.65], 0.0092), (x, y, z) => (past(s * x, y, z) > -0.006 ? inside : blend(pearl(x * 1.2, y - 0.4, z), C.lilac, 0.35 * soft(s * 0.16 - s * x * s, 0, 0.05))), bend, true, CLOTH));
    const u = [along[2], 0, -along[0]], v = [along[1] * u[2] - along[2] * u[1], along[2] * u[0] - along[0] * u[2], along[0] * u[1] - along[1] * u[0]];
    const cuff = curve(28, (t) => { const c = cos(2 * PI * t) * 0.0605, q = sin(2 * PI * t) * 0.0605; return [0, 1, 2].map((i) => (S3[i] - along[i] * 0.006 + u[i] * c + v[i] * q) * (i === 0 ? s : 1)); });
    const A = (f, colour) => add(decal(f, [x0, 0.34, x1, 0.62], 0.0036, 0.007, arm), colour, bend);
    coated(() => {
      add(tube(cuff, 0.0095, 0.0095, 8), C.trim, 'fore.' + k, false, TRIM);
      A(star5(s * 0.190, 0.492, 0.019, 0.2), C.violet); A(star5(s * 0.236, 0.424, 0.017, -0.2), C.gold);
    });
    limbs.push({ s, k, arm, bend, cuff, box: [x0, x1] });
    const [h0, h1] = box(0.20, 0.36); add(surface(hand(s), [h0, -0.08, 0.24], [h1, 0.03, 0.40], 0.0066), C.skin, 'fore.' + k, true, SKIN);

    const [l0, l1] = box(0, 0.18), knee = (x, y, z) => { const t = soft(0.165 - z, -0.028, 0.028); return [['leg.' + k, 1 - t], ['shin.' + k, t]]; };
    add(surface(trousers(s), [l0, -0.09, 0.05], [l1, 0.10, 0.36], 0.0092), (x, y, z) => blend(C.pants, C.pantsLow, 0.8 * soft(0.0155 - abs(z - 0.124), 0, 0.008) + 0.7 * soft(z, 0.185, 0.23)), knee, true, ['trousers', C.pants]);
    add(surface((x, y, z) => capsule(s * x, y, z, [0.085, 0.008, 0.10], [0.087, 0.008, 0.05], 0.040, 0.042), [l0, -0.06, 0], [l1, 0.08, 0.15], 0.0085), C.skinLow, 'shin.' + k, false, SKIN);
    const clog = shoe(s);
    add(surface(clog, [l0, -0.16, -0.012], [l1, 0.12, 0.11], 0.0074), (x, y, z) => (z < 0.0055 ? (sin(150 * y) > 0.25 ? C.clogLow : blend(C.clogLow, C.hole, 0.35)) : blend(C.clog, C.clogLow, 0.9 * soft(0.026 - z, 0, 0.006))), 'shin.' + k, true, ['shoes', C.clog]);
    add(tube(curve(16, (t) => { const a = PI * (t - 0.5) * 1.16; return [s * 0.088 + 0.063 * sin(a), 0.020 + 0.072 * cos(a), 0.066 + 0.012 * cos(a)]; }), 0.0085, 0.0085, 7), C.clogLow, 'shin.' + k, false, ['shoes', C.clog]);
    const T = (f, colour, lift = 0.006, step = 0.0028) => add(decal(f, [l0, 0.01, l1, 0.10], step, lift, clog), colour, 'shin.' + k);
    T(any(...[[-0.036, 0.050], [-0.018, 0.066], [0.022, 0.066], [0.040, 0.048], [0.026, 0.045]].map(([a, z]) => oval(s * 0.088 + a, z, 0.0048, 0.0040))), C.hole);
    T(star5(s * 0.088 - 0.004, 0.053, 0.0135, 0.1), C.gold, 0.009);
  }

  hairStyles(wear, add, strands, HAIR);
  costumes(wear, add, { skirt, hem, limbs, backDecal });

  // --- things that only show up now and then
  const pillow = (x, y, z) => { const q = hypot(max(abs(x) - 0.185, 0), max(abs(y) - 0.115, 0)), pinch = 0.018 * soft(abs(x) / 0.23 * abs(y) / 0.16, 0.45, 1); return hypot(max(q - 0.02, 0), z - 0.048) - (0.046 - pinch) + (abs(x) > 0.185 || abs(y) > 0.115 ? 0 : 0); };
  add(surface(pillow, [-0.28, -0.21, -0.01], [0.28, 0.21, 0.11], 0.0095), (x, y, z) => blend(C.pearl, C.lilac, 0.8 * soft(0.045 - z, 0, 0.035)), 'pillow');
  for (const o of [-0.075, 0, 0.075]) add(tube(curve(22, (t) => [0.50 + o + 0.020 * sin(4.2 * PI * t + o * 20), -0.05, 0.60 + 0.23 * t + (o === 0 ? 0.045 : 0)]), 0.0125, 0.0065, 8), C.stink, 'smell');
  const pop = star5(-0.40, 1.22, 0.062, 0.12), spark = (x, y, z) => max(pop(x, z), abs(y + 0.05) - 0.012) - 0.007;
  add(surface(spark, [-0.49, -0.09, 1.13], [-0.31, -0.01, 1.31], 0.0070), C.gold, 'star');

  const look = wardrobe.finish();
  return { pos, fields, mats, weights, tris: look.tris, look, soft: softs };
}
