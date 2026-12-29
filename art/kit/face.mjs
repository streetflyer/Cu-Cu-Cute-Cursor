// Faces to choose from: eyes, brows, lashes, noses and mouths as flat drawings, shared by every buddy.
// Each one gives a list of [role, shape, layer]; the buddy decides the colour of a role and how far a layer sits from the skin.
// s is a side (1 is the buddy's left), r is half the height of an eye. Shapes are distances: below zero is inside.
import { oval, poly, line, curve, any } from './shape.mjs';

const { sin, cos, max, min, abs, hypot, PI } = Math;
const each = (sides, f) => any(...sides.map(f));
const star = (cx, cz, r) => poly(Array.from({ length: 10 }, (_, i) => { const a = PI / 2 + i * PI / 5, q = i % 2 ? r * 0.50 : r; return [cx + q * cos(a), cz + q * sin(a)]; }), r * 0.08);
/** An almond: two arcs that meet in the corners, with the outer corner lifted. */
const almond = (s, cx, cz, w, h, lift = 0.24) => (x, z) => {
  const X = s * x - cx, Z = z - cz, a = X * cos(lift) + Z * sin(lift), b = -X * sin(lift) + Z * cos(lift), R = (w * w + h * h) / (2 * h);
  return max(hypot(a, b + R - h), hypot(a, b - R + h)) - R;
};

export const EYES = {
  round: (cx, cz, r, sides) => [
    ['dark', each(sides, (s) => oval(s * cx, cz, 0.92 * r, r)), 0],
    ['iris', each(sides, (s) => (x, z) => max(oval(s * cx, cz - 0.08 * r, 0.74 * r, 0.78 * r)(x, z), -oval(s * cx, cz, 0.42 * r, 0.46 * r)(x, z))), 1],
    ['white', each(sides, (s) => any(oval(s * cx + 0.30 * r, cz + 0.40 * r, 0.28 * r, 0.30 * r), oval(s * cx - 0.34 * r, cz - 0.42 * r, 0.14 * r, 0.15 * r))), 2],
  ],
  tall: (cx, cz, r, sides) => [
    ['eye', each(sides, (s) => oval(s * cx, cz, 0.56 * r, 1.16 * r)), 0],
    ['white', each(sides, (s) => oval(s * cx + 0.12 * r, cz + 0.52 * r, 0.20 * r, 0.30 * r)), 1],
  ],
  almond: (cx, cz, r, sides) => [
    ['dark', each(sides, (s) => almond(s, cx, cz, 1.36 * r, 0.96 * r)), 0],
    ['iris', each(sides, (s) => almond(s, cx, cz, 1.08 * r, 0.74 * r)), 1],
    ['dark', each(sides, (s) => oval(s * cx, cz, 0.20 * r, 0.64 * r)), 2],
    ['white', each(sides, (s) => oval(s * cx + 0.32 * r, cz + 0.30 * r, 0.17 * r, 0.17 * r)), 3],
  ],
  sleepy: (cx, cz, r, sides) => [
    ['eye', each(sides, (s) => (x, z) => max(oval(s * cx, cz, 0.92 * r, r)(x, z), z - cz - 0.10 * r)), 0],
    ['dark', each(sides, (s) => line([[s * (cx - 1.18 * r), cz + 0.10 * r], [s * cx, cz + 0.20 * r], [s * (cx + 1.26 * r), cz + 0.02 * r]], 0.17 * r, 0.3)), 0],
    ['white', each(sides, (s) => oval(s * cx + 0.30 * r, cz - 0.24 * r, 0.20 * r, 0.18 * r)), 1],
  ],
  star: (cx, cz, r, sides) => [
    ['dark', each(sides, (s) => oval(s * cx, cz, r, 1.06 * r)), 0],
    ['iris', each(sides, (s) => star(s * cx, cz - 0.04 * r, 0.80 * r)), 1],
    ['white', each(sides, (s) => oval(s * cx + 0.42 * r, cz + 0.52 * r, 0.18 * r, 0.18 * r)), 2],
  ],
};

