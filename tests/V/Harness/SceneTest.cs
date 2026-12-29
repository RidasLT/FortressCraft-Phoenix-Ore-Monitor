using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Lab
{
    // Runs OreMonitorScene, the class that the mod itself runs every frame, and judges it by the pictures it produces.
    public static class SceneTest
    {
        const double Dt = 1 / 60.0;
        // The mod works in LateUpdate, then the GPU Resident Drawer collects the changes, then the frame is drawn. A coroutine runs before that,
        // so its first render still shows the previous state and the second one is the picture that belongs to this step.
        static IEnumerator Picture(Studio s) => s.Frames(2);
        static Color32 At(Studio s, Color32[] px, Vector3 world) { var p = s.Cam.WorldToScreenPoint(world); return px[Mathf.Clamp(Mathf.RoundToInt(p.y), 0, s.H - 1) * s.W + Mathf.Clamp(Mathf.RoundToInt(p.x), 0, s.W - 1)]; }
        // Middle of each lens, in metres on the monitor. Seen from the front, world +X is on the left.
        public static readonly (string name, Vector3 at)[] Strips = { ("bottom", new Vector3(0, -.323f, .16f)), ("left", new Vector3(.446f, 0, .16f)), ("right", new Vector3(-.446f, 0, .16f)), ("top", new Vector3(0, .323f, .16f)) };
        public static string Name(Color32 c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v); h *= 360; if (v < .3f) return "dark"; if (s < .16f) return "white"; return h < 25 || h > 335 ? "red" : h < 75 ? "yellow" : h < 160 ? "green" : "?";
        }
        static string Lit(Studio s, Color32[] px, Vector3 origin) { var n = Strips.Select(p => Name(At(s, px, origin + p.at))).Distinct().ToArray(); return n.Length == 1 ? n[0] : "different: " + string.Join("/", n); }
        static int Panel(Studio s, Color32[] a, Color32[] b) { var r = Natural.Box(s, .35f, .21f, .1325f); int n = 0; for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) { var p = a[y * s.W + x]; var q = b[y * s.W + x]; if (Math.Abs(p.r - q.r) > 6 || Math.Abs(p.g - q.g) > 6 || Math.Abs(p.b - q.b) > 6) n++; } return n; }

        public static IEnumerator Go(RenderPipelineAsset drawer, RenderPipelineAsset classic)
        {
            Studio.Use(drawer); var s = new Studio(1280, 960); yield return s.Frames(4); s.GameGrade(); s.Room(.35f); s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), .5f); s.Cam.fieldOfView = 38; s.Look(new Vector3(0, 0, 1.6f), Vector3.zero);
            string part = Studio.Arg("-labPart", "all");
            if (part == "all" || part == "start") yield return Start(s);
            if (part == "all" || part == "crowd") yield return Crowd(s);
            if (part == "all" || part == "lamps") yield return Lamps(s, "drawer");
            if (part == "all" || part == "lampsclassic") { Studio.Use(classic); yield return s.Frames(6); yield return Lamps(s, "classic"); Studio.Use(drawer); yield return s.Frames(6); }
            if (part == "all" || part == "walk") yield return Walk(s);
            if (part == "all" || part == "trip") yield return Trip(s);
            if (part == "all" || part == "vast") yield return Vast(s);
            if (part == "all" || part == "giants") yield return Giants(s);
        }

        // The game keeps a chunk with machines alive while the player is hundreds of metres away. It then takes the model of the monitor out of
        // the scene and has it built again on the way back, for the same entity. That is no new start-up, and the rate has to be there again.
        static IEnumerator Trip(Studio s)
        {
            using (var stage = new Stage())
            {
                Vector3 near = new Vector3(0, 0, 4), far = new Vector3(0, 0, 60);
                foreach (var (name, sleeps, away, change, state, rate, from, to) in new (string, bool, double, Action<Pit.Vein, double>, OreMonitorState, double, double, double)[] {
                    ("five minutes away", true, 300, null, OreMonitorState.Active, 24, 0, 1.5),
                    ("gone and back at once", false, 2, null, OreMonitorState.Active, 24, 0, 1.5),
                    ("machine stopped meanwhile", true, 300, (v, t) => v.Machines[0] = (v.Machines[0].phase, 12, v.Machines[0].from, t + 100), OreMonitorState.Paused, 0, 0, 1.5),
                    ("second machine meanwhile", true, 300, (v, t) => v.Machine(4, 30, t + 100), OreMonitorState.Active, 84, 30, 62) })
                {
                    var vein = stage.Pit.Add(88, 20000).Machine(stage.Clock + 7.3, 12); stage.Eye = near; var v = stage.Place(vein, Vector3.zero); for (int i = 0; i < 60 * 70 && (v.State != OreMonitorState.Active || stage.Clock % 30 > 1); i++) stage.Step();
                    var device = v.Device; bool ready = Startup.Complete(v.Shown) && v.Shown.Rate == 24; long basis = v.Shown.Baseline; if (sleeps) { stage.Eye = far; stage.Skip(5); }
                    stage.Scene.Remove(v); double left = stage.Clock; change?.Invoke(vein, left); stage.Skip(away, 1 / 20.0); bool empty = stage.Scene.Idle && stage.Scene.Sites == 0;
                    stage.Eye = near; double t0 = stage.Clock; v = stage.Scene.Add(device, Vector3.zero, Quaternion.identity, stage.Clock); var first = v.Lamp; double amount = -1, complete = -1; bool scanned = false, right = true, wrong = false; var path = new List<string>();
                    for (int i = 0; i < 60 * 65; i++)
                    {
                        stage.Step(); var r = v.Shown; double t = stage.Clock - t0; string label = r.Label + (r.Rate >= 0 ? FormattableString.Invariant($" {r.Rate:0.#}/min {(r.Rate == 0 ? "endless" : r.Eta)}") : r.Valid ? " ---" : ""); if (path.LastOrDefault() is var last && (last == null || last.Split(':')[1] != label)) path.Add(FormattableString.Invariant($"{t:F2} s:{label}"));
                        scanned |= v.State == OreMonitorState.Scanning; if (r.Valid) { if (amount < 0) amount = t; right &= r.Baseline == basis && r.Amount >= vein.Left(stage.Clock) && r.Amount <= vein.Left(stage.Clock - 1.2); } if (r.Quality == Quality.Complete) { if (complete < 0) complete = t; wrong |= Math.Abs(r.Rate - rate) > .02 * rate; }
                        if (i % 600 == 0) yield return null;
                    }
                    Debug.Log($"LAB TRIP {name}: first lamp {first}, {string.Join(" > ", path.Take(7))}");
                    Result.Check($"{name}: works before, nothing is left in the scene while away", ready && empty, ""); Result.Check($"{name}: no second start-up, the lamps are lit at once", !scanned && first == Lamp.Green, $"first {first}");
                    Result.Check($"{name}: the true amount is back within 1 s, BASE is kept", right && amount >= 0 && amount < 1, FormattableString.Invariant($"{amount:F2} s"));
                    Result.Check($"{name}: {(rate == 0 ? "PAUSED with 0 and endless time" : "ACTIVE with rate and time")} {(from == 0 ? "within " + to.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " s" : "as soon as the new rate is measured")}, never a wrong rate", complete >= from && complete <= to && !wrong && v.State == state, FormattableString.Invariant($"{complete:F2} s, {v.Shown.Rate:0.#}/min"));
                    stage.Scene.Remove(v); stage.Step();
                }
            }
            yield return s.Frames(2);
        }

        // A real vein has thousands of cubes and takes many frames to read again. The player stands in front of it within one frame.
        static IEnumerator Vast(Studio s)
        {
            using (var stage = new Stage())
            {
                Vector3 near = new Vector3(0, 0, 4), far = new Vector3(0, 0, 80);
                foreach (var (name, cubes, state, trip) in new[] { ("5000 cubes, ACTIVE", 5000, OreMonitorState.Active, false), ("5000 cubes, PAUSED", 5000, OreMonitorState.Paused, false), ("60000 cubes, ACTIVE", 60000, OreMonitorState.Active, false), ("60000 cubes, ACTIVE after a far trip", 60000, OreMonitorState.Active, true) })
                {
                    var vein = stage.Pit.Add(88, 20000, cubes); if (state == OreMonitorState.Active) vein.Machine(stage.Clock + 7.3, 12); stage.Eye = near; var v = stage.Place(vein, Vector3.zero);
                    for (int i = 0; i < 60 * 90 && (v.State != state || !Startup.Complete(v.Shown)); i++) stage.Step(); bool ready = v.State == state && Startup.Complete(v.Shown); long basis = v.Shown.Baseline; double rate = v.Shown.Rate;
                    stage.Eye = far; stage.Skip(20); if (trip) { var device = v.Device; stage.Scene.Remove(v); stage.Skip(60, 1 / 20.0); v = stage.Scene.Add(device, Vector3.zero, Quaternion.identity, stage.Clock); }
                    stage.Eye = near; double t0 = stage.Clock, amount = -1, complete = -1; bool right = true; int other = 0; var lamps = new List<string>();
                    for (int i = 0; i < 60 * 12; i++)
                    {
                        stage.Step(); var r = v.Shown; double t = stage.Clock - t0; if (v.State != state) other++; if (lamps.LastOrDefault() is var last && (last == null || last.Split(':')[1] != v.State.ToString())) lamps.Add(FormattableString.Invariant($"{t:F2} s:{v.State}"));
                        if (r.Valid) { if (amount < 0) amount = t; right &= r.Baseline == basis && r.Amount >= vein.Left(stage.Clock) && r.Amount <= vein.Left(stage.Clock - 6); } if (complete < 0 && r.Quality == Quality.Complete) { complete = t; right &= Math.Abs(r.Rate - rate) < .01; } if (i % 200 == 0) yield return null;
                    }
                    Debug.Log(FormattableString.Invariant($"LAB VAST {name}: lamps {string.Join(" > ", lamps)}, amount after {amount:F2} s, rate after {complete:F2} s, {v.Shown.Label} {v.Shown.Rate:0.#}/min"));
                    Result.Check($"{name}: works before", ready && v.Device.Boot.Pending == false, ""); Result.Check($"{name}: the lamps keep their state while the deposit is read again", other == 0, $"{other} frames in another state, {string.Join(" > ", lamps)}");
                    Result.Check($"{name}: true amount, same BASE and rate, all of it within 6 s", right && amount >= 0 && complete >= 0 && complete < 6, FormattableString.Invariant($"amount {amount:F2} s, rate {complete:F2} s"));
                    stage.Scene.Remove(v); stage.Step();
                }
            }
            yield return s.Frames(2);
        }

        // Four of the largest deposits wake up together. Reading them again takes longer than the lamps wait for a proof, and so does every later pass.
        static IEnumerator Giants(Studio s)
        {
            using (var stage = new Stage())
            {
                Vector3 near = new Vector3(0, 0, 4), far = new Vector3(0, 0, 80); var spots = new[] { new Vector3(-1.5f, 0, 0), new Vector3(0, 0, 0), new Vector3(1.5f, 0, 0), new Vector3(0, 1.5f, 0) };
                var veins = spots.Select(_ => stage.Pit.Add(88, 20000, 60000)).ToArray(); for (int k = 1; k < 4; k++) veins[k].Machine(stage.Clock + 5 * k, 12);
                stage.Eye = near; var all = spots.Select((at, k) => stage.Place(veins[k], at)).ToArray(); var want = all.Select((_, k) => k == 0 ? OreMonitorState.Paused : OreMonitorState.Active).ToArray(); var lamp = want.Select(w => w == OreMonitorState.Paused ? Lamp.Yellow : Lamp.Green).ToArray();
                bool Whole() { for (int k = 0; k < 4; k++) if (all[k].State != want[k] || !Startup.Complete(all[k].Shown)) return false; return true; }
                double t0 = stage.Clock; while (!Whole() && stage.Clock < t0 + 120) { stage.Step(); if (stage.Clock % 4 < 1 / 60.0) yield return null; } double ready = stage.Clock - t0;
                int off = 0; for (int i = 0; i < 60 * 40; i++) { stage.Step(); if (!Whole()) off++; if (i % 200 == 0) yield return null; }
                Result.Check("4 x 60000 cubes: all four become complete and stay so", ready < 90 && off == 0, FormattableString.Invariant($"after {ready:F1} s, {off} frames incomplete"));
                foreach (string round in new[] { "back from 80 m", "model built again" })
                {
                    stage.Eye = far; stage.Skip(20); if (round != "back from 80 m") for (int k = 0; k < 4; k++) { var device = all[k].Device; stage.Scene.Remove(all[k]); all[k] = stage.Scene.Add(device, spots[k], Quaternion.identity, stage.Clock); }
                    stage.Eye = near; t0 = stage.Clock; int other = 0; double read = -1, whole = -1; string first = "";
                    for (int i = 0; i < 60 * 20; i++)
                    {
                        stage.Step(); double t = stage.Clock - t0; bool valid = true; for (int k = 0; k < 4; k++) { valid &= all[k].Shown.Valid; if (all[k].State == want[k] && all[k].Lamp == lamp[k]) continue; if (other++ == 0) first = FormattableString.Invariant($", first {all[k].State}/{all[k].Lamp} instead of {want[k]} after {t:F2} s"); }
                        if (valid && read < 0) read = t; if (whole < 0 && Whole()) whole = t; if (i % 200 == 0) yield return null;
                    }
                    Debug.Log(FormattableString.Invariant($"LAB GIANTS {round}: all four read after {read:F2} s, complete after {whole:F2} s, {other} lamp frames in another state{first}"));
                    Result.Check($"4 x 60000 cubes, {round}: the reading takes longer than the 3 s for which lamps wait", read > 3, FormattableString.Invariant($"{read:F2} s")); Result.Check($"4 x 60000 cubes, {round}: the lamps keep their state all the time", other == 0, $"{other} frames{first}");
                    Result.Check($"4 x 60000 cubes, {round}: rate and time 2.5 s after the last amount at the latest", whole >= 0 && whole - read < 2.5, FormattableString.Invariant($"{whole - read:F2} s"));
                }
                double worst = 0; for (int n = 0; n < 6; n++)
                {
                    stage.Skip(3 + .37 * n); int k = 1 + n % 3; double at = stage.Clock; var m = veins[k].Machines[veins[k].Machines.Count - 1]; veins[k].Machines[veins[k].Machines.Count - 1] = (m.phase, m.units, m.from, at);
                    while (all[k].Lamp != Lamp.Yellow && stage.Clock < at + 10) stage.Step(); worst = Math.Max(worst, stage.Clock - at); veins[k].Machine(9, 12, stage.Clock); while (all[k].Lamp != Lamp.Green && stage.Clock < at + 30) stage.Step(); yield return null;
                }
                Result.Check("4 x 60000 cubes: a stopped machine turns the strips yellow within 1.1 s", worst < 1.1, FormattableString.Invariant($"slowest of six {worst:F2} s"));
            }
            yield return s.Frames(2);
        }

        // SCANNING until everything is known, then lamps, status and all numbers in one and the same frame.
        static IEnumerator Start(Studio s)
        {
            using (var stage = new Stage())
            {
                stage.Eye = s.Cam.transform.position; var blank = stage.Bank.NewScreen(); var full = stage.Bank.NewScreen();
                (string name, Pit.Vein vein, string first, double from, double to, string lamp)[] cases = {
                    ("running machine", stage.Pit.Add(88, 9000).Machine(107.3, 12), "ACTIVE", 30, 36, "green"),
                    ("machine not proven for 25 s", null, "ACTIVE", 54, 62, "green"),
                    ("standing machine", stage.Pit.Add(84, 9000), "PAUSED", 10, 10.1, "yellow") };
                foreach (var c in cases)
                {
                    double t0 = stage.Clock; var vein = c.vein ?? stage.Pit.Add(89, 9000).Machine(8, 12, t0 + 25); if (c.vein == null) vein.Unproven = t0 + 25;
                    var v = stage.Place(vein, Vector3.zero); double seen = -1; bool blinks = true, covered = true, quiet = true; string blink = ""; Color32[] before = null, after = null; Reading shown = default; var phases = Studio.Phases();
                    // the reading that must be on the glass in the meantime
                    blank.Update(new Reading(vein.Kind, Quality.Finding));
                    for (int f = 0; f < 60 * 70 && seen < 0; f++)
                    {
                        stage.Step(); double t = stage.Clock - t0; bool look = f % 30 == 14; // in the middle of every half second
                        if (v.State != OreMonitorState.Scanning) { seen = t; yield return Picture(s); after = (Color32[])s.Capture($"start_{c.lamp}_{c.first}_first_frame").Clone(); shown = v.Shown; break; }
                        covered &= v.Shown.Amount < 0 && v.Shown.Rate < 0 && v.Shown.Eta == "---" && v.Shown.Label == "SCANNING";
                        bool near = t > (c.from < 11 ? 9.9 : c.from < 40 ? 29.5 : 53.9); if (!look && !near) continue;
                        yield return Picture(s); before = s.Capture(null); phases = Studio.Phases(); if (near) before = (Color32[])before.Clone();
                        if (look) { string lit = Lit(s, before, Vector3.zero), want = (int)t % 2 == 0 ? "white" : "dark"; blinks &= lit == want; if (lit != want) blink += FormattableString.Invariant($" {t:F2}s {lit}"); }
                    }
                    Natural.Save(s, before, new RectInt(0, 0, s.W, s.H), $"start_{c.lamp}_{c.first}_last_scanning_frame");
                    Debug.Log(FormattableString.Invariant($"LAB SCENE {c.name}: {shown.Label} after {seen:F2} s with {shown.Amount} of {shown.Baseline}, {shown.PercentText}, {shown.Rate}/min, {(shown.Rate == 0 ? "endless" : shown.Eta)}"));
                    Result.Check($"{c.name}: SCANNING until {c.first} is complete", seen >= c.from && seen <= c.to && covered && shown.Label == c.first && Startup.Complete(shown), FormattableString.Invariant($"{seen:F2} s"));
                    Result.Check($"{c.name}: all four strips blink white 1 s on, 1 s off on the rendered pictures until then", blinks, blink);
                    // The very same frame carries the lamp colour and every number: its panel is identical to a finished picture of that reading.
                    string lamp = Lit(s, after, Vector3.zero); full.Update(shown); var own = v.Display.sharedMaterial; v.Display.sharedMaterial = full.Material; yield return Picture(s); int differs = Panel(s, after, s.Capture(null));
                    // Stage V icons and indicators move with the shared phase: compare the empty page at the phase of the frame it is compared with.
                    var now = Studio.Phases(); Studio.Phases(phases);
                    v.Display.sharedMaterial = blank.Material; yield return Picture(s); int old = Panel(s, before, s.Capture(null)), changed = Panel(s, before, after); v.Display.sharedMaterial = own;
                    Studio.Phases(now);
                    Result.Check($"{c.name}: first {c.lamp} frame shows the complete reading, the frame before only placeholders", lamp == c.lamp && differs < 30 && old < 30 && changed > 5000, $"strips {lamp}, {differs} pixels differ from the finished picture, {old} from the empty page, {changed} changed between the two frames");
                    // Later changes come at once and never go back to SCANNING.
                    if (c.first == "ACTIVE" && c.vein != null)
                    {
                        double stop = stage.Clock; var m = vein.Machines[0]; vein.Machines[0] = (m.phase, m.units, m.from, stop); while (v.State == OreMonitorState.Active && stage.Clock < stop + 5) stage.Step(); double lag = stage.Clock - stop; yield return Picture(s); string stopped = Lit(s, s.Capture("stopped"), Vector3.zero); var r = v.Shown;
                        Result.Check("a stopped machine turns the strips yellow within 1.1 s, with rate 0 and endless time", stopped == "yellow" && lag < 1.1 && r.Label == "PAUSED" && r.Rate == 0 && r.Eta == "∞", FormattableString.Invariant($"{lag:F2} s"));
                        double again = stage.Clock; vein.Machines.Add((9, 12, again, double.PositiveInfinity)); var path = new List<string>(); while (stage.Clock < again + 45) { stage.Step(); if (path.LastOrDefault() != v.Shown.Label) path.Add(v.Shown.Label); quiet &= v.State != OreMonitorState.Scanning; }
                        // IV.R4: until the restarted machine has a rate again it is RESUMING, then ACTIVE with the measured rate.
                        Result.Check("a restart goes from PAUSED to RESUMING and on to ACTIVE, no second start-up", quiet && string.Join(">", path) == "PAUSED>RESUMING>ACTIVE" && v.Shown.Rate == 24, string.Join(">", path) + " " + v.Shown.Rate);
                    }
                    stage.Scene.Remove(v); stage.Step(); yield return s.Frames(2);
                }
                Result.Check("removed monitors leave no screen, site or model", stage.Scene.Count == 0 && stage.Scene.Screens == 0 && stage.Scene.Sites == 0 && stage.Scene.Idle, "");
                blank.Dispose(); full.Dispose();
            }
            yield return s.Frames(2);
        }

        // The five animations as pictures: 60 a second, light and colour of all four strips. While they run, the player is taken to 60 m and back,
        // so the display falls asleep and wakes up in the middle of the measurement. The camera stays, the lamps must not notice.
        static IEnumerator Lamps(Studio s, string pipe)
        {
            const double Fps = 60; Result.Check($"{pipe}: GPU Resident Drawer {(pipe == "drawer" ? "on" : "off")}", Studio.DrawerActive() == (pipe == "drawer"), "");
            using (var stage = new Stage())
            {
                var near = s.Cam.transform.position; var far = new Vector3(0, 0, 60); stage.Eye = near;
                foreach (var (state, seconds, cycle, first, second) in new[] { (OreMonitorState.Scanning, 6.4, 2.0, "white", "dark"), (OreMonitorState.Active, 7.0, 3.0, "green", null), (OreMonitorState.Paused, 11.0, 5.0, "yellow", null), (OreMonitorState.LowResource, 4.2, 1.2, "red", "dark"), (OreMonitorState.Depleted, 2.6, .5, "white", "red"), (OreMonitorState.Resuming, 2.6, .5, "white", "green") })
                {
                    double start = stage.Clock; bool scan = state == OreMonitorState.Scanning; int gone = state == OreMonitorState.LowResource ? 8700 : state == OreMonitorState.Depleted ? 9000 : 0; double drop = start + 45;
                    // RESUMING: standing first, started after 14 s
                    var vein = stage.Pit.Add(88, 9000); if (state == OreMonitorState.Resuming) vein.Machine(5, 12, stage.Clock + 14); else if (state != OreMonitorState.Paused) vein.Machine(107, 12); if (gone > 0) vein.Extra = t => t >= drop ? gone : 0;
                    var v = stage.Place(vein, Vector3.zero, scan); for (int f = 0; f < 6000 && v.State != state; f++) stage.Step(1 / Fps); double began = stage.Clock; // the very step in which the state changed
                    var time = new List<double>(); var names = new List<string>(); var light = new List<float[]>(); int slept = 0, frames = (int)(seconds * Fps); string odd = "";
                    for (int f = 0; f < frames; f++)
                    {
                        stage.Eye = !scan && f > frames / 5 && f < frames * 3 / 5 ? far : near; if (f > 0) stage.Step(1 / Fps); if (!v.Display.enabled) slept++;
                        yield return Picture(s); var px = s.Capture(null); var strips = Enumerable.Range(0, 4).Select(k => GlowTest.Average(s, px, k)).ToArray(); var n = strips.Select(c => Name(c.gamma)).Distinct().ToArray();
                        time.Add(stage.Clock - began); names.Add(n.Length == 1 ? n[0] : string.Join("/", n)); light.Add(strips.Select(GlowTest.Light).ToArray()); if (n.Length != 1) odd += FormattableString.Invariant($" {time[f]:F2}s {names[f]}");
                        if (f % 3 == 0 && time[f] < Math.Max(cycle, 2) - .001) Natural.Save(s, px, new RectInt(0, 0, s.W, s.H), $"anim_{pipe}_{state}_{f / 3:000}", -4);
                    }
                    string title = $"{pipe} {OreMonitorSettings.Of(state).Label}"; if (scan) title = pipe + " SCANNING"; if (state == OreMonitorState.Resuming) title = pipe + " RESUMING";
                    float spread = light.Max(l => l.Max() < .02f ? 0 : (l.Max() - l.Min()) / l.Max()), top = light.Max(l => l.Average()); Result.Check($"{title}: all four strips show the same colour and light in every picture", odd == "" && spread < .06f, FormattableString.Invariant($"{frames} pictures, largest difference {spread:P1}{odd}"));
                    if (!scan) Result.Check($"{title}: goes on while the display sleeps", slept > frames / 4, $"{slept} pictures with the display off");
                    if (second != null)
                    {
                        var edges = new List<double> { 0 }; for (int f = 1; f < frames; f++) if (names[f] != names[f - 1]) edges.Add(time[f]); var phases = edges.Zip(edges.Skip(1), (a, b) => b - a).ToArray(); var kinds = names.Where((n, f) => f == 0 || n != names[f - 1]).ToArray();
                        bool order = kinds.Select((n, k) => n == (k % 2 == 0 ? first : second)).All(b => b); double off = phases.Max(p => Math.Abs(p - cycle / 2));
                        Debug.Log(FormattableString.Invariant($"LAB LED {title}: {string.Join(" ", kinds.Take(4))}, phases {phases.Min() * 1000:F0} to {phases.Max() * 1000:F0} ms, {phases.Length} measured, light {string.Join(" / ", names.Select((n, f) => (n, l: light[f].Average())).GroupBy(p => p.n).Select(g => FormattableString.Invariant($"{g.Key} {g.Average(p => p.l):F3}")))}"));
                        Result.Check($"{title}: {first} {cycle * 500:F0} ms, {second} {cycle * 500:F0} ms", order && phases.Length >= 5 && off < 1.01 / Fps, FormattableString.Invariant($"largest deviation {off * 1000:F0} ms, one picture is {1000 / Fps:F0} ms"));
                        if (state == OreMonitorState.Depleted || state == OreMonitorState.Resuming) Result.Check($"{title}: no dark phase between {first} and {second}", light.Min(l => l.Min()) > .15f, FormattableString.Invariant($"least light {light.Min(l => l.Min()):F2}"));
                    }
                    else
                    {
                        var share = light.Select(l => l.Average() / top).ToArray(); double error = share.Select((x, f) => Math.Abs(x - OreMonitorLamps.Breath(state, time[f]))).Max(), jump = share.Zip(share.Skip(1), (a, b) => Math.Abs(a - b)).Max(); var lows = Enumerable.Range(1, frames - 2).Where(f => time[f] % cycle > cycle * .25 && time[f] % cycle < cycle * .75).GroupBy(f => (int)(time[f] / cycle)).Where(g => g.Count() > cycle * Fps * .45).Select(g => g.Where(f => share[f] <= g.Min(k => share[k]) + .004f).Average(f => time[f])).ToArray();
                        Debug.Log(FormattableString.Invariant($"LAB LED {title}: light {share[0]:P0} -> {share.Min():P0} -> {share[(int)Math.Min(frames - 1, Math.Round(cycle * Fps))]:P0}, darkest at {string.Join(" and ", lows.Select(t => t.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)))} s, largest step {jump:P1}, deviation from the curve {error:P1}"));
                        Result.Check($"{title}: {first}, breathes between 40 and 100 % of its light in {cycle:F0} s", names.All(n => n == first) && share.Min() > .35f && share.Min() < .45f && share[0] > .985f && lows.Length == 2 && Math.Abs(lows[1] - lows[0] - cycle) < .05 && Math.Abs(lows[0] - cycle / 2) < .05, "");
                        Result.Check($"{title}: smooth, no visible step", jump < .02 && error < .07, "");
                    }
                    stage.Eye = near; stage.Scene.Remove(v); stage.Step(); yield return s.Frames(2);
                }
                // Two monitors that became ACTIVE at different times breathe in step.
                var one = stage.Place(stage.Pit.Add(88, 9000).Machine(107, 12), new Vector3(-.55f, 0, -.6f), false); stage.Skip(37.3); var two = stage.Place(stage.Pit.Add(84, 9000).Machine(111, 12), new Vector3(.55f, 0, -.6f), false); stage.Skip(37); float apart = 0;
                for (int f = 0; f < 40; f++) { stage.Skip(.1); yield return Picture(s); var px = s.Capture(f == 0 ? $"pair_{pipe}" : null); var a = At(s, px, new Vector3(-.55f, .3225f, -.44f)); var b = At(s, px, new Vector3(.55f, .3225f, -.44f)); apart = Mathf.Max(apart, Mathf.Abs(a.g - b.g)); }
                Result.Check($"{pipe}: monitors that turned green at different times breathe in step", one.State == OreMonitorState.Active && two.State == OreMonitorState.Active && apart < 6, $"largest difference {apart} of 255");
            }
            yield return s.Frames(2);
        }

        // Walking away and back at 8 m/s, then a jump from far to near. The picture is the centre of the player's 4K picture at 80 degrees.
        static IEnumerator Walk(Studio s)
        {
            int w = s.W, h = s.H; s.Target(800, 600, false); s.GameCamera(1); float fov = 2 * Mathf.Atan(300 / (1080 / Mathf.Tan(40 * Mathf.Deg2Rad))) * Mathf.Rad2Deg;
            using (var stage = new Stage())
            {
                var vein = stage.Pit.Add(88, 24000).Machine(101, 120); var at = new Vector3(0, 0, .1325f); float where = 5;
                void Stand(float d) { where = d; stage.Eye = at + Vector3.forward * d; s.Look(at + Vector3.forward * d, at); s.Cam.fieldOfView = fov; }
                // So that no number changes while the light is being compared
                void AfterCut() { while ((stage.Clock - 101) % 30 < 1.5 || (stage.Clock - 101) % 30 > 2.5) stage.Step(); }
                Stand(5); var v = stage.Place(vein, Vector3.zero, false); double green = 0; while (stage.Clock < 160) { stage.Step(); if (green == 0 && v.State == OreMonitorState.Active) green = stage.Clock; } AfterCut(); Result.Check("walk: works before it starts", v.State == OreMonitorState.Active && Startup.Complete(v.Shown), v.Shown.Label);
                float Sum(Color32[] px, RectInt r) { double sum = 0; for (int y = Mathf.Max(0, r.yMin); y < Mathf.Min(s.H, r.yMax); y++) for (int x = Mathf.Max(0, r.xMin); x < Mathf.Min(s.W, r.xMax); x++) { var c = px[y * s.W + x]; sum += GlowTest.Light(new Color(GlowTest.Linear(c.r), GlowTest.Linear(c.g), GlowTest.Linear(c.b))); } return (float)sum; }
                float Panel(Color32[] px) { var r = Natural.Box(s, .33f, .19f, .1325f); return Sum(px, r) / (r.width * r.height); }
                float Strip(Color32[] px) => GlowTest.Whole(s, px, 3, where);
                float Seen(float light) => Mathf.Pow(Mathf.Max(0, light), 1 / 2.2f);
                yield return s.Frames(12); var row = new List<(float d, bool on, float light, float lamp, string label)>(); bool honest = true, exact = true; string lies = ""; int shot = 0;
                IEnumerator Go(float to)
                {
                    float from = where; int n = Mathf.RoundToInt(Mathf.Abs(to - from) / 8 * 30);
                    for (int i = 1; i <= n; i++)
                    {
                        Stand(Mathf.Lerp(from, to, i / (float)n)); stage.Step(1 / 30.0); yield return s.Frames(2); var px = s.Capture(null); row.Add((where, v.Display.enabled, Panel(px), Strip(px) / OreMonitorLamps.Breath(OreMonitorState.Active, stage.Clock - green), v.Shown.Label));
                        exact &= v.Display.enabled == where < OreMonitorSettings.DisplayDarkFrom; if (v.Display.enabled && v.Shown.Valid && (v.Shown.Amount < vein.Left(stage.Clock) || v.Shown.Amount > vein.Left(stage.Clock - 5.2))) { honest = false; lies += FormattableString.Invariant($" {where:F1}m {v.Shown.Amount}"); }
                        if (i % 5 == 0) Natural.Save(s, px, new RectInt(200, 150, 400, 300), $"walk_{shot++:000}_{where * 10:000}");
                    }
                }
                yield return Go(45); int reads = stage.Pit.Reads; stage.Skip(95); AfterCut(); Result.Check("walk: no ore is read while the player is 45 m away", stage.Pit.Reads == reads, $"{stage.Pit.Reads - reads} reads in 95 s"); int outward = row.Count; var saved = v.Shown.Baseline; yield return Go(5);
                var away = row.Take(outward).ToArray(); var back = row.Skip(outward).ToArray(); float full = away[0].light; float Jump(IEnumerable<(float d, bool on, float light, float lamp, string label)> path) => path.Zip(path.Skip(1), (a, b) => Mathf.Abs(Seen(a.light / full) - Seen(b.light / full))).Max();
                Debug.Log("LAB WALK out  " + string.Join(" ", away.Where((_, i) => i % 10 == 0).Select(r => FormattableString.Invariant($"{r.d:F0}m {Seen(r.light / full):P0}{(r.on ? "" : " off")}")))); Debug.Log("LAB WALK back " + string.Join(" ", back.Where((_, i) => i % 10 == 0).Select(r => FormattableString.Invariant($"{r.d:F0}m {Seen(r.light / full):P0}{(r.on ? "" : " off")} {r.label}"))));
                Result.Check("walk: the information renderer is on below 35 m and off from 35 m, in every single picture", exact && away.Any(r => !r.on) && back.Any(r => r.on), "");
                float Edge((float d, bool on, float light, float lamp, string label)[] path) { int k = Enumerable.Range(1, path.Length - 1).First(i => path[i].on != path[i - 1].on); return Mathf.Abs(Seen(path[k].light / full) - Seen(path[k - 1].light / full)); }
                Result.Check("walk: nothing jumps when the renderer switches at 35 m", Edge(away) < .02f && Edge(back) < .02f, FormattableString.Invariant($"{Edge(away):P1} out, {Edge(back):P1} back"));
                Result.Check("walk: the light changes smoothly in both directions", Jump(away) < .04f && Jump(back) < .04f, FormattableString.Invariant($"largest change between two pictures {Jump(away):P1} out, {Jump(back):P1} back"));
                // Far away a strip is thinner than a pixel, so a single picture of a moving camera can miss it. The eye sees the mean of a third of a second.
                var lamps = Enumerable.Range(0, row.Count - 9).Select(i => (row[i].d, light: row.Skip(i).Take(10).Average(r => r.lamp))).ToArray(); var least = lamps.OrderBy(l => l.light).First();
                Debug.Log("LAB WALK lamps " + string.Join(" ", lamps.Where((_, i) => i % 12 == 0).Select(l => FormattableString.Invariant($"{l.d:F0}m {l.light:F2}")))); Result.Check("walk: the lamps stay lit all the way", least.light > .12f, // a display level of about 100 of 255 over the true size of the strip
                     FormattableString.Invariant($"least light {least.light:F2} at {least.d:F0} m"));
                Result.Check("walk: no old amount is ever shown as current, BASE stays", honest && v.Shown.Baseline == saved && v.State == OreMonitorState.Active, lies);
                // Away for ten minutes at 80 m, then at the monitor within one frame.
                Stand(80); stage.Skip(600, 1 / 20.0); long before = v.Shown.Amount; Stand(4); double t0 = stage.Clock; var path = new List<string>(); double known = -1, complete = -1; bool current = true, first = true, on = false;
                for (int i = 0; i < 60 * 40 && complete < 0; i++)
                {
                    stage.Step(); if (first) { on = v.Display.enabled; first = false; yield return s.Frames(2); s.Capture("jump_first_frame"); } var r = v.Shown; if (path.LastOrDefault() != r.Label) path.Add(r.Label);
                    if (r.Valid) { if (known < 0) known = stage.Clock - t0; current &= r.Amount >= vein.Left(stage.Clock) && r.Amount <= vein.Left(stage.Clock - 1.2); } if (r.Quality == Quality.Complete) complete = stage.Clock - t0;
                }
                yield return s.Frames(14); s.Capture("jump_complete"); Debug.Log(FormattableString.Invariant($"LAB JUMP 80 m to 4 m after 600 s: {before} left behind, {v.Shown.Amount} shown, amount after {known:F2} s, rate {v.Shown.Rate:0.#}/min and time after {complete:F2} s, labels {string.Join(" > ", path)}, lamps {v.Lamp}"));
                Result.Check("jump: the display is on in the first frame, never shows the old amount as current and is complete within 1.5 s", on && current && known >= 0 && known < 1 && complete >= 0 && complete < 1.5, FormattableString.Invariant($"amount {known:F2} s, rate {complete:F2} s"));
                Result.Check("jump: no false loss of ore in the rate", v.Shown.Rate > 239 && v.Shown.Rate < 241, FormattableString.Invariant($"{v.Shown.Rate:0.##}/min, true 240"));
                // Numbers change at 5 m and at 20 m: the approved 150 ms transition runs under the same fade.
                // Stage V: the ring, drill, clock and telemetry are held at one phase, so the pictures differ only by the digits (motion is measured by the motion suite).
                double dig = stage.Clock; vein.Extra = t => t < dig ? 0 : (int)((t - dig) / .9); var dips = new List<(float low, float high, int moving)>(); var hold = Studio.Phases();
                foreach (float d in new[] { 5f, 20 })
                {
                    Stand(d); stage.Skip(3); while (v.Screen.Animating) stage.Step(); Studio.Phases(hold); yield return s.Frames(14); float rest = Panel(s.Capture(null)), low = 9, high = 0; int moving = 0;
                    for (int i = 0; i < 60 * 9; i++) { stage.Step(); if (v.Screen == null || !v.Screen.Animating) continue; moving++; Studio.Phases(hold); yield return s.Frames(3); float l = Panel(s.Capture(null)); low = Mathf.Min(low, l); high = Mathf.Max(high, l); } dips.Add((low / rest, high / rest, moving));
                }
                Result.Check("20 m: changing numbers behave exactly as at 5 m, only under the fade", dips.All(x => x.moving > 25) && Mathf.Abs(dips[0].low - dips[1].low) < .06f && dips.All(x => x.high < 1.04f), string.Join(", ", dips.Select(x => FormattableString.Invariant($"{x.moving} transition pictures with {x.low:P0} to {x.high:P0} of the resting light"))));
                Stand(50); stage.Step(); int animated = 0; for (int i = 0; i < 60 * 12; i++) { stage.Step(); if (v.Screen != null && v.Screen.Animating) animated++; } Result.Check("50 m: no numeric animation while the display is off", animated == 0 && !v.Display.enabled, "");
            }
            s.GameCamera(null); s.Target(w, h, false); s.Cam.fieldOfView = 38; s.Look(new Vector3(0, 0, 1.6f), Vector3.zero); yield return s.Frames(4);
        }

        // A hundred monitors on a hundred deposits: nobody waits for ever, nobody shows half a reading, screens are shared where possible.
        static IEnumerator Crowd(Studio s)
        {
            using (var stage = new Stage())
            {
                var random = new System.Random(2); var all = new List<OreMonitorView>(); stage.Eye = new Vector3(0, 0, 6);
                for (int i = 0; i < 100; i++) { var vein = stage.Pit.Add(FieldTest.Ids[i % 11], 20000 + i); if (i % 5 != 0) vein.Machine(stage.Clock + random.NextDouble() * 30, 4 + i % 9); all.Add(stage.Place(vein, new Vector3(i % 10 - 4.5f, (i / 10 - 4.5f) * .8f, 0))); }
                double t0 = stage.Clock, lastPaused = 0, lastActive = 0, oldest = 0; int screensScanning = 0, torn = 0; bool whole = true;
                // The page on the glass is the reading that lamps and sound follow. Without a page of its own a monitor may only be scanning.
                bool Torn(OreMonitorView v) => v.Screen == null ? v.State != OreMonitorState.Scanning : !v.Screen.Matches(v.Shown) || v.State != v.Shown.State;
                for (int f = 0; f < 60 * 50; f++)
                {
                    stage.Step(); double t = stage.Clock - t0; if (t > 1 && t < 9) screensScanning = Math.Max(screensScanning, stage.Scene.Screens);
                    foreach (var v in all)
                    {
                        if (Torn(v)) torn++; if (v.State == OreMonitorState.Scanning) continue;
                        if (v.State == OreMonitorState.Paused) lastPaused = Math.Max(lastPaused, v.Device.Boot.Pending ? 99 : 0); whole &= Startup.Complete(v.Shown) && v.State == v.Shown.State && v.Lamp == (v.State == OreMonitorState.Paused ? Lamp.Yellow : Lamp.Green);
                    }
                    if (lastActive == 0 && all.All(v => v.State != OreMonitorState.Scanning)) lastActive = t; if (t > 45) foreach (var v in all) if (!v.Tracker.Data.Equals(v.Shown)) oldest++;
                    if (f % 600 == 0) yield return null;
                }
                yield return s.Frames(2); int working = all.Count(v => v.State == OreMonitorState.Active), stopped = all.Count(v => v.State == OreMonitorState.Paused);
                Debug.Log(FormattableString.Invariant($"LAB SCENE crowd: all 100 revealed after {lastActive:F2} s, {working} ACTIVE, {stopped} PAUSED, {screensScanning} screens while scanning, {stage.Scene.Screens} afterwards, {oldest / (60 * 5):F2} readings waiting per frame"));
                Result.Check("100 monitors: every start-up ends by itself, always with a complete reading", lastActive > 0 && lastActive < 40 && whole && torn == 0 && working == 80 && stopped == 20 && lastPaused == 0, $"{lastActive:F1} s, torn {torn}");
                Result.Check("100 scanning monitors share one empty screen per ore", screensScanning <= 12, $"{screensScanning}");
                // The player leaves for a minute and stands in front of all of them within one frame.
                var state = all.ToDictionary(v => v, v => v.State); var before = all.ToDictionary(v => v, v => v.Shown.Rate); stage.Eye = new Vector3(0, 0, 80); stage.Skip(60); bool dark = all.All(v => !v.Display.enabled) && stage.Scene.Screens == 0;
                stage.Eye = new Vector3(0, 0, 6); int woke = 0; bool held = true; do { stage.Step(); woke++; held &= all.All(v => v.State == state[v]); } while (woke < 600 && !all.All(v => v.Display.enabled && v.Screen != null && v.Screen.Matches(v.Shown) && Startup.Complete(v.Shown) && Math.Abs(v.Shown.Rate - before[v]) < .001));
                Debug.Log(FormattableString.Invariant($"LAB SCENE crowd: all 100 screens complete again {woke / 60.0:F2} s after a sudden return"));
                Result.Check("100 sleeping monitors wake at once: every screen complete with its rate within 3 s, no lamp changes", dark && held && woke < 180, $"{woke / 60.0:F2} s, dark {dark}, lamps held {held}");
                // The whole factory loses power in one instant.
                double cut = stage.Clock; stage.Pit.Stop(cut); int steps = 0; while (all.Any(v => v.State == OreMonitorState.Active) && steps < 600) { stage.Step(); steps++; foreach (var v in all) if (Torn(v)) torn++; }
                Result.Check("a power cut reaches all 100 monitors within 2 s, lamps and numbers together", steps < 120 && torn == 0 && all.All(v => v.Shown.Rate == 0 && v.Shown.Eta == "∞"), $"{steps / 60.0:F2} s");
                foreach (var v in all) stage.Scene.Remove(v); stage.Step(); yield return s.Frames(3); Result.Check("removing the crowd frees every screen and site", stage.Scene.Idle && stage.Scene.Sites == 0, "");
            }
            yield return s.Frames(2);
        }
    }
}
