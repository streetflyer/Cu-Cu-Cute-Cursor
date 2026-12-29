// What Iora can put on: hair styles and costumes. Under a hood only the front of the hair shows, so some styles have a part for each case.
import { clamp, lerp, ell, smin, capsule, surface, line, oval, poly, curve, any, mirror, tube } from '../kit/shape.mjs';
import { HOOD, BARE, HOODED } from '../kit/look.mjs';
import { C, blend, soft, decal, hood, hoodOuter, opening, coat, sleeve, past, S1, S2, S3, earSpace, star5, hairWith, brim } from './model.mjs';

const { sin, cos, min, max, abs, hypot, PI } = Math;
const rgb = (r, g, b) => [r / 255, g / 255, b / 255];

// ---------------------------------------------------------------- hair
const down = [[0.176, 0.80], [0.176, 0.55]], start = [[-0.176, 0.55], [-0.176, 0.80]];
const windowOf = (top) => poly([...start, ...top, ...down], 0.002);
const scallops = (n, z, h, half = 0.165) => Array.from({ length: n }, (_, i) => curve(6, (t) => [-half + 2 * half * (i + t) / n, z - h * sin(PI * t)])).flat();
const lock = (pts, r0, r1) => (x, y, z) => { let d = 9; for (let i = 0; i < pts.length - 1; i++) { const a = i / (pts.length - 1), b = (i + 1) / (pts.length - 1); d = smin(d, capsule(x, y, z, pts[i], pts[i + 1], lerp(r0, r1, a), lerp(r0, r1, b)), 0.012); } return d; };
/** Hair that hangs down follows the head at the top and the chest at the ends. */
const hang = (x, y, z) => { const t = soft(z, 0.56, 0.70); return [['head', t], ['chest', 1 - t]]; };
const BOX = [[-0.26, -0.27, 0.62], [0.26, 0.21, 1.05]];

