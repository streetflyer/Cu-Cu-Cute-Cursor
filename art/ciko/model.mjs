// Ciko's shape: one soft body grown from distance functions, plus face decals, whiskers and a bow tie.
// Space is the same as every other buddy: +X is Ciko's left, +Y is behind, +Z is up, the floor is z = 0.

export const MAT = { fur: 0, ink: 33, white: 5, blush: 49, earPink: 50, bow: 51, bowDark: 52, tongue: 53, nose: 54, whisker: 55 };

const { sqrt, sin, cos, min, max, abs, hypot, PI } = Math;
const clamp = (v, a, b) => max(a, min(b, v));
const lerp = (a, b, t) => a + (b - a) * t;

// ---------------------------------------------------------------- joints
export const BONES = [
  // name, parent, joint
  ['body', null, [0, 0.01, 0.20]],
  ['chest', 'body', [0, 0.01, 0.34]],
  ['neck', 'chest', [0, 0.01, 0.435]],
  ['head', 'neck', [0, 0.01, 0.47]],
  ['ear.L', 'head', [0.215, 0.02, 0.93]],
  ['ear.R', 'head', [-0.215, 0.02, 0.93]],
  ['arm.L', 'chest', [0.115, 0.005, 0.385]],
  ['arm.R', 'chest', [-0.115, 0.005, 0.385]],
  ['fore.L', 'arm.L', [0.186, -0.004, 0.318]],
  ['fore.R', 'arm.R', [-0.186, -0.004, 0.318]],
  ['leg.L', 'body', [0.088, 0.005, 0.165]],
  ['leg.R', 'body', [-0.088, 0.005, 0.165]],
  ['tail1', 'body', [0.03, 0.11, 0.16]],
  ['tail2', 'tail1', [0.14, 0.20, 0.112]],
  ['tail3', 'tail2', [0.27, 0.232, 0.145]],
  ['tail4', 'tail3', [0.350, 0.235, 0.250]],
  ['eyes_def', 'head', [0, -0.27, 0.707]],
  ['eyes_lid', 'head', [0, -0.27, 0.777]],
  ['eyes_happy', 'head', [0, -0.27, 0.707]],
  ['eyes_shut', 'head', [0, -0.27, 0.707]],
  ['eyes_wide', 'head', [0, -0.27, 0.722]],
  ['eyes_dizzy', 'head', [0, -0.27, 0.722]],
  ['mouth_def', 'head', [0, -0.30, 0.617]],
  ['mouth_open', 'head', [0, -0.30, 0.617]],
  ['mouth_o', 'head', [0, -0.30, 0.592]],
  ['pads.L', 'fore.L', [0.262, -0.02, 0.250]],
  ['pads.R', 'fore.R', [-0.262, -0.02, 0.250]],
  ['bow', 'chest', [0, -0.02, 0.400]],
].map(([name, parent, at]) => ({ name, parent, at }));
const B = Object.fromEntries(BONES.map((b, i) => [b.name, i]));

// ---------------------------------------------------------------- distance functions
const ell = (x, y, z, cx, cy, cz, rx, ry, rz) => {
  const a = (x - cx) / rx, b = (y - cy) / ry, c = (z - cz) / rz;
  const k0 = hypot(a, b, c), k1 = hypot(a / rx, b / ry, c / rz);
  return k1 < 1e-9 ? -min(rx, ry, rz) : k0 * (k0 - 1) / k1;
};
const smin = (a, b, k) => { const h = max(k - abs(a - b), 0) / k; return min(a, b) - h * h * k * 0.25; };
function capsule(x, y, z, a, b, ra, rb) {
  const dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2];
  const t = clamp(((x - a[0]) * dx + (y - a[1]) * dy + (z - a[2]) * dz) / (dx * dx + dy * dy + dz * dz), 0, 1);
  return hypot(x - a[0] - dx * t, y - a[1] - dy * t, z - a[2] - dz * t) - lerp(ra, rb, t);
}

