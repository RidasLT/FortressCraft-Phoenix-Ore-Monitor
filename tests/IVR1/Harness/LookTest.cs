using System;
using System.Collections;
using System.IO;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Lab
{
    // Evidence pictures with the shipped plugin and bundle, the GPU Resident Drawer on and the game's own grading.
    public static class LookTest
    {
        public static readonly OreMonitorState[] States = { OreMonitorState.Active, OreMonitorState.Paused, OreMonitorState.LowResource, OreMonitorState.Depleted };
        static float Noise(float x, float y, float k) => Mathf.PerlinNoise(x * k + 13.7f * k, y * k + 5.3f * k);
        // Procedural stone, or stone full of copper nuggets. Not a game texture.
        public static Material Rock(Material basis, bool ore, int seed)
        {
            const int n = 1024; var h = new float[n * n]; var colour = new Color32[n * n]; var mask = new Color32[n * n]; var normal = new Color32[n * n]; var random = new System.Random(seed);
            var nuggets = Enumerable.Range(0, ore ? 70 : 0).Select(_ => new Vector3((float)random.NextDouble(), (float)random.NextDouble(), .025f + .06f * (float)random.NextDouble())).ToArray();
            for (int i = 0; i < h.Length; i++)
            {
                float u = i % n / (float)n, v = i / n / (float)n, x = u + seed * 7.13f, y = v + seed * 3.77f, wx = u + (Noise(x, y, 9) - .5f) * .09f, wy = v + (Noise(y, x, 9) - .5f) * .09f;
                float ridge = Mathf.Abs(Noise(x, y, 4.3f) * 2 - 1), rough = Noise(x, y, 11) * .4f + Noise(y, x, 27) * .3f + Noise(x, y, 71) * .2f + Noise(y, x, 190) * .1f, gold = 0;
                foreach (var g in nuggets) { float d = ((wx - g.x) * (wx - g.x) + (wy - g.y) * (wy - g.y)) / (g.z * g.z); if (d < 1) gold = Mathf.Max(gold, 1 - d); }
                float metal = Mathf.SmoothStep(0, 1, gold * 5); h[i] = Mathf.Min(ridge * 3, 1) * .35f + rough * .6f + Mathf.Sqrt(gold) * .5f;
                var c = Color.Lerp(new Color(.24f, .235f, .23f), new Color(.62f, .6f, .57f), rough * 1.5f - .25f) * Mathf.Lerp(.6f, 1, Mathf.Min(ridge * 5, 1)); c = Color.Lerp(c, Color.Lerp(new Color(.62f, .3f, .14f), new Color(1, .66f, .42f), rough * 1.4f - .2f), metal);
                c.a = 1; colour[i] = c; mask[i] = new Color(metal * .8f, 1, 0, Mathf.Lerp(.15f, .55f, metal));
            }
            for (int i = 0; i < h.Length; i++)
            {
                int x = i % n, y = i / n; float dx = h[y * n + (x + 1) % n] - h[i], dy = h[(y + 1) % n * n + x] - h[i];
                var v = new Vector3(-dx * 22, -dy * 22, 1).normalized; normal[i] = new Color(v.x * .5f + .5f, v.y * .5f + .5f, 1, 1);
            }
            Texture2D T(Color32[] p, bool linear) { var t = new Texture2D(n, n, TextureFormat.RGBA32, true, linear) { anisoLevel = 8 }; t.SetPixels32(p); t.Apply(true); return t; }
            var m = new Material(basis) { name = ore ? "Lab ore" : "Lab rock" }; m.SetTexture("_BaseColorMap", T(colour, false)); m.SetTexture("_MaskMap", T(mask, true)); m.SetTexture("_NormalMap", T(normal, true)); m.SetFloat("_AORemapMin", 0); return m;
        }
        public static GameObject Block(Vector3 centre, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(go.GetComponent<Collider>()); go.transform.position = centre; go.transform.localScale = Vector3.one * .998f; go.GetComponent<Renderer>().sharedMaterial = m; return go;
        }
        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(1600, 1200); yield return s.Frames(3);
            s.Hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing; s.GameGrade(); s.Room(1); var key = s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), 2.2f);
            var bank = DeviceTest.Load(); var model = bank.Create(Vector3.zero, Quaternion.identity); var middle = new Vector3(0, 0, .08f);
            IEnumerator Shot(string name, Vector3 eye, Vector3 at, float fov) { s.Cam.fieldOfView = fov; s.Look(eye, at); yield return s.Frames(12); s.Capture(name); }
            yield return s.Frames(40); // ambient probe of the room
            // Same three views and light as scripts/R2/blender_reference.py: no grading, no bloom, readout dark
            var panel = Shader.GetGlobalVector("_OreMonitorPanel"); Shader.SetGlobalVector("_OreMonitorPanel", Vector4.zero); s.NoBloom(); s.Profile.TryGet(out Tonemapping tone); tone.mode.Override(TonemappingMode.None);
            foreach (var (name, eye) in new[] { ("front", new Vector3(1.28f, .62f, 1.95f)), ("face", new Vector3(0, 0, 2.35f)), ("rear", new Vector3(-.75f, .4f, -2.1f)) }) yield return Shot("compare_" + name, eye, middle, 23);
            Shader.SetGlobalVector("_OreMonitorPanel", panel); s.GameGrade();
            yield return Shot("01_front_perspective", new Vector3(1.28f, .62f, 1.95f), middle, 23);
            yield return Shot("02_side_profile", new Vector3(2.3f, .1f, .25f), middle, 24);
            yield return Shot("03_rear", new Vector3(-.75f, .4f, -2.1f), middle, 24);
            yield return Shot("04_display_closeup", new Vector3(-.16f, .07f, .9f), new Vector3(0, 0, .1325f), 32);
            for (int i = 0; i < 4; i++) { bank.Show(model, States[i]); yield return Shot($"0{5 + i}_state_{States[i]}", new Vector3(0, 0, 2.35f), middle, 23); }
            bank.Show(model, OreMonitorState.Active);
            yield return Shot("detail_led_top", new Vector3(.12f, .47f, .62f), new Vector3(0, .335f, .12f), 30);
            yield return Shot("detail_corner", new Vector3(.62f, .38f, .62f), new Vector3(.38f, .24f, .1f), 30);

            // On a one metre ore block in a wall of rock, placed by the plugin's own placement rules
            var basis = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r => r.name == "Body").sharedMaterial; var ore = Rock(basis, true, 1); var rocks = Enumerable.Range(2, 3).Select(i => Rock(basis, false, i)).ToArray();
            for (int x = -2; x <= 2; x++) for (int y = -1; y <= 1; y++) Block(new Vector3(x, y, -.5f), x == 0 && y == 0 ? ore : rocks[Math.Abs(x * 3 + y * 5) % 3]);
            var n = OreMonitorPlacement.Normal(4); var cell = new Vector3(-.5f, -.5f, 0); model.transform.SetPositionAndRotation(OreMonitorPlacement.Pivot(cell, n), OreMonitorPlacement.Rotation(n, 0));
            yield return Shot("09_on_ore_block", new Vector3(1.9f, 1.05f, 2.9f), new Vector3(0, 0, -.1f), 30);
            yield return Shot("10_on_ore_front", new Vector3(0, 0, 3.4f), new Vector3(0, 0, 0), 24);
            // Dark cave with only a weak lamp at the player's head
            s.Room(.02f); key.intensity = .12f; key.transform.rotation = Quaternion.LookRotation(new Vector3(-.3f, -.25f, -1)); yield return s.Frames(40);
            yield return Shot("11_dark_cave", new Vector3(-1.1f, .5f, 2.6f), new Vector3(0, 0, .05f), 30);
            bank.Dispose();
        }
    }
}
