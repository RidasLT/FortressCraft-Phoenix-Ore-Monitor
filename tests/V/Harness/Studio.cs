using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Lab
{
    // Shared camera, lights and capture. Everything renders to an off-screen target on the real GPU.
    public sealed class Studio
    {
        public readonly Camera Cam; public readonly HDAdditionalCameraData Hd; public int W, H;
        public readonly VolumeProfile Profile; RenderTexture rt; Texture2D cpu; bool linear;
        public Color32[] Last; public string Out;
        public static string Arg(string key, string fallback = null)
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, key);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
        }
        public Studio(int w, int h)
        {
            W = w; H = h; Out = Arg("-labOut", "."); Directory.CreateDirectory(Out);
            Cam = new GameObject("Lab camera").AddComponent<Camera>(); Hd = Cam.gameObject.AddComponent<HDAdditionalCameraData>();
            Cam.enabled = false; Cam.nearClipPlane = .05f; Cam.farClipPlane = 200; Cam.fieldOfView = 40;
            Hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color; Hd.backgroundColorHDR = new Color(.012f, .019f, .029f, 1);
            Target(w, h, false);
            var v = new GameObject("Lab volume").AddComponent<Volume>(); v.isGlobal = true; v.priority = 100;
            Profile = v.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            Profile.Add<VisualEnvironment>(true).skyType.Override(0);
            Profile.Add<Fog>(true).enabled.Override(false);
            var e = Profile.Add<Exposure>(true); e.mode.Override(ExposureMode.Fixed); e.fixedExposure.Override(0);
            Profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.None);
            Profile.Add<MotionBlur>(true).intensity.Override(0);
        }
        // linear = unclamped float target for measurements, otherwise an ordinary 8-bit picture
        public void Target(int w, int h, bool linearFloat)
        {
            Cam.targetTexture = null; if (rt) { rt.Release(); Object.Destroy(rt); Object.Destroy(cpu); }
            W = w; H = h; linear = linearFloat;
            rt = linear ? new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) : new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.Create(); Cam.targetTexture = rt; cpu = new Texture2D(w, h, linear ? TextureFormat.RGBAFloat : TextureFormat.RGBA32, false, linear);
        }
        public Color[] Measure()
        {
            var prev = RenderTexture.active; RenderTexture.active = rt; cpu.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = prev; return cpu.GetPixels();
        }
        // The game's own world grading, decoded from its volume profile: ACES, bloom threshold 5, intensity 0.5, scatter 0.5.
        public void GameGrade()
        {
            Profile.TryGet(out Tonemapping t); t.mode.Override(TonemappingMode.ACES);
            if (!Profile.TryGet(out Bloom b)) b = Profile.Add<Bloom>(true);
            b.quality.levelAndOverride = (3, true); b.threshold.Override(5); b.intensity.Override(.5f); b.scatter.Override(.5f);
        }
        // The game's camera: temporal antialiasing with dynamic resolution, upscaled by STP. The factor is the game's own, 1 = 100 %, 0 = 10 %. null = plain full resolution.
        static float factor = 1;
        public void GameCamera(float? scale)
        {
            factor = scale ?? 1; DynamicResolutionHandler.SetDynamicResScaler(() => factor); Cam.allowDynamicResolution = Hd.allowDynamicResolution = scale != null;
            Hd.antialiasing = scale != null ? HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing : HDAdditionalCameraData.AntialiasingMode.None;
        }
        public (int width, bool stp) Internal() => (HDCamera.GetOrCreate(Cam).actualWidth, (bool)typeof(HDAdditionalCameraData).GetField("cameraCanRenderSTP", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(Hd));
        public void NoBloom() { if (!Profile.TryGet(out Bloom b)) b = Profile.Add<Bloom>(true); b.intensity.Override(0); }
        // Neutral studio: metal needs something to reflect. Soft boxes left, right and above over a dim room.
        public void Room(float level)
        {
            const int n = 128; var cube = new Cubemap(n, TextureFormat.RGBAHalf, true); var px = new Color[n * n];
            float Box(Vector3 d, Vector3 c, float half, float soft) { float a = Vector3.Angle(d, c); return Mathf.SmoothStep(1, 0, (a - half) / soft); }
            foreach (CubemapFace f in new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ })
            {
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = (x + .5f) / n * 2 - 1, v = 1 - (y + .5f) / n * 2;
                    var d = (f == CubemapFace.PositiveX ? new Vector3(1, v, -u) : f == CubemapFace.NegativeX ? new Vector3(-1, v, u) : f == CubemapFace.PositiveY ? new Vector3(u, 1, -v) : f == CubemapFace.NegativeY ? new Vector3(u, -1, v) : f == CubemapFace.PositiveZ ? new Vector3(u, v, 1) : new Vector3(-u, v, -1)).normalized;
                    var c = Color.Lerp(new Color(.05f, .05f, .055f), new Color(.22f, .24f, .27f), d.y * .5f + .5f);
                    c += new Color(1, .95f, .88f) * 4.5f * Box(d, new Vector3(1.1f, .9f, 1.2f), 15, 14) + new Color(.8f, .9f, 1) * 3f * Box(d, new Vector3(-1.5f, .35f, .8f), 13, 14) + Color.white * 2.2f * Box(d, new Vector3(.1f, 1, .1f), 22, 20) + new Color(.9f, .95f, 1) * 2f * Box(d, new Vector3(-.4f, .5f, -1.5f), 18, 14);
                    px[y * n + x] = c * level;
                }
                cube.SetPixels(px, f);
            }
            cube.Apply(true);
            Profile.TryGet(out VisualEnvironment e); e.skyType.Override((int)SkyType.HDRI); e.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            if (!Profile.TryGet(out HDRISky sky)) sky = Profile.Add<HDRISky>(true); sky.hdriSky.Override(cube); sky.exposure.Override(0); sky.multiplier.Override(1);
        }
        public Light Sun(Vector3 source, Color tint, float lux)
        {
            var go = new GameObject("Lab key"); var l = go.AddComponent<Light>(); l.type = LightType.Directional;
            go.AddComponent<HDAdditionalLightData>(); go.transform.rotation = Quaternion.LookRotation(-source);
            l.color = tint; l.lightUnit = LightUnit.Lux; l.intensity = lux; return l;
        }
        public void Look(Vector3 eye, Vector3 at) { Cam.transform.position = eye; Cam.transform.rotation = Quaternion.LookRotation(at - eye, Mathf.Abs(Vector3.Dot((at - eye).normalized, Vector3.up)) > .99f ? Vector3.forward : Vector3.up); }
        public IEnumerator Frames(int n) { for (int i = 0; i < n; i++) { Cam.Render(); yield return null; } }
        public Color32[] Capture(string name)
        {
            if (linear) throw new InvalidOperationException("float target"); var prev = RenderTexture.active; RenderTexture.active = rt; cpu.ReadPixels(new Rect(0, 0, W, H), 0, 0); cpu.Apply(); RenderTexture.active = prev;
            Last = cpu.GetPixels32();
            for (int i = 0; i < Last.Length; i++) Last[i].a = 255;
            if (name != null)
            {
                cpu.SetPixels32(Last); cpu.Apply();
                string f = Path.Combine(Out, name + ".png"); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllBytes(f, cpu.EncodeToPNG());
            }
            return Last;
        }
        public static int Changed(Color32[] a, Color32[] b, int w, int x0, int x1, int threshold = 8)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int x = i % w; if (x < x0 || x >= x1) continue;
                if (Math.Abs(a[i].r - b[i].r) > threshold || Math.Abs(a[i].g - b[i].g) > threshold || Math.Abs(a[i].b - b[i].b) > threshold) n++;
            }
            return n;
        }
        public static bool DrawerActive() => IGPUResidentRenderPipeline.IsGPUResidentDrawerEnabled();
        // The shared LCD animation phases of Stage V (clock, telemetry, D3 ring, G1 drill). Two pictures taken at the same phases differ only in what the test changed.
        public static (Vector4 motion, Vector4 spin) Phases() => (Shader.GetGlobalVector("_OreMonitorMotion"), Shader.GetGlobalVector("_OreMonitorSpin"));
        public static void Phases((Vector4 motion, Vector4 spin) p) { Shader.SetGlobalVector("_OreMonitorMotion", p.motion); Shader.SetGlobalVector("_OreMonitorSpin", p.spin); }
        public static void Use(RenderPipelineAsset asset)
        {
            // Same two assignments as the game's WorldGraphics.ApplyDrawerSelection().
            GraphicsSettings.defaultRenderPipeline = asset; QualitySettings.renderPipeline = asset;
        }
        static readonly PropertyInfo allow = typeof(Renderer).GetProperty("allowGPUDrivenRendering", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        public static bool Allowed(Renderer r) => (bool)allow.GetValue(r);
        public static void Allow(Renderer r, bool on) => allow.SetValue(r, on);
    }
}