export function headOnly(x, y, z) {
  // Broad cheeks under a slightly narrower dome.
  const w = 1 - 0.13 * clamp((z - 0.70) / 0.28, 0, 1) ** 2;
  const skull = ell(x / w, y, z, 0, 0, 0.715, 0.350, 0.300, 0.272);
  const muzzle = ell(x, y, z, 0, -0.262, 0.630, 0.120, 0.066, 0.062);
  return smin(skull, muzzle, 0.075);
}
// Ears open forward and a little outward; this turns a point between head space and ear space.
const EAR_AT = [0.235, 0.025], EAR_TURN = 0.58;
const earSpace = (x, y, s, way) => { const c = cos(EAR_TURN), q = sin(EAR_TURN) * s * way, dx = x - s * EAR_AT[0], dy = y - EAR_AT[1]; return [s * EAR_AT[0] + dx * c + dy * q, EAR_AT[1] - dx * q + dy * c]; };
/** One ear in its own space: a flattened cone, a little cupped at the front. */
function earShape(x, y, z, s) {
  const Y = 1.2, a = [s * 0.216, 0.025 * Y, 0.885], b = [s * 0.294, 0.030 * Y, 1.215];
  const d = capsule(x, y * Y, z, a, b, 0.122, 0.020) / 1.25;
  const cup = ell(x, y, z, s * 0.262, -0.085, 1.005, 0.070, 0.055, 0.135);
  return -smin(-d, cup, 0.03);
}
const ear = (x, y, z, s) => { const [a, b] = earSpace(x, y, s, -1); return earShape(a, b, z, s); };
const TAIL = [[0.02, 0.08, 0.170], [0.12, 0.185, 0.115], [0.235, 0.225, 0.125], [0.325, 0.235, 0.200], [0.365, 0.235, 0.290], [0.430, 0.235, 0.350]];
const tailCurve = (() => {
  const out = [], P = TAIL;
  for (let i = 0; i < P.length - 1; i++) for (let j = 0; j < 8; j++) {
    const t = j / 8, a = P[max(0, i - 1)], b = P[i], c = P[i + 1], d = P[min(P.length - 1, i + 2)];
    out.push([0, 1, 2].map((k) => 0.5 * (2 * b[k] + (c[k] - a[k]) * t + (2 * a[k] - 5 * b[k] + 4 * c[k] - d[k]) * t * t + (3 * b[k] - a[k] - 3 * c[k] + d[k]) * t * t * t)));
  }
  out.push(P[P.length - 1]);
  return out;
})();
function tailAt(x, y, z) {
  let best = 9, u = 0;
  const n = tailCurve.length - 1;
  for (let i = 0; i < n; i++) {
    const a = tailCurve[i], b = tailCurve[i + 1], dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2];
    const t = clamp(((x - a[0]) * dx + (y - a[1]) * dy + (z - a[2]) * dz) / (dx * dx + dy * dy + dz * dz), 0, 1);
    const d = hypot(x - a[0] - dx * t, y - a[1] - dy * t, z - a[2] - dz * t);
    if (d < best) { best = d; u = (i + t) / n; }
  }
  return [best - 0.041, u];
}

/** Distance to every part; the smallest ones decide which bones move a point. */
function parts(x, y, z) {
  const p = {};
  p.head = headOnly(x, y, z);
  p['ear.L'] = ear(x, y, z, 1); p['ear.R'] = ear(x, y, z, -1);
  p.body = ell(x, y, z, 0, 0.005, 0.225, 0.160, 0.138, 0.150);
  p.chest = ell(x, y, z, 0, 0.008, 0.365, 0.118, 0.108, 0.115);
  for (const s of [1, -1]) {
    const k = s > 0 ? 'L' : 'R';
    p['arm.' + k] = capsule(x, y, z, [s * 0.110, 0.005, 0.385], [s * 0.186, -0.004, 0.318], 0.043, 0.046);
    p['fore.' + k] = capsule(x, y, z, [s * 0.186, -0.004, 0.318], [s * 0.262, -0.020, 0.250], 0.046, 0.051);
    p['leg.' + k] = smin(capsule(x, y, z, [s * 0.088, 0.005, 0.17], [s * 0.098, 0, 0.06], 0.072, 0.060), ell(x, y, z, s * 0.100, -0.028, 0.041, 0.070, 0.088, 0.041), 0.03);
  }
  const [td, tu] = tailAt(x, y, z);
  p.tail = td; p.tailU = tu;
  return p;
}
export function bodyDistance(x, y, z) {
  const p = parts(x, y, z);
  let d = smin(p.body, p.chest, 0.09);
  d = smin(d, smin(p['leg.L'], p['leg.R'], 0.01), 0.035);
  d = smin(d, smin(p['arm.L'], p['fore.L'], 0.01), 0.022);
  d = smin(d, smin(p['arm.R'], p['fore.R'], 0.01), 0.022);
  d = smin(d, p.tail, 0.03);
  const h = smin(smin(p.head, p['ear.L'], 0.035), p['ear.R'], 0.035);
  return smin(d, h, 0.02);
}

