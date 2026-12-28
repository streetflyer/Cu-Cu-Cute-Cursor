// Everything Ciko does. Each movement is a function of t (0..1) that returns a pose:
//   root  yaw roll spin (degrees), bx by (slide), air (height above the floor; the floor itself is found by build.mjs)
//   body  bp lean forward, br lean sideways, bt twist, sq squash (+ is taller)
//   head  hp nod down, hy turn, hr tilt      ears  ep back, eL eR outward
//   arms  aL/aR = [forward, outward, elbow, towards the front]  legs  lL/lR = [forward, outward, lift]
//   tail  tb up/down, ts swing, tc curl      face  eye, mouth, lid (1 is the usual cool look), pads
const { sin, cos, PI, abs, min, max } = Math, TAU = 2 * PI;

const REST = { yaw: 0, roll: 0, spin: 0, bx: 0, by: 0, air: 0, bp: 0, br: 0, bt: 0, sq: 0, hp: -14, hy: 0, hr: 0, ep: 0, eL: 0, eR: 0, aL: [0, 0, 0, 0], aR: [0, 0, 0, 0], lL: [0, 0, 0], lR: [0, 0, 0], tb: 0, ts: 0, tc: 0, lid: 1, pL: 0, pR: 0, eye: 'def', mouth: 'def' };
const P = (...o) => { const p = Object.assign({}, REST, ...o); for (const k of ['aL', 'aR']) p[k] = [0, 1, 2, 3].map((i) => p[k][i] || 0); return p; };
const MOOD = {
  cool: { eye: 'def', mouth: 'def' }, joy: { eye: 'def', mouth: 'open' }, happy: { eye: 'happy', mouth: 'def' }, glee: { eye: 'happy', mouth: 'open' },
  shock: { eye: 'wide', mouth: 'o' }, curious: { eye: 'wide', mouth: 'def' }, sleep: { eye: 'shut', mouth: 'def' }, yawn: { eye: 'shut', mouth: 'o' }, dizzy: { eye: 'dizzy', mouth: 'o' },
};
const add = (a, b) => { const o = { ...a }; for (const k in b) o[k] = Array.isArray(b[k]) ? a[k].map((v, i) => v + (b[k][i] || 0)) : typeof b[k] === 'string' ? b[k] : a[k] + b[k]; return o; };
const mix = (a, b, t) => { const o = {}; for (const k in a) o[k] = Array.isArray(a[k]) ? a[k].map((v, i) => v + ((b[k][i] || 0) - v) * t) : typeof a[k] === 'string' ? (t < 0.5 ? a[k] : b[k]) : a[k] + (b[k] - a[k]) * t; return o; };
const clamp = (t) => min(1, max(0, t)), ease = (t) => { t = clamp(t); return t * t * (3 - 2 * t); }, out = (t) => 1 - (1 - clamp(t)) ** 3, quick = (t) => clamp(t) ** 2;
const bump = (t, a, b) => sin(PI * clamp((t - a) / (b - a)));
const keys = (t, ...k) => { for (let i = 1; i < k.length; i++) if (t <= k[i][0]) return mix(k[i - 1][1], k[i][1], (k[i][2] || ease)((t - k[i - 1][0]) / (k[i][0] - k[i - 1][0]))); return k[k.length - 1][1]; };
const blink = (t, ...at) => min(1, ...at.map((a) => max(0.05, abs(t - a) / 0.035)));

