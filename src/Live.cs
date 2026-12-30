using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace MeowCursor
{
    /// <summary>One movement: where every bone is, 50 times a second. Frames and Fps are the beat it was animated to.</summary>
    sealed class Clip { public string Name; public int Count, Frames, Fps; public bool Loop; public float Seconds; public float[] Data; }

    /// <summary>Her body and bones from assets/cat3d.bin. A pose is ten numbers per bone: place, turn (quaternion), stretch.</summary>
    sealed class Body
    {
        public const double Standing = 1.171875, Tilt = .4539905;       // her height on screen in art units; how much the floor is squashed by the view from above
        public readonly string Id; public readonly int Head; public readonly bool InkRim; public const int Vert = 13;                                     // floats per corner: place 3, fur fields 5, material, weights 4
        public readonly string[] Bones; public readonly float[] Inverse, Verts; public readonly byte[] BoneOf; public readonly int[] Tris;
        public readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>();
        readonly Dictionary<string, int[]> sets = new Dictionary<string, int[]>();
        public readonly Wardrobe Wardrobe;                               // null when there is nothing to choose
        public int PoseSize { get { return Bones.Length * 10; } }

        public Body(Stream packed, bool inkRim = false, string id = "cat")
        {
            Id = id; InkRim = inkRim;
            using (var m = new MemoryStream())
            {
                using (var z = new DeflateStream(packed, CompressionMode.Decompress)) z.CopyTo(m); m.Position = 0; var r = new BinaryReader(m);
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "CAT3") throw new InvalidDataException("cat3d.bin");
                int nb = r.ReadInt32(), nv = r.ReadInt32(), nt = r.ReadInt32(); Bones = new string[nb]; Inverse = new float[nb * 12];
                for (int b = 0; b < nb; b++) { Bones[b] = Name(r); Buffer.BlockCopy(r.ReadBytes(48), 0, Inverse, b * 48, 48); }
                Verts = Floats(r, nv * Vert); BoneOf = r.ReadBytes(nv * 4); Tris = new int[nt]; Buffer.BlockCopy(r.ReadBytes(nt * 4), 0, Tris, 0, nt * 4);
                for (int n = r.ReadInt32(); n > 0; n--) { var c = new Clip { Name = Name(r), Count = r.ReadInt32(), Loop = r.ReadByte() != 0, Seconds = r.ReadSingle(), Frames = r.ReadUInt16(), Fps = r.ReadByte() }; c.Data = Floats(r, c.Count * nb * 10); Clips[c.Name] = c; }
                Wardrobe = Wardrobe.Read(r, nv);
            }
            Head = Array.IndexOf(Bones, "head"); Set("head", "head", "ear.", "eyes", "pupils", "mouth"); Set("neck", "neck", "head", "ear.", "eyes", "pupils", "mouth");
            for (int i = 1; i <= 6; i++)
            {
                if (Array.IndexOf(Bones, "tail" + i) < 0) continue;
                var l = new List<string>(); for (int k = i; k <= 6; k++) l.Add("tail" + k); Set("tail" + i, l.ToArray());
            }
        }
        public static Body FromResource() { var d = CharacterInfo.Find(Settings.DefaultCharacter); return FromResource(d.Resource, d.InkRim, d.Id); }
        public static Body FromResource(string resourceName, bool inkRim, string id = "cat") { using (var s = typeof(Body).Assembly.GetManifestResourceStream(resourceName)) return new Body(s, inkRim, id); }
        public static Dictionary<string, Body> LoadCast()
        {
            var cast = new Dictionary<string, Body>();
            foreach (var c in CharacterInfo.All) cast[c.Id] = FromResource(c.Resource, c.InkRim, c.Id);
            return cast;
        }
        /// <summary>The colours of the coat that this body really shows: fur, patch and pale.</summary>
        public Dictionary<string, int> Colours(Coat c)
        {
            bool fur = false, patch = false, pale = false;
            for (int o = 0; o < Verts.Length; o += Vert) if (Verts[o + 8] == 0 || Verts[o + 8] == 47) { fur = true; patch |= Verts[o + 4] > 0; pale |= Verts[o + 5] > 0; }
            var d = new Dictionary<string, int>(); if (fur) d["fur"] = c.Base; if (patch && c.Pattern == Pattern.Calico) d["patch"] = c.Mark; if (pale && c.Pattern == Pattern.Calico) d["pale"] = c.Mark2; return d;
        }
        static string Name(BinaryReader r) { return Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())); }
        static float[] Floats(BinaryReader r, int n) { var f = new float[n]; Buffer.BlockCopy(r.ReadBytes(n * 4), 0, f, 0, n * 4); return f; }
        void Set(string name, params string[] starts)
        {
            if (Array.IndexOf(Bones, name) < 0) return;
            var l = new List<int>(); for (int b = 0; b < Bones.Length; b++) foreach (var s in starts) if (Bones[b].StartsWith(s)) { l.Add(b); break; }
            if (l.Count > 0) sets[name] = l.ToArray();
        }

        /// <summary>The pose at part t (0..1) of a clip.</summary>
        public void Sample(string clip, double t, float[] pose)
        {
            var c = Clips[clip]; int n = PoseSize; double f; int a, b;
            if (c.Loop) { t -= Math.Floor(t); f = t * c.Count; a = (int)f % c.Count; b = (a + 1) % c.Count; } else { f = Math.Max(0, Math.Min(1, t)) * (c.Count - 1); a = (int)f; b = Math.Min(a + 1, c.Count - 1); }
            Array.Copy(c.Data, a * n, pose, 0, n); Mix(pose, c.Data, b * n, (float)(f - Math.Floor(f)));
        }
        /// <summary>Moves pose towards another one by k (0..1).</summary>
        public void Mix(float[] pose, float[] to, int at, float k)
        {
            if (k <= 0) return;
            for (int o = 0; o < pose.Length; o += 10)
            {
                int q = at + o;
                bool gone = pose[o + 7] == 0, none = to[q + 7] == 0;
                if (gone || none)                                        // a thing that is away (size 0) has no place of its own: it comes and goes where it is seen
                {
                    if (gone) for (int i = 0; i < 7; i++) pose[o + i] = to[q + i];
                    if (k >= .5f) for (int i = 7; i < 10; i++) pose[o + i] = to[q + i];
                    continue;
                }
                bool swap = (pose[o + 7] < .3f) != (to[q + 7] < .3f);
                for (int i = 0; i < 3; i++)
                {
                    pose[o + i] += (to[q + i] - pose[o + i]) * k;
                    if (swap) { if (k >= .5f) pose[o + 7 + i] = to[q + 7 + i]; }
                    else pose[o + 7 + i] += (to[q + 7 + i] - pose[o + 7 + i]) * k;
                }
                float dot = 0; for (int i = 3; i < 7; i++) dot += pose[o + i] * to[q + i]; float s = dot < 0 ? -k : k, len = 0;
                for (int i = 3; i < 7; i++) { pose[o + i] = pose[o + i] * (1 - k) + to[q + i] * s; len += pose[o + i] * pose[o + i]; }
                len = 1 / (float)Math.Sqrt(Math.Max(len, 1e-9)); for (int i = 3; i < 7; i++) pose[o + i] *= len;
            }
        }
        /// <summary>Turns a part of her about its own joint; the axis is in cat space (x left, y back, z up).</summary>
        public void Turn(float[] pose, string set, double angle, double ax, double ay, double az)
        {
            int[] bones; if (!sets.TryGetValue(set, out bones)) return;
            string joint = set; int j = Array.IndexOf(Bones, joint) * 10; float px = pose[j], py = pose[j + 1], pz = pose[j + 2], c = (float)Math.Cos(angle / 2), s = (float)Math.Sin(angle / 2), x = (float)ax * s, y = (float)ay * s, z = (float)az * s;
            foreach (int b in bones)
            {
                int o = b * 10; float vx = pose[o] - px, vy = pose[o + 1] - py, vz = pose[o + 2] - pz, tx = 2 * (y * vz - z * vy), ty = 2 * (z * vx - x * vz), tz = 2 * (x * vy - y * vx);
                pose[o] = px + vx + c * tx + y * tz - z * ty; pose[o + 1] = py + vy + c * ty + z * tx - x * tz; pose[o + 2] = pz + vz + c * tz + x * ty - y * tx;
                float X = pose[o + 3], Y = pose[o + 4], Z = pose[o + 5], W = pose[o + 6];
                pose[o + 3] = c * X + x * W + y * Z - z * Y; pose[o + 4] = c * Y - x * Z + y * W + z * X; pose[o + 5] = c * Z + x * Y - y * X + z * W; pose[o + 6] = c * W - x * X - y * Y - z * Z;
            }
        }
        /// <summary>Pose -> three matrix rows per bone, ready for the graphics card.</summary>
        public void Skin(float[] pose, float[] rows)
        {
            for (int b = 0; b < Bones.Length; b++)
            {
                int o = b * 10, v = b * 12; float x = pose[o + 3], y = pose[o + 4], z = pose[o + 5], w = pose[o + 6], sx = pose[o + 7], sy = pose[o + 8], sz = pose[o + 9];
                for (int r = 0; r < 3; r++)
                {
                    float a = (r == 0 ? 1 - 2 * (y * y + z * z) : r == 1 ? 2 * (x * y + z * w) : 2 * (x * z - y * w)) * sx, d = (r == 0 ? 2 * (x * y - z * w) : r == 1 ? 1 - 2 * (x * x + z * z) : 2 * (y * z + x * w)) * sy, e = (r == 0 ? 2 * (x * z + y * w) : r == 1 ? 2 * (y * z - x * w) : 1 - 2 * (x * x + y * y)) * sz;
                    for (int k = 0; k < 4; k++) rows[v + r * 4 + k] = a * Inverse[v + k] + d * Inverse[v + 4 + k] + e * Inverse[v + 8 + k] + (k == 3 ? pose[o + r] : 0);
                }
            }
        }
    }

    /// <summary>The few OpenGL calls that are needed.</summary>
    static class GL
    {
        const string D = "opengl32.dll";
        [DllImport(D)] public static extern void glClear(int m); [DllImport(D)] public static extern void glClearColor(float r, float g, float b, float a); [DllImport(D)] public static extern void glViewport(int x, int y, int w, int h);
        [DllImport(D)] public static extern void glEnable(int c); [DllImport(D)] public static extern void glDisable(int c); [DllImport(D)] public static extern void glBlendFunc(int s, int d); [DllImport(D)] public static extern void glDrawElements(int m, int n, int t, IntPtr o); [DllImport(D)] public static extern void glDrawArrays(int m, int f, int n);
        [DllImport(D)] public static extern void glGenTextures(int n, out int t); [DllImport(D)] public static extern void glDeleteTextures(int n, ref int t); [DllImport(D)] public static extern void glBindTexture(int k, int t); [DllImport(D)] public static extern void glTexParameteri(int k, int p, int v);
        [DllImport(D)] public static extern void glTexImage2D(int k, int l, int f, int w, int h, int b, int e, int t, IntPtr d); [DllImport(D)] public static extern void glReadPixels(int x, int y, int w, int h, int f, int t, IntPtr d); [DllImport(D)] public static extern int glGetError(); [DllImport(D)] public static extern void glFinish(); [DllImport(D)] public static extern IntPtr glGetString(int n);
        [DllImport(D)] public static extern IntPtr wglCreateContext(IntPtr dc); [DllImport(D)] public static extern bool wglMakeCurrent(IntPtr dc, IntPtr rc); [DllImport(D)] public static extern bool wglDeleteContext(IntPtr rc); [DllImport(D)] static extern IntPtr wglGetProcAddress(string n);
        [DllImport("gdi32.dll")] public static extern int ChoosePixelFormat(IntPtr dc, byte[] p); [DllImport("gdi32.dll")] public static extern bool SetPixelFormat(IntPtr dc, int f, byte[] p);

        public delegate int I0(); public delegate int I1(int a); public delegate void V1(int a); public delegate void V2(int a, int b); public delegate void Gen(int n, out int o); public delegate void V1f(int l, float a); public delegate void V2f(int l, float a, float b); public delegate void V3f(int l, float a, float b, float c); public delegate void V4v(int l, int n, float[] v);
        public delegate void Data(int k, IntPtr size, IntPtr d, int use); public delegate void Attr(int i, int n, int t, bool norm, int stride, IntPtr o); public delegate void AttrI(int i, int n, int t, int stride, IntPtr o); public delegate void Src(int s, int n, string[] c, int[] len); public delegate void Iv(int s, int p, out int v); public delegate void Log(int s, int n, out int len, StringBuilder b); public delegate int Loc(int p, string n);
        public delegate void Fb(int k, int a, int tk, int t, int l); public delegate void Rb(int k, int f, int w, int h); public delegate void Fr(int k, int a, int rk, int r); public delegate void Bufs(int n, int[] b); public delegate void Cfv(int b, int i, float[] v);
        public static I1 CreateShader, CheckFramebuffer; public static I0 CreateProgram; public static V1 Compile, Link, Use, Active, BindVao, EnableAttr, Mipmap; public static V2 Attach, BindBuffer, BindFb, BindRb, Uniform1i; public static Gen GenBuffers, GenVao, GenFb, GenRb;
        public static V1f Uniform1f; public static V2f Uniform2f; public static V3f Uniform3f; public static V4v Uniform4fv; public static Data BufferData; public static Attr AttrPointer; public static AttrI AttrIPointer; public static Src Source; public static Iv ShaderIv, ProgramIv; public static Log ShaderLog, ProgramLog; public static Loc Location; public static Fb FbTexture; public static Rb RbStorage; public static Fr FbRb; public static Bufs DrawBuffers; public static Cfv ClearBufferfv;
        static T Get<T>(string n) where T : class
        {
#if MAC
            var p = Glass.Find(n);
#else
            var p = wglGetProcAddress(n);
#endif
            if (p == IntPtr.Zero) throw new NotSupportedException("The graphics driver has no " + n); return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
        }

        /// <summary>Starts OpenGL on a window. The returned context belongs to the calling thread.</summary>
        public static IntPtr Start(IntPtr dc)
        {
#if MAC
            var rc = Glass.Open();
#else
            var p = new byte[40]; p[0] = 40; p[2] = 1; BitConverter.GetBytes(0x4 | 0x20 | 0x1).CopyTo(p, 4); p[9] = 32; p[23] = 0;
            int f = ChoosePixelFormat(dc, p); if (f == 0 || !SetPixelFormat(dc, f, p)) throw new NotSupportedException("no pixel format"); var rc = wglCreateContext(dc); if (rc == IntPtr.Zero || !wglMakeCurrent(dc, rc)) throw new NotSupportedException("no OpenGL");
#endif
            CreateShader = Get<I1>("glCreateShader"); CheckFramebuffer = Get<I1>("glCheckFramebufferStatus"); CreateProgram = Get<I0>("glCreateProgram"); Compile = Get<V1>("glCompileShader"); Link = Get<V1>("glLinkProgram"); Use = Get<V1>("glUseProgram"); Active = Get<V1>("glActiveTexture"); BindVao = Get<V1>("glBindVertexArray"); EnableAttr = Get<V1>("glEnableVertexAttribArray"); Mipmap = Get<V1>("glGenerateMipmap");
            Attach = Get<V2>("glAttachShader"); BindBuffer = Get<V2>("glBindBuffer"); BindFb = Get<V2>("glBindFramebuffer"); BindRb = Get<V2>("glBindRenderbuffer"); Uniform1i = Get<V2>("glUniform1i"); GenBuffers = Get<Gen>("glGenBuffers"); GenVao = Get<Gen>("glGenVertexArrays"); GenFb = Get<Gen>("glGenFramebuffers"); GenRb = Get<Gen>("glGenRenderbuffers");
            Uniform1f = Get<V1f>("glUniform1f"); Uniform2f = Get<V2f>("glUniform2f"); Uniform3f = Get<V3f>("glUniform3f"); Uniform4fv = Get<V4v>("glUniform4fv"); BufferData = Get<Data>("glBufferData"); AttrPointer = Get<Attr>("glVertexAttribPointer"); AttrIPointer = Get<AttrI>("glVertexAttribIPointer"); Source = Get<Src>("glShaderSource"); ShaderIv = Get<Iv>("glGetShaderiv"); ProgramIv = Get<Iv>("glGetProgramiv"); ShaderLog = Get<Log>("glGetShaderInfoLog"); ProgramLog = Get<Log>("glGetProgramInfoLog");
            Location = Get<Loc>("glGetUniformLocation"); FbTexture = Get<Fb>("glFramebufferTexture2D"); RbStorage = Get<Rb>("glRenderbufferStorage"); FbRb = Get<Fr>("glFramebufferRenderbuffer"); DrawBuffers = Get<Bufs>("glDrawBuffers"); ClearBufferfv = Get<Cfv>("glClearBufferfv");
            return rc;
        }
        public static int Program(string vs, string fs)
        {
            int p = CreateProgram(), ok, len; var log = new StringBuilder(4000);
            foreach (var s in new[] { new { K = 0x8B31, T = vs }, new { K = 0x8B30, T = fs } }) { int h = CreateShader(s.K); Source(h, 1, new[] { "#version 330\n" + s.T }, null); Compile(h); ShaderIv(h, 0x8B81, out ok); if (ok == 0) { ShaderLog(h, 4000, out len, log); throw new NotSupportedException("shader: " + log); } Attach(p, h); }
            Link(p); ProgramIv(p, 0x8B82, out ok); if (ok == 0) { ProgramLog(p, 4000, out len, log); throw new NotSupportedException("link: " + log); } return p;
        }
        public static int Buffer(int kind, Array a, int bytes) { int b; GenBuffers(1, out b); Fill(kind, b, a, bytes); return b; }
        public static void Fill(int kind, int b, Array a, int bytes) { BindBuffer(kind, b); var h = GCHandle.Alloc(a, GCHandleType.Pinned); BufferData(kind, (IntPtr)bytes, h.AddrOfPinnedObject(), 0x88E4); h.Free(); }
    }

    /// <summary>Draws the cat from any angle in any pose, in the flat sticker look: white edge, soft crease lines, shadow on the floor.</summary>
    sealed class LiveCat
    {
        public const float Side = 1.5f, Up = 1.62f, Down = .78f;       // room around the floor point, in art units
        const string Rows = "uniform vec4 bone[192];uniform vec2 turn;const float S=.4539905,C=.8910065;layout(location=0)in vec3 p;layout(location=1)in vec4 f0;layout(location=2)in vec2 f1;layout(location=3)in vec4 w;layout(location=4)in uvec4 b;" +
            "vec3 posed(vec3 point){vec4 q=vec4(point,1),r0=vec4(0),r1=vec4(0),r2=vec4(0);for(int i=0;i<4;i++){int k=int(b[i])*3;r0+=bone[k]*w[i];r1+=bone[k+1]*w[i];r2+=bone[k+2]*w[i];}vec3 v=vec3(dot(r0,q),dot(r1,q),dot(r2,q));return vec3(v.x*turn.x-v.y*turn.y,v.x*turn.y+v.y*turn.x,v.z);}" +
            "vec3 posed(){return posed(p);}uniform vec2 shift;vec4 place(vec3 v){return vec4((v.x+shift.x)/1.5,(v.y*S+v.z*C+shift.y+.78)/1.2-1.,(v.y*C-v.z*S)*.2,1);}\n";
        const string CatV = Rows + "uniform int dark;out vec4 a0;out vec2 a1;out float far;void main(){vec3 v=posed();a0=f0;a1=f1;if(f1.y==47.)a0.xyz=p;if(f1.y==48.){vec3 n=normalize(posed(p+f0.xyz)-v);a0.x=abs(n.y*C-n.z*S);}if(dark==1)a0.xy=p.xz;if(f1.y==38.){float t=(p.z-.192)/.90;vec2 r=p.xy-vec2(.19*t,.218+.34*sin(t*1.75));"+
            "vec3 N=vec3(r.x,1.47*r.y,.37*(t-.57)-dot(r*vec2(1.,1.47),vec2(.21,.66*cos(t*1.75))));"+
            "vec3 d=normalize(posed(p+N)-v);a0=vec4(p.x,d.y*C-d.z*S,p.z,p.y);}far=v.y*C-v.z*S;gl_Position=place(v);}";
        const string Paint = "in vec4 a0;in vec2 a1;in float far;layout(location=0)out vec4 o;layout(location=1)out float z;uniform vec3 base,mark,mark2,eye;uniform int pattern;uniform int dark;uniform int bib;uniform int shading;float L(vec3 c){return dot(c,vec3(.3,.59,.11));}float on(float v){return smoothstep(-.002,.002,v);}" +
            "void main(){int m=int(a1.y+.5);vec3 c=base;if(m==0){if(pattern==1)c=mix(c,mark,on(a0.x));else if(pattern==3)c=mix(c,mark,on(a0.w));else if(pattern==2){c=mix(c,mark,on(a0.y));c=mix(c,mark2,on(a0.z));}if(bib==1)c=mix(c,vec3(1,.984,.957),on(a1.x));}" +
            "else if(m==1)c=eye;else if(m==2)c=vec3(.043,.039,.043);else if(m==3)c=vec3(.878,.282,.306);else if(m==4)c=L(base)<.3?eye:L(base)<.4?base+.353:vec3(.169,.114,.086);" +
            "else if(m==5)c=vec3(1.);else if(m==6)c=vec3(.215,.135,.095);else if(m==7)c=vec3(.985,.785,.815);else if(m==8)c=vec3(.975,.705,.750);else if(m==9)c=vec3(.715,.905,.992);" +
            "else if(m==10)c=vec3(.395,.695,.235);else if(m==11)c=vec3(.165,.345,.105);else if(m==12)c=vec3(.765,.895,.675);else if(m==13)c=vec3(.880,.295,.545);else if(m==14)c=vec3(.968,.605,.755);" +
            "else if(m==15)c=vec3(.960,.525,.655);else if(m==16)c=vec3(.585,.215,.325);else if(m==17)c=vec3(.860,.855,.850);else if(m==18)c=vec3(.145,.675,.475);else if(m==19)c=vec3(.895,.485,.255);" +
            "else if(m==24)c=vec3(57.,153.,71.)/255.;" +
            "else if(m==25)c=vec3(33.,93.,56.)/255.;" +
            "else if(m==26)c=vec3(247.,206.,104.)/255.;" +
            "else if(m==27)c=vec3(164.,81.,43.)/255.;" +
            "else if(m==28)c=vec3(255.,190.,56.)/255.;" +
            "else if(m==29)c=vec3(198.,227.,244.)/255.;" +
            "else if(m==30)c=vec3(65.,72.,147.)/255.;" +
            "else if(m==31)c=vec3(237.,73.,61.)/255.;" +
            "else if(m==32)c=vec3(104.,48.,25.)/255.;" +
            "else if(m==33)c=vec3(.114,.094,.125);else if(m==34)c=vec3(.855,.12,.177);else if(m==35)c=vec3(1.,.843,.34);else if(m==36)c=vec3(.47,.122,.15);else if(m==37)c=vec3(1.,.625,.485);" +
            "else if(m==41)c=vec3(23,18,22)/255.;else if(m==42)c=vec3(220,22,59)/255.;else if(m==43)c=vec3(125,66,33)/255.;"+
            "else if(m==44)c=base;else if(m==46)c=vec3(.51,.86,.91);"+
            "else if(m==49)c=vec3(241,178,199)/255.;else if(m==50)c=vec3(243,196,200)/255.;else if(m==51)c=vec3(207,76,86)/255.;"+
            "else if(m==52)c=vec3(92,30,42)/255.;else if(m==53)c=vec3(233,132,144)/255.;else if(m==54)c=vec3(222,142,158)/255.;else if(m==55)c=vec3(.2,.17,.21);else if(m==56)c=a0.xyz;"+
            "else if(m==48)c=mix(vec3(.19,.10,.07),base,smoothstep(.42,.61,a0.x));"+
            "else if(m==47){float z=a0.z-.045*a0.y;float stripe=min(abs(z-.26),abs(z-.346));"+
            "if(a0.z+.48*abs(a0.x)>1.092)c=vec3(.085,.07,.08);else if(a0.y>-.025&&stripe<.029*smoothstep(-.025,.22,a0.y))c=vec3(.46,.24,.12);}"+
            "else if(m==38){c=vec3(180,221,250)/255.;"+
            "float band=9.*a0.z+1.3*a0.x+.15*sin(16.*a0.x)+.8*a0.w;float line=abs(fract(band)-.5);"+
            "vec2 dir=vec2(dFdx(band),dFdy(band));vec2 depth=vec2(dFdx(far),dFdy(far));float aligned=abs(dot(dir,depth))/max(length(dir)*length(depth),1e-10);"+
            "if(line<.13*(1.-smoothstep(.17,.52,abs(a0.y)))*(1.-smoothstep(.66,.96,aligned)))c=vec3(.22,.13,.14);}else if(m==39)c=vec3(207,234,248)/255.;else if(m==40)c=vec3(57,33,39)/255.;" +
            "else if(m==20)c=vec3(.285,.245,.230);else if(m==21)c=vec3(.945,.515,.465);else c=vec3(.365,.155,.205);" +
            "if(dark==1){vec2 iris=vec2(abs(a0.x)-.129,a0.y-.614);"+
            "if(m==26)c=vec3(.43,.47,.50);else if(m==5&&a0.y>.70)c=vec3(.56,.59,.61);"+
            "else if(m==5||m==6)c=length(iris)<.024?eye:vec3(.027,.031,.043);"+
            "else if(m==7||m==25||m==32)c=vec3(.22,.255,.27);"+
            "else if(m==29||m==28)c=vec3(.44,.51,.54);"+
            "else if(m==27||m==30)c=vec3(.255,.29,.305);"+
            "else if(m==31)c=vec3(.61,.18,.25);else c=base;}"+
            "if(shading==1&&m!=38&&pattern==0&&a0.w>.5)c=clamp(c*(1.+a0.x)+max(a0.x,0.)*.25,0.,1.);";
        const string Finish = "o=vec4(c,m==55?.6:1.);z=far;}";
        const string CatF = Paint + Finish;

        // Project a lip outline onto visible cheek pixels. Head-space direction
        // includes the independent tracking tilt as well as the body turn.
        static int ShinProgram(Body model)
        {
            string ids = "const int skull=" + model.Head + ",rest=" + Array.IndexOf(model.Bones,"headRest")
                       + ",lip=" + Array.IndexOf(model.Bones,"mouthO") + ";";
            const string vertex = @"
                out vec4 a0; out vec2 a1; out float far;
                out vec2 lipUV; flat out float blushFade;
                flat out int part;
                vec3 rotateView(vec3 v) {
                    return vec3(v.x*turn.x-v.y*turn.y,v.x*turn.y+v.y*turn.x,v.z);
                }
                void main() {
                    vec3 v=posed();
                    a0=f0; a1=f1; far=v.y*C-v.z*S; gl_Position=place(v);
                    int id=int(b.x);
                    part=id==lip ? 2 : ((id==skull || id==rest) && f1.y==0. ? 1 : 0);
                    lipUV=vec2(2.); blushFade=0.;
                    if(part!=1 && f1.y!=37.) return;
                    mat4x3 head=transpose(mat3x4(bone[3*skull],bone[3*skull+1],bone[3*skull+2]));
                    vec3 forward=rotateView(head*vec4(0,-1,0,0));
                    float side=clamp(forward.x,-1.,1.);
                    float yaw=abs(side);
                    blushFade=smoothstep(.72,.875,yaw);
                    float open=length(bone[3*lip].xyz);
                    if(open<.001 || forward.y>.36) return;
                    vec3 center=rotateView(head*vec4(0,-.422,.788,1));
                    vec2 d=(gl_Position.xy-place(center).xy)*vec2(1.5,1.2);
                    // Keep the approved round shape through 45 degrees.
                    float t=smoothstep(.72,.999,yaw);
                    d+=vec2(.101*side*side*side-.040*side*t*t,
                            -.016+.038*side*side+.071*pow(yaw,8.)-.011*t-.010*t*(1.-t));
                    // Keep a margin above the jaw when a running step pitches the head down.
                    float tuck=t*(1.-smoothstep(-.13,.075,forward.z));
                    d+=vec2(.032*side,-.022)*tuck;
                    float angle=-.28*side*t;
                    float cs=cos(angle), sn=sin(angle);
                    lipUV=mat2(cs,-sn,sn,cs)*d/(vec2(1.-.30*t,1.-.10*t)*open);
                    lipUV/=max(.001,1.-smoothstep(.025,.36,forward.y));
                }";
            const string inputs = "in vec2 lipUV;flat in float blushFade;flat in int part;";
            const string detail = @"
                if(part==2) discard;
                if(m==37) {
                    if(blushFade>=.999) discard;
                    c=mix(c,base,blushFade);
                }
                if(part==1) {
                    float r=length(lipUV);
                    if(r<.052) c=r<.045 ? vec3(120,31,38)/255. : vec3(29,24,32)/255.;
                }";
            return GL.Program(Rows+ids+vertex,inputs+Paint+detail+Finish);
        }
        const string ShV = Rows + "void main(){vec3 v=posed();gl_Position=place(vec3(v.x+.34*v.z,v.y+.10*v.z,0));}";
        const string ShF = "out vec4 o;void main(){o=vec4(1);}";
        const string QuadV = "uniform float flip;out vec2 uv;void main(){uv=vec2(gl_VertexID&1,gl_VertexID>>1)*2.;gl_Position=vec4(uv.x*2.-1.,(uv.y*2.-1.)*flip,0,1);}";
        const string BlurF = "in vec2 uv;out vec4 o;uniform sampler2D t;uniform vec2 d;void main(){float s=0,n=0;for(int i=-9;i<=9;i++){float g=exp(-float(i*i)/18.);s+=g*texture(t,uv+d*float(i)).r;n+=g;}o=vec4(s/n);}";
        // u: art units -> texture coordinates;  ss: fine pixels per screen pixel;  inkRim: 1 draws Nagano warm-brown outline inside white sticker rim
        // 4 (Iora, Rera) is a soft plum outline. 3 (Ciko) is a charcoal outline that leaves the whiskers (material 55, alpha .6) as single hairs.
        const string Ink = "vec3 line(){return inkRim==4?vec3(.42,.29,.39):inkRim==3?vec3(.2,.17,.21):inkRim==2?vec3(.03):vec3(.215,.135,.095);}float inkAt(vec2 q){float v=textureLod(cat,q,lod).a;return inkRim==3?clamp((v-.6)/.4,0.,1.):v;}float rimAt(vec2 q){float v=textureLod(cat,q,lod).a;return inkRim==3?min(1.,v/.6):v;}";
        const string MixF = "in vec2 uv;out vec4 o;uniform sampler2D cat,far,shade;uniform vec2 u,px;uniform int ss,inkRim;uniform float lod;" + Ink + "float L(vec3 c){return dot(c,vec3(.3,.59,.11));}" +
            "void main(){float a=0;vec3 c=vec3(0);float n=float(ss*ss),inner=1.;for(int i=0;i<8;i++){float t=float(i)*.785398;inner=min(inner,textureLod(cat,uv+u*.017*vec2(cos(t),sin(t)),lod).a);}" +
            "for(int y=0;y<ss;y++)for(int x=0;x<ss;x++){vec2 q=uv+(vec2(x,y)+.5-float(ss)*.5)*px;vec4 k=textureLod(cat,q,0.);if(k.a<.5)continue;float z=textureLod(far,q,0.).r,j=0.;" +
            "if(inner>.01)for(int i=0;i<12;i++){float t=float(i)*.523599;float w=textureLod(far,q+u*.0085*vec2(cos(t),sin(t)),0.).r;if(w<50.)j=max(j,w-z);}float s=smoothstep(.035,.10,j)*inner;vec3 e=inkRim>0?line():(L(k.rgb)<.25?k.rgb+.169:k.rgb*.72);c+=mix(k.rgb,e,s);a+=1.;}" +
            "if(a>0.)c/=a;a/=n;float rim=a,ink=a;float rr=inkRim>0?.048:.0352;" +
            "for(int i=0;i<40;i++){float t=float(i)*.15708;vec2 v=vec2(cos(t),sin(t))*u;rim=max(rim,rimAt(uv+v*rr));if((i&3)==0)rim=max(rim,rimAt(uv+v*(rr*.55)));if(inkRim>0){ink=max(ink,inkAt(uv+v*.0205));if((i&3)==0)ink=max(ink,inkAt(uv+v*.0105));}}" +
            "float sh=texture(shade,uv).r*.26;vec3 r=vec3(.21,.19,.185)*sh*(1.-rim)+vec3(1)*rim;float al=sh+rim*(1.-sh);" +
            "if(inkRim>0){r=r*(1.-ink)+line()*ink;al=al*(1.-ink)+ink;}" +
            "o=vec4(r*(1.-a)+c*a,al*(1.-a)+a);}";

        const string MixFastF = "in vec2 uv;out vec4 o;uniform sampler2D cat,far;uniform vec2 u,px;uniform int ss,inkRim;uniform float lod;" + Ink + "float L(vec3 c){return dot(c,vec3(.3,.59,.11));}" +
            "void main(){float a=0;vec3 c=vec3(0);float n=float(ss*ss);" +
            "for(int y=0;y<ss;y++)for(int x=0;x<ss;x++){vec2 q=uv+(vec2(x,y)+.5-float(ss)*.5)*px;vec4 k=textureLod(cat,q,0.);if(k.a<.5)continue;c+=k.rgb;a+=1.;}" +
            "if(a>0.)c/=a;a/=n;" +
            "if(a>.5){float z=textureLod(far,uv,0.).r,j=0.,inner=1.;for(int i=0;i<8;i++){float t=float(i)*.785398;vec2 d=vec2(cos(t),sin(t))*u;inner=min(inner,textureLod(cat,uv+d*.017,lod).a);float w=textureLod(far,uv+d*.0085,0.).r;if(w<50.)j=max(j,w-z);}float s=smoothstep(.04,.11,j)*inner;vec3 e=inkRim>0?line():(L(c)<.25?c+.169:c*.72);c=mix(c,e,s);}" +
            "float rim=a,ink=a;float rr=inkRim>0?.048:.0352;" +
            "for(int i=0;i<16;i++){float t=float(i)*.392699;vec2 v=vec2(cos(t),sin(t))*u;rim=max(rim,rimAt(uv+v*rr));if(inkRim>0)ink=max(ink,inkAt(uv+v*.0205));}" +
            "vec3 r=vec3(1)*rim;float al=rim;" +
            "if(inkRim>0){r=r*(1.-ink)+line()*ink;al=al*(1.-ink)+ink;}" +
            "o=vec4(r*(1.-a)+c*a,al*(1.-a)+a);}";

        static readonly float[] Zero4 = { 0f, 0f, 0f, 0f }, FarClear = { 100f, 0f, 0f, 0f };
        readonly Body body; readonly int cat, shade, blur, mix, mixFast, vao, empty, dittoVao, dittoTriCount;
        readonly int uCatBone, uCatTurn, uCatShift, uCatDark, uCatBase, uCatMark, uCatMark2, uCatEye, uCatPat, uCatBib, uCatShad;
        readonly int uShBone, uShTurn, uShShift, uBlFlip, uBlT, uBlD;
        readonly int uMxFlip, uMxCat, uMxFar, uMxShade, uMxU, uMxPx, uMxSs, uMxInk, uMxLod;
        readonly int uMfFlip, uMfCat, uMfFar, uMfU, uMfPx, uMfSs, uMfInk, uMfLod;
        readonly float[] rows, dittoPose; readonly bool[] faceBone; readonly int fbCat, fbA, fbB; int tCat, tFar, tA, tB, depth, w, h, ss;
        public int Width { get { return w; } } public int Height { get { return h; } }
        public LiveCat(Body b)
        {
            body = b; rows = new float[192 * 4]; dittoPose = new float[b.PoseSize];
            faceBone = new bool[b.Bones.Length];
            for (int i = 0; i < b.Bones.Length; i++) { var n = b.Bones[i]; faceBone[i] = n.StartsWith("eye") || n.StartsWith("pup") || n.StartsWith("mouth"); }
            cat = b.Id=="shin" ? ShinProgram(b) : GL.Program(CatV, CatF); shade = GL.Program(ShV, ShF); blur = GL.Program(QuadV, BlurF); mix = GL.Program(QuadV, MixF); mixFast = GL.Program(QuadV, MixFastF);
            uCatBone = GL.Location(cat, "bone"); uCatTurn = GL.Location(cat, "turn"); uCatShift = GL.Location(cat, "shift"); uCatDark = GL.Location(cat, "dark");
            uCatBase = GL.Location(cat, "base"); uCatMark = GL.Location(cat, "mark"); uCatMark2 = GL.Location(cat, "mark2"); uCatEye = GL.Location(cat, "eye");
            uCatPat = GL.Location(cat, "pattern"); uCatBib = GL.Location(cat, "bib"); uCatShad = GL.Location(cat, "shading");
            uShBone = GL.Location(shade, "bone"); uShTurn = GL.Location(shade, "turn"); uShShift = GL.Location(shade, "shift");
            uBlFlip = GL.Location(blur, "flip"); uBlT = GL.Location(blur, "t"); uBlD = GL.Location(blur, "d");
            uMxFlip = GL.Location(mix, "flip"); uMxCat = GL.Location(mix, "cat"); uMxFar = GL.Location(mix, "far"); uMxShade = GL.Location(mix, "shade");
            uMxU = GL.Location(mix, "u"); uMxPx = GL.Location(mix, "px"); uMxSs = GL.Location(mix, "ss"); uMxInk = GL.Location(mix, "inkRim"); uMxLod = GL.Location(mix, "lod");
            uMfFlip = GL.Location(mixFast, "flip"); uMfCat = GL.Location(mixFast, "cat"); uMfFar = GL.Location(mixFast, "far");
            uMfU = GL.Location(mixFast, "u"); uMfPx = GL.Location(mixFast, "px"); uMfSs = GL.Location(mixFast, "ss"); uMfInk = GL.Location(mixFast, "inkRim"); uMfLod = GL.Location(mixFast, "lod");
            GL.GenVao(1, out empty); GL.GenVao(1, out vao); GL.BindVao(vao);
            var m = Dressed(null); triCount = m.Tris.Length; vertBuf = GL.Buffer(0x8892, m.Verts, m.Verts.Length * 4); int st = Body.Vert * 4; int[] size = { 3, 4, 2, 4 }, at = { 0, 12, 28, 36 }; for (int i = 0; i < 4; i++) { GL.EnableAttr(i); GL.AttrPointer(i, size[i], 0x1406, false, st, (IntPtr)at[i]); }
            boneBuf = GL.Buffer(0x8892, m.BoneOf, m.BoneOf.Length); GL.EnableAttr(4); GL.AttrIPointer(4, 4, 0x1401, 0, IntPtr.Zero); triBuf = GL.Buffer(0x8893, m.Tris, m.Tris.Length * 4); GL.BindVao(0);
            BuildDittoFace(b, out dittoVao, out dittoTriCount);
            GL.GenFb(1, out fbCat); GL.GenFb(1, out fbA); GL.GenFb(1, out fbB); GL.GenRb(1, out depth);
        }

        int triCount, vertBuf, boneBuf, triBuf; string worn = "";
        Mesh Dressed(Look look) { return body.Wardrobe == null ? new Mesh { Verts = body.Verts, BoneOf = body.BoneOf, Tris = body.Tris } : body.Wardrobe.Dress(body, look); }
        /// <summary>Sends a changed look to the graphics card. Costs nothing while the look stays the same.</summary>
        void Wear(Look look)
        {
            if (body.Wardrobe == null) return; string want = look == null ? "" : look.ToString(); if (want == worn) return; worn = want;
            var m = Dressed(look); triCount = m.Tris.Length; GL.BindVao(vao);
            GL.Fill(0x8892, vertBuf, m.Verts, m.Verts.Length * 4); GL.Fill(0x8892, boneBuf, m.BoneOf, m.BoneOf.Length); GL.Fill(0x8893, triBuf, m.Tris, m.Tris.Length * 4); GL.BindVao(0);
        }

        /// <summary>Builds a flush 3D '• ‿ •' Ditto face overlay raycast directly onto this character's rest head mesh and bound to its head bone.</summary>
        void BuildDittoFace(Body b, out int outVao, out int outTris)
        {
            outVao = 0; outTris = 0;
            if (b.Id == "ditto" || b.Head < 0) return;
            float ex = .118f, ez = .628f, mz = .556f, mw = .088f, er = .018f, sr = .0076f, lift = .012f;
            float matId = b.Id == "cat" ? 4f : 6f;
            if (b.Id == "cat") { ex = .094f; ez = .672f; mz = .602f; mw = .072f; er = .0175f; sr = .0075f; lift = .014f; }
            else if (b.Id == "nyaoha") { ex = .104f; ez = .660f; mz = .576f; mw = .074f; er = .0175f; sr = .0072f; lift = .013f; }
            else if (b.Id == "rowlet") { ex = .138f; ez = .618f; mz = .532f; mw = .098f; er = .0185f; sr = .0076f; lift = .013f; }
            else if (b.Id == "pikachu") { ex = .118f; ez = .662f; mz = .554f; mw = .076f; er = .0185f; sr = .0076f; lift = .013f; }
            else if (b.Id == "momonga") { ex = .130f; ez = .658f; mz = .562f; mw = .086f; er = .0185f; sr = .0076f; lift = .013f; }
            else if (b.Id == "ciko") { ex = .138f; ez = .668f; mz = .560f; mw = .092f; er = .0190f; sr = .0078f; lift = .013f; }
            else if (b.Id == "iora" || b.Id == "rera") { ex = .096f; ez = .800f; mz = .728f; mw = .070f; er = .0170f; sr = .0070f; lift = .013f; }
            else if (b.Id == "shin") { ex = .112f; ez = .962f; mz = .842f; mw = .092f; er = .020f; sr = .0082f; lift = .016f; }

            var vlist = new List<float>(); var blist = new List<byte>(); var tlist = new List<int>();
            byte hb = (byte)b.Head;
            // Pre-collect non-face triangles covering the front head window for fast exact surface raycast
            var ftris = new List<int>();
            for (int i = 0; i < b.Tris.Length; i += 3)
            {
                int i0 = b.Tris[i], i1 = b.Tris[i + 1], i2 = b.Tris[i + 2];
                if (faceBone[b.BoneOf[i0 * 4]] || faceBone[b.BoneOf[i1 * 4]] || faceBone[b.BoneOf[i2 * 4]]) continue;
                float z0 = b.Verts[i0 * Body.Vert + 2], z1 = b.Verts[i1 * Body.Vert + 2], z2 = b.Verts[i2 * Body.Vert + 2];
                if (Math.Max(z0, Math.Max(z1, z2)) < mz - .12f || Math.Min(z0, Math.Min(z1, z2)) > ez + .12f) continue;
                ftris.Add(i0); ftris.Add(i1); ftris.Add(i2);
            }
            Func<float, float, float, float[]> proj = delegate(float px, float pz, float off)
            {
                float bestY = 1e9f, nx = 0, ny = -1, nz = 0;
                for (int i = 0; i < ftris.Count; i += 3)
                {
                    int a = ftris[i] * Body.Vert, c = ftris[i + 1] * Body.Vert, d = ftris[i + 2] * Body.Vert;
                    float ax = b.Verts[a], ay = b.Verts[a + 1], az = b.Verts[a + 2];
                    float bx = b.Verts[c], by = b.Verts[c + 1], bz = b.Verts[c + 2];
                    float cx = b.Verts[d], cy = b.Verts[d + 1], cz = b.Verts[d + 2];
                    // 2D barycentric test in XZ plane for ray (px, -inf, pz) -> +Y
                    float v0x = cx - ax, v0z = cz - az, v1x = bx - ax, v1z = bz - az, v2x = px - ax, v2z = pz - az;
                    float den = v0x * v1z - v1x * v0z;
                    if (Math.Abs(den) < 1e-9f) continue;
                    float u = (v2x * v1z - v1x * v2z) / den, v = (v0x * v2z - v2x * v0z) / den;
                    if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                    float y = ay + u * (cy - ay) + v * (by - ay);
                    if (y < bestY)
                    {
                        bestY = y;
                        float e1x = bx - ax, e1y = by - ay, e1z = bz - az, e2x = cx - ax, e2y = cy - ay, e2z = cz - az;
                        float tx = e1y * e2z - e1z * e2y, ty = e1z * e2x - e1x * e2z, tz = e1x * e2y - e1y * e2x;
                        if (ty > 0) { tx = -tx; ty = -ty; tz = -tz; }
                        float len = (float)Math.Sqrt(tx * tx + ty * ty + tz * tz);
                        if (len > 1e-6f) { nx = tx / len; ny = ty / len; nz = tz / len; }
                    }
                }
                if (bestY > 100f) bestY = -.40f;
                // Blend surface normal slightly toward -Y for uniform lift without grazing stretch
                float lx = nx * .55f, ly = ny * .55f - .45f, lz = nz * .55f;
                float ll = (float)Math.Sqrt(lx * lx + ly * ly + lz * lz);
                return new[] { px + lx / ll * off, bestY + ly / ll * off, pz + lz / ll * off };
            };
            Func<float[], int> addV = delegate(float[] p)
            {
                int id = vlist.Count / Body.Vert;
                vlist.Add(p[0]); vlist.Add(p[1]); vlist.Add(p[2]);
                vlist.Add(-.05f); vlist.Add(-.05f); vlist.Add(-.05f); vlist.Add(-.05f); vlist.Add(-.05f); vlist.Add(matId);
                vlist.Add(1f); vlist.Add(0f); vlist.Add(0f); vlist.Add(0f);
                blist.Add(hb); blist.Add(0); blist.Add(0); blist.Add(0);
                return id;
            };
            Action<float, float, float, float, int> addDisc = delegate(float cx, float cz, float rx, float rz, int seg)
            {
                int vc = addV(proj(cx, cz, lift));
                int first = vlist.Count / Body.Vert;
                for (int i = 0; i < seg; i++)
                {
                    double a = 2 * Math.PI * i / seg;
                    addV(proj(cx + (float)Math.Cos(a) * rx, cz + (float)Math.Sin(a) * rz, lift));
                }
                for (int i = 0; i < seg; i++) { tlist.Add(vc); tlist.Add(first + i); tlist.Add(first + (i + 1) % seg); }
            };
            // Two crisp Ditto dot eyes ('•   •')
            addDisc(-ex, ez, er, er * 1.05f, 18);
            addDisc( ex, ez, er, er * 1.05f, 18);
            // Smooth curved Ditto smile ('‿') with rounded caps
            int steps = 18;
            var pts = new float[steps + 1][];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1f - t;
                float sx = u * u * (-mw) + t * t * mw;
                float sz = u * u * (mz + .012f) + 2 * u * t * (mz - .022f) + t * t * (mz + .012f);
                pts[i] = new[] { sx, sz };
            }
            for (int i = 0; i < steps; i++)
            {
                float dx = pts[i + 1][0] - pts[i][0], dz = pts[i + 1][1] - pts[i][1];
                float dl = (float)Math.Sqrt(dx * dx + dz * dz);
                float ox = -dz / dl * sr, oz = dx / dl * sr;
                int v0 = addV(proj(pts[i][0] + ox, pts[i][1] + oz, lift));
                int v1 = addV(proj(pts[i][0] - ox, pts[i][1] - oz, lift));
                int v2 = addV(proj(pts[i + 1][0] - ox, pts[i + 1][1] - oz, lift));
                int v3 = addV(proj(pts[i + 1][0] + ox, pts[i + 1][1] + oz, lift));
                tlist.Add(v0); tlist.Add(v1); tlist.Add(v2); tlist.Add(v0); tlist.Add(v2); tlist.Add(v3);
            }
            addDisc(pts[0][0], pts[0][1], sr, sr, 10);
            addDisc(pts[steps][0], pts[steps][1], sr, sr, 10);

            var va = vlist.ToArray(); var ba = blist.ToArray(); var ta = tlist.ToArray();
            outTris = ta.Length;
            GL.GenVao(1, out outVao); GL.BindVao(outVao);
            GL.Buffer(0x8892, va, va.Length * 4); int st = Body.Vert * 4; int[] size = { 3, 4, 2, 4 }, at = { 0, 12, 28, 36 };
            for (int i = 0; i < 4; i++) { GL.EnableAttr(i); GL.AttrPointer(i, size[i], 0x1406, false, st, (IntPtr)at[i]); }
            GL.Buffer(0x8892, ba, ba.Length); GL.EnableAttr(4); GL.AttrIPointer(4, 4, 0x1401, 0, IntPtr.Zero);
            GL.Buffer(0x8893, ta, ta.Length * 4); GL.BindVao(0);
        }
        public static void Tex(ref int t, int format, int w, int h, int kind, bool smooth, bool mips)
        {
            if (t != 0) GL.glDeleteTextures(1, ref t); GL.glGenTextures(1, out t); GL.glBindTexture(0xDE1, t); GL.glTexImage2D(0xDE1, 0, format, w, h, 0, 0x1908, kind, IntPtr.Zero);
            GL.glTexParameteri(0xDE1, 0x2801, mips ? 0x2703 : smooth ? 0x2601 : 0x2600); GL.glTexParameteri(0xDE1, 0x2800, smooth ? 0x2601 : 0x2600); GL.glTexParameteri(0xDE1, 0x2802, 0x812F); GL.glTexParameteri(0xDE1, 0x2803, 0x812F);
        }
        void Fit(int nw, int nh, bool shading)
        {
            int wantSs = !shading ? 2 : nw > 1300 ? 2 : nw > 700 ? 3 : 4;
            if (w == nw && h == nh && ss == wantSs) return; w = nw; h = nh; ss = wantSs; int W = w * ss, H = h * ss;
            Tex(ref tCat, 0x8058, W, H, 0x1401, true, true); Tex(ref tFar, 0x822E, W, H, 0x1406, false, false); Tex(ref tA, 0x8229, w, h, 0x1401, true, false); Tex(ref tB, 0x8229, w, h, 0x1401, true, false);
            GL.BindRb(0x8D41, depth); GL.RbStorage(0x8D41, 0x81A6, W, H); GL.BindFb(0x8D40, fbCat); GL.FbTexture(0x8D40, 0x8CE0, 0xDE1, tCat, 0); GL.FbTexture(0x8D40, 0x8CE1, 0xDE1, tFar, 0); GL.FbRb(0x8D40, 0x8D00, 0x8D41, depth); GL.DrawBuffers(2, new[] { 0x8CE0, 0x8CE1 });
            if (GL.CheckFramebuffer(0x8D40) != 0x8CD5) throw new NotSupportedException("framebuffer");
            GL.BindFb(0x8D40, fbA); GL.FbTexture(0x8D40, 0x8CE0, 0xDE1, tA, 0); GL.BindFb(0x8D40, fbB); GL.FbTexture(0x8D40, 0x8CE0, 0xDE1, tB, 0);
        }
        static void Colour(int loc, int c) { if (loc >= 0) GL.Uniform3f(loc, (c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); }
        static void Unit(int loc, int slot, int tex) { GL.Active(0x84C0 + slot); GL.glBindTexture(0xDE1, tex); if (loc >= 0) GL.Uniform1i(loc, slot); }

        /// <summary>angle: 0 faces you, + turns to screen right. unit: pixels per art unit. The floor point lands exactly on x, y (from the top left), fractions of a pixel included.</summary>
        public void Draw(float[] pose, double angle, Coat coat, float unit, double x, double y, int target, int screenHeight, bool dittoFace = false, bool shading = true)
        {
            Fit((int)Math.Ceiling(2 * Side * unit), (int)Math.Ceiling((Up + Down) * unit), shading); double left = x - w / 2.0, bottom = screenHeight - y - Down * (h / (Up + Down)); int ix = (int)Math.Floor(left), iy = (int)Math.Floor(bottom);
            float[] usePose = pose;
            if (dittoFace && dittoVao != 0)
            {
                Array.Copy(pose, dittoPose, pose.Length);
                for (int i = 0; i < faceBone.Length; i++) if (faceBone[i]) { int o = i * 10; dittoPose[o + 7] = 0.0001f; dittoPose[o + 8] = 0.0001f; dittoPose[o + 9] = 0.0001f; }
                usePose = dittoPose;
            }
            Wear(coat.Look); body.Skin(usePose, rows); GL.glDisable(0xBE2);
            float ca = (float)Math.Cos(angle), sa = (float)Math.Sin(angle), sx = (float)(left - ix) / unit, sy = (float)(bottom - iy) / unit;

            // Main character pass
            GL.Use(cat); GL.Uniform4fv(uCatBone, 192, rows); GL.Uniform2f(uCatTurn, ca, sa); GL.Uniform2f(uCatShift, sx, sy);
            if (uCatDark >= 0) GL.Uniform1i(uCatDark, coat.Id == "darkLink" ? 1 : 0);
            Colour(uCatBase, coat.Base); Colour(uCatMark, coat.Mark); Colour(uCatMark2, coat.Mark2); Colour(uCatEye, coat.Eye);
            GL.Uniform1i(uCatPat, (int)coat.Pattern); GL.Uniform1i(uCatBib, coat.White ? 1 : 0);
            if (uCatShad >= 0) GL.Uniform1i(uCatShad, shading ? 1 : 0);
            GL.BindFb(0x8D40, fbCat); GL.glViewport(0, 0, w * ss, h * ss); GL.glEnable(0xB71); GL.ClearBufferfv(0x1800, 0, Zero4); GL.ClearBufferfv(0x1800, 1, FarClear); GL.glClear(0x100);
            GL.BindVao(vao); GL.glDrawElements(4, triCount, 0x1405, IntPtr.Zero);
            if (dittoFace && dittoVao != 0) { GL.BindVao(dittoVao); GL.glDrawElements(4, dittoTriCount, 0x1405, IntPtr.Zero); }

            // Shadow + separable Gaussian blur only when Shading is enabled (skipping cuts GPU load dramatically on laggy PCs!)
            if (shading)
            {
                GL.Use(shade); GL.Uniform4fv(uShBone, 192, rows); GL.Uniform2f(uShTurn, ca, sa); GL.Uniform2f(uShShift, sx, sy);
                GL.glDisable(0xB71); GL.BindFb(0x8D40, fbA); GL.glViewport(0, 0, w, h); GL.ClearBufferfv(0x1800, 0, Zero4);
                GL.BindVao(vao); GL.glDrawElements(4, triCount, 0x1405, IntPtr.Zero);
                GL.BindVao(empty); GL.Use(blur); GL.Uniform1f(uBlFlip, 1); float s = Math.Max(.3f, .0135f * unit);
                for (int i = 0; i < 2; i++) { GL.BindFb(0x8D40, i == 0 ? fbB : fbA); Unit(uBlT, 0, i == 0 ? tA : tB); GL.Uniform2f(uBlD, i == 0 ? s / w : 0, i == 0 ? 0 : s / h); GL.glDrawArrays(4, 0, 3); }
            }
            else { GL.glDisable(0xB71); GL.BindVao(empty); }

            GL.Active(0x84C0); GL.glBindTexture(0xDE1, tCat); GL.Mipmap(0xDE1);
            int inkMode = coat.Id == "darkLink" ? 2 : body.Id == "ciko" ? 3 : body.Id == "iora" || body.Id == "rera" ? 4 : body.InkRim ? 1 : 0;
            float lod = (float)Math.Log(ss, 2);
            if (shading)
            {
                GL.Use(mix); GL.Uniform1f(uMxFlip, -1); Unit(uMxCat, 0, tCat); Unit(uMxFar, 1, tFar); Unit(uMxShade, 2, tA);
                GL.Uniform2f(uMxU, unit / w, unit / h); GL.Uniform2f(uMxPx, 1f / (w * ss), 1f / (h * ss)); GL.Uniform1i(uMxSs, ss); GL.Uniform1i(uMxInk, inkMode); GL.Uniform1f(uMxLod, lod);
            }
            else
            {
                GL.Use(mixFast); GL.Uniform1f(uMfFlip, -1); Unit(uMfCat, 0, tCat); Unit(uMfFar, 1, tFar);
                GL.Uniform2f(uMfU, unit / w, unit / h); GL.Uniform2f(uMfPx, 1f / (w * ss), 1f / (h * ss)); GL.Uniform1i(uMfSs, ss); GL.Uniform1i(uMfInk, inkMode); GL.Uniform1f(uMfLod, lod);
            }
            GL.BindFb(0x8D40, target); GL.glViewport(ix, screenHeight - iy - h, w, h); GL.glEnable(0xBE2); GL.glBlendFunc(1, 0x303); GL.glDrawArrays(4, 0, 3); GL.BindVao(0);
        }
    }
}
