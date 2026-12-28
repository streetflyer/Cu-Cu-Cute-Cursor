// Everything Iora does. Each movement is a function of t (0..1) that returns a pose:
//   root   yaw roll spin (degrees), bx by (slide), air (height above the floor; the floor itself is found by the kit)
//   body   bp lean forward, br lean sideways, bt twist, cp ct the same for the chest, sq squash (+ is taller)
//   head   hp nod down, hy turn, hr tilt     ears  ep back, eL eR outward
//   arms   aL/aR = [forward, outward, turn, elbow, elbow inward, stretch]; to(x, y, z) finds them from where the hand goes
//   legs   lL/lR = [forward, outward, lift, knee]
//   face   eye, mouth, lid (1 is open)       things  pillow, smell, star = how big each is (0 is away)
import { TAU, add, mix, clamp, ease, out, quick, bump, keys, blink } from '../kit/motion.mjs';
import { reach } from './rig.mjs';

const { sin, cos, abs, max } = Math;

const REST = {
  yaw: 0, roll: 0, spin: 0, bx: 0, by: 0, air: 0, bp: 0, br: 0, bt: 0, cp: 0, ct: 0, sq: 0, hp: 0, hy: 0, hr: 0, ep: 0, eL: 0, eR: 0,
  aL: [0, 0, 0, 0, 0, 0], aR: [0, 0, 0, 0, 0, 0], lL: [0, 0, 0, 0], lR: [0, 0, 0, 0], lid: 1, eye: 'def', mouth: 'def',
  pillow: 0, pillowAt: [-0.42, -0.06, 0], smell: 0, smellUp: 0, star: 0, starTurn: 0,
};
const P = (...o) => { const p = Object.assign({}, REST, ...o); for (const k of ['aL', 'aR', 'lL', 'lR']) p[k] = REST[k].map((_, i) => p[k][i] || 0); return p; };
const both = (a, l) => ({ aL: a, aR: a, ...(l ? { lL: l, lR: l } : {}) });
const MOOD = {
  calm: { eye: 'def', mouth: 'def' }, bright: { eye: 'wide', mouth: 'def' }, joy: { eye: 'wide', mouth: 'open' }, sweet: { eye: 'happy', mouth: 'def' }, laugh: { eye: 'happy', mouth: 'open' },
  shock: { eye: 'wide', mouth: 'o' }, sleep: { eye: 'shut', mouth: 'def' }, yawn: { eye: 'shut', mouth: 'o' }, scared: { eye: 'worry', mouth: 'worry' }, hide: { eye: 'shut', mouth: 'worry' },
  yuck: { eye: 'squint', mouth: 'worry' }, sly: { eye: 'def', mouth: 'smirk' }, cheeky: { eye: 'wink', mouth: 'tongue' }, dizzy: { eye: 'dizzy', mouth: 'o' },
};

// ---------------------------------------------------------------- where hands go
const CHEEK = reach([0.170, -0.265, 0.785], [55, 0, 0, 95, 20, 0]), GIGGLE = reach([0.056, -0.300, 0.735], [55, 0, 30, 85, 30, 0]), MOUTH = reach([0.045, -0.310, 0.795], [60, 0, 30, 95, 30, 0]);
const CHIN = reach([0.055, -0.295, 0.735], [55, 0, 30, 90, 30, 0]), NOSE = reach([0.016, -0.315, 0.825], [60, 0, 35, 95, 30, 0]), FAN = reach([0.290, -0.270, 0.740], [70, 20, 0, 70, 0, 0]);
const KNEES = reach([0.070, -0.235, 0.360], [55, 0, 40, 25, 30, 0]), BROW = reach([0.150, -0.290, 0.915], [90, 10, 10, 70, 10, 0]), CHEST = reach([0.078, -0.205, 0.515], [30, 0, 40, 75, 40, 0]);
const UP = reach([0.375, -0.110, 0.830], [20, 110, 0, 14, -10, 0.2]), HIGH = reach([0.330, -0.120, 0.930], [25, 125, 0, 14, 0, 0.28]), BACK = [-32, 20, 0, 0, 0, 0.04];

