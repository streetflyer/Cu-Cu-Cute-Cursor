// What Ciko can put on: hair styles and costumes. The drawings of the face are in model.mjs.
import { clamp, lerp, ell, smin, capsule, surface, line, oval, poly, curve, any, mirror, decal, tube } from '../kit/shape.mjs';
import { headOnly, parts } from './model.mjs';

const { sin, cos, min, max, abs, hypot, PI } = Math;
const rgb = (r, g, b) => [r / 255, g / 255, b / 255];
const soft = (v, a, b) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const HAIR = rgb(118, 96, 176), LIT = rgb(146, 124, 202), hair = ['hair', HAIR];
const sheen = (x, y, z) => { const t = soft(0.014 - abs(z - 0.955 + 0.25 * abs(x)), 0, 0.012) * soft(sin(52 * x) + 0.5, 0, 0.7) * soft(-y, 0.02, 0.1); return HAIR.map((v, i) => lerp(v, LIT[i], t)); };

/** The point on the head in a direction: turn to Ciko's left, up from level (degrees, 0 0 is the nose). */
function skull(turn, up, out = 0) {
  const a = turn * PI / 180, b = up * PI / 180, d = [sin(a) * cos(b), -cos(a) * cos(b), sin(b)]; let r = 0.1;
  for (let i = 0; i < 60; i++) r -= headOnly(d[0] * r, d[1] * r, 0.715 + d[2] * r) * 0.8;
  return [d[0] * (r + out), d[1] * (r + out), 0.715 + d[2] * (r + out)];
}
const locks = (list) => (x, y, z) => { let d = 9; for (const [a, b, c, r0, r1] of list) d = smin(d, smin(capsule(x, y, z, a, b, r0, (r0 + r1) / 2), capsule(x, y, z, b, c, (r0 + r1) / 2, r1), 0.01), 0.018); return d; };
/** A cap of hair above a hairline drawn from the front, ending behind the ears. */
const cap = (hairline, t = 0.017, floor = 0.86) => { const shape = poly(hairline, 0.003); return (x, y, z) => -smin(-(headOnly(x, y, z) - t - 0.012 * soft(z, 0.90, 1.0)), -max(y < 0 ? shape(x, z) : -9, floor + 0.30 * y - z, 0.62 * y - 0.13), 0.010); };
const BOX = [[-0.40, -0.42, 0.50], [0.40, 0.36, 1.27]];

export function hairStyles(wear, add) {
  const style = (name, field, step = 0.0095, lo = BOX[0], hi = BOX[1]) => wear('hair', name, {}, () => add(surface(field, lo, hi, step), sheen, 'head', null, hair));
  wear('hair', 'none', {}, () => {});
  const from = (turn, up, mid, tip, r0, r1) => [skull(turn, up, -0.01), mid, tip, r0, r1];
  style('tuft', locks([
    from(0, 66, [0.015, -0.17, 1.045], [0.075, -0.25, 1.060], 0.040, 0.010), from(-22, 66, [-0.060, -0.16, 1.040], [-0.105, -0.22, 1.030], 0.034, 0.008),
    from(28, 72, [0.075, -0.10, 1.060], [0.135, -0.14, 1.085], 0.034, 0.008), from(180, 84, [0.010, 0.00, 1.090], [0.050, -0.03, 1.135], 0.036, 0.008),
  ]), 0.0085);
  style('fringe', cap([[-0.30, 1.2], [-0.225, 0.900], [-0.185, 0.872], [-0.150, 0.905], [-0.105, 0.868], [-0.066, 0.903], [-0.016, 0.866], [0.026, 0.903], [0.074, 0.868], [0.112, 0.905], [0.160, 0.872], [0.200, 0.905], [0.225, 0.890], [0.30, 1.2]]));
  style('swept', cap([[-0.30, 1.2], [-0.235, 0.895], [-0.200, 0.935], [-0.120, 0.955], [-0.040, 0.935], [0.050, 0.895], [0.120, 0.868], [0.196, 0.850], [0.206, 0.876], [0.225, 0.895], [0.30, 1.2]], 0.022));
  style('mohawk', locks([[-12, 50], [0, 62], [0, 76], [180, 88], [180, 72], [180, 56]].map(([t, u], i) => { const turn = i === 0 ? 0 : t, a = skull(turn, u, -0.015), b = skull(turn, u, 0.060), c = skull(turn, u, [0.105, 0.135, 0.155, 0.150, 0.125, 0.09][i]); c[1] += 0.035; return [a, b, c, 0.040, 0.009]; })), 0.0085);
  const balls = [[0, 58, 0.052], [-24, 56, 0.046], [24, 56, 0.046], [-13, 72, 0.052], [15, 74, 0.052], [-42, 66, 0.040], [42, 66, 0.040], [180, 84, 0.056], [150, 70, 0.052], [-150, 70, 0.052], [180, 58, 0.050], [140, 52, 0.044], [-140, 52, 0.044]].map(([t, u, r]) => [skull(t, u, 0.016), r * 1.12]);
  style('curls', (x, y, z) => { let d = 9; for (const [c, r] of balls) d = smin(d, hypot(x - c[0], y - c[1], z - c[2]) - r, 0.006); return d; });
  const bangs = cap([[-0.42, 1.2], [-0.42, 0.60], [-0.318, 0.60], [-0.290, 0.80], [-0.232, 0.888], [-0.215, 0.874], [-0.010, 0.866], [0, 0.880], [0.010, 0.866], [0.215, 0.874], [0.232, 0.888], [0.290, 0.80], [0.318, 0.60], [0.42, 0.60], [0.42, 1.2]], 0.018, 0.60);
  const side = locks([[[0.262, 0.045, 0.880], [0.372, 0.035, 0.730], [0.345, -0.005, 0.535], 0.046, 0.022], [[0.235, 0.115, 0.880], [0.330, 0.130, 0.720], [0.300, 0.105, 0.530], 0.050, 0.026], [[0.250, 0.080, 0.880], [0.350, 0.070, 0.720], [0.328, 0.048, 0.545], 0.050, 0.034]]);
  const back = (x, y, z) => max(headOnly(x, y, z) - 0.036, -0.045 - y + 0.25 * max(0, z - 0.8), 0.545 + 0.012 * sin(48 * x) - z);
  style('long', (x, y, z) => smin(smin(bangs(x, y, z), side(abs(x), y, z), 0.02), back(x, y, z), 0.045), 0.0100, [-0.46, -0.42, 0.48], [0.46, 0.42, 1.27]);
}