// ---------------------------------------------------------------- surface nets
function surface(f, lo, hi, step) {
  const n = lo.map((v, i) => Math.ceil((hi[i] - v) / step) + 1), [nx, ny, nz] = n;
  const g = new Float32Array(nx * ny * nz), at = (i, j, k) => i + nx * (j + ny * k);
  for (let k = 0; k < nz; k++) for (let j = 0; j < ny; j++) for (let i = 0; i < nx;) {
    const v = f(lo[0] + i * step, lo[1] + j * step, lo[2] + k * step);
    // Far away from the surface nothing can change sign: skip ahead.
    const skip = max(1, Math.floor(abs(v) * 0.5 / step));
    for (let q = 0; q < skip && i < nx; q++, i++) g[at(i, j, k)] = v;
  }
  const cell = new Int32Array(g.length).fill(-1), V = [], T = [];
  for (let k = 0; k < nz - 1; k++) for (let j = 0; j < ny - 1; j++) for (let i = 0; i < nx - 1; i++) {
    let c = 0, sx = 0, sy = 0, sz = 0;
    for (let e = 0; e < 12; e++) {
      const ax = e >> 2, u = e & 1, w = (e >> 1) & 1;
      const a = ax === 0 ? [0, u, w] : ax === 1 ? [u, 0, w] : [u, w, 0], b = a.slice(); b[ax] = 1;
      const va = g[at(i + a[0], j + a[1], k + a[2])], vb = g[at(i + b[0], j + b[1], k + b[2])];
      if (va < 0 === vb < 0) continue;
      const t = va / (va - vb); c++; sx += lerp(a[0], b[0], t); sy += lerp(a[1], b[1], t); sz += lerp(a[2], b[2], t);
    }
    if (c) { cell[at(i, j, k)] = V.length; V.push([lo[0] + (i + sx / c) * step, lo[1] + (j + sy / c) * step, lo[2] + (k + sz / c) * step]); }
  }
  const quad = (a, b, c, d, flip) => { if (flip) T.push(a, c, b, a, d, c); else T.push(a, b, c, a, c, d); };
  for (let k = 1; k < nz - 1; k++) for (let j = 1; j < ny - 1; j++) for (let i = 1; i < nx - 1; i++) {
    const v = g[at(i, j, k)] < 0;
    if (v !== g[at(i + 1, j, k)] < 0) quad(cell[at(i, j - 1, k - 1)], cell[at(i, j, k - 1)], cell[at(i, j, k)], cell[at(i, j - 1, k)], !v);
    if (v !== g[at(i, j + 1, k)] < 0) quad(cell[at(i - 1, j, k - 1)], cell[at(i - 1, j, k)], cell[at(i, j, k)], cell[at(i, j, k - 1)], !v);
    if (v !== g[at(i, j, k + 1)] < 0) quad(cell[at(i - 1, j - 1, k)], cell[at(i, j - 1, k)], cell[at(i, j, k)], cell[at(i - 1, j, k)], !v);
  }
  // Pull the corners exactly onto the surface.
  const e = 1e-3;
  for (const p of V) for (let it = 0; it < 3; it++) {
    const d = f(...p), gx = f(p[0] + e, p[1], p[2]) - f(p[0] - e, p[1], p[2]), gy = f(p[0], p[1] + e, p[2]) - f(p[0], p[1] - e, p[2]), gz = f(p[0], p[1], p[2] + e) - f(p[0], p[1], p[2] - e);
    const l = hypot(gx, gy, gz) || 1, m = clamp(d * 2 * e / l, -step / 2, step / 2);
    p[0] -= m * gx / l; p[1] -= m * gy / l; p[2] -= m * gz / l;
  }
  return { V, T };
}