/** w: half the width, t: thickness, tilt lifts the inner end (worried) or lowers it (cross). */
export const BROWS = {
  soft: (cx, cz, w, t, tilt, sides = [1, -1]) => each(sides, (s) => line([[s * (cx - w), cz + tilt], [s * cx, cz + 0.20 * w], [s * (cx + w), cz - 0.14 * w - tilt * 0.4]], t, 0.5)),
  arch: (cx, cz, w, t, tilt) => each([1, -1], (s) => line(curve(10, (k) => [s * (cx - w + 2 * w * k), cz - 0.20 * w + 0.62 * w * sin(PI * k) + tilt * (1 - k)]), t, 0.5)),
  flat: (cx, cz, w, t, tilt) => each([1, -1], (s) => line([[s * (cx - w), cz + tilt], [s * (cx + w), cz]], t * 1.35, 0.1)),
  bold: (cx, cz, w, t, tilt) => each([1, -1], (s) => line([[s * (cx - w), cz + tilt], [s * (cx - 0.1 * w), cz + 0.22 * w], [s * (cx + w), cz - 0.18 * w]], t * 2.5, 0.55)),
  cross: (cx, cz, w, t, tilt) => each([1, -1], (s) => line([[s * (cx - w), cz - 0.34 * w + tilt], [s * (cx + w), cz + 0.40 * w]], t * 1.6, 0.4)),
  worried: (cx, cz, w, t, tilt) => each([1, -1], (s) => line([[s * (cx - w), cz + 0.42 * w + tilt], [s * (cx + w), cz - 0.34 * w]], t * 1.3, 0.4)),
  dots: (cx, cz, w, t, tilt) => each([1, -1], (s) => oval(s * (cx - 0.2 * w), cz + 0.15 * w + tilt * 0.5, 0.46 * w, 0.34 * w)),
};

/** Lashes grow from the edge of an eye of rx by ry. t: thickness, l: length. */
const lash = (s, cx, cz, rx, ry, deg, l, t) => { const a = deg * PI / 180, c = cos(a), q = sin(a), b = a - 0.28; return line([[s * (cx + rx * c * 0.92), cz + ry * q * 0.92], [s * (cx + (rx + l * 0.5) * c), cz + (ry + l * 0.5) * q], [s * (cx + rx * c + l * cos(b)), cz + ry * q + l * sin(b) + 0.12 * l]], t, 0.75); };
export const LASHES = {
  wing: (cx, cz, rx, ry, l, t) => each([1, -1], (s) => line([[s * (cx + rx * 0.35), cz + ry * 0.94], [s * (cx + rx * 0.98), cz + ry * 0.62], [s * (cx + rx + l * 1.15), cz + ry * 0.92]], t * 1.5, 0.6)),
  three: (cx, cz, rx, ry, l, t) => each([1, -1], (s) => any(...[24, 48, 74].map((d) => lash(s, cx, cz, rx, ry, d, l, t)))),
  long: (cx, cz, rx, ry, l, t) => each([1, -1], (s) => any(...[18, 40, 63, 88, 114].map((d, i) => lash(s, cx, cz, rx, ry, d, l * [1.45, 1.5, 1.35, 1.15, 0.9][i], t)))),
  lower: (cx, cz, rx, ry, l, t) => each([1, -1], (s) => any(...[-28, -56].map((d) => line([[s * (cx + rx * 0.92 * cos(d * PI / 180)), cz + ry * 0.92 * sin(d * PI / 180)], [s * (cx + (rx + l * 0.9) * cos(d * PI / 180)), cz + (ry + l * 0.9) * sin(d * PI / 180)]], t, 0.6)), lash(s, cx, cz, rx, ry, 34, l, t))),
};

