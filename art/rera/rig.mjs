// How a pose from poses.mjs moves the bones of Rera, her things and the raven. The arms are built like Iora's, so the solver for the hands is shared.
import { rot, mul, apply, HID } from '../kit/pack.mjs';
import { reach } from '../iora/rig.mjs';
import { BONES, HAND } from './model.mjs';

export { reach };
const { sqrt, hypot, atan2, PI } = Math;
const index = Object.fromEntries(BONES.map((b, i) => [b.name, i])), rest = (n) => BONES[index[n]].at;
const ROOM = new Set(['broom', 'pencil', 'sticker', 'crafts', 'yarn', 'album', 'bug', 'feathers', 'spark1', 'spark2', 'spark3', 'spark4', 'bird', 'birdhead', 'wing.L', 'wing.R', 'claw.L', 'claw.R']);
const LAP = new Set(['sketch', 'book', 'craft', 'knit', 'wand']);
const show = (v) => (v > 0.3 ? v : HID);                               // things in the room that are away have size 0: then their place counts for nothing, see mix() in web/engine.js

export function skeleton(p) {
  const nod = p.hp - 13;                                              // she is seen from above, so she always looks up a little
  const sz = 1 + p.sq, sxy = 1 / sqrt(sz), root = rot(p.spin, p.yaw, p.roll), mid = [0, 0, 0.5];
  const local = {
    body: rot(p.bp, p.bt, p.br), chest: rot(p.cp, p.ct), neck: rot(nod * 0.3, p.hy * 0.4, p.hr * 0.3), head: rot(nod * 0.7, p.hy * 0.6, p.hr * 0.7),
    'head.hat': rot(...p.hat), 'head.hair': rot(p.hair[0] - 0.7 * nod * (p.hair[0] > 0 ? 0 : 0.5), 0, p.hair[1]), scarf: rot(p.scarf[0], 0, p.scarf[1]), robe: rot(p.robe), wand: rot(...p.wandTurn),
  };
  for (const [k, s] of [['L', 1], ['R', -1]]) {
    const a = p['a' + k], l = p['l' + k];
    local['arm.' + k] = rot(-a[0], -s * a[2], -s * a[1]); local['fore.' + k] = rot(-a[3], 0, s * a[4]);
    local['leg.' + k] = rot(-l[0], 0, -s * l[1]); local['shin.' + k] = rot(l[3], 0, s * l[4]);
  }
  const out = [];
  for (const b of BONES) {
    if (ROOM.has(b.name)) { out.push({ pos: [0, 0, 0.3], turn: [0, 0, 0, 1], size: [0, 0, 0] }); continue; }
    const par = b.parent === null ? null : out[index[b.parent]], at = par ? rest(b.parent) : mid, off = b.at.map((v, i) => v - at[i]);
    if (b.name.startsWith('leg.')) off[2] += p['l' + b.name[4]][2];
    let pos, turn, size;
    if (par) { const o = apply(par.turn, off.map((v, i) => v * par.size[i])); pos = par.pos.map((v, i) => v + o[i]); turn = local[b.name] ? mul(par.turn, local[b.name]) : par.turn; size = par.size.slice(); }
    else { const o = apply(root, off); pos = [mid[0] + o[0] + p.bx, mid[1] + o[1] + p.by, mid[2] + o[2]]; turn = mul(root, local.body); size = [sxy, sxy, sz]; }
    if (b.name.startsWith('arm.')) size = size.map((v) => v * (1 + p['a' + b.name[4]][5]));       // short arms reach a little
    if (b.name === 'head') size = size.map((v) => 1 + (v - 1) * 0.35);                          // the head keeps its shape
    if (/^(eyes|mouth)_/.test(b.name)) { const [kind, what] = b.name.split('_'), on = kind === 'eyes' ? p.eye === what : p.mouth === what; size = on ? (kind === 'eyes' ? [size[0], size[1], size[2] * p.lid] : size) : [HID, HID, HID]; }
    if (LAP.has(b.name)) { const v = show(p[b.name]); size = [v, v, v]; }
    out.push({ pos, turn, size });
  }
  // as she turns into the raven all of her shrinks towards one point on the floor
  if (p.me < 1) { const k = show(p.me); for (const s of out) { s.pos = [p.bx + (s.pos[0] - p.bx) * k, p.by + (s.pos[1] - p.by) * k, s.pos[2] * k]; s.size = s.size.map((v) => (v <= HID ? HID : Math.max(HID, v * k))); } }
  return out;
}

