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
    // Exploration only: how each LED emission step looks at the player's natural view. Also shows what lies behind the display when its renderer is off.
    public static class LadderTest
    {
        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(64, 64); yield return s.Frames(3); s.Target(Natural.W, Natural.H, false); s.Cam.farClipPlane = 200; s.Hd.backgroundColorHDR = Color.black;
            var bank = DeviceTest.Load(); var model = bank.Create(Vector3.zero, Quaternion.identity); Natural.Wall(model); var led = model.transform.Find("LED").GetComponent<MeshRenderer>(); var display = model.transform.Find("Display").GetComponent<MeshRenderer>();
            var map = bank.NewScreen(); map.Update(FieldTest.Sample(0)); s.Room(.35f); var key = s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), .5f);
            string part = Studio.Arg("-labPart", "led");
            if (part == "behind")
            {
                Natural.OwnerGrade(s, false); s.GameCamera(null); bank.Show(model, OreMonitorState.Active, map);
                foreach (float d in new[] { 1.5f, 3f }) foreach (string how in new[] { "on", "dark", "off" })
                {
                    display.enabled = true; bank.Show(model, OreMonitorState.Active, map); if (how == "dark") bank.HideReadout(model); if (how == "off") display.enabled = false;
                    Natural.Aim(s, d, 40); yield return s.Frames(12); var px = s.Capture(null); int side = d < 2 ? 1700 : 900; Natural.Save(s, px, Natural.Around(s, side, side * 7 / 10), $"behind_{d * 10:00}_{how}");
                    var v = Natural.Levels(px, s.W, Natural.Box(s, .33f, .19f, .1325f)); Debug.Log($"LAB BEHIND {how} {d} m mean level {v.Average():F2} max {v.Max():F0}");
                }
                bank.Dispose(); yield break;
            }
            var mats = led.sharedMaterials.Select(m => new Material(m)).ToArray();
            void Lamp(Color linear, Color surface) { foreach (var m in mats) { m.SetColor("_BaseColor", surface); m.SetColor("_EmissiveColor", linear); } led.sharedMaterials = mats; }
            var kinds = new List<(string name, Color linear, Color surface)>();
            foreach (var state in LookTest.States)
            {
                var set = OreMonitorSettings.Lamps[(int)OreMonitorLamps.At(state, 0)]; Color c = set.Surface; foreach (float k in new[] { 1f, 2, 3, 5 }) kinds.Add(($"{state}_x{k}", set.Reference * k, c * OreMonitorSettings.LedSurface));
            }
            foreach (bool owner in new[] { false, true }) foreach (float? scale in new float?[] { 1f, Natural.Internal35 }) foreach (bool light in new[] { false, true })
            {
                if (part != "all" && (scale == 1f) == owner) continue; // two real combinations: native 4K with the game's colours, 756p with the owner's
                Natural.OwnerGrade(s, owner); s.GameCamera(scale); s.Room(light ? 1 : .02f); key.intensity = light ? 2.2f : .02f; string view = $"{(owner ? "own" : "std")}{(scale == 1f ? 100 : 35)}_{(light ? "bright" : "dark")}"; bank.Show(model, OreMonitorState.Active, map);
                foreach (float d in new[] { 2.5f, 5, 10, 20 })
                {
                    Natural.Aim(s, d, Natural.Fov); led.sharedMaterials = mats; yield return s.Frames(30);
                    foreach (var k in kinds)
                    {
                        Lamp(k.linear, k.surface); yield return s.Frames(scale == 1f ? 10 : 22); var px = s.Capture(null); int side = Mathf.RoundToInt(1.25f * 2160 / (2 * d * Mathf.Tan(40 * Mathf.Deg2Rad))); Natural.Save(s, px, Natural.Around(s, side, side * 4 / 5), $"{view}_{d * 10:000}_{k.name}");
                        var top = Natural.Box(s, .1f, .001f, .16f); var at = s.Cam.WorldToScreenPoint(new Vector3(0, .3225f, .16f)); Color32 best = default; for (int y = -4; y <= 4; y++) { var q = px[(Mathf.RoundToInt(at.y) + y) * s.W + s.W / 2]; if (Natural.Level(q) + q.r + q.g + q.b > Natural.Level(best) + best.r + best.g + best.b) best = q; }
                        Color.RGBToHSV(best, out float h, out float sat, out _); Debug.Log($"LAB LADDER {view} {d}m {k.name} {best.r},{best.g},{best.b} hue {h * 360:F0} sat {sat:F2} internal {s.Internal().width}");
                    }
                }
            }
            bank.Dispose();
        }
    }
}