// ---------------------------------------------------------------- fur colours: above zero is inside
const spikes = (t, n) => abs(((t * n) % 1 + 1) % 1 - 0.5) * 2;
function patch(x, y, z, p) {
  // The dark patch over the right ear, with a hair tuft on the forehead.
  const d = hypot(x + 0.300, (y + 0.03) * 0.66, (z - 0.985) * 0.95);
  let r = 0.290;
  const ang = Math.atan2(z - 0.985, x + 0.300);
  if (y < 0) r += 0.034 * max(0, 1 - abs(ang + 0.62) / 0.13) - 0.040 * max(0, 1 - abs(ang + 0.47) / 0.055);
  const head = p.tail > 0.05 && z > 0.6 ? r - d : -0.05;
  // The tail is dark up to its pale tip, where the fur ends in points.
  const side = Math.atan2(y - 0.235, z - 0.27) / (2 * PI);
  const tail = min(0.03 - p.tail, p.body - 0.002, (0.70 + 0.035 * spikes(side, 5) - p.tailU) * 0.5);
  return clamp(max(head, z < 0.6 ? tail : -0.05), -0.05, 0.05);
}
function pale(x, y, z) {
  const muzzle = max(-9, min(-0.10 - y, 0.115 * (1 - hypot(x / 0.215, (z - 0.585 + 0.35 * x * x) / 0.092))));
  const cheekDip = -0.04 + hypot(x, (z - 0.698) * 1.2);
  const belly = min(-0.03 - y, 0.11 * (1 - hypot(x / 0.104, (z - 0.262) / 0.118)));
  return clamp(z > 0.43 ? min(muzzle, cheekDip) : belly, -0.05, 0.05);
}

// ---------------------------------------------------------------- drawing on the surface
const seg = (x, z, a, b) => {
  const dx = b[0] - a[0], dz = b[1] - a[1], t = clamp(((x - a[0]) * dx + (z - a[1]) * dz) / (dx * dx + dz * dz || 1), 0, 1);
  return [hypot(x - a[0] - dx * t, z - a[1] - dz * t), t];
};
/** A brush line: width w in the middle, thinner towards the ends by taper. */
const line = (pts, w, taper = 0.35) => (x, z) => {
  let best = 9; const n = pts.length - 1;
  for (let i = 0; i < n; i++) { const [d, t] = seg(x, z, pts[i], pts[i + 1]), u = (i + t) / n; best = min(best, d - w * (1 - taper * abs(2 * u - 1) ** 3)); }
  return best;
};
const oval = (cx, cz, rx, rz) => (x, z) => (hypot((x - cx) / rx, (z - cz) / rz) - 1) * min(rx, rz);
const poly = (pts, round = 0) => (x, z) => {
  let d = 9, inside = false;
  for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
    d = min(d, seg(x, z, pts[i], pts[j])[0]);
    if (pts[i][1] > z !== pts[j][1] > z && x < (pts[j][0] - pts[i][0]) * (z - pts[i][1]) / (pts[j][1] - pts[i][1]) + pts[i][0]) inside = !inside;
  }
  return (inside ? -d : d) - round;
};
const curve = (n, f) => Array.from({ length: n + 1 }, (_, i) => f(i / n));
const any = (...f) => (x, z) => min(...f.map((g) => g(x, z)));
const mirror = (f) => (x, z) => min(f(x, z), f(-x, z));

