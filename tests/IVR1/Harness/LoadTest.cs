using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Lab
{
    public static class PerfTest
    {
        // Frame time at 4K including the GPU, monitors all in view, lit and within 10 m: the worst case. Same rock wall in every run.
        public static IEnumerator Go(RenderPipelineAsset drawer, RenderPipelineAsset classic)
        {
            var s = new Studio(64, 64); Studio.Use(drawer); yield return s.Frames(3); s.GameGrade(); s.Room(1); s.Sun(new Vector3(1.2f, 1.5f, 2), Color.white, 2.2f); s.Target(3840, 2160, false); s.Cam.fieldOfView = 80; s.Look(new Vector3(.2f, .3f, 7.2f), Vector3.zero); yield return s.Frames(10);
            string path = Studio.Arg("-labBundle"), sum = DeviceTest.Sha(path); long tex = (long)Texture.currentTextureMemory; var bank = new OreMonitorAssets(); bank.Prepare(path); yield return s.Frames(60); // the game is in its main menu here
            var watch = Stopwatch.StartNew(); bank.Load(path, sum); double load = watch.Elapsed.TotalMilliseconds; watch.Restart(); var first = bank.Create(Vector3.zero, Quaternion.identity); double create = watch.Elapsed.TotalMilliseconds;
            var probe = new Texture2D(1, 1, TextureFormat.RGBA32, false); double Frame() { watch.Restart(); s.Cam.Render(); RenderTexture.active = s.Cam.targetTexture; probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; return watch.Elapsed.TotalMilliseconds; }
            double normal = Frame(); Result.Check("the first monitor of a session stalls the game for less than 120 ms", load + create + normal < 120, $"check and load the bundle {load:F0} ms, first model {create:F1} ms, first frame with it {normal:F0} ms");
            Debug.Log($"LAB PERF textures loaded {Mathf.Max(0, (long)Texture.currentTextureMemory - tex) / 1048576f:F0} MB, shared by all monitors");
            var basis = first.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial; var rock = LookTest.Rock(basis, false, 2); Object.Destroy(first);
            for (int i = 0; i < 100; i++) LookTest.Block(new Vector3(i % 10 - 4.5f, i / 10 - 4.5f, -.5f), rock);
            // With and without monitors in short alternating rounds, so a slow drift of the computer cancels out. The control compares nothing with nothing.
            var panels = new List<ScreenMap>(); var models = new List<GameObject>(); var add = new Dictionary<string, double>(); const int rounds = 8, frames = 16;
            foreach (var pipe in new[] { drawer, classic })
            {
                Studio.Use(pipe); yield return s.Frames(20); string name = pipe == drawer ? "GPU drawer" : "classic";
                foreach (int count in new[] { 0, 1, 10, 50, 100 })
                {
                    watch.Restart(); while (models.Count < count) { int i = models.Count * 37 % 100; var m = bank.Create(new Vector3(i % 10 - 4.5f, i / 10 - 4.5f, 0), Quaternion.identity); var panel=bank.NewScreen(); var data=FieldTest.Sample(i); panel.Update(data); bank.Show(m,data.State,panel); panels.Add(panel); models.Add(m); } double spawn = watch.Elapsed.TotalMilliseconds;
                    yield return s.Frames(10);
                    Debug.Log($"LAB READOUT {name} n={count} Unity.currentTextureMemory={Texture.currentTextureMemory/1048576.0:F2} MiB");
                    var difference = new List<double>(); var with = new List<double>();
                    for (int r = 0; r < rounds; r++)
                    {
                        var half = new double[2];
                        for (int k = 0; k < 2; k++)
                        {
                            bool on = (k + r) % 2 == 0; foreach (var m in models) m.SetActive(on); yield return s.Frames(5);
                            var t = new List<double>(); for (int f = 0; f < frames; f++) { t.Add(Frame()); yield return null; } t.Sort(); half[on ? 1 : 0] = t[frames / 2]; if (on) with.Add(t[frames / 2]);
                        }
                        difference.Add(half[1] - half[0]);
                    }
                    foreach (var m in models) m.SetActive(true); difference.Sort(); with.Sort(); double added = (difference[rounds / 2 - 1] + difference[rounds / 2]) / 2; add[name + " " + count] = added;
                    Debug.Log($"LAB PERF {name}, {(count == 0 ? "control without monitors" : count + " monitors")}: added {added:F2} ms (middle half of {rounds} rounds {difference[rounds / 4]:F2} to {difference[rounds - 1 - rounds / 4]:F2}), whole frame {with[rounds / 2]:F2} ms{(count > 0 ? $", spawning took {spawn:F1} ms" : "")}");
                    if(count>0)
                    {
                        long panelBytes=panels.Sum(p=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(p.Material.GetTexture("_EmissiveColorMap")));
                        Debug.Log($"LAB SCREEN {name} n={count} actual Unity readout objects {panelBytes/1048576.0:F2} MiB");
                    }
                    if(count>0 && pipe==drawer)
                    {
                        var repaint=new List<double>(120); var sync=new List<double>(120);
                        int gen0=GC.CollectionCount(0); long allocated=0;
                        var samples=Enumerable.Range(0,count).Select(i=>FieldTest.Sample(i%12)).ToArray();
                        int painted=0,blends=0;
                        for(int f=0;f<120;f++)
                        {
                            int start=f%60; long bytes0=GC.GetAllocatedBytesForCurrentThread(); watch.Restart();
                            for(int k=start;k<count;k+=60)
                            {
                                var x=samples[k];
                                var y=new Reading(x.Kind, Quality.Complete, 23000-k-(f/60),24000,60);
                                panels[k].Update(y,f/60.0);if(f<60)bank.Show(models[k],y.State,panels[k]);painted++;
                            }
                            for(int k=0;k<count;k++) if(panels[k].Animating){panels[k].Advance(f/60.0);blends++;}
                            repaint.Add(watch.Elapsed.TotalMilliseconds);
                            allocated+=GC.GetAllocatedBytesForCurrentThread()-bytes0;
                            sync.Add(repaint[f]+Frame()); yield return null;
                        }
                        repaint.Sort();sync.Sort();
                        Debug.Log($"LAB DYNAMIC n={count} synchronized median={sync[60]:F3} p95={sync[113]:F3} ms/frame incl render, updateB={allocated} gc0={GC.CollectionCount(0)-gen0}");
                        Debug.Log($"LAB UPLOAD n={count} changes={painted} animated={blends} mean={repaint.Average():F3} p95={repaint[113]:F3} peak={repaint.Last():F3} ms/frame at 60 updates/s incl idle frames, excludes frame render");
                        for(int j=0;j<count;j++){panels[j].Advance(3);panels[j].Update(samples[j]);bank.Show(models[j],samples[j].State,panels[j]);}
                        yield return s.Frames(4);
                    }
                    if (count == 100) { yield return s.Frames(6); s.Capture("wall_" + (pipe == drawer ? "drawer" : "classic")); }
                }
                foreach (var m in models) Object.Destroy(m); models.Clear(); foreach(var panel in panels) panel.Dispose(); panels.Clear(); yield return s.Frames(3);
            }
            Result.Check("the measurement is steady enough", Math.Abs(add["GPU drawer 0"]) < .2 && Math.Abs(add["classic 0"]) < .2, $"control without monitors {add["GPU drawer 0"]:F2} and {add["classic 0"]:F2} ms");
            Result.Check("100 visible monitors add less than 2 ms per 4K frame with the GPU drawer", add["GPU drawer 100"] < 2, $"{add["GPU drawer 100"]:F2} ms");
            Result.Check("50 visible monitors add less than 1 ms", add["GPU drawer 50"] < 1, $"{add["GPU drawer 50"]:F2} ms");

            // The sound scheduler runs every frame on the main thread
            foreach (int count in new[] { 1, 10, 50, 100 }) foreach (bool close in new[] { true, false })
            {
                var host = new GameObject("Lab mod").transform; var audio = new OreMonitorAudio(bank.Clips, host, a => a.mute = true); for (int i = 0; i < count; i++) audio.Add(new Vector3(i % 10, i / 10, close ? 2 : 200), (OreMonitorState)(i % 4));
                float now = Time.time; for (int f = 0; f < 200; f++) audio.Update(Vector3.zero, now += 1 / 60f, 1 / 60f);
                long before = GC.GetTotalMemory(true); watch.Restart(); const int scans = 6000; for (int f = 0; f < scans; f++) audio.Update(Vector3.zero, now += 1 / 60f, 1 / 60f); double us = watch.Elapsed.TotalMilliseconds * 1000 / scans; long grown = GC.GetTotalMemory(false) - before;
                Debug.Log($"LAB PERF sound, {count} monitors {(close ? "in range" : "far away")}: {us:F2} microseconds per frame, {Math.Max(0, grown) / (double)scans:F1} bytes allocated per frame");
                if (count == 100) Result.Check($"sound scheduling for 100 monitors {(close ? "in range" : "far away")} stays under 0.05 ms per frame", us < 50, $"{us:F2} microseconds"); audio.Dispose(); Object.Destroy(host.gameObject); yield return null;
            }
            bank.Dispose();
        }
    }

    // Placing, removing and reloading must leave nothing behind.
    public static class LeakTest
    {
        static Dictionary<string, int> Census()
        {
            int N<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;
            return new Dictionary<string, int> { ["objects"] = N<GameObject>(), ["materials"] = N<Material>(), ["meshes"] = N<Mesh>(), ["textures"] = N<Texture2D>(), ["render textures"] = N<RenderTexture>(), ["sounds"] = N<AudioClip>(), ["audio sources"] = N<AudioSource>(), ["lights"] = N<Light>(), ["cameras"] = N<Camera>(), ["bundles"] = N<AssetBundle>(), ["shaders"] = N<Shader>() };
        }
        static string Grown(Dictionary<string, int> a, Dictionary<string, int> b) => string.Join(", ", a.Where(p => b[p.Key] != p.Value).Select(p => $"{p.Key} {b[p.Key] - p.Value:+0;-0}"));
        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(640, 360); yield return s.Frames(3); s.Look(new Vector3(0, 0, 9), Vector3.zero); yield return s.Frames(20);
            IEnumerator Settle() { yield return s.Frames(4); yield return Resources.UnloadUnusedAssets(); yield return s.Frames(4); }
            // A damaged, foreign or missing bundle must end in one clear error, never in a half-loaded model
            string Refused(string file, string sum) { var b = new OreMonitorAssets(); try { b.Prepare(file); b.Load(file, sum); return "loaded"; } catch (Exception e) { return b.Ready ? "still ready" : e.GetType().Name; } finally { b.Dispose(); } }
            string foreign = Refused(Studio.Arg("-labBundle"), new string('0', 64)), missing = Refused(Studio.Arg("-labBundle") + ".missing", new string('0', 64));
            Result.Check("a foreign or missing bundle is refused with a clear error", foreign == "InvalidDataException" && missing == "FileNotFoundException", $"{foreign}, {missing}");
            // One full round first, so one-time engine caches are not mistaken for leaks
            Dictionary<string, int> clean = null, loaded = null; string crowd = "?", after = "?"; int views = 0;
            for (int round = 0; round < 4; round++)
            {
                var host = new GameObject("Lab mod"); var bank = DeviceTest.Load(); var audio = new OreMonitorAudio(bank.Clips, host.transform, a => a.mute = true); var shared=bank.NewScreen(); shared.Update(FieldTest.Sample(0)); yield return Settle(); var empty = Census();
                for (int cycle = 0; cycle < 10; cycle++)
                {
                    var list = new List<(GameObject Model,OreMonitorAudio.Emitter Sound)>(); for (int i = 0; i < 100; i++) { var at = new Vector3(i % 10 - 4.5f, i / 10 - 4.5f, 0); var state = (OreMonitorState)((i + cycle) % 4); var m = bank.Create(at, Quaternion.identity); bank.Show(m, state,shared); list.Add((m, audio.Add(at, state))); views++; }
                    for (int f = 0; f < 6; f++) { audio.Update(new Vector3(0, 0, 2), Time.time, Time.unscaledDeltaTime); foreach (var v in list) if ((f & 1) == 0) { audio.Set(v.Sound, OreMonitorState.Depleted, Time.time); bank.Show(v.Model, OreMonitorState.Depleted,shared); } yield return s.Frames(1); }
                    if (cycle == 9) { var c = Census(); crowd = Grown(empty, c); }
                    foreach (var v in list) { audio.Remove(v.Sound); Object.Destroy(v.Model); } yield return s.Frames(1);
                }
                yield return Settle(); var left = Census(); if (round > 0) Result.Check($"round {round}: 1000 monitors placed and removed leave nothing behind", Grown(empty, left) == "", Grown(empty, left));
                loaded ??= left; shared.Dispose(); audio.Dispose(); bank.Dispose(); Object.Destroy(host); yield return Settle(); var now = Census(); if (round == 0) clean = now; after = Grown(clean, now);
            }
            Debug.Log($"LAB LEAK {views} monitors in total. 100 monitors at once add: {crowd}");
            Result.Check("100 views on one site add no extra meshes, textures, materials, voices, lights, cameras or render textures", new[] { "materials", "meshes", "textures", "sounds", "lights", "cameras", "render textures", "audio sources" }.All(k => !crowd.Contains(k)), crowd);
            Result.Check("three unloads and reloads of the mod's assets end where the first one ended", after == "", after);
            var stray = Resources.FindObjectsOfTypeAll<Object>().Where(o => o.name.Contains("OreMonitor") || o.name.StartsWith("Panel_") || o.name.StartsWith("Audio_") || o.name.StartsWith("RF_")).Select(o => o.GetType().Name + " " + o.name).Distinct().ToArray();
            Result.Check("no orphaned Ore Monitor object after unloading", stray.Length == 0, string.Join(", ", stray.Take(8)));
        }
    }
}
