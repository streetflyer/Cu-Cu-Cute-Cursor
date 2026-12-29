// Rera, the young witch who loves making things: head, hair, limbs and face. Her clothes and hair styles are in wardrobe.mjs, her broom, wand,
// craft things and the bird she can turn into are in props.mjs. Every corner carries its own colour (material 56).
import { clamp, lerp, ell, smin, capsule, surface, line, oval, poly, curve, any, mirror, onto, decal as sheet, tube } from '../kit/shape.mjs';
import { Wardrobe, ALONG, ABOVE } from '../kit/look.mjs';
import { EYES, BROWS, LASHES, NOSES, MOUTHS } from '../kit/face.mjs';
import { S1, S2, S3, HAND, hand, soft, blend } from '../iora/model.mjs';
import { hairStyles, costumes } from './wardrobe.mjs';
import { props } from './props.mjs';

export { S1, S2, S3, HAND, soft, blend };
const { sin, cos, max, abs, PI } = Math, OWN = 56;
export const decal = (shape, box, step, lift, field) => sheet(shape, box, step, lift * 0.5, field);

// ---------------------------------------------------------------- joints
export const BONES = [
  // name, parent, joint
  ['body', null, [0, 0.01, 0.27]],
  ['chest', 'body', [0, 0.01, 0.42]],
  ['neck', 'chest', [0, 0.01, 0.61]],
  ['head', 'neck', [0, 0.01, 0.65]],
  ['head.hat', 'head', [0, 0.01, 0.96]],
  ['head.hair', 'head', [0, 0.02, 0.80]],                             // the long part of the hair, which swings
  ['scarf', 'chest', [-0.080, -0.145, 0.600]],                        // the end that hangs down
  ['robe', 'body', [0, 0.08, 0.42]],                                  // the back of the robe, which billows
  ['arm.L', 'chest', S1], ['arm.R', 'chest', [-S1[0], S1[1], S1[2]]],
  ['fore.L', 'arm.L', S2], ['fore.R', 'arm.R', [-S2[0], S2[1], S2[2]]],
  ['leg.L', 'body', [0.066, 0.01, 0.27]], ['leg.R', 'body', [-0.066, 0.01, 0.27]],
  ['shin.L', 'leg.L', [0.076, 0.004, 0.165]], ['shin.R', 'leg.R', [-0.076, 0.004, 0.165]],
  ...['def', 'wide', 'happy', 'shut', 'worry', 'squint', 'wink', 'dizzy'].map((n) => ['eyes_' + n, 'head', [0, -0.21, 0.80]]),
  ...['def', 'open', 'o', 'worry', 'smirk'].map((n) => ['mouth_' + n, 'head', [0, -0.23, 0.74]]),
  ['wand', 'fore.R', [-HAND[0], HAND[1], HAND[2]]],
  // in the lap
  ['sketch', 'body', [0, -0.27, 0.34]], ['book', 'body', [0, -0.28, 0.42]], ['craft', 'body', [0, -0.29, 0.46]], ['knit', 'body', [0, -0.28, 0.45]],
  // loose in the room or in a hand: built around zero, rig.mjs says where they are
  ...['broom', 'pencil', 'sticker', 'crafts', 'yarn', 'album', 'bug', 'feathers', 'spark1', 'spark2', 'spark3', 'spark4'].map((n) => [n, null, [0, 0, 0]]),
  ['bird', null, [0, 0, 0.30]], ['birdhead', 'bird', [0, 0, 0.42]], ['wing.L', 'bird', [0.150, 0.01, 0.38]], ['wing.R', 'bird', [-0.150, 0.01, 0.38]], ['claw.L', 'bird', [0.075, 0.0, 0.13]], ['claw.R', 'bird', [-0.075, 0.0, 0.13]],
].map(([name, parent, at]) => ({ name, parent, at }));
const B = Object.fromEntries(BONES.map((b, i) => [b.name, i]));

