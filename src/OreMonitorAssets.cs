using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Ridas.OreMonitor
{
    // Main thread only. One bundle and one set of state materials, shared by every monitor in the world.
    public sealed class OreMonitorAssets : IDisposable
    {
        public const string FileName = "oremonitor_assets";
        static readonly int States = OreMonitorSettings.States.Length;
        public readonly AudioClip[] Clips = new AudioClip[States];
        Atlas atlas;
        Material template,dark;
        Texture2D lensReflectance;
        Vector3 centre;
        static readonly int Eye=Shader.PropertyToID("_OreMonitorEye"), Emissive=Shader.PropertyToID("_EmissiveColor"),
            RingMap=Shader.PropertyToID("_OreMonitorRing"), DrillMap=Shader.PropertyToID("_OreMonitorDrill");
        public static void SetEye(Vector3 eye) =>
            Shader.SetGlobalVector(Eye,new Vector4(eye.x,eye.y,eye.z,1));
        public float Distance(GameObject model,Vector3 eye) => Vector3.Distance(eye,model.transform.TransformPoint(centre));
        ScreenMap standby;
        readonly Material[][] lamps = new Material[OreMonitorSettings.Lamps.Length][]; // by Lamp, each for the bottom, left, right and top strip
        readonly float[] lit = new float[OreMonitorSettings.Lamps.Length];
        Task<string> checksum;
        Task<(byte[] bytes, string sum)> lcd;
        const string LcdSum="ED8798A2F073090E63E2C6CD1D1C565AEFDA4E2CDDCA86F3E7730B995D7342CA";
        AssetBundle bundle,fadeBundle;
        Material fade;
        GameObject prefab;
        public bool Ready => prefab != null;

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidDataException(message);
        }
        // Reading and hashing 16 MB takes about 0.2 s. Done beside the game's start-up, it does not stall the first placement.
        // The 1.9 MB LCD bundle (D3 ring, G1 drill) costs 23 ms of hashing: in parallel, so it adds nothing. Exactly those verified bytes are loaded later.
        public void Prepare(string path)
        {
            checksum = Task.Run(() =>
            {
                using (var stream = File.OpenRead(path))
                using (var sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            });
            string file = Path.Combine(Path.GetDirectoryName(path), "oremonitor_fade");
            lcd = Task.Run(() =>
            {
                var bytes = File.ReadAllBytes(file);
                using (var sha = SHA256.Create())
                    return (bytes, BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", ""));
            });
        }
        public void Load(string path, string expected)
        {
            if (Ready) return;
            Require(Application.unityVersion == "6000.2.7f2" && GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset && RenderPipelineManager.currentPipeline is HDRenderPipeline, "Expected Unity 6000.2.7f2 with a running HDRP");
            Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12, OreMonitorSettings.Version + " requires Direct3D12");
            // The hash pins the exact bundle that passed the build and render tests, so its content needs no second inspection here.
            if (checksum == null || lcd == null) Prepare(path);
            var (bundleSum, lcdTask) = (checksum, lcd);
            checksum = null; lcd = null; // do not keep the LCD bytes once loaded
            Require(bundleSum.GetAwaiter().GetResult() == expected, "Unexpected bundle SHA-256");
            try
            {
                bundle = AssetBundle.LoadFromFile(path);
                Require(bundle, "Bundle did not load");
                var source = bundle.LoadAsset<GameObject>("OreMonitor");
                Require(source, "Missing model");
                var folder=Path.GetDirectoryName(path);
                var verified=lcdTask.GetAwaiter().GetResult();
                Require(verified.sum==LcdSum,"Unexpected fade shader");
                fadeBundle=AssetBundle.LoadFromMemory(verified.bytes);
                ScreenMap.Motion(0);
                template=fadeBundle.LoadAsset<Material>("PanelV");
                Require(template && template.shader.isSupported,"Missing LCD panel shader");
                // The owner's approved D3 ring and G1 drill sheet, unchanged pixels, one shared copy each for every screen.
                var ring=fadeBundle.LoadAsset<Texture2D>("D3Ring");
                var drill=fadeBundle.LoadAsset<Texture2D>("G1Drill");
                Require(ring && ring.width==512 && ring.height==512 && drill && drill.width==512 && drill.height==768,"Missing D3 ring or G1 drill");
                Shader.SetGlobalTexture(RingMap,ring);
                Shader.SetGlobalTexture(DrillMap,drill);
                var shader=fadeBundle.LoadAsset<Shader>("ReadoutFade");
                Require(shader && shader.isSupported,"Missing numeric fade shader");
                fade=new Material(shader){name="Ore Monitor numeric fade"};
                dark=Copy(template,"Sleeping");
                dark.SetTexture("_EmissiveColorMap",Texture2D.blackTexture);
                atlas = new Atlas(folder,fade,bundle);
                standby = NewScreen();
                standby.Update(new Reading(0,Quality.Finding));
                for (int i = 0; i < States; i++)
                {
                    string state = ((OreMonitorState)i).ToString();
                    Clips[i] = bundle.LoadAsset<AudioClip>("Audio_" + state);
                    Require(Clips[i] && Clips[i].samples>0 && Clips[i].channels==1 &&
                        (Clips[i].loadState==AudioDataLoadState.Loaded || Clips[i].LoadAudioData()), "Missing sound " + state);
                }
                loop = PingPong(Clips[(int)OreMonitorState.Active]);
                if (loop) Clips[(int)OreMonitorState.Active] = loop;
                // Preserve the accepted dark lens reflectance under sun/headlamp independently
                // of the exact sRGB pigment. One shared neutral linear map, no emission boost.
                lensReflectance=new Texture2D(1,1,TextureFormat.RGBA32,false,true) {
                    name="Ore Monitor lens reflectance",hideFlags=HideFlags.DontUnloadUnusedAsset };
                lensReflectance.SetPixel(0,0,new Color(.032f,.032f,.032f,1));
                lensReflectance.Apply(false,true);
                var strips = Part(source, "LED").sharedMaterials;
                for (int i = 0; i < lamps.Length; i++)
                {
                    lamps[i] = new Material[strips.Length]; lit[i] = 1;
                    var set = OreMonitorSettings.Lamps[i];
                    for (int n = 0; n < strips.Length; n++)
                    {
                        lamps[i][n] = Copy(strips[n], ((Lamp)i).ToString());
                        lamps[i][n].SetColor("_BaseColor", set.Surface);
                        lamps[i][n].SetTexture("_BaseColorMap",lensReflectance);
                        lamps[i][n].SetColor(Emissive, set.Emission);
                        // OFF: no emission colour and no emission map either, so nothing can light the strip but the world around it.
                        if ((Lamp)i == Lamp.Dark) { lamps[i][n].SetColor(Emissive, Color.black); lamps[i][n].SetTexture("_EmissiveColorMap", Texture2D.blackTexture); }
                    }
                }
                var bounds = Part(source, "Display").GetComponent<MeshFilter>().sharedMesh.bounds;
                var size=bounds.size;
                centre=bounds.center;
                Shader.SetGlobalVector("_OreMonitorCentre",centre);
                Shader.SetGlobalVector(Eye,Vector4.zero);
                Shader.SetGlobalVector("_OreMonitorDistance", new Vector4(OreMonitorSettings.DisplayClearUntil, OreMonitorSettings.DisplayDarkFrom, OreMonitorSettings.DisplayFadePower, OreMonitorSettings.DisplayBlurPower));
                Shader.SetGlobalVector("_OreMonitorPanel", new Vector4(OreMonitorSettings.DisplayEmission, OreMonitorSettings.DisplayBlurAtDark, size.x, size.y));
                prefab = source;
                var active = Clips[(int)OreMonitorState.Active];
                Debug.Log(FormattableString.Invariant($"[OreMonitor] Verified bundle, model, live readout, 4 sounds, ACTIVE loop {active.name} {active.length:F2} s. ") + SystemInfo.graphicsDeviceName);
            }
            catch { Dispose(); throw; }
        }
        AudioClip loop;
        // ACTIVE plays forward, then backward, then forward again. Both ends of the recording meet themselves, so the loop has no seam.
        // Built once from the decoded clip of the bundle, which stays unchanged: samples 0 .. n-1, then n-2 .. 1, and again from 0.
        static AudioClip PingPong(AudioClip forward)
        {
            int n = forward.samples;
            var source = new float[n];
            if (n < 3 || forward.channels != 1 || !forward.GetData(source, 0))
            {
                Debug.LogWarning("[OreMonitor] ACTIVE ping-pong loop unavailable, the forward loop stays");
                return null;
            }
            var both = new float[2 * n - 2];
            Array.Copy(source, both, n);
            for (int i = 1; i < n - 1; i++) both[n - 1 + i] = source[n - 1 - i];
            var clip = AudioClip.Create(forward.name + "_PingPong", both.Length, 1, forward.frequency, false);
            if (!clip.SetData(both, 0)) { Object.Destroy(clip); Debug.LogWarning("[OreMonitor] ACTIVE ping-pong loop unavailable, the forward loop stays"); return null; }
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
            forward.UnloadAudioData(); // its samples now live in the loop
            return clip;
        }
        public static MeshRenderer Part(GameObject model, string name) => model.transform.Find(name).GetComponent<MeshRenderer>();
        static Material Copy(Material source, string state) =>
            new Material(source) { name = source.name + "_" + state, hideFlags = HideFlags.DontUnloadUnusedAsset };

        public GameObject Create(Vector3 pivot, Quaternion facing)
        {
            if (!Ready) throw new InvalidOperationException("Model unavailable");
            var model = Object.Instantiate(prefab, pivot, facing);
            Show(Part(model, "Display"), null);
            Light(Part(model, "LED"), Lamp.White);
            return model;
        }
        public ScreenMap NewScreen() => new ScreenMap(template,atlas);
        // Without a screen of its own a monitor shows the empty SCANNING page.
        public void Show(MeshRenderer display, ScreenMap screen)
        {
            display.sharedMaterial = (screen??standby).Material;
            display.enabled = true;
        }
        // From DisplayDarkFrom on. The renderer that carries the information is off, not merely dimmed. Its material holds no information either.
        public void Hide(MeshRenderer display)
        {
            display.enabled = false;
            display.sharedMaterial = dark;
        }
        public void Light(MeshRenderer leds, Lamp lamp) => leds.sharedMaterials = lamps[(int)lamp];
        // brightness as seen on the screen, 0 to 1. Changes the one shared set of this lamp, so every monitor that uses it follows.
        public void Breathe(Lamp lamp, float brightness)
        {
            if (lit[(int)lamp] == brightness) return;
            lit[(int)lamp] = brightness;
            var emission = OreMonitorSettings.Lamps[(int)lamp].Emission * OreMonitorSettings.EmissionFor(brightness);
            var lens=OreMonitorLamps.Lens(lamp,brightness);
            foreach (var strip in lamps[(int)lamp])
            {
                strip.SetColor(Emissive, emission);
                strip.SetColor(Base,lens);
            }
        }
        static readonly int Base=Shader.PropertyToID("_BaseColor");
        public void Dispose()
        {
            prefab = null;
            standby?.Dispose(); standby=null; atlas?.Dispose(); atlas=null; template=null;
            foreach (var set in lamps) if (set != null) foreach (var m in set) if (m) Object.Destroy(m);
            Array.Clear(lamps, 0, lamps.Length); Array.Clear(Clips, 0, States);
            if (loop) Object.Destroy(loop);
            loop = null;
            if(lensReflectance) Object.Destroy(lensReflectance);
            lensReflectance=null;
            if(dark) Object.Destroy(dark);
            dark=null;
            if(fade) Object.Destroy(fade);
            // The bundle owns both icon textures. No global may point at them afterwards.
            Shader.SetGlobalTexture(RingMap,null);
            Shader.SetGlobalTexture(DrillMap,null);
            if(fadeBundle) fadeBundle.Unload(true);
            fadeBundle=null; fade=null;
            if (bundle) bundle.Unload(true);
            bundle = null;
        }
    }
}
