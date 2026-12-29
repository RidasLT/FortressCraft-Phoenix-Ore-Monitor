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
    // IV.R4. The OFF phase of the strips, the new RESUMING state, and what the player sees while one state follows another.
    // Everything runs the mod's own scene (Stage). Only the ore, the machines and the clock are simulated.
    public static class LedTest
    {
        const double Fps = 60;
        static readonly int Emissive = Shader.PropertyToID("_EmissiveColor"), EmissiveMap = Shader.PropertyToID("_EmissiveColorMap");
        static string Say(FormattableString f) => FormattableString.Invariant(f);
        static float L(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;
        static float Lin(byte b) => Mathf.GammaToLinearSpace(b / 255f);

        // The front lens of strip k of a monitor whose pivot is at o, as GlowTest.Average measures it. grow: metres added on every side.
        static RectInt Lens(Studio s, Vector3 o, int k, float grow = 0)
        {
            var at = o + SceneTest.Strips[k].at; bool wide = k == 0 || k == 3; var half = new Vector3((wide ? .095f : .0095f) + grow, (wide ? .0095f : .07f) + grow, 0);
            var a = s.Cam.WorldToScreenPoint(at + half); var b = s.Cam.WorldToScreenPoint(at - half);
            int x0 = Mathf.RoundToInt(Mathf.Min(a.x, b.x)), x1 = Mathf.Max(x0 + 1, Mathf.RoundToInt(Mathf.Max(a.x, b.x))), y0 = Mathf.RoundToInt(Mathf.Min(a.y, b.y)), y1 = Mathf.Max(y0 + 1, Mathf.RoundToInt(Mathf.Max(a.y, b.y)));
            x0 = Mathf.Clamp(x0, 0, s.W - 1); y0 = Mathf.Clamp(y0, 0, s.H - 1); x1 = Mathf.Clamp(x1, x0 + 1, s.W); y1 = Mathf.Clamp(y1, y0 + 1, s.H);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }
        static Color Average(Studio s, Color32[] px, Vector3 o, int k)
        {
            var r = Lens(s, o, k); float R = 0, G = 0, B = 0; int n = 0;
            for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) { var c = px[y * s.W + x]; R += Lin(c.r); G += Lin(c.g); B += Lin(c.b); n++; }
            return new Color(R / n, G / n, B / n);
        }
        static string Colour(Studio s, Color32[] px, Vector3 o)
        {
            var n = Enumerable.Range(0, 4).Select(k => SceneTest.Name(Average(s, px, o, k).gamma)).Distinct().ToArray();
            return n.Length == 1 ? n[0] : "different " + string.Join("/", n);
        }
        static float Light(Studio s, Color32[] px, Vector3 o) => Enumerable.Range(0, 4).Average(k => L(Average(s, px, o, k)));
        // Largest and mean light of the four lenses in a float picture
        static (float max, float mean) Hdr(Studio s, Color[] px, Vector3 o, float grow = 0, bool ring = false)
        {
            float max = 0; double sum = 0; int n = 0;
            for (int k = 0; k < 4; k++)
            {
                var r = Lens(s, o, k, grow); var inner = Lens(s, o, k);
                for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++)
                {
                    if (ring && inner.Contains(new Vector2Int(x, y))) continue;
                    float l = L(px[y * s.W + x]); if (float.IsNaN(l)) l = float.PositiveInfinity; max = Mathf.Max(max, l); sum += l; n++;
                }
            }
            return (max, (float)(sum / Math.Max(1, n)));
        }
        public static string Word(OreMonitorState st) => st == OreMonitorState.Scanning ? "SCANNING" : st == OreMonitorState.Resuming ? "RESUMING" : st == OreMonitorState.Neutral ? "NEUTRAL" : OreMonitorSettings.Of(st).Label;
        // The colours the approved programme allows in a state
        static string[] Colours(OreMonitorState st) => st switch
        {
            OreMonitorState.Scanning => new[] { "white", "dark" }, OreMonitorState.Active => new[] { "green" }, OreMonitorState.Paused => new[] { "yellow" },
            OreMonitorState.LowResource => new[] { "red", "dark" }, OreMonitorState.Depleted => new[] { "white", "red" }, OreMonitorState.Resuming => new[] { "white", "green" }, _ => new[] { "dark" }
        };

        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(1280, 960); yield return s.Frames(4); Result.Check("drawer: GPU Resident Drawer on", Studio.DrawerActive(), "");
            s.Cam.fieldOfView = 38; s.Look(new Vector3(0, 0, 1.6f), Vector3.zero);
            string part = Studio.Arg("-labPart", "all"); bool On(string p) => part == "all" || part.Split('+').Contains(p);
            if (On("off")) { yield return Off(s, false); yield return Off(s, true); }
            // From here the lit room of the scene tests: the game's grading, a dim room with soft boxes and a weak key light
            s.Target(1280, 960, false); s.GameCamera(null); s.GameGrade(); s.Room(.35f); var sun = s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), .5f);
            if (On("paths")) yield return Paths(s);
            if (On("side")) yield return Side(s);
            if (On("away")) yield return Away(s);
            Object.Destroy(sun.gameObject); yield return s.Frames(2);
        }

        // The OFF phase in a studio without any light: no sky, no lamp, black background, no bloom, linear float pictures without tone curve.
        // Whatever a strip still sends there is emission or what a temporal filter keeps of the last ON picture.
        static IEnumerator Off(Studio s, bool temporal)
        {
            s.Target(1280, 960, true); s.GameCamera(temporal ? Natural.Internal35 : (float?)null); s.Hd.backgroundColorHDR = Color.black; s.NoBloom();
            string mode = temporal ? "game camera, TAA and STP from 30 % resolution" : "plain"; yield return s.Frames(8);
            using (var stage = new Stage())
            {
                stage.Eye = s.Cam.transform.position;
                foreach (var state in new[] { OreMonitorState.Scanning, OreMonitorState.LowResource })
                {
                    bool scan = state == OreMonitorState.Scanning; var vein = stage.Pit.Add(88, 9000).Machine(107, 12); double drop = stage.Clock + 45; if (!scan) vein.Extra = t => t >= drop ? 8700 : 0;
                    var v = stage.Place(vein, Vector3.zero, scan); for (int f = 0; f < 6000 && v.State != state; f++) stage.Step(1 / Fps);
                    var rows = new List<(Lamp lamp, float max, float mean, bool zeroMaterial)>(); var casing = new List<float>(); var black = new List<float>(); int frames = (int)((scan ? 4 : 2.4) * Fps);
                    for (int f = 0; f < frames; f++)
                    {
                        stage.Step(1 / Fps);
                        // The plain run takes the second render of a step, the one that belongs to it (SceneTest.Picture). The game camera renders once a step, as a game does.
                        yield return s.Frames(temporal ? 1 : 2); var px = s.Measure(); var h = Hdr(s, px, Vector3.zero);
                        bool zero = v.Leds.sharedMaterials.All(m => { var c = m.GetColor(Emissive); return c.r == 0 && c.g == 0 && c.b == 0 && m.GetTexture(EmissiveMap) == Texture2D.blackTexture; });
                        rows.Add((v.Lamp, h.max, h.mean, zero)); casing.Add(Hdr(s, px, Vector3.zero, .03f, true).max); black.Add(Black(s, px));
                    }
                    if(!scan)
                    {
                        var bright=rows.Where(r=>r.lamp==Lamp.Red).ToArray();
                        var dim=rows.Where(r=>r.lamp==Lamp.DimRed).ToArray();
                        bool Good(int i)=>i>=3 && rows.Skip(i-3).Take(4).All(r=>r.lamp==Lamp.DimRed);
                        var stable=rows.Where((r,i)=>Good(i)).ToArray();
                        float peak=bright.Average(r=>r.mean);
                        Result.Check($"LOW RESOURCE {mode}: both red phases emit, no OFF",dim.Length>frames/3 && bright.Length>frames/3 && rows.All(r=>!r.zeroMaterial && (r.lamp==Lamp.Red || r.lamp==Lamp.DimRed)), $"bright {bright.Length} dim {dim.Length}");
                        Result.Check($"LOW RESOURCE {mode}: dim lens above black, below 3% bright",stable.Length>30 && stable.All(r=>r.mean>black.Max() && r.mean<.03f*peak),$"dim {stable.Average(r=>r.mean):G5}, bright {peak:G5}");
                        Result.Check($"LOW RESOURCE {mode}: no off-colour material, red without green, blue at most the 5 % ACES tone of red",v.Leds.sharedMaterials.All(m=>m.GetColor(Emissive).r>0 && m.GetColor(Emissive).g==0 && m.GetColor(Emissive).b<=.051f*m.GetColor(Emissive).r),string.Join(" ",v.Leds.sharedMaterials.Select(m=>m.GetColor(Emissive).ToString())));
                        stage.Scene.Remove(v); stage.Step(); yield return s.Frames(2);
                        continue;
                    }
                    string title = $"OFF {Word(state)}, {mode}"; var on = rows.Where(r => r.lamp != Lamp.Dark).ToArray(); var off = rows.Select((r, i) => (r, i)).Where(p => p.r.lamp == Lamp.Dark).ToArray();
                    float onMean = on.Average(r => r.mean);
                    Result.Check($"{title}: every OFF frame uses the dark lamp set, emission colour 0 and a black emission map on all four strips", off.Length > frames / 3 && off.All(p => p.r.zeroMaterial) && on.All(r => !r.zeroMaterial), Say($"{off.Length} OFF frames of {frames}"));
                    if (!temporal)
                    {
                        float worst = off.Max(p => p.r.max), ring = off.Max(p => casing[p.i]), floor = off.Min(p => black[p.i]);
                        int over = off.Count(p => p.r.max > black[p.i]), glow = off.Count(p => casing[p.i] > black[p.i]);
                        Debug.Log(Say($"LAB OFF {title}: ON light {onMean:F3}, brightest pixel of a lens in any OFF frame {worst:E2}, around the lenses {ring:E2}, black of the empty corner of the same pictures {floor:E2} to {off.Max(p => black[p.i]):E2}"));
                        Result.Check($"{title}: no light at all on the lenses in any OFF frame, also in the very first one: no lens pixel above the black of the empty picture corner", over == 0 && floor < 1e-4f && onMean > .1f, Say($"{over} frames above, brightest {worst:E2}, black {floor:E2}, ON {onMean:F3}"));
                        Result.Check($"{title}: no glow around the lenses in any OFF frame, nothing above the black of the empty picture corner", glow == 0, Say($"{glow} frames above, brightest {ring:E2}"));
                    }
                    else
                    {
                        // Light left in the k-th picture after each switch to OFF, as a share of the ON light
                        var after = new List<float[]>(); for (int i = 1; i < rows.Count; i++) if (rows[i].lamp == Lamp.Dark && rows[i - 1].lamp != Lamp.Dark) after.Add(Enumerable.Range(0, 6).Select(k => i + k < rows.Count && rows[i + k].lamp == Lamp.Dark ? rows[i + k].mean / onMean : float.NaN).ToArray());
                        var mean = Enumerable.Range(0, 6).Select(k => after.Select(a => a[k]).Where(x => !float.IsNaN(x)).DefaultIfEmpty(0f).Max()).ToArray();
                        int clean = off.Count(p => p.r.max <= black[p.i]); var settled = off.Where(p => p.i >= 3 && rows.Skip(p.i - 3).Take(3).All(r => r.lamp == Lamp.Dark)).ToArray(); float rest = settled.Length == 0 ? -1 : settled.Max(p => p.r.max); int restOver = settled.Count(p => p.r.max > black[p.i]);
                        Debug.Log(Say($"LAB OFF {title}: {after.Count} switches to OFF. Light left in picture 0..5 after the switch, largest of all switches: {string.Join(" / ", mean.Select(m => m.ToString("P2", System.Globalization.CultureInfo.InvariantCulture)))}. OFF frames as black as the empty picture corner {clean} of {off.Length}, brightest pixel from the 4th OFF frame on {rest:E2}, black of the corner {settled.DefaultIfEmpty().Max(p => black[p.i]):E2}"));
                        Result.Check($"{title}: the strips are dark from the 4th picture of every OFF phase on, no lens pixel above the black of the empty picture corner", settled.Length > 0 && restOver == 0, Say($"{settled.Length} such frames, {restOver} above, brightest {rest:E2}"));
                        Result.Check($"{title}: what the temporal filter keeps is gone by the 2nd picture, under 1 % of the ON light", mean.Length > 2 && mean[1] < .01f && mean[2] < .01f, Say($"{mean[0]:P2}, {mean[1]:P2}, {mean[2]:P2}"));
                    }
                    stage.Scene.Remove(v); stage.Step(); yield return s.Frames(2);
                }
            }
            s.GameCamera(null);
        }

        sealed class Tape
        {
            public readonly List<(double t, OreMonitorState state, string label, string colour, Lamp lamp)> Rows = new List<(double, OreMonitorState, string, string, Lamp)>();
            public readonly List<OreMonitorState> Path = new List<OreMonitorState>();
            public void Step(OreMonitorView v) { if (Path.Count == 0 || Path[Path.Count - 1] != v.State) Path.Add(v.State); }
            public string Route => string.Join(" > ", Path.Select(Word));
        }
        static IEnumerator Shoot(Studio s, Stage stage, OreMonitorView v, Vector3 o, Tape tape, double t0)
        {
            yield return s.Frames(2); var px = s.Capture(null); tape.Rows.Add((stage.Clock - t0, v.State, v.Shown.Label, Colour(s, px, o), v.Lamp));
        }

        // Every required change, picture by picture: the lamps of each picture belong to the state of that very step, and so does the word on the screen.
        static IEnumerator Paths(Studio s)
        {
            using (var stage = new Stage())
            {
                stage.Eye = s.Cam.transform.position; var full = stage.Bank.NewScreen();
                var cases = new (string name, Func<Pit.Vein> make, OreMonitorState[] want)[]
                {
                    ("standing, started, measured, stopped", () => stage.Pit.Add(88, 9000).Machine(5, 12, stage.Clock + 14, stage.Clock + 75), new[] { OreMonitorState.Scanning, OreMonitorState.Paused, OreMonitorState.Resuming, OreMonitorState.Active, OreMonitorState.Paused }),
                    ("started and stopped again before a rate", () => stage.Pit.Add(84, 9000).Machine(5, 12, stage.Clock + 14, stage.Clock + 24), new[] { OreMonitorState.Scanning, OreMonitorState.Paused, OreMonitorState.Resuming, OreMonitorState.Paused }),
                    ("started, then most of it dug by hand", () => { double dig = stage.Clock + 20; var a = stage.Pit.Add(89, 9000).Machine(5, 12, stage.Clock + 14); a.Extra = t => t >= dig ? 8700 : 0; return a; }, new[] { OreMonitorState.Scanning, OreMonitorState.Paused, OreMonitorState.Resuming, OreMonitorState.LowResource }),
                    ("started, then all of it dug by hand", () => { double dig = stage.Clock + 20; var a = stage.Pit.Add(90, 9000).Machine(5, 12, stage.Clock + 14); a.Extra = t => t >= dig ? 9000 : 0; return a; }, new[] { OreMonitorState.Scanning, OreMonitorState.Paused, OreMonitorState.Resuming, OreMonitorState.Depleted }),
                    ("working, then low, then empty", () => { double low = stage.Clock + 40, empty = stage.Clock + 47; var a = stage.Pit.Add(91, 9000).Machine(7.3, 12); a.Extra = t => t >= empty ? 9000 : t >= low ? 8700 : 0; return a; }, new[] { OreMonitorState.Scanning, OreMonitorState.Active, OreMonitorState.LowResource, OreMonitorState.Depleted }),
                };
                foreach (var c in cases)
                {
                    double t0 = stage.Clock; var vein = c.make(); var v = stage.Place(vein, Vector3.zero); var tape = new Tape(); bool screen = false; string shownWhile = ""; Color32[] resuming = null;
                    double changed = 0; int pictures = 0;
                    // Pictures around every change and for the first 3 s of each state, plain steps in between
                    while (stage.Clock - t0 < 130)
                    {
                        var before = v.State; stage.Step(1 / Fps); tape.Step(v); if (v.State != before) changed = stage.Clock;
                        bool done = tape.Path.Count == c.want.Length && stage.Clock - changed > 3; if (done) break;
                        // One picture a step for 3 s after every change, around every scheduled event (start-up after 10 s or 30 to 36 s, machine at 14 s,
                        // digging at 20, 40 and 47 s, stops at 24 and 75 s), and from 28 s into RESUMING until the rate ends it.
                        double t = stage.Clock - t0; bool window = stage.Clock - changed < 3 || t > 9 && t < 11.5 || t > 13.5 && t < 17 || t > 19.5 && t < 26 || t > 29 && t < 37 || t > 39.5 && t < 42.5 || t > 46.5 && t < 49 || v.State == OreMonitorState.Resuming && stage.Clock - changed > 28 || t > 74.5 && t < 77.5;
                        if (!window) continue;
                        yield return Shoot(s, stage, v, Vector3.zero, tape, t0); pictures++;
                        if (v.State == OreMonitorState.Resuming && !screen && stage.Clock - changed > 1)
                        {
                            // The RESUMING page on the glass against a page drawn from the expected reading: dashes for rate and time
                            screen = true; resuming = (Color32[])s.Last.Clone(); var r = v.Shown;
                            var expected = new Reading(r.Kind, Quality.Sampling, r.Amount, 9000, -1, true); full.Update(expected);
                            var own = v.Display.sharedMaterial; v.Display.sharedMaterial = full.Material; yield return s.Frames(2); int differs = Panel(s, resuming, s.Capture(null)); v.Display.sharedMaterial = own; yield return s.Frames(2);
                            shownWhile = Say($"{r.Label}, {r.Amount} of {r.Baseline}, {r.PercentText}, rate {(r.Rate < 0 ? "---" : r.Rate.ToString())}, time {r.Eta}, {differs} pixels differ from the expected page");
                            Natural.Save(s, resuming, new RectInt(0, 0, s.W, s.H), $"resuming_{vein.Kind}_{tape.Rows.Last().colour}");
                            Result.Check($"{c.name}: RESUMING page shows ore, amount, BASE and percentage, and dashes for rate and time", r.Label == "RESUMING" && r.Rate < 0 && r.Eta == "---" && r.Baseline == 9000 && Math.Abs(r.Amount - vein.Left(stage.Clock)) <= 12 && r.PercentText != "---%" && Atlas_Rate(r) == "---" && differs < 30, shownWhile);
                        }
                    }
                    var wrong = tape.Rows.Where(r => !Colours(r.state).Contains(r.colour) || r.label != Word(r.state)).ToArray();
                    Debug.Log(Say($"LAB PATH {c.name}: {tape.Route}, {pictures} pictures") + (wrong.Length > 0 ? Say($", first wrong at {wrong[0].t:F2} s: state {Word(wrong[0].state)}, screen {wrong[0].label}, strips {wrong[0].colour}") : ""));
                    Result.Check($"{c.name}: {string.Join(" > ", c.want.Select(Word))}, no other state in between", tape.Route == string.Join(" > ", c.want.Select(Word)), tape.Route);
                    Result.Check($"{c.name}: in every picture the strips show a colour of the current state and the screen its word, no colour in between", wrong.Length == 0 && pictures > 100, Say($"{wrong.Length} of {pictures} pictures wrong"));
                    // Transitions, as pictures: the two colours on either side of every change
                    var edges = new List<string>(); for (int i = 1; i < tape.Rows.Count; i++) if (tape.Rows[i].state != tape.Rows[i - 1].state && tape.Rows[i].t - tape.Rows[i - 1].t < 1.5 / Fps) edges.Add($"{Word(tape.Rows[i - 1].state)} {tape.Rows[i - 1].colour} | {tape.Rows[i].colour} {Word(tape.Rows[i].state)}");
                    Debug.Log("LAB PATH edges: " + string.Join("; ", edges));
                    stage.Scene.Remove(v); stage.Step(); yield return s.Frames(2);
                }
                full.Dispose();
            }
            yield return s.Frames(2);
        }
        // The black level of the picture itself: the brightest pixel of an empty 100 x 100 corner where nothing of the scene is drawn
        static float Black(Studio s, Color[] px) { float m = 0; for (int y = 0; y < 100; y++) for (int x = 0; x < 100; x++) m = Mathf.Max(m, L(px[y * s.W + x])); return m; }
        static string Atlas_Rate(Reading r) => r.Rate < 0 ? "---" : r.Rate.ToString(System.Globalization.CultureInfo.InvariantCulture);
        static int Panel(Studio s, Color32[] a, Color32[] b) { var r = Natural.Box(s, .35f, .21f, .1325f); int n = 0; for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) { var p = a[y * s.W + x]; var q = b[y * s.W + x]; if (Math.Abs(p.r - q.r) > 6 || Math.Abs(p.g - q.g) > 6 || Math.Abs(p.b - q.b) > 6) n++; } return n; }

        // Three monitors in three states at once: ACTIVE breathes, RESUMING blinks white and green beside it, LOW RESOURCE blinks red.
        // Each shows its own programme in every picture, and the green of RESUMING does not breathe with the ACTIVE one.
        static IEnumerator Side(Studio s)
        {
            var target = new Vector3(0, 0, -2); s.Look(new Vector3(0, 0, 1.6f), target);
            using (var stage = new Stage())
            {
                stage.Eye = s.Cam.transform.position; var at = new[] { new Vector3(1.0f, 0, -2), new Vector3(0, 0, -2), new Vector3(-1.0f, 0, -2) }; // seen from the front, +X is on the left
                var active = stage.Pit.Add(88, 9000).Machine(7.3, 12); var resume = stage.Pit.Add(84, 9000).Machine(5, 12, stage.Clock + 14); double drop = stage.Clock + 34; var low = stage.Pit.Add(89, 9000).Machine(3, 12); low.Extra = t => t >= drop ? 8700 : 0;
                var v = new[] { stage.Place(active, at[0]), stage.Place(resume, at[1]), stage.Place(low, at[2]) }; var want = new[] { OreMonitorState.Active, OreMonitorState.Resuming, OreMonitorState.LowResource };
                for (int f = 0; f < 60 * 80 && !v.Select((m, i) => m.State == want[i]).All(b => b); f++) stage.Step(1 / Fps);
                Result.Check("side by side: ACTIVE, RESUMING and LOW RESOURCE at the same time", v.Select((m, i) => m.State == want[i]).All(b => b), string.Join(", ", v.Select(m => Word(m.State))));
                var green = new List<float>(); var breathing = new List<float>(); int wrong = 0, frames = (int)(3.2 * Fps); string first = "";
                for (int f = 0; f < frames; f++)
                {
                    stage.Step(1 / Fps); yield return s.Frames(2); var px = s.Capture(f == 30 ? "side_by_side" : null);
                    var seen = new string[3]; for (int i = 0; i < 3; i++) { string c = seen[i] = Colour(s, px, at[i]); if (!Colours(v[i].State).Contains(c) || v[i].State != want[i]) { wrong++; if (first == "") first = Say($"{f}: monitor {i} {Word(v[i].State)} shows {c}"); } }
                    // The green phase as the picture shows it, whatever lamp set the monitor uses
                    if (seen[1] == "green") green.Add(Light(s, px, at[1])); breathing.Add(Light(s, px, at[0]));
                }
                if (green.Count == 0) green.Add(0); float spread = green.Max() > 0 ? (green.Max() - green.Min()) / green.Max() : 1, depth = breathing.Min() / breathing.Max();
                Debug.Log(Say($"LAB SIDE {frames} pictures: RESUMING green {green.Min():F3} to {green.Max():F3}, ACTIVE beside it {breathing.Min():F3} to {breathing.Max():F3}"));
                Result.Check("side by side: every monitor shows only the colours of its own state, in every picture", wrong == 0, first);
                Result.Check("side by side: RESUMING green stays steady while the ACTIVE monitor beside it breathes", green.Count > 60 && spread < .03f && depth < .6f, Say($"RESUMING varies {spread:P1}, ACTIVE falls to {depth:P0} of its light"));
                foreach (var m in v) stage.Scene.Remove(m); stage.Step(); yield return s.Frames(2);
            }
            s.Look(new Vector3(0, 0, 1.6f), Vector3.zero); yield return s.Frames(2);
        }

        // Away and back while RESUMING: 60 m for 20 s, so the display sleeps, then near again. The lamps never turn to SCANNING or dark.
        static IEnumerator Away(Studio s)
        {
            using (var stage = new Stage())
            {
                var near = s.Cam.transform.position; stage.Eye = near; var vein = stage.Pit.Add(88, 9000).Machine(5, 12, stage.Clock + 14); var v = stage.Place(vein, Vector3.zero);
                for (int f = 0; f < 60 * 40 && v.State != OreMonitorState.Resuming; f++) stage.Step(1 / Fps); double since = stage.Clock; var lamps = new HashSet<Lamp>(); var states = new HashSet<OreMonitorState>(); bool slept = false;
                stage.Eye = new Vector3(0, 0, 60); for (int f = 0; f < 60 * 20; f++) { stage.Step(1 / Fps); lamps.Add(v.Lamp); states.Add(v.State); slept |= !v.Display.enabled; }
                stage.Eye = near; int wrong = 0, pictures = 0; string seen = "";
                for (int f = 0; f < 60 * 4; f++) { stage.Step(1 / Fps); lamps.Add(v.Lamp); states.Add(v.State); if (f % 4 != 0) continue; yield return s.Frames(2); var c = Colour(s, s.Capture(null), Vector3.zero); pictures++; if (!Colours(v.State).Contains(c)) wrong++; seen = v.Shown.Label; }
                Debug.Log($"LAB AWAY RESUMING: lamps {string.Join(", ", lamps)}, states {string.Join(", ", states.Select(Word))}, display slept {slept}, screen after the return {seen}");
                Result.Check("away and back while RESUMING: lamps stay white and green, never SCANNING or dark", slept && lamps.All(l => l == Lamp.White || l == Lamp.SteadyGreen) && states.All(x => x == OreMonitorState.Resuming) && wrong == 0 && pictures > 50, $"{string.Join(", ", lamps)}; {wrong} wrong pictures");
                Result.Check("away and back while RESUMING: the screen shows RESUMING again after the return, no new start-up", seen == "RESUMING" && !v.Device.Boot.Pending, seen);
                stage.Scene.Remove(v); stage.Step(); yield return s.Frames(2);
            }
        }
    }
}
