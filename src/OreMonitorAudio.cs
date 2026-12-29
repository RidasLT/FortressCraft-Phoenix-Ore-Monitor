using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ridas.OreMonitor
{
    // Main thread only. A few pooled 3D voices serve every monitor, nearest first. A monitor owns no AudioSource,
    // so it can never overlap itself and distant monitors cost one distance check ten times a second.
    public sealed class OreMonitorAudio : IDisposable
    {
        const float ScanEvery = .1f, KeepLead = .5f; // seconds; metres a playing monitor may be farther than its rival
        public sealed class Emitter
        {
            public Vector3 Position;
            internal OreMonitorState State;
            internal float Start, Rank; // time of the first signal; distance, smaller goes first
            internal int Beat;          // index of the last signal interval that was handled
            internal Voice Voice;
        }
        internal sealed class Voice { public AudioSource Source; public Emitter Owner; public bool Wanted; public float Gain, RetryAfter; }

        readonly AudioClip[] clips;
        readonly GameObject root;
        readonly Voice[] voices = new Voice[OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals];
        readonly HashSet<Emitter> emitters = new HashSet<Emitter>();
        readonly List<Emitter> near = new List<Emitter>();
        float nextScan;

        public OreMonitorAudio(AudioClip[] clips, Transform parent, Action<AudioSource> route)
        {
            this.clips = clips;
            root = new GameObject("OreMonitor sound");
            root.transform.SetParent(parent, false);
            for (int i = 0; i < voices.Length; i++)
            {
                var go = new GameObject("Voice " + i);
                go.transform.SetParent(root.transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 1; s.dopplerLevel = 0;
                s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = OreMonitorSettings.SoundFullUntil; // exactly zero at maxDistance
                s.bypassReverbZones = true; // cave reverb would carry a sound past its range
                s.priority = 160;           // the game's own sounds go first
                route(s);
                voices[i] = new Voice { Source = s };
            }
        }
        public Emitter Add(Vector3 position, OreMonitorState state)
        {
            // Loaded together, heard apart: every monitor starts at its own point of the interval.
            state=OreMonitorSettings.SoundFor(state);
            nextScan=Time.time;
            float interval = state==OreMonitorState.Neutral ? 0 : OreMonitorSettings.Of(state).Interval;
            var e = new Emitter { Position = position, State = state, Start = Time.time - UnityEngine.Random.value * interval };
            emitters.Add(e);
            return e;
        }
        // The old sound stops at once, the new one follows in the same frame's update.
        public void Set(Emitter e, OreMonitorState state, float now)
        {
            state=OreMonitorSettings.SoundFor(state);
            if(e.State==state && state==OreMonitorState.Active) return; // SCANNING -> ACTIVE
            Stop(e);
            e.State = state; e.Start = now; e.Beat = -1;
            nextScan = now;
        }
        public void Remove(Emitter e)
        {
            Stop(e);
            emitters.Remove(e);
        }
        static void Stop(Emitter e)
        {
            if (e.Voice != null) Free(e.Voice);
        }
        static void Free(Voice v)
        {
            v.Source.Stop();
            v.Source.clip = null;
            v.Owner.Voice = null; v.Owner = null;
        }
        public void Update(Vector3 ear, float now, float step)
        {
            foreach (var v in voices)
            {
                if (v.Owner == null) continue;
                if (v.Source.loop)
                {
                    // If Unity stopped a pooled source (suspend/reset), reclaim it on the next scan.
                    if(!v.Source.isPlaying && !AudioListener.pause && v.Gain>0 && now>=v.RetryAfter && Time.timeScale>0)
                    { Free(v); nextScan=now; continue; }
                    v.Gain = Mathf.MoveTowards(v.Gain, v.Wanted ? 1 : 0, step / OreMonitorSettings.LoopFade);
                    v.Source.volume = OreMonitorSettings.Of(v.Owner.State).Volume * v.Gain;
                    if (v.Gain == 0 && !v.Wanted) Free(v);
                }
                else if (!v.Source.isPlaying && !AudioListener.pause) Free(v);
            }
            if (now < nextScan && nextScan - now <= ScanEvery) return;
            nextScan = now + ScanEvery;

            near.Clear();
            foreach (var e in emitters)
            {
                if(e.State==OreMonitorState.Neutral) continue;
                float d = Vector3.Distance(e.Position, ear);
                if (d < OreMonitorSettings.Of(e.State).Range) { e.Rank = e.Voice != null ? d - KeepLead : d; near.Add(e); }
                else e.Beat = Interval(e, now); // passes unheard
            }
            near.Sort((a, b) => a.Rank.CompareTo(b.Rank));
            foreach (var v in voices) v.Wanted = false;
            int loops = 0, signals = 0;
            foreach (var e in near)
            {
                if (OreMonitorSettings.Of(e.State).Interval <= 0)
                {
                    if (loops++ < OreMonitorSettings.MaxLoops && (e.Voice != null || Play(e))) e.Voice.Wanted = true;
                    continue;
                }
                int beat = Interval(e, now);
                if (beat == e.Beat) continue;
                // Without a free voice the signal waits for the next scan. Beyond the limit it is skipped.
                if (signals++ >= OreMonitorSettings.MaxSignals || e.Voice != null || Play(e)) e.Beat = beat;
            }
        }
        static int Interval(Emitter e, float now)
        {
            float interval = OreMonitorSettings.Of(e.State).Interval;
            return interval > 0 ? Mathf.FloorToInt((now - e.Start) / interval) : 0;
        }
        bool Play(Emitter e)
        {
            foreach (var v in voices)
            {
                if (v.Owner != null) continue;
                var set = OreMonitorSettings.Of(e.State);
                var s = v.Source;
                v.Owner = e; e.Voice = v;
                s.transform.position = e.Position;
                s.clip = clips[(int)e.State];
                s.loop = set.Interval <= 0;
                s.priority=s.loop?128:160;
                s.maxDistance = set.Range;
                v.Gain = s.loop ? .1f : 1;
                s.volume = set.Volume * v.Gain;
                // Neighbouring loops must not run in phase.
                s.timeSamples = s.loop ? UnityEngine.Random.Range(0, s.clip.samples) : 0;
                s.Play(); v.RetryAfter=Time.time+.25f;
                return true;
            }
            return false;
        }
        public void Dispose()
        {
            foreach (var v in voices) if (v.Owner != null) Free(v);
            emitters.Clear();
            if (root) Object.Destroy(root);
        }
    }
}