export function hairStyles(wear, add, strands, zone) {
  const front = (name, top) => wear('hair', name, {}, () => add(surface(hairWith(windowOf(top)), ...BOX, 0.0082), strands, 'head', false, zone));
  const extra = (name, flags, field, box, bone = 'head', step = 0.0090) => wear('hair', name, { flags }, () => add(surface(field, ...box, step), strands, bone, false, zone));
  const both = (f) => (x, y, z) => f(abs(x), y, z), ribbon = (name, flags, x, y, z, r) => wear('hair', name, { flags }, () => { for (const s of [1, -1]) add(surface((a, b, c) => ell(a, b, c, s * x, y, z, r, r, r * 0.8), [s * x - 0.05, y - 0.05, z - 0.05], [s * x + 0.05, y + 0.05, z + 0.05], 0.0065), C.trim, z < 0.65 ? hang : 'head', false, ['trim', C.trim]); });

  front('swept', [[-0.168, 0.872], [-0.140, 0.922], [-0.095, 0.940], [-0.030, 0.930], [0.040, 0.902], [0.100, 0.868], [0.150, 0.826], [0.170, 0.800]]);
  front('parted', [[-0.172, 0.800], [-0.150, 0.850], [-0.105, 0.892], [-0.050, 0.926], [-0.008, 0.965], [0.008, 0.965], [0.050, 0.926], [0.105, 0.892], [0.150, 0.850], [0.172, 0.800]]);

  // straight and long
  front('long', [[-0.166, 0.854], [-0.010, 0.848], [0, 0.862], [0.010, 0.848], [0.166, 0.854]]);
  const back = (x, y, z) => { const t = clamp((0.86 - z) / 0.36, 0, 1), c = 0.035 + 0.045 * t; return max(ell(x, y - c, 0, 0, 0, 0, lerp(0.216, 0.190, t), lerp(0.165, 0.100, t), 1), 0.500 + 0.012 * sin(52 * x) - z, z - 0.88, -0.02 - y) ; };
  extra('long', BARE, (x, y, z) => smin(back(x, y, z), lock([[0.198, -0.060, 0.85], [0.206, -0.085, 0.70], [0.185, -0.105, 0.545]], 0.034, 0.020)(abs(x), y, z), 0.02), [[-0.28, -0.17, 0.46], [0.28, 0.24, 0.92]], hang);
  extra('long', HOODED, both(lock([[0.158, -0.175, 0.72], [0.158, -0.205, 0.62], [0.148, -0.190, 0.52], [0.140, -0.186, 0.44]], 0.027, 0.013)), [[-0.21, -0.25, 0.40], [0.21, -0.12, 0.77]], hang, 0.0075);

  // round curls
  front('curls', scallops(5, 0.892, 0.036));
  const ball = (list) => (x, y, z) => { let d = 9; for (const [a, b, c, r] of list) d = smin(d, hypot(x - a, y - b, z - c) - r, 0.006); return d; };
  extra('curls', 0, ball([[-0.128, -0.160, 0.892, 0.034], [-0.066, -0.196, 0.902, 0.037], [0, -0.208, 0.905, 0.038], [0.066, -0.196, 0.902, 0.037], [0.128, -0.160, 0.892, 0.034], [-0.172, -0.110, 0.840, 0.032], [0.172, -0.110, 0.840, 0.032]]), [[-0.24, -0.28, 0.76], [0.24, -0.06, 0.96]], 'head', 0.0080);
  const cloud = []; for (const [up, n, r] of [[-28, 9, 0.066], [2, 11, 0.070], [32, 9, 0.072], [60, 5, 0.072], [88, 1, 0.074]]) for (let i = 0; i < n; i++) { const a = 2 * PI * (i + up / 60) / n, u = up * PI / 180, p = [0.205 * sin(a) * cos(u), 0.196 * cos(a) * cos(u) - 0.03, 0.855 + 0.165 * sin(u)]; if (p[1] > -0.10 || p[2] > 0.95) cloud.push([...p, r]); }
  extra('curls', BARE, ball(cloud), [[-0.32, -0.31, 0.68], [0.32, 0.27, 1.12]], 'head', 0.0100);

  // two plaits with a tie: high ones without a hood, in front of the shoulders under one
  front('pigtails', [[-0.170, 0.848], [-0.120, 0.872], [-0.060, 0.852], [-0.045, 0.880], [0, 0.890], [0.045, 0.880], [0.060, 0.852], [0.120, 0.872], [0.170, 0.848]]);
  const beads = (pts, r0, r1) => { const list = pts.map((p, i) => [...p, lerp(r0, r1, i / (pts.length - 1))]); return both(ball(list)); };
  extra('pigtails', BARE, both(lock([[0.215, 0.020, 0.930], [0.300, 0.030, 0.905], [0.335, 0.020, 0.810], [0.322, 0.000, 0.700]], 0.046, 0.018)), [[-0.40, -0.07, 0.65], [0.40, 0.11, 1.00]]);
  ribbon('pigtails', BARE, 0.232, 0.022, 0.930, 0.033);
  extra('pigtails', HOODED, beads(curve(7, (t) => [0.158 - 0.018 * t, -0.180 - 0.024 * sin(PI * t * 0.8), 0.700 - 0.225 * t]), 0.028, 0.021), [[-0.21, -0.25, 0.42], [0.21, -0.12, 0.76]], hang, 0.0070);
  ribbon('pigtails', HOODED, 0.140, -0.195, 0.462, 0.021);

  // two buns
  front('buns', [[-0.172, 0.810], [-0.140, 0.885], [-0.070, 0.930], [-0.016, 0.934], [0, 0.872], [0.016, 0.934], [0.070, 0.930], [0.140, 0.885], [0.172, 0.810]]);
  extra('buns', BARE, both((x, y, z) => ell(x, y, z, 0.142, -0.010, 1.055, 0.074, 0.070, 0.066)), [[-0.24, -0.10, 0.97], [0.24, 0.08, 1.14]]);
  ribbon('buns', BARE, 0.118, -0.015, 1.000, 0.040);
}