// ---------------------------------------------------------------- postures
const STAND = P();
const SIT = P({ bp: -5, hp: -6, sq: -0.03, lL: [-80, 12, 0], lR: [-80, 12, 0], aL: [-24, -14, -14], aR: [-24, -14, -14], tb: 4 });
// Down on all fours, as in the last drawing of the pose sheet.
const CRAWL = P({ bp: 64, hp: -72, sq: 0, aL: [-66, -10, -6], aR: [-66, -10, -6], lL: [-58, 4, 0], lR: [-58, 4, 0], tb: -52 });
const LIE = P({ bp: 72, hp: -78, sq: -0.02, aL: [-118, -8, -24], aR: [-118, -8, -24], lL: [6, 20, 0], lR: [6, 20, 0], tb: -48 });
const SLEEP = P({ bp: 72, hp: -62, hr: 13, hy: 10, sq: -0.03, aL: [-112, -2, -40], aR: [-112, -2, -40], lL: [2, 24, 0], lR: [2, 24, 0], tb: -30, ts: 26, ep: 10 });
const LOAF = P({ bp: 44, hp: -50, sq: -0.05, aL: [-70, -24, -44], aR: [-70, -24, -44], lL: [-104, 10, 0], lR: [-104, 10, 0], tb: -30, ts: 20 });
const FLOP = P({ roll: 92, hr: -14, bx: -0.18, aL: [-30, 30, 0], aR: [-46, -6, -10], lL: [-26, 14, 0], lR: [14, 0, 0], ts: 12 });
const breathe = (p, t, n = 1, k = 1) => { const s = sin(TAU * n * t) * k; return add(p, { sq: 0.014 * s, hp: 1.6 * s, aL: [0, 2.5 * s, 0], aR: [0, 2.5 * s, 0] }); };
const stand = (m) => P(MOOD[m || 'cool']);

