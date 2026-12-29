using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Lab
{
    // The production scene decides which readings are extracting. For pixel comparisons
    // freeze those readings and all illumination, and change only the shared LCD phases,
    // published by the plugin's own ScreenMap.Motion.
    public static class MotionTest
    {
        const string Phase = "_OreMonitorMotion", Spin = "_OreMonitorSpin", Flags = "_IridescenceThicknessRemap";
        static Vector4 At(double t) => new Vector4((float)Math.Sin(t % 8 * Math.PI / 4), -(float)Math.Cos(t % 8 * Math.PI / 4),
            (float)(t % 2 / 2), (float)(t % 3 / 3));
        // The approved motion: D3 one clockwise revolution in 6 s, G1 the 16 frames of the sheet at 60 ms.
        static Vector4 Turn(double t) => new Vector4((float)(t / 6 % 1), (float)(Math.Floor(t / .06) % 16), 0, 0);
        static readonly MethodInfo motion = typeof(ScreenMap).GetMethod("Motion", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        static void Publish(double t) => motion.Invoke(null, new object[] { t });

        // Front camera, no temporal reconstruction. Origin is the top left of the 1152x704
        // LCD, whereas ReadPixels starts at the bottom. World +X goes left in this view.
        public struct Change { public int Clock, Ticks, Ring, Core, Drill, Bit, Frame, Other; public override string ToString() =>
            $"clock {Clock}, telemetry {Ticks}, ring {Ring}, ore icon {Core}, drill {Drill} (bit {Bit}, frame {Frame}), outside {Other}"; }
        readonly struct Panel
        {
            readonly int width, height;
            readonly float left, top, dx, dy;
            public Panel(Studio s, GameObject model)
            {
                var b = OreMonitorAssets.Part(model, "Display").bounds;
                var corner = new Vector3(b.extents.x, b.extents.y, 0);
                var a = s.Cam.WorldToScreenPoint(b.center + corner);
                var z = s.Cam.WorldToScreenPoint(b.center - corner);
                width = s.W; height = s.H; left = a.x; top = a.y; dx = (z.x - a.x) / 1152; dy = (a.y - z.y) / 704;
                if (dx < .45f || dy < .45f || left < 0 || z.x > width || z.y < 0 || top > s.H)
                    throw new Exception($"Invalid LCD projection {a} to {z}");
            }
            public float Scale => dx;
            // margin widens the ring and drill zones by the blur of a distant LCD, threshold is the change in 8-bit levels that counts.
            public Change Compare(Color32[] first, Color32[] next, int margin = 0, int threshold = 8)
            {
                var c = new Change();
                for (int j = Mathf.CeilToInt(top - 704 * dy); j < (int)top; j++)
                for (int i = Mathf.CeilToInt(left); i < (int)(left + 1152 * dx); i++)
                {
                    var a = first[j * width + i]; var b = next[j * width + i];
                    if (Math.Abs(a.r - b.r) <= threshold && Math.Abs(a.g - b.g) <= threshold && Math.Abs(a.b - b.b) <= threshold) continue;
                    float x = (i + .5f - left) / dx, y = (top - j - .5f) / dy;
                    float r = Mathf.Sqrt((x - 168) * (x - 168) + (y - 201) * (y - 201));
                    if (Math.Abs(x - 667.5f) < 41 && Math.Abs(y - 555.5f) < 41) c.Clock++;
                    else if (Math.Abs(x - 566.5f) < 60 && Math.Abs(y - 455) < 15) c.Ticks++;
                    else if (r < 70) c.Core++;
                    else if (r < 146 + margin) c.Ring++;
                    else if (Math.Abs(x - 131) < 47 + margin && Math.Abs(y - 555.5f) < 70 + margin)
                    {
                        c.Drill++;
                        if (x > 112 && x < 150 && y > 520 && y < 596) c.Bit++; else c.Frame++;
                    }
                    else c.Other++;
                }
                return c;
            }
            // Grey pickaxe and cyan drill pixels in the tool box, cyan ring pixels in the annulus.
            public (int grey, int drill, int ring) Art(Color32[] image)
            {
                int grey = 0, drill = 0, ring = 0;
                for (int j = Mathf.CeilToInt(top - 704 * dy); j < (int)top; j++)
                for (int i = Mathf.CeilToInt(left); i < (int)(left + 1152 * dx); i++)
                {
                    float x = (i + .5f - left) / dx, y = (top - j - .5f) / dy;
                    var a = image[j * width + i];
                    bool cyan = a.g > 110 && a.b > 100 && a.r < a.g * .6f;
                    if (Math.Abs(x - 131) < 47 && Math.Abs(y - 555.5f) < 70)
                    {
                        if (a.r > 75 && Math.Abs(a.r - a.g) < 25 && Math.Abs(a.g - a.b) < 25) grey++;
                        if (cyan) drill++;
                    }
                    float r = Mathf.Sqrt((x - 168) * (x - 168) + (y - 201) * (y - 201));
                    if (r > 80 && r < 140 && cyan) ring++;
                }
                return (grey, drill, ring);
            }
            int Green(Color32[] image, float x, float y) =>
                image[(int)(top - y * dy) * width + (int)(left + x * dx)].g;
            float Light(Color32[] image, float x, float y)
            {
                float u = left + x * dx - .5f, v = top - y * dy - .5f;
                int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v); float fu = u - i, fv = v - j;
                int w = width, h = height;
                float L(int a, int b) { var c = image[Mathf.Clamp(b, 0, h - 1) * w + Mathf.Clamp(a, 0, w - 1)]; return c.r * .2126f + c.g * .7152f + c.b * .0722f; }
                return Mathf.Lerp(Mathf.Lerp(L(i, j), L(i + 1, j), fu), Mathf.Lerp(L(i, j + 1), L(i + 1, j + 1), fu), fv);
            }
            // Brightness of the D3 annulus around its centre, half a degree a step, angle clockwise from 3 o'clock on the LCD.
            public float[] Profile(Color32[] image)
            {
                var p = new float[720];
                for (int k = 0; k < 720; k++)
                {
                    float a = k * .5f * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    for (float r = 86; r <= 134; r += 4) p[k] += Light(image, 168 + r * c, 201 + r * s);
                }
                float mean = p.Average();
                for (int k = 0; k < 720; k++) p[k] -= mean;
                return p;
            }
            public bool Hand(Color32[] image, double t)
            {
                Vector4 v = At(t);
                return Green(image, 667.5f + 27 * v.x, 555.5f + 27 * v.y) >
                       Green(image, 667.5f - 27 * v.x, 555.5f - 27 * v.y) + 65;
            }
            public (int lit, int peak) Ticks(Color32[] image)
            {
                int lit = 0, peak = -1, best = -1;
                for (int k = 0; k < 9; k++)
                {
                    float x = 522.5f + k * 11;
                    int value = Green(image, x, 451);
                    if (value > Green(image, x + 5.5f, 451) + 25) lit++;
                    if (value > best) { best = value; peak = k; }
                }
                return (lit, peak);
            }
        }
        // The clockwise turn, in degrees, that best maps the first ring picture onto the second, within +-15.
        static (float degrees, float fit) Rotation(float[] first, float[] next)
        {
            float best = float.NegativeInfinity, at = 0, norm = 0;
            for (int k = 0; k < 720; k++) norm += first[k] * first[k];
            for (int s = -30; s <= 30; s++)
            {
                float sum = 0;
                for (int k = 0; k < 720; k++) sum += next[k] * first[((k - s) % 720 + 720) % 720];
                if (sum > best) { best = sum; at = s * .5f; }
            }
            return (at, best / Math.Max(norm, 1e-6f));
        }

        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer);
            var s = new Studio(64, 64);
            yield return s.Frames(4);
            s.Room(.3f);
            s.NoBloom();
            s.Hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
            using var stage = new Stage();
            var vein = stage.Pit.Add(88, 40000).Machine(1, 20, 104, 108).Machine(1, 20, 112);
            var device = stage.Place(vein, Vector3.zero, false);
            stage.Skip(2);
            var initial = device.State;
            stage.Skip(4);
            var cutting = device.Shown;
            var map = device.Screen;
            var material = device.Display.sharedMaterial;
            var source = material.GetTexture("_EmissiveColorMap");
            var cutFlags = material.GetVector(Flags);
            bool synchronized = Vector4.Distance(Shader.GetGlobalVector(Phase), At(stage.Clock)) < 1e-4f &&
                Vector4.Distance(Shader.GetGlobalVector(Spin), Turn(stage.Clock)) < 1e-4f;
            stage.Skip(4);
            var stopped = device.Shown;
            var stopFlags = material.GetVector(Flags);
            bool kept = device.Screen == map && device.Display.sharedMaterial == material && material.GetTexture("_EmissiveColorMap") == source;
            stage.Skip(4);
            var again = device.Shown;
            var againFlags = material.GetVector(Flags);
            synchronized &= Vector4.Distance(Shader.GetGlobalVector(Phase), At(stage.Clock)) < 1e-4f &&
                Vector4.Distance(Shader.GetGlobalVector(Spin), Turn(stage.Clock)) < 1e-4f;
            Result.Check("motion: an interrupted cutter stays RESUMING with activity on/off/on and no ETA",
                initial == OreMonitorState.Paused && cutting.Extracting && !stopped.Extracting && again.Extracting &&
                new[] { cutting, stopped, again }.All(r => r.State == OreMonitorState.Resuming && r.Rate < 0 && r.Eta == "---"),
                $"{initial}, {cutting.Label}/{cutting.Extracting}, {stopped.Label}/{stopped.Extracting}, {again.Label}/{again.Extracting}");
            Result.Check("motion: production scene publishes the 8/2/3 s, D3 6 s and G1 16 x 60 ms phases and retains the screen across interruptions",
                kept && synchronized && device.Screen == map && device.Display.sharedMaterial == material, $"phase={synchronized}, kept={kept}");
            Result.Check("motion: G1 drill runs while extracting, stops with the extraction and runs again; the D3 ring keeps analysing in RESUMING",
                cutFlags.x == 1 && cutFlags.z == 1 && stopFlags.x == 1 && stopFlags.z == 0 && againFlags.x == 1 && againFlags.z == 1,
                $"ring/drill flags {cutFlags.x}/{cutFlags.z} -> {stopFlags.x}/{stopFlags.z} -> {againFlags.x}/{againFlags.z}");
            var times = new[] { 0, .03, .059, .061, 5.99, 6.03, 123.45, 86400.07 };
            bool formula = times.All(t => { Publish(t); return Vector4.Distance(Shader.GetGlobalVector(Spin), Turn(t)) < 1e-4f; });
            Result.Check("motion: D3 turns and G1 frames follow the approved timing", formula,
                string.Join(", ", times.Select(t => { Publish(t); var v = Shader.GetGlobalVector(Spin); return $"{t}s {v.x:0.0000}/{v.y}"; })));
            stage.Scene.Remove(device);
            stage.Step();
            yield return null;

            // Fixed simultaneous readings isolate animation from ore changes and LED pulses.
            var data = new[] {
                new Reading(88, Quality.Complete, 248560, 365000, 320, true),
                new Reading(88, Quality.Finding),
                cutting,
                new Reading(88, Quality.Complete, 248560, 365000, 0),
                new Reading(84, Quality.Complete, 18250, 365000, 320, true),
                new Reading(84, Quality.Complete, 0, 365000, 0)
            };
            // What may move on each: clock hand, telemetry, D3 ring, G1 drill.
            var moves = new[] { (true, true, true, true), (false, true, true, false), (false, true, true, true),
                (false, false, true, false), (true, true, true, true), (false, false, false, false) };
            var models = new GameObject[data.Length];
            var maps = new ScreenMap[data.Length];
            var panels = new Panel[data.Length];
            var previous = Studio.Phases();
            try
            {
                s.Target(2592, 1728, false);
                var centre = new Vector3(0, 0, .1325f);
                s.Look(centre + Vector3.forward * 4, centre);
                s.Cam.fieldOfView = 2 * Mathf.Atan(1.08f / 4) * Mathf.Rad2Deg;
                OreMonitorAssets.SetEye(s.Cam.transform.position);
                for (int i = 0; i < data.Length; i++)
                {
                    models[i] = stage.Bank.Create(new Vector3(1 - i % 3, .5f - i / 3, 0), Quaternion.identity);
                    maps[i] = stage.Bank.NewScreen();
                    maps[i].Update(data[i]);
                    stage.Bank.Show(models[i], data[i].State, maps[i]);
                    panels[i] = new Panel(s, models[i]);
                }
                var materials = maps.Select(m => m.Material).ToArray();
                var textures = materials.Select(m => m.GetTexture("_EmissiveColorMap")).ToArray();
                Publish(0);
                yield return s.Frames(40);
                Color32[] frame = null;
                IEnumerator Sample(double t, string name = null)
                {
                    Publish(t);
                    yield return s.Frames(4);
                    frame = s.Capture(name);
                }
                // Mid-frame times: the drill is in frame 0 at 0.03 s and in frame 0 again 0.96 s later.
                yield return Sample(.03, "motion_000");
                var start = frame;
                for (int i = 0; i < maps.Length; i++) maps[i].Update(data[i], 1);
                yield return Sample(1.03, "motion_1000");
                for (int i = 0; i < panels.Length; i++)
                {
                    var d = panels[i].Compare(start, frame);
                    var (hand, activity, ring, drill) = moves[i];
                    Result.Check($"GPU {data[i].Label}: only valid indicators move, the ore icon and the drill frame never",
                        (hand ? d.Clock > 20 : d.Clock == 0) && (activity ? d.Ticks > 15 : d.Ticks == 0) && (ring ? d.Ring > 400 : d.Ring == 0) &&
                        (drill ? d.Bit > 15 : d.Drill == 0) && d.Frame == 0 && d.Core == 0 && d.Other == 0, d.ToString());
                    var art = panels[i].Art(start);
                    Result.Check($"GPU {data[i].Label}: G1 drill and D3 ring replace pickaxe and octagon, readout assets remain",
                        art.grey < 20 && art.drill > 150 && art.ring > 600 && maps[i].Matches(data[i]) && !maps[i].Animating &&
                        OreMonitorAssets.Part(models[i], "Display").sharedMaterial == materials[i] &&
                        materials[i].GetTexture("_EmissiveColorMap") == textures[i] &&
                        materials[i].GetVector(Flags).x == (ring ? 1 : 0) && materials[i].GetVector(Flags).z == (drill ? 1 : 0),
                        $"grey pickaxe pixels {art.grey}, cyan drill {art.drill}, cyan ring {art.ring}, flags {materials[i].GetVector(Flags)}");
                }
                var active = panels[0];
                var scan = panels[1];
                var ticks = active.Ticks(frame);
                var slow = scan.Ticks(frame);
                bool turns = active.Hand(start, 0) && active.Hand(frame, 1);
                yield return Sample(1.53);
                var right = active.Ticks(frame);
                var middle = scan.Ticks(frame);
                Result.Check("GPU nine separated ticks sweep right, with a slower scan", ticks.lit == 9 && slow.lit == 9 &&
                    ticks.peak == 4 && slow.peak < ticks.peak && right.peak > ticks.peak && middle.peak == 4,
                    $"active {ticks} -> {right}, scan {slow} -> {middle} (count, peak index)");
                yield return Sample(2.03);
                turns &= active.Hand(frame, 2);
                bool fastCycle = active.Compare(start, frame).Ticks == 0 && scan.Compare(start, frame).Ticks > 15;
                yield return Sample(3.03);
                Result.Check("GPU activity repeats at 2 s, scanning at 3 s", fastCycle && scan.Compare(start, frame).Ticks == 0 &&
                    active.Compare(start, frame).Ticks > 15, $"2 s={fastCycle}");
                yield return Sample(4.03);
                turns &= active.Hand(frame, 4);
                yield return Sample(6.03);
                turns &= active.Hand(frame, 6);
                var revolution = active.Compare(start, frame);
                yield return Sample(8.03);
                Result.Check("GPU clock turns clockwise in eight seconds and returns to noon",
                    turns && active.Compare(start, frame).Clock == 0, $"direction samples={turns}");
                Result.Check("GPU D3 ring completes one revolution in six seconds", revolution.Ring == 0 && revolution.Core == 0,
                    $"6 s against 0 s: {revolution}");

                // D3 direction and speed: 6 degrees each 0.1 s. Small steps, since the segments repeat every 32.5 and the dashes every 12.5 degrees.
                string steps = ""; bool clockwise = true;
                foreach (int i in new[] { 0, 3 })
                {
                    float[] before = null;
                    for (int k = 0; k < 4; k++)
                    {
                        yield return Sample(2.03 + k * .1, i == 0 ? $"motion_d3_{k}" : null);
                        var p = panels[i].Profile(frame);
                        if (before != null)
                        {
                            var (degrees, fit) = Rotation(before, p);
                            clockwise &= Math.Abs(degrees - 6) <= 1.5f && fit > .8f;
                            steps += $"{data[i].Label} {degrees:0.0} deg fit {fit:0.00}; ";
                        }
                        before = p;
                    }
                }
                Result.Check("GPU D3 ring turns clockwise at 60 degrees a second", clockwise, steps);

                // G1: 16 different consecutive frames, the 17th is the first again; only the bit moves.
                int distinct = 0, frameMoved = 0, coreMoved = 0; bool loops = false;
                Color32[] first = null, last = null;
                for (int k = 0; k <= 16; k++)
                {
                    yield return Sample(2.43 + k * .06, k < 16 ? $"motion_g1_{k:00}" : null);
                    if (first == null) first = frame;
                    if (last != null)
                    {
                        var d = active.Compare(last, frame);
                        if (d.Bit > 15) distinct++;
                        frameMoved += d.Frame; coreMoved += d.Core;
                    }
                    if (k == 16) loops = active.Compare(first, frame).Drill == 0;
                    last = frame;
                }
                Result.Check("GPU G1 drill cycles its 16 frames, only the internal drill moves", distinct == 16 && loops && frameMoved == 0 && coreMoved == 0,
                    $"changed steps {distinct}/16, loops {loops}, frame pixels {frameMoved}, ore icon pixels {coreMoved}");

                // A stop of extraction stops the drill in its rest frame; the ring continues while RESUMING keeps analysing.
                yield return Sample(2.21);
                var running = frame;
                maps[2].Update(stopped, 8);
                maps[2].Advance(9);
                yield return Sample(2.21, "motion_interrupted");
                var interrupted = frame;
                yield return Sample(3.21);
                var held = panels[2].Compare(interrupted, frame);
                var rest = panels[2].Compare(running, interrupted);
                Result.Check("GPU short interruption stops RESUMING telemetry and the drill only on the affected device, the ring analyses on",
                    held.Clock + held.Ticks + held.Drill + held.Other + held.Core == 0 && held.Ring > 400 && rest.Bit > 15 && rest.Frame == 0 &&
                    active.Compare(interrupted, frame).Ticks > 15 && panels[2].Compare(start, interrupted).Ticks > 15,
                    $"interrupted {held}; drill to rest frame {rest.Bit}");
                maps[2].Update(again, 10);
                maps[2].Advance(11);
                yield return Sample(2.21);
                var resumed = frame;
                yield return Sample(3.21);
                var moving = panels[2].Compare(resumed, frame);
                Result.Check("GPU resumed progress restores telemetry and the drill without inventing ETA", moving.Clock == 0 &&
                    moving.Ticks > 15 && moving.Bit > 15 && moving.Ring > 400 && moving.Frame == 0 && moving.Other == 0, moving.ToString());

                // Depletion holds the ring at the angle last seen, without a jump.
                yield return Sample(2.53);
                var seen = frame;
                var empty = new Reading(84, Quality.Complete, 0, 365000, 0);
                maps[4].Update(empty, 12);
                maps[4].Advance(13);
                yield return Sample(2.53, "motion_depleted");
                var still = frame;
                yield return Sample(4.53);
                var stays = panels[4].Compare(still, frame);
                var jump = panels[4].Compare(seen, still);
                Result.Check("GPU DEPLETED holds the D3 ring where it stopped and parks the drill",
                    stays.Ring + stays.Drill + stays.Clock + stays.Ticks + stays.Core == 0 && jump.Ring == 0 && jump.Frame == 0 &&
                    Math.Abs(materials[4].GetVector(Flags).y - Turn(2.53).x) < 1e-4f, $"after {stays}; at the stop {jump}");

                // Hold camera magnification constant, move only the game's selected eye: clock and ticks fade by 12 m, D3 and G1 stay to 35 m.
                OreMonitorAssets.SetEye(centre + Vector3.forward * 14);
                yield return Sample(.03);
                var far = frame;
                yield return Sample(1.03, "motion_far");
                // The LCD blur of 14 m spreads each change by tens of LCD pixels; the drill bit's frame change fades to a level or two.
                var distant = active.Compare(far, frame, 48);
                var faint = active.Compare(far, frame, 48, 0);
                Result.Check("GPU distant LCD skips clock and telemetry, the D3 ring keeps turning, G1 keeps its frames below visibility",
                    distant.Clock + distant.Ticks + distant.Other + distant.Core == 0 && distant.Ring > 200 && faint.Clock + faint.Ticks == 0 &&
                    materials[0].GetVector(Flags).z == 1, $"over 8 levels: {distant}; any change: drill {faint.Drill}, clock {faint.Clock}, telemetry {faint.Ticks}");
                var target = OreMonitorAssets.Part(models[0], "Display").bounds.center;
                s.Look(target + Vector3.forward * 2, target);
                s.Cam.fieldOfView = 2 * Mathf.Atan(.32f / 2) * Mathf.Rad2Deg;
                OreMonitorAssets.SetEye(s.Cam.transform.position);
                for (int k = 0; k < 6; k++) yield return Sample(1.03 + k * .25, $"motion_active_{k}");
            }
            finally
            {
                Studio.Phases(previous);
                for (int i = 0; i < maps.Length; i++)
                {
                    if (models[i]) Object.Destroy(models[i]);
                    maps[i]?.Dispose();
                }
            }
        }
    }
}
