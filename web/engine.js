// High-FPS WebGL2 port of The Thing Cursor's CAT3 3D sticker renderer (matches desktop Live.cs quality).
(function (global) {
  'use strict';

  const VERT_STRIDE = 13;
  const SIDE = 1.5, UP = 1.62, DOWN = 0.78;
  const WRAP = (a) => {
    let r = (a + Math.PI) % (2 * Math.PI);
    return (r < 0 ? r + 2 * Math.PI : r) - Math.PI;
  };

  function springStep(state, target, speed, dt) {
    const f = 1 + 2 * dt * speed;
    const oo = speed * speed;
    const hoo = dt * oo;
    const d = f + dt * hoo;
    state.v = (state.v + hoo * (target - state.x)) / d;
    state.x += dt * state.v;
  }

  async function inflateRaw(buffer) {
    const ds = new DecompressionStream('deflate-raw');
    const stream = new Blob([buffer]).stream().pipeThrough(ds);
    return new Response(stream).arrayBuffer();
  }

  class CatBody {
    constructor(buf, id, inkRim) {
      this.id = id;
      this.inkRim = !!inkRim;
      const u8 = new Uint8Array(buf);
      const dv = new DataView(buf);
      const dec = new TextDecoder();
      let off = 0;

      if (dec.decode(u8.subarray(0, 4)) !== 'CAT3') throw new Error('Invalid CAT3: ' + id);
      off += 4;

      const nb = dv.getInt32(off, true); off += 4;
      const nv = dv.getInt32(off, true); off += 4;
      const nt = dv.getInt32(off, true); off += 4;

      this.bones = new Array(nb);
      this.inverse = new Float32Array(nb * 12);
      for (let b = 0; b < nb; b++) {
        const len = u8[off++];
        this.bones[b] = dec.decode(u8.subarray(off, off + len));
        off += len;
        for (let k = 0; k < 12; k++) {
          this.inverse[b * 12 + k] = dv.getFloat32(off, true);
          off += 4;
        }
      }

      const vCount = nv * VERT_STRIDE;
      this.verts = new Float32Array(vCount);
      for (let i = 0; i < vCount; i++) {
        this.verts[i] = dv.getFloat32(off, true);
        off += 4;
      }

      this.boneOf = new Uint8Array(u8.slice(off, off + nv * 4));
      off += nv * 4;

      this.tris = new Uint32Array(nt);
      for (let i = 0; i < nt; i++) {
        this.tris[i] = dv.getUint32(off, true);
        off += 4;
      }

      const nClips = dv.getInt32(off, true); off += 4;
      this.clips = Object.create(null);
      for (let n = 0; n < nClips; n++) {
        const len = u8[off++];
        const name = dec.decode(u8.subarray(off, off + len)); off += len;
        const count = dv.getInt32(off, true); off += 4;
        const loop = u8[off++] !== 0;
        const seconds = dv.getFloat32(off, true); off += 4;
        const frames = dv.getUint16(off, true); off += 2;
        const fps = u8[off++];
        const dLen = count * nb * 10;
        const data = new Float32Array(dLen);
        for (let i = 0; i < dLen; i++) {
          data[i] = dv.getFloat32(off, true);
          off += 4;
        }
        this.clips[name] = { name, count, loop, seconds, frames, fps, data };
      }

      // The wardrobe (Ciko, Iora and Rera): choices that wait behind the movements. See art/kit/look.mjs and src/Look.cs.
      this.look = null;
      if (off + 4 <= u8.length && dec.decode(u8.subarray(off, off + 4)) === 'LOOK') {
        off += 4;
        const i32 = () => { off += 4; return dv.getInt32(off - 4, true); };
        const text = () => { const n = u8[off++]; off += n; return dec.decode(u8.subarray(off - n, off)); };
        const vec = () => [0, 0, 0].map(() => { off += 4; return dv.getFloat32(off - 4, true); });
        const l = { later: new Uint32Array(i32()), zones: [], defaults: {}, parts: [] };
        for (let i = 0; i < l.later.length; i++) l.later[i] = i32();
        for (let n = i32(); n > 0; n--) l.zones.push({ name: text(), rgb: [u8[off++], u8[off++], u8[off++]] });
        l.zoneOf = u8.slice(off, off + nv); off += nv;
        for (let n = i32(); n > 0; n--) { const slot = text(); l.defaults[slot] = text(); }
        for (let n = i32(); n > 0; n--) l.parts.push({ slot: text(), option: text(), flags: u8[off++], follow: u8[off++], twin: u8[off++] !== 0, at: vec(), eye: vec(), first: i32(), count: i32(), start: i32(), tris: i32() });
        this.look = l;
      }

      this.poseSize = nb * 10;
      this.head = this.bones.indexOf('head');
      this.sets = Object.create(null);
      this._makeSet('head', ['head', 'ear.', 'eyes', 'pupils', 'mouth']);
      this._makeSet('neck', ['neck', 'head', 'ear.', 'eyes', 'pupils', 'mouth']);
      for (let i = 1; i <= 6; i++) {
        if (this.bones.indexOf('tail' + i) < 0) continue;
        const list = [];
        for (let k = i; k <= 6; k++) list.push('tail' + k);
        this._makeSet('tail' + i, list);
      }
      this.faceBone = this.bones.map(
        (n) => n.startsWith('eye') || n.startsWith('pup') || n.startsWith('mouth')
      );
    }

    _makeSet(name, starts) {
      if (this.bones.indexOf(name) < 0) return;
      const list = [];
      for (let b = 0; b < this.bones.length; b++) {
        for (let s = 0; s < starts.length; s++) {
          if (this.bones[b].startsWith(starts[s])) { list.push(b); break; }
        }
      }
      if (list.length > 0) this.sets[name] = list;
    }

    sample(clipName, t, pose) {
      const c = this.clips[clipName] || this.clips.idle;
      const n = this.poseSize;
      let f, a, b;
      if (c.loop) {
        t -= Math.floor(t);
        f = t * c.count;
        a = Math.floor(f) % c.count;
        b = (a + 1) % c.count;
      } else {
        f = Math.max(0, Math.min(1, t)) * (c.count - 1);
        a = Math.floor(f);
        b = Math.min(a + 1, c.count - 1);
      }
      pose.set(c.data.subarray(a * n, (a + 1) * n));
      this.mix(pose, c.data, b * n, f - Math.floor(f));
    }

    mix(pose, to, at, k) {
      if (k <= 0) return;
      for (let o = 0; o < pose.length; o += 10) {
        const q = at + o;
        const gone = pose[o + 7] === 0, none = to[q + 7] === 0;
        if (gone || none) { // a thing that is away (size 0) has no place of its own: it comes and goes where it is seen
          if (gone) for (let i = 0; i < 7; i++) pose[o + i] = to[q + i];
          if (k >= 0.5) for (let i = 7; i < 10; i++) pose[o + i] = to[q + i];
          continue;
        }
        const swap = (pose[o + 7] < 0.3) !== (to[q + 7] < 0.3);
        for (let i = 0; i < 3; i++) {
          pose[o + i] += (to[q + i] - pose[o + i]) * k;
          if (swap) {
            if (k >= 0.5) pose[o + 7 + i] = to[q + 7 + i];
          } else {
            pose[o + 7 + i] += (to[q + 7 + i] - pose[o + 7 + i]) * k;
          }
        }
        let dot = 0;
        for (let i = 3; i < 7; i++) dot += pose[o + i] * to[q + i];
        const s = dot < 0 ? -k : k;
        let len = 0;
        for (let i = 3; i < 7; i++) {
          pose[o + i] = pose[o + i] * (1 - k) + to[q + i] * s;
          len += pose[o + i] * pose[o + i];
        }
        len = 1 / Math.sqrt(Math.max(len, 1e-9));
        for (let i = 3; i < 7; i++) pose[o + i] *= len;
      }
    }

    turn(pose, set, angle, ax, ay, az) {
      const bones = this.sets[set];
      if (!bones) return;
      const j = this.bones.indexOf(set) * 10;
      const px = pose[j], py = pose[j + 1], pz = pose[j + 2];
      const c = Math.cos(angle * 0.5), s = Math.sin(angle * 0.5);
      const x = ax * s, y = ay * s, z = az * s;
      for (let idx = 0; idx < bones.length; idx++) {
        const o = bones[idx] * 10;
        const vx = pose[o] - px, vy = pose[o + 1] - py, vz = pose[o + 2] - pz;
        const tx = 2 * (y * vz - z * vy), ty = 2 * (z * vx - x * vz), tz = 2 * (x * vy - y * vx);
        pose[o] = px + vx + c * tx + y * tz - z * ty;
        pose[o + 1] = py + vy + c * ty + z * tx - x * tz;
        pose[o + 2] = pz + vz + c * tz + x * ty - y * tx;
        const X = pose[o + 3], Y = pose[o + 4], Z = pose[o + 5], W = pose[o + 6];
        pose[o + 3] = c * X + x * W + y * Z - z * Y;
        pose[o + 4] = c * Y - x * Z + y * W + z * X;
        pose[o + 5] = c * Z + x * Y - y * X + z * W;
        pose[o + 6] = c * W - x * X - y * Y - z * Z;
      }
    }

    skin(pose, rows) {
      const inv = this.inverse;
      const nb = this.bones.length;
      for (let b = 0; b < nb; b++) {
        const o = b * 10, v = b * 12;
        const x = pose[o + 3], y = pose[o + 4], z = pose[o + 5], w = pose[o + 6];
        const sx = pose[o + 7], sy = pose[o + 8], sz = pose[o + 9];
        const m00 = (1 - 2 * (y * y + z * z)) * sx, m01 = 2 * (x * y - z * w) * sy, m02 = 2 * (x * z + y * w) * sz;
        const m10 = 2 * (x * y + z * w) * sx, m11 = (1 - 2 * (x * x + z * z)) * sy, m12 = 2 * (y * z - x * w) * sz;
        const m20 = 2 * (x * z - y * w) * sx, m21 = 2 * (y * z + x * w) * sy, m22 = (1 - 2 * (x * x + y * y)) * sz;
        for (let k = 0; k < 4; k++) {
          const i0 = inv[v + k], i1 = inv[v + 4 + k], i2 = inv[v + 8 + k];
          rows[v + k] = m00 * i0 + m01 * i1 + m02 * i2 + (k === 3 ? pose[o] : 0);
          rows[v + 4 + k] = m10 * i0 + m11 * i1 + m12 * i2 + (k === 3 ? pose[o + 1] : 0);
          rows[v + 8 + k] = m20 * i0 + m21 * i1 + m22 * i2 + (k === 3 ? pose[o + 2] : 0);
        }
      }
    }
  }

  /** Dresses a body. look: { pick: {slot: option}, size: {slot: 1}, colour: {zone: 0xRRGGBB} }; anything left out stays as it is. */
  function dress(body, look) {
    const l = body.look, pick = look.pick || {}, size = look.size || {}, colour = look.colour || {};
    if (!l) return { verts: body.verts, tris: body.tris };
    const verts = body.verts.slice(), all = body.tris.length;
    const has = (slot) => l.parts.some((p) => p.slot === slot && p.option === pick[slot]);
    const shown = l.parts.filter((p) => p.option === '*' || p.option === (has(p.slot) ? pick[p.slot] : l.defaults[p.slot]));
    const hood = shown.some((p) => p.flags & 1), on = shown.filter((p) => !(p.flags & (hood ? 2 : 4)));
    let fixed = all; for (const p of l.parts) if (p.start < all) fixed = Math.min(fixed, p.start);
    const tris = [body.tris.subarray(0, fixed)];
    for (const p of on) {
      tris.push(p.start < all ? body.tris.subarray(p.start, p.start + p.tris) : l.later.subarray(p.start - all, p.start - all + p.tris));
      const s = size[p.slot] || 1, e = p.follow ? size.eye || 1 : 1;
      if (s === 1 && e === 1) continue;
      for (let i = p.first; i < p.first + p.count; i++) for (let k = 0, o = i * VERT_STRIDE, m = p.twin && verts[o] < 0 ? -1 : 1; k < 3; k++) {
        const at = k ? p.at[k] : p.at[k] * m, eye = k ? p.eye[k] : p.eye[k] * m, v = at + (verts[o + k] - at) * s;
        verts[o + k] = p.follow === 1 ? eye + (v - eye) * e : p.follow === 2 ? v + (at - eye) * (e - 1) * 0.5 : v;
      }
    }
    l.zones.forEach((z, n) => {
      if (colour[z.name] === undefined) return;
      const c = [16, 8, 0].map((b) => (colour[z.name] >> b & 255) / 255), d = z.rgb.map((v) => v / 255);
      for (let i = 0; i < l.zoneOf.length; i++) if (l.zoneOf[i] === n) {
        const o = i * VERT_STRIDE, own = verts[o + 8] === 56;
        for (let k = 0; k < 3; k++) { const v = own ? verts[o + 3 + k] : d[k]; verts[o + 3 + k] = v <= d[k] ? c[k] * v / Math.max(d[k], 1e-4) : c[k] + (v - d[k]) / (1 - d[k]) * (1 - c[k]); }
        verts[o + 6] = 0; verts[o + 7] = 0; verts[o + 8] = 56;
      }
    });
    const flat = new Uint32Array(tris.reduce((n, t) => n + t.length, 0)); let at = 0; for (const t of tris) { flat.set(t, at); at += t.length; }
    return { verts, tris: flat };
  }

  class CatMotion {
    constructor(body) { this.use(body); }
    use(body) {
      this.body = body;
      this.pose = new Float32Array(body.poseSize);
      this.prev = new Float32Array(body.poseSize);
      this.clip = 'idle';
      this.blend = 1;
      this.blendDur = 0.22;
      this.head = { x: 0, v: 0 };
      this.tail = { x: 0, v: 0 };
      body.sample('idle', 0, this.pose);
    }
    step(dt, clipName, frameT, angle, spin, lookTo) {
      const b = this.body;
      const c = b.clips[clipName] || b.clips.idle;
      if (c.name !== this.clip) {
        this.prev.set(this.pose);
        this.clip = c.name;
        this.blend = 0;
        this.blendDur = (c.name === 'slash' || c.name === 'tap_l') ? 0.10 : (c.name === 'run' || c.name === 'walk') ? 0.18 : 0.24;
      }
      const part = c.frames > 1 ? frameT / (c.loop ? c.frames : c.frames - 1) : 0;
      b.sample(c.name, part, this.pose);
      if (this.blend < 1) {
        this.blend = Math.min(1, this.blend + dt / this.blendDur);
        const s = this.blend * this.blend * (3 - 2 * this.blend);
        b.mix(this.pose, this.prev, 0, 1 - s);
      }
      const aimHead = Math.max(-0.48, Math.min(0.48, (lookTo || 0) - spin * 0.055));
      springStep(this.head, aimHead, 10, dt);
      springStep(this.tail, Math.max(-0.55, Math.min(0.55, -spin * 0.11)), 8, dt);
      if (Math.abs(this.head.x) > 0.002 && c.name !== 'sleep' && c.name !== 'hipdance') {
        b.turn(this.pose, 'head', this.head.x, 0, 0, 1);
      }
      if (Math.abs(this.tail.x) > 0.002 && b.sets.tail1) {
        b.turn(this.pose, 'tail1', this.tail.x * 0.55, 0, 0, 1);
      }
    }
  }

  // GLSL ES 3.00 Shaders (full subpixel-AA MixF matching desktop Live.cs!)
  const ROWS = `#version 300 es
precision highp float;
precision highp int;
uniform vec4 bone[192];
uniform vec2 turn;
const float S=0.4539905, C=0.8910065;
layout(location=0) in vec3 p;
layout(location=1) in vec4 f0;
layout(location=2) in vec2 f1;
layout(location=3) in vec4 w;
layout(location=4) in uvec4 b;
vec3 posed(vec3 point){
  vec4 q=vec4(point,1.0), r0=vec4(0.0), r1=vec4(0.0), r2=vec4(0.0);
  for(int i=0;i<4;i++){
    int k=int(b[i])*3;
    r0+=bone[k]*w[i]; r1+=bone[k+1]*w[i]; r2+=bone[k+2]*w[i];
  }
  vec3 v=vec3(dot(r0,q), dot(r1,q), dot(r2,q));
  return vec3(v.x*turn.x-v.y*turn.y, v.x*turn.y+v.y*turn.x, v.z);
}
vec3 posed(){ return posed(p); }
uniform vec2 shift;
vec4 place(vec3 v){
  return vec4((v.x+shift.x)/1.5, (v.y*S+v.z*C+shift.y+0.78)/1.2-1.0, (v.y*C-v.z*S)*0.2, 1.0);
}
`;

  const CAT_VS = ROWS + `
uniform int dark;
out vec4 a0; out vec2 a1; out float far;
void main(){
  vec3 v=posed(); a0=f0; a1=f1;
  if(f1.y==47.0) a0.xyz=p;
  if(f1.y==48.0){ vec3 n=normalize(posed(p+f0.xyz)-v); a0.x=abs(n.y*C-n.z*S); }
  if(dark==1) a0.xy=p.xz;
  if(f1.y==38.0){
    float t=(p.z-0.192)/0.90;
    vec2 r=p.xy-vec2(0.19*t, 0.218+0.34*sin(t*1.75));
    vec3 N=vec3(r.x, 1.47*r.y, 0.37*(t-0.57)-dot(r*vec2(1.0,1.47), vec2(0.21, 0.66*cos(t*1.75))));
    vec3 d=normalize(posed(p+N)-v);
    a0=vec4(p.x, d.y*C-d.z*S, p.z, p.y);
  }
  far=v.y*C-v.z*S;
  gl_Position=place(v);
}`;

  const PAINT_CORE = `
in vec4 a0; in vec2 a1; in float far;
layout(location=0) out vec4 o;
layout(location=1) out vec4 zOut;
uniform vec3 base, mark, mark2, eye;
uniform int pattern, dark, bib, shading;
float L(vec3 c){ return dot(c, vec3(0.3, 0.59, 0.11)); }
float on(float v){ return smoothstep(-0.002, 0.002, v); }
vec4 encFar(float f){
  float d01 = clamp((f + 3.0) / 6.0, 0.0, 0.9999);
  float hi = floor(d01 * 255.0) / 255.0;
  float lo = fract(d01 * 255.0);
  return vec4(hi, lo, 0.0, 1.0);
}
void main(){
  int m=int(a1.y+0.5); vec3 c=base;
  if(m==0){
    if(pattern==1) c=mix(c,mark,on(a0.x));
    else if(pattern==3) c=mix(c,mark,on(a0.w));
    else if(pattern==2){ c=mix(c,mark,on(a0.y)); c=mix(c,mark2,on(a0.z)); }
    if(bib==1) c=mix(c, vec3(1.0,0.984,0.957), on(a1.x));
  }
  else if(m==1) c=eye;
  else if(m==2) c=vec3(0.043,0.039,0.043);
  else if(m==3) c=vec3(0.878,0.282,0.306);
  else if(m==4) c=L(base)<0.3?eye:L(base)<0.4?base+0.353:vec3(0.169,0.114,0.086);
  else if(m==5) c=vec3(1.0);
  else if(m==6) c=vec3(0.215,0.135,0.095);
  else if(m==7) c=vec3(0.985,0.785,0.815);
  else if(m==8) c=vec3(0.975,0.705,0.750);
  else if(m==9) c=vec3(0.715,0.905,0.992);
  else if(m==10) c=vec3(0.395,0.695,0.235);
  else if(m==11) c=vec3(0.165,0.345,0.105);
  else if(m==12) c=vec3(0.765,0.895,0.675);
  else if(m==13) c=vec3(0.880,0.295,0.545);
  else if(m==14) c=vec3(0.968,0.605,0.755);
  else if(m==15) c=vec3(0.960,0.525,0.655);
  else if(m==16) c=vec3(0.585,0.215,0.325);
  else if(m==17) c=vec3(0.860,0.855,0.850);
  else if(m==18) c=vec3(0.145,0.675,0.475);
  else if(m==19) c=vec3(0.895,0.485,0.255);
  else if(m==24) c=vec3(57.0,153.0,71.0)/255.0;
  else if(m==25) c=vec3(33.0,93.0,56.0)/255.0;
  else if(m==26) c=vec3(247.0,206.0,104.0)/255.0;
  else if(m==27) c=vec3(164.0,81.0,43.0)/255.0;
  else if(m==28) c=vec3(255.0,190.0,56.0)/255.0;
  else if(m==29) c=vec3(198.0,227.0,244.0)/255.0;
  else if(m==30) c=vec3(65.0,72.0,147.0)/255.0;
  else if(m==31) c=vec3(237.0,73.0,61.0)/255.0;
  else if(m==32) c=vec3(104.0,48.0,25.0)/255.0;
  else if(m==33) c=vec3(0.114,0.094,0.125);
  else if(m==34) c=vec3(0.855,0.12,0.177);
  else if(m==35) c=vec3(1.0,0.843,0.34);
  else if(m==36) c=vec3(0.47,0.122,0.15);
  else if(m==37) c=vec3(1.0,0.625,0.485);
  else if(m==41) c=vec3(23.0,18.0,22.0)/255.0;
  else if(m==42) c=vec3(220.0,22.0,59.0)/255.0;
  else if(m==43) c=vec3(125.0,66.0,33.0)/255.0;
  else if(m==44) c=vec3(255.0,234.0,73.0)/255.0;
  else if(m==46) c=vec3(0.51,0.86,0.91);
  else if(m==49) c=vec3(241.0,178.0,199.0)/255.0;
  else if(m==50) c=vec3(243.0,196.0,200.0)/255.0;
  else if(m==51) c=vec3(207.0,76.0,86.0)/255.0;
  else if(m==52) c=vec3(92.0,30.0,42.0)/255.0;
  else if(m==53) c=vec3(233.0,132.0,144.0)/255.0;
  else if(m==54) c=vec3(222.0,142.0,158.0)/255.0;
  else if(m==55) c=vec3(0.2,0.17,0.21);
  else if(m==56) c=a0.xyz;                 // the corner brings its own colour
  else if(m==48) c=mix(vec3(0.19,0.10,0.07), base, smoothstep(0.42,0.61,a0.x));
  else if(m==47){
    float zz=a0.z-0.045*a0.y;
    float stripe=min(abs(zz-0.26), abs(zz-0.346));
    if(a0.z+0.48*abs(a0.x)>1.092) c=vec3(0.085,0.07,0.08);
    else if(a0.y>-0.025 && stripe<0.029*smoothstep(-0.025,0.22,a0.y)) c=vec3(0.46,0.24,0.12);
  }
  else if(m==38){
    c=vec3(180.0,221.0,250.0)/255.0;
    float band=9.0*a0.z+1.3*a0.x+0.15*sin(16.0*a0.x)+0.8*a0.w;
    float line=abs(fract(band)-0.5);
    vec2 dir=vec2(dFdx(band), dFdy(band));
    vec2 dp=vec2(dFdx(far), dFdy(far));
    float aligned=abs(dot(dir,dp))/max(length(dir)*length(dp), 1e-10);
    if(line<0.13*(1.0-smoothstep(0.17,0.52,abs(a0.y)))*(1.0-smoothstep(0.66,0.96,aligned))) c=vec3(0.22,0.13,0.14);
  }
  else if(m==39) c=vec3(207.0,234.0,248.0)/255.0;
  else if(m==40) c=vec3(57.0,33.0,39.0)/255.0;
  else if(m==20) c=vec3(0.285,0.245,0.230);
  else if(m==21) c=vec3(0.945,0.515,0.465);
  else c=vec3(0.365,0.155,0.205);
  if(dark==1){
    vec2 iris=vec2(abs(a0.x)-0.129, a0.y-0.614);
    if(m==26) c=vec3(0.43,0.47,0.50);
    else if(m==5 && a0.y>0.70) c=vec3(0.56,0.59,0.61);
    else if(m==5 || m==6) c=length(iris)<0.024?eye:vec3(0.027,0.031,0.043);
    else if(m==7 || m==25 || m==32) c=vec3(0.22,0.255,0.27);
    else if(m==29 || m==28) c=vec3(0.44,0.51,0.54);
    else if(m==27 || m==30) c=vec3(0.255,0.29,0.305);
    else if(m==31) c=vec3(0.61,0.18,0.25);
    else c=base;
  }
  if(shading==1 && m!=38 && pattern==0 && a0.w>0.5) c=clamp(c*(1.0+a0.x)+max(a0.x,0.0)*0.25, 0.0, 1.0);
`;

  const CAT_FS = `#version 300 es
precision highp float;
precision highp int;
` + PAINT_CORE + `
  o = vec4(c, m==55 ? 0.6 : 1.0);
  zOut = encFar(far);
}`;

  function buildShinShaders(body) {
    const ids = `const int skull=${body.head}, rest=${body.bones.indexOf('headRest')}, lip=${body.bones.indexOf('mouthO')};`;
    const vs = ROWS + ids + `
out vec4 a0; out vec2 a1; out float far;
out vec2 lipUV; flat out float blushFade; flat out int part;
vec3 rotateView(vec3 v){ return vec3(v.x*turn.x-v.y*turn.y, v.x*turn.y+v.y*turn.x, v.z); }
void main(){
  vec3 v=posed(); a0=f0; a1=f1; far=v.y*C-v.z*S; gl_Position=place(v);
  int id=int(b.x);
  part = id==lip ? 2 : ((id==skull || id==rest) && f1.y==0.0 ? 1 : 0);
  lipUV=vec2(2.0); blushFade=0.0;
  if(part!=1 && f1.y!=37.0) return;
  mat4x3 head=transpose(mat3x4(bone[3*skull], bone[3*skull+1], bone[3*skull+2]));
  vec3 forward=rotateView(head*vec4(0.0,-1.0,0.0,0.0));
  float side=clamp(forward.x,-1.0,1.0);
  float yaw=abs(side);
  blushFade=smoothstep(0.72,0.875,yaw);
  float open=length(bone[3*lip].xyz);
  if(open<0.001 || forward.y>0.36) return;
  vec3 center=rotateView(head*vec4(0.0,-0.422,0.788,1.0));
  vec2 d=(gl_Position.xy-place(center).xy)*vec2(1.5,1.2);
  float t=smoothstep(0.72,0.999,yaw);
  d+=vec2(0.101*side*side*side-0.040*side*t*t, -0.016+0.038*side*side+0.071*pow(yaw,8.0)-0.011*t-0.010*t*(1.0-t));
  float tuck=t*(1.0-smoothstep(-0.13,0.075,forward.z));
  d+=vec2(0.032*side,-0.022)*tuck;
  float ang=-0.28*side*t;
  float cs=cos(ang), sn=sin(ang);
  lipUV=mat2(cs,-sn,sn,cs)*d/(vec2(1.0-0.30*t,1.0-0.10*t)*open);
  lipUV/=max(0.001, 1.0-smoothstep(0.025,0.36,forward.y));
}`;
    const fs = `#version 300 es
precision highp float;
precision highp int;
in vec2 lipUV; flat in float blushFade; flat in int part;
` + PAINT_CORE + `
  if(part==2) discard;
  if(m==37){
    if(blushFade>=0.999) discard;
    c=mix(c,base,blushFade);
  }
  if(part==1){
    float r=length(lipUV);
    if(r<0.052) c=r<0.045 ? vec3(120.0,31.0,38.0)/255.0 : vec3(29.0,24.0,32.0)/255.0;
  }
  o = vec4(c, 1.0);
  zOut = encFar(far);
}`;
    return { vs, fs };
  }

  const SH_VS = ROWS + `void main(){ vec3 v=posed(); gl_Position=place(vec3(v.x+0.34*v.z, v.y+0.10*v.z, 0.0)); }`;
  const SH_FS = `#version 300 es
precision highp float; out vec4 o; void main(){ o=vec4(1.0); }`;

  const QUAD_VS = `#version 300 es
precision highp float;
out vec2 uv;
void main(){
  uv=vec2(gl_VertexID&1, gl_VertexID>>1)*2.0;
  gl_Position=vec4(uv.x*2.0-1.0, uv.y*2.0-1.0, 0.0, 1.0);
}`;

  const BLUR_FS = `#version 300 es
precision highp float;
in vec2 uv; out vec4 o;
uniform sampler2D t; uniform vec2 d;
void main(){
  float s=0.0, n=0.0;
  for(int i=-9;i<=9;i++){
    float g=exp(-float(i*i)/18.0);
    s+=g*texture(t, uv+d*float(i)).r; n+=g;
  }
  o=vec4(s/n);
}`;

  // Exact per-subpixel anti-aliased sticker composite (1:1 visual parity with Live.cs!)
  const MIX_FS = `#version 300 es
precision highp float;
in vec2 uv; out vec4 o;
uniform sampler2D cat, farTex, shade;
uniform vec2 u, px; uniform int ss, inkRim, useShade; uniform float lod;
float L(vec3 c){ return dot(c, vec3(0.3,0.59,0.11)); }
// inkRim 4 (Iora, Rera) is a soft plum outline; 3 (Ciko) is a charcoal outline that leaves the whiskers (material 55, alpha 0.6) as single hairs.
float inkAt(vec2 q){ float v=textureLod(cat, q, lod).a; return inkRim==3 ? clamp((v-0.6)/0.4, 0.0, 1.0) : v; }
float rimAt(vec2 q){ float v=textureLod(cat, q, lod).a; return inkRim==3 ? min(1.0, v/0.6) : v; }
float decFar(vec4 e){ return e.z>0.5 ? 100.0 : (e.x+e.y/255.0)*6.0-3.0; }
void main(){
  float a=0.0; vec3 c=vec3(0.0); float n=float(ss*ss), inner=1.0;
  for(int i=0;i<8;i++){
    float t=float(i)*0.7853982;
    inner=min(inner, textureLod(cat, uv+u*0.017*vec2(cos(t),sin(t)), lod).a);
  }
  vec3 edgeCol = inkRim>0 ? (inkRim==4 ? vec3(0.42,0.29,0.39) : inkRim==3 ? vec3(0.2,0.17,0.21) : inkRim==2 ? vec3(0.03) : vec3(0.215,0.135,0.095)) : vec3(0.0);
  for(int y=0;y<ss;y++) for(int x=0;x<ss;x++){
    vec2 q=uv+(vec2(float(x),float(y))+0.5-float(ss)*0.5)*px;
    vec4 k=textureLod(cat,q,0.0);
    if(k.a<0.5) continue;
    float j=0.0;
    if(inner>0.01){
      float z=decFar(textureLod(farTex,q,0.0));
      for(int i=0;i<8;i++){
        float t=float(i)*0.7853982;
        float w=decFar(textureLod(farTex, q+u*0.0085*vec2(cos(t),sin(t)), 0.0));
        if(w<50.0) j=max(j, w-z);
      }
    }
    float s=smoothstep(0.035, 0.10, j)*inner;
    vec3 e = inkRim>0 ? edgeCol : (L(k.rgb)<0.25 ? k.rgb+0.169 : k.rgb*0.72);
    c += mix(k.rgb, e, s);
    a += 1.0;
  }
  if(a>0.0) c/=a;
  a/=n;
  float rim=a, ink=a; float rr=inkRim>0?0.048:0.0352;
  for(int i=0;i<36;i++){
    float t=float(i)*0.1745329;
    vec2 v=vec2(cos(t),sin(t))*u;
    rim=max(rim, rimAt(uv+v*rr));
    if((i&3)==0) rim=max(rim, rimAt(uv+v*(rr*0.55)));
    if(inkRim>0){
      ink=max(ink, inkAt(uv+v*0.0205));
      if((i&3)==0) ink=max(ink, inkAt(uv+v*0.0105));
    }
  }
  float sh = useShade==1 ? texture(shade, uv).r*0.24 : 0.0;
  vec3 r = vec3(0.21,0.19,0.185)*sh*(1.0-rim) + vec3(1.0)*rim;
  float al = sh + rim*(1.0-sh);
  if(inkRim>0){
    r = r*(1.0-ink) + edgeCol*ink;
    al = al*(1.0-ink) + ink;
  }
  o = vec4(r*(1.0-a)+c*a, al*(1.0-a)+a);
}`;

  function compileProgram(gl, vsSrc, fsSrc) {
    const p = gl.createProgram();
    for (const [type, src] of [[gl.VERTEX_SHADER, vsSrc], [gl.FRAGMENT_SHADER, fsSrc]]) {
      const sh = gl.createShader(type);
      gl.shaderSource(sh, src);
      gl.compileShader(sh);
      if (!gl.getShaderParameter(sh, gl.COMPILE_STATUS)) throw new Error('Shader: ' + gl.getShaderInfoLog(sh));
      gl.attachShader(p, sh);
      gl.deleteShader(sh);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error('Link: ' + gl.getProgramInfoLog(p));
    return p;
  }

  function cacheLocs(gl, prog, names) {
    const out = Object.create(null);
    for (const n of names) out[n] = gl.getUniformLocation(prog, n);
    return out;
  }

  function buildDittoMesh(body) {
    if (body.id === 'ditto' || body.head < 0) return null;
    let ex = 0.118, ez = 0.628, mz = 0.556, mw = 0.088, er = 0.018, sr = 0.0076, lift = 0.012;
    if (body.id === 'nyaoha') { ex = 0.104; ez = 0.660; mz = 0.576; mw = 0.074; er = 0.0175; sr = 0.0072; lift = 0.013; }
    else if (body.id === 'rowlet') { ex = 0.138; ez = 0.618; mz = 0.532; mw = 0.098; er = 0.0185; sr = 0.0076; lift = 0.013; }
    else if (body.id === 'pikachu') { ex = 0.118; ez = 0.662; mz = 0.554; mw = 0.076; er = 0.0185; sr = 0.0076; lift = 0.013; }
    else if (body.id === 'momonga') { ex = 0.130; ez = 0.658; mz = 0.562; mw = 0.086; er = 0.0185; sr = 0.0076; lift = 0.013; }
    else if (body.id === 'ciko') { ex = 0.138; ez = 0.668; mz = 0.560; mw = 0.092; er = 0.0190; sr = 0.0078; lift = 0.013; }
    else if (body.id === 'iora') { ex = 0.096; ez = 0.800; mz = 0.728; mw = 0.070; er = 0.0170; sr = 0.0070; lift = 0.013; }
    else if (body.id === 'rera') { ex = 0.096; ez = 0.800; mz = 0.728; mw = 0.070; er = 0.0170; sr = 0.0070; lift = 0.013; }
    else if (body.id === 'shin') { ex = 0.112; ez = 0.962; mz = 0.842; mw = 0.092; er = 0.020; sr = 0.0082; lift = 0.016; }

    const ftris = [];
    for (let i = 0; i < body.tris.length; i += 3) {
      const i0 = body.tris[i], i1 = body.tris[i + 1], i2 = body.tris[i + 2];
      if (body.faceBone[body.boneOf[i0 * 4]] || body.faceBone[body.boneOf[i1 * 4]] || body.faceBone[body.boneOf[i2 * 4]]) continue;
      const z0 = body.verts[i0 * VERT_STRIDE + 2], z1 = body.verts[i1 * VERT_STRIDE + 2], z2 = body.verts[i2 * VERT_STRIDE + 2];
      if (Math.max(z0, z1, z2) < mz - 0.12 || Math.min(z0, z1, z2) > ez + 0.12) continue;
      ftris.push(i0, i1, i2);
    }

    function proj(px, pz, off) {
      let bestY = 1e9, nx = 0, ny = -1, nz = 0;
      for (let i = 0; i < ftris.length; i += 3) {
        const a = ftris[i] * VERT_STRIDE, c = ftris[i + 1] * VERT_STRIDE, d = ftris[i + 2] * VERT_STRIDE;
        const ax = body.verts[a], ay = body.verts[a + 1], az = body.verts[a + 2];
        const bx = body.verts[c], by = body.verts[c + 1], bz = body.verts[c + 2];
        const cx = body.verts[d], cy = body.verts[d + 1], cz = body.verts[d + 2];
        const v0x = cx - ax, v0z = cz - az, v1x = bx - ax, v1z = bz - az, v2x = px - ax, v2z = pz - az;
        const den = v0x * v1z - v1x * v0z;
        if (Math.abs(den) < 1e-9) continue;
        const u = (v2x * v1z - v1x * v2z) / den, v = (v0x * v2z - v2x * v0z) / den;
        if (u < -1e-4 || v < -1e-4 || u + v > 1.0001) continue;
        const y = ay + u * (cy - ay) + v * (by - ay);
        if (y < bestY) {
          bestY = y;
          const e1x = bx - ax, e1y = by - ay, e1z = bz - az, e2x = cx - ax, e2y = cy - ay, e2z = cz - az;
          let tx = e1y * e2z - e1z * e2y, ty = e1z * e2x - e1x * e2z, tz = e1x * e2y - e1y * e2x;
          if (ty > 0) { tx = -tx; ty = -ty; tz = -tz; }
          const len = Math.hypot(tx, ty, tz);
          if (len > 1e-6) { nx = tx / len; ny = ty / len; nz = tz / len; }
        }
      }
      if (bestY > 100) bestY = -0.4;
      const lx = nx * 0.55, ly = ny * 0.55 - 0.45, lz = nz * 0.55;
      const ll = Math.hypot(lx, ly, lz);
      return [px + lx / ll * off, bestY + ly / ll * off, pz + lz / ll * off];
    }

    const vlist = [], blist = [], tlist = [];
    const hb = body.head;
    function addV(p) {
      const id = vlist.length / VERT_STRIDE;
      vlist.push(p[0], p[1], p[2], -0.05, -0.05, -0.05, -0.05, -0.05, 6.0, 1, 0, 0, 0);
      blist.push(hb, 0, 0, 0);
      return id;
    }
    function addDisc(cx, cz, rx, rz, seg) {
      const vc = addV(proj(cx, cz, lift));
      const first = vlist.length / VERT_STRIDE;
      for (let i = 0; i < seg; i++) {
        const a = 2 * Math.PI * i / seg;
        addV(proj(cx + Math.cos(a) * rx, cz + Math.sin(a) * rz, lift));
      }
      for (let i = 0; i < seg; i++) tlist.push(vc, first + i, first + (i + 1) % seg);
    }

    addDisc(-ex, ez, er, er * 1.05, 16);
    addDisc(ex, ez, er, er * 1.05, 16);
    const steps = 16;
    const pts = [];
    for (let i = 0; i <= steps; i++) {
      const t = i / steps, u = 1 - t;
      pts.push([u * u * (-mw) + t * t * mw, u * u * (mz + 0.012) + 2 * u * t * (mz - 0.022) + t * t * (mz + 0.012)]);
    }
    for (let i = 0; i < steps; i++) {
      const dx = pts[i + 1][0] - pts[i][0], dz = pts[i + 1][1] - pts[i][1];
      const dl = Math.hypot(dx, dz);
      const ox = -dz / dl * sr, oz = dx / dl * sr;
      const v0 = addV(proj(pts[i][0] + ox, pts[i][1] + oz, lift));
      const v1 = addV(proj(pts[i][0] - ox, pts[i][1] - oz, lift));
      const v2 = addV(proj(pts[i + 1][0] - ox, pts[i + 1][1] - oz, lift));
      const v3 = addV(proj(pts[i + 1][0] + ox, pts[i + 1][1] + oz, lift));
      tlist.push(v0, v1, v2, v0, v2, v3);
    }
    addDisc(pts[0][0], pts[0][1], sr, sr, 10);
    addDisc(pts[steps][0], pts[steps][1], sr, sr, 10);

    return { verts: new Float32Array(vlist), boneOf: new Uint8Array(blist), tris: new Uint32Array(tlist) };
  }

  class StickerViewport {
    constructor(canvas) {
      this.canvas = canvas;
      const gl = canvas.getContext('webgl2', {
        alpha: true,
        premultipliedAlpha: true,
        antialias: false,
        depth: false,
        powerPreference: 'high-performance'
      });
      if (!gl) throw new Error('WebGL2 not available');
      this.gl = gl;

      this.pCat = compileProgram(gl, CAT_VS, CAT_FS);
      this.pShade = compileProgram(gl, SH_VS, SH_FS);
      this.pBlur = compileProgram(gl, QUAD_VS, BLUR_FS);
      this.pMix = compileProgram(gl, QUAD_VS, MIX_FS);
      this.pShin = null;

      // Pre-cache every uniform location once (zero gl.getUniformLocation calls per frame!)
      const catNames = ['bone', 'turn', 'shift', 'dark', 'base', 'mark', 'mark2', 'eye', 'pattern', 'bib', 'shading'];
      this.uCat = cacheLocs(gl, this.pCat, catNames);
      this.uShin = null;
      this.uShade = cacheLocs(gl, this.pShade, ['bone', 'turn', 'shift']);
      this.uBlur = cacheLocs(gl, this.pBlur, ['t', 'd']);
      this.uMix = cacheLocs(gl, this.pMix, ['cat', 'farTex', 'shade', 'u', 'px', 'ss', 'inkRim', 'useShade', 'lod']);

      this.emptyVao = gl.createVertexArray();
      this.fbCat = gl.createFramebuffer();
      this.fbA = gl.createFramebuffer();
      this.fbB = gl.createFramebuffer();
      this.rbDepth = gl.createRenderbuffer();

      this.tCat = null; this.tFar = null; this.tA = null; this.tB = null;
      this.w = 0; this.h = 0; this.ss = 0;
      this.meshes = new Map();
      this.rows = new Float32Array(192 * 4);
      this.zero4 = new Float32Array([0, 0, 0, 0]);
      this.farClear = new Float32Array([1, 1, 1, 1]);
    }

    _makeVao(verts, boneOf, tris) {
      const gl = this.gl;
      const vao = gl.createVertexArray();
      gl.bindVertexArray(vao);
      const vb = gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, vb);
      gl.bufferData(gl.ARRAY_BUFFER, verts, gl.STATIC_DRAW);
      const st = VERT_STRIDE * 4;
      const sizes = [3, 4, 2, 4], offs = [0, 12, 28, 36];
      for (let i = 0; i < 4; i++) {
        gl.enableVertexAttribArray(i);
        gl.vertexAttribPointer(i, sizes[i], gl.FLOAT, false, st, offs[i]);
      }
      const bb = gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, bb);
      gl.bufferData(gl.ARRAY_BUFFER, boneOf, gl.STATIC_DRAW);
      gl.enableVertexAttribArray(4);
      gl.vertexAttribIPointer(4, 4, gl.UNSIGNED_BYTE, 0, 0);

      const ib = gl.createBuffer();
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ib);
      gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, tris, gl.STATIC_DRAW);
      gl.bindVertexArray(null);
      return { vao, count: tris.length, buffers: [vb, bb, ib] };
    }

    /** Shows a body in another look from now on (see dress). */
    wear(body, look) {
      const gl = this.gl, entry = this._getMesh(body), m = dress(body, look), old = entry.main;
      entry.main = this._makeVao(m.verts, body.boneOf, m.tris);
      gl.deleteVertexArray(old.vao); for (const b of old.buffers) gl.deleteBuffer(b);
    }

    _getMesh(body) {
      if (this.meshes.has(body.id)) return this.meshes.get(body.id);
      const main = this._makeVao(body.verts, body.boneOf, body.tris);
      const dm = buildDittoMesh(body);
      const ditto = dm ? this._makeVao(dm.verts, dm.boneOf, dm.tris) : null;
      if (body.id === 'shin' && !this.pShin) {
        const sh = buildShinShaders(body);
        this.pShin = compileProgram(this.gl, sh.vs, sh.fs);
        this.uShin = cacheLocs(this.gl, this.pShin, ['bone', 'turn', 'shift', 'dark', 'base', 'mark', 'mark2', 'eye', 'pattern', 'bib', 'shading']);
      }
      const entry = { main, ditto, dittoPose: new Float32Array(body.poseSize) };
      this.meshes.set(body.id, entry);
      return entry;
    }

    _makeTex(w, h, smooth, mips) {
      const gl = this.gl;
      const t = gl.createTexture();
      gl.bindTexture(gl.TEXTURE_2D, t);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, w, h, 0, gl.RGBA, gl.UNSIGNED_BYTE, null);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, mips ? gl.LINEAR_MIPMAP_LINEAR : smooth ? gl.LINEAR : gl.NEAREST);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, smooth ? gl.LINEAR : gl.NEAREST);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
      return t;
    }

    _fit(nw, nh, shading) {
      // Crisp 3x supersampling (9 subpixels per pixel) for razor-sharp sticker outlines at 144 Hz!
      const wantSs = !shading ? 2 : nw > 900 ? 2 : 3;
      if (this.w === nw && this.h === nh && this.ss === wantSs) return;
      const gl = this.gl;
      this.w = nw; this.h = nh; this.ss = wantSs;
      const W = nw * wantSs, H = nh * wantSs;
      for (const t of [this.tCat, this.tFar, this.tA, this.tB]) if (t) gl.deleteTexture(t);
      this.tCat = this._makeTex(W, H, true, true);
      this.tFar = this._makeTex(W, H, false, false);
      this.tA = this._makeTex(nw, nh, true, false);
      this.tB = this._makeTex(nw, nh, true, false);

      gl.bindRenderbuffer(gl.RENDERBUFFER, this.rbDepth);
      gl.renderbufferStorage(gl.RENDERBUFFER, gl.DEPTH_COMPONENT24, W, H);

      gl.bindFramebuffer(gl.FRAMEBUFFER, this.fbCat);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, this.tCat, 0);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT1, gl.TEXTURE_2D, this.tFar, 0);
      gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.RENDERBUFFER, this.rbDepth);
      gl.drawBuffers([gl.COLOR_ATTACHMENT0, gl.COLOR_ATTACHMENT1]);

      gl.bindFramebuffer(gl.FRAMEBUFFER, this.fbA);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, this.tA, 0);
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.fbB);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, this.tB, 0);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    }

    _rgb(loc, hex) {
      if (loc) this.gl.uniform3f(loc, ((hex >> 16) & 255) / 255, ((hex >> 8) & 255) / 255, (hex & 255) / 255);
    }

    draw(body, pose, angle, coat, unit, shading, dittoFace, yBias) {
      const gl = this.gl;
      const cw = this.canvas.width, ch = this.canvas.height;
      const w = Math.max(4, Math.ceil(2 * SIDE * unit));
      const h = Math.max(4, Math.ceil((UP + DOWN) * unit));
      this._fit(w, h, shading);

      const entry = this._getMesh(body);
      let usePose = pose;
      if (dittoFace && entry.ditto) {
        entry.dittoPose.set(pose);
        for (let i = 0; i < body.faceBone.length; i++) {
          if (body.faceBone[i]) {
            const o = i * 10;
            entry.dittoPose[o + 7] = 0.0001;
            entry.dittoPose[o + 8] = 0.0001;
            entry.dittoPose[o + 9] = 0.0001;
          }
        }
        usePose = entry.dittoPose;
      }

      body.skin(usePose, this.rows);
      const ca = Math.cos(angle), sa = Math.sin(angle);
      const isShin = body.id === 'shin';
      const prog = isShin ? this.pShin : this.pCat;
      const u = isShin ? this.uShin : this.uCat;

      // 1. Main character pass
      gl.disable(gl.BLEND);
      gl.enable(gl.DEPTH_TEST);
      gl.useProgram(prog);
      gl.uniform4fv(u.bone, this.rows);
      gl.uniform2f(u.turn, ca, sa);
      gl.uniform2f(u.shift, 0, 0);
      if (u.dark) gl.uniform1i(u.dark, coat.dark ? 1 : 0);
      this._rgb(u.base, coat.base);
      this._rgb(u.mark, coat.mark);
      this._rgb(u.mark2, coat.mark2);
      this._rgb(u.eye, coat.eye);
      gl.uniform1i(u.pattern, coat.pattern || 0);
      gl.uniform1i(u.bib, 0);
      if (u.shading) gl.uniform1i(u.shading, shading ? 1 : 0);

      gl.bindFramebuffer(gl.FRAMEBUFFER, this.fbCat);
      gl.viewport(0, 0, w * this.ss, h * this.ss);
      gl.clearBufferfv(gl.COLOR, 0, this.zero4);
      gl.clearBufferfv(gl.COLOR, 1, this.farClear);
      gl.clear(gl.DEPTH_BUFFER_BIT);
      gl.bindVertexArray(entry.main.vao);
      gl.drawElements(gl.TRIANGLES, entry.main.count, gl.UNSIGNED_INT, 0);
      if (dittoFace && entry.ditto) {
        gl.bindVertexArray(entry.ditto.vao);
        gl.drawElements(gl.TRIANGLES, entry.ditto.count, gl.UNSIGNED_INT, 0);
      }

      // 2. Shadow + Gaussian blur (skipped when Shading is OFF)
      gl.disable(gl.DEPTH_TEST);
      if (shading) {
        gl.useProgram(this.pShade);
        gl.uniform4fv(this.uShade.bone, this.rows);
        gl.uniform2f(this.uShade.turn, ca, sa);
        gl.uniform2f(this.uShade.shift, 0, 0);
        gl.bindFramebuffer(gl.FRAMEBUFFER, this.fbA);
        gl.viewport(0, 0, w, h);
        gl.clearBufferfv(gl.COLOR, 0, this.zero4);
        gl.bindVertexArray(entry.main.vao);
        gl.drawElements(gl.TRIANGLES, entry.main.count, gl.UNSIGNED_INT, 0);

        gl.bindVertexArray(this.emptyVao);
        gl.useProgram(this.pBlur);
        const s = Math.max(0.3, 0.0135 * unit);
        for (let i = 0; i < 2; i++) {
          gl.bindFramebuffer(gl.FRAMEBUFFER, i === 0 ? this.fbB : this.fbA);
          gl.activeTexture(gl.TEXTURE0);
          gl.bindTexture(gl.TEXTURE_2D, i === 0 ? this.tA : this.tB);
          gl.uniform1i(this.uBlur.t, 0);
          gl.uniform2f(this.uBlur.d, i === 0 ? s / w : 0, i === 0 ? 0 : s / h);
          gl.drawArrays(gl.TRIANGLES, 0, 3);
        }
      } else {
        gl.bindVertexArray(this.emptyVao);
      }

      // 3. Anti-aliased sticker composite
      gl.activeTexture(gl.TEXTURE0);
      gl.bindTexture(gl.TEXTURE_2D, this.tCat);
      gl.generateMipmap(gl.TEXTURE_2D);

      gl.useProgram(this.pMix);
      gl.uniform1i(this.uMix.cat, 0);
      gl.activeTexture(gl.TEXTURE1);
      gl.bindTexture(gl.TEXTURE_2D, this.tFar);
      gl.uniform1i(this.uMix.farTex, 1);
      gl.activeTexture(gl.TEXTURE2);
      gl.bindTexture(gl.TEXTURE_2D, this.tA);
      gl.uniform1i(this.uMix.shade, 2);
      gl.uniform2f(this.uMix.u, unit / w, unit / h);
      gl.uniform2f(this.uMix.px, 1 / (w * this.ss), 1 / (h * this.ss));
      gl.uniform1i(this.uMix.ss, this.ss);
      gl.uniform1i(this.uMix.inkRim, coat.dark ? 2 : body.id === 'ciko' ? 3 : body.id === 'iora' || body.id === 'rera' ? 4 : body.inkRim ? 1 : 0);
      gl.uniform1i(this.uMix.useShade, shading ? 1 : 0);
      gl.uniform1f(this.uMix.lod, Math.log2(this.ss));

      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      gl.viewport(0, 0, cw, ch);
      gl.clearColor(0, 0, 0, 0);
      gl.clear(gl.COLOR_BUFFER_BIT);
      const vx = Math.round((cw - w) * 0.5);
      const vy = Math.round((ch - h) * 0.5 - ch * (yBias || 0.04));
      gl.viewport(vx, vy, w, h);
      gl.enable(gl.BLEND);
      gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      gl.bindVertexArray(null);
    }
  }

  const modelCache = new Map();
  async function loadModel(meta) {
    if (modelCache.has(meta.id)) return modelCache.get(meta.id);
    const promise = (async () => {
      const resp = await fetch('models/' + meta.file);
      if (!resp.ok) throw new Error('HTTP ' + resp.status);
      const raw = await resp.arrayBuffer();
      const dec = await inflateRaw(raw);
      return new CatBody(dec, meta.id, meta.inkRim);
    })();
    modelCache.set(meta.id, promise);
    try { return await promise; }
    catch (e) { modelCache.delete(meta.id); throw e; }
  }

  global.TTCEngine = { CatBody, CatMotion, StickerViewport, loadModel, springStep, WRAP };
})(window);
