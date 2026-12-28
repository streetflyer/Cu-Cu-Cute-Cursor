// node art/ciko/build.mjs
// Builds Ciko (body, bones and every movement) into assets/ciko3d.bin and web/models/ciko3d.bin. Plain Node, nothing to install.
import { rot, mul, apply, HID, writeBuddy } from '../kit/pack.mjs';
import { BONES, buildModel } from './model.mjs';
import { CLIPS } from './poses.mjs';

const { max, min } = Math;
const index = Object.fromEntries(BONES.map((b, i) => [b.name, i]));

/** A pose from poses.mjs -> place, turn and stretch of every bone. */
function skeleton(p) {
  const sz = 1 + p.sq, sxy = 1 / Math.sqrt(sz), root = rot(p.spin, p.yaw, p.roll), mid = [0, 0, 0.5], back = apply(root, mid);
  const local = {
    body: rot(p.bp, p.bt, p.br), bow: rot(-max(0, p.bp - 26)), neck: rot(p.hp * 0.3, p.hy * 0.4, p.hr * 0.2), head: rot(p.hp * 0.7, p.hy * 0.6, p.hr * 0.8),
    tail1: rot(p.tb, p.ts), tail2: rot(p.tb * 0.25, p.ts * 0.4 + p.tc * 0.5), tail3: rot(0, p.tc * 0.7, p.tc * 0.3), tail4: rot(0, p.tc * 0.7, p.tc * 0.5),
  };
  for (const [k, s] of [['L', 1], ['R', -1]]) {
    const a = p['a' + k], l = p['l' + k];
    local['ear.' + k] = rot(-p.ep, s * p.ep * 0.2, s * p['e' + k]);
    local['arm.' + k] = rot(a[0], -s * (a[3] || 0), -s * (a[1] - 14));
    local['fore.' + k] = a[2] > 0 ? rot(0, 0, (a[2] > 60 ? 1 : -1) * s * a[2]) : rot(a[2]);   // bends forward, or sideways: up for a wave, in towards the hip
    local['leg.' + k] = rot(l[0], 0, -s * l[1]);
  }
  const shut = 1 - max(0.05, min(1, p.lid)), out = [];
  for (const b of BONES) {
    const par = b.parent === null ? null : out[index[b.parent]], at = par ? BONES[index[b.parent]].at : mid;
    let off = b.at.map((v, i) => v - at[i]);
    if (b.name.startsWith('leg.')) off[2] += p['l' + b.name[4]][2];
    if (b.name === 'eyes_lid') off[2] -= 0.062 * shut;
    let pos, turn, size;
    if (par) { const o = apply(par.turn, off.map((v, i) => v * par.size[i])); pos = par.pos.map((v, i) => v + o[i]); turn = local[b.name] ? mul(par.turn, local[b.name]) : par.turn; size = par.size.slice(); }
    else { const o = apply(root, off); pos = [mid[0] + o[0] + p.bx, mid[1] + o[1] + p.by, mid[2] + o[2]]; turn = mul(root, local.body); size = [sxy, sxy, sz]; }
    if (b.name.startsWith('arm.')) { const k = min(1, max(0, p['a' + b.name[4]][1] - 40) / 45); size = size.map((v) => v * (1 + 0.24 * k)); }   // short arms reach a little when they go up
    if (b.name === 'head') size = size.map((v) => 1 + (v - 1) * 0.35);                    // the head keeps its shape
    if (/^(eyes|mouth|pads)/.test(b.name)) {
      const [kind, what] = b.name.split(/[_.]/), on = kind === 'eyes' ? (what === 'lid' ? p.eye === 'def' : p.eye === what) : kind === 'mouth' ? p.mouth === what : p['p' + what] > 0.5;
      size = on ? (b.name === 'eyes_def' ? [size[0], size[1], size[2] * max(0.06, 1 - shut * 0.94)] : size) : [HID, HID, HID];
    }
    out.push({ pos, turn, size });
  }
  return out;
}

const m = buildModel();
// Corners that can touch the floor: everything soft except the tail.
const tail = index.tail1, soft = [];
for (let i = 0; i < m.bodyCount; i += 7) if (!m.weights[i].some(([b, w]) => b >= tail && b < tail + 4 && w > 0.05)) soft.push(i);
writeBuddy({ name: 'Ciko', file: 'ciko3d.bin', bones: BONES, model: m, clips: CLIPS, skeleton, soft });