// ---------------------------------------------------------------- postures
const STAND = P();
const SIT = P({ bp: -9, hp: 5, sq: -0.02, ...both(BACK), lL: [80, 16, 0, 0], lR: [80, 16, 0, 0] });
const HUG = P({ bp: 4, hp: -2, sq: -0.03, ...both(KNEES), lL: [128, 1, 0, 104], lR: [128, 1, 0, 104] });
const TUMMY = P({ bp: 84, hp: -72, by: 0.12, ...both([128, -6, 20, 70, 10, 0]), lL: [0, 4, 0, 82], lR: [0, 4, 0, 82], ep: 8 });
const SLEEP = P({ roll: -84, bx: 0.10, hr: 12, hp: 12, bp: 8, aL: GIGGLE, aR: GIGGLE, lL: [62, 0, 0, 70], lR: [48, 0, 0, 62], eL: 14, eR: -26, ep: 14, pillow: 1 });
const CROUCH = P({ bp: 20, hp: -6, sq: -0.06, lL: [70, 5, 0, 104], lR: [70, 5, 0, 104], eL: 52, eR: 52, ep: -22 });
const breathe = (p, t, n = 1, k = 1) => { const s = sin(TAU * n * t) * k; return add(p, { sq: 0.012 * s, hp: 1.4 * s, aL: [0, 2 * s], aR: [0, 2 * s] }); };
const stand = (m) => P(MOOD[m || 'calm']);

