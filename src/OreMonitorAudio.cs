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
        readonly Action<AudioSource> route;
        AudioListener listener;
        float nextListenerSearch;
        readonly bool[] reported = new bool[OreMonitorSettings.States.Length];
        public Vector3 ListenerPosition(Vector3 camera)
        {
            if(listener && listener.isActiveAndEnabled) return listener.transform.position;
            if(Time.unscaledTime>=nextListenerSearch)
            {
                nextListenerSearch=Time.unscaledTime+2;
                foreach(var candidate in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                    if(candidate.isActiveAndEnabled) { listener=candidate; return listener.transform.position; }
            }
            return camera;
        }
        readonly Voice[] voices = new Voice[OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals];
        readonly HashSet<Emitter> emitters = new HashSet<Emitter>();
        readonly List<Emitter> near = new List<Emitter>();
        float nextScan, nextSignal;

        public OreMonitorAudio(AudioClip[] clips, Transform parent, Action<AudioSource> route)
        {
            this.clips = clips; this.route=route;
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
                s.priority = 64;            // before the machines of the game (128), or a loud factory would leave no voice for an alarm
                voices[i] = new Voice { Source = s };
            }
        }
        // Silent until Set tells it what to play.
        public Emitter Add(Vector3 position)
        {
            var e = new Emitter { Position = position, State = OreMonitorState.Neutral };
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
                // Phoenix moves the local origin while the world coordinates stay fixed.
                if(v.Source.transform.position!=v.Owner.Position) v.Source.transform.position=v.Owner.Position;
                if(v.Gain>=1 && !reported[(int)v.Owner.State]) Report(v,ear);
                if (v.Source.loop)
                {
                    if(!v.Source.enabled) v.Source.enabled=true;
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
                // Beyond the limit a signal is skipped. Without a free voice, or right after another alarm, it waits for one of the next scans.
                bool skip = signals++ >= OreMonitorSettings.MaxSignals || e.Voice != null;
                if (!skip)
                {
                    if (now < nextSignal || !Play(e)) continue;
                    nextSignal = now + OreMonitorSettings.SignalGap;
                }
                e.Beat = beat;
            }
        }
        // Once per state: what really plays, for the owner's test in the game.
        void Report(Voice v, Vector3 ear)
        {
            var s = v.Source; var set = OreMonitorSettings.Of(v.Owner.State); reported[(int)v.Owner.State] = true;
            Debug.Log(FormattableString.Invariant($"[OreMonitor] First sound {set.Label}: clip {s.clip.name}, {s.clip.length:F2} s, volume {s.volume:F3}, game {AudioListener.volume:F3}, {Vector3.Distance(s.transform.position,ear):F2} m of {set.Range} m, playing {s.isPlaying}, silenced {s.isVirtual}, mixer {(s.outputAudioMixerGroup ? s.outputAudioMixerGroup.name : "none")}"));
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
                s.enabled=true;
                route(s); // resolve gameplay group after clip and 3D settings, including after a device reset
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
