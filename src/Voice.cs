using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace MeowCursor
{
    /// <summary>Plays her sounds on a thread of its own, one at a time, so a slow sound card never makes the cat stutter.</summary>
    sealed class Voice
    {
        // how many versions of each sound assets/voice.bin holds is found out when it is read
        readonly Dictionary<string, List<byte[]>> sounds = new Dictionary<string, List<byte[]>>(); readonly Random rnd = new Random(); readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();
        readonly object gate = new object(); string next, character = "cat"; bool purr, quit; int level = 60; GCHandle pin;

        public Voice()
        {
                using (var stream=typeof(Voice).Assembly.GetManifestResourceStream("momonga-iyada.wav"))
                using (var reader=new BinaryReader(stream))
                    sounds["momonga:iyada"]=new List<byte[]> { reader.ReadBytes((int)stream.Length) };
            using (var r = new BinaryReader(typeof(Voice).Assembly.GetManifestResourceStream("voice.bin")))
                for (int n = r.ReadUInt16(); n > 0; n--) { string name = r.ReadString(); var wav = r.ReadBytes(r.ReadInt32()); List<byte[]> l; if (!sounds.TryGetValue(name, out l)) sounds[name] = l = new List<byte[]>(); l.Add(wav); }
        }
        public IEnumerable<string> Names { get { return sounds.Keys; } }
        /// <summary>0 is silent, 100 is loud.</summary>
        public int Level { set { lock (gate) { if (level == value) return; level = value; Monitor.Pulse(gate); } } }
        public string Character { set { string v = value == "usagiGreen" ? "usagi" : value == "ciko" ? "cat" : value ?? "cat"; lock (gate) { if (character == v) return; character = v; Monitor.Pulse(gate); } } }
        public void Play(string name) { lock (gate) { if (level > 0) { next = name; Monitor.Pulse(gate); } } }
        public void Purr(bool on) { lock (gate) { if (purr != on) { purr = on; Monitor.Pulse(gate); } } }
        public void Start() { new Thread(Run) { IsBackground = true, Name = "voice" }.Start(); }
        public void Stop() { lock (gate) { quit = true; Monitor.Pulse(gate); } }

        void Run()
        {
            int purring = 0;                                    // the loudness the purr is looping at
            while (true)
            {
                string play, ch; int at; bool loop;
                lock (gate) { while (!quit && next == null && (purr && character == "cat" && level > 0 ? level : 0) == purring) Monitor.Wait(gate); if (quit) break; play = next; next = null; ch = character; at = level; loop = purr && ch == "cat" && at > 0; }
                if (play != null && at > 0)
                {
                    var wav = Pick(ch == "cat" ? play : ch + ":" + play);
                    if (wav != null) { Send(wav, at, false); purring = loop ? purring : 0; if (loop) { Thread.Sleep(700); purring = 0; } }
                }
                else if (loop) { Send(sounds["purr"][0], at, true); purring = at; }
                else { Send(null, 0, false); purring = 0; }
            }
            Send(null, 0, false);
        }
        byte[] Pick(string name)
        {
            List<byte[]> l; if (!sounds.TryGetValue(name, out l)) return null; int was, i = rnd.Next(l.Count); if (l.Count > 1 && lastPick.TryGetValue(name, out was) && was == i) i = (i + 1) % l.Count;
            lastPick[name] = i; return l[i];
        }
        void Send(byte[] wav, int loud, bool loop)
        {
#if MAC
            Speaker.Play(wav == null ? null : Scale(wav, loud), loop);
#else
            Native.PlaySound(IntPtr.Zero, IntPtr.Zero, 0); if (pin.IsAllocated) pin.Free(); if (wav == null) return;
            pin = GCHandle.Alloc(Scale(wav, loud), GCHandleType.Pinned); Native.PlaySound(pin.AddrOfPinnedObject(), IntPtr.Zero, 0x4 | 0x1 | 0x2 | (loop ? 0x8u : 0));      // memory, async, no default beep
#endif
        }
        public static byte[] Scale(byte[] wav, int loud)
        {
            var b = (byte[])wav.Clone(); double k = Math.Pow(Math.Max(0, Math.Min(100, loud)) / 100.0, 1.6);
            for (int i = 44; i + 1 < b.Length; i += 2) { int v = (int)((short)(b[i] | b[i + 1] << 8) * k); b[i] = (byte)v; b[i + 1] = (byte)(v >> 8); }
            return b;
        }
    }
}
