using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Lab
{
    // Uses only the dev.5 public API. Each release runs in its own player process.
    // The old and new DLLs must both pass DeviceTest.Bind before entering this test.
    public static class MatrixTest
    {
        // Windows player only. Read the process's own resident set and dedicated GPU
        // memory counters. These include Unity, caches and the laboratory. No profiler,
        // network connection or instrumentation in the distributed assembly.
        static class Memory
        {
            [StructLayout(LayoutKind.Sequential)]
            struct Counters
            {
                public uint Size, PageFaults;
                public UIntPtr PeakWorking, Working, PeakPaged, Paged, PeakNonPaged, NonPaged, PageFile, PeakPageFile;
            }
            [StructLayout(LayoutKind.Sequential)]
            struct Item { public IntPtr Name; public uint Status; public long Bytes; }
            [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
            [DllImport("kernel32.dll")] static extern bool K32GetProcessMemoryInfo(IntPtr process, out Counters counters, uint size);
            [DllImport("pdh.dll")] static extern uint PdhOpenQueryW(IntPtr source, UIntPtr user, out IntPtr query);
            [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
            static extern uint PdhAddEnglishCounterW(IntPtr query, string path, UIntPtr user, out IntPtr counter);
            [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr query);
            [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint bytes, out uint count, IntPtr items);
            [DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr query);
            public static long Resident()
            {
                try { return K32GetProcessMemoryInfo(new IntPtr(-1), out var data, (uint)Marshal.SizeOf<Counters>()) ? (long)data.Working.ToUInt64() : -1; }
                catch (Exception ex) { Debug.Log("LAB MATRIX working set unavailable " + ex.Message); return -1; }
            }
            public static long Dedicated()
            {
                const uint Large = 0x400, MoreData = 0x800007d2;
                IntPtr q = IntPtr.Zero, buffer = IntPtr.Zero;
                try
                {
                    if (PdhOpenQueryW(IntPtr.Zero, UIntPtr.Zero, out q) != 0) return -1;
                    string who = $"pid_{GetCurrentProcessId()}_";
                    if (PdhAddEnglishCounterW(q, @"\GPU Process Memory(*)\Dedicated Usage", UIntPtr.Zero, out var c) != 0 ||
                        PdhCollectQueryData(q) != 0) return -1;
                    uint size = 0;
                    if (PdhGetFormattedCounterArrayW(c, Large, ref size, out _, IntPtr.Zero) != MoreData || size == 0 || size > 16777216) return -1;
                    buffer = Marshal.AllocHGlobal((int)size);
                    int stride = Marshal.SizeOf<Item>();
                    if (PdhGetFormattedCounterArrayW(c, Large, ref size, out uint n, buffer) != 0 || n > size / stride) return -1;
                    long total = 0;
                    for (int i = 0; i < n; i++)
                    {
                        var item = Marshal.PtrToStructure<Item>(buffer + i * stride);
                        if (item.Status <= 1 && item.Name != IntPtr.Zero && Marshal.PtrToStringUni(item.Name).StartsWith(who, StringComparison.OrdinalIgnoreCase))
                            total += item.Bytes;
                    }
                    return total > 0 ? total : -1; // a rendering 4K player cannot be using zero bytes
                }
                catch (Exception ex) { Debug.Log("LAB MATRIX dedicated memory unavailable " + ex.Message); return -1; }
                finally { if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer); if (q != IntPtr.Zero) PdhCloseQuery(q); }
            }
        }

        const int Samples = 96;
        static double Median(double[] sorted) => (sorted[Samples / 2 - 1] + sorted[Samples / 2]) * .5;
        static int Lights() => Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        static int Sources() => Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        static int Readouts() => Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => t.name == "Ore Monitor readout");

        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer);
            var s = new Studio(64, 64);
            yield return s.Frames(3);
            s.GameGrade();
            s.Room(1);
            s.Sun(new Vector3(1.2f, 1.5f, 2), Color.white, 2.2f);
            s.Target(3840, 2160, false);
            s.Cam.fieldOfView = 80;
            s.Look(Vector3.forward * 7, Vector3.zero);
            var probe = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            var places = Enumerable.Range(0, 100).Select(i => new Vector3(i % 10 - 4.5f, i / 10 - 4.5f, 0)).OrderBy(v => v.sqrMagnitude).ToArray();
            using (var first = new Stage())
            {
                var m = first.Bank.Create(Vector3.zero, Quaternion.identity);
                var rock = LookTest.Rock(m.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial, false, 2);
                foreach (var p in places) LookTest.Block(p - Vector3.forward * .5f, rock);
                Object.Destroy(m);
            }
            yield return s.Frames(20);
            int originalLights = Lights(), originalSources = Sources(), originalReadouts = Readouts();
            Debug.Log($"LAB MATRIX 3840x2160 residentDrawer={Studio.DrawerActive()} samples={Samples} dt=1/60 pidOnly=true bytes=-1_if_unavailable resident={Memory.Resident()} dedicated={Memory.Dedicated()}");
            foreach (int n in new[] { 1, 10, 50, 100 })
            {
                using (var stage = new Stage())
                {
                    var views = new List<OreMonitorView>();
                    stage.Eye = Vector3.forward * 7;
                    for (int i = 0; i < n; i++)
                        views.Add(stage.Place(stage.Pit.Add(FieldTest.Ids[i % 11], 60000 - i).Machine(100 + i * .3, 1 + i % 7), places[i], false));
                    // Warm the complete 60-second averaging window and all independent screens.
                    for (int i = 0; i < 7; i++) { stage.Skip(10, .1); yield return null; }
                    foreach (int z in new[] { 7, 24, 42 })
                    {
                        stage.Eye = Vector3.forward * z;
                        s.Look(stage.Eye.Value, Vector3.zero);
                        stage.Skip(6, .1); // flush the two-second screen cache when asleep
                        for (int i = 0; i < 16; i++) { stage.Step(); s.Cam.Render(); yield return null; }
                        var cpu = new double[Samples];
                        var whole = new double[Samples];
                        var watch = new Stopwatch();
                        int reads = stage.Pit.Reads, changes = views.Sum(v => ((Stand)v.Device).Changes);
                        for (int i = 0; i < Samples; i++)
                        {
                            watch.Restart();
                            stage.Step();
                            cpu[i] = watch.Elapsed.TotalMilliseconds * 1000;
                            s.Cam.Render();
                            var old = RenderTexture.active;
                            RenderTexture.active = s.Cam.targetTexture;
                            probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
                            RenderTexture.active = old;
                            whole[i] = watch.Elapsed.TotalMilliseconds;
                            yield return null;
                        }
                        // Measure only outside the timed window. The synchronized total
                        // includes update, rendering on CPU and GPU, and 1 px readback.
                        Array.Sort(cpu); Array.Sort(whole);
                        reads = stage.Pit.Reads - reads;
                        changes = views.Sum(v => ((Stand)v.Device).Changes) - changes;
                        int active = views.Count(v => v.State == OreMonitorState.Active);
                        int screens = views.Count(v => v.Display.enabled);
                        var lights = views.SelectMany(v => v.Model.GetComponentsInChildren<Light>(true)).ToArray();
                        int on = lights.Count(l => l.isActiveAndEnabled);
                        var renderers = views.SelectMany(v => v.Model.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
                        int mats = renderers.SelectMany(r => r.sharedMaterials).Distinct().Count();
                        int voices = Sources() - originalSources;
                        int playing = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Count(a => a.isPlaying);
                        Debug.Log(FormattableString.Invariant($"LAB MATRIX n={n} z={z} cpuMeanUs={cpu.Average():F2} cpuMedianUs={Median(cpu):F2} cpuP95Us={cpu[91]:F2} syncMedianMs={Median(whole):F3} syncP95Ms={whole[91]:F3} resident={Memory.Resident()} dedicated={Memory.Dedicated()} unityTextureBytes={Texture.currentTextureMemory} managed={GC.GetTotalMemory(false)} active={active} screens={screens} maps={stage.Scene.Screens} lights={lights.Length} enabledLights={on} renderers={renderers.Length} enabledRenderers={renderers.Count(r => r.enabled)} materials={mats} audio={voices} playing={playing} reads={reads} changes={changes}"));
                        int expected = z >= 35 ? 0 : n;
                        Result.Check($"matrix {n} at z={z} m: independent deposits, expected screens and pooled audio", active == n && screens == expected &&
                            stage.Scene.Sites == n && stage.Scene.Screens == expected && voices == OreMonitorSettings.MaxLoops + OreMonitorSettings.MaxSignals &&
                            (expected != 0 || reads == 0 && on == 0 && playing == 0), $"active={active}, screens={screens}, maps={stage.Scene.Screens}, sources={voices}");
                    }
                }
                yield return s.Frames(4);
                int leftLights = Lights() - originalLights, leftAudio = Sources() - originalSources, leftMaps = Readouts() - originalReadouts;
                Result.Check($"matrix {n}: remove and dispose", leftLights == 0 && leftAudio == 0 && leftMaps == 0, $"extra lights={leftLights}, audio={leftAudio}, readouts={leftMaps}");
            }
            Object.Destroy(probe);
        }
    }
}
