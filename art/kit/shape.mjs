// Tools for building a buddy with plain Node: distance functions, a mesher, and flat drawings laid onto a surface.
// Space is the same for every buddy: +X is their left, +Y is behind, +Z is up, the floor is z = 0.
const { sqrt, sin, cos, min, max, abs, hypot, PI } = Math;
export const clamp = (v, a, b) => max(a, min(b, v));
export const lerp = (a, b, t) => a + (b - a) * t;


// ---------------------------------------------------------------- distance functions
export const ell = (x, y, z, cx, cy, cz, rx, ry, rz) => {
  const a = (x - cx) / rx, b = (y - cy) / ry, c = (z - cz) / rz;
  const k0 = hypot(a, b, c), k1 = hypot(a / rx, b / ry, c / rz);
  return k1 < 1e-9 ? -min(rx, ry, rz) : k0 * (k0 - 1) / k1;
};
export const smin = (a, b, k) => { const h = max(k - abs(a - b), 0) / k; return min(a, b) - h * h * k * 0.25; };
export function capsule(x, y, z, a, b, ra, rb) {
  const dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2];
  const t = clamp(((x - a[0]) * dx + (y - a[1]) * dy + (z - a[2]) * dz) / (dx * dx + dy * dy + dz * dz), 0, 1);
  return hypot(x - a[0] - dx * t, y - a[1] - dy * t, z - a[2] - dz * t) - lerp(ra, rb, t);
}


// ---------------------------------------------------------------- surface nets
export function surface(f, lo, hi, step) {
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

// ---------------------------------------------------------------- drawing on the surface
export const seg = (x, z, a, b) => {
  const dx = b[0] - a[0], dz = b[1] - a[1], t = clamp(((x - a[0]) * dx + (z - a[1]) * dz) / (dx * dx + dz * dz || 1), 0, 1);
  return [hypot(x - a[0] - dx * t, z - a[1] - dz * t), t];
};
/** A brush line: width w in the middle, thinner towards the ends by taper. */
export const line = (pts, w, taper = 0.35) => (x, z) => {
  let best = 9; const n = pts.length - 1;
  for (let i = 0; i < n; i++) { const [d, t] = seg(x, z, pts[i], pts[i + 1]), u = (i + t) / n; best = min(best, d - w * (1 - taper * abs(2 * u - 1) ** 3)); }
  return best;
};
export const oval = (cx, cz, rx, rz) => (x, z) => (hypot((x - cx) / rx, (z - cz) / rz) - 1) * min(rx, rz);
export const poly = (pts, round = 0) => (x, z) => {
  let d = 9, inside = false;
  for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
    d = min(d, seg(x, z, pts[i], pts[j])[0]);
    if (pts[i][1] > z !== pts[j][1] > z && x < (pts[j][0] - pts[i][0]) * (z - pts[i][1]) / (pts[j][1] - pts[i][1]) + pts[i][0]) inside = !inside;
  }
  return (inside ? -d : d) - round;
};
export const curve = (n, f) => Array.from({ length: n + 1 }, (_, i) => f(i / n));
export const any = (...f) => (x, z) => min(...f.map((g) => g(x, z)));
export const mirror = (f) => (x, z) => min(f(x, z), f(-x, z));

export function onto(field, x, z, from = -0.6) {
  let y = from;
  for (let i = 0; i < 90; i++) { const d = field(x, y, z); if (d < 2e-4) return y; y += min(d * 0.75, 0.02); if (y > 0.3) break; }
  return null;
}
/** Cuts a flat shape out of a fine sheet and lays it on the surface as seen from the front. */
export function decal(shape, box, step, lift, field) {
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
export function tube(path, r0, r1, sides = 7) {
  const V = [], T = [];
  path.forEach((p, i) => {
    const a = path[max(0, i - 1)], b = path[min(path.length - 1, i + 1)], d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], l = hypot(...d), t = d.map((v) => v / l);
    const u0 = hypot(t[0], t[1]) < 1e-6 ? [1, 0, 0] : [-t[1], t[0], 0], ul = hypot(...u0) || 1, u = u0.map((v) => v / ul), w = [t[1] * u[2] - t[2] * u[1], t[2] * u[0] - t[0] * u[2], t[0] * u[1] - t[1] * u[0]], r = lerp(r0, r1, i / (path.length - 1));
    for (let k = 0; k < sides; k++) { const c = cos(2 * PI * k / sides) * r, s = sin(2 * PI * k / sides) * r; V.push([0, 1, 2].map((q) => p[q] + u[q] * c + w[q] * s)); }
    if (i) for (let k = 0; k < sides; k++) { const A = (i - 1) * sides + k, C = (i - 1) * sides + (k + 1) % sides; T.push(A, C, C + sides, A, C + sides, A + sides); }
  });
  return { V, T };
}
