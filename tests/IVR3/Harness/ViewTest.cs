using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Lab
{
    // Does the player SEE the readout fade? Natural 80 degree view and the game's 20 degree zoom, 4K, the game's grading, no telephoto trick.
    // The mod's own scene decides what is drawn. Only the ore and the clock are simulated.
    // Brightness is the light that really leaves the player's screen (after grading, decoded from sRGB), averaged over the panel, without the panel's own reflections.
    // The perceived share is its 1/2.2 power. The approved picture: full until 10 m, then evenly down to nothing at 35 m.
    public static class ViewTest
    {
        public static readonly float[] Distances = { 5, 10, 12.5f, 15, 17.5f, 20, 22.5f, 25, 27.5f, 30, 32.5f, 34, 34.9f, 35, 40, 45 };
        static float Light(Color32 c) => .2126f * Mathf.GammaToLinearSpace(c.r / 255f) + .7152f * Mathf.GammaToLinearSpace(c.g / 255f) + .0722f * Mathf.GammaToLinearSpace(c.b / 255f);
        static double Mean(Color32[] px, int w, RectInt r) { double sum = 0; for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) sum += Light(px[y * w + x]); return sum / (r.width * r.height); }
        // Contrast that is left of the text and bars: spread of the light inside the panel relative to its mean. Blur lowers it.
        static double Detail(Color32[] px, Color32[] dark, int w, RectInt r) { double sum = 0, sq = 0; int n = 0; for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) { double v = Math.Max(0, Light(px[y * w + x]) - Light(dark[y * w + x])); sum += v; sq += v * v; n++; } double mean = sum / n; return mean < 2e-5 ? 0 : Math.Sqrt(Math.Max(0, sq / n - mean * mean)) / mean; }

        // A dead screen as the mod itself leaves it: the information renderer off, the black surface on
        static void Dead(OreMonitorView v, bool dead) { v.Display.enabled = !dead; OreMonitorAssets.Part(v.Model, "DisplayOff").enabled = dead; }

        // Mean of 16 pictures. The camera moves by parts of a pixel from picture to picture, so a single one shimmers at the edges.
        static IEnumerator Several(Studio s, RectInt r, float[] sum)
        {
            for (int n = 0; n < 16; n++) { yield return s.Frames(1); var px = s.Capture(null); int i = 0; for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) { var c = px[y * s.W + x]; sum[i++] += Mathf.Max(c.r, Mathf.Max(c.g, c.b)) / 16f; } }
        }

        // Exploration: which exponent makes the light on the screen fall evenly, with the blur that belongs to it
        static IEnumerator Sweep(Studio s, Stage stage, OreMonitorView v, Light key)
        {
            var ds = new[] { 10f, 12.5f, 15, 17.5f, 20, 22.5f, 25, 27.5f, 30, 32.5f, 34 }; var at = new Vector3(0, 0, .1325f); var panel = Shader.GetGlobalVector("_OreMonitorPanel");
            foreach (bool owner in new[] { false, true })
            {
                Natural.OwnerGrade(s, owner); s.GameCamera(owner ? Natural.Internal35 : 1); key.intensity = owner ? .06f : .5f; s.Room(owner ? .045f : .35f); yield return s.Frames(6); int settle = owner ? 20 : 10; var tries = (from p in new[] { 1.4f, 1.6f, 1.8f, 2f, 2.2f } from b in new[] { .24f } select (p, b)).ToArray(); var rows = tries.ToDictionary(t => t, _ => ""); var full = new Dictionary<(float, float), double>();
                foreach (float d in ds)
                {
                    stage.Eye = at + Vector3.forward * d; s.Look(at + Vector3.forward * d, at); s.Cam.fieldOfView = Natural.Fov; stage.Skip(1.2); var r = Natural.Box(s, .33f, .19f, .1325f); Dead(v, true); yield return s.Frames(settle); double dark = Mean(s.Capture(null), s.W, r); Dead(v, false);
                    foreach (var t in tries)
                    {
                        Shader.SetGlobalVector("_OreMonitorDistance", new Vector4(10, 35, t.p, OreMonitorSettings.DisplayBlurPower)); Shader.SetGlobalVector("_OreMonitorPanel", new Vector4(panel.x, t.b, panel.z, panel.w)); yield return s.Frames(settle); double light = Math.Max(0, Mean(s.Capture(null), s.W, r) - dark); if (d == 10) full[t] = light;
                        rows[t] += FormattableString.Invariant($"  {d}m {Math.Pow(light / full[t], 1 / 2.2):P0}");
                    }
                }
                foreach (var t in tries) Debug.Log($"LAB SWEEP {(owner ? "own" : "std")} power {t.p} blur {t.b}: {rows[t]}"); Debug.Log("LAB SWEEP wanted " + string.Join("", ds.Select(d => FormattableString.Invariant($"  {d}m {1 - (d - 10) / 25:P0}"))));
            }
        }
        public static IEnumerator Go(RenderPipelineAsset drawer, RenderPipelineAsset classic)
        {
            Studio.Use(drawer); var s = new Studio(64, 64); yield return s.Frames(3); s.Target(Natural.W, Natural.H, false); s.Cam.farClipPlane = 200; s.Hd.backgroundColorHDR = Color.black;
            using var stage = new Stage(); var bank = stage.Bank; var vein = stage.Pit.Add(88, 24000).Machine(107, 12).Machine(119, 9); stage.Eye = new Vector3(0, 0, 5); var v = stage.Place(vein, Vector3.zero, false); Natural.Wall(v.Model); s.Room(.35f); var key = s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), .5f);
            stage.Skip(40); Result.Check("the monitor works before the walk", v.State == OreMonitorState.Active && Startup.Complete(v.Shown), v.Shown.Label);
            string part = Studio.Arg("-labPart", "all"); if (part == "sweep") { yield return Sweep(s, stage, v, key); yield break; }
            foreach (var (view, pipe, owner, scale, fov) in new[] { ("std", drawer, false, 1f, Natural.Fov), ("zoom", drawer, false, 1f, Natural.Zoom), ("own", drawer, true, Natural.Internal35, Natural.Fov), ("ownzoom", drawer, true, Natural.Internal35, Natural.Zoom), ("classic", classic, false, 1f, Natural.Fov) })
            {
                if (part != "all" && !part.Split('+').Contains(view)) continue;
                Studio.Use(pipe); Natural.OwnerGrade(s, owner); s.GameCamera(scale); key.intensity = owner ? .06f : .5f; s.Room(owner ? .045f : .35f); yield return s.Frames(6); int settle = scale == 1f ? 14 : 24;
                var share = new Dictionary<float, double>(); var detail = new Dictionary<float, double>(); double full = 0, crisp = 0; int left = 0; bool cut = true, lit = true; string row = "", shot = "", lamps = "";
                foreach (float d in new[] { 10f }.Concat(Distances))
                {
                    var at = new Vector3(0, 0, .1325f); stage.Eye = at + Vector3.forward * d; s.Look(at + Vector3.forward * d, at); s.Cam.fieldOfView = fov; stage.Skip(2.2); stage.Peak(v, Lamp.Green);
                    yield return s.Frames(settle); var px = (Color32[])s.Capture(null).Clone(); bool on = v.Display.enabled; if (full > 0) cut &= on == d < 35;
                    float perMetre = s.H / (2 * d * Mathf.Tan(fov / 2 * Mathf.Deg2Rad)); int side = Mathf.Min(s.H, Mathf.RoundToInt(1.2f * perMetre)); var r = Natural.Box(s, .33f, .19f, .1325f); Natural.Save(s, px, Natural.Around(s, side, side * 4 / 5), $"{view}_{d * 10:000}");
                    if (fov > 40 && (view == "std" || view == "own") && full > 0) Natural.Save(s, px, Natural.Around(s, 960, 540), $"wide_{view}_{d * 10:000}");
                    // Three pictures: as the mod shows it, the same with dark lamps, and a dead screen with dark lamps. The second and third give the light of the readout,
                    // the first and second the light of the lamps. Far away a strip is thinner than a pixel, so its light is the mean of several pictures.
                    int shots = d < 25 ? 1 : 8; var glow = new float[4]; for (int n = 0; n < shots; n++) { if (n > 0) yield return s.Frames(1); var p = n == 0 ? px : s.Capture(null); for (int k = 0; k < 4; k++) glow[k] += GlowTest.Whole(s, p, k, d) / shots; }
                    bank.Light(v.Leds, Lamp.Dark); yield return s.Frames(settle); var plain = (Color32[])s.Capture(null).Clone(); int rim = 1 + Mathf.CeilToInt((float)s.W / s.Internal().width); var q = new RectInt(r.xMin + Mathf.Min(rim, (r.width - 1) / 2), r.yMin + Mathf.Min(rim, (r.height - 1) / 2), Mathf.Max(1, r.width - 2 * rim), Mathf.Max(1, r.height - 2 * rim)); // without the pixels that already mix with the frame of the panel
                    var lightA = new float[q.width * q.height]; var lightB = new float[q.width * q.height]; if (d >= 35) yield return Several(s, q, lightA);
                    Dead(v, true); yield return s.Frames(settle); var dead = (Color32[])s.Capture(null).Clone(); if (d >= 35) yield return Several(s, q, lightB); Dead(v, !on); bank.Light(v.Leds, v.Lamp);
                    double light = Math.Max(0, Mean(plain, s.W, r) - Mean(dead, s.W, r)); if (full == 0) { full = light; crisp = Detail(plain, dead, s.W, r); continue; }
                    share[d] = Math.Pow(light / full, 1 / 2.2); detail[d] = Detail(plain, dead, s.W, r) / crisp;
                    if (d >= 35) { left += lightA.Zip(lightB, (a, b) => a - b).Count(x => x > 2); int worst = Enumerable.Range(0, lightA.Length).OrderByDescending(i => lightA[i] - lightB[i]).First(); Debug.Log(FormattableString.Invariant($"LAB VIEW {view} {d} m dead panel {q.width} x {q.height}, largest difference at {worst % q.width},{worst / q.width}: {lightA[worst]:F1} and {lightB[worst]:F1} of 255")); }
                    float least = float.MaxValue; for (int k = 0; k < 4; k++) least = Mathf.Min(least, glow[k] - GlowTest.Whole(s, plain, k, d)); lit &= least > .1f; lamps += FormattableString.Invariant($"  {d}m {least:F2}");
                    row += FormattableString.Invariant($"  {d}m {share[d]:P0}"); shot += FormattableString.Invariant($"  {d}m {detail[d]:P0}");
                }
                Debug.Log($"LAB VIEW {view} internal {s.Internal().width} perceived brightness{row}"); Debug.Log($"LAB VIEW {view} text contrast left{shot}"); Debug.Log($"LAB VIEW {view} least light of the four lamps{lamps}"); double noise = scale == 1f ? .004 : .02; double Step(float d) => Math.Max(.02, share[d]); // the reconstruction from 30 % resolution shimmers a little, and below 2 % there is only noise
                Result.Check($"{view}: full brightness until 10 m", Math.Abs(share[5] - 1) < .12, $"5 m {share[5]:P0}");
                Result.Check($"{view}: visibly dimmer at 15 m, clearly at 20 m, faint at 30 m", share[15] < .9 && share[20] < .72 && share[25] < .52 && share[30] < .32 && share[34] < .12, $"15 m {share[15]:P0}, 20 m {share[20]:P0}, 25 m {share[25]:P0}, 30 m {share[30]:P0}, 34 m {share[34]:P0}");
                Result.Check($"{view}: still readable as a lit display between 10 and 20 m", share[12.5f] > .75 && share[15] > .6 && share[20] > .4, "");
                Result.Check($"{view}: darker with every step from 10 to 35 m", Distances.Where(d => d >= 10 && d < 35).Zip(Distances.Where(d => d > 10 && d <= 35), (a, b) => Step(a) - Step(b)).All(x => x > -noise) && share[34.9f] < .06, $"34.9 m {share[34.9f]:P1}");
                Result.Check($"{view}: the mod switches the information renderer off exactly from 35 m", cut, "");
                Result.Check($"{view}: no information at all from 35 m", left == 0, $"{left} pixels lighter than a dead screen, mean of 16 pictures");
                Result.Check($"{view}: the lamps stay lit at every distance", lit, "");
            }
        }
    }
}