// ---------------------------------------------------------------- movements: [frames, loops, frames per second, pose]
export const CLIPS = {
  idle: [48, true, 12, (t) => { const w = TAU * t; return { ...add(breathe(stand(), t, 2), { hy: 5 * sin(w - 0.6), hr: 3.5 * sin(w), br: 1.2 * sin(w), eL: 10 * bump(t, 0.52, 0.60), eR: 7 * bump(t, 0.56, 0.64) }), lid: blink(t, 0.30, 0.82) }; }],
  walk: [16, true, 24, (t) => {
    const w = TAU * t, s = sin(w), c = cos(w);
    return P(MOOD.calm, { bp: 3, br: 4 * s, bt: -6 * s, sq: 0.03 * (abs(s) - 0.5), hp: 2 * cos(2 * w - 0.6), hr: -4 * sin(w - 0.5), hy: 5 * s, ep: 5 * sin(2 * w - 0.7), eL: 3 * sin(2 * w - 1), eR: 3 * sin(2 * w - 1),
      lL: [-36 * s, 0, 0.022 * max(0, -c), 34 * max(0, -c)], lR: [36 * s, 0, 0.022 * max(0, c), 34 * max(0, c)], aL: [30 * s, 5, 0, 10 + 8 * s], aR: [-30 * s, 5, 0, 10 - 8 * s] });
  }],
  run: [12, true, 24, (t) => {
    const w = TAU * t, s = sin(w), c = cos(w), up = abs(s);
    return P(MOOD.joy, { bp: 13 + 2 * cos(2 * w - 0.4), br: 5 * s, bt: -10 * s, sq: 0.06 * (up - 0.45), air: 0.055 * up, hp: -13 + 4 * sin(2 * w - 0.8), hr: -4 * sin(w - 0.5), hy: 7 * s, ep: 22 + 9 * sin(2 * w - 0.9),
      lL: [-56 * s + 8, 0, 0.03 * max(0, -c), 20 + 52 * max(0, -c)], lR: [56 * s + 8, 0, 0.03 * max(0, c), 20 + 52 * max(0, c)], aL: [54 * s, 16, 0, 74], aR: [-54 * s, 16, 0, 74] });
  }],
  sit: [12, false, 24, (t) => add(mix(stand(), P(SIT, MOOD.calm), ease(t)), { bp: 14 * bump(t, 0, 0.9), sq: -0.05 * bump(t, 0.5, 1) })],
  sit_loop: [48, true, 12, (t) => { const w = TAU * t, k = sin(2 * w); return { ...add(breathe(P(SIT, MOOD.calm), t, 2), { hy: 9 * sin(w), hr: 5 * sin(w + 0.9), ep: 3 * sin(2 * w), lL: [3 * k, 5 * k], lR: [-3 * k, 5 * k] }), lid: blink(t, 0.22, 0.70) }; }],
  load: [24, true, 20, (t) => { const w = TAU * t; return add(P(SIT, MOOD.bright, { aR: CHIN }), { hy: 10 * cos(w), hp: -6 * sin(w) - 3, hr: 6 * cos(w), ep: 5 * sin(w - 0.6) }); }],
  lie: [16, false, 20, (t) => mix(P(SIT, MOOD.calm), P(TUMMY, MOOD.calm), ease(t))],
  lie_loop: [48, true, 10, (t) => { const w = TAU * t; return { ...add(breathe(P(TUMMY, MOOD.calm), t, 2, 0.6), { hr: 6 * sin(w), hy: 7 * sin(w + 0.7), lL: [0, 0, 0, 24 * sin(2 * w)], lR: [0, 0, 0, -24 * sin(2 * w)], ep: 4 * sin(w - 0.5) }), lid: blink(t, 0.4, 0.9) }; }],
  sleep_in: [18, false, 18, (t) => { const p = keys(t, [0, P(TUMMY, MOOD.calm)], [0.35, add(P(HUG, MOOD.yawn), { hr: -8 })], [1, P(SLEEP, MOOD.sleep)]); p.pillow = ease((t - 0.35) / 0.35); return p; }],
  sleep: [48, true, 12, (t) => { const s = sin(TAU * t); return add(P(SLEEP, MOOD.sleep), { sq: 0.022 * s, hp: -1.5 * s, eL: 4 * s, ep: 3 * s }); }],
  wake: [34, false, 20, (t) => { const y = P(MOOD.sleep, { bp: -5, hp: -6, sq: 0.06, ...both(UP), ep: 8 }); const p = keys(t, [0, P(SLEEP, MOOD.sleep)], [0.28, add(P(HUG, MOOD.sleep), { hr: 9 })], [0.40, P(HUG, MOOD.calm, { lid: 0.5 })], [0.62, y, out], [0.82, add(y, { hr: 8, br: 5 })], [1, stand()]); p.pillow = 1 - ease((t - 0.10) / 0.20); return p; }],
  tap_l: [13, false, 28, tap('L')],
  tap_r: [13, false, 28, tap('R')],
  both: [16, false, 28, (t) => { const hit = P(MOOD.laugh, { bp: 14, hp: 2, sq: -0.07, ...both([84, -6, 0, 12, 0, 0.12]), ep: 14 }); return keys(t, [0, stand()], [0.36, P(MOOD.joy, { air: 0.06, bp: -8, hp: -6, sq: 0.06, ...both([20, 96, 0, 20, -20, 0.14]) }), out], [0.55, hit, quick], [0.70, hit], [1, stand()]); }],
  roll: [18, true, 30, (t) => P(MOOD.laugh, { spin: 360 * t, bp: 10, hp: 24, sq: -0.05, ep: 40, ...both(KNEES), lL: [118, 0, 0, 110], lR: [118, 0, 0, 110] })],
  dizzy: [54, false, 24, (t) => {
    const tuck = P(MOOD.dizzy, { sq: -0.03, ep: 18, ...both([0, 48, 0, 10, 0]) }), plop = P(SIT, MOOD.dizzy, { yaw: 720, hr: 14, eL: 24, eR: 8 });
    if (t < 0.34) { const q = t / 0.34, w = q * TAU * 3; return add(mix(P(MOOD.dizzy), tuck, clamp(q * 4)), { yaw: 720 * (q * 0.75 + 0.25 * out(q)), br: 8 * sin(w), lL: [28 * sin(w)], lR: [-28 * sin(w)] }); }
    const wob = (a) => add(tuck, { yaw: 720, br: a, bx: a * 0.004, hr: a * 0.8 });
    const p = keys(t, [0.34, wob(0)], [0.38, wob(11)], [0.44, wob(-13)], [0.49, wob(9)], [0.60, plop, quick], [0.86, plop], [1, P(MOOD.calm, { yaw: 720 })]), k = bump(t, 0.56, 0.90);
    return add(p, { hr: 12 * sin(t * 42) * k, hp: 6 * cos(t * 42) * k });
  }],
  purr: [40, true, 16, (t) => { const w = 2 * TAU * t, s = sin(w); return P(MOOD.sweet, { yaw: -360 * t, air: 0.018 * abs(s), br: 7 * s, sq: 0.04 * abs(s) - 0.02, hr: 10 * sin(w - 0.4), ep: 6 + 8 * sin(w - 0.6), ...both(CHEEK), lL: [-16 * s, 0, 0, 16 * max(0, s)], lR: [16 * s, 0, 0, 16 * max(0, -s)] }); }],
  stretch: [36, false, 20, (t) => { const tall = P(MOOD.sleep, { bp: -6, hp: -7, sq: 0.08, ...both(HIGH), ep: -6 }); return keys(t, [0, stand()], [0.26, tall, out], [0.44, add(tall, { br: 9, hr: 7 })], [0.64, add(tall, { br: -9, hr: -7 })], [0.80, P(MOOD.sweet, { ...both([0, 50, 0, 10, 0]) })], [1, stand()]); }],
  meow: [26, false, 22, (t) => { const c = P(MOOD.joy, { bp: -3, hp: -7, sq: 0.04, ...both(add({ a: CHEEK }, { a: [0, 12, 0, -6, -14] }).a), ep: -8 }); return keys(t, [0, stand()], [0.18, P(MOOD.calm, { sq: -0.05, hp: 6 })], [0.36, c, out], [0.52, add(c, { hr: 6, sq: -0.03 })], [0.70, add(c, { hr: -4 })], [1, stand()]); }],
  grab: [16, true, 18, (t) => { const w = TAU * t, s = sin(w); return P(MOOD.joy, { bp: 14 + 3 * sin(2 * w), hp: -10, hr: 5 * s, sq: -0.05, aL: [78 + 12 * s, -4, 0, 14], aR: [78 - 12 * s, -4, 0, 14], lL: [14, 6, 0, 20], lR: [-12, 6, 0, 14], ep: 12 + 6 * sin(w - 0.6) }); }],
  groom: [40, true, 16, (t) => { const w = TAU * 2 * t, s = sin(w); return P(HUG, MOOD.sweet, { br: 8 * s, hr: 9 * sin(w - 0.5), hp: 2 + 3 * cos(2 * w), eL: 6 * sin(w - 1), eR: -6 * sin(w - 1) }); }],
  scratch: [16, true, 22, (t) => { const s = sin(TAU * t); return add(P(SIT, MOOD.laugh), { bp: -4 + 2 * abs(s), hp: -6 + 5 * sin(2 * TAU * t), lL: [20 * s + 6], lR: [-20 * s + 6], ep: 6 * s }); }],
  yawn: [38, false, 16, (t) => { const s = P(SIT, MOOD.calm), big = P(SIT, MOOD.yawn, { hp: -9, sq: 0.03, aR: MOUTH, ep: 14 }); return keys(t, [0, s], [0.14, { ...s, lid: 0.45 }], [0.32, { ...add(big, { hp: 5 }), eye: 'shut', mouth: 'def' }], [0.44, big, out], [0.68, add(big, { hr: 7 })], [0.86, { ...s, lid: 0.35 }], [1, s]); }],
  loaf: [48, true, 10, (t) => { const w = TAU * t; return { ...add(breathe(P(HUG, MOOD.calm), t, 2, 0.8), { hr: 5 * sin(w), hy: 6 * sin(w + 0.8), ep: 4 * sin(w - 0.5) }), lid: blink(t, 0.2, 0.62) }; }],
  // tiptoeing up on something, with a grin
  stalk: [20, true, 24, (t) => { const w = TAU * t, s = sin(w), c = cos(w); return P(MOOD.sly, { bp: 16, hp: -8, br: 4 * s, hr: 5 * sin(w - 0.4), sq: 0.03 * abs(s) - 0.04, ep: -14 + 4 * s, ...both(CHEST), lL: [-22 * s + 16, 0, 0.02 * max(0, -c), 26 + 44 * max(0, -c)], lR: [22 * s + 16, 0, 0.02 * max(0, c), 26 + 44 * max(0, c)] }); }],
  // ... and boo!
  pounce: [20, false, 26, (t) => {
    const low = P(MOOD.sly, { bp: 24, hp: -12, sq: -0.08, ...both(CHEST), lL: [42, 4, 0, 74], lR: [42, 4, 0, 74], ep: -16 }), fly = P(MOOD.joy, { air: 0.17, bp: -4, hp: -6, sq: 0.07, ...both([24, 96, 0, 18, -20, 0.15]), lL: [-18, 10, 0, 46], lR: [-18, 10, 0, 46], ep: 22 }), land = P(MOOD.joy, { bp: 6, sq: -0.05, ...both([40, 74, 0, 24, -20, 0.12]), ep: 6 });
    return keys(t, [0, low], [0.16, add(low, { sq: -0.03 })], [0.46, fly, out], [0.68, land, quick], [0.86, land], [1, stand()]);
  }],
  leap: [22, false, 24, (t) => {
    const crouch = P(MOOD.bright, { bp: 14, hp: -4, sq: -0.08, ...both([-34, 10]), lL: [36, 4, 0, 62], lR: [36, 4, 0, 62], ep: 14 }), air = P(MOOD.joy, { air: 0.22, bp: -5, hp: -6, sq: 0.07, ...both(UP), lL: [-10, 6, 0, 62], lR: [-24, 6, 0, 40], ep: 20 });
    return keys(t, [0, stand()], [0.20, crouch], [0.48, air, out], [0.60, add(air, { hr: 6 })], [0.80, P(MOOD.laugh, { sq: -0.07, ep: 14, ...both([10, 40]), lL: [22, 4, 0, 40], lR: [22, 4, 0, 40] }), quick], [1, stand()]);
  }],
  // a twirl with the raincoat flying
  tail: [28, true, 22, (t) => { const w = TAU * 4 * t, s = sin(w); return P(MOOD.laugh, { yaw: 360 * t, br: -5, air: 0.018 * abs(s), hr: -6, hp: -5, lL: [-28 * s, 0, 0, 24 * max(0, s)], lR: [28 * s, 0, 0, 24 * max(0, -s)], aL: [0, 58 + 6 * s, 0, 8], aR: [0, 58 - 6 * s, 0, 8], ep: 12, eL: 16, eR: 16 }); }],
  // laughing so hard she ends up on her back
  belly: [64, false, 18, (t) => {
    const back = P(MOOD.laugh, { bp: -78, hp: 24, by: -0.16, aL: CHEST, aR: CHEST, lL: [52, 12, 0, 40], lR: [52, 12, 0, 40], ep: 6 }), s = P(SIT, MOOD.laugh);
    const p = keys(t, [0, stand()], [0.10, P(MOOD.laugh, { bp: 12, ...both(GIGGLE) })], [0.22, s, quick], [0.33, back], [0.76, back], [0.86, s], [1, stand()]), w = TAU * 5 * (t - 0.33) / 0.43, k = max(0, bump(t, 0.33, 0.76)) ** 0.5;
    return add(p, { br: 9 * sin(w / 2.5) * k, hr: 8 * sin(w / 2.5 + 0.5) * k, sq: 0.02 * sin(2 * w) * k, lL: [26 * sin(w) * k, 0, 0, 24 * sin(w) * k], lR: [-26 * sin(w) * k, 0, 0, -24 * sin(w) * k] });
  }],
  startle: [28, false, 22, (t) => { const hop = P(MOOD.shock, { air: 0.16, bp: -5, hp: -4, sq: 0.08, ...both([0, 84, 0, 14, -22, 0.12]), lL: [4, 12, 0, 46], lR: [4, 12, 0, 46], ep: -16 }), stiff = P(MOOD.shock, { sq: -0.05, ...both([10, 66, 0, 26, -20, 0.08]), lL: [8, 8, 0, 14], lR: [8, 8, 0, 14], ep: -12 }); return add(keys(t, [0, stand()], [0.16, hop, out], [0.30, stiff, quick], [0.74, stiff], [1, stand()]), { bx: 0.007 * sin(t * 95) * bump(t, 0.24, 0.78) }); }],
  sneeze: [26, false, 20, (t) => { const up = P(MOOD.yawn, { bp: -7, hp: -11, sq: 0.04, ...both([10, 24, 0, 30]), ep: -8 }), choo = P({ eye: 'squint', mouth: 'o' }, { bp: 18, hp: 10, sq: -0.07, aR: MOUTH, aL: [-26, 24], ep: 26 }); return keys(t, [0, stand()], [0.22, add(up, { hp: -3 })], [0.42, up], [0.54, choo, out], [0.72, choo], [0.86, P(MOOD.sweet, { hr: 8 })], [1, stand()]); }],
  // working something out
  stare: [60, true, 12, (t) => { const w = TAU * t; return { ...add(breathe(P(SIT, { eye: 'wide', mouth: 'smirk' }, { aR: CHIN, aL: KNEES }), t, 2, 0.6), { hr: 9 * sin(w), hp: -5 - 4 * sin(w + 1), hy: 8 * cos(w), eR: 14 * bump(t, 0.40, 0.52) }), lid: blink(t, 0.30, 0.74) }; }],

  // ---- hellos from the pose sheet
  wave: [48, false, 24, (t) => { const k = ease(t / 0.16) * ease((1 - t) / 0.16), s = sin(TAU * 4 * t); return add(mix(P(MOOD.bright), P(MOOD.bright, { br: -4, hr: 8, aL: UP, aR: [0, 10] }), k), { aL: [0, 6 * s * k, 0, 0, -18 * s * k], hr: 2 * sin(TAU * 2 * t) * k, eL: 5 * s * k, eR: -5 * s * k }); }],
  cheer: [54, false, 24, (t) => { const k = ease(t / 0.14) * ease((1 - t) / 0.14), s = sin(TAU * 3 * t), q = abs(s) * k; return add(mix(P(MOOD.joy), P(MOOD.joy, { hp: -4, ...both(UP) }), k), { air: 0.06 * q, sq: 0.05 * (abs(s) - 0.5) * k, br: 6 * s * k, hr: 7 * sin(TAU * 3 * t - 0.4) * k, aL: [0, 8 * s * k], aR: [0, -8 * s * k], lL: [0, 0, 0, 34 * q], lR: [0, 0, 0, 34 * q], ep: 12 * q }); }],

  // ---- who she is
  // Mischief: a sideways look, then giggling behind both hands.
  giggle: [60, false, 24, (t) => {
    const plot = P(MOOD.sly, { hy: 16, hr: 6, hp: 4, bp: 4, ...both(CHEST), ep: -10 }), g = P(MOOD.laugh, { bp: 5, hp: 2, ...both(GIGGLE) }), k = bump(t, 0.30, 0.92), w = TAU * 7 * t;
    return add(keys(t, [0, stand()], [0.12, plot], [0.28, { ...plot, hy: -14, hr: -5 }], [0.38, g, out], [0.88, g], [1, stand('sweet')]), { sq: 0.026 * sin(w) * k, hr: 8 * sin(w / 3.5) * k, bp: 2 * sin(w) * k, ep: 7 * sin(w - 0.8) * k, bx: 0.01 * sin(w / 3.5) * k });
  }],
  // Funny: tongue out, hands wiggling like a second pair of bunny ears.
  silly: [60, false, 24, (t) => {
    const k = ease(t / 0.14) * ease((1 - t) / 0.12), w = TAU * 5 * t, s = sin(w), q = P(MOOD.cheeky, { ...both(reach([0.300, -0.090, 0.860], [20, 92, 0, 40, -60, 0.1])), bp: 5, hp: -4 });
    return add(mix(P(MOOD.sly), q, k), { br: 8 * sin(w / 2) * k, hr: -11 * sin(w / 2) * k, aL: [0, 4 * s * k, 0, 16 * s * k], aR: [0, -4 * s * k, 0, -16 * s * k], eL: 18 * s * k, eR: -18 * s * k, sq: 0.03 * abs(sin(w / 2)) * k, lL: [0, 0, 0, 14 * max(0, s) * k], lR: [0, 0, 0, 14 * max(0, -s) * k] });
  }],
  // Smart: a hand on the chin, thinking... then the idea pops up.
  idea: [72, false, 24, (t) => {
    const think = P({ eye: 'wide', mouth: 'smirk' }, { aR: CHIN, aL: KNEES, hp: -6, hr: 8, hy: -8 }), got = P(MOOD.joy, { aR: HIGH, aL: CHEST, hp: -6, hr: -5, sq: 0.03, ep: -8 });
    const p = keys(t, [0, stand()], [0.12, think], [0.30, add(think, { hr: -14, hy: 14 })], [0.46, add(think, { hp: 4 })], [0.54, { ...got, air: 0.09, sq: 0.07 }, out], [0.62, got, quick], [0.88, got], [1, stand()]), k = bump(t, 0.52, 0.96);
    p.star = t > 0.48 ? out((t - 0.48) / 0.08) * (1 + 0.35 * bump(t, 0.50, 0.62)) * ease((0.96 - t) / 0.08) : 0; p.starTurn = 16 * sin(TAU * 3 * t) * k; return add(p, { hr: 3 * sin(TAU * 4 * t) * k });
  }],
  // Cannot stand strong smells: a curious sniff, then nose pinched and fanning it away.
  smelly: [84, false, 24, (t) => {
    const sniff = P(MOOD.bright, { hp: -8, hy: 14, bp: 6, ep: -8 }), hit = P(MOOD.yuck, { hp: -4, hy: -16, hr: -7, bp: -9, bx: -0.05, aR: NOSE, aL: FAN, ep: 26, eL: 10, eR: 10, lL: [4, 2, 0, 6], lR: [-10, 4, 0, 6] }), bleh = { ...hit, eye: 'squint', mouth: 'tongue', bp: 12, hp: 4, hy: -10, aR: CHEST };
    const p = keys(t, [0, stand()], [0.10, sniff], [0.14, add(sniff, { hp: 4 })], [0.18, sniff], [0.22, add(sniff, { hp: 4 })], [0.32, hit, out], [0.70, hit], [0.80, bleh], [0.90, bleh], [1, stand()]), k = bump(t, 0.28, 0.76), s = sin(TAU * 9 * t);
    p.smell = ease((t - 0.10) / 0.14) * ease((0.92 - t) / 0.16); p.smellUp = sin(TAU * 3 * t); return add(p, { aL: [6 * s * k, 0, 20 * s * k, 10 * s * k], hr: 2 * s * k });
  }],
  // Afraid of the dark: a jump, then down small with the ears pulled in, shaking and peeking out.
  spooked: [120, false, 24, (t) => {
    const small = P(CROUCH, MOOD.scared, both(CHEEK)), shut = P(CROUCH, MOOD.hide, both(BROW), { hp: 8 });
    const p = keys(t, [0, stand()], [0.05, P(MOOD.scared, { hy: 20 })], [0.10, P(MOOD.scared, { hy: -20 })], [0.16, P(MOOD.shock, { air: 0.10, sq: 0.06, ...both([20, 60, 0, 40, -10]), lL: [10, 6, 0, 40], lR: [10, 6, 0, 40], ep: -14 }), out], [0.25, shut, quick], [0.44, shut], [0.52, { ...small, hy: 18 }], [0.60, { ...small, hy: 18 }], [0.67, { ...small, hy: -18 }], [0.75, { ...small, hy: -18 }], [0.81, shut], [0.88, shut], [1, stand()]);
    return add(p, { bx: 0.005 * sin(t * 260) * bump(t, 0.20, 0.94), hr: 1.6 * sin(t * 220) * bump(t, 0.20, 0.94) });
  }],
};
function tap(side) {
  const q = side === 'L' ? 1 : -1, a = 'a' + side;
  return (t) => { const up = P(MOOD.joy, { bp: -5, br: 4 * q, hr: -5 * q, hp: -4, sq: 0.03, [a]: [50, 74, 0, 30, -10, 0.10] }), hit = P(MOOD.laugh, { bp: 10, br: -3 * q, sq: -0.05, [a]: [92, -4, 0, 6, 0, 0.14] }); return keys(t, [0, stand()], [0.32, up, out], [0.52, hit, quick], [0.68, hit], [1, stand()]); };
}
