// How a pose from poses.mjs moves the bones, and a small solver that finds the arm angles that bring a hand to a point.
import { rot, mul, apply, HID } from '../kit/pack.mjs';
import { BONES } from './model.mjs';

const { max, min, sqrt, hypot } = Math;
const index = Object.fromEntries(BONES.map((b, i) => [b.name, i])), rest = (n) => BONES[index[n]].at;
const armTurn = (a, s) => rot(-a[0], -s * a[2], -s * a[1]), foreTurn = (a, s) => rot(-a[3], 0, s * a[4]);

const PALM = [0.274, -0.025, 0.318];
/** Where the left palm goes for these arm angles, in the space of the resting chest. */
export function palm(a) {
  const A = rest('arm.L'), E = rest('fore.L'), t = armTurn(a, 1), f = mul(t, foreTurn(a, 1)), k = 1 + a[5];
  const e = apply(t, E.map((v, i) => (v - A[i]) * k)), h = apply(f, PALM.map((v, i) => (v - E[i]) * k));
  return A.map((v, i) => v + e[i] + h[i]);
}
/** Arm angles that bring the palm to [x outward, y, z]; near: the angles to stay close to. */
export function reach(target, near = [50, 0, 0, 60, 20, 0]) {
  let best = near.slice(), step = [24, 24, 24, 24, 24, 0.10];
  const cost = (a) => { const p = palm(a); return 60 * hypot(...p.map((v, i) => v - target[i])) + 0.004 * hypot(...a.slice(0, 5).map((v, i) => v - near[i])) + 3 * a[5] + (a[5] < 0 || a[5] > 0.42 || a[3] < 0 || a[3] > 150 ? 99 : 0); };
  let c = cost(best);
  for (let it = 0; it < 90; it++) {
    let hit = false;
    for (let i = 0; i < 6; i++) for (const d of [1, -1]) { const t = best.slice(); t[i] += d * step[i]; const q = cost(t); if (q < c) { c = q; best = t; hit = true; } }
    if (!hit) step = step.map((v) => v * 0.6);
  }
  return best;
}

/** A pose -> place, turn and stretch of every bone. */
export function skeleton(p) {
  const nod = p.hp - 13;                                             // she is seen from above, so she always looks up a little
  const sz = 1 + p.sq, sxy = 1 / sqrt(sz), root = rot(p.spin, p.yaw, p.roll), mid = [0, 0, 0.5];
  const local = { body: rot(p.bp, p.bt, p.br), chest: rot(p.cp, p.ct), neck: rot(nod * 0.3, p.hy * 0.4, p.hr * 0.3), head: rot(nod * 0.7, p.hy * 0.6, p.hr * 0.7) };
  for (const [k, s] of [['L', 1], ['R', -1]]) {
    const a = p['a' + k], l = p['l' + k];
    local['ear.' + k] = rot(-p.ep, 0, s * p['e' + k]);
    local['arm.' + k] = armTurn(a, s); local['fore.' + k] = foreTurn(a, s);
    local['leg.' + k] = rot(-l[0], 0, -s * l[1]); local['shin.' + k] = rot(l[3]);
  }
  const out = [];
  for (const b of BONES) {
    const par = b.parent === null ? null : out[index[b.parent]], at = par ? rest(b.parent) : mid;
    const off = b.at.map((v, i) => v - at[i]);
    if (b.name.startsWith('leg.')) off[2] += p['l' + b.name[4]][2];
    let pos, turn, size;
    if (par) { const o = apply(par.turn, off.map((v, i) => v * par.size[i])); pos = par.pos.map((v, i) => v + o[i]); turn = local[b.name] ? mul(par.turn, local[b.name]) : par.turn; size = par.size.slice(); }
    else { const o = apply(root, off); pos = [mid[0] + o[0] + p.bx, mid[1] + o[1] + p.by, mid[2] + o[2]]; turn = mul(root, local.body); size = [sxy, sxy, sz]; }
    if (b.name.startsWith('arm.')) size = size.map((v) => v * (1 + p['a' + b.name[4]][5]));      // short arms reach a little
    if (b.name === 'head') size = size.map((v) => 1 + (v - 1) * 0.35);                         // the head keeps its shape
    if (/^(eyes|mouth)_/.test(b.name)) { const [kind, what] = b.name.split('_'), on = kind === 'eyes' ? p.eye === what : p.mouth === what; size = on ? (kind === 'eyes' ? [size[0], size[1], size[2] * p.lid] : size) : [HID, HID, HID]; }
    out.push({ pos, turn, size });
  }
  return out;
}

const prop = (s, pos, turn, k) => { s.pos = pos; s.turn = turn; const v = k > 0.3 ? k : HID; s.size = [v, v, v]; };
/** Things that are not part of the body stay where they belong in the room, whatever the body does. */
export function settle(sk, up, p) {
  const y = rot(0, p.yaw), [px, py, pt] = p.pillowAt, at = (n, dz) => { const r = rest(n); return [...apply(y, [r[0], r[1], 0]).slice(0, 2), r[2] + dz - up]; };
  prop(sk[index.pillow], [...apply(y, [px, py, 0]).slice(0, 2), 0.05 - up], rot(0, p.yaw + pt), p.pillow);
  prop(sk[index.smell], at('smell', 0.05 * p.smellUp), y, p.smell);
  prop(sk[index.star], at('star', 0), rot(0, p.yaw, p.starTurn), p.star);
}
