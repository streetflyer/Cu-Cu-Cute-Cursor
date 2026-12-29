// Rera's broom, wand, craft things, the bug she cannot stand, her magic sparks, and the raven she turns into.
import { clamp, lerp, ell, smin, capsule, surface, line, oval, poly, curve, any, mirror, tube } from '../kit/shape.mjs';
import { C, rgb, blend, soft, decal, along, HAND } from './model.mjs';
import { star5 } from '../iora/model.mjs';
import { hatOn, bow } from './wardrobe.mjs';

const { sin, cos, min, max, abs, hypot, atan2, PI } = Math;
const box = (x, y, z, c, h, r) => { const d = [abs(x - c[0]) - h[0], abs(y - c[1]) - h[1], abs(z - c[2]) - h[2]]; return hypot(...d.map((v) => max(v, 0))) + min(max(...d), 0) - r; };
const moved = (m, f) => ({ V: m.V.map((p) => f(...p)), T: m.T });
/** A flat drawing: shape is drawn in (x, z), place says where that lands. */
const flat = (shape, b, step, place) => moved(decal(shape, b, step, 0, (x, y) => y), (x, y, z) => place(x, z));
/** A spark with six points that looks like a star from every side. */
function spark(cx, cy, cz, r, flatY = 0.55) {
  const V = [], T = [], put = (x, y, z) => V.push([cx + x * r, cy + y * r * flatY, cz + z * r]) - 1, in1 = 0.19, in2 = 0.15;
  for (const a of [1, -1]) for (const b of [1, -1]) for (const c of [1, -1]) {
    const X = put(0.78 * a, 0, 0), Y = put(0, 0.78 * b, 0), Z = put(0, 0, c), xy = put(in1 * a, in1 * b, 0), yz = put(0, in1 * b, in1 * c), zx = put(in1 * a, 0, in1 * c), m = put(in2 * a, in2 * b, in2 * c);
    for (const [p, q, t] of [[X, xy, zx], [Y, yz, xy], [Z, zx, yz], [xy, m, zx], [yz, m, xy], [zx, m, yz]]) T.push(p, q, t);
  }
  return { V, T };
}

