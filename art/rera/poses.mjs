// Everything Rera does. Each movement is a function of t (0..1) that returns a pose:
//   root   yaw roll spin (degrees), bx by (slide), air (height above the floor; the floor itself is found by the kit)
//   body   bp lean forward, br lean sideways, bt twist, cp ct the same for the chest, sq squash (+ is taller)
//   head   hp nod down, hy turn, hr tilt     arms  aL/aR = [forward, outward, turn, elbow, elbow inward, stretch]; reach([x, y, z]) finds them
//   legs   lL/lR = [forward, outward, lift, knee, shin inward]     cloth  hair scarf = [back, sideways], robe back, hat = [nod, turn, tilt]
//   face   eye, mouth, lid (1 is open)       things  how big each is (0 is away), and where: see rig.mjs
//   magic  sparks = four times [x, y, z, size]     raven  me and raven are the sizes of the girl and the raven; fly, peck, wings, claws move it
import { TAU, add, mix, clamp, ease, out, quick, bump, keys, blink } from '../kit/motion.mjs';
import { reach } from './rig.mjs';

const { sin, cos, abs, max, min } = Math;
const NO16 = Array(16).fill(0);
const REST = {
  yaw: 0, roll: 0, spin: 0, bx: 0, by: 0, air: 0, bp: 0, br: 0, bt: 0, cp: 0, ct: 0, sq: 0, hp: 0, hy: 0, hr: 0,
  aL: [0, 0, 0, 0, 0, 0], aR: [0, 0, 0, 0, 0, 0], lL: [0, 0, 0, 0, 0], lR: [0, 0, 0, 0, 0], hair: [0, 0], scarf: [0, 0], robe: 0, hat: [0, 0, 0], lid: 1, eye: 'def', mouth: 'def',
  hatOff: 0, hatAt: [-0.40, -0.06, 0], wand: 0, wandTurn: [0, 0, 0], sketch: 0, book: 0, craft: 0, knit: 0, broom: 0, pencil: 0, pencilAt: [0.03, -0.050, -0.030], pencilTurn: [-25, 0, -38], sticker: 0, crafts: 0, yarn: 0, album: 0, bug: 0, bugAt: [0.6, -0.1, 0, 0, 0],
  feathers: 0, featherTurn: 0, sparks: NO16, sparkTurn: 0, me: 1, raven: 0, fly: [0, 0, 0, 0, 0, 0], peck: [0, 0, 0], wings: [0, 0, 0], claws: [0, 0],
};
const LISTS = Object.keys(REST).filter((k) => Array.isArray(REST[k]));
const P = (...o) => { const p = Object.assign({}, REST, ...o); for (const k of LISTS) p[k] = REST[k].map((d, i) => p[k][i] ?? (p[k] === REST[k] ? d : 0)); return p; };
const both = (a, l) => ({ aL: a, aR: a, ...(l ? { lL: l, lR: l } : {}) });
const MOOD = {
  calm: { eye: 'def', mouth: 'def' }, bright: { eye: 'wide', mouth: 'def' }, joy: { eye: 'wide', mouth: 'open' }, sweet: { eye: 'happy', mouth: 'def' }, laugh: { eye: 'happy', mouth: 'open' }, busy: { eye: 'def', mouth: 'smirk' },
  shock: { eye: 'worry', mouth: 'o' }, sleep: { eye: 'shut', mouth: 'def' }, yawn: { eye: 'shut', mouth: 'o' }, scared: { eye: 'worry', mouth: 'worry' }, sly: { eye: 'wink', mouth: 'open' }, dizzy: { eye: 'dizzy', mouth: 'o' }, effort: { eye: 'squint', mouth: 'o' },
};
/** Four sparks going round: r how far, z how high, k how big. */
const ring = (a, r, z, k, spread = 0.10) => [0, 1, 2, 3].flatMap((i) => { const w = a + i * TAU / 4; return [r * cos(w), r * sin(w) * 0.8, z + spread * sin(w * 2 + i), k]; });