/** w: half the width. */
export const NOSES = {
  button: (z, w) => [['nose', oval(0, z, w, 0.74 * w), 1], ['shine', oval(0.28 * w, z + 0.26 * w, 0.24 * w, 0.17 * w), 2]],
  triangle: (z, w) => [['nose', poly([[-0.82 * w, z + 0.42 * w], [0.82 * w, z + 0.42 * w], [0, z - 0.52 * w]], 0.18 * w), 1]],
  heart: (z, w) => [['nose', any(oval(-0.44 * w, z + 0.22 * w, 0.52 * w, 0.48 * w), oval(0.44 * w, z + 0.22 * w, 0.52 * w, 0.48 * w), poly([[-0.90 * w, z + 0.06 * w], [0.90 * w, z + 0.06 * w], [0, z - 0.86 * w]], 0.06 * w)), 1]],
  dot: (z, w) => [['nose', oval(0, z, 0.46 * w, 0.42 * w), 1]],
  wide: (z, w) => [['nose', oval(0, z, 1.30 * w, 0.52 * w), 1], ['shine', oval(0, z + 0.20 * w, 0.42 * w, 0.11 * w), 2]],
};

/** w: half the width, t: line thickness, z: where the lips meet. */
const bowl = (z, w, h) => poly([...curve(10, (k) => [-w + 2 * w * k, z - 0.05 * w * sin(PI * k)]), ...curve(14, (k) => [w * cos(PI * k), z - 0.06 * w - h * sin(PI * k)])], 0.04 * w);
const twin = (z, w, t) => any(...[1, -1].map((s) => line(curve(12, (k) => [s * w * k, z - 0.36 * w * sin(PI * k ** 0.9) + 0.10 * w * k ** 3]), t, 0.25)));
export const MOUTHS = {
  smile: (z, w, t) => [['mouth', line(curve(14, (k) => [-w + 2 * w * k, z - 0.52 * w * sin(PI * k)]), t, 0.4), 0]],
  small: (z, w, t) => [['mouth', line(curve(10, (k) => [-0.45 * w + 0.9 * w * k, z - 0.26 * w * sin(PI * k)]), t, 0.3), 0]],
  cat: (z, w, t) => [['mouth', twin(z, w, t), 0]],
  flat: (z, w, t) => [['mouth', line([[-0.7 * w, z - 0.1 * w], [0.7 * w, z - 0.1 * w]], t, 0.2), 0]],
  grin: (z, w, t) => [['mouth', bowl(z + 0.08 * w, w, 0.88 * w), 0],
    ['tongue', (x, y) => max(bowl(z + 0.08 * w, w, 0.88 * w)(x, y) + 0.10 * w, oval(0, z - 0.80 * w, 0.72 * w, 0.42 * w)(x, y)), 1], ['white', (x, y) => max(bowl(z + 0.08 * w, w, 0.88 * w)(x, y) + 0.09 * w, z - 0.16 * w - y), 1]],
  pout: (z, w, t) => [['mouth', (x, y) => abs(oval(0, z - 0.22 * w, 0.30 * w, 0.32 * w)(x, y)) - t * 0.9, 0]],
  fang: (z, w, t) => { const tooth = poly([[0.28 * w, z - 0.30 * w], [0.66 * w, z - 0.32 * w], [0.48 * w, z - 0.80 * w]], 0.04 * w); return [['mouth', any(twin(z, w, t), (x, y) => tooth(x, y) - 0.085 * w), 0], ['white', tooth, 1]]; },
  tongue: (z, w, t) => [['mouth', any(line(curve(14, (k) => [-w + 2 * w * k, z - 0.36 * w * sin(PI * k)]), t, 0.3), poly([[-0.30 * w, z - 0.34 * w], [0.42 * w, z - 0.34 * w], [0.40 * w, z - 0.80 * w], [0.06 * w, z - 1.0 * w], [-0.28 * w, z - 0.80 * w]], 0.17 * w)), 0],
    ['tongue', poly([[-0.26 * w, z - 0.38 * w], [0.38 * w, z - 0.38 * w], [0.36 * w, z - 0.80 * w], [0.06 * w, z - 0.96 * w], [-0.24 * w, z - 0.80 * w]], 0.07 * w), 1]],
};
