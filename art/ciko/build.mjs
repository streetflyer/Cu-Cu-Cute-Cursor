// node art/ciko/build.mjs
// Builds Ciko (body, bones and every movement) into assets/ciko3d.bin and web/models/ciko3d.bin. Plain Node, nothing to install.
import { deflateRawSync } from 'node:zlib';
import { writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { BONES, buildModel } from './model.mjs';
import { CLIPS } from './poses.mjs';

const RATE = 50, HID = 0.0001;                                        // samples a second; the app blends between them
const { sin, cos, PI, max, min } = Math;
const index = Object.fromEntries(BONES.map((b, i) => [b.name, i]));

// ---------------------------------------------------------------- turning things (quaternions are x, y, z, w)
const mul = (a, b) => [a[3] * b[0] + a[0] * b[3] + a[1] * b[2] - a[2] * b[1], a[3] * b[1] - a[0] * b[2] + a[1] * b[3] + a[2] * b[0], a[3] * b[2] + a[0] * b[1] - a[1] * b[0] + a[2] * b[3], a[3] * b[3] - a[0] * b[0] - a[1] * b[1] - a[2] * b[2]];
const axis = (deg, i) => { const h = deg * PI / 360, q = [0, 0, 0, cos(h)]; q[i] = sin(h); return q; };
const rot = (p = 0, y = 0, r = 0) => mul(mul(axis(y, 2), axis(r, 1)), axis(p, 0));       // nose down, turn, tilt
const apply = (q, v) => { const [x, y, z, w] = q, tx = 2 * (y * v[2] - z * v[1]), ty = 2 * (z * v[0] - x * v[2]), tz = 2 * (x * v[1] - y * v[0]); return [v[0] + w * tx + y * tz - z * ty, v[1] + w * ty + z * tx - x * tz, v[2] + w * tz + x * ty - y * tx]; };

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
const tail = index.tail1, feet = [];
for (let i = 0; i < m.bodyCount; i += 7) if (!m.weights[i].some(([b, w]) => b >= tail && b < tail + 4 && w > 0.05)) feet.push([m.pos[i], m.weights[i]]);
function floor(sk) {
  let low = 9;
  for (const [p, w] of feet) { let z = 0; for (const [b, k] of w) { const s = sk[b], a = BONES[b].at; z += k * (s.pos[2] + apply(s.turn, p.map((v, i) => (v - a[i]) * s.size[i]))[2]); } if (z < low) low = z; }
  return low;
}

// ---------------------------------------------------------------- the CAT3 file
const chunks = [], raw = (b) => chunks.push(b), i32 = (...v) => { const b = Buffer.alloc(4 * v.length); v.forEach((x, i) => b.writeInt32LE(x, i * 4)); raw(b); }, f32 = (a) => raw(Buffer.from(Float32Array.from(a).buffer)), name = (s) => raw(Buffer.concat([Buffer.from([s.length]), Buffer.from(s, 'ascii')]));
const nv = m.pos.length; raw(Buffer.from('CAT3')); i32(BONES.length, nv, m.tris.length);
for (const b of BONES) { name(b.name); f32([1, 0, 0, -b.at[0], 0, 1, 0, -b.at[1], 0, 0, 1, -b.at[2]]); }
const verts = new Float32Array(nv * 13), who = Buffer.alloc(nv * 4);
for (let i = 0; i < nv; i++) {
  verts.set([...m.pos[i], ...m.fields[i], m.mats[i]], i * 13);
  m.weights[i].forEach(([b, w], k) => { verts[i * 13 + 9 + k] = w; who[i * 4 + k] = b; });
}
raw(Buffer.from(verts.buffer)); raw(who); raw(Buffer.from(Int32Array.from(m.tris).buffer));
i32(Object.keys(CLIPS).length);
for (const [n, [frames, loop, fps, fn]] of Object.entries(CLIPS)) {
  const sec = frames / fps, count = max(8, Math.round(sec * RATE)), data = new Float32Array(count * BONES.length * 10); let o = 0;
  for (let i = 0; i < count; i++) {
    const p = fn(loop ? i / count : i / (count - 1)), sk = skeleton(p), up = p.air - floor(sk);
    for (const s of sk) { data.set([s.pos[0], s.pos[1], s.pos[2] + up, ...s.turn, ...s.size], o); o += 10; }
  }
  if (data.some((v) => !Number.isFinite(v))) throw new Error('bad number in ' + n);
  name(n); const h = Buffer.alloc(12); h.writeInt32LE(count, 0); h[4] = loop ? 1 : 0; h.writeFloatLE(sec, 5); h.writeUInt16LE(frames, 9); h[11] = fps; raw(h); raw(Buffer.from(data.buffer));
}
const all = Buffer.concat(chunks), packed = deflateRawSync(all, { level: 9 });
for (const f of ['../../assets/ciko3d.bin', '../../web/models/ciko3d.bin']) writeFileSync(fileURLToPath(new URL(f, import.meta.url)), packed);
console.log(`Ciko: ${BONES.length} bones, ${nv} corners, ${m.tris.length / 3} triangles, ${Object.keys(CLIPS).length} movements, ${(packed.length / 1048576).toFixed(2)} MB`);