// ---------------------------------------------------------------- costumes
export function costumes(wear, add, { skirt, hem, limbs, backDecal }) {
  /** A raincoat like the bunny one, in plain colours with another animal on the hood. */
  const animal = (name, main, low, trim, belly, more) => {
    const cloth = ['outfit', main], edge = ['trim', trim];
    wear('costume', name, { flags: HOOD }, () => {
      const shade = (x, y, z) => blend(main, low, 0.8 * soft(0.76 - z, 0, 0.14));
      add(surface(hood, [-0.33, -0.30, 0.58], [0.33, 0.33, 1.21], 0.0120), (x, y, z) => (opening(x, z) < 0.012 && hoodOuter(x, y, z) < -0.008 ? low : shade(x, y, z)), 'head', false, cloth);
      add(tube(brim, 0.0115, 0.0115, 8), trim, 'head', false, edge);
      add(surface(coat, [-0.27, -0.22, 0.19], [0.27, 0.23, 0.68], 0.0120), (x, y, z) => blend(main, low, 0.9 * soft(0.28 - z, 0, 0.08) + 0.8 * soft(z, 0.60, 0.65)), skirt, false, cloth);
      add(tube(hem, 0.0105, 0.0105, 8), trim, skirt, false, edge);
      const H = (shape, box, colour, lift = 0.008, zone, step = 0.0040) => add(decal(shape, box, step, lift, hoodOuter), colour, 'head', false, zone);
      const D = (shape, box, colour, lift = 0.007, zone, step = 0.0044) => add(decal(shape, box, step, lift, coat), colour, skirt, false, zone);
      if (belly) D(oval(0, 0.385, 0.118, 0.135), [-0.13, 0.24, 0.13, 0.53], belly, 0.006, edge, 0.0056);
      D(line([[0, 0.228], [0, 0.590]], 0.0040, 0), [-0.02, 0.225, 0.02, 0.60], blend(low, C.line, 0.35), 0.0085, null, 0.0036);
      D(any(...[0.300, 0.375, 0.450, 0.522].map((z) => oval(0.022, z, 0.0100, 0.0100))), [0, 0.28, 0.05, 0.54], blend(trim, C.line, 0.55), 0.0095, null, 0.0028);
      for (const { s, k, arm, bend, cuff, box } of limbs) {
        add(surface(arm, [box[0], -0.10, 0.30], [box[1], 0.09, 0.65], 0.0100), (x, y, z) => (past(s * x, y, z) > -0.006 ? low : main), bend, false, cloth);
        add(tube(cuff, 0.0095, 0.0095, 8), trim, 'fore.' + k, false, edge);
      }
      more({ H, D, cloth, edge });
    });
  };
  const cheeks = (H, colour) => H(mirror(oval(0.176, 1.020, 0.030, 0.017)), [-0.22, 0.99, 0.22, 1.05], colour);

  const green = rgb(142, 200, 122), leaf = rgb(104, 166, 96);
  animal('frog', green, leaf, rgb(250, 226, 128), rgb(236, 246, 206), ({ H, cloth }) => {
    H(line(curve(16, (t) => [-0.090 + 0.180 * t, 1.066 - 0.020 * sin(PI * t)]), 0.0052, 0.2), [-0.12, 1.03, 0.12, 1.09], C.bunny); cheeks(H, C.cheek);
    H(mirror(oval(0.016, 1.090, 0.0042, 0.0052)), [-0.04, 1.07, 0.04, 1.11], C.bunny, 0.008, null, 0.0026);
    for (const s of [1, -1]) {
      const k = 'ear.' + (s > 0 ? 'L' : 'R'), bump = (x, y, z) => ell(x, y, z, s * 0.140, -0.010, 1.165, 0.068, 0.062, 0.068), box = [s * 0.140 - 0.06, 1.10, s * 0.140 + 0.06, 1.235];
      add(surface(bump, [s * 0.140 - 0.09, -0.10, 1.07], [s * 0.140 + 0.09, 0.08, 1.26], 0.0095), green, k, false, cloth);
      add(decal(oval(s * 0.140, 1.170, 0.043, 0.045), box, 0.0046, 0.008, bump), C.white, k); add(decal(oval(s * 0.136, 1.168, 0.026, 0.030), box, 0.0040, 0.012, bump), C.bunny, k); add(decal(oval(s * 0.136 + 0.009, 1.180, 0.009, 0.010), box, 0.0028, 0.016, bump), C.white, k);
    }
  });

  const cocoa = rgb(176, 128, 96), dusk = rgb(146, 102, 78), milk = rgb(250, 230, 204);
  animal('bear', cocoa, dusk, rgb(238, 204, 168), milk, ({ H, cloth, edge }) => {
    H(mirror(oval(0.108, 1.082, 0.021, 0.024)), [-0.14, 1.05, 0.14, 1.11], C.dark); H(any(oval(-0.102, 1.091, 0.007, 0.007), oval(0.114, 1.091, 0.007, 0.007)), [-0.12, 1.07, 0.13, 1.10], C.white, 0.0125, null, 0.0026);
    H(oval(0, 1.066, 0.048, 0.032), [-0.06, 1.025, 0.06, 1.11], milk, 0.007, edge); H(oval(0, 1.078, 0.018, 0.012), [-0.03, 1.06, 0.03, 1.10], C.dark, 0.011, null, 0.0026); H(line([[0, 1.075], [0, 1.050]], 0.0034, 0), [-0.01, 1.04, 0.01, 1.08], C.dark, 0.011, null, 0.0026); cheeks(H, C.cheek);
    for (const s of [1, -1]) {
      const k = 'ear.' + (s > 0 ? 'L' : 'R'), ear = (x, y, z) => ell(x, y, z, s * 0.192, 0.010, 1.140, 0.072, 0.036, 0.070);
      add(surface(ear, [s * 0.192 - 0.09, -0.05, 1.05], [s * 0.192 + 0.09, 0.07, 1.23], 0.0090), cocoa, k, false, cloth);
      add(decal(oval(s * 0.196, 1.145, 0.043, 0.041), [s * 0.196 - 0.05, 1.095, s * 0.196 + 0.05, 1.195], 0.0046, 0.008, ear), milk, k, false, edge);
    }
  });

  // --- without a hood: a neck, and arms of their own
  const neck = () => add(surface((x, y, z) => capsule(x, y, z, [0, 0.010, 0.60], [0, -0.005, 0.71], 0.056, 0.058), [-0.09, -0.09, 0.56], [0.09, 0.09, 0.76], 0.0090), (x, y, z) => blend(C.skin, C.skinLow, 0.8 * soft(z, 0.63, 0.67)), (x, y, z) => { const t = soft(z, 0.62, 0.69); return [['head', t], ['chest', 1 - t]]; }, false, ['skin', C.skin]);
  const arms = (r, colour, zone, end = 0) => { for (const { s, k, bend, box } of limbs) add(surface((x, y, z) => { const X = s * x, d = smin(capsule(X, y, z, S1, S2, r[0], r[1]), capsule(X, y, z, S2, S3, r[1], r[2]), 0.02); return end ? d : -smin(-d, -past(X, y, z), 0.010); }, [box[0], -0.09, 0.30], [box[1], 0.08, 0.65], 0.0090), colour(s, k), bend, false, zone); };
  const shell = (rx, ry, top = 0.640, low = 0.212, round = 0.02) => (x, y, z) => { const side = (hypot(x / rx(z), (y - 0.008) / ry(z)) - 1) * min(rx(z), ry(z)); return -smin(-side, -max(low - z, z - top), round); };
  const ring = (rx, ry, z, r, colour, bone, zone, tilt = 0) => add(tube(curve(48, (t) => { const a = 2 * PI * t; return [rx * sin(a), 0.008 - ry * cos(a), z - tilt * cos(a)]; }), r, r, 8), colour, bone, false, zone);

  wear('costume', 'dress', {}, () => {
    const pink = rgb(244, 158, 186), deep = rgb(224, 124, 160), cream = rgb(255, 246, 232), cloth = ['outfit', pink], edge = ['trim', cream];
    const wide = (a, b, c) => (z) => (z > 0.455 ? lerp(b, c, clamp((z - 0.455) / 0.185, 0, 1)) : lerp(b, a, clamp((0.455 - z) / 0.235, 0, 1) ** 0.72));
    const rx = wide(0.262, 0.128, 0.112), ry = wide(0.215, 0.116, 0.098), gown = shell(rx, ry, 0.632, 0.218), pleat = (x, y, z) => gown(x, y, z) - 0.006 * soft(0.44 - z, 0, 0.15) * sin(14 * Math.atan2(x, y));
    neck(); add(surface(pleat, [-0.30, -0.25, 0.19], [0.30, 0.26, 0.66], 0.0100), (x, y, z) => blend(pink, deep, 0.7 * soft(0.44 - z, 0, 0.15) * soft(-sin(14 * Math.atan2(x, y)), 0.1, 0.9)), skirt, false, cloth);
    ring(0.258, 0.211, 0.226, 0.0110, cream, skirt, edge); ring(0.129, 0.117, 0.458, 0.0140, cream, skirt, edge); ring(0.090, 0.078, 0.634, 0.0130, cream, 'chest', edge, 0.012);
    const D = (shape, box, colour, zone) => add(decal(shape, box, 0.0040, 0.008, pleat), colour, skirt, false, zone);
    D(any(star5(-0.115, 0.330, 0.020, 0.1), star5(0.020, 0.300, 0.022, -0.2), star5(0.135, 0.350, 0.019, 0.2), star5(-0.045, 0.385, 0.015, 0.3), star5(0.075, 0.405, 0.014, 0)), [-0.15, 0.27, 0.17, 0.43], cream, edge);
    add(surface((x, y, z) => min(ell(abs(x), y, z, 0.026, -0.128, 0.462, 0.026, 0.014, 0.019), ell(x, y, z, 0, -0.134, 0.460, 0.012, 0.014, 0.014)), [-0.07, -0.16, 0.43], [0.07, -0.10, 0.49], 0.0055), deep, 'chest', false, ['trim', cream]);
    arms([0.036, 0.034, 0.030], () => C.skin, ['skin', C.skin], 1);
    for (const { s, k, bend } of limbs) add(surface((x, y, z) => ell(x, y, z, s * 0.142, 0.004, 0.560, 0.058, 0.060, 0.058), [s * 0.142 - 0.08, -0.08, 0.48], [s * 0.142 + 0.08, 0.09, 0.64], 0.0085), pink, 'arm.' + k, false, cloth);
  });

  wear('costume', 'pinafore', {}, () => {
    const denim = rgb(98, 130, 184), dark = rgb(74, 102, 154), cream = rgb(255, 248, 236), red = rgb(226, 96, 98), cloth = ['outfit', denim], edge = ['trim', red];
    const line2 = (f) => [(...p) => (f(...p) ? red : cream), (...p) => (f(...p) ? edge : null)], hoops = line2((x, y, z) => sin(z * 150) > 0.35);
    const rx = (z) => lerp(0.150, 0.112, clamp((z - 0.36) / 0.28, 0, 1)), ry = (z) => lerp(0.136, 0.098, clamp((z - 0.36) / 0.28, 0, 1)), shirt = shell(rx, ry, 0.632, 0.34);
    neck(); add(surface(shirt, [-0.19, -0.17, 0.32], [0.19, 0.18, 0.66], 0.0070), hoops[0], skirt, false, hoops[1]); ring(0.088, 0.076, 0.634, 0.0120, red, 'chest', edge, 0.012);
    const sx = (z) => lerp(0.232, 0.150, clamp((z - 0.22) / 0.24, 0, 1) ** 0.8), sy = (z) => lerp(0.194, 0.136, clamp((z - 0.22) / 0.24, 0, 1) ** 0.8), bibShape = poly([[-0.085, 0.40], [0.085, 0.40], [0.070, 0.560], [-0.070, 0.560]], 0.012);
    const lower = shell(sx, sy, 0.452, 0.218), bib = (x, y, z) => max(shirt(x, y, z) - 0.013, bibShape(x, z), y + 0.02), whole = (x, y, z) => smin(lower(x, y, z), bib(x, y, z), 0.012);
    add(surface(whole, [-0.27, -0.23, 0.19], [0.27, 0.23, 0.60], 0.0085), (x, y, z) => blend(denim, dark, 0.8 * soft(0.27 - z, 0, 0.05)), skirt, false, cloth);
    const D = (shape, box, colour, lift = 0.007, zone = null) => add(decal(shape, box, 0.0036, lift, whole), colour, skirt, false, zone), pale = blend(denim, cream, 0.55);
    const pocket = poly([[-0.045, 0.500], [0.045, 0.500], [0.042, 0.445], [0, 0.430], [-0.042, 0.445]], 0.006);
    D((x, z) => abs(pocket(x, z)) - 0.0028, [-0.07, 0.41, 0.07, 0.52], pale); D(star5(0, 0.468, 0.018, 0.1), [-0.03, 0.44, 0.03, 0.50], C.gold, 0.009);
    D(line([[-0.21, 0.240], [0.21, 0.240]], 0.0026, 0), [-0.20, 0.23, 0.20, 0.25], pale);
    for (const s of [1, -1]) {
      const path = curve(14, (t) => { const a = PI * t, z = 0.545 + 0.105 * sin(a), y = 0.010 - 0.118 * cos(a); return [s * (0.064 + 0.010 * sin(a)), y, z]; });
      add(surface((x, y, z) => { let d = 9; for (let i = 0; i < path.length - 1; i++) d = min(d, capsule(x, y, z, path[i], path[i + 1], 0.013, 0.013)); return d; }, [s * 0.07 - 0.04, -0.14, 0.51], [s * 0.07 + 0.04, 0.16, 0.68], 0.0065), denim, 'chest', false, cloth);
      D(oval(s * 0.060, 0.545, 0.0110, 0.0110), [s * 0.060 - 0.02, 0.525, s * 0.060 + 0.02, 0.565], C.gold, 0.011);
    }
    for (const { s, bend, box } of limbs) add(surface((x, y, z) => { const X = s * x, d = smin(capsule(X, y, z, S1, S2, 0.047, 0.046), capsule(X, y, z, S2, S3, 0.046, 0.047), 0.02); return -smin(-d, -past(X, y, z), 0.010); }, [box[0], -0.09, 0.30], [box[1], 0.08, 0.65], 0.0070), (x, y, z) => (sin((z - 0.35 * s * x) * 150) > 0.35 ? red : cream), bend, false, (x, y, z) => (sin((z - 0.35 * s * x) * 150) > 0.35 ? edge : null));
  });
}
