using System;
using System.Collections;
using System.Collections.Generic;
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
        static OreMonitorAudio audio; static Transform ear; static int channels; static readonly List<float> level = new List<float>(); static float peak, jump, last; static int most, empty;
        static AudioSource[] Sources() => Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        static int Playing() => Sources().Count(s => s.isPlaying);

        static IEnumerator Run(float seconds)
        {
            level.Clear(); peak = jump = 0; most = empty = 0;
            for (int f = Mathf.RoundToInt(seconds * Fps); f > 0; f--)
            {
                audio.Update(ear.position, Time.time, 1f / Fps); most = Mathf.Max(most, Playing()); yield return null;
                int n = AudioRenderer.GetSampleCountForCaptureFrame() * channels; double sum = 0;
                using (var b = new NativeArray<float>(n, Allocator.Temp))
                {
                    AudioRenderer.Render(b);
                    for (int i = 0; i < n; i++) { sum += (double)b[i] * b[i]; peak = Mathf.Max(peak, Mathf.Abs(b[i])); }
                    for (int i = 0; i < n; i += channels) { jump = Mathf.Max(jump, Mathf.Abs(b[i] - last)); last = b[i]; }
                }
                // 50 frames a second against a 1024 sample buffer: some frames deliver no samples at all. That is no silence.
                if (n == 0) empty++;
                level.Add(n > 0 ? (float)Math.Sqrt(sum / n) : level.Count > 0 ? level[level.Count - 1] : 0);
            }
        }
        static float Rms => Mathf.Sqrt(level.Average(v => v * v));
        static float Db(float v) => v <= 0 ? -200 : 20 * Mathf.Log10(v);
        // Seconds at which sound starts after at least one second of silence.
        static List<float> Onsets()
        {
            var o = new List<float>(); int quiet = Fps;
            for (int i = 0; i < level.Count; i++) { if (level[i] > 1e-7f) { if (quiet >= Fps) o.Add(i / (float)Fps); quiet = 0; } else quiet++; }
            return o;
        }

        public static IEnumerator Go()
        {
            var bank = DeviceTest.Load(); var host = new GameObject("Lab mod").transform; ear = new GameObject("Lab ear").AddComponent<AudioListener>().transform;
            int routed = 0; audio = new OreMonitorAudio(bank.Clips, host, s => { if (s.spatialBlend == 1) routed++; });
            Time.captureFramerate = Fps; channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2; AudioSettings.GetDSPBufferSize(out int size, out int count);
            Result.Check("offline audio renderer", AudioRenderer.Start(), $"{AudioSettings.outputSampleRate} Hz {AudioSettings.speakerMode} buffer {size}x{count}");
            yield return Run(.5f); Result.Check("no monitor, no sound", peak == 0, $"peak {peak}");

            // Active: continuous loop, straight fade, silent from 5 m
            var m = audio.Add(Vector3.zero, OreMonitorState.Scanning);
            ear.position=Vector3.back; yield return Run(.6f);
            var voice=Sources().Single(v=>v.isPlaying);
            Result.Check("SCANNING starts the real operating clip",voice.clip==bank.Clips[0] && voice.loop && voice.volume==.12f && Rms>0 && Onsets().First()<=.15f,$"onset {Onsets().First():F2}s rms {Db(Rms):F1}dBFS");
            yield return Run(10);
            Result.Check("SCANNING 10 seconds unbroken with routed enabled 3D loop",voice.enabled && !voice.isVirtual && voice.priority==64 && voice.spatialBlend==1 && voice.isPlaying && level.Min()>0 && peak<1,$"rms={Db(Rms):F2} dBFS peak={peak:F4}");
            Result.Check("listener overrides distant main camera",audio.ListenerPosition(Vector3.one*100)==ear.position,"");
            int pos=voice.timeSamples;
            audio.Set(m,OreMonitorState.Active,Time.time);
            Result.Check("SCANNING to ACTIVE retains cursor",pos==voice.timeSamples && voice.isPlaying && voice.loop,pos.ToString());
            m.Position+=Vector3.right*256; ear.position+=Vector3.right*256;
            yield return Run(.6f);
            Result.Check("origin shift moves a playing source",voice.transform.position==m.Position && voice.isPlaying && Rms>0,"");
            m.Position=Vector3.zero;ear.position=Vector3.back;yield return Run(.5f);
            voice.enabled=false;yield return Run(.7f);
            Result.Check("disabled loop restored",voice.enabled && voice.isPlaying && Rms>0,"");
            voice.Stop(); yield return Run(.6f);
            Result.Check("lost loop recovered",Playing()==1 && voice.isPlaying && Rms>0,"");
            audio.Set(m,OreMonitorState.Neutral,Time.time); yield return Run(.4f);
            Result.Check("sleep releases voice",Playing()==0,"");
            audio.Set(m,OreMonitorState.Scanning,Time.time); yield return Run(.5f);
            Result.Check("wake starts operating clip",Playing()==1 && voice.clip==bank.Clips[0],"");
            audio.Set(m,OreMonitorState.Active,Time.time);
            var curve = new List<(float d, float v)>();
            foreach (float d in new[] { .5f, 1, 2, 3, 4, 4.9f, 5, 5.5f, 12 }) { ear.position = new Vector3(0, 0, -d); yield return Run(.5f); yield return Run(4); curve.Add((d, Rms)); }
            Debug.Log("LAB CURVE Active " + string.Join("  ", curve.Select(c => $"{c.d}m:{Db(c.v):F1}dB")));
            Result.Check("Active has measured output near and fades steadily to 5 m", curve[0].v > 1e-4f && Enumerable.Range(1, 5).All(i => curve[i].v < curve[i - 1].v), $"{Db(curve[0].v):F1} dBFS at 0.5 m");
            Result.Check("Active is exactly silent at 5 m and beyond", curve.Where(c => c.d >= 5).All(c => c.v == 0), "");
            ear.position = new Vector3(0, 0, -1); yield return Run(.5f); yield return Run(34); int gap = 0, run = 0; foreach (var v in level) { run = v < 1e-6f ? run + 1 : 0; gap = Mathf.Max(gap, run); }
            Result.Check("Active loops without a gap for 34 s", gap == 0 && Rms > 0, $"longest silent stretch {gap / (float)Fps:F2} s, frames without samples {empty} of {level.Count}, quietest frame {Db(level.Min()):F0} dB, largest sample step {jump:F4}, peak {peak:F4}");
            Result.Check("no AudioSource beyond the shared pool, all routed as 3D", Sources().Length <= OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals && routed > 0 && Sources().All(v=>v.spatialBlend==1), $"{Sources().Length} sources, {routed} routed");

            // Signals: start at once on a state change, then on their interval, silent from 20 m
            foreach (var (state, period, wait) in new[] { (OreMonitorState.Paused, 30f, 65f), (OreMonitorState.LowResource, 15f, 34f), (OreMonitorState.Depleted, 5f, 12f) })
            {
                ear.position = new Vector3(0, 0, -2); audio.Set(m, state, Time.time); yield return Run(wait); var on = Onsets(); float near = peak;
                Result.Check($"{state} output has headroom",near>0 && near<1,$"peak {near:F4}");
                Result.Check($"{state} starts at once and repeats every {period} s", on.Count == (int)(wait / period) + 1 && on[0] <= .15f && Enumerable.Range(1, on.Count - 1).All(i => Mathf.Abs(on[i] - on[i - 1] - period) <= .15f), "starts " + string.Join(", ", on.Select(t => t.ToString("F2"))) + $", peak {Db(near):F1} dBFS");
                var far = new List<(float d, float v)>();
                foreach (float d in new[] { 1f, 5, 10, 15, 19, 20, 30 }) { ear.position = new Vector3(0, 0, -d); audio.Set(m, state, Time.time); yield return Run(1.5f); far.Add((d, Rms)); }
                Debug.Log($"LAB CURVE {state} " + string.Join("  ", far.Select(c => $"{c.d}m:{Db(c.v):F1}dB")));
                Result.Check($"{state} fades steadily and is exactly silent from 20 m", Enumerable.Range(1, 4).All(i => far[i].v < far[i - 1].v) && far[4].v > 0 && far.Where(c => c.d >= 20).All(c => c.v == 0), "");
            }

            // One sound per monitor, immediate stop
            ear.position = new Vector3(0, 0, -2); audio.Set(m, OreMonitorState.Paused, Time.time); yield return Run(1); int before = Playing();
            audio.Set(m, OreMonitorState.Depleted, Time.time); yield return Run(.5f);
            Result.Check("a state change never overlaps two sounds of one monitor", before == 1 && most == 1 && Playing() == 1, $"playing before {before}, most during change {most}");
            audio.Remove(m); int left = Playing(); yield return Run(.1f); yield return Run(.5f);
            Result.Check("removal stops the sound at once", left == 0 && peak == 0, $"playing {left}, peak {peak}");

            var pending=audio.Add(Vector3.zero,OreMonitorState.Neutral); yield return Run(1);
            Result.Check("unverified data remains silent",Playing()==0 && peak==0,"");
            audio.Set(pending,OreMonitorState.Active,Time.time); yield return Run(1);
            audio.Set(pending,OreMonitorState.Neutral,Time.time); yield return Run(.2f); yield return Run(.5f);
            Result.Check("missing observation silences an active device",Playing()==0 && peak==0,""); audio.Remove(pending);
            // Master volume and mute
            m = audio.Add(Vector3.zero, OreMonitorState.Active); ear.position = new Vector3(0, 0, -1); yield return Run(1); yield return Run(15); float full = Rms;
            AudioListener.volume = .5f; yield return Run(.5f); yield return Run(15); float half = Rms; AudioListener.volume = 0; yield return Run(.5f); yield return Run(1); float mute = peak; AudioListener.volume = 1;
            Result.Check("follows the game's master volume and mute", full > 0 && Mathf.Abs(half / full - .5f) < .03f && mute == 0, $"half/full {half / full:F3}, muted peak {mute}");

            // Crowds stay bounded, the nearest win
            audio.Remove(m); var crowd = new List<OreMonitorAudio.Emitter>();
            for (int i = 0; i < 100; i++) crowd.Add(audio.Add(new Vector3(i % 10, 0, i / 10) * .4f, i % 2 == 0 ? OreMonitorState.Active : OreMonitorState.Depleted));
            ear.position = new Vector3(1.8f, 0, 1.8f); yield return Run(12);
            Result.Check("100 monitors in range stay within the voice limit", peak<1 && most > 3 && most <= OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals && Sources().Length <= 7, $"most at once {most}, peak {Db(peak):F1} dBFS");
            foreach (var e in crowd) audio.Remove(e); Result.Check("clearing the crowd leaves nothing playing", Playing() == 0, "");
            for (int i = 0; i < 100; i++) crowd[i] = audio.Add(new Vector3(100 + i, 0, 0), OreMonitorState.Active); yield return Run(2);
            Result.Check("distant monitors use no voice", most == 0 && peak == 0, $"most {most}");
            audio.Dispose(); yield return null; Result.Check("cleanup removes every AudioSource", Sources().Length == 0, "");
            AudioRenderer.Stop(); Time.captureFramerate = 0; bank.Dispose();
        }
    }
}
