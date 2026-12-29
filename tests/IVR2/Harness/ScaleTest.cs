using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lab
{
    // The game never shows a plain full-resolution picture. Its camera uses temporal antialiasing with dynamic resolution, upscaled by STP, and its adaptive
    // graphics may drop to 73, 64, 55, 32 or 23 % of width and height (PGDynamicResolution). Readout and distance effect have to look the same there.
    public static class ScaleTest
    {
        static readonly (string name, float? factor, float percent)[] Modes = { ("plain", null, 100), ("game 100 %", 1, 100), ("game 55 %", .5f, 55), ("game 32 %", .25f, 32.5f), ("game 23 %", .15f, 23.5f) };
        static readonly float[] Far = { 5, 20, 25, 30, 40 };

        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(64, 64); yield return s.Frames(3); s.NoBloom(); s.Room(.35f); s.Cam.farClipPlane = 400; s.Target(FadeTest.W, FadeTest.H, true);
            var bank = DeviceTest.Load(); bank.Create(Vector3.zero, Quaternion.identity); yield return s.Frames(40);
            var on = Shader.GetGlobalVector("_OreMonitorPanel"); var dark = new Vector4(0, on.y, on.z, on.w);

            // 1. Distance effect in the telephoto view of FadeTest
            var b = new Dictionary<(int, float), float>(); var e = new Dictionary<(int, float), float>(); bool scaled = true; var calm = new float[Modes.Length]; var noise = new float[Modes.Length];
            for (int m = 0; m < Modes.Length; m++)
            {
                s.GameCamera(Modes[m].factor); Shader.SetGlobalVector("_OreMonitorPanel", dark); yield return FadeTest.At(s, 40, 40); float zero = FadeTest.bright; Shader.SetGlobalVector("_OreMonitorPanel", on);
                var (width, stp) = s.Internal(); bool right = Mathf.Abs(width - FadeTest.W * Modes[m].percent / 100f) < FadeTest.W * .03f && stp == (Modes[m].factor != null); scaled &= right;
                foreach (float d in Far) { yield return FadeTest.At(s, d, 40); b[(m, d)] = FadeTest.bright - zero; e[(m, d)] = FadeTest.sharp; if (d == 25) { var one = (Color[])FadeTest.px.Clone(); for (int f = 0; f < 16; f++) { yield return s.Frames(1); var now = FadeTest.Diff(s.Measure(), one); calm[m] = Mathf.Max(calm[m], now.panel); noise[m] = Mathf.Max(noise[m], now.rest); } } }
                Debug.Log($"LAB SCALE {Modes[m].name}: {width} of {FadeTest.W} px, STP {stp}. " + string.Join("  ", Far.Select(d => $"{d}m brightness {b[(m, d)] / b[(0, 5)]:P1} edges {e[(m, d)] / e[(0, 5)]:P1}")) + $"  frame to frame: readout {calm[m]:E1}, rest of the monitor {noise[m]:E1}");
            }
            Result.Check("the lab renders at the game's reduced resolutions and upscales with STP", scaled, "");
            var low = Enumerable.Range(1, Modes.Length - 1);
            Result.Check("20-30 m: the same brightness at every render resolution", low.All(m => new[] { 20f, 25, 30 }.All(d => Mathf.Abs(b[(m, d)] - b[(0, d)]) < .02f * b[(0, 5)])), "");
            Result.Check("20-30 m: just as soft at every render resolution, no sharp edges come back", low.All(m => new[] { 20f, 25, 30 }.All(d => e[(m, d)] < 1.5f * e[(0, d)])), string.Join(", ", new[] { 20f, 25, 30 }.Select(d => $"{d} m up to {low.Max(m => e[(m, d)] / e[(0, d)]):F1} times")));
            Result.Check("40 m: dark at every render resolution", low.All(m => Mathf.Abs(b[(m, 40)]) < 1e-3f * b[(0, 5)]), "");
            Result.Check("still camera: the blurred readout is calmer than the rest of the picture", low.All(m => calm[m] <= noise[m]), string.Join(", ", low.Select(m => $"{calm[m]:E1} against {noise[m]:E1}")));

            // 2. Reading at normal distances on a 4K screen, game grading
            s.GameCamera(null); s.Target(FadeTest.W, FadeTest.H, false); s.GameGrade(); s.Sun(new Vector3(1.2f, 1.5f, 2), Color.white, 1f);
            for (int m = 0; m < Modes.Length; m++) foreach (float d in new[] { 20f, 30 }) { s.GameCamera(Modes[m].factor); s.Look(new Vector3(0, 0, .1325f + d), new Vector3(0, 0, .1325f)); s.Cam.fieldOfView = 2 * Mathf.Atan(.42f / d) * Mathf.Rad2Deg; yield return s.Frames(40); s.Capture($"tele_{d}_{m}{(int)Modes[m].percent:000}"); }
            s.Target(3840, 2160, false); s.Cam.fieldOfView = 80; var least = Modes.Select(_ => Enumerable.Repeat(99f, LampTest.Count).ToArray()).ToArray();
            foreach (float d in new[] { 1.2f, 2, 3 })
            {
                s.Look(new Vector3(0, .25f, d), new Vector3(0, 0, .1325f)); Color32[] clean = null; var c = new float[LampTest.Count];
                for (int m = 0; m < Modes.Length; m++)
                {
                    s.GameCamera(Modes[m].factor); yield return s.Frames(40); var shot = s.Capture($"read_{d * 100:000}_{m}{(int)Modes[m].percent:000}"); if (m == 0) clean = (Color32[])shot.Clone(); LampTest.Read(s, clean, shot, c);
                    // At 23 % and 3 m the ore name is drawn less than 3 pixels high. No material can keep that readable, so it is only logged.
                    for (int v = 0; v < c.Length; v++) if (c[v] >= 0 && (m < 4 || d <= 2)) least[m][v] = Mathf.Min(least[m][v], c[v]); Debug.Log($"LAB SCALE reading {Modes[m].name}, {d} m: {LampTest.Show(c)}");
                }
            }
            for (int m = 1; m < Modes.Length; m++) Result.Check($"{(m == 4 ? "1.2-2 m" : "1.2-3 m")}, {Modes[m].name}: every value keeps a contrast of at least 3", least[m].All(v => v >= 3 && v < 99), "lowest: " + LampTest.Show(least[m]));
            s.GameCamera(null); bank.Dispose();
        }
    }
}