const PALM = { L: HAND, R: [-HAND[0], HAND[1], HAND[2]] };
/** Things in the room and the raven get their places once it is known where the floor is. */
export function settle(sk, up, p) {
  const y = rot(0, p.yaw), put = (n, pos, turn, k) => { const v = show(k), s = sk[index[n]]; s.pos = [pos[0], pos[1], pos[2] - up]; s.turn = turn; s.size = [v, v, v]; };
  const palm = (k) => { const s = sk[index['fore.' + k]], a = rest('fore.' + k), o = apply(s.turn, PALM[k].map((v, i) => (v - a[i]) * s.size[i])); return s.pos.map((v, i) => v + o[i] + (i === 2 ? up : 0)); };
  const near = (q) => apply(y, q);

  // the hat lies on the floor beside her while she sleeps
  if (p.hatOff > 0) { const s = sk[index['head.hat']], k = p.hatOff, to = near([p.hatAt[0], p.hatAt[1], 0]), t = rot(0, p.yaw + p.hatAt[2]); s.pos = s.pos.map((v, i) => v + ((i === 2 ? 0.045 - up : to[i]) - v) * k); const d = s.turn.reduce((a, v, i) => a + v * t[i], 0) < 0 ? -1 : 1, q = s.turn.map((v, i) => v * (1 - k) + d * t[i] * k), l = hypot(...q); s.turn = q.map((v) => v / l); }

  if (p.broom > 0.3) {                                                // the broom runs from under her through both hands
    const b = sk[index.body], seat = apply(b.turn, [0, 0.030, -0.052]).map((v, i) => v + b.pos[i] + (i === 2 ? up : 0)), l = palm('L'), r = palm('R'), d = [0, 1, 2].map((i) => (l[i] + r[i]) / 2 - seat[i]), flat = hypot(d[0], d[1]);
    put('broom', seat, rot(-atan2(d[2], flat) * 180 / PI, atan2(d[0], -d[1]) * 180 / PI), p.broom);
  }
  if (p.pencil > 0.3) put('pencil', palm('R').map((v, i) => v + near(p.pencilAt)[i]), mul(y, rot(...p.pencilTurn)), p.pencil);
  if (p.sticker > 0.3) put('sticker', palm('R').map((v, i) => v + near([0.02, -0.045, -0.02])[i]), mul(y, rot(20, 0, 10)), p.sticker);
  for (const n of ['crafts', 'yarn', 'album']) if (p[n] > 0.3) put(n, [0, 0, 0], y, p[n]);
  if (p.bug > 0.3) put('bug', near([p.bugAt[0], p.bugAt[1], p.bugAt[3]]), rot(0, p.yaw + p.bugAt[2], p.bugAt[4]), p.bug);
  if (p.feathers > 0.3) put('feathers', [0, 0, 0.1], rot(0, p.featherTurn), p.feathers);
  for (let i = 0; i < 4; i++) { const [a, b, c, k] = p.sparks.slice(i * 4, i * 4 + 4); if (k > 0.3) put('spark' + (i + 1), [a, b, c], rot(0, 0, p.sparkTurn * (i % 2 ? -1 : 1)), k); }

  // --- the raven
  if (p.raven > 0.3) {
    const k = p.raven, [bx, by, bz, pitch, tilt, turn] = p.fly, base = [bx, by, bz], q = rot(pitch, p.yaw + turn, tilt), mid = rest('bird');
    const local = { birdhead: rot(...p.peck), 'wing.L': rot(p.wings[2], 0, -p.wings[0]), 'wing.R': rot(p.wings[2], 0, p.wings[1]), 'claw.L': rot(p.claws[0]), 'claw.R': rot(p.claws[1]) };
    const o = [base[0], base[1], base[2] + mid[2] * k];
    put('bird', o, q, k);
    for (const n in local) put(n, apply(q, rest(n).map((v, i) => (v - mid[i]) * k)).map((v, i) => v + o[i]), mul(q, local[n]), k);
    if (p.me <= 0.3) { const h = apply(q, [0, 0, 0.20 * k]); for (const n of Object.keys(index)) if (!ROOM.has(n)) sk[index[n]].pos = [0, 1, 2].map((i) => o[i] + h[i] - (i === 2 ? up : 0)); }      // hidden inside, where the raven's head is
  }
}