function onto(field, x, z, from = -0.6) {
  let y = from;
  for (let i = 0; i < 90; i++) { const d = field(x, y, z); if (d < 2e-4) return y; y += min(d * 0.75, 0.02); if (y > 0.3) break; }
  return null;
}
/** Cuts a flat shape out of a fine sheet and lays it on the surface as seen from the front. */
function decal(shape, box, step, lift, field) {
  const V = [], T = [], [x0, z0, x1, z1] = box, nx = Math.ceil((x1 - x0) / step), nz = Math.ceil((z1 - z0) / step), key = new Map();
  const put = (x, z) => {
    const k = x.toFixed(5) + ',' + z.toFixed(5); if (key.has(k)) return key.get(k);
    let y = onto(field, x, z); if (y === null) y = NaN;
    const e = 2e-3; let g = [field(x + e, y, z) - field(x - e, y, z), field(x, y + e, z) - field(x, y - e, z), field(x, y, z + e) - field(x, y, z - e)];
    const l = hypot(...g) || 1; g = g.map((v) => v / l); g = [g[0] * 0.55, g[1] * 0.55 - 0.45, g[2] * 0.55]; const m = hypot(...g);
    const id = V.length; V.push([x + g[0] / m * lift, y + g[1] / m * lift, z + g[2] / m * lift]); key.set(k, id); return id;
  };
  const v = []; for (let k = 0; k <= nz; k++) for (let i = 0; i <= nx; i++) v.push(shape(x0 + i * step, z0 + k * step));
  const tri = (P) => {
    const out = [];
    for (let i = 0; i < 3; i++) {
      const a = P[i], b = P[(i + 1) % 3]; if (a[2] < 0) out.push(put(a[0], a[1]));
      if (a[2] < 0 !== b[2] < 0) { const t = a[2] / (a[2] - b[2]); out.push(put(lerp(a[0], b[0], t), lerp(a[1], b[1], t))); }
    }
    for (let i = 2; i < out.length; i++) T.push(out[0], out[i - 1], out[i]);
  };
  for (let k = 0; k < nz; k++) for (let i = 0; i < nx; i++) {
    const c = [[i, k], [i + 1, k], [i + 1, k + 1], [i, k + 1]].map(([a, b]) => [x0 + a * step, z0 + b * step, v[b * (nx + 1) + a]]);
    if (c.every((q) => q[2] >= 0)) continue;
    tri([c[0], c[1], c[2]]); tri([c[0], c[2], c[3]]);
  }
  const ok = (i) => V[i].every(Number.isFinite), keep = [];
  for (let i = 0; i < T.length; i += 3) if (ok(T[i]) && ok(T[i + 1]) && ok(T[i + 2])) keep.push(T[i], T[i + 1], T[i + 2]);
  for (const p of V) for (let i = 0; i < 3; i++) if (!Number.isFinite(p[i])) p[i] = 0;
  return { V, T: keep };
}
function tube(path, r0, r1, sides = 7) {
  const V = [], T = [];
  path.forEach((p, i) => {
    const a = path[max(0, i - 1)], b = path[min(path.length - 1, i + 1)], d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], l = hypot(...d), t = d.map((v) => v / l);
    const u0 = [-t[1], t[0], 0], ul = hypot(...u0) || 1, u = u0.map((v) => v / ul), w = [t[1] * u[2] - t[2] * u[1], t[2] * u[0] - t[0] * u[2], t[0] * u[1] - t[1] * u[0]], r = lerp(r0, r1, i / (path.length - 1));
    for (let k = 0; k < sides; k++) { const c = cos(2 * PI * k / sides) * r, s = sin(2 * PI * k / sides) * r; V.push([0, 1, 2].map((q) => p[q] + u[q] * c + w[q] * s)); }
    if (i) for (let k = 0; k < sides; k++) { const A = (i - 1) * sides + k, C = (i - 1) * sides + (k + 1) % sides; T.push(A, C, C + sides, A, C + sides, A + sides); }
  });
  return { V, T };
}