// ---------------------------------------------------------------- where hands go
const CHEEK = reach([0.170, -0.265, 0.775], [55, 0, 0, 95, 20, 0]), GIGGLE = reach([0.056, -0.300, 0.725], [55, 0, 30, 85, 30, 0]), MOUTH = reach([0.045, -0.310, 0.775], [60, 0, 30, 95, 30, 0]);
const CHIN = reach([0.060, -0.295, 0.705], [55, 0, 30, 90, 30, 0]), KNEES = reach([0.070, -0.235, 0.360], [55, 0, 40, 25, 30, 0]), BROW = reach([0.150, -0.290, 0.895], [90, 10, 10, 70, 10, 0]), CHEST = reach([0.078, -0.215, 0.515], [30, 0, 40, 75, 40, 0]);
const UP = reach([0.390, -0.120, 0.800], [20, 110, 0, 14, -10, 0.2]), HIGH = reach([0.370, -0.140, 0.900], [25, 125, 0, 14, 0, 0.28]), BACK = [-32, 20, 0, 0, 0, 0.04];
const GRIP = { aL: reach([0.030, -0.345, 0.420], [55, 0, 30, 20, 30, 0.1]), aR: reach([0.036, -0.255, 0.375], [45, 0, 30, 30, 30, 0]) };
const DRAWL = reach([0.150, -0.270, 0.375], [40, 0, 20, 50, 20, 0]), DRAWR = reach([0.070, -0.270, 0.430], [45, 0, 30, 60, 30, 0]), READ = reach([0.150, -0.285, 0.385], [45, 0, 20, 50, 20, 0]), HOLD = reach([0.108, -0.290, 0.440], [45, 0, 30, 60, 30, 0]), KNIT = reach([0.150, -0.265, 0.400], [45, 0, 20, 55, 20, 0]);
const PASTE = reach([0.080, -0.330, 0.250], [60, 0, 30, 10, 20, 0.2]), POINT = reach([0.150, -0.390, 0.600], [85, 0, 10, 8, 10, 0.25]), RAISE = reach([0.350, -0.190, 0.830], [35, 112, 0, 16, -10, 0.24]);

// ---------------------------------------------------------------- postures
const STAND = P();
const SIT = P({ bp: -5, hp: 3, sq: -0.02, ...both(BACK), lL: [80, 14, 0, 0], lR: [80, 14, 0, 0], robe: 30 });
const CROSS = P({ bp: 4, hp: 5, hat: [-9, 0, 0], sq: -0.02, lL: [80, 40, 0, 96, 62], lR: [84, 40, 0, 96, 62], robe: 26 });               // cross-legged
const KNEEL = P({ bp: 4, hp: 5, hat: [-9, 0, 0], sq: -0.02, lL: [44, 9, 0, 132], lR: [44, 9, 0, 132], robe: 12 });
const HUG = P({ bp: 4, hp: -2, sq: -0.03, ...both(KNEES), lL: [126, 1, 0, 104], lR: [126, 1, 0, 104], robe: 20 });
const TUMMY = P({ bp: 84, hp: -72, by: 0.12, ...both([128, -6, 20, 70, 10, 0]), lL: [0, 4, 0, 82], lR: [0, 4, 0, 82], hat: [-14, 0, 0], hair: [-18, 0] });
const SLEEP = P({ roll: -84, bx: 0.12, hr: 14, hp: 14, bp: 8, aL: GIGGLE, aR: GIGGLE, lL: [62, 0, 0, 70], lR: [48, 0, 0, 62], hatOff: 1, hair: [6, 30], scarf: [20, 25] });
const CROUCH = P({ bp: 20, hp: -6, sq: -0.06, lL: [70, 5, 0, 104], lR: [70, 5, 0, 104], robe: 10, hair: [8, 0] });
const RIDE = P({ ...GRIP, bp: 15, hp: -8, air: 0.10, broom: 1, lL: [66, 0, 0, 92], lR: [54, 0, 0, 84], hair: [50, 0], scarf: [66, 20], robe: 46, hat: [-7, 0, 0] });
const PERCH = P({ me: 0, raven: 1, wings: [-78, -78, 0] });
const breathe = (p, t, n = 1, k = 1) => { const s = sin(TAU * n * t) * k; return add(p, { sq: 0.012 * s, hp: 1.4 * s, aL: [0, 2 * s], aR: [0, 2 * s], hair: [0.8 * s] }); };
const stand = (m) => P(MOOD[m || 'calm']);

