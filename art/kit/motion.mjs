// Helpers for movements. A pose is a plain object of numbers, lists of numbers and names; these blend and time them.
const { sin, PI, abs, min, max } = Math;
export const TAU = 2 * PI;
export const add = (a, b) => { const o = { ...a }; for (const k in b) o[k] = Array.isArray(b[k]) ? a[k].map((v, i) => v + (b[k][i] || 0)) : typeof b[k] === 'string' ? b[k] : a[k] + b[k]; return o; };
export const mix = (a, b, t) => { const o = {}; for (const k in a) o[k] = Array.isArray(a[k]) ? a[k].map((v, i) => v + ((b[k][i] || 0) - v) * t) : typeof a[k] === 'string' ? (t < 0.5 ? a[k] : b[k]) : a[k] + (b[k] - a[k]) * t; return o; };
export const clamp = (t) => min(1, max(0, t)), ease = (t) => { t = clamp(t); return t * t * (3 - 2 * t); }, out = (t) => 1 - (1 - clamp(t)) ** 3, quick = (t) => clamp(t) ** 2;
export const bump = (t, a, b) => sin(PI * clamp((t - a) / (b - a)));
export const keys = (t, ...k) => { for (let i = 1; i < k.length; i++) if (t <= k[i][0]) return mix(k[i - 1][1], k[i][1], (k[i][2] || ease)((t - k[i - 1][0]) / (k[i][0] - k[i - 1][0]))); return k[k.length - 1][1]; };
export const blink = (t, ...at) => min(1, ...at.map((a) => max(0.05, abs(t - a) / 0.035)));