// ---------------------------------------------------------------- putting Ciko together
export function buildModel(step = 0.0095) {
  const pos = [], fields = [], mats = [], weights = [], tris = [];
  const add = (mesh, mat, bone, attr) => {
    const base = pos.length;
    mesh.V.forEach((p, i) => { pos.push(p); fields.push(attr ? attr[i] : [-0.05, -0.05, -0.05, -0.05, -0.05]); mats.push(mat); weights.push(typeof bone === 'string' ? [[B[bone], 1]] : bone[i]); });
    for (const t of mesh.T) tris.push(t + base);
  };

  // --- body
  const body = surface(bodyDistance, [-0.46, -0.40, -0.02], [0.46, 0.38, 1.28], step);
  const names = ['body', 'chest', 'head', 'ear.L', 'ear.R', 'arm.L', 'arm.R', 'fore.L', 'fore.R', 'leg.L', 'leg.R', 'tail1', 'tail2', 'tail3', 'tail4'];
  const nv = body.V.length, W = new Float32Array(nv * names.length), attr = [];
  body.V.forEach((p, i) => {
    const q = parts(...p), d = names.map((n) => (n.startsWith('tail') ? 9 : q[n]));
    const seat = q.tailU * 4.0;                                    // which stretch of the tail
    for (let k = 0; k < 4; k++) d[11 + k] = q.tail + 0.055 * max(0, abs(seat - 0.5 - k) - 0.5);
    const m = min(...d); let sum = 0;
    d.forEach((v, j) => { const w = Math.exp(-(v - m) / 0.009); W[i * names.length + j] = w; sum += w; });
    for (let j = 0; j < names.length; j++) W[i * names.length + j] /= sum;
    attr.push([-0.05, patch(...p, q), pale(...p), -0.05, -0.05]);
  });
  const near = Array.from({ length: nv }, () => new Set());
  for (let i = 0; i < body.T.length; i += 3) for (let k = 0; k < 3; k++) { near[body.T[i + k]].add(body.T[i + (k + 1) % 3]); near[body.T[i + (k + 1) % 3]].add(body.T[i + k]); }
  let cur = W;
  for (let it = 0; it < 8; it++) {
    const nxt = new Float32Array(cur.length);
    for (let i = 0; i < nv; i++) for (let j = 0; j < names.length; j++) { let s = 0; for (const o of near[i]) s += cur[o * names.length + j]; nxt[i * names.length + j] = 0.5 * cur[i * names.length + j] + 0.5 * s / near[i].size; }
    cur = nxt;
  }
  const bodyWeights = body.V.map(([x, y, z], i) => {
    const w = names.map((_, j) => cur[i * names.length + j]);
    // The face is one rigid piece, so the drawing on it never shears.
    let lock = clamp((-y - 0.02) / 0.12, 0, 1) * clamp((z - 0.475) / 0.05, 0, 1) * clamp((0.92 - z) / 0.06, 0, 1); lock = lock * lock * (3 - 2 * lock);
    for (let j = 0; j < w.length; j++) w[j] *= 1 - lock; w[2] += lock;
    const top = w.map((v, j) => [B[names[j]], v]).filter((v) => v[1] > 0.02).sort((a, b) => b[1] - a[1]).slice(0, 4), s = top.reduce((a, v) => a + v[1], 0);
    return top.map(([b, v]) => [b, v / s]);
  });
  add(body, MAT.fur, bodyWeights, attr);

  // --- face
  const F = headOnly, S = 0.0045, UP = 0.042;                       // UP: the whole drawing sits this much higher than its numbers say
  const face = (bone, mat, shape, [x0, z0, x1, z1], lift = 0.010) => add(decal((x, z) => shape(x, z - UP), [x0, z0 + UP, x1, z1 + UP], S, lift, F), mat, bone);
  const EX = 0.138, EZ = 0.665;
  face('head', MAT.blush, mirror(oval(0.232, 0.612, 0.042, 0.025)), [-0.30, 0.57, 0.30, 0.65], 0.007);
  face('head', MAT.ink, mirror(line(curve(10, (t) => [EX - 0.036 + 0.068 * t, 0.808 + 0.021 * sin(PI * (0.10 + 0.86 * t))]), 0.0062)), [-0.20, 0.79, 0.20, 0.85]);
  face('head', MAT.ink, poly([[-0.026, 0.640], [0.026, 0.640], [0.006, 0.612], [-0.006, 0.612]], 0.0105), [-0.05, 0.59, 0.05, 0.665], 0.011);
  face('head', MAT.nose, poly([[-0.024, 0.638], [0.024, 0.638], [0.005, 0.614], [-0.005, 0.614]], 0.0045), [-0.05, 0.59, 0.05, 0.665], 0.015);

  face('eyes_def', MAT.ink, mirror(oval(EX, EZ, 0.0235, 0.031)), [-0.18, 0.62, 0.18, 0.71]);
  face('eyes_def', MAT.white, any(oval(-EX + 0.007, EZ + 0.011, 0.0062, 0.0075), oval(EX + 0.007, EZ + 0.011, 0.0062, 0.0075)), [-0.18, 0.65, 0.18, 0.70], 0.0135);
  face('eyes_lid', MAT.ink, mirror(line([[EX - 0.070, 0.740], [EX, 0.738], [EX + 0.066, 0.727]], 0.0105, 0.25)), [-0.23, 0.715, 0.23, 0.76], 0.0115);
  face('eyes_happy', MAT.ink, mirror(line(curve(14, (t) => [EX - 0.048 + 0.096 * t, 0.650 + 0.046 * sin(PI * t)]), 0.0095)), [-0.21, 0.63, 0.21, 0.72]);
  face('eyes_shut', MAT.ink, mirror(line(curve(14, (t) => [EX - 0.052 + 0.104 * t, 0.678 - 0.026 * sin(PI * t)]), 0.0092)), [-0.21, 0.63, 0.21, 0.70]);
  face('eyes_wide', MAT.ink, mirror(oval(EX, 0.683, 0.036, 0.046)), [-0.19, 0.62, 0.19, 0.74]);
  face('eyes_wide', MAT.white, any(oval(-EX + 0.011, 0.700, 0.0125, 0.0145), oval(EX + 0.011, 0.700, 0.0125, 0.0145), oval(-EX - 0.012, 0.663, 0.006, 0.007), oval(EX - 0.012, 0.663, 0.006, 0.007)), [-0.19, 0.64, 0.19, 0.73], 0.0135);
  const swirl = curve(44, (t) => [EX + (0.006 + 0.040 * t) * cos(13 * t), 0.680 + (0.006 + 0.040 * t) * sin(13 * t)]);
  face('eyes_dizzy', MAT.ink, mirror(line(swirl, 0.0062, 0.1)), [-0.20, 0.62, 0.20, 0.74]);

  const smile = curve(16, (t) => [0.150 * t, 0.584 - 0.036 * sin(PI * t ** 0.92) + 0.018 * t ** 3]);
  const lip = any(mirror(line(smile, 0.0072, 0.2)), line([[0, 0.612], [0, 0.584]], 0.0055, 0));
  face('mouth_def', MAT.ink, lip, [-0.18, 0.53, 0.18, 0.63], 0.010);
  face('mouth_open', MAT.ink, lip, [-0.18, 0.53, 0.18, 0.63], 0.012);
  const jaw = [...curve(12, (t) => [-0.060 + 0.120 * t, 0.560 + 0.020 * (1 - abs(1 - 2 * t))]), ...curve(14, (t) => [0.060 * cos(PI * t), 0.556 - 0.052 * sin(PI * t)])];
  face('mouth_open', MAT.ink, poly(jaw, 0.0045), [-0.09, 0.47, 0.09, 0.60], 0.008);
  face('mouth_open', MAT.tongue, (x, z) => max(poly(jaw, -0.006)(x, z), oval(0, 0.514, 0.046, 0.028)(x, z)), [-0.09, 0.47, 0.09, 0.60], 0.0115);
  face('mouth_o', MAT.ink, any(oval(0, 0.548, 0.034, 0.040), line([[0, 0.612], [0, 0.584]], 0.0055, 0)), [-0.06, 0.49, 0.06, 0.63]);
  face('mouth_o', MAT.tongue, (x, z) => max(oval(0, 0.548, 0.026, 0.032)(x, z), oval(0, 0.522, 0.030, 0.022)(x, z)), [-0.06, 0.49, 0.06, 0.62], 0.0135);

  for (const s of [1, -1]) {
    const w = (a, b, c) => add(tube(curve(8, (t) => [0, 1, 2].map((k) => (1 - t) * (1 - t) * a[k] + 2 * t * (1 - t) * b[k] + t * t * c[k] + (k === 2 ? UP : 0))).map(([x, y, z]) => [x * s, y, z]), 0.0095, 0.0055), MAT.whisker, 'head');
    w([0.268, -0.190, 0.608], [0.345, -0.235, 0.624], [0.450, -0.215, 0.612]);
    w([0.262, -0.182, 0.570], [0.335, -0.230, 0.562], [0.428, -0.205, 0.520]);

    // --- ears: pink inside, with a pale tuft at the root
    const k = s > 0 ? 'L' : 'R', E = (x, y, z) => earShape(x, y, z, s), turned = (d) => { for (const p of d.V) [p[0], p[1]] = earSpace(p[0], p[1], s, 1); return d; };
    const X = (pts) => pts.map(([x, z]) => [s * x, z]);
    const inner = X([[0.282, 1.140], [0.255, 1.070], [0.225, 0.985], [0.205, 0.925], [0.262, 0.890], [0.288, 0.880], [0.300, 0.960], [0.294, 1.070]]);
    const ebox = s > 0 ? [0.14, 0.80, 0.36, 1.20] : [-0.36, 0.80, -0.14, 1.20];
    add(turned(decal(poly(inner, 0.009), ebox, 0.0050, 0.0125, E)), MAT.earPink, 'ear.' + k);
    const tuft = X([[0.190, 0.905], [0.196, 0.975], [0.222, 0.955], [0.222, 1.002], [0.246, 0.955], [0.262, 0.968], [0.258, 0.925], [0.284, 0.918], [0.262, 0.885], [0.225, 0.870]]);
    add(turned(decal(poly(tuft, 0.003), ebox, 0.0045, 0.0170, E)), MAT.white, 'ear.' + k);

    // --- toes, fingers and paw pads
    const body2 = (x, y, z) => min(parts(x, y, z)['leg.' + k], 9), hand = (x, y, z) => parts(x, y, z)['fore.' + k];
    for (const o of [-0.022, 0.022]) add(decal(line([[s * 0.100 + o, 0.050], [s * 0.100 + o * 1.05, 0.016]], 0.0038, 0.4), [s * 0.1 - 0.05, 0.006, s * 0.1 + 0.05, 0.065], 0.003, 0.006, body2), MAT.ink, 'leg.' + k);
    const H = (along, across) => [s * (0.262 + 0.745 * along + 0.667 * across), 0.250 - 0.667 * along + 0.745 * across], hbox = [s * 0.262 - 0.07, 0.18, s * 0.262 + 0.07, 0.32];
    for (const o of [-0.016, 0.016]) add(decal(line([H(0.020, o), H(0.043, o * 1.1)], 0.0034, 0.4), hbox, 0.003, 0.006, hand), MAT.ink, 'fore.' + k);
    const pads = any(oval(...H(-0.006, 0), 0.0185, 0.0170), ...[-0.021, 0, 0.021].map((o) => oval(...H(0.026 - abs(o) * 0.25, o), 0.0088, 0.0088)));
    add(decal(pads, hbox, 0.003, 0.0095, hand), MAT.blush, 'pads.' + k);
  }

  // --- collar and bow tie
  const band = (x, y, z) => { const r = hypot(x / 1.05, y - 0.008); return hypot(max(abs(r - 0.124) - 0.004, 0), max(abs(z - 0.425 - 0.10 * y) - 0.013, 0)) - 0.010; };
  add(surface(band, [-0.17, -0.17, 0.37], [0.17, 0.18, 0.48], 0.009), MAT.bow, 'chest');
  const BY = -0.186, BZ = 0.378, flat = poly([[0.010, 0.010], [0.094, 0.056], [0.104, 0.040], [0.099, 0], [0.104, -0.044], [0.094, -0.058], [0.010, -0.010]], 0.009);
  const cut = (x, z) => flat(abs(x), z - BZ);                         // the bow as a flat drawing: two wings that flare away from the knot
  const wing = (x, y, z) => { const d = cut(x, z) + 0.012, w = abs(y - BY + 0.25 * abs(x)* 0.4) - 0.016; return min(max(d, w), 0) + hypot(max(d, 0), max(w, 0)) - 0.012; };
  add(surface(wing, [-0.14, BY - 0.07, BZ - 0.09], [0.14, BY + 0.05, BZ + 0.09], 0.0055), MAT.bow, 'bow');
  const knot = (x, y, z) => ell(x, y, z, 0, BY - 0.012, BZ, 0.0250, 0.036, 0.0290);
  add(surface(knot, [-0.04, BY - 0.06, BZ - 0.04], [0.04, BY + 0.04, BZ + 0.04], 0.005), MAT.bow, 'bow');
  const front = (x, y, z) => min(wing(x, y, z), knot(x, y, z)), bbox = [-0.13, BZ - 0.08, 0.13, BZ + 0.08];
  const ring = (x, z) => abs(oval(0, BZ, 0.0240, 0.0280)(x, z)) - 0.0034, hem = (x, z) => max(abs(cut(x, z) + 0.0055) - 0.0036, -oval(0, BZ, 0.024, 0.028)(x, z));
  add(decal(any(ring, hem, mirror(line([[0.034, BZ + 0.003], [0.064, BZ + 0.013]], 0.0036, 0.6))), bbox, 0.003, 0.007, front), MAT.bowDark, 'bow');

  return { pos, fields, mats, weights, tris, bodyCount: nv };
}