// ---------------------------------------------------------------- colours
export const rgb = (r, g, b) => [r / 255, g / 255, b / 255];
export const C = {
  skin: rgb(251, 213, 184), skinLow: rgb(243, 190, 158), blush: rgb(248, 164, 150), hair: rgb(82, 60, 54), hairLit: rgb(122, 90, 76), hairLow: rgb(62, 45, 43), gold: rgb(216, 156, 74), goldLow: rgb(184, 121, 52),
  dark: rgb(48, 28, 26), iris: rgb(112, 62, 38), white: rgb(255, 255, 255), mouth: rgb(150, 58, 56), tongue: rgb(238, 126, 120),
  cloth: rgb(62, 64, 80), clothLow: rgb(45, 46, 62), lining: rgb(58, 68, 122), blue: rgb(66, 112, 194), blueLow: rgb(46, 82, 156), stripe: rgb(222, 172, 98), skirt: rgb(56, 90, 158), skirtLow: rgb(38, 64, 124),
  grey: rgb(172, 174, 184), greyLow: rgb(142, 144, 158), clog: rgb(222, 187, 138), clogLow: rgb(184, 146, 98), hole: rgb(128, 94, 62), wood: rgb(140, 88, 56), woodLow: rgb(104, 62, 42), straw: rgb(224, 182, 108), strawLow: rgb(184, 136, 72),
  star: rgb(255, 214, 104), ice: rgb(150, 212, 255), paper: rgb(255, 250, 236), pink: rgb(244, 134, 168), mint: rgb(120, 208, 186), raven: rgb(72, 74, 94), ravenLow: rgb(50, 51, 70), beak: rgb(112, 108, 118),
};

// ---------------------------------------------------------------- the head
export const skin = (x, y, z) => smin(ell(x, y, z, 0, -0.045, 0.825, 0.188, 0.180, 0.168), ell(x, y, z, 0, -0.075, 0.755, 0.172, 0.145, 0.108), 0.06);
/** From the shoulder down the arm: 0 is the wrist end of the sleeve. */
export const along = (() => { const d = [0, 1, 2].map((i) => S3[i] - S2[i]), l = Math.hypot(...d); return d.map((v) => v / l); })();
export const past = (x, y, z) => (x - S3[0]) * along[0] + (y - S3[1]) * along[1] + (z - S3[2]) * along[2];