// ---------------------------------------------------------------- movements: [frames, loops, frames per second, pose]
export const CLIPS = {
  idle: [48, true, 12, (t) => { const w = TAU * t; return { ...add(breathe(stand(), t, 2), { hy: 5 * sin(w - 0.6), hr: 3 * sin(w), ts: 14 * sin(w), tc: 12 * sin(w - 1.1), eL: 12 * bump(t, 0.52, 0.60) }), lid: blink(t, 0.32, 0.84) }; }],
  walk: [16, true, 24, (t) => {
    const w = TAU * t, s = sin(w), c = cos(w);
    return P(MOOD.cool, { bp: 6, br: 4.5 * s, bt: -7 * s, sq: 0.03 * (abs(s) - 0.5), hp: -13 + 2.5 * cos(2 * w - 0.6), hr: -4 * sin(w - 0.5), hy: 5 * s, ep: 4 * sin(2 * w - 0.7),
      lL: [40 * s, 0, 0.035 * max(0, -c)], lR: [-40 * s, 0, 0.035 * max(0, c)], aL: [-38 * s, 6, -14 - 8 * s], aR: [38 * s, 6, -14 + 8 * s], tb: -4 + 5 * sin(2 * w - 0.5), ts: 16 * sin(w - 0.6), tc: 16 * sin(w - 1.4) });
  }],
  run: [12, true, 24, (t) => {
    const w = TAU * t, s = sin(w), c = cos(w), up = abs(s);
    return P(MOOD.joy, { bp: 20 + 3 * cos(2 * w - 0.4), br: 5 * s, bt: -11 * s, sq: 0.06 * (up - 0.45), air: 0.055 * up, hp: -33 + 4 * sin(2 * w - 0.8), hr: -4 * sin(w - 0.5), hy: 8 * s, ep: 16 + 7 * sin(2 * w - 0.9),
      lL: [68 * s, 0, 0.05 * max(0, -c)], lR: [-68 * s, 0, 0.05 * max(0, c)], aL: [-66 * s - 6, 14, -42], aR: [66 * s - 6, 14, -42], tb: -14 + 8 * sin(2 * w - 0.7), ts: 20 * sin(w - 0.7), tc: 24 * sin(w - 1.5) });
  }],
  sit: [10, false, 24, (t) => add(mix(P(MOOD.cool), P(SIT, MOOD.cool), ease(t)), { hp: 5 * bump(t, 0, 0.8), sq: -0.05 * bump(t, 0.5, 1) })],
  sit_loop: [48, true, 12, (t) => { const w = TAU * t; return { ...add(breathe(P(SIT, MOOD.cool), t, 2), { hy: 9 * sin(w), hr: 4 * sin(w + 0.9), ep: 3 * sin(2 * w), ts: 16 * sin(w), tc: 14 * sin(w - 0.9) }), lid: blink(t, 0.22, 0.70) }; }],
  load: [24, true, 20, (t) => { const w = TAU * t; return add(P(SIT, MOOD.curious), { hy: 12 * cos(w), hp: -6 * sin(w) - 3, hr: 5 * cos(w), ep: 5 * sin(w - 0.6), ts: 10 * sin(w) }); }],
  lie: [12, false, 20, (t) => mix(P(SIT, MOOD.cool), P(LIE, MOOD.cool), ease(t))],
  lie_loop: [48, true, 10, (t) => { const w = TAU * t; return { ...add(breathe(P(LIE, MOOD.cool), t, 2, 0.7), { hr: 3.5 * sin(w), hy: 7 * sin(w + 0.7), ep: 4 * sin(w - 0.5), ts: 14 * sin(w), tc: 16 * sin(w - 1) }), lid: (0.62 + 0.3 * cos(w)) * blink(t, 0.5) }; }],
  sleep_in: [12, false, 18, (t) => ({ ...mix(P(LIE, MOOD.cool), P(SLEEP, MOOD.sleep), ease(t)), lid: max(0.05, 1 - 2 * t) })],
  sleep: [48, true, 12, (t) => { const s = sin(TAU * t); return add(P(SLEEP, MOOD.sleep), { sq: 0.028 * s, hp: -2 * s, ep: 3 * s, tc: 4 * s }); }],
  wake: [22, false, 20, (t) => { const y = P(MOOD.yawn, { bp: -8, hp: -20, sq: 0.07, aL: [0, 82, 34, 10], aR: [0, 82, 34, 10], ep: 14, pL: 1, pR: 1 }); return keys(t, [0, P(SLEEP, MOOD.sleep)], [0.26, P(LIE, MOOD.sleep)], [0.58, y, out], [0.78, add(y, { hr: 7 })], [1, stand()]); }],
  tap_l: [12, false, 30, tap('L')],
  tap_r: [12, false, 30, tap('R')],
  both: [14, false, 28, (t) => keys(t, [0, stand()], [0.36, P(MOOD.joy, { air: 0.06, bp: -10, hp: -16, sq: 0.07, aL: [-128, 14, 0], aR: [-128, 14, 0], ep: -6 }), out], [0.55, P(MOOD.joy, { bp: 18, hp: -8, sq: -0.09, aL: [-52, -6, -8], aR: [-52, -6, -8], ep: 16 }), quick], [0.70, P(MOOD.joy, { bp: 18, hp: -8, sq: -0.09, aL: [-52, -6, -8], aR: [-52, -6, -8], ep: 16 })], [1, stand()])],
  roll: [16, true, 30, (t) => P(MOOD.happy, { spin: 360 * t, bp: 22, hp: 14, sq: -0.05, ep: 44, aL: [-70, -10, -30], aR: [-70, -10, -30], lL: [-74, 0, 0], lR: [-74, 0, 0], tb: 60 })],
  dizzy: [48, false, 24, (t) => {
    const tuck = P(MOOD.dizzy, { sq: -0.03, ep: 18, aL: [-20, 52, 0], aR: [-20, 52, 0] });
    if (t < 0.34) { const q = t / 0.34, w = q * TAU * 3; return add(mix(P(MOOD.dizzy), tuck, min(1, q * 4)), { yaw: 720 * (q * 0.75 + 0.25 * out(q)), br: 9 * sin(w), lL: [32 * sin(w), 0, 0], lR: [-32 * sin(w), 0, 0] }); }
    const wob = (a) => add(tuck, { yaw: 720, br: a, bx: a * 0.004, hr: a * 0.8 }), flop = P(FLOP, MOOD.dizzy, { yaw: 720, ep: 18 });
    const p = keys(t, [0.34, wob(0)], [0.38, wob(11)], [0.44, wob(-13)], [0.49, wob(9)], [0.60, flop, quick], [0.86, flop], [0.95, P(MOOD.dizzy, { yaw: 720, sq: -0.05 })], [1, P(MOOD.cool, { yaw: 720 })]), k = sin(t * 55) * bump(t, 0.60, 0.87);
    return add(p, { hr: 6 * k, aL: [10 * k, 0, 0], aR: [-10 * k, 0, 0], lL: [10 * k, 0, 0], lR: [-10 * k, 0, 0] });
  }],
  purr: [40, true, 16, (t) => { const w = 2 * TAU * t, s = sin(w), c = cos(w); return P(MOOD.happy, { yaw: -360 * t, air: 0.02 * abs(s), br: 8 * s, sq: 0.04 * abs(s) - 0.02, hp: -13, hr: 11 * sin(w - 0.4), ep: 6 + 8 * sin(w - 0.6), aL: [-30 + 22 * s, 42 + 10 * c, -20], aR: [-30 - 22 * s, 42 + 10 * c, -20], lL: [20 * s, 0, 0], lR: [-20 * s, 0, 0], ts: 18 * sin(w - 0.7), tc: 20 * sin(w - 1.3) }); }],
  stretch: [34, false, 20, (t) => {
    const tall = P(MOOD.yawn, { bp: -8, hp: -22, sq: 0.09, aL: [0, 86, 34, 10], aR: [0, 86, 34, 10], ep: -4, pL: 1, pR: 1 }), bow = P(CRAWL, MOOD.happy, { bp: 78, hp: -80, aL: [-112, -4, 0], aR: [-112, -4, 0], lL: [-66, 4, 0], lR: [-66, 4, 0], tb: -70, ep: 12 });
    return keys(t, [0, stand()], [0.26, tall, out], [0.42, add(tall, { hr: 7 })], [0.68, bow], [0.84, add(bow, { bp: 4 })], [1, stand()]);
  }],
  meow: [24, false, 22, (t) => { const c = P(MOOD.joy, { bp: -7, hp: -20, sq: 0.05, aL: [-34, 34, -16], aR: [-34, 34, -16], ep: -4 }); return add(keys(t, [0, stand()], [0.18, P(MOOD.cool, { sq: -0.05, hp: -4 })], [0.36, c, out], [0.68, add(c, { hr: 7 })], [1, stand()]), { ts: 12 * sin(TAU * 2 * t) * bump(t, 0, 1) }); }],
  grab: [16, true, 18, (t) => { const w = TAU * t, s = sin(w); return P(MOOD.joy, { bp: 20 + 3 * sin(2 * w), hp: -26, hr: 5 * s, sq: -0.05, aL: [-72 + 14 * s, -8, -10], aR: [-72 - 14 * s, -8, -10], ep: 10 + 6 * sin(w - 0.6), ts: 16 * sin(w - 0.7), tc: 18 * sin(w - 1.3) }); }],
  groom: [40, true, 16, (t) => { const k = 0.5 + 0.5 * sin(TAU * 4 * t); return P(SIT, MOOD.happy, { hp: 2 + 6 * k, hr: 9 + 7 * k, hy: 8, aL: [-104 - 12 * k, 34 - 10 * k, -20], aR: [-24, -14, -14], ep: 6 * k, ts: 10 * sin(TAU * t) }); }],
  scratch: [12, true, 24, (t) => { const k = sin(TAU * 3 * t); return P(SIT, MOOD.happy, { br: -8, hp: 2, hr: 17 + 4 * k, hy: 12, aL: [-60 + 10 * k, 86 + 8 * k, 30], eL: 12 * k, ts: 8 * sin(TAU * t) }); }],
  yawn: [26, false, 16, (t) => { const s = P(SIT, MOOD.cool), big = P(SIT, MOOD.yawn, { hp: -24, sq: 0.04, aL: [-62, 30, -50], aR: [-62, 30, -50], ep: 14 }); return keys(t, [0, s], [0.18, { ...s, lid: 0.4 }], [0.44, big, out], [0.68, add(big, { hr: 7 })], [0.84, { ...s, lid: 0.3 }], [1, s]); }],
  loaf: [48, true, 10, (t) => { const w = TAU * t; return { ...add(breathe(P(LOAF, MOOD.cool), t, 2, 0.8), { hr: 2.5 * sin(w), ep: 4 * sin(w - 0.5), ts: 8 * sin(w) }), lid: 0.5 * blink(t, 0.5) }; }],
  stalk: [12, true, 24, (t) => { const w = TAU * t, s = sin(w); return add(P(CRAWL, MOOD.cool), { bp: 6, hp: -6, bx: 0.014 * s, br: 0, bt: 7 * s, hy: -7 * s, aL: [-14 + 7 * s, 0, -8], aR: [-14 - 7 * s, 0, -8], ep: 12 + 6 * sin(w - 0.6), ts: 20 * sin(w - 0.7), tc: 20 * sin(w - 1.3) }); }],
  pounce: [16, false, 26, (t) => {
    const low = P(CRAWL, MOOD.cool, { bp: 70, hp: -76, ep: 12 }), fly = P(MOOD.joy, { air: 0.17, bp: 66, hp: -72, sq: 0.08, aL: [-138, 2, 0], aR: [-138, 2, 0], lL: [26, 6, 0], lR: [26, 6, 0], tb: -64, ep: 24 }), land = P(CRAWL, MOOD.joy, { sq: -0.06, aL: [-84, -6, -4], aR: [-84, -6, -4], ep: 14 });
    return keys(t, [0, low], [0.16, add(low, { sq: -0.07 })], [0.46, fly, out], [0.70, land, quick], [0.84, land], [1, stand()]);
  }],
  leap: [20, false, 24, (t) => {
    const crouch = P(MOOD.cool, { bp: 14, hp: -16, sq: -0.09, aL: [26, 10, 0], aR: [26, 10, 0], ep: 14 }), air = P(MOOD.joy, { air: 0.22, bp: -8, hp: -18, sq: 0.09, aL: [0, 78, 30, 10], aR: [0, 78, 30, 10], lL: [30, 10, 0], lR: [-24, 10, 0], ep: 18, pL: 1, pR: 1 });
    return keys(t, [0, stand()], [0.20, crouch], [0.48, air, out], [0.60, add(air, { hr: 6 })], [0.80, P(MOOD.joy, { sq: -0.09, hp: -6, ep: 14, aL: [0, 34, 0], aR: [0, 34, 0] }), quick], [1, stand()]);
  }],
  tail: [24, true, 22, (t) => { const w = TAU * 4 * t, s = sin(w); return P(MOOD.joy, { yaw: 360 * t, br: -6, air: 0.018 * abs(s), hy: 30, hr: -7, hp: -12, lL: [36 * s, 0, 0], lR: [-36 * s, 0, 0], aL: [-38 + 20 * s, 20, -16], aR: [-38 - 20 * s, 20, -16], ep: 12, ts: 26 + 8 * s, tc: 20 + 8 * sin(w - 0.7) }); }],
  belly: [60, false, 18, (t) => {
    const back = P(FLOP, MOOD.glee, { roll: 140, hp: -4, hr: -14, aL: [-74, 18, -30], aR: [-74, 18, -30], lL: [-54, 16, 0], lR: [-54, 16, 0], pL: 1, pR: 1 }), side = P(FLOP, MOOD.cool);
    const p = keys(t, [0, stand()], [0.12, P(MOOD.cool, { br: 16, sq: -0.04, aL: [-20, 20, 0], aR: [-20, 20, 0] })], [0.24, side, quick], [0.34, back], [0.74, back], [0.84, side], [1, stand()]);
    const w = TAU * 3 * (t - 0.34) / 0.40, k = bump(t, 0.34, 0.74) ** 0.5; return add(p, { roll: 7 * sin(w) * k, hr: 7 * sin(w + 0.5) * k, aL: [16 * sin(2 * w) * k, 0, 0], aR: [-16 * sin(2 * w) * k, 0, 0], lL: [20 * sin(2 * w) * k, 0, 0], lR: [-20 * sin(2 * w) * k, 0, 0] });
  }],
  startle: [26, false, 22, (t) => { const hop = P(MOOD.shock, { air: 0.17, bp: -6, hp: -15, sq: 0.10, aL: [0, 66, 24, 10], aR: [0, 66, 24, 10], lL: [20, 14, 0], lR: [20, 14, 0], ep: -10, tb: -30 }), stiff = P(MOOD.shock, { sq: -0.06, hp: -12, aL: [-40, 48, -20], aR: [-40, 48, -20], ep: -8, tb: -30 }); return add(keys(t, [0, stand()], [0.16, hop, out], [0.30, stiff, quick], [0.74, stiff], [1, stand()]), { bx: 0.008 * sin(t * 95) * bump(t, 0.24, 0.78) }); }],
  sneeze: [22, false, 20, (t) => { const up = P(MOOD.yawn, { bp: -8, hp: -24, sq: 0.04, aL: [-30, 20, -20], aR: [-30, 20, -20], ep: -4 }), choo = P(MOOD.yawn, { bp: 20, hp: -6, sq: -0.07, aL: [30, 26, 0], aR: [30, 26, 0], ep: 20 }); return keys(t, [0, stand()], [0.24, add(up, { hp: -5 })], [0.46, up], [0.58, choo, out], [0.72, choo], [0.86, P(MOOD.sleep, { hr: 8 })], [1, stand()]); }],
  stare: [48, true, 12, (t) => { const k = ease(t * 5) - ease((t - 0.75) * 5); return { ...add(breathe(P(SIT, MOOD.cool), t, 1, 0.6), { hr: 17 * k, hp: -7 * k, ep: 5 * k, ts: 10 * sin(TAU * t) }), lid: blink(t, 0.45) }; }],

  // The two greetings from the pose sheet: one paw up with a paw on the hip, and both paws up.
  wave: [48, false, 24, (t) => {
    const k = ease(t / 0.16) * ease((1 - t) / 0.16), w = TAU * 4 * t, p = P(MOOD.cool, { br: -5, hr: 9, hp: -12, aL: [0, 66, 34, 12], aR: [16, 34, 104], pL: 1, tc: 10 });
    return add(mix(stand(), p, k), { aL: [0, 7 * sin(w) * k, 16 * sin(w) * k], hr: 2 * sin(w / 2) * k, ts: 12 * sin(w / 2) * k });
  }],
  cheer: [54, false, 24, (t) => {
    const k = ease(t / 0.14) * ease((1 - t) / 0.14), w = TAU * 3 * t, s = sin(w), p = P(MOOD.joy, { hp: -15, aL: [0, 70, 34, 12], aR: [0, 70, 34, 12], pL: 1, pR: 1 });
    return add(mix(stand(), p, k), { air: 0.055 * abs(s) * k, sq: 0.05 * (abs(s) - 0.5) * k, br: 7 * s * k, hr: 9 * sin(w - 0.4) * k, aL: [0, 8 * s * k, 0], aR: [0, -8 * s * k, 0], ts: 16 * sin(w - 0.6) * k, tc: 16 * sin(w - 1.2) * k });
  }],
};
function tap(side) {
  const q = side === 'L' ? 1 : -1, a = 'a' + side;
  return (t) => {
    const up = P(MOOD.joy, { bp: -6, br: 5 * q, hr: -6 * q, hp: -14, sq: 0.04, [a]: [-104, 48, 0], ['p' + side]: 0 }), hit = P(MOOD.joy, { bp: 12, br: -4 * q, hp: -10, sq: -0.06, [a]: [-46, -4, 0] });
    return keys(t, [0, stand()], [0.32, up, out], [0.52, hit, quick], [0.68, hit], [1, stand()]);
  };
}