export function costumes(wear, add, { collar, body, bodyWeights }) {
  // Clothes that hug the body move exactly like the fur under them: every corner borrows the bones of the nearest corner of the body.
  const cell = new Map(), size = 0.03, key = (p, a = 0, b = 0, c = 0) => (Math.floor(p[0] / size) + a) + ',' + (Math.floor(p[1] / size) + b) + ',' + (Math.floor(p[2] / size) + c);
  body.V.forEach((p, i) => { const k = key(p); if (!cell.has(k)) cell.set(k, []); cell.get(k).push(i); });
  const like = (mesh) => mesh.V.map((p) => {
    let best = -1, far = 9;
    for (let a = -1; a < 2; a++) for (let b = -1; b < 2; b++) for (let c = -1; c < 2; c++) for (const i of cell.get(key(p, a, b, c)) || []) { const q = body.V[i], d = hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]); if (d < far) { far = d; best = i; } }
    if (best < 0) body.V.forEach((q, i) => { const d = hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]); if (d < far) { far = d; best = i; } });   // under the hem, out of sight
    return bodyWeights[best];
  });
  const hug = (mesh, colour, zone) => add(mesh, colour, like(mesh), null, zone);
  const choose = (test, a, b) => [(x, y, z) => (test(x, y, z) ? a[1] : b[1]), (x, y, z) => (test(x, y, z) ? a : b)];

  wear('costume', 'none', {}, () => {});

  wear('costume', 'bell', {}, () => {
    const red = rgb(206, 62, 78), gold = rgb(250, 204, 92); collar('outfit', red);
    const bell = (x, y, z) => ell(x, y, z, 0, -0.158, 0.378, 0.040, 0.036, 0.040);
    add(surface(bell, [-0.06, -0.21, 0.32], [0.06, -0.10, 0.43], 0.0055), gold, 'bow', null, ['trim', gold]);
    add(decal(any(line([[-0.040, 0.384], [0.040, 0.384]], 0.0036, 0), oval(0, 0.362, 0.0085, 0.0085), line([[0, 0.362], [0, 0.342]], 0.0036, 0)), [-0.05, 0.33, 0.05, 0.40], 0.003, 0.006, bell), rgb(92, 58, 34), 'bow');
  });

  const wool = ['outfit', rgb(84, 150, 176)], pale = ['trim', rgb(252, 244, 226)];
  wear('costume', 'scarf', {}, () => {
    const ring = (x, y, z) => { const r = hypot(x / 1.08, y - 0.006), t = z - 0.418 - 0.12 * y; return hypot(r - 0.128, t * 0.86) - 0.036; };
    const a = (x, y, z) => sin(Math.atan2(x, -y) * 9) > 0.25;
    add(surface(ring, [-0.21, -0.20, 0.34], [0.21, 0.20, 0.50], 0.0085), ...[choose(a, pale, wool)[0], 'chest', null, choose(a, pale, wool)[1]]);
    const end = (x, y, z) => { const t = clamp((0.415 - z) / 0.175, 0, 1), cx = 0.062 + 0.030 * t, cy = -0.146 - 0.020 * sin(PI * t * 0.8); return hypot(max(abs(x - cx) - 0.026 - 0.008 * t, 0), max(abs(y - cy) - 0.004, 0), max(abs(z - 0.325) - 0.082, 0)) - 0.012; };
    const b = (x, y, z) => sin(z * 92) > 0.35;
    add(surface(end, [0.0, -0.21, 0.21], [0.16, -0.10, 0.45], 0.0065), choose(b, pale, wool)[0], 'bow', null, choose(b, pale, wool)[1]);
  });

  const trunk = (x, y, z) => { const p = parts(x, y, z); return smin(smin(p.body, p.chest, 0.09), smin(p['leg.L'], p['leg.R'], 0.01), 0.035); };
  const E = [0.186, -0.004, 0.318], H = [0.262, -0.020, 0.250], along = (() => { const d = H.map((v, i) => v - E[i]), l = hypot(...d); return d.map((v) => v / l); })();
  const reach = (x, y, z) => (abs(x) - E[0]) * along[0] + (y - E[1]) * along[1] + (z - E[2]) * along[2];
  const sweater = (t, hem, cuff) => (x, y, z) => {
    const p = parts(x, y, z), k = x > 0 ? 'L' : 'R', arm = max(smin(p['arm.' + k], p['fore.' + k], 0.01), reach(x, y, z) - cuff + t);
    return -smin(-(smin(trunk(x, y, z), arm, 0.022) - t), -max(hem - z, z - 0.438), 0.006);
  };
  const SB = [[-0.31, -0.20, 0.13], [0.31, 0.21, 0.46]];
  wear('costume', 'sweater', {}, () => {
    const knit = ['outfit', rgb(240, 178, 74)], light = ['trim', rgb(255, 246, 226)];
    const band = (x, y, z) => { const r = reach(x, y, z); return abs(x) > 0.165 && r > -0.05 ? abs(r - 0.006) < 0.013 : abs(z - 0.300) < 0.011 || abs(z - 0.262) < 0.011; };
    hug(surface(sweater(0.015, 0.205, 0.040), ...SB, 0.0075), ...choose(band, light, knit));
    const roll = (x, y, z) => { const r = hypot(x / 1.05, y - 0.006); return hypot(r - 0.120, (z - 0.430 - 0.08 * y) * 0.72) - 0.024; };
    add(surface(roll, [-0.19, -0.18, 0.37], [0.19, 0.19, 0.49], 0.0085), knit[1], 'chest', null, knit);
  });

  wear('costume', 'cape', {}, () => {
    const red = ['outfit', rgb(196, 48, 70)], lining = ['trim', rgb(250, 200, 88)];
    // a bell-shaped sheet that opens at the front
    const sheet = (x, y, z) => {
      const t = clamp((0.435 - z) / 0.235, 0, 1), rx = 0.128 + 0.128 * t ** 0.8, ry = 0.134 + 0.100 * t ** 0.8, wave = 0.007 * t * sin(9 * Math.atan2(x, y));
      const d = abs((hypot(x / rx, (y - 0.008) / ry) - 1) * min(rx, ry) - 0.010 - wave) - 0.0075;
      return -smin(-d, -max(z - 0.440, 0.205 + 0.05 * soft(-y, 0, 0.15) - z, -(y + 0.055 + 0.030 * (1 - t))), 0.006);
    };
    const inside = (x, y, z) => { const t = clamp((0.435 - z) / 0.235, 0, 1), rx = 0.128 + 0.128 * t ** 0.8, ry = 0.134 + 0.100 * t ** 0.8; return z < 0.350 && (hypot(x / rx, (y - 0.008) / ry) - 1) * min(rx, ry) < 0.0085 + 0.007 * t * sin(9 * Math.atan2(x, y)); };
    add(surface(sheet, [-0.30, -0.13, 0.17], [0.30, 0.29, 0.46], 0.0080), choose(inside, lining, red)[0], (x, y, z) => { const u = soft(z, 0.24, 0.38); return [['chest', u], ['body', 1 - u]].filter((v) => v[1] > 0.02); }, null, choose(inside, lining, red)[1]);
    collar('outfit', red[1]);
    const pin = poly(Array.from({ length: 10 }, (_, i) => { const a = PI / 2 + i * PI / 5, q = i % 2 ? 0.017 : 0.034; return [q * cos(a), 0.400 + q * sin(a)]; }), 0.004);
    add(surface((x, y, z) => max(pin(x, z), abs(y + 0.150) - 0.012) - 0.005, [-0.055, -0.18, 0.345], [0.055, -0.12, 0.455], 0.0055), lining[1], 'bow', null, lining);
  });
}