// ---------------------------------------------------------------- making things: all of these start and end in SIT, so they are played as loops
const draw = (t) => { const w = TAU * t, s = sin(w * 8), look = ease((sin(w - 0.6) - 0.35) * 2.2); const p = add(P(CROSS, MOOD.calm, { aL: DRAWL, aR: DRAWR, sketch: 1, pencil: 1 }), { hp: 4 - 11 * look, hy: -5 + 14 * look, hr: 4 * sin(w), aR: [4 * s * (1 - look), 3 * sin(w * 3) + 5 * cos(w * 2), 0, -4 * s * (1 - look)] }); return { ...p, mouth: look > 0.5 ? 'smirk' : 'def', lid: blink(t, 0.12, 0.66) }; };
const craft = (t) => { const w = TAU * t, s = sin(w * 2); return { ...add(P(KNEEL, MOOD.joy, { ...both(HOLD), craft: 1, crafts: 1 }), { hr: 7 * sin(w), hy: 6 * sin(w + 0.8), hp: 2 + 3 * cos(w * 2), aL: [3 * s, 0, 0, 3 * s], aR: [-3 * s, 0, 0, -3 * s], br: 2 * sin(w) }), sparks: ring(w, 0.46, 0.62, 0.55 + 0.25 * sin(w * 3), 0.14), sparkTurn: 20 * sin(w), mouth: sin(w) > -0.2 ? 'open' : 'smirk', lid: blink(t, 0.34, 0.80) }; };
const knit = (t) => { const w = TAU * t, s = sin(w * 6); return { ...add(P(CROSS, MOOD.calm, { ...both(KNIT), knit: 1, yarn: 1 }), { hr: 5 * sin(w), hp: 6 + 2 * sin(w * 2), hy: 4 * cos(w), aL: [3 * s, 0, 4 * s, 4 * s], aR: [-3 * s, 0, -4 * s, -4 * s], br: 1.5 * sin(w) }), lid: blink(t, 0.25, 0.72) }; };
const scrap = (t) => { const w = TAU * t, d = ease(0.5 + 0.9 * sin(w * 2)); return { ...add(mix(P(KNEEL, MOOD.busy, { bp: 6, hp: -2, aL: PASTE, aR: CHIN, album: 1, sticker: 1 }), P(KNEEL, MOOD.busy, { bp: 18, hp: -10, hat: [-16, 0, 0], aL: PASTE, aR: PASTE, album: 1, sticker: 1 }), d), { hr: 8 * sin(w), hy: 10 * cos(w) * (1 - d) }), mouth: d < 0.3 ? 'open' : 'smirk', lid: blink(t, 0.40, 0.88) }; };
const read = (t) => { const w = TAU * t; const up = [0, 1, 2, 3].flatMap((i) => { const q = (t * 2 + i / 4) % 1; return [0.09 * sin(i * 2.4 + 3 * q), -0.26, 0.50 + 0.34 * q, 0.75 * sin(Math.PI * q)]; }); return { ...add(breathe(P(SIT, MOOD.bright, { bp: 2, hp: 10, ...both(READ), book: 1 }), t, 2, 0.6), { hy: 8 * sin(w), hr: 4 * sin(w + 0.6), lL: [2 * sin(w * 2), 5 * sin(w * 2)], lR: [-2 * sin(w * 2), 5 * sin(w * 2)] }), sparks: up, mouth: sin(w) > 0 ? 'open' : 'def', lid: blink(t, 0.30, 0.78) }; };

