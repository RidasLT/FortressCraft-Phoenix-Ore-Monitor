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
            var watch = Stopwatch.StartNew(); bank.Load(path, sum); OreMonitorAssets.SetEye(s.Cam.transform.position); double load = watch.Elapsed.TotalMilliseconds; watch.Restart(); var first = bank.Create(Vector3.zero, Quaternion.identity); double create = watch.Elapsed.TotalMilliseconds;
            var probe = new Texture2D(1, 1, TextureFormat.RGBA32, false); double Frame() { watch.Restart(); s.Cam.Render(); RenderTexture.active = s.Cam.targetTexture; probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; return watch.Elapsed.TotalMilliseconds; }
            double normal = Frame(); Result.Check("the first monitor of a session stalls the game for less than 120 ms", load + create + normal < 120, $"check and load the bundle {load:F0} ms, first model {create:F1} ms, first frame with it {normal:F0} ms");
            float loaded = Mathf.Max(0, (long)Texture.currentTextureMemory - tex) / 1048576f; Debug.Log($"LAB PERF textures loaded {loaded:F0} MB, shared by all monitors");
            // 0.4.0-dev.5 loads 43.7 MiB here; the D3 ring adds 1.3 and the G1 drill 2.0. A panel material that drags in an unrendered emission map (RF_Panel_Active, +10.7) fails.
            Result.Check("the mod's textures stay within dev.5 plus the D3 ring and G1 drill (< 49 MiB)", loaded < 49, FormattableString.Invariant($"{loaded:F1} MiB"));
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
                        
                        var samples=Enumerable.Range(0,count).Select(i=>FieldTest.Sample(i%12)).ToArray();
                        int painted=0,blends=0;
                        for(int f=0;f<120;f++)
                        {
                            int start=f%60; watch.Restart();
                            for(int k=start;k<count;k+=60)
                            {
                                var x=samples[k];
                                var y=new Reading(x.Kind, Quality.Complete, 23000-k-(f/60),24000,60);
                                panels[k].Update(y,f/60.0);if(f<60)bank.Show(models[k],y.State,panels[k]);painted++;
                            }
                            for(int k=0;k<count;k++) if(panels[k].Animating){panels[k].Advance(f/60.0);blends++;}
                            repaint.Add(watch.Elapsed.TotalMilliseconds);
                            sync.Add(repaint[f]+Frame()); yield return null;
                        }
                        repaint.Sort();sync.Sort();
                        Debug.Log($"LAB DYNAMIC n={count} synchronized median={sync[60]:F3} p95={sync[113]:F3} ms/frame incl render");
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

            bank.Dispose();
        }

        // What the mod does in every frame, measured on its own scene at 4K: surveys, screens, lamps and the choice of the sounds.
        public static IEnumerator Running(RenderPipelineAsset drawer, RenderPipelineAsset classic)
        {
            var s = new Studio(64, 64); Studio.Use(drawer); yield return s.Frames(3); s.GameGrade(); s.Room(1); s.Sun(new Vector3(1.2f, 1.5f, 2), Color.white, 2.2f); s.Target(3840, 2160, false); s.Cam.fieldOfView = 80; s.Look(new Vector3(.2f, .3f, 7.2f), Vector3.zero); yield return s.Frames(10);
            var watch = new Stopwatch(); var probe = new Texture2D(1, 1, TextureFormat.RGBA32, false); double Frame(Action work = null) { watch.Restart(); work?.Invoke(); s.Cam.Render(); RenderTexture.active = s.Cam.targetTexture; probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; return watch.Elapsed.TotalMilliseconds; }
            Material basis; using (var first = new Stage()) { var m = first.Bank.Create(Vector3.zero, Quaternion.identity); basis = new Material(m.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial); Object.Destroy(m); var rock = LookTest.Rock(basis, false, 2); for (int i = 0; i < 100; i++) LookTest.Block(new Vector3(i % 10 - 4.5f, i / 10 - 4.5f, -.5f), rock); } yield return s.Frames(3);
            string part = Studio.Arg("-labPart", "scene"); var extra = new Dictionary<string, (double mean, double worst)>();
            foreach (int count in new[] { 1, 10, 50, 100 })
            {
                using var stage = new Stage(); var near = s.Cam.transform.position; stage.Eye = near; var all = new List<OreMonitorView>(); for (int i = 0; i < count; i++) { int k = i * 37 % 100; all.Add(stage.Place(stage.Pit.Add(FieldTest.Ids[i % 11], 60000 - i).Machine(100 + i * .3 % 30, 1 + i % 7), new Vector3(k % 10 - 4.5f, k / 10 - 4.5f, 0), false)); }
                stage.Skip(45); yield return s.Frames(6); int active = all.Count(v => v.State == OreMonitorState.Active);
                if (part == "scene")
                {
                    // Main thread time of the whole update. Near: everything awake. Far: everything asleep. What it allocates is counted by Sounds() below.
                    foreach (bool close in new[] { true, false })
                    {
                        stage.Eye = close ? near : near + Vector3.forward * 80; stage.Skip(6); var t = new List<double>(); int reads = stage.Pit.Reads; double t0 = stage.Clock;
                        for (int f = 0; f < 1800; f++) { watch.Restart(); stage.Step(); t.Add(watch.Elapsed.TotalMilliseconds * 1000); if (f % 200 == 0) yield return null; }
                        double mean = t.Average(); reads = stage.Pit.Reads - reads; t.Sort(); int sources = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Count(a => a.isPlaying);
                        Debug.Log(FormattableString.Invariant($"LAB PERF update, {count} monitors {(close ? "awake" : "asleep at 87 m")}: mean {mean:F1}, median {t[900]:F1}, p99 {t[1782]:F1}, worst {t[1799]:F1} microseconds a frame, {reads / (stage.Clock - t0):F0} ore reads a second, {sources} sounds, {stage.Scene.Screens} screens"));
                        if (close && count == 100) Result.Check("the whole update of 100 awake monitors takes less than 1 ms of the main thread, a frame with two redrawn screens less than 6 ms", mean < 1000 && t[1782] < 6000, FormattableString.Invariant($"mean {mean:F0}, p99 {t[1782]:F0} microseconds"));
                        if (!close) Result.Check($"{count} asleep: no ore is read, no sound plays", reads == 0 && sources == 0 && mean < 60, FormattableString.Invariant($"{mean:F1} microseconds"));
                    }
                    stage.Eye = near; stage.Skip(6);
                }
                // The price of the lamps alone: the same 4K picture with and without them moving, in short alternating rounds.
                if (part == "leds") foreach (var pipe in new[] { drawer, classic })
                {
                    if (pipe == classic && count != 100) continue; Studio.Use(pipe); yield return s.Frames(12); string name = pipe == drawer ? "GPU drawer" : "classic"; double clock = 0; int swaps = 0; var shown = Lamp.White; bool swapped = false;
                    void Breathe() { swapped = false; clock += 1 / 60.0; stage.Bank.Breathe(Lamp.Green, OreMonitorLamps.Breath(OreMonitorState.Active, clock)); stage.Bank.Breathe(Lamp.Yellow, OreMonitorLamps.Breath(OreMonitorState.Paused, clock)); }
                    void Alternate() { clock += 1 / 60.0; var lamp = OreMonitorLamps.At(OreMonitorState.Depleted, clock); swapped = lamp != shown; if (!swapped) return; shown = lamp; swaps++; foreach (var v in all) stage.Bank.Light(v.Leds, lamp); }
                    foreach (var (kind, work) in new (string, Action)[] { ("breathing green", Breathe), ("DEPLETED white/red", Alternate) })
                    {
                        const int rounds = 8, frames = 45; var difference = new List<double>(); var switching = new List<double>(); var calm = new List<double>(); shown = Lamp.White; foreach (var v in all) stage.Bank.Light(v.Leds, kind[0] == 'b' ? Lamp.Green : Lamp.White);
                        for (int r = 0; r < rounds; r++)
                        {
                            var half = new double[2]; for (int k = 0; k < 2; k++) { bool on = (k + r) % 2 == 0; for (int f = 0; f < 4; f++) { Frame(on ? work : null); yield return null; } var t = new List<double>(); for (int f = 0; f < frames; f++) { double ms = Frame(on ? work : null); t.Add(ms); if (on) (swapped ? switching : calm).Add(ms); yield return null; } t.Sort(); half[on ? 1 : 0] = t.Take(frames - 1).Average(); } // without the single slowest frame of each half
                            difference.Add(half[1] - half[0]);
                        }
                        difference.Sort(); switching.Sort(); calm.Sort(); double added = (difference[rounds / 2 - 1] + difference[rounds / 2]) / 2; Debug.Log(FormattableString.Invariant($"LAB PERF lamps, {name}, {count} monitors, {kind}: added {added:F3} ms a frame (middle half of {rounds} rounds {difference[rounds / 4]:F3} to {difference[rounds - 1 - rounds / 4]:F3}); ordinary frame {calm[calm.Count / 2]:F2} ms{(switching.Count > 0 ? FormattableString.Invariant($", the {switching.Count} frames with a change of colour {switching[switching.Count / 2]:F2} ms") : "")}"));
                        if (count == 100) Result.Check($"{name}: 100 monitors {kind} add less than .5 ms to a 4K frame", added < .5, FormattableString.Invariant($"{added:F3} ms"));
                    }
                    Studio.Use(drawer); yield return s.Frames(4);
                }
                Result.Check($"{count} monitors were really running", active == count && all.All(v => v.Display.enabled), $"{active} ACTIVE");
            }
            Object.Destroy(probe);
        }

        // Counts new managed objects on this thread. Works only in the development engine (build/V/player-dev). GC.GetAllocatedBytesForCurrentThread says 0 in every Unity player.
        sealed class Marks
        {
            readonly UnityEngine.Profiling.Recorder marks = UnityEngine.Profiling.Recorder.Get("GC.Alloc"); static byte[] kept;
            public Marks() { marks.enabled = false; marks.FilterToCurrentThread(); }
            public int Of(Action work) { marks.enabled = true; work(); marks.enabled = false; return marks.sampleBlockCount; }
            public bool Works => Of(() => { for (int i = 0; i < 10; i++) kept = new byte[1000]; }) == 10 && Of(() => { }) == 0;
        }
        // Monitors in all four operating states with the player 2 m in front of them, so the sounds play as well. One step per real frame, because the sounds follow the real time.
        public static IEnumerator Sounds(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(640, 360); yield return s.Frames(3); s.Look(new Vector3(0, 0, 9), Vector3.zero); yield return s.Frames(10); QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60;
            var marks = new Marks(); bool counting = marks.Works; if (Studio.Arg("-labTest") == "memory") Result.Check("control: ten new arrays are counted as ten, none as none", counting, Debug.isDebugBuild ? "development engine" : "release engine");
            var ear = new GameObject("Ear").AddComponent<AudioListener>().transform; var places = Enumerable.Range(0, 100).Select(i => new Vector3(i % 10 - 4.5f, i / 10 - 4.5f, 0)).OrderBy(p => p.magnitude).ToArray();
            foreach (int count in new[] { 1, 10, 50, 100 })
            {
                using var stage = new Stage(); var near = new Vector3(0, 0, 2); stage.Eye = ear.position = near; double drop = stage.Clock + 40; var all = new List<OreMonitorView>();
                for (int i = 0; i < count; i++)
                {
                    int start = 60000 - i, kind = i % 4; var vein = stage.Pit.Add(FieldTest.Ids[i % 11], start); if (kind != 1) vein.Machine(100 + i * .3 % 30, 1 + i % 7);
                    if (kind > 1) { int gone = kind == 2 ? start - 2500 : start; vein.Extra = t => t < drop ? 0 : gone; } all.Add(stage.Place(vein, places[i], false));
                }
                stage.Skip(46); yield return null; yield return s.Frames(6); string states = string.Join(", ", all.GroupBy(v => v.State).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key}")); Result.Check($"{count} monitors are in the four states", all.Select((v, i) => (int)v.State == i % 4).All(x => x), states);
                foreach (bool close in new[] { true, false })
                {
                    stage.Eye = ear.position = close ? near : near + Vector3.forward * 80; for (int f = 0; f < (close ? 30 : 135); f++) { stage.Step(Time.unscaledDeltaTime); yield return null; } // hidden screens are kept for 2 s
                    const int frames = 360; var t = new List<double>(); var watch = new Stopwatch(); int most = 0, calm = 0, calmMarks = 0, worst = 0, sum = 0, before = all.Sum(v => ((Stand)v.Device).Changes); var sources = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
                    Action step = () => stage.Step(Time.unscaledDeltaTime);
                    for (int f = 0; f < frames; f++)
                    {
                        int n = 0; watch.Restart(); if (counting) n = marks.Of(step); else step(); t.Add(watch.Elapsed.TotalMilliseconds * 1000); int now = 0; foreach (var v in all) now += ((Stand)v.Device).Changes; int playing = 0; foreach (var a in sources) if (a.isPlaying) playing++;
                        most = Mathf.Max(most, playing); if (now == before) { calm++; calmMarks += n; } else worst = Mathf.Max(worst, n); before = now; sum += n; yield return null;
                    }
                    double mean = t.Average(); t.Sort(); string where = close ? "awake, 2 m away" : "asleep, 82 m away";
                    Debug.Log(FormattableString.Invariant($"LAB PERF with sounds, {count} monitors {where} ({states}): mean {mean:F1}, median {t[frames / 2]:F1}, p99 {t[frames * 99 / 100]:F1}, worst {t[frames - 1]:F1} microseconds a frame, at most {most} sounds at once") + (counting ? $", new objects: {calmMarks} in {calm} frames without a new number, {sum - calmMarks} in the other {frames - calm}, at most {worst} in one frame" : ""));
                    if (close) Result.Check($"{count} monitors with sounds: at most {OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals} at once, less than 1 ms of the main thread on average", most > 0 && most <= OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals && mean < 1000, FormattableString.Invariant($"{most} at once, {mean:F0} microseconds"));
                    else Result.Check($"{count} asleep: no sound", most == 0, "");
                    if (counting) Result.Check($"{count} {(close ? "awake: a frame without a new number creates no managed object, whatever the lamps, the fade and the sounds do" : "asleep: no managed object at all")}", calmMarks == 0 && (close || sum == 0) && calm > frames / 4, $"{calmMarks} in {calm} frames");
                }
            }
            Object.Destroy(ear.gameObject);
        }
    }

    // Placing, removing and reloading must leave nothing behind.
    public static class LeakTest
    {
        static Dictionary<string, int> Census()
        {
            int N<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;
            return new Dictionary<string, int> { ["objects"] = N<GameObject>(), ["materials"] = N<Material>(), ["meshes"] = N<Mesh>(), ["textures"] = N<Texture2D>(), ["render textures"] = Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => !t.name.StartsWith("TempBuffer")), ["buffers"] = Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => t.name.StartsWith("TempBuffer")), // borrowed from Unity for the 150 ms number transition and given back
                ["sounds"] = N<AudioClip>(), ["audio sources"] = N<AudioSource>(), ["lights"] = N<Light>(), ["cameras"] = N<Camera>(), ["bundles"] = N<AssetBundle>(), ["shaders"] = N<Shader>() };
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
            // One full round first, so one-time engine caches are not mistaken for leaks. Every round loads the mod's assets, scene and sound anew.
            Dictionary<string, int> clean = null; string crowd = "?", single = "?", after = "?"; int views = 0, slept = 0, spoke = 0, screens = 0;
            for (int round = 0; round < 4; round++)
            {
                var stage = new Stage(); var veins = Enumerable.Range(0, 100).Select(i => stage.Pit.Add(FieldTest.Ids[i % 11], 60000 - i)).ToArray(); for (int i = 0; i < 100; i++) if (i % 3 != 0) veins[i].Machine(100 + i * .3, 1 + i % 7);
                stage.Step(); yield return Settle(); var empty = Census();
                for (int cycle = 0; cycle < 10; cycle++)
                {
                    // Odd cycles: a hundred monitors on one deposit. Even cycles: each on its own. The player leaves and returns twice, so everything falls asleep and wakes up.
                    bool one = cycle % 2 == 1; var list = new List<OreMonitorView>(); for (int i = 0; i < 100; i++) list.Add(stage.Place(veins[one ? 1 : i], new Vector3(i % 10 - 4.5f, i / 10 - 4.5f, 0), i % 2 == 0)); views += 100;
                    for (int f = 0; f < 48; f++)
                    {
                        stage.Eye = f / 12 % 2 == 0 ? new Vector3(0, 0, 3) : new Vector3(0, 0, 90); stage.Skip(f == 0 ? 62 : .5, 1 / 20.0); if (f % 4 == 3) yield return s.Frames(1); if (f == 23) slept += list.Count(v => v.Asleep && !v.Display.enabled); spoke = Mathf.Max(spoke, Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length); screens = Mathf.Max(screens, stage.Scene.Screens);
                        if (f == 11 && cycle > 7) { yield return s.Frames(2); var c = Grown(empty, Census()); if (one) single = c; else crowd = c; }
                    }
                    foreach (var v in list) stage.Scene.Remove(v); stage.Step(); yield return s.Frames(1); if (!stage.Scene.Idle || stage.Scene.Sites != 0) Result.Check($"round {round}, cycle {cycle}: the scene is empty", false, "");
                }
                yield return Settle(); var left = Census(); if (round > 0) Result.Check($"round {round}: 1000 monitors placed, put to sleep, woken and removed leave nothing behind", Grown(empty, left) == "", Grown(empty, left));
                stage.Dispose(); yield return Settle(); var now = Census(); if (round == 0) clean = now; after = Grown(clean, now);
            }
            Debug.Log($"LAB LEAK {views} monitors in total, {slept} seen asleep. 100 monitors on 100 deposits add: {crowd}. 100 on one deposit add: {single}. At most {screens} screens and {spoke} audio sources.");
            Result.Check("100 monitors on one deposit share one screen, exactly 40 lights and no additional materials, meshes, sounds or cameras", single.Contains("materials +1,") && single.EndsWith("lights +40") && single.Contains("render textures +1,") && new[] { "meshes", "textures +", "sounds", "cameras", "audio sources" }.All(k => !single.Replace("render textures", "").Contains(k)), single);
            Result.Check("100 monitors on 100 deposits: one screen for each deposit and exactly 40 lights", crowd.Contains("materials +100,") && crowd.EndsWith("lights +40") && crowd.Contains("render textures +100") && new[] { "meshes", "textures +", "sounds", "cameras", "audio sources" }.All(k => !crowd.Replace("render textures", "").Contains(k)), crowd);
            Result.Check("never more than 7 audio sources", spoke <= OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals && spoke > 0, $"{spoke}");
            Result.Check("three unloads and reloads of the mod's assets end where the first one ended", after == "", after);
            var stray = Resources.FindObjectsOfTypeAll<Object>().Where(o => o.name.Contains("OreMonitor") || o.name.StartsWith("Panel_") || o.name.StartsWith("Audio_") || o.name.StartsWith("RF_")).Select(o => o.GetType().Name + " " + o.name).Distinct().ToArray();
            Result.Check("no orphaned Ore Monitor object after unloading", stray.Length == 0, string.Join(", ", stray.Take(8)));
        }
    }
}
