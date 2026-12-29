using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lab
{
    // How the LED strips look to the player: 80 degree view at 4K with the game's grading, or the owner's grading at 1152 x 648 upscaled, a little coarser than the owner's own 1344 x 756.
    public static class GlowTest
    {
        public const int W = Natural.W, H = Natural.H;
        // The map in the bundle, or another distribution made from it: 1 on the centre line, the rim at 0.2, power 0 = flat.
        public static Texture2D Lens(Material strip, float power)
        {
            var src = strip.GetTexture("_EmissiveColorMap"); var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear); Graphics.Blit(src, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBAFloat, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            t.SetPixels(t.GetPixels().Select(c => { float v = .2f + .8f * Mathf.Pow(Mathf.Clamp01((c.r - .2f) / .8f), power / 2); return new Color(v, v, v, 1); }).ToArray()); t.Apply(true); return t;
        }
        public static float Linear(byte b) => Mathf.GammaToLinearSpace(b / 255f);
        // Average light of a strip as it leaves the player's screen, back in display values
        public static Color Average(Studio s, Color32[] px, int strip)
        {
            var at = SceneTest.Strips[strip].at; bool wide = strip == 0 || strip == 3; var a = s.Cam.WorldToScreenPoint(at + new Vector3(wide ? .095f : .0095f, wide ? .0095f : .07f, 0)); var b = s.Cam.WorldToScreenPoint(at - new Vector3(wide ? .095f : .0095f, wide ? .0095f : .07f, 0));
            int x0 = Mathf.RoundToInt(Mathf.Min(a.x, b.x)), x1 = Mathf.Max(x0 + 1, Mathf.RoundToInt(Mathf.Max(a.x, b.x))), y0 = Mathf.RoundToInt(Mathf.Min(a.y, b.y)), y1 = Mathf.Max(y0 + 1, Mathf.RoundToInt(Mathf.Max(a.y, b.y))); float r = 0, g = 0, l = 0; int n = 0;
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { var c = px[y * s.W + x]; r += Linear(c.r); g += Linear(c.g); l += Linear(c.b); n++; }
            return new Color(r / n, g / n, l / n);
        }
        // All light of a strip, also when it is thinner than a pixel, per square of its true size. Without what the same place shows in another picture.
        public static float Whole(Studio s, Color32[] px, int strip, float distance, Color32[] without = null)
        {
            var c = s.Cam.WorldToScreenPoint(SceneTest.Strips[strip].at); bool wide = strip == 0 || strip == 3; float m = s.H / (2 * distance * Mathf.Tan(s.Cam.fieldOfView / 2 * Mathf.Deg2Rad)), a = (wide ? .222f : .022f) * m, b = (wide ? .022f : .174f) * m; double sum = 0;
            for (int y = Mathf.Max(0, Mathf.FloorToInt(c.y - b / 2) - 2); y < Mathf.Min(s.H, Mathf.CeilToInt(c.y + b / 2) + 3); y++) for (int x = Mathf.Max(0, Mathf.FloorToInt(c.x - a / 2) - 2); x < Mathf.Min(s.W, Mathf.CeilToInt(c.x + a / 2) + 3); x++) { float At(Color32[] p) { var q = p[y * s.W + x]; return .2126f * Linear(q.r) + .7152f * Linear(q.g) + .0722f * Linear(q.b); } sum += At(px) - (without == null ? 0 : At(without)); }
            return (float)(sum / (a * b));
        }
        public static float Light(Color linear) => .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;
        public static (float hue, float sat) Tint(Color linear) { Color.RGBToHSV(linear.gamma, out float h, out float s, out _); return (h * 360, s); }

        public static IEnumerator Go(RenderPipelineAsset drawer, RenderPipelineAsset classic)
        {
            Studio.Use(drawer); var s = new Studio(64, 64); yield return s.Frames(3); s.Target(W, H, false); s.Cam.farClipPlane = 200; s.Hd.backgroundColorHDR = Color.black;
            var bank = DeviceTest.Load(); var model = bank.Create(Vector3.zero, Quaternion.identity); Natural.Wall(model); var led = OreMonitorAssets.Part(model, "LED"); var map = bank.NewScreen(); map.Update(FieldTest.Sample(0)); s.Room(.35f); var key = s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), .5f);
            string part = Studio.Arg("-labPart", "profiles");
            if (part == "profiles") yield return Profiles(s, bank, model, led, map, key);
            else if (part == "compare") yield return Compare(s, bank, model, led, map, key);
            else yield return Colours(s, bank, model, led, map, key, drawer, classic, part);
            bank.Dispose();
        }
        // The shipped lamps in the light a player meets: dark and bright, bloom on and off, GPU Resident Drawer on and off, the owner's colour settings.
        // Judged by the mean colour of a whole strip as it leaves the screen, at the brightest and at the darkest moment of its animation.
        static IEnumerator Colours(Studio s, OreMonitorAssets bank, GameObject model, MeshRenderer led, ScreenMap map, Light key, RenderPipelineAsset drawer, RenderPipelineAsset classic, string part)
        {
            bank.Show(model, OreMonitorState.Active, map); bool Red(float h) => h > 340 || h < 14;
            foreach (var (view, pipe, owner, bright, bloom) in new[] { ("dark", drawer, false, false, true), ("bright", drawer, false, true, true), ("dark_nobloom", drawer, false, false, false), ("bright_nobloom", drawer, false, true, false), ("dark_classic", classic, false, false, true), ("bright_classic", classic, false, true, true), ("owner_dark", drawer, true, false, true), ("owner_bright", drawer, true, true, true) })
            {
                if (part != "colours" && !part.Split('+').Contains(view)) continue;
                Studio.Use(pipe); Natural.OwnerGrade(s, owner); if (!bloom) s.NoBloom(); s.GameCamera(owner ? Natural.Internal35 : 1); s.Room(bright ? 1 : .02f); key.intensity = bright ? 2.2f : .02f; yield return s.Frames(8);
                Result.Check($"{view}: GPU Resident Drawer {(pipe == drawer ? "on" : "off")}", Studio.DrawerActive() == (pipe == drawer), "");
                foreach (float d in new[] { 2.5f, 5, 10, 20, 34 })
                {
                    Natural.Aim(s, d, Natural.Fov); bank.Light(led, Lamp.Dark); yield return s.Frames(owner ? 26 : 14); var dark = Average(s, s.Capture(null), 3); float off = Light(dark), halo = 0; string row = "", bad = "";
                    foreach (var (name, lamp, b) in new[] { ("white", Lamp.White, 1f), ("green", Lamp.Green, 1f), ("green40", Lamp.Green, .4f), ("yellow", Lamp.Yellow, 1f), ("yellow40", Lamp.Yellow, .4f), ("red", Lamp.Red, 1f) })
                    {
                        bank.Light(led, lamp); bank.Breathe(lamp, b); yield return s.Frames(owner ? 20 : 9); var px = s.Capture(null); var c = Average(s, px, 3); var (h, sat) = Tint(c); float l = Light(c); Color32 g = c.gamma; row += FormattableString.Invariant($"  {name} {g.r},{g.g},{g.b} h{h:F0} s{sat:F2} L{l:F2}");
                        float perMetre = s.H / (2 * d * Mathf.Tan(40 * Mathf.Deg2Rad)); int side = Mathf.Max(48, Mathf.RoundToInt(1.15f * perMetre)); Natural.Save(s, px, Natural.Around(s, side, side * 4 / 5), $"lamp_{view}_{d * 10:000}_{name}");
                        bool tint = name == "white" ? sat < (owner ? .22f : .1f) : name.StartsWith("green") ? h > 70 && h < 135 && sat > .3f : name.StartsWith("yellow") ? h > 38 && h < 62 && sat > .3f : Red(h) && sat > .45f;
                        // Against the unlit lamp in the same place. Beyond 20 m a strip is thinner than a pixel of the owner's picture and mixes with the wall.
                        float least = b < 1 ? d <= 10 ? .2f : d <= 20 ? .1f : .02f : d <= 20 ? name == "red" ? .15f : .3f : .06f; if (d <= 20 && !tint) bad += $" {name} colour"; if (l < off + least) bad += $" {name} dim";
                        // Light spilled beside the strip: 4 cm above its centre line, in the middle of the orange trim
                        if (d < 6 && b == 1) { var at = s.Cam.WorldToScreenPoint(new Vector3(0, .323f + .036f, .15f)); var q = px[Mathf.RoundToInt(at.y) * s.W + Mathf.RoundToInt(at.x)]; halo = Mathf.Max(halo, Light(new Color(Linear(q.r), Linear(q.g), Linear(q.b))) - (bright ? 1 : 0)); }
                        bank.Breathe(lamp, 1);
                    }
                    Debug.Log($"LAB LAMP {view} {d}m internal {s.Internal().width} unlit L{off:F2}{row}"); Result.Check($"{view} {d} m: every lamp clearly lit in its own colour", bad == "", bad);
                    if (d < 6 && !bright) Result.Check($"{view} {d} m: bloom stays at the strip", halo < .12f, FormattableString.Invariant($"light 25 mm beside it {halo:F3}"));
                }
            }
        }
        // For the owner's decision: the lamps exactly as the package shows them, beside the light of dev.3 and beside the same five times emission spread evenly over the strip.
        // Only the emission changes between the pictures. "flat5old" is the red of dev.3 five times as strong.
        static IEnumerator Compare(Studio s, OreMonitorAssets bank, GameObject model, MeshRenderer led, ScreenMap map, Light key)
        {
            bank.Show(model, OreMonitorState.Active, map); var oldRed = ((Color)new Color32(253, 30, 28, 255)).linear * 1.4f; var lamps = new[] { ("green", Lamp.Green), ("yellow", Lamp.Yellow), ("red", Lamp.Red), ("white", Lamp.White) };
            foreach (var (name, lamp) in lamps)
            {
                bank.Light(led, lamp); bank.Breathe(lamp, 1); Color was = lamp == Lamp.Red ? oldRed : OreMonitorSettings.Lamps[(int)lamp].Reference; string row = "";
                foreach (var m in led.sharedMaterials) { var e = m.GetColor("_EmissiveColor"); var lens = m.GetTexture("_EmissiveColorMap"); string on = lens ? lens.name : "none"; float weight = m.GetFloat("_EmissiveExposureWeight"); row += FormattableString.Invariant($"  {m.name}: {e.r:F4} {e.g:F4} {e.b:F4}, map {on}, exposure weight {weight:F0}"); }
                Debug.Log(FormattableString.Invariant($"LAB EMISSION {name}: dev.3 {was.r:F4} {was.g:F4} {was.b:F4}, reference {OreMonitorSettings.Lamps[(int)lamp].Reference.r:F4} {OreMonitorSettings.Lamps[(int)lamp].Reference.g:F4} {OreMonitorSettings.Lamps[(int)lamp].Reference.b:F4}, material at run time") + row);
                var now = led.sharedMaterials[0].GetColor("_EmissiveColor"); var reference = OreMonitorSettings.Lamps[(int)lamp].Reference; float off = Mathf.Max(Mathf.Abs(now.r - 5 * reference.r), Mathf.Max(Mathf.Abs(now.g - 5 * reference.g), Mathf.Abs(now.b - 5 * reference.b)));
                Result.Check($"{name}: the material carries five times the reference emission, applied once", led.sharedMaterials.Length == 4 && off < .001f, FormattableString.Invariant($"largest deviation {off:F5}"));
            }
            foreach (var (view, owner, bright) in new[] { ("dark", false, false), ("bright", false, true), ("ownbright", true, true) })
            {
                Natural.OwnerGrade(s, owner); s.GameCamera(owner ? Natural.Internal35 : 1); s.Room(bright ? 1 : .02f); key.intensity = bright ? 2.2f : .02f;
                foreach (float d in new[] { 1.5f, 3 })
                {
                    Natural.Aim(s, d, Natural.Fov); yield return s.Frames(24);
                    foreach (var (name, lamp) in lamps)
                    {
                        bank.Light(led, lamp); var own = led.sharedMaterials; Color was = lamp == Lamp.Red ? oldRed : OreMonitorSettings.Lamps[(int)lamp].Reference, five = own[0].GetColor("_EmissiveColor"); string row = "";
                        foreach (var (kind, flat, light) in new[] { ("dev3", true, was), ("flat5", true, five), ("flat5old", true, was * 5), ("dev4", false, five) })
                        {
                            if (kind == "flat5old" && lamp != Lamp.Red) continue;
                            var copies = flat ? own.Select(m => new Material(m)).ToArray() : null; if (flat) { foreach (var m in copies) { m.SetColor("_EmissiveColor", light); m.SetTexture("_EmissiveColorMap", Texture2D.whiteTexture); } led.sharedMaterials = copies; } else led.sharedMaterials = own;
                            yield return s.Frames(owner ? 24 : 10); var px = s.Capture(null); int side = Mathf.Max(48, Mathf.RoundToInt(1.15f * H / (2 * d * Mathf.Tan(40 * Mathf.Deg2Rad)))); Natural.Save(s, px, Natural.Around(s, side, side * 4 / 5), $"{view}_{d * 10:000}_{name}_{kind}");
                            var c = Average(s, px, 3); var (hue, sat) = Tint(c); Color32 g = c.gamma; row += FormattableString.Invariant($"  {kind} {g.r},{g.g},{g.b} h{hue:F0} s{sat:F2} L{Light(c):F2}"); led.sharedMaterials = own; if (flat) foreach (var m in copies) UnityEngine.Object.Destroy(m);
                        }
                        Debug.Log($"LAB COMPARE {view} {d}m {name} internal {s.Internal().width}" + row);
                    }
                }
            }
        }
        // Exploration: which distribution keeps the colour and still carries the light
        static IEnumerator Profiles(Studio s, OreMonitorAssets bank, GameObject model, MeshRenderer led, ScreenMap map, Light key)
        {
            var own = led.sharedMaterials; var mats = own.Select(m => new Material(m)).ToArray(); var lens = new Dictionary<string, (Texture2D map, float gain)>();
            lens["a_1x"] = (Texture2D.whiteTexture, 1); lens["b_flat5"] = (Texture2D.whiteTexture, 5); foreach (var (n, p) in new[] { ("c_cos1", 1f), ("d_cos2", 2f), ("e_cos3", 3f), ("f_cos4", 4f) }) lens[n] = (Lens(own[0], p), 5);
            var red = new Color(1.4f, 0, .056f); var tints = new (string name, Color reference, Color surface)[] { ("1green", OreMonitorSettings.Lamps[(int)Lamp.Green].Reference, OreMonitorSettings.Lamps[(int)Lamp.Green].Surface), ("2yellow", OreMonitorSettings.Lamps[(int)Lamp.Yellow].Reference, OreMonitorSettings.Lamps[(int)Lamp.Yellow].Surface), ("3red", OreMonitorSettings.Lamps[(int)Lamp.Red].Reference, OreMonitorSettings.Lamps[(int)Lamp.Red].Surface), ("4redfix", red, OreMonitorSettings.Lamps[(int)Lamp.Red].Surface), ("5white", OreMonitorSettings.Lamps[(int)Lamp.White].Reference, OreMonitorSettings.Lamps[(int)Lamp.White].Surface) };
            foreach (var (view, owner, light) in new[] { ("stddark", false, false), ("ownbright", true, true) })
            {
                Natural.OwnerGrade(s, owner); s.GameCamera(owner ? Natural.Internal35 : 1); s.Room(light ? 1 : .02f); key.intensity = light ? 2.2f : .02f; bank.Show(model, OreMonitorState.Active, map);
                foreach (float d in new[] { 1.5f, 3, 8, 20, 34 })
                {
                    Natural.Aim(s, d, Natural.Fov); led.sharedMaterials = mats; yield return s.Frames(24); string row = "";
                    foreach (var t in tints)
                    {
                        row += "\nLAB GLOW " + view + " " + d + "m " + t.name;
                        foreach (var l in lens)
                        {
                            foreach (var m in mats) { m.SetColor("_BaseColor", t.surface * OreMonitorSettings.LedSurface); m.SetColor("_EmissiveColor", t.reference * l.Value.gain); m.SetTexture("_EmissiveColorMap", l.Value.map); }
                            yield return s.Frames(owner ? 18 : 8); var px = s.Capture(null); int side = Mathf.Max(48, Mathf.RoundToInt(1.15f * H / (2 * d * Mathf.Tan(40 * Mathf.Deg2Rad)))); Natural.Save(s, px, Natural.Around(s, side, side * 4 / 5), $"{view}_{d * 10:000}_{t.name}_{l.Key}");
                            var c = Average(s, px, 3); var (hue, sat) = Tint(c); Color32 g = c.gamma; row += FormattableString.Invariant($"  {l.Key} {g.r},{g.g},{g.b} h{hue:F0} s{sat:F2} L{Light(c):F2}");
                        }
                    }
                    Debug.Log($"LAB GLOW internal {s.Internal().width}" + row);
                }
            }
            led.sharedMaterials = own;
        }
    }
}
