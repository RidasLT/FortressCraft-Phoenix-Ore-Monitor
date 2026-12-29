using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ridas.OreMonitor;
using Unity.Collections;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lab
{
    // Renders the real audio mix offline (AudioRenderer), so nothing is audible while the shipped scheduler, clips and settings are measured.
    public static class AudioTest
    {
        const int Fps = 50;
        static OreMonitorAudio audio; static Transform ear, host; static OreMonitorAssets bank; static int channels, rate, routed; static readonly List<float> level = new List<float>(); static readonly List<float> tape = new List<float>(); static float peak, jump, last; static int most, empty, clipped;
        static readonly List<(float at, AudioSource source, AudioClip clip)> starts = new List<(float, AudioSource, AudioClip)>(); static readonly Dictionary<AudioSource, (AudioClip clip, int at)> sounding = new Dictionary<AudioSource, (AudioClip, int)>(); static readonly HashSet<AudioSource> foreign = new HashSet<AudioSource>();
        static AudioSource[] Sources() => Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(s => !foreign.Contains(s)).ToArray();
        static OreMonitorAudio.Emitter Put(Vector3 at, OreMonitorState state) { var e = audio.Add(at); audio.Set(e, state, Time.time); return e; }
        static int Playing() => Sources().Count(s => s.isPlaying);

        // One picture of the game and its piece of sound
        static IEnumerator Frame(Action step)
        {
            step(); foreach (var s in Sources())
            {
                if (!s.isPlaying) { sounding.Remove(s); continue; }
                if (!sounding.TryGetValue(s, out var was) || was.clip != s.clip || !s.loop && s.timeSamples < was.at) starts.Add((Time.time, s, s.clip)); sounding[s] = (s.clip, s.timeSamples);
            }
            most = Mathf.Max(most, sounding.Count); yield return null;
            int n = AudioRenderer.GetSampleCountForCaptureFrame() * channels; double sum = 0;
            using (var b = new NativeArray<float>(n, Allocator.Temp))
            {
                AudioRenderer.Render(b);
                for (int i = 0; i < n; i++) { sum += (double)b[i] * b[i]; float a = Mathf.Abs(b[i]); peak = Mathf.Max(peak, a); if (a >= 1) clipped++; tape.Add(b[i]); }
                for (int i = 0; i < n; i += channels) { jump = Mathf.Max(jump, Mathf.Abs(b[i] - last)); last = b[i]; }
            }
            // 50 frames a second against a 1024 sample buffer: some frames deliver no samples at all. That is no silence.
            if (n == 0) empty++;
            level.Add(n > 0 ? (float)Math.Sqrt(sum / n) : level.Count > 0 ? level[level.Count - 1] : 0);
        }
        static void Fresh() { level.Clear(); tape.Clear(); peak = jump = 0; most = empty = clipped = 0; }
        static IEnumerator Run(float seconds, Action step = null)
        {
            Fresh(); starts.Clear(); step ??= () => audio.Update(ear.position, Time.time, 1f / Fps); for (int f = Mathf.RoundToInt(seconds * Fps); f > 0; f--) yield return Frame(step);
        }
        static float Rms => tape.Count == 0 ? 0 : (float)Math.Sqrt(tape.Sum(v => (double)v * v) / tape.Count);
        static float Db(float v) => v <= 0 ? -200 : 20 * Mathf.Log10(v);
        static string Say(FormattableString s) => FormattableString.Invariant(s);
        // Seconds at which sound starts after at least one second of silence.
        static List<float> Onsets()
        {
            var o = new List<float>(); int quiet = Fps;
            for (int i = 0; i < level.Count; i++) { if (level[i] > 1e-7f) { if (quiet >= Fps) o.Add(i / (float)Fps); quiet = 0; } else quiet++; }
            return o;
        }
        static void Raw(string name, IEnumerable<float> samples) { var a = samples.ToArray(); var b = new byte[a.Length * 4]; Buffer.BlockCopy(a, 0, b, 0, b.Length); File.WriteAllBytes(Path.Combine(Studio.Arg("-labOut", "."), name), b); }

        public static IEnumerator Go()
        {
            Directory.CreateDirectory(Studio.Arg("-labOut", ".")); Time.captureFramerate = Fps; channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2; rate = AudioSettings.outputSampleRate; AudioSettings.GetDSPBufferSize(out int size, out int count);
            ear = new GameObject("Lab ear").AddComponent<AudioListener>().transform; Result.Check("offline audio renderer", AudioRenderer.Start(), $"{rate} Hz {AudioSettings.speakerMode} buffer {size}x{count}, {AudioSettings.GetConfiguration().numRealVoices} real voices");
            string part = Studio.Arg("-labPart", "all"); bool On(string p) => part == "all" || part.Split('+').Contains(p);
            if (On("scene")) yield return Whole();
            bank = DeviceTest.Load(); host = new GameObject("Lab mod").transform; audio = new OreMonitorAudio(bank.Clips, host, s => { if (s.spatialBlend == 1) routed++; });
            if (On("loop")) yield return Loop();
            if (On("curve")) yield return Curve();
            if (On("signals")) yield return Signals();
            if (On("crowd")) yield return Crowd();
            if (On("rivals")) yield return Rivals();
            audio.Dispose(); yield return null; Result.Check("cleanup removes every AudioSource", Sources().Length == 0, ""); AudioRenderer.Stop(); Time.captureFramerate = 0; bank.Dispose();
        }

        // The mod's own scene from the first frame of a new monitor to the empty deposit. What leaves the mixer is recorded for every state and
        // compared with the owner's original files afterwards (scripts/IVR4/audio_identity.py).
        static IEnumerator Whole()
        {
            var lines = new List<string>(); void Listen(string text, string trace, LogType type) { if (text.StartsWith("[OreMonitor] First sound")) lines.Add(text); } Application.logMessageReceived += Listen;
            using (var stage = new Stage(s => { }))
            {
                bank = stage.Bank; ear.position = new Vector3(0, 0, 1.6f); stage.Eye = ear.position; double t0 = stage.Clock, gone1 = double.PositiveInfinity, gone2 = double.PositiveInfinity;
                var vein = stage.Pit.Add(88, 9000).Machine(107.3, 12); vein.Extra = t => t >= gone2 ? 9000 : t >= gone1 ? 8700 : 0; var v = stage.Place(vein, Vector3.zero); void Step() => stage.Step(1.0 / Fps);
                foreach (var set in Enumerable.Range(0, OreMonitorSettings.States.Length)) { var c = bank.Clips[set]; var pcm = new float[c.samples * c.channels]; bool read = c.GetData(pcm, 0); Raw($"clip_{(OreMonitorState)set}.f32", pcm); Debug.Log(Say($"LAB CLIP {(OreMonitorState)set}: {c.name}, {c.samples} samples, {c.channels} channel, {c.frequency} Hz, {c.length:F2} s, {c.loadType}, read {read}")); }
                AudioSource loop = null; bool same = true, steady = true; int before = 0; double played = 0; var visited = new HashSet<OreMonitorState>(); var previous = OreMonitorState.Neutral;
                foreach (var (state, seconds, enter) in new (OreMonitorState, float, Action)[] {
                    (OreMonitorState.Scanning, 8, () => { }), (OreMonitorState.Active, 8, () => { }), (OreMonitorState.Paused, 7, () => { var m = vein.Machines[0]; vein.Machines[0] = (m.phase, m.units, m.from, stage.Clock); }),
                    (OreMonitorState.Resuming, 6, () => { vein.Machines.Add((4.1, 12, stage.Clock, double.PositiveInfinity)); }), (OreMonitorState.Active, 6, () => { }), // IV.R4
                    (OreMonitorState.LowResource, 4, () => { gone1 = stage.Clock; }), (OreMonitorState.Depleted, 4, () => { gone2 = stage.Clock; }) })
                {
                    // Until the state is there: the loop of SCANNING must run on into ACTIVE, every other change stops the old sound first.
                    starts.Clear(); enter(); int waited = 0, overlap = 0; while (v.State != state && waited++ < Fps * 70)
                    {
                        yield return Frame(Step); overlap = Mathf.Max(overlap, Playing()); if (loop == null) continue; var now = Sources().SingleOrDefault(s => s.isPlaying && s.loop);
                        if (state == OreMonitorState.Active) { same &= now == loop; if (now == loop) { int moved = (loop.timeSamples - before + loop.clip.samples) % loop.clip.samples; before = loop.timeSamples; played += moved; steady &= moved < rate / 10; } }
                    }
                    Fresh(); for (int f = 0; f < seconds * Fps; f++) { yield return Frame(Step); overlap = Mathf.Max(overlap, Playing()); }
                    bool again = !visited.Add(state); string name = again ? state + "AfterResuming" : state.ToString();
                    var source = Sources().Where(s => s.isPlaying).ToArray(); var want = bank.Clips[(int)OreMonitorSettings.SoundFor(state)]; Raw($"out_{name}.f32", tape); string label = (state == OreMonitorState.Scanning ? "SCANNING" : state == OreMonitorState.Resuming ? "RESUMING" : OreMonitorSettings.Of(state).Label) + (again ? " after RESUMING" : "");
                    bool signal = OreMonitorSettings.Of(state).Interval > 0; var clip = signal ? starts.Select(s => s.clip).FirstOrDefault() : source.Length == 1 ? source[0].clip : null; if ((state == OreMonitorState.Scanning || state == OreMonitorState.Resuming) && source.Length == 1) { loop = source[0]; before = loop.timeSamples; same = steady = true; played = 0; }
                    Debug.Log(Say($"LAB SOUND {label}: clip {(clip ? clip.name : "none")}, {rate} Hz, {channels} channels, rms {Db(Rms):F1} dBFS, peak {Db(peak):F1} dBFS, at 1.6 m"));
                    Result.Check($"{label}: the assigned clip plays, alone", clip == want && overlap <= 1 && Rms > 0, $"{(clip ? clip.name : "none")}, at most {overlap} at once");
                    var pool = (AudioSource)null; if (signal) { audio = null; pool = Sources().FirstOrDefault(s => s.clip == want); } else pool = source.FirstOrDefault(); if (pool) Result.Check($"{label}: source volume 100 %, range {OreMonitorSettings.Of(state).Range} m", pool.volume == 1 && pool.maxDistance == OreMonitorSettings.Of(state).Range && pool.loop == !signal && pool.spatialBlend == 1 && pool.rolloffMode == AudioRolloffMode.Linear, Say($"volume {pool.volume:F3}, {pool.maxDistance} m, loop {pool.loop}"));
                    if (state == OreMonitorState.Active) Result.Check($"{(again ? "RESUMING" : "SCANNING")} runs on into ACTIVE: same source, never restarted", same && steady && played > rate * (again ? 25 : 15), Say($"{played / rate:F1} s without a jump of the playing position"));
                    if (state == OreMonitorState.Resuming) Result.Check("PAUSED -> RESUMING: the PAUSED signal stops, the ACTIVE loop starts", previous == OreMonitorState.Paused && source.Length == 1 && source[0].loop && source[0].clip == bank.Clips[0], $"{source.Length} playing");
                    previous = state;
                }
                var clipsHeard = lines.Select(l => l.Split(':')[0]).ToArray(); foreach (var l in lines) Debug.Log("LAB LINE " + l);
                Result.Check("the log names the clip of every state once, for the owner's test", OreMonitorSettings.States.All(s => lines.Count(l => l.StartsWith($"[OreMonitor] First sound {s.Label}: ") && l.Contains("volume 1.000") && l.Contains("playing True")) == 1) && lines.Count == 4, $"{lines.Count} lines");
            }
            Application.logMessageReceived -= Listen; yield return null; sounding.Clear();
        }

        // Continuous operation of the shared loop
        static IEnumerator Loop()
        {
            yield return Run(.5f); Result.Check("no monitor, no sound", peak == 0, $"peak {peak}");
            var m = Put(Vector3.zero, OreMonitorState.Scanning); ear.position = Vector3.back; yield return Run(.6f); var voice = Sources().Single(v => v.isPlaying);
            Result.Check("SCANNING starts the real operating clip", voice.clip == bank.Clips[0] && voice.loop && voice.volume == 1 && Rms > 0 && Onsets().First() <= .15f, $"onset {Onsets().First():F2}s rms {Db(Rms):F1}dBFS");
            yield return Run(10); Result.Check("SCANNING 10 seconds unbroken with routed enabled 3D loop", voice.enabled && !voice.isVirtual && voice.priority == 64 && voice.spatialBlend == 1 && voice.isPlaying && level.Min() > 0 && clipped == 0, $"rms={Db(Rms):F2} dBFS peak={peak:F4}");
            Result.Check("listener overrides distant main camera", audio.ListenerPosition(Vector3.one * 100) == ear.position, "");
            int pos = voice.timeSamples; audio.Set(m, OreMonitorState.Active, Time.time); Result.Check("SCANNING to ACTIVE retains cursor", pos == voice.timeSamples && voice.isPlaying && voice.loop, pos.ToString());
            m.Position += Vector3.right * 256; ear.position += Vector3.right * 256; yield return Run(.6f); Result.Check("origin shift moves a playing source", voice.transform.position == m.Position && voice.isPlaying && Rms > 0, "");
            m.Position = Vector3.zero; ear.position = Vector3.back; yield return Run(.5f); voice.enabled = false; yield return Run(.7f); Result.Check("disabled loop restored", voice.enabled && voice.isPlaying && Rms > 0, "");
            voice.Stop(); yield return Run(.6f); Result.Check("lost loop recovered", Playing() == 1 && voice.isPlaying && Rms > 0, "");
            audio.Set(m, OreMonitorState.Neutral, Time.time); yield return Run(.4f); Result.Check("sleep releases voice", Playing() == 0, "");
            audio.Set(m, OreMonitorState.Scanning, Time.time); yield return Run(.5f); Result.Check("wake starts operating clip", Playing() == 1 && voice.clip == bank.Clips[0], ""); audio.Set(m, OreMonitorState.Active, Time.time);
            ear.position = new Vector3(0, 0, -1); yield return Run(.5f); yield return Run(34); int gap = 0, run = 0; foreach (var v in level) { run = v < 1e-6f ? run + 1 : 0; gap = Mathf.Max(gap, run); }
            Raw("out_loop.f32", tape); // scripts/IVR4/pingpong.py finds the turns in it
            {
                // IV.R4: the loop is the clip of the bundle forward, then backward. Every sample after the far end mirrors one before it.
                var pp = bank.Clips[0]; var d = new float[pp.samples]; bool read = pp.GetData(d, 0); int n = (pp.samples + 2) / 2; bool mirror = read && pp.samples % 2 == 0;
                for (int k = 1; k < n - 1 && mirror; k++) mirror = d[n - 1 + k] == d[n - 1 - k];
                Result.Check("ACTIVE loop: the clip forward, then backward, every sample mirrored at the far end and at the start", pp.name == "RF_Active_PingPong" && n == 720000 && mirror && pp.channels == 1 && pp.frequency == 48000 && Mathf.Abs(pp.length - 30f) < .001f && voice.clip == pp && voice.loop, Say($"{pp.name}, {pp.samples} samples, {pp.length:F3} s, mirrored {mirror}"));
            }
            Result.Check("Active loops without a gap for 34 s", gap == 0 && Rms > 0 && clipped == 0, $"longest silent stretch {gap / (float)Fps:F2} s, frames without samples {empty} of {level.Count}, quietest frame {Db(level.Min()):F0} dB, largest sample step {jump:F4}, peak {peak:F4}");
            Result.Check("no AudioSource beyond the shared pool, all routed as 3D", Sources().Length <= OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals && routed > 0 && Sources().All(v => v.spatialBlend == 1), $"{Sources().Length} sources, {routed} routed");
            var pending = Put(Vector3.zero, OreMonitorState.Neutral); audio.Remove(m); yield return Run(1); Result.Check("unverified data remains silent", Playing() == 0 && level.Last() == 0, "");
            audio.Set(pending, OreMonitorState.Active, Time.time); yield return Run(1); audio.Set(pending, OreMonitorState.Neutral, Time.time); yield return Run(.2f); yield return Run(.5f); Result.Check("missing observation silences an active device", Playing() == 0 && peak == 0, ""); audio.Remove(pending);
            m = Put(Vector3.zero, OreMonitorState.Active); ear.position = new Vector3(0, 0, -1); yield return Run(1); yield return Run(15); float full = Rms;
            AudioListener.volume = .5f; yield return Run(.5f); yield return Run(15); float half = Rms; AudioListener.volume = 0; yield return Run(.5f); yield return Run(1); float mute = peak; AudioListener.volume = 1;
            Result.Check("follows the game's master volume and mute", full > 0 && Mathf.Abs(half / full - .5f) < .03f && mute == 0, $"half/full {half / full:F3}, muted peak {mute}"); audio.Remove(m); yield return Run(.3f);
        }

        // Level against distance, always the same piece of the clip, against the straight fade from .5 m to the range
        static IEnumerator Curve()
        {
            var m = Put(Vector3.zero, OreMonitorState.Neutral);
            foreach (var state in new[] { OreMonitorState.Active, OreMonitorState.Paused, OreMonitorState.LowResource, OreMonitorState.Depleted })
            {
                var set = OreMonitorSettings.Of(state); var curve = new List<(float d, float v, float want)>(); float near = 0, gain = 0; bool loop = set.Interval == 0; var ds = loop ? new[] { .5f, 1, 2, 3, 4, 4.9f, 5, 5.5f, 12 } : new[] { .5f, 1, 2, 3, 5, 10, 15, 19, 20, 30 };
                foreach (float d in ds) { ear.position = new Vector3(0, 0, -d); audio.Set(m, OreMonitorState.Neutral, Time.time); yield return Run(.2f); UnityEngine.Random.InitState(3); audio.Set(m, state, Time.time); if (loop) yield return Run(.4f); int from = loop ? Sources().Where(s => s.isPlaying).Select(s => s.timeSamples).DefaultIfEmpty(0).First() : 0; yield return Run(loop ? 4 : bank.Clips[(int)state].length + .4f); if (near == 0) { near = Rms; gain = Gain(bank.Clips[(int)state], from, loop ? 4 * rate : bank.Clips[(int)state].samples); } curve.Add((d, Rms, Mathf.Clamp01((set.Range - d) / (set.Range - .5f)))); }
                Debug.Log($"LAB CURVE {state} " + string.Join("  ", curve.Select(c => Say($"{c.d}m:{Db(c.v):F1}dB"))));
                var heard = curve.Where(c => c.want > 0).ToArray(); float off = heard.Max(c => Mathf.Abs(Db(c.v / near) - Db(c.want)));
                Result.Check($"{set.Label}: {set.Range} m range, level falls in a straight line", off < .35f && heard.Zip(heard.Skip(1), (a, b) => b.v < a.v).All(x => x), Say($"largest deviation {off:F2} dB, {Db(near):F1} dBFS at 0.5 m"));
                Result.Check($"{set.Label}: at 100 % the full clip reaches both ears", Mathf.Abs(gain + 3.01f) < .3f, Say($"{gain:F2} dB in each ear against the samples of the clip, -3.01 dB is a source straight ahead at full volume"));
                Result.Check($"{set.Label}: exactly silent from {set.Range} m on", curve.Where(c => c.want == 0).All(c => c.v == 0), "");
            }
            audio.Remove(m); yield return Run(.2f);
        }

        // Energy of the last recording, per channel, against the same piece of the clip
        static float Gain(AudioClip clip, int from, int count)
        {
            var pcm = new float[clip.samples]; clip.GetData(pcm, 0); double want = 0; for (int i = 0; i < count; i++) { double x = pcm[(from + i) % pcm.Length]; want += x * x; }
            return (float)(10 * Math.Log10(tape.Sum(v => (double)v * v) / channels / want));
        }

        // At once on a state change, then on their interval
        static IEnumerator Signals()
        {
            var m = Put(Vector3.zero, OreMonitorState.Neutral);
            foreach (var (state, period, wait) in new[] { (OreMonitorState.Paused, 30f, 65f), (OreMonitorState.LowResource, 15f, 34f), (OreMonitorState.Depleted, 5f, 12f) })
            {
                ear.position = new Vector3(0, 0, -2); audio.Set(m, state, Time.time); yield return Run(wait); var on = Onsets(); string label = OreMonitorSettings.Of(state).Label;
                Result.Check($"{label} starts at once and repeats every {period} s", on.Count == (int)(wait / period) + 1 && on[0] <= .15f && Enumerable.Range(1, on.Count - 1).All(i => Mathf.Abs(on[i] - on[i - 1] - period) <= .15f) && starts.All(s => s.clip == bank.Clips[(int)state]), "starts " + string.Join(", ", on.Select(t => Say($"{t:F2}"))) + Say($", peak {Db(peak):F1} dBFS"));
                Result.Check($"{label} output has headroom", peak > 0 && clipped == 0, $"peak {peak:F4}");
            }
            audio.Set(m, OreMonitorState.Paused, Time.time); yield return Run(1); int before = Playing(); audio.Set(m, OreMonitorState.Depleted, Time.time); yield return Run(.5f);
            Result.Check("a state change never overlaps two sounds of one monitor", before == 1 && most == 1 && Playing() == 1, $"playing before {before}, most during change {most}");
            audio.Remove(m); int left = Playing(); yield return Run(.1f); yield return Run(.5f); Result.Check("removal stops the sound at once", left == 0 && peak == 0, $"playing {left}, peak {peak}");
        }

        // A wall of a hundred monitors, one on every block, the player 1.5 m in front of it. Everything changes its state in the same instant.
        static IEnumerator Crowd()
        {
            var crowd = new List<OreMonitorAudio.Emitter>(); for (int i = 0; i < 100; i++) crowd.Add(audio.Add(new Vector3(i % 10 - 4.5f, i / 10 - 4.5f, 0))); ear.position = new Vector3(0, 0, -1.5f); int limit = OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals;
            foreach (var (state, seconds) in new[] { (OreMonitorState.Active, 16f), (OreMonitorState.Paused, 38f), (OreMonitorState.LowResource, 20f), (OreMonitorState.Depleted, 13f) })
            {
                foreach (var e in crowd) audio.Set(e, state, Time.time); yield return Run(seconds); var set = OreMonitorSettings.Of(state); float gap = starts.Count < 2 ? 99 : starts.Zip(starts.Skip(1), (a, b) => b.at - a.at).Min(); int rounds = set.Interval == 0 ? 1 : 1 + (int)(seconds / set.Interval);
                Debug.Log(Say($"LAB CROWD 100 x {set.Label}: {starts.Count} starts in {rounds} rounds, at most {most} at once, closest {gap:F2} s, rms {Db(Rms):F1} dBFS, peak {Db(peak):F1} dBFS, {clipped} clipped samples"));
                Result.Check($"100 x {set.Label} at once: no clipping", clipped == 0 && peak > 0, Say($"peak {Db(peak):F1} dBFS, {clipped} samples too loud"));
                Result.Check($"100 x {set.Label} at once: only the nearest are heard", most <= (set.Interval == 0 ? OreMonitorSettings.MaxLoops : OreMonitorSettings.MaxSignals) && Sources().Length <= limit && starts.Count == rounds * (set.Interval == 0 ? OreMonitorSettings.MaxLoops : OreMonitorSettings.MaxSignals), $"{most} at once, {starts.Count} starts");
                if (set.Interval > 0) Result.Check($"100 x {set.Label} at once: one after the other, all within 1.5 s", gap >= .3f && Enumerable.Range(0, rounds).All(r => { var t = starts.Skip(r * OreMonitorSettings.MaxSignals).Take(OreMonitorSettings.MaxSignals).ToArray(); return t.Length > 1 && t.Last().at - t[0].at <= 1.5f; }), Say($"closest two starts {gap:F2} s"));
            }
            for (int i = 0; i < 100; i++) audio.Set(crowd[i], i % 2 == 0 ? OreMonitorState.Active : OreMonitorState.Depleted, Time.time); yield return Run(12);
            Result.Check("mixed crowd: within the voice limit and without clipping", clipped == 0 && most > 3 && most <= limit, Say($"most at once {most}, peak {Db(peak):F1} dBFS"));
            foreach (var e in crowd) audio.Remove(e); Result.Check("clearing the crowd leaves nothing playing", Playing() == 0, "");
            for (int i = 0; i < 100; i++) crowd[i] = Put(new Vector3(100 + i, 0, 0), OreMonitorState.Active); yield return Run(2); Result.Check("distant monitors use no voice", most == 0 && peak == 0, $"most {most}"); foreach (var e in crowd) audio.Remove(e);
        }

        // A loud factory: more sounds of the game than the 32 voices the sound card gets. Unity then silences the least important ones.
        static IEnumerator Rivals()
        {
            var hum = AudioClip.Create("Lab machine", rate, 1, rate, false); var data = new float[rate]; for (int i = 0; i < rate; i++) data[i] = .2f * Mathf.Sin(2 * Mathf.PI * 110 * i / rate); hum.SetData(data, 0);
            for (int i = 0; i < 60; i++) { var s = new GameObject("Lab machine " + i).AddComponent<AudioSource>(); foreign.Add(s); s.clip = hum; s.loop = true; s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 5; s.maxDistance = 50; s.volume = 1; s.transform.position = new Vector3(i % 8 - 4, i / 8 - 4, 3); s.Play(); }
            ear.position = Vector3.zero; yield return Run(1); int silent = foreign.Count(s => s.isVirtual); Result.Check("60 machines of the game compete for the voices", silent > 0, $"{silent} of them are silenced by Unity");
            foreach (var (state, d) in new[] { (OreMonitorState.Active, 4f), (OreMonitorState.Paused, 14f), (OreMonitorState.LowResource, 14f), (OreMonitorState.Depleted, 14f) })
            {
                var m = Put(new Vector3(0, 0, -d), state); yield return Run(.5f); var voice = Sources().Where(s => s.isPlaying).ToArray(); Result.Check($"{OreMonitorSettings.Of(state).Label} at {d} m is still heard", voice.Length == 1 && !voice[0].isVirtual, $"priority {voice.FirstOrDefault()?.priority}, silenced {voice.FirstOrDefault()?.isVirtual}"); audio.Remove(m); yield return Run(.2f);
            }
            foreach (var s in foreign) Object.Destroy(s.gameObject); foreign.Clear(); yield return Run(.2f);
        }
    }
}