export function props(add) {
  // --- the wand grows out of the right fist
  const at = (t) => [-HAND[0] - along[0] * t * 0.95, HAND[1] - 0.005 - 0.12 * t, HAND[2] + along[2] * t * 0.95];
  add(tube(curve(12, (t) => at(-0.07 + 0.39 * t)), 0.0150, 0.0080, 8), (x, y, z) => blend(C.wood, C.woodLow, soft(sin(150 * z), 0, 0.8) * 0.8), 'wand'); add(tube(curve(3, (t) => at(-0.075 + 0.05 * t)), 0.0195, 0.0185, 8), C.woodLow, 'wand');

  // --- the broom lies along y, the handle in front
  const stick = (y) => 0.010 * sin(9 * y + 1), bristle = (x, y, z) => { const t = clamp((y - 0.20) / 0.46, 0, 1), r = 0.034 + 0.080 * sin(PI * min(1, t * 1.15) ** 0.8) * (1 - 0.35 * t), a = atan2(x, z); return max(hypot(x, z) - r - 0.007 * sin(13 * a + 6 * y), 0.20 - y, y - 0.62 - 0.045 * sin(9 * a)); };
  add(tube(curve(30, (t) => { const y = -0.60 + 0.84 * t; return [stick(y), y, 0.012 * sin(5 * y)]; }), 0.0200, 0.0235, 9), (x, y, z) => blend(C.wood, C.woodLow, 0.8 * soft(sin(60 * y + 9 * atan2(x, z)), 0.5, 1) + soft(-0.58 - y, 0, 0.01)), 'broom');
  add(surface(bristle, [-0.15, 0.18, -0.15], [0.15, 0.70, 0.15], 0.0105), (x, y, z) => blend(C.straw, C.strawLow, 0.9 * soft(sin(13 * atan2(x, z) + 6 * y), -0.1, 0.9)), 'broom');
  for (const y of [0.225, 0.250]) add(tube(curve(20, (t) => [0.052 * sin(2 * PI * t), y, 0.052 * cos(2 * PI * t)]), 0.0125, 0.0125, 7), C.woodLow, 'broom');
  bow((m, c) => add(moved(m, (x, y, z) => [x, z + 0.190, -y + 0.036]), c, 'broom'), [0, 0, 0], 1.25, C.blue, C.blueLow, null);

  // --- drawing
  const lap = [0, -0.275, 0.335], tilt = 0.30;
  const leaf = (w, h) => poly([[-w, -h], [w, -h], [w, h], [-w, h]], 0.004);
  const slab = (hw, hd, hh, colour, bone, c, r = 0.006) => add(surface((x, y, z) => box(x, y, z, [0, 0, 0], [hw, hd, hh], r), [-hw - 0.03, -hd - 0.03, -hh - 0.03], [hw + 0.03, hd + 0.03, hh + 0.03], 0.0085), colour, bone);
  const tilted = (m, c, a) => moved(m, (x, y, z) => [c[0] + x, c[1] + y * cos(a) - z * sin(a), c[2] + y * sin(a) + z * cos(a)]);
  const board = (hw, hd, hh, c, a, colour, bone, r = 0.005) => add(tilted(surface((x, y, z) => box(x, y, z, [0, 0, 0], [hw, hd, hh], r), [-hw - 0.03, -hd - 0.03, -hh - 0.03], [hw + 0.03, hd + 0.03, hh + 0.03], 0.0080), c, a), colour, bone);
  board(0.160, 0.104, 0.006, lap, tilt, C.wood, 'sketch'); board(0.150, 0.096, 0.010, [lap[0], lap[1] - 0.003, lap[2] + 0.010], tilt, (x, y, z) => (abs(x) < 0.004 ? C.greyLow : C.paper), 'sketch');
  const onLap = (shape, b, colour) => add(flat(shape, b, 0.0032, (x, v) => [x, lap[1] + v * cos(tilt) - 0.030 * sin(tilt) - 0.001, lap[2] + v * sin(tilt) + 0.030 * cos(tilt)]), colour, 'sketch');
  onLap(any(...[0.055, 0.035, 0.015].map((v) => line([[-0.125, v], [-0.045, v + 0.004]], 0.0028, 0.2)), (x, z) => abs(star5(-0.085, -0.040, 0.026, 0.1)(x, z)) - 0.0026), [-0.14, -0.08, -0.02, 0.07], C.dark);
  onLap(any((x, z) => abs(oval(0.080, 0.015, 0.032, 0.028)(x, z)) - 0.0026, (x, z) => abs(poly([[0.056, 0.040], [0.060, 0.066], [0.076, 0.046]])(x, z)) - 0.0024, (x, z) => abs(poly([[0.104, 0.040], [0.100, 0.066], [0.084, 0.046]])(x, z)) - 0.0024, oval(0.070, 0.018, 0.004, 0.005), oval(0.090, 0.018, 0.004, 0.005), line([[0.074, 0.004], [0.080, 0.000], [0.086, 0.004]], 0.0020, 0), line([[0.050, -0.050], [0.120, -0.046]], 0.0028, 0.2)), [0.03, -0.07, 0.13, 0.08], C.dark);
  const pencil = (bone) => { add(tube(curve(4, (t) => [0, 0, 0.030 + 0.150 * t]), 0.0115, 0.0115, 6), (x, y, z) => (abs(x) < 0.006 ? C.star : C.blue), bone); add(tube([[0, 0, 0.004], [0, 0, 0.032]], 0.0030, 0.0115, 6), rgb(244, 208, 164), bone); add(tube([[0, 0, -0.004], [0, 0, 0.010]], 0.0015, 0.0052, 6), C.dark, bone); add(tube([[0, 0, 0.180], [0, 0, 0.196]], 0.0128, 0.0128, 6), C.stripe, bone); add(tube([[0, 0, 0.196], [0, 0, 0.214]], 0.0120, 0.0090, 6), C.pink, bone); };
  pencil('pencil');

  // --- the book of spells, standing in her hands with its cover to us
  const spell = [0, -0.300, 0.420], lean = 0.30, cover = (s) => (m) => moved(m, (x, y, z) => [spell[0] + s * (x * cos(0.30)), spell[1] + x * sin(0.30) + z * -sin(lean) + y, spell[2] + z * cos(lean)]);
  for (const s of [1, -1]) {
    add(cover(s)(surface((x, y, z) => box(x, y, z, [0.072, 0, 0], [0.066, 0.005, 0.088], 0.004), [-0.02, -0.03, -0.12], [0.17, 0.03, 0.12], 0.0075)), rgb(122, 58, 50), 'book'); add(cover(s)(surface((x, y, z) => box(x, y, z, [0.070, 0.016, 0.004], [0.060, 0.009, 0.080], 0.003), [-0.02, -0.02, -0.11], [0.17, 0.05, 0.12], 0.0075)), C.paper, 'book');
    const ink = any((x, z) => abs(poly([[0.018, -0.076], [0.128, -0.076], [0.128, 0.076], [0.018, 0.076]])(x, z)) - 0.0024, ...(s > 0 ? [(x, z) => abs(oval(0.073, 0, 0.034, 0.034)(x, z)) - 0.0026, star5(0.073, 0, 0.022, 0)] : [line([[0.040, 0.030], [0.106, 0.030]], 0.003, 0.1), line([[0.040, 0.010], [0.106, 0.010]], 0.003, 0.1)]));
    add(cover(s)(moved(decal(ink, [0, -0.09, 0.14, 0.09], 0.0030, 0, (x, y) => y), (x, y, z) => [x, -0.0125, z])), C.stripe, 'book');
  }

  // --- a paper star, and what lies around while she makes it
  const star = (cx, cz, r, colours, place, bone, turn = 0) => { for (let i = 0; i < 5; i++) for (const h of [0, 1]) { const a = PI / 2 + turn + i * 2 * PI / 5, o = (h ? 1 : -1) * PI / 5, p = (q, ang) => [cx + q * cos(ang), cz + q * sin(ang)], A = place(cx, cz, 1), T = place(...p(r, a), 0), I = place(...p(r * 0.46, a + o), 0), base = colours[i % colours.length]; add({ V: [A, T, I], T: [0, 1, 2] }, h ? base : blend(base, C.dark, 0.14), bone); } };
  const many = [C.star, C.pink, C.ice, C.mint, rgb(248, 170, 110)]; star(0, 0.460, 0.098, many, (x, z, k) => [x, -0.300 - 0.022 * k, z], 'craft', 0.12); star(0, 0.460, 0.098, many, (x, z, k) => [x, -0.299 + 0.012 * k, z], 'craft', 0.12);
  const ground = (h) => (x, z, k) => [x, z, h + 0.024 * k];
  star(-0.330, -0.300, 0.072, [C.pink], ground(0.004), 'crafts', 0.3); star(0.150, -0.470, 0.062, [C.star], ground(0.004), 'crafts', -0.2); star(-0.120, -0.480, 0.050, [C.ice], ground(0.004), 'crafts', 0.5);
  const crane = (P, colour) => { const [x, y] = P, v = (a, b, c) => [x + a, y + b, c], q = (p1, p2, p3, k) => add({ V: [p1, p2, p3], T: [0, 1, 2] }, blend(colour, C.dark, k), 'crafts'); const n = v(-0.02, 0, 0.05), t = v(0.02, 0, 0.05), f = v(0, -0.045, 0.004), b = v(0, 0.045, 0.004); q(n, t, f, 0); q(n, t, b, 0.2); q(n, f, v(-0.085, 0, 0.115), 0.1); q(n, b, v(-0.085, 0, 0.115), 0.2); q(t, f, v(0.080, 0, 0.100), 0.15); q(t, b, v(0.080, 0, 0.100), 0.25); q(f, v(-0.030, -0.07, 0.105), v(0.030, -0.005, 0.045), 0.05); q(b, v(-0.030, 0.07, 0.105), v(0.030, 0.005, 0.045), 0.12); };
  crane([-0.420, -0.080], C.star);
  const glue = (x, y, z) => smin(box(x, y, z, [0.390, -0.150, 0.062], [0.026, 0.018, 0.050], 0.010), capsule(x, y, z, [0.390, -0.150, 0.11], [0.390, -0.150, 0.135], 0.020, 0.016), 0.01);
  add(surface(glue, [0.33, -0.20, -0.01], [0.45, -0.10, 0.17], 0.0085), C.white, 'crafts'); add(surface((x, y, z) => capsule(x, y, z, [0.390, -0.150, 0.150], [0.390, -0.150, 0.190], 0.017, 0.006), [0.35, -0.19, 0.12], [0.43, -0.11, 0.21], 0.0075), rgb(232, 104, 74), 'crafts'); add(flat(leaf(0.020, 0.022), [-0.03, -0.03, 0.03, 0.03], 0.005, (x, z) => [0.390 + x, -0.1795, 0.062 + z]), C.ice, 'crafts');

  // --- the scrapbook lies open on the floor
  const album = [0, -0.500], sheet = (h) => (x, z) => [album[0] + x, album[1] + z, h];
  add(moved(surface((x, y, z) => box(x, y, z, [0, 0, 0], [0.205, 0.120, 0.005], 0.004), [-0.23, -0.15, -0.03], [0.23, 0.15, 0.03], 0.0095), (x, y, z) => [x, y + album[1], z + 0.010]), C.mint, 'album'); add(moved(surface((x, y, z) => box(x, y, z, [0, 0, 0], [0.192, 0.110, 0.006], 0.004), [-0.22, -0.14, -0.03], [0.22, 0.14, 0.03], 0.0095), (x, y, z) => [x, y + album[1], z + 0.022]), (x) => (abs(x) < 0.005 ? C.greyLow : C.paper), 'album');
  const heart = (cx, cz, r) => any(oval(cx - 0.45 * r, cz + 0.25 * r, 0.55 * r, 0.52 * r), oval(cx + 0.45 * r, cz + 0.25 * r, 0.55 * r, 0.52 * r), poly([[cx - 0.93 * r, cz + 0.05 * r], [cx + 0.93 * r, cz + 0.05 * r], [cx, cz - r]], 0.05 * r)), paste = (shape, b, c, h) => add(flat(shape, b, 0.0050, sheet(0.034 + h)), c, 'album');
  const photo = (cx, cz, c, i) => { paste((x, z) => leaf(0.042, 0.036)(x - cx, z - cz), [cx - 0.06, cz - 0.05, cx + 0.06, cz + 0.05], C.white, 0.002); paste((x, z) => leaf(0.033, 0.025)(x - cx, z - cz - 0.005), [cx - 0.05, cz - 0.04, cx + 0.05, cz + 0.05], c, 0.004); paste(i ? any(oval(cx, cz + 0.004, 0.014, 0.014)) : poly([[cx - 0.026, cz - 0.016], [cx - 0.006, cz + 0.014], [cx + 0.006, cz], [cx + 0.014, cz + 0.008], [cx + 0.026, cz - 0.016]]), [cx - 0.04, cz - 0.03, cx + 0.04, cz + 0.03], i ? C.star : C.mint, 0.006); };
  photo(-0.130, 0.045, C.ice, 0); photo(-0.065, -0.045, rgb(181, 163, 226), 1); paste(heart(-0.150, -0.045, 0.024), [-0.19, -0.08, -0.11, -0.01], C.pink, 0.003); paste(star5(0.055, 0.060, 0.026, 0.2), [0.02, 0.02, 0.09, 0.10], C.star, 0.003); paste(any(...[0.010, -0.012, -0.034].map((v) => line([[0.040, v], [0.110, v + 0.003]], 0.0042, 0.2))), [0.02, -0.05, 0.13, 0.03], C.greyLow, 0.003); paste(star5(0.155, -0.060, 0.020, 0.4), [0.12, -0.10, 0.19, -0.03], C.mint, 0.003);
  add(surface((x, y, z) => max(heart(0, 0, 0.032)(x, z), abs(y) - 0.004) - 0.004, [-0.05, -0.02, -0.05], [0.05, 0.02, 0.04], 0.0060), C.pink, 'sticker');

  // --- knitting
  const wool = (x, z) => (sin((z - 0.05 * sin(60 * x) ** 2 * 0.2) * 120) > 0.55 ? C.stripe : C.blue), piece = (x, y, z) => box(x, y, z, [0, -0.292 - 0.02 * cos(12 * x), 0.392], [0.064, 0.006, 0.062], 0.007) + 0.0022 * sin(120 * x) * sin(90 * z);
  add(surface(piece, [-0.10, -0.35, 0.30], [0.10, -0.25, 0.48], 0.0062), (x, y, z) => wool(x, z), 'knit');
  for (const s of [1, -1]) { add(tube([[s * 0.150, -0.275, 0.420], [-s * 0.120, -0.318, 0.530]], 0.0068, 0.0052, 7), C.clog, 'knit'); add(surface((x, y, z) => hypot(x - s * 0.150, y + 0.275, z - 0.420) - 0.013, [s * 0.15 - 0.03, -0.31, 0.39], [s * 0.15 + 0.03, -0.24, 0.45], 0.006), C.pink, 'knit'); }
  const ball = [0.340, -0.300, 0.075]; add(surface((x, y, z) => hypot(x - ball[0], y - ball[1], z - ball[2]) - 0.072 - 0.0035 * sin(70 * (x + z)) * sin(50 * (y - x)), ball.map((v) => v - 0.10), ball.map((v) => v + 0.10), 0.0080), (x, y, z) => blend(C.blue, C.blueLow, soft(sin(85 * (x + z - y * 0.5)), 0.1, 0.8)), 'yarn');
  add(tube(curve(24, (t) => [lerp(ball[0] - 0.05, 0.06, t) + 0.03 * sin(9 * t), lerp(-0.36, -0.30, t), 0.012 + 0.34 * t ** 3]), 0.0070, 0.0070, 6), C.blue, 'yarn');

  // --- the bug: harmless and friendly, but still a bug
  const shellC = rgb(196, 112, 58), head = rgb(118, 78, 60), body = (x, y, z) => -smin(-ell(x, y, z, 0, 0.030, 0.022, 0.072, 0.094, 0.062), -(0.012 - z), 0.008), face = (x, y, z) => ell(x, y, z, 0, -0.068, 0.036, 0.044, 0.036, 0.031);
  add(surface(body, [-0.09, -0.08, -0.01], [0.09, 0.14, 0.11], 0.0065), (x, y, z) => (abs(x) < 0.0045 || y < -0.022 ? head : blend(shellC, C.white, 0.4 * soft(0.020 - hypot(x + 0.026, y - 0.01), 0, 0.012))), 'bug'); add(surface(face, [-0.07, -0.13, -0.01], [0.07, 0, 0.10], 0.0062), head, 'bug');
  add(decal(mirror(oval(0.018, 0.044, 0.0100, 0.0110)), [-0.04, 0.02, 0.04, 0.07], 0.0026, 0.006, face), C.white, 'bug'); add(decal(mirror(oval(0.017, 0.043, 0.0058, 0.0070)), [-0.04, 0.03, 0.04, 0.07], 0.0020, 0.010, face), C.dark, 'bug'); add(decal(line([[-0.008, 0.028], [0, 0.024], [0.008, 0.028]], 0.0020, 0), [-0.02, 0.01, 0.02, 0.04], 0.0018, 0.006, face), C.dark, 'bug');
  for (const s of [1, -1]) { add(tube(curve(6, (t) => [s * (0.014 + 0.040 * t), -0.080 - 0.050 * t, 0.060 + 0.034 * sin(PI * t * 0.8)]), 0.0042, 0.0050, 6), head, 'bug'); for (const y of [-0.025, 0.030, 0.080]) add(tube([[s * 0.055, y, 0.020], [s * 0.092, y + 0.4 * (y - 0.02), 0.028], [s * 0.118, y + 0.6 * (y - 0.02), 0.003]], 0.0055, 0.0040, 6), head, 'bug'); }

  // --- magic
  const sparks = [[C.star, 1], [C.ice, 0.85], [C.star, 0.7], [C.ice, 1.05]];
  sparks.forEach(([c, k], i) => { const b = 'spark' + (i + 1); add(spark(0, 0, 0, 0.078 * k), c, b); add(spark(0.085, 0.02, -0.050, 0.030 * k), blend(c, C.white, 0.5), b); add(spark(-0.070, -0.02, 0.062, 0.026 * k), i % 2 ? C.star : C.ice, b); });
  for (let i = 0; i < 5; i++) { const a = i * 2 * PI / 5, z = 0.35 + 0.15 * ((i * 2) % 5), q = (u, v) => { const L = 0.062 * u, W = 0.017 * v; return [cos(a) * 0.36 + W * -sin(a) + L * 0.4 * cos(a), sin(a) * 0.36 + W * cos(a) + L * 0.4 * sin(a), z + L]; }; add({ V: [q(-1.2, 0), q(-0.4, 1), q(0.6, 0.9), q(1.15, 0.1), q(0.6, -0.9), q(-0.4, -1)], T: [0, 1, 5, 1, 2, 5, 2, 4, 5, 2, 3, 4] }, C.raven, 'feathers'); }

  // --- the raven
  const plump = (x, y, z) => smin(ell(x, y, z, 0, 0.010, 0.290, 0.190, 0.180, 0.190), ell(x, y, z, 0, -0.012, 0.490, 0.160, 0.150, 0.140), 0.08), dark = (x, y, z) => blend(C.raven, C.ravenLow, 0.55 * soft(sin(40 * x) * sin(40 * z + 8 * abs(x)), 0.5, 0.9) * soft(0.36 - z, 0, 0.05) + 0.5 * soft(0.20 - z, 0, 0.08));
  const nod = (x, y, z) => { const t = soft(z, 0.36, 0.46); return [['birdhead', t], ['bird', 1 - t]]; };
  add(surface(plump, [-0.22, -0.20, 0.08], [0.22, 0.22, 0.66], 0.0105), dark, nod);
  const P = (shape, b, c, lift, step = 0.0032) => add(decal(shape, b, step, lift, plump), c, 'birdhead');
  P(mirror(oval(0.074, 0.516, 0.0260, 0.0300)), [-0.12, 0.47, 0.12, 0.56], rgb(28, 24, 34), 0.006); P(any(...[1, -1].flatMap((s) => [oval(s * 0.074 + 0.009, 0.528, 0.0090, 0.0100), oval(s * 0.074 - 0.009, 0.503, 0.0045, 0.0045)])), [-0.12, 0.48, 0.12, 0.55], C.white, 0.0095, 0.0026); P(mirror(oval(0.112, 0.470, 0.0200, 0.0110)), [-0.15, 0.45, 0.15, 0.49], rgb(164, 112, 134), 0.005);
  add(surface((x, y, z) => { const t = clamp((-0.12 - y) / 0.13, 0, 1); return max(hypot(x * 0.95, (z - 0.500 + 0.05 * t * t) * 1.25) - lerp(0.044, 0.006, t), -0.250 - y, y + 0.10); }, [-0.07, -0.27, 0.42], [0.07, -0.08, 0.56], 0.0068), C.beak, 'birdhead'); add(surface((x, y, z) => { const t = clamp((-0.12 - y) / 0.08, 0, 1); return max(hypot(x, (z - 0.452 + 0.02 * t) * 1.7) - lerp(0.032, 0.008, t), -0.205 - y, y + 0.10); }, [-0.05, -0.22, 0.41], [0.05, -0.08, 0.49], 0.0060), rgb(224, 116, 104), 'birdhead');
  const feather = (list, thick) => (x, y, z) => { let d = 9; for (const [a, b, r0, r1] of list) d = min(d, capsule(x, y * thick, z, [a[0], a[1] * thick, a[2]], [b[0], b[1] * thick, b[2]], r0, r1)); return d; };
  for (const s of [1, -1]) {
    const k = s > 0 ? 'L' : 'R', list = [[[0.14, 0.01, 0.390], [0.33, 0.01, 0.440], 0.044, 0.038], ...[[0.560, 0.480], [0.565, 0.420], [0.535, 0.360], [0.475, 0.310], [0.400, 0.280], [0.320, 0.270]].map(([x, z], i) => [[0.32 - 0.030 * i, 0.012 + 0.003 * i, 0.425 - 0.010 * i], [x, 0.014 + 0.004 * i, z], 0.034, 0.022])], w = feather(list, 1.7);
    add(surface((x, y, z) => w(s * x, y, z), [s > 0 ? 0.08 : -0.62, -0.05, 0.22], [s > 0 ? 0.62 : -0.08, 0.08, 0.53], 0.0092), (x, y, z) => { const i = s * x; return blend(C.raven, C.ravenLow, 0.9 * soft(0.425 - 0.10 * (i - 0.3) - z, 0, 0.02) * (sin(60 * (z + 0.35 * i)) > 0 ? 1 : 0.55)); }, 'wing.' + k);
    const claw = (x, y, z) => { const X = s * x; let d = capsule(X, y, z, [0.070, 0.0, 0.140], [0.078, -0.005, 0.022], 0.017, 0.015); for (const [a, b] of [[-0.030, -0.066], [0, -0.080], [0.030, -0.066], [0, 0.050]]) d = smin(d, capsule(X, y, z, [0.078, -0.005, 0.018], [0.078 + a, b, 0.012], 0.0125, 0.009), 0.008); return d; };
    add(surface(claw, [s > 0 ? 0.02 : -0.14, -0.12, -0.01], [s > 0 ? 0.14 : -0.02, 0.08, 0.17], 0.0070), C.beak, 'claw.' + k);
  }
  const fan = feather([[-0.10, 0.150], [0, 0.175], [0.10, 0.150]].map(([x, z]) => [[x * 0.4, 0.14, 0.235], [x, 0.395, z], 0.034, 0.028]), 1); add(surface((x, y, z) => fan(x, y, z) * 0.9 + 0.012 * 0, [-0.16, 0.08, 0.10], [0.16, 0.45, 0.30], 0.0100), (x, y, z) => blend(C.raven, C.ravenLow, 0.8 * soft(sin(58 * x), 0, 0.8)), 'bird');
  const band = (q) => { const f = q - Math.floor(q); return (f > 0.30 && f < 0.44) || (f > 0.58 && f < 0.72); };
  add(surface((x, y, z) => hypot(hypot(x, y * 1.06) - 0.152, (z - 0.392) * 0.9) - 0.036, [-0.21, -0.21, 0.33], [0.21, 0.21, 0.46], 0.0080), (x, y, z) => (band(atan2(x, -y) * 1.6 + 9) ? C.stripe : C.blue), 'bird'); add(surface((x, y, z) => box(x, y, z, [-0.085, -0.196 + 0.10 * (0.30 - z) * 0.5, 0.300], [0.026, 0.005, 0.080], 0.007), [-0.14, -0.25, 0.19], [-0.03, -0.15, 0.41], 0.0066), (x, y, z) => (z < 0.232 ? C.blueLow : band((z - 0.21) * 13) ? C.stripe : C.blue), 'bird');
  hatOn((m, c) => add(moved(m, (x, y, z) => [x * 0.66, y * 0.66 - 0.005, (z - 0.978) * 0.66 + 0.600]), typeof c === 'function' ? (x, y, z) => c(x / 0.66, (y + 0.005) / 0.66, (z - 0.600) / 0.66 + 0.978) : c, 'birdhead'), C.cloth, C.clothLow, C.lining, C.blue, C.blueLow);
}
