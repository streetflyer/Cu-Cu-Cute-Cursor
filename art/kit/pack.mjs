// Turns a model and its movements into the CAT3 file the app and the web page read.
import { deflateRawSync } from 'node:zlib';
import { writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const RATE = 50;                                                      // samples a second; the app blends between them
export const HID = 0.0001;                                            // the size of a face or a prop that is not showing
const { sin, cos, PI, max } = Math;

// ---------------------------------------------------------------- turning things (quaternions are x, y, z, w)
export const mul = (a, b) => [a[3] * b[0] + a[0] * b[3] + a[1] * b[2] - a[2] * b[1], a[3] * b[1] - a[0] * b[2] + a[1] * b[3] + a[2] * b[0], a[3] * b[2] + a[0] * b[1] - a[1] * b[0] + a[2] * b[3], a[3] * b[3] - a[0] * b[0] - a[1] * b[1] - a[2] * b[2]];
export const axis = (deg, i) => { const h = deg * PI / 360, q = [0, 0, 0, cos(h)]; q[i] = sin(h); return q; };
export const rot = (p = 0, y = 0, r = 0) => mul(mul(axis(y, 2), axis(r, 1)), axis(p, 0));       // nose down, turn, tilt
export const apply = (q, v) => { const [x, y, z, w] = q, tx = 2 * (y * v[2] - z * v[1]), ty = 2 * (z * v[0] - x * v[2]), tz = 2 * (x * v[1] - y * v[0]); return [v[0] + w * tx + y * tz - z * ty, v[1] + w * ty + z * tx - x * tz, v[2] + w * tz + x * ty - y * tx]; };


/** soft: numbers of the corners that rest on the floor. settle(bones, up) may move bones after the floor is found.
    grain: shapes and movements are kept in steps of 1 / grain, which packs much smaller; 0 keeps them as they are. */
export function writeBuddy({ name: who, file, bones, model: m, clips, skeleton, soft, settle, grain = 0 }) {
  const feet = soft.map((i) => [m.pos[i], m.weights[i]]);
  function floor(sk) {
    let low = 9;
    for (const [p, w] of feet) { let z = 0; for (const [b, k] of w) { const s = sk[b], a = bones[b].at; z += k * (s.pos[2] + apply(s.turn, p.map((v, i) => (v - a[i]) * s.size[i]))[2]); } if (z < low) low = z; }
    return low;
  }

  const chunks = [], raw = (b) => chunks.push(b), i32 = (...v) => { const b = Buffer.alloc(4 * v.length); v.forEach((x, i) => b.writeInt32LE(x, i * 4)); raw(b); }, f32 = (a) => raw(Buffer.from(Float32Array.from(a).buffer)), name = (s) => raw(Buffer.concat([Buffer.from([s.length]), Buffer.from(s, 'ascii')]));
  const nv = m.pos.length; raw(Buffer.from('CAT3')); i32(bones.length, nv, m.tris.length);
  for (const b of bones) { name(b.name); f32([1, 0, 0, -b.at[0], 0, 1, 0, -b.at[1], 0, 0, 1, -b.at[2]]); }
  const verts = new Float32Array(nv * 13), owner = Buffer.alloc(nv * 4);
  for (let i = 0; i < nv; i++) {
    verts.set([...m.pos[i], ...m.fields[i], m.mats[i]], i * 13);
    m.weights[i].forEach(([b, w], k) => { verts[i * 13 + 9 + k] = w; owner[i * 4 + k] = b; });
  }
  if (grain) for (let i = 0; i < verts.length; i++) verts[i] = Math.round(verts[i] * (i % 13 < 3 ? grain : 512)) / (i % 13 < 3 ? grain : 512);
  if (m.look && m.look.zoneOf.length !== nv) throw new Error('every corner needs a zone');
  raw(Buffer.from(verts.buffer)); raw(owner); raw(Buffer.from(Int32Array.from(m.tris).buffer));
  i32(Object.keys(clips).length);
  for (const [n, [frames, loop, fps, fn]] of Object.entries(clips)) {
    const sec = frames / fps, count = max(8, Math.round(sec * RATE)), data = new Float32Array(count * bones.length * 10); let o = 0;
    for (let i = 0; i < count; i++) {
      const p = fn(loop ? i / count : i / (count - 1)), sk = skeleton(p), up = p.air - floor(sk);
      if (settle) settle(sk, up, p);
      for (const s of sk) { data.set([s.pos[0], s.pos[1], s.pos[2] + up, ...s.turn, ...s.size], o); o += 10; }
    }
    if (grain) for (let i = 0; i < data.length; i++) if (Math.abs(data[i]) > 0.001) data[i] = Math.round(data[i] * grain) / grain;
    if (data.some((v) => !Number.isFinite(v))) throw new Error('bad number in ' + n);
    name(n); const h = Buffer.alloc(12); h.writeInt32LE(count, 0); h[4] = loop ? 1 : 0; h.writeFloatLE(sec, 5); h.writeUInt16LE(frames, 9); h[11] = fps; raw(h); raw(Buffer.from(data.buffer));
  }
  if (m.look) {                                                       // the wardrobe follows the movements; readers that do not know it stop before it
    const l = m.look; raw(Buffer.from('LOOK')); i32(l.later.length); raw(Buffer.from(Int32Array.from(l.later).buffer));
    i32(l.zones.length); for (const z of l.zones) { name(z.name); raw(Buffer.from(z.rgb)); }
    raw(Buffer.from(l.zoneOf)); i32(Object.keys(l.defaults).length); for (const [k, v] of Object.entries(l.defaults)) { name(k); name(v); }
    i32(l.parts.length); for (const p of l.parts) { name(p.slot); name(p.option); raw(Buffer.from([p.flags, p.follow, p.twin ? 1 : 0])); f32([...p.at, ...p.eye]); i32(p.first, p.count, p.start, p.tris.length); }
  }
  const all = Buffer.concat(chunks), packed = deflateRawSync(all, { level: 9 });
  for (const f of ['../../assets/', '../../web/models/']) writeFileSync(fileURLToPath(new URL(f + file, import.meta.url)), packed);
  console.log(`${who}: ${bones.length} bones, ${nv} corners, ${m.tris.length / 3} triangles, ${Object.keys(clips).length} movements, ${(packed.length / 1048576).toFixed(2)} MB`);
}
