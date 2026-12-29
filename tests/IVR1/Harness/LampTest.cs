using System;
using System.Collections;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lab
{
    // A cave as the game lights it: its automatic exposure and its "Player Headlight", both read from the game's own scene data (level2).
    public static class LampTest
    {
        const float EyeHeight = 1.75f, LampAbove = .25f; // metres: camera holder above the feet, headlight above the camera
        static readonly (string name, float lumens, float range)[] Levels = { ("off", 0, 0), ("low", 150, 15), ("medium", 300, 50), ("high", 600, 150) };
        static Rect Box(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0, y0, x1, y1);
        // The seven required values, in the 720 x 440 layout of scripts/R2/derive.py
        static readonly (string name, Rect box)[] Values =
        {
            ("ore", Box(197, 57, 397, 95)), ("amount", Box(198, 125, 478, 188)), ("percent", Box(578, 229, 681, 263)), ("rate", Box(136, 350, 235, 393)), ("time", Box(466, 350, 672, 393)), ("bar", Box(52, 232, 552, 258)), ("status", Box(505, 57, 679, 90))
        };
        static float Lum(Color c) => c.r * .2126f + c.g * .7152f + c.b * .0722f;

        // Contrast of each required value against its background, both as they reach the screen. The clean picture tells which pixels are ink.
        internal static void Read(Studio s, Color32[] clean, Color32[] lit, float[] c)
        {
            const float face = .1325f;
            float L(Color32 q) => Mathf.GammaToLinearSpace(q.r / 255f) * .2126f + Mathf.GammaToLinearSpace(q.g / 255f) * .7152f + Mathf.GammaToLinearSpace(q.b / 255f) * .0722f;
            for (int v = 0; v < c.Length; v++)
            {
                var r = Values[v].box; Vector3 Screen(float px, float py) => s.Cam.WorldToScreenPoint(new Vector3((.5f - px / 720) * .72f, (.5f - py / 440) * .44f, face)); // seen from the front, world +X is on the left
                var p = new[] { Screen(r.xMin, r.yMin), Screen(r.xMax, r.yMin), Screen(r.xMin, r.yMax), Screen(r.xMax, r.yMax) }; int x0 = (int)p.Min(q => q.x), x1 = (int)p.Max(q => q.x), y0 = (int)p.Min(q => q.y), y1 = (int)p.Max(q => q.y);
                if (x0 < 0 || y0 < 0 || x1 >= s.W || y1 >= s.H) { c[v] = -1; continue; } // out of view
                float peak = 0, ink = 0, ground = 0; int nInk = 0, nGround = 0; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) peak = Mathf.Max(peak, L(clean[y * s.W + x]));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { int i = y * s.W + x; float l = L(clean[i]); if (l > .5f * peak) { ink += L(lit[i]); nInk++; } else if (l < .06f * peak) { ground += L(lit[i]); nGround++; } }
                c[v] = nInk > 0 && nGround > 0 ? (ink / nInk + .05f) / (ground / nGround + .05f) : 0;
            }
        }
        internal static int Count => Values.Length;
        internal static string Show(float[] c) => string.Join(", ", Values.Select((v, i) => c[i] < 0 ? v.name + " out of view" : $"{v.name} {c[i]:F1}"));

        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(1280, 720); yield return s.Frames(3); s.GameGrade(); s.Hd.backgroundColorHDR = Color.black; s.Cam.fieldOfView = 80; s.Hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            s.Profile.TryGet(out Exposure e); e.mode.Override(ExposureMode.Automatic); e.meteringMode.Override(MeteringMode.CenterWeighted); e.luminanceSource.Override(LuminanceSource.ColorBuffer); e.compensation.Override(0); e.limitMin.Override(-1); e.limitMax.Override(14); e.adaptationMode.Override(AdaptationMode.Fixed);
            var lamp = new GameObject("Player Headlight").AddComponent<Light>(); lamp.type = LightType.Spot; var hd = lamp.gameObject.AddComponent<HDAdditionalLightData>(); hd.shapeRadius = .025f; hd.maxSmoothness = .99f; hd.innerSpotPercent = 0; lamp.transform.SetParent(s.Cam.transform, false); lamp.transform.localPosition = Vector3.up * LampAbove;
            void Lamp(int level) { var l = Levels[level]; lamp.enabled = level > 0; if (level == 0) return; lamp.range = l.range; lamp.spotAngle = 80 + l.range / 5; lamp.lightUnit = LightUnit.Candela; lamp.intensity = LightUnitUtils.ConvertIntensity(lamp, l.lumens, LightUnit.Lumen, LightUnit.Candela); }
            var bank = DeviceTest.Load(); var model = bank.Create(Vector3.zero, Quaternion.identity); var basis = model.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial; var ore = LookTest.Rock(basis, true, 1); var rock = LookTest.Rock(basis, false, 2);
            // Only for exploring: -labTweak "Display._Smoothness=.1;emission=2" changes material values without rebuilding the bundle.
            foreach (var w in Studio.Arg("-labTweak", "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var k = w.Split('=', '.'); float value = float.Parse(w.Substring(w.IndexOf('=') + 1), System.Globalization.CultureInfo.InvariantCulture); Debug.Log($"LAB TWEAK {w}");
                if (k[0] == "emission") { var g = Shader.GetGlobalVector("_OreMonitorPanel"); g.x = value; Shader.SetGlobalVector("_OreMonitorPanel", g); }
                else foreach (var m in model.transform.Find(k[0]).GetComponent<MeshRenderer>().sharedMaterials) if (k[1] == "colour") m.SetColor("_BaseColor", m.GetColor("_BaseColor") * value); else m.SetFloat(k[1], value);
            }
            for (int x = -4; x <= 4; x++) for (int y = -3; y <= 3; y++) LookTest.Block(new Vector3(x, y, -.5f), x == 0 && y == 0 ? ore : rock);
            var on = Shader.GetGlobalVector("_OreMonitorPanel"); var off = new Vector4(0, on.y, on.z, on.w); const float face = .1325f;

            // Reading: contrast of each required value against its background, both as they reach the screen. 3 is the accepted minimum for large text (WCAG 2).
            IEnumerator Contrast(string name, Vector3 eye, Vector3 at, int level, Action<float[]> result)
            {
                s.Look(eye, at); Lamp(0); s.GameCamera(null); yield return s.Frames(8); var clean = (Color32[])s.Capture(null).Clone(); Lamp(level); s.GameCamera(1); yield return s.Frames(24); var lit = s.Capture(name); var c = new float[Values.Length];
                Read(s, clean, lit, c);
                result(c);
            }
            float[] now = null, least = Enumerable.Repeat(99f, Values.Length).ToArray(); s.Target(3840, 2160, false);
            // Feet on the block grid: the monitor's centre is 1.25 m below, .25 m below or .75 m above the eye.
            foreach (int level in new[] { 1, 2, 3 }) foreach (float d in new[] { 1.2f, 2, 3 }) foreach (float above in new[] { 1.25f, .25f, -.75f })
            {
                yield return Contrast(above == .25f ? $"stand_{Levels[level].name}_{d * 100:000}" : null, new Vector3(0, above, d), new Vector3(0, 0, face), level, c => now = c);
                for (int v = 0; v < least.Length; v++) if (now[v] >= 0) least[v] = Mathf.Min(least[v], now[v]);
                Debug.Log($"LAB LAMP standing, {Levels[level].name}, {d} m, eye {above} m above: {Show(now)}");
            }
            Result.Check("standing in front with the headlamp on, every value keeps a contrast of at least 3", least.All(c => c >= 3 && c < 99), "lowest of 27 poses: " + Show(least));
            int readable = Values.Length;
            foreach (int level in new[] { 1, 2, 3 }) foreach (float d in new[] { 1.2f, 2, 3 })
            {
                yield return Contrast($"mirror_{Levels[level].name}_{d * 100:000}", new Vector3(0, -LampAbove / 2, d), new Vector3(0, -LampAbove / 2, face), level, c => now = c); int ok = now.Count(c => c >= 3); readable = Mathf.Min(readable, ok); Debug.Log($"LAB LAMP reflection in the middle, {Levels[level].name}, {d} m: {ok} of {now.Length} readable. {Show(now)}");
            }
            Result.Check("with the lamp's reflection right in the middle, at least 5 of 7 values stay readable", readable >= 5, $"fewest {readable}");
            s.Target(1280, 720, false); s.GameCamera(null);

            // Exposure: the readout must not darken or brighten the cave around it
            float change = 0; string where = "";
            foreach (int level in new[] { 1, 3 }) foreach (float d in new[] { .7f, 1, 1.5f, 2.5f }) foreach (var state in new[] { OreMonitorState.Active, OreMonitorState.Depleted })
            {
                bank.Show(model, state); Lamp(level); s.Look(new Vector3(0, .25f, d), new Vector3(0, 0, face)); float Rock() { double sum = 0; int n = 0; var p = s.Last; for (int y = 0; y < s.H; y += 3) for (int x = 0; x < s.W; x++) if (x < s.W * .06f || x > s.W * .94f) { sum += Mathf.GammaToLinearSpace(Lum(p[y * s.W + x])); n++; } return (float)(sum / n); }
                Shader.SetGlobalVector("_OreMonitorPanel", off); yield return s.Frames(40); s.Capture(null); float dark = Rock(); Shader.SetGlobalVector("_OreMonitorPanel", on); yield return s.Frames(120); s.Capture($"exposure_{state}_{Levels[level].name}_{d * 100:000}"); float with = Rock(), stops = Mathf.Log(Mathf.Max(with, 1e-5f) / Mathf.Max(dark, 1e-5f), 2);
                if (Mathf.Abs(stops) > change) { change = Mathf.Abs(stops); where = $"{state}, lamp {Levels[level].name}, {d} m: {stops:F2} stops"; }
            }
            Result.Check("the lit readout does not change the exposure of the cave", change < .35f, where);
            bank.Dispose();
        }
    }
}