// ---------------------------------------------------------------- movements: [frames, loops, frames per second, pose]
export const CLIPS = {
  idle: [48, true, 12, (t) => { const w = TAU * t; return { ...add(breathe(stand(), t, 2), { hy: 5 * sin(w - 0.6), hr: 3.5 * sin(w), br: 1.2 * sin(w), hair: [2 * sin(w + 0.4), -1.5 * sin(w - 0.5)], scarf: [2 * sin(2 * w), 2 * sin(w - 0.6)] }), lid: blink(t, 0.30, 0.82) }; }],
  walk: [16, true, 24, (t) => {
    const w = TAU * t, s = sin(w), c = cos(w);
    return P(MOOD.calm, { bp: 3, br: 3 * s, bt: -5 * s, sq: 0.03 * (abs(s) - 0.5), hp: 2 * cos(2 * w - 0.6), hr: -3 * sin(w - 0.5), hy: 4 * s, hair: [10 + 4 * sin(2 * w - 0.7), -5 * sin(w - 0.6)], scarf: [10 + 7 * sin(2 * w - 1), 6 * sin(w - 0.7)], robe: 10 + 4 * sin(2 * w - 0.8), hat: [2 * sin(2 * w - 0.9), 0, 0],
      lL: [-34 * s, 0, 0.020 * max(0, -c), 34 * max(0, -c)], lR: [34 * s, 0, 0.020 * max(0, c), 34 * max(0, c)], aL: [26 * s, 5, 0, 10 + 8 * s], aR: [-26 * s, 5, 0, 10 - 8 * s] });
  }],
  // she does not run, she flies
  run: [24, true, 24, (t) => {
    const w = TAU * t, s = sin(w), f = sin(4 * w), q = [0, 1, 2, 3].flatMap((i) => { const a = (t * 2 + i / 4) % 1; return [0.09 * sin(i * 2.6) + 0.03 * s, 0.56 + 0.34 * a, 0.26 + 0.10 * sin(i * 4 + 1) - 0.04 * a, 0.95 * sin(Math.PI * min(1, a + 0.12))]; });
    return { ...add(P(RIDE, MOOD.joy), { air: 0.028 * s, bp: 2.5 * cos(w), hp: -2 * cos(w - 0.4), br: 2.5 * sin(w - 0.8), hr: 3 * sin(w - 0.3), hair: [5 * f, 4 * sin(4 * w - 1)], scarf: [7 * sin(4 * w - 0.5), 6 * sin(4 * w - 1.4)], robe: 5 * sin(4 * w - 1), hat: [2 * sin(4 * w), 0, 0], lL: [4 * s, 0, 0, 6 * cos(w)], lR: [-4 * s, 0, 0, -6 * cos(w)] }), sparks: q, sparkTurn: 25 * s };
  }],
  sit: [12, false, 24, (t) => add(mix(stand(), P(SIT, MOOD.calm), ease(t)), { bp: 14 * bump(t, 0, 0.9), sq: -0.05 * bump(t, 0.5, 1) })],
  sit_loop: [48, true, 12, (t) => { const w = TAU * t, k = sin(2 * w); return { ...add(breathe(P(SIT, MOOD.calm), t, 2), { hy: 9 * sin(w), hr: 5 * sin(w + 0.9), hair: [0, 3 * sin(w - 0.4)], lL: [3 * k, 5 * k], lR: [-3 * k, 5 * k] }), lid: blink(t, 0.22, 0.70) }; }],
  load: [60, true, 15, read],
  lie: [16, false, 20, (t) => mix(P(SIT, MOOD.calm), P(TUMMY, MOOD.calm), ease(t))],
  lie_loop: [48, true, 10, (t) => { const w = TAU * t; return { ...add(breathe(P(TUMMY, MOOD.calm), t, 2, 0.6), { hr: 6 * sin(w), hy: 7 * sin(w + 0.7), lL: [0, 0, 0, 24 * sin(2 * w)], lR: [0, 0, 0, -24 * sin(2 * w)] }), lid: blink(t, 0.4, 0.9) }; }],
  sleep_in: [20, false, 18, (t) => keys(t, [0, P(TUMMY, MOOD.calm)], [0.35, add(P(HUG, MOOD.yawn), { hr: -8 })], [1, P(SLEEP, MOOD.sleep)])],
  sleep: [48, true, 12, (t) => { const s = sin(TAU * t); return add(P(SLEEP, MOOD.sleep), { sq: 0.020 * s, hp: -1.5 * s }); }],
  wake: [34, false, 20, (t) => { const y = P(MOOD.sleep, { bp: -5, hp: -6, sq: 0.06, ...both(UP) }); return keys(t, [0, P(SLEEP, MOOD.sleep)], [0.30, add(P(HUG, MOOD.sleep), { hr: 9 })], [0.42, P(HUG, MOOD.calm, { lid: 0.5 })], [0.64, y, out], [0.82, add(y, { hr: 8, br: 5 })], [1, stand()]); }],
  // a click: a flick of the wand, or a tap with the other hand
  tap_l: [18, false, 26, (t) => { const up = P(MOOD.bright, { bp: -4, br: -4, hp: -4, sq: 0.03, aR: RAISE, wand: 1 }), hit = P(MOOD.sly, { bp: 8, br: 2, bt: 14, hy: -8, sq: -0.03, aR: POINT, wand: 1, wandTurn: [-80, 0, 0], robe: 12, hair: [12, 0] }), p = keys(t, [0, P(MOOD.calm, { wand: 1 })], [0.28, up, out], [0.44, hit, quick], [0.74, hit], [1, P(MOOD.calm, { wand: 1 })]), q = clamp((t - 0.42) / 0.40), k = sin(Math.PI * q); return { ...p, sparks: [[-0.02, 0.62], [0.13, 0.50], [-0.17, 0.52], [-0.02, 0.36]].flatMap(([x, z]) => [-0.14 + (x + 0.02) * (0.4 + 1.4 * q), -0.72 - 0.16 * q, 0.52 + (z - 0.52) * (0.4 + 1.3 * q), 1.25 * k]), sparkTurn: 60 * q }; }],
  tap_r: [13, false, 28, (t) => { const up = P(MOOD.joy, { bp: -5, br: 4, hr: -5, hp: -4, sq: 0.03, aL: [50, 74, 0, 30, -10, 0.10] }), hit = P(MOOD.laugh, { bp: 10, br: -3, sq: -0.05, aL: [92, -4, 0, 6, 0, 0.14], hair: [10, 0] }); return keys(t, [0, stand()], [0.32, up, out], [0.52, hit, quick], [0.68, hit], [1, stand()]); }],
  both: [16, false, 28, (t) => { const hit = P(MOOD.laugh, { bp: 14, hp: 2, sq: -0.07, ...both([84, -6, 0, 12, 0, 0.12]), hair: [14, 0] }); return keys(t, [0, stand()], [0.36, P(MOOD.joy, { air: 0.05, bp: -8, hp: -6, sq: 0.05, ...both([20, 96, 0, 20, -20, 0.14]) }), out], [0.55, hit, quick], [0.70, hit], [1, stand()]); }],
  // a loop on the broom
  roll: [22, true, 26, (t) => ({ ...P(RIDE, MOOD.laugh, { spin: -360 * t, bp: 24, hp: 2, air: 0.06, me: 0.74, broom: 0.74, hair: [40, 0], scarf: [50, 0], robe: 40 }), hat: [6, 0, 0] })],
  dizzy: [54, false, 24, (t) => {
    const tuck = P(MOOD.dizzy, { sq: -0.03, ...both([0, 48, 0, 10, 0]), hair: [12, 0], scarf: [16, 0], robe: 20 }), plop = P(SIT, MOOD.dizzy, { yaw: 720, hr: 14, hat: [6, 0, 10] });
    if (t < 0.34) { const q = t / 0.34, w = q * TAU * 3; return add(mix(P(MOOD.dizzy), tuck, clamp(q * 4)), { yaw: 720 * (q * 0.75 + 0.25 * out(q)), br: 8 * sin(w), lL: [28 * sin(w)], lR: [-28 * sin(w)] }); }
    const wob = (a) => add(tuck, { yaw: 720, br: a, bx: a * 0.004, hr: a * 0.8 });
    const p = keys(t, [0.34, wob(0)], [0.38, wob(11)], [0.44, wob(-13)], [0.49, wob(9)], [0.60, plop, quick], [0.86, plop], [1, P(MOOD.calm, { yaw: 720 })]), k = bump(t, 0.56, 0.90);
    return add(p, { hr: 12 * sin(t * 42) * k, hp: 6 * cos(t * 42) * k });
  }],
  purr: [40, true, 16, (t) => { const w = 2 * TAU * t, s = sin(w); return P(MOOD.sweet, { yaw: -360 * t, air: 0.018 * abs(s), br: 7 * s, sq: 0.04 * abs(s) - 0.02, hr: 10 * sin(w - 0.4), hair: [8, -8 * sin(w - 0.5)], scarf: [10, -8 * s], robe: 14, ...both(CHEEK), lL: [-16 * s, 0, 0, 16 * max(0, s)], lR: [16 * s, 0, 0, 16 * max(0, -s)] }); }],
  stretch: [36, false, 20, (t) => { const tall = P(MOOD.sleep, { bp: -6, hp: -7, sq: 0.07, ...both(HIGH) }); return keys(t, [0, stand()], [0.26, tall, out], [0.44, add(tall, { br: 9, hr: 7 })], [0.64, add(tall, { br: -9, hr: -7 })], [0.80, P(MOOD.sweet, { ...both([0, 50, 0, 10, 0]) })], [1, stand()]); }],
  meow: [26, false, 22, (t) => { const c = P(MOOD.joy, { bp: -3, hp: -7, sq: 0.04, ...both(add({ a: CHEEK }, { a: [0, 12, 0, -6, -14] }).a) }); return keys(t, [0, stand()], [0.18, P(MOOD.calm, { sq: -0.05, hp: 6 })], [0.36, c, out], [0.52, add(c, { hr: 6, sq: -0.03 })], [0.70, add(c, { hr: -4 })], [1, stand()]); }],
  grab: [16, true, 18, (t) => { const w = TAU * t, s = sin(w); return P(MOOD.joy, { bp: 14 + 3 * sin(2 * w), hp: -10, hr: 5 * s, sq: -0.05, aL: [78 + 12 * s, -4, 0, 14], aR: [78 - 12 * s, -4, 0, 14], lL: [14, 6, 0, 20], lR: [-12, 6, 0, 14], hair: [10, 5 * s], robe: 10 }); }],
  // combing her hair with her fingers
  groom: [40, true, 16, (t) => { const w = TAU * 2 * t, s = sin(w), a = reach([0.215, -0.235, 0.660], [55, 10, 0, 85, 10, 0]); return add(P(SIT, MOOD.sweet, { ...both(a), bp: 0 }), { hr: 9 * sin(w / 2), hy: 6 * sin(w / 2 + 1), aL: [14 * s, 0, 0, -12 * s], aR: [-14 * s, 0, 0, 12 * s], hair: [0, 5 * sin(w / 2 - 0.5)] }); }],
  scratch: [16, true, 22, (t) => { const s = sin(TAU * t); return add(P(SIT, MOOD.laugh), { bp: -2 + 2 * abs(s), hp: -6 + 5 * sin(2 * TAU * t), lL: [20 * s + 6], lR: [-20 * s + 6] }); }],
  yawn: [38, false, 16, (t) => { const s = P(SIT, MOOD.calm), big = P(SIT, MOOD.yawn, { hp: -9, sq: 0.03, aR: MOUTH }); return keys(t, [0, s], [0.14, { ...s, lid: 0.45 }], [0.32, { ...add(big, { hp: 5 }), eye: 'shut', mouth: 'def' }], [0.44, big, out], [0.68, add(big, { hr: 7 })], [0.86, { ...s, lid: 0.35 }], [1, s]); }],
  loaf: [48, true, 10, (t) => { const w = TAU * t; return { ...add(breathe(P(HUG, MOOD.calm), t, 2, 0.8), { hr: 5 * sin(w), hy: 6 * sin(w + 0.8) }), lid: blink(t, 0.2, 0.62) }; }],
  // tiptoeing with the wand ready
  stalk: [20, true, 24, (t) => { const w = TAU * t, s = sin(w), c = cos(w); return P(MOOD.busy, { bp: 14, hp: -8, br: 4 * s, hr: 5 * sin(w - 0.4), sq: 0.03 * abs(s) - 0.04, aL: CHEST, aR: add({ a: CHEST }, { a: [14, 6] }).a, wand: 1, robe: 8, lL: [-22 * s + 16, 0, 0.02 * max(0, -c), 26 + 44 * max(0, -c)], lR: [22 * s + 16, 0, 0.02 * max(0, c), 26 + 44 * max(0, c)] }); }],
  pounce: [20, false, 26, (t) => {
    const low = P(MOOD.busy, { bp: 24, hp: -12, sq: -0.08, ...both(CHEST), lL: [42, 4, 0, 74], lR: [42, 4, 0, 74] }), fly = P(MOOD.joy, { air: 0.15, bp: -4, hp: -6, sq: 0.06, ...both([24, 96, 0, 18, -20, 0.15]), lL: [-18, 10, 0, 46], lR: [-18, 10, 0, 46], hair: [24, 0], scarf: [40, 0], robe: 34 }), land = P(MOOD.joy, { bp: 6, sq: -0.05, ...both([40, 74, 0, 24, -20, 0.12]), hair: [-4, 0] });
    return keys(t, [0, low], [0.16, add(low, { sq: -0.03 })], [0.46, fly, out], [0.68, land, quick], [0.86, land], [1, stand()]);
  }],
  leap: [22, false, 24, (t) => {
    const crouch = P(MOOD.bright, { bp: 14, hp: -4, sq: -0.08, ...both([-34, 10]), lL: [36, 4, 0, 62], lR: [36, 4, 0, 62] }), air = P(MOOD.joy, { air: 0.18, bp: -5, hp: -6, sq: 0.05, ...both(UP), lL: [-10, 6, 0, 62], lR: [-24, 6, 0, 40], hair: [26, 0], scarf: [44, 0], robe: 38, hat: [-5, 0, 0] });
    return keys(t, [0, stand()], [0.20, crouch], [0.48, air, out], [0.60, add(air, { hr: 6 })], [0.80, P(MOOD.laugh, { sq: -0.07, ...both([10, 40]), lL: [22, 4, 0, 40], lR: [22, 4, 0, 40] }), quick], [1, stand()]);
  }],
  // a twirl with the robe flying
  tail: [28, true, 22, (t) => { const w = TAU * 4 * t, s = sin(w); return P(MOOD.laugh, { yaw: 360 * t, br: -5, air: 0.018 * abs(s), hr: -6, hp: -5, hair: [22, 0], scarf: [40, -20], robe: 34, lL: [-28 * s, 0, 0, 24 * max(0, s)], lR: [28 * s, 0, 0, 24 * max(0, -s)], aL: [0, 58 + 6 * s, 0, 8], aR: [0, 58 - 6 * s, 0, 8] }); }],
  belly: [64, false, 18, (t) => {
    const back = P(MOOD.laugh, { bp: -76, hp: 30, by: -0.16, aL: CHEST, aR: CHEST, lL: [52, 12, 0, 40], lR: [52, 12, 0, 40], hatOff: 1, hatAt: [0.42, 0.30, 20] }), s = P(SIT, MOOD.laugh);
    const p = keys(t, [0, stand()], [0.10, P(MOOD.laugh, { bp: 12, ...both(GIGGLE) })], [0.22, s, quick], [0.33, back], [0.76, back], [0.86, s], [1, stand()]), w = TAU * 5 * (t - 0.33) / 0.43, k = max(0, bump(t, 0.33, 0.76)) ** 0.5;
    return add(p, { br: 9 * sin(w / 2.5) * k, hr: 8 * sin(w / 2.5 + 0.5) * k, sq: 0.02 * sin(2 * w) * k, lL: [26 * sin(w) * k, 0, 0, 24 * sin(w) * k], lR: [-26 * sin(w) * k, 0, 0, -24 * sin(w) * k] });
  }],
  startle: [28, false, 22, (t) => { const hop = P(MOOD.shock, { air: 0.13, bp: -5, hp: -4, sq: 0.06, ...both([0, 84, 0, 14, -22, 0.12]), lL: [4, 12, 0, 46], lR: [4, 12, 0, 46], hair: [18, 0], scarf: [26, 0], robe: 22, hat: [-10, 0, 0] }), stiff = P(MOOD.shock, { sq: -0.05, ...both([10, 66, 0, 26, -20, 0.08]), lL: [8, 8, 0, 14], lR: [8, 8, 0, 14] }); return add(keys(t, [0, stand()], [0.16, hop, out], [0.30, stiff, quick], [0.74, stiff], [1, stand()]), { bx: 0.007 * sin(t * 95) * bump(t, 0.24, 0.78) }); }],
  sneeze: [26, false, 20, (t) => { const up = P(MOOD.yawn, { bp: -7, hp: -11, sq: 0.04, ...both([10, 24, 0, 30]) }), choo = P(MOOD.effort, { bp: 18, hp: 10, sq: -0.07, aR: MOUTH, aL: [-26, 24], hat: [12, 0, 0], hair: [-8, 0] }); return keys(t, [0, stand()], [0.22, add(up, { hp: -3 })], [0.42, up], [0.54, choo, out], [0.72, choo], [0.86, P(MOOD.sweet, { hr: 8 })], [1, stand()]); }],
  // looking hard at something before she draws it, the pencil at her chin
  stare: [60, true, 12, (t) => { const w = TAU * t; return { ...add(breathe(P(CROSS, { eye: 'wide', mouth: 'smirk' }, { aR: CHIN, aL: DRAWL, sketch: 1, pencil: 1, pencilTurn: [0, 0, 60], pencilAt: [-0.10, -0.05, 0.01], hp: 0 }), t, 2, 0.6), { hr: 9 * sin(w), hp: -5 - 4 * sin(w + 1), hy: 8 * cos(w) }), lid: blink(t, 0.30, 0.74) }; }],

  // ---- who she is
  wave: [48, false, 24, (t) => { const k = ease(t / 0.16) * ease((1 - t) / 0.16), s = sin(TAU * 4 * t); return add(mix(P(MOOD.joy, { wand: 1 }), P(MOOD.joy, { br: -4, hr: 8, aR: [0, 14], aL: UP, wand: 1 }), k), { aL: [0, 6 * s * k, 0, 0, -18 * s * k], hr: 2 * sin(TAU * 2 * t) * k, hair: [0, 4 * s * k] }); }],
  draw: [72, true, 15, draw],
  craft: [60, true, 15, craft],
  knit: [60, true, 15, knit],
  scrap: [72, true, 15, scrap],
  // Magic: the wand draws a circle of light above her, which bursts into stars.
  cast: [84, false, 24, (t) => {
    const ready = P(MOOD.busy, { bp: 5, hp: 2, sq: -0.03, aR: CHEST, aL: CHEST, wand: 1 }), high = P(MOOD.bright, { bp: -4, hp: -8, br: -3, sq: 0.03, aR: RAISE, aL: [4, 42, 0, 20, -10], wand: 1, hair: [8, 0], robe: 14 }), done = P(MOOD.joy, { bp: 4, hp: -6, sq: 0.02, aR: POINT, aL: UP, wand: 1, wandTurn: [-80, 0, 0], hair: [20, 0], scarf: [34, 0], robe: 32 });
    const p = keys(t, [0, P(MOOD.calm, { wand: 1 })], [0.10, ready], [0.24, high, out], [0.56, high], [0.62, add(high, { bp: -5, sq: 0.03 })], [0.70, done, quick], [0.88, done], [1, P(MOOD.calm, { wand: 1 })]), k = bump(t, 0.20, 0.62), w = TAU * 3 * t;
    const go = clamp((t - 0.66) / 0.28), swirl = ring(TAU * 2.2 * t, 0.30 + 0.16 * clamp((t - 0.2) / 0.3), 0.62 + 0.55 * ease((t - 0.16) / 0.40), 1.15 * ease((t - 0.16) / 0.12)), fly = [[-0.55, 1.10], [0.52, 1.12], [-0.62, 0.55], [0.60, 0.50]].flatMap(([x, z]) => [x * out(go), -0.45, 0.80 + (z - 0.80) * out(go), 1.5 * sin(Math.PI * clamp(go * 0.94 + 0.10)) * (go < 1 ? 1 : 0)]);
    return { ...add(p, { aR: [10 * sin(w * 2) * k, 9 * cos(w * 2) * k], hr: 4 * sin(w) * k, sq: 0.01 * sin(w * 2) * k }), sparks: t < 0.66 ? swirl : swirl.map((v, i) => v + (fly[i] - v) * ease((t - 0.66) / 0.06)), sparkTurn: 360 * t };
  }],
  // Afraid of bugs: something crawls up, she sees it, squeals and hops from foot to foot.
  buggy: [96, false, 24, (t) => {
    const see = P(MOOD.bright, { hy: 24, hp: 8, hr: 4, bp: 4 }), hop = P(MOOD.scared, { air: 0.13, bp: -10, br: -10, hp: 2, hy: 18, sq: 0.05, aL: [30, 70, 0, 30, -10, 0.1], aR: [6, 74, 0, 16, -10, 0.08], lL: [56, 6, 0, 66], lR: [-8, 6, 0, 30], hair: [16, -14], scarf: [24, -20], robe: 24, hat: [-8, 0, 0], bx: -0.08 }), eek = P(MOOD.scared, { bp: -8, br: -8, hp: 2, hy: 16, sq: -0.02, aL: [40, 62, 0, 40, -10, 0.08], aR: CHEEK, bx: -0.12 }), hide = P(MOOD.scared, { bp: 4, hp: 6, hy: 10, br: -6, sq: -0.04, ...both(BROW), bx: -0.13 });
    const p = keys(t, [0, stand()], [0.20, P(MOOD.calm, { hy: 10 })], [0.28, see], [0.34, see], [0.41, hop, out], [0.48, eek, quick], [0.76, eek], [0.84, hide], [0.93, hide], [1, stand()]), k = bump(t, 0.46, 0.80), w = TAU * 6 * t, s = sin(w);
    const go = ease(t / 0.34), x = 0.98 - 0.46 * go + 0.10 * ease((t - 0.42) / 0.05) * 0 - 0.10 * ease((t - 0.52) / 0.25) + 0.62 * ease((t - 0.82) / 0.18);
    return { ...add(p, { lL: [44 * max(0, s) * k, 0, 0, 60 * max(0, s) * k], lR: [44 * max(0, -s) * k, 0, 0, 60 * max(0, -s) * k], br: 4 * s * k, air: 0.03 * abs(s) * k, hr: 3 * s * k, bx: 0.004 * sin(t * 210) * bump(t, 0.40, 0.96) }), bug: ease(t / 0.05) * ease((1 - t) / 0.05), bugAt: [x, -0.24, (t < 0.80 ? -62 : -62 + 152 * ease((t - 0.80) / 0.04)) + 8 * sin(t * 60), 0.004 * abs(sin(t * 90)), 5 * sin(t * 90)] };
  }],

  // ---- the raven
  bird_in: [48, false, 24, (t) => {
    const high = P(MOOD.bright, { hp: -8, sq: 0.03, aR: RAISE, aL: UP, wand: 1 }), whirl = P(MOOD.shock, { hp: -6, ...both([0, 82, 0, 12, -10, 0.1]), hair: [24, 0], scarf: [44, 0], robe: 36, wand: 1 });
    const p = keys(t, [0, P(MOOD.calm, { wand: 1 })], [0.16, high, out], [0.30, whirl], [1, whirl]), spin = ease((t - 0.18) / 0.50), g = 1 - 0.75 * ease((t - 0.34) / 0.20), q = clamp((t - 0.46) / 0.26), k = bump(t, 0.10, 0.94);
    return { ...p, yaw: 720 * spin, me: t < 0.54 ? g : 0, raven: t > 0.46 ? (0.5 + 0.5 * out(q)) * (1 + 0.14 * bump(q, 0.4, 1)) : 0, air: 0.10 * bump(t, 0.22, 0.60), fly: [0, 0, 0.16 * bump(t, 0.46, 0.92), -8 * bump(t, 0.5, 0.95), 0, 0], wings: t < 0.94 ? [30 * sin(t * 40) * ease((0.94 - t) / 0.1) - 62 * ease((t - 0.84) / 0.12), 30 * sin(t * 40) * ease((0.94 - t) / 0.1) - 62 * ease((t - 0.84) / 0.12), 0] : [-78, -78, 0],
      feathers: k > 0.2 ? 1.0 * min(1, k * 1.6) : 0, featherTurn: -500 * t, sparks: ring(TAU * 2.5 * t, 0.44 + 0.10 * sin(TAU * 2 * t), 0.36 + 0.55 * t, 1.35 * min(1, k * 1.8), 0.20), sparkTurn: 300 * t };
  }],
  bird_out: [42, false, 24, (t) => {
    const big = P(MOOD.joy, { sq: 0.04, hp: -6, ...both(UP), hair: [22, 0], scarf: [40, 0], robe: 34 }), p = keys(t, [0, big], [0.62, big], [0.80, P(MOOD.laugh, { sq: -0.04, ...both([10, 44]) })], [1, stand('sweet')]), k = bump(t, 0.06, 0.86), q = clamp((t - 0.36) / 0.24), f = sin(t * 36) * bump(t, 0, 0.44);
    return { ...p, yaw: 720 * ease((t - 0.14) / 0.56), me: t > 0.36 ? out(q) : 0, raven: t < 0.44 ? 1 - 0.75 * ease((t - 0.24) / 0.20) : 0, fly: [0, 0, 0.14 * bump(t, 0.02, 0.44), -8 * bump(t, 0, 0.44), 0, 0], wings: [-78 + 108 * bump(t, 0, 0.5) + 26 * f, -78 + 108 * bump(t, 0, 0.5) + 26 * f, 0], air: 0.06 * bump(t, 0.36, 0.78),
      feathers: k > 0.2 ? min(1, k * 1.6) : 0, featherTurn: 460 * t, sparks: ring(-TAU * 2.2 * t, 0.46, 0.90 - 0.45 * t, 1.35 * min(1, k * 1.8), 0.20), sparkTurn: -300 * t };
  }],
  bird_fly: [16, true, 24, (t) => { const w = TAU * 2 * t, s = sin(w); return P({ me: 0, raven: 1, fly: [0, 0, 0.24 - 0.035 * cos(w - 0.5), 16 + 3 * s, 2 * sin(TAU * t), 0], peck: [-16 - 3 * s, 0, 3 * sin(TAU * t)], wings: [8 + 46 * s, 8 + 46 * s, 10 * cos(w)], claws: [52 + 6 * s, 46 - 6 * s] }); }],
  bird_idle: [60, true, 15, (t) => { const w = TAU * t, h = bump(t, 0.44, 0.52) + bump(t, 0.52, 0.60), look = 26 * (ease((t - 0.10) / 0.04) - ease((t - 0.30) / 0.04)) - 24 * (ease((t - 0.66) / 0.04) - ease((t - 0.86) / 0.04)); return P(PERCH, { fly: [0, 0, 0.07 * h, 2 * sin(w * 2), 2 * sin(w), 0], peck: [2 * sin(w * 2) + 12 * bump(t, 0.90, 0.99), look, look * 0.45], wings: [-78 + 66 * h, -78 + 66 * h, 0] }); }],
};