export function buildModel() {
  const pos = [], fields = [], mats = [], weights = [], softs = [];
  const wardrobe = new Wardrobe({ eye: 'own', brow: 'own', lash: 'own', nose: 'own', mouth: 'own', hair: 'own', costume: 'own' }), wear = (slot, option, how, fn) => wardrobe.part(slot, option, how, fn);
  /** colour: one colour or a function of the place; bone: a name or a function of the place that gives [[name, weight], ...]; zone: [name, colour] when the colour can be changed, or a function that gives that */
  function add(mesh, colour, bone, rests = false, zone = null) {
    const base = pos.length;
    mesh.V.forEach((p, i) => {
      if (rests && i % 5 === 0) softs.push(pos.length);
      const c = typeof colour === 'function' ? colour(...p) : colour, w = typeof bone === 'string' ? [[bone, 1]] : bone(...p), used = w.filter((v) => v[1] > 0.01).sort((a, b) => b[1] - a[1]).slice(0, 4), sum = used.reduce((a, v) => a + v[1], 0);
      if (used.some(([n]) => B[n] === undefined)) throw new Error('no such bone: ' + used);
      pos.push(p); fields.push([c[0], c[1], c[2], 0, 0]); mats.push(OWN); weights.push(used.map(([n, v]) => [B[n], v / sum]));
      const z = typeof zone === 'function' ? zone(...p) : zone; wardrobe.corner(z ? wardrobe.zone(...z) : undefined);
    });
    for (const t of mesh.T) wardrobe.triangle(t + base);
  }
  const SKIN = ['skin', C.skin];

  // --- face
  add(surface(skin, [-0.22, -0.25, 0.62], [0.22, 0.16, 1.01], 0.0095), (x, y, z) => blend(C.skin, C.skinLow, 0.7 * soft(0.690 - z, 0, 0.05) + 0.6 * soft(z, 0.86, 0.90)), 'head', false, SKIN);
  for (const s of [1, -1]) add(surface((x, y, z) => ell(x, y, z, s * 0.200, -0.118, 0.788, 0.028, 0.024, 0.036), [s * 0.2 - 0.04, -0.16, 0.74], [s * 0.2 + 0.04, -0.08, 0.84], 0.006), C.skin, 'head', false, SKIN);
  const F = (bone, colour, shape, box, lift = 0.007, step = 0.0044, zone = null) => add(decal(shape, box, step, lift, skin), colour, bone, false, zone);
  const EX = 0.096, EZ = 0.800, two = (f) => any(f(-1), f(1)), spot = (x, z) => [x, onto(skin, x, z), z];
  const EYE = ['eye', C.dark], IRIS = ['eye', C.iris], LINE = ['brow', C.dark], LIPS = ['mouth', C.mouth], NOSE = blend(C.skinLow, C.mouth, 0.35), BUTTON = blend(C.blush, C.mouth, 0.35), LIGHT = rgb(172, 104, 62), CHEEK = ['cheek', C.blush];
  F('head', C.blush, mirror(oval(0.134, 0.744, 0.030, 0.0180)), [-0.18, 0.71, 0.18, 0.78], 0.004, 0.0044, CHEEK);
  F('head', blend(C.blush, C.mouth, 0.30), mirror((x, z) => Math.min(...[-0.012, 0.001, 0.014].map((o) => line([[0.130 + o, 0.738], [0.137 + o, 0.750]], 0.0018, 0.3)(x, z)))), [-0.17, 0.73, 0.17, 0.76], 0.006, 0.0022, CHEEK);

  const NB = [-0.04, 0.75, 0.04, 0.80], noseAt = { at: spot(0, 0.768) };
  wear('nose', 'own', noseAt, () => F('head', NOSE, oval(0, 0.768, 0.0085, 0.0055), [-0.02, 0.755, 0.02, 0.785], 0.006, 0.0025, ['nose', NOSE]));
  for (const k in NOSES) wear('nose', k, noseAt, () => { for (const [role, shape, layer] of NOSES[k](0.768, 0.0200)) F('head', role === 'nose' ? BUTTON : blend(BUTTON, C.white, 0.7), shape, NB, 0.006 + 0.0025 * layer, 0.0021, role === 'nose' ? ['nose', BUTTON] : null); });

  // for every pair of eyes: height of the eye, height and tilt of the brow, and the size of the eye for its lashes
  const FACES = { def: [EZ, 0.858, 0.006, 0.0330, 0.0385], wide: [EZ, 0.864, 0.004, 0.0345, 0.0405], worry: [EZ - 0.002, 0.862, 0.018, 0.0350, 0.0410], happy: [EZ, 0.852, 0.004], shut: [EZ, 0.848, 0.004], squint: [EZ, 0.846, -0.010], wink: [EZ, 0.856, 0.004] };
  const EB = [-0.175, 0.73, 0.175, 0.890], eyeAt = (z) => ({ twin: true, at: spot(EX, z), eye: spot(EX, z) });
  wear('brow', 'none', {}, () => {}); wear('lash', 'none', {}, () => {});
  for (const [n, [z, up, tilt, rx, ry]] of Object.entries(FACES)) {
    const bone = 'eyes_' + n, brow = { twin: true, follow: ABOVE, at: spot(EX, up), eye: spot(EX, z) };
    wear('brow', 'own', brow, () => F(bone, C.hairLow, mirror(line([[EX - 0.024, up + tilt], [EX - 0.002, up + 0.004], [EX + 0.023, up - 0.005 - tilt * 0.4]], 0.0036, 0.5)), EB, 0.007, 0.0036, LINE));
    for (const k in BROWS) wear('brow', k, brow, () => F(bone, C.hairLow, BROWS[k](EX, up + 0.001, 0.023, 0.0034, tilt), EB, 0.007, 0.0036, LINE));
    if (!rx) continue;
    const lash = (low) => ({ twin: true, follow: ALONG, at: spot(EX + 0.7 * rx, z + (low ? -0.5 : 0.62) * ry), eye: spot(EX, z) });
    wear('lash', 'own', lash(), () => F(bone, C.dark, mirror(any(line([[EX + rx * 0.62, z + ry * 0.74], [EX + rx * 1.42, z + ry * 0.98]], 0.0036, 0.6), line([[EX + rx * 0.84, z + ry * 0.46], [EX + rx * 1.54, z + ry * 0.58]], 0.0032, 0.6))), EB, 0.007, 0.0030));
    for (const k in LASHES) wear('lash', k, lash(k === 'lower'), () => F(bone, C.dark, LASHES[k](EX, z, rx, ry, 0.0165, 0.0034), EB, 0.0085, 0.0030));
  }
  const downy = mirror(any(line([[EX + 0.020, 0.791], [EX + 0.030, 0.781]], 0.0028, 0.5), line([[EX + 0.030, 0.798], [EX + 0.043, 0.792]], 0.0028, 0.5)));
  for (const k of ['own', ...Object.keys(LASHES)]) wear('lash', k, { twin: true, follow: ALONG, at: spot(EX + 0.028, 0.792), eye: spot(EX, EZ) }, () => F('eyes_shut', C.dark, downy, EB, 0.007, 0.0036));

  // big brown eyes with two lights in them
  const big = (bone, z, k, sides = [1, -1]) => {
    const each = (f) => any(...sides.map(f));
    F(bone, C.dark, each((s) => oval(s * EX, z, 0.0330 * k, 0.0385 * k)), EB, 0.007, 0.0040, EYE);
    F(bone, C.iris, each((s) => (x, y) => max(oval(s * EX, z - 0.005 * k, 0.0268 * k, 0.0300 * k)(x, y), -oval(s * EX, z + 0.001, 0.0150 * k, 0.0180 * k)(x, y))), EB, 0.0095, 0.0040, IRIS);
    F(bone, C.white, any(each((s) => oval(s * EX + 0.010 * k, z + 0.0160 * k, 0.0098 * k, 0.0108 * k)), each((s) => oval(s * EX - 0.012 * k, z - 0.0165 * k, 0.0050 * k, 0.0054 * k))), EB, 0.0125, 0.0024);
  };
  for (const [n, k, sides] of [['def', 1], ['wide', 1.06], ['wink', 1.02, [-1]]]) wear('eye', 'own', eyeAt(EZ), () => big('eyes_' + n, EZ, k, sides));
  wear('eye', 'own', eyeAt(EZ - 0.002), () => {                       // frightened: a lot of white around a small eye
    const z = EZ - 0.002; F('eyes_worry', C.dark, mirror(oval(EX, z, 0.0365, 0.0415)), EB, 0.007, 0.0040, EYE); F('eyes_worry', C.white, mirror(oval(EX, z, 0.0315, 0.0365)), EB, 0.0095, 0.0036);
    F('eyes_worry', C.iris, mirror(oval(EX - 0.003, z - 0.002, 0.0175, 0.0200)), EB, 0.0120, 0.0030, IRIS); F('eyes_worry', C.dark, mirror(oval(EX - 0.003, z - 0.002, 0.0105, 0.0125)), EB, 0.0145, 0.0026, EYE); F('eyes_worry', C.white, two((s) => oval(s * (EX - 0.003) + 0.005, z + 0.006, 0.0050, 0.0055)), EB, 0.0170, 0.0020);
  });
  const paint = { dark: [C.dark], eye: [C.dark, EYE], iris: [LIGHT, ['eye', LIGHT]], white: [C.white], mouth: [C.mouth, LIPS], tongue: [C.tongue] };
  for (const k in EYES) for (const [n, z, r, sides] of [['def', EZ, 0.037, [1, -1]], ['wide', EZ, 0.0400, [1, -1]], ['worry', EZ - 0.002, 0.0400, [1, -1]], ['wink', EZ, 0.037, [-1]]]) wear('eye', k, eyeAt(z), () => {
    for (const [role, shape, layer] of EYES[k](EX, z, r, sides)) F('eyes_' + n, paint[role][0], shape, EB, 0.007 + 0.0027 * layer, 0.0032, paint[role][1]);
  });
  wear('eye', '*', eyeAt(EZ), () => {
    F('eyes_happy', C.dark, mirror(line(curve(12, (t) => [EX - 0.032 + 0.064 * t, 0.790 + 0.027 * sin(PI * t)]), 0.0056, 0.4)), EB);
    F('eyes_shut', C.dark, mirror(line(curve(12, (t) => [EX - 0.032 + 0.064 * t, 0.798 - 0.015 * sin(PI * t)]), 0.0052, 0.4)), EB);
    F('eyes_squint', C.dark, mirror(line([[EX + 0.030, 0.822], [EX - 0.022, 0.800], [EX + 0.030, 0.780]], 0.0056, 0.3)), EB);
    F('eyes_wink', C.dark, line(curve(12, (t) => [EX - 0.031 + 0.062 * t, 0.792 + 0.022 * sin(PI * t)]), 0.0058, 0.4), EB);
    F('eyes_dizzy', C.dark, mirror(line(curve(40, (t) => [EX + (0.004 + 0.028 * t) * cos(13 * t), EZ + (0.004 + 0.028 * t) * sin(13 * t)]), 0.0040, 0.1)), EB);
  });

  const MB = [-0.07, 0.665, 0.07, 0.760], mouthAt = { at: spot(0, 0.726) }, smile = line(curve(14, (t) => [-0.027 + 0.054 * t, 0.729 - 0.0125 * sin(PI * t)]), 0.0036, 0.4);
  wear('mouth', 'own', mouthAt, () => F('mouth_def', C.mouth, smile, MB, 0.007, 0.0040, LIPS));
  for (const k in MOUTHS) wear('mouth', k, mouthAt, () => { for (const [role, shape, layer] of MOUTHS[k](0.732, 0.034, 0.0040)) F('mouth_def', paint[role][0], shape, MB, 0.007 + 0.0030 * layer, 0.0030, paint[role][1]); });
  const jaw = poly([...curve(10, (t) => [-0.035 + 0.070 * t, 0.738 - 0.004 * sin(PI * t)]), ...curve(14, (t) => [0.035 * cos(PI * t), 0.735 - 0.038 * sin(PI * t)])], 0.002);
  wear('mouth', '*', mouthAt, () => {
    F('mouth_open', C.mouth, jaw, MB, 0.007, 0.003);
    F('mouth_open', C.tongue, (x, z) => max(jaw(x, z) + 0.004, oval(0, 0.700, 0.027, 0.017)(x, z)), MB, 0.0100, 0.003);
    F('mouth_o', C.mouth, oval(0, 0.716, 0.0205, 0.0265), MB, 0.007, 0.003);
    F('mouth_o', C.tongue, (x, z) => max(oval(0, 0.716, 0.0160, 0.0220)(x, z), oval(0, 0.698, 0.020, 0.013)(x, z)), MB, 0.0100, 0.003);
    const wail = poly([...curve(12, (t) => [-0.034 * cos(PI * t), 0.714 + 0.026 * sin(PI * t)]), ...curve(8, (t) => [0.034 - 0.068 * t, 0.706 + 0.006 * sin(PI * t)])], 0.003);
    F('mouth_worry', C.mouth, wail, MB, 0.007, 0.003); F('mouth_worry', C.tongue, (x, z) => max(wail(x, z) + 0.004, oval(0, 0.706, 0.024, 0.012)(x, z)), MB, 0.0100, 0.003);
    F('mouth_smirk', C.mouth, any(line(curve(14, (t) => [-0.022 + 0.052 * t, 0.726 - 0.009 * sin(PI * t) + 0.012 * t * t]), 0.0038, 0.4)), MB);
  });

  // --- neck, bare arms and legs; clothes go over them
  add(surface((x, y, z) => capsule(x, y, z, [0, 0.010, 0.58], [0, -0.005, 0.71], 0.054, 0.056), [-0.09, -0.09, 0.51], [0.09, 0.09, 0.78], 0.0090), (x, y, z) => blend(C.skin, C.skinLow, 0.8 * soft(z, 0.63, 0.67)), (x, y, z) => { const t = soft(z, 0.62, 0.69); return [['head', t], ['chest', 1 - t]]; }, false, SKIN);
  const limbs = [];
  for (const s of [1, -1]) {
    const k = s > 0 ? 'L' : 'R', box = (a, b) => (s > 0 ? [a, b] : [-b, -a]), [x0, x1] = box(0.03, 0.37), [h0, h1] = box(0.20, 0.36), [l0, l1] = box(0, 0.19);
    const bend = (x, y, z) => { const t = soft((s * x - S2[0]) * along[0] + (y - S2[1]) * along[1] + (z - S2[2]) * along[2], -0.035, 0.035); return [['arm.' + k, 1 - t], ['fore.' + k, t]]; };
    const knee = (x, y, z) => { const t = soft(0.165 - z, -0.028, 0.028); return [['leg.' + k, 1 - t], ['shin.' + k, t]]; };
    add(surface((x, y, z) => { const X = s * x; return smin(capsule(X, y, z, S1, S2, 0.034, 0.032), capsule(X, y, z, S2, S3, 0.032, 0.027), 0.02); }, [x0, -0.07, 0.32], [x1, 0.07, 0.65], 0.0085), C.skin, bend, false, SKIN);
    add(surface(hand(s), [h0, -0.08, 0.24], [h1, 0.03, 0.40], 0.0066), C.skin, 'fore.' + k, true, SKIN);
    add(surface((x, y, z) => { const X = s * x; return smin(capsule(X, y, z, [0.066, 0.01, 0.28], [0.076, 0.004, 0.165], 0.050, 0.043), capsule(X, y, z, [0.076, 0.004, 0.165], [0.083, 0.008, 0.06], 0.043, 0.036), 0.01); }, [l0, -0.07, 0.01], [l1, 0.08, 0.36], 0.0085), (x, y, z) => blend(C.skin, C.skinLow, 0.8 * soft(z, 0.18, 0.24)), knee, true, SKIN);
    limbs.push({ s, k, bend, knee, arm: [x0, x1], leg: [l0, l1] });
  }

  hairStyles(wear, add);
  costumes(wear, add, limbs);
  props(add);

  const look = wardrobe.finish();
  return { pos, fields, mats, weights, tris: look.tris, look, soft: softs };
}
