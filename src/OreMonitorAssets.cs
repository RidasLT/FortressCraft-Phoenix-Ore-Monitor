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
        Vector3 centre;
        static readonly int Eye=Shader.PropertyToID("_OreMonitorEye");
        public static void SetEye(Vector3 eye) =>
            Shader.SetGlobalVector(Eye,new Vector4(eye.x,eye.y,eye.z,1));
        public float Distance(GameObject model,Vector3 eye) => Vector3.Distance(eye,model.transform.TransformPoint(centre));
        public void HideReadout(GameObject model) => Part(model,"Display").sharedMaterial=dark;
        ScreenMap standby;
        readonly Material[][] leds = new Material[States+1][]; // bottom, left, right, top
        Task<string> checksum;
        AssetBundle bundle,fadeBundle;
        Material fade;
        GameObject prefab;
        public bool Ready => prefab != null;

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidDataException(message);
        }
        // Reading and hashing 16 MB takes about 0.2 s. Done beside the game's start-up, it does not stall the first placement.
        public void Prepare(string path) => checksum = Task.Run(() =>
        {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        });
        public void Load(string path, string expected)
        {
            if (Ready) return;
            Require(Application.unityVersion == "6000.2.7f2" && GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset && RenderPipelineManager.currentPipeline is HDRenderPipeline, "Expected Unity 6000.2.7f2 with a running HDRP");
            Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12, OreMonitorSettings.Version + " requires Direct3D12");
            // The hash pins the exact bundle that passed the build and render tests, so its content needs no second inspection here.
            if (checksum == null) Prepare(path);
            Require(checksum.GetAwaiter().GetResult() == expected, "Unexpected bundle SHA-256");
            try
            {
                bundle = AssetBundle.LoadFromFile(path);
                Require(bundle, "Bundle did not load");
                var source = bundle.LoadAsset<GameObject>("OreMonitor");
                Require(source, "Missing model");
                template = Part(source, "Display").sharedMaterial;
                var folder=Path.GetDirectoryName(path);
                var bytes=File.ReadAllBytes(Path.Combine(folder,"oremonitor_fade"));
                using(var sha=SHA256.Create())
                    Require(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","")=="825559092B91660AE93EE7D881EC14A30B55D40D126FCCF00CAA48EE1D10A39C","Unexpected fade shader");
                fadeBundle=AssetBundle.LoadFromMemory(bytes);
                var shader=fadeBundle.LoadAsset<Shader>("ReadoutFade");
                Require(shader && shader.isSupported,"Missing numeric fade shader");
                fade=new Material(shader){name="Ore Monitor numeric fade"};
                dark=Copy(template,"Sleeping");
                dark.SetTexture("_EmissiveColorMap",Texture2D.blackTexture);
                atlas = new Atlas(folder,fade,bundle);
                standby = NewScreen();
                standby.Update(new Reading(0,Quality.Finding));
                var lamps = Part(source, "LED").sharedMaterials;
                for (int i = 0; i <= States; i++)
                {
                    string state = ((OreMonitorState)i).ToString();
                    if(i<States)
                    {
                        Clips[i] = bundle.LoadAsset<AudioClip>("Audio_" + state);
                        Require(Clips[i] && Clips[i].samples>0 && Clips[i].channels==1 &&
                            (Clips[i].loadState==AudioDataLoadState.Loaded || Clips[i].LoadAudioData()), "Missing sound " + state);
                    }
                    leds[i] = new Material[lamps.Length];
                    Color colour = i<States ? (Color)OreMonitorSettings.States[i].Led : new Color(.17f,.21f,.23f);
                    for (int n = 0; n < lamps.Length; n++)
                    {
                        leds[i][n] = Copy(lamps[n], state);
                        leds[i][n].SetColor("_BaseColor", colour * OreMonitorSettings.LedSurface);
                        leds[i][n].SetColor("_EmissiveColor", i<States ? colour.linear * OreMonitorSettings.States[i].Glow : Color.black);
                    }
                }
                var bounds = Part(source, "Display").GetComponent<MeshFilter>().sharedMesh.bounds;
                var size=bounds.size;
                centre=bounds.center;
                Shader.SetGlobalVector("_OreMonitorCentre",centre);
                Shader.SetGlobalVector(Eye,Vector4.zero);
                Shader.SetGlobalVector("_OreMonitorDistance", new Vector4(OreMonitorSettings.DisplayClearUntil, OreMonitorSettings.DisplayDarkFrom, OreMonitorSettings.DisplayFadePower, 0));
                Shader.SetGlobalVector("_OreMonitorPanel", new Vector4(OreMonitorSettings.DisplayEmission, OreMonitorSettings.DisplayBlurAtDark, size.x, size.y));
                prefab = source;
                Debug.Log("[OreMonitor] Verified bundle, model, live readout, 4 sounds. " + SystemInfo.graphicsDeviceName);
            }
            catch { Dispose(); throw; }
        }
        static MeshRenderer Part(GameObject model, string name) => model.transform.Find(name).GetComponent<MeshRenderer>();
        static Material Copy(Material source, string state) =>
            new Material(source) { name = source.name + "_" + state, hideFlags = HideFlags.DontUnloadUnusedAsset };

        public GameObject Create(Vector3 pivot, Quaternion facing)
        {
            if (!Ready) throw new InvalidOperationException("Model unavailable");
            var model = Object.Instantiate(prefab, pivot, facing);
            Show(model, OreMonitorState.Scanning);
            return model;
        }
        public ScreenMap NewScreen() => new ScreenMap(template,atlas);
        public void Show(GameObject model, OreMonitorState state, ScreenMap screen=null,bool on=true)
        {
            Part(model, "Display").sharedMaterial = (screen??standby).Material;
            int index=state==OreMonitorState.Scanning ? (int)(on ? OreMonitorState.Depleted : OreMonitorState.Neutral) : (int)state;
            Part(model, "LED").sharedMaterials = leds[index];
        }
        public void Dispose()
        {
            prefab = null;
            standby?.Dispose(); standby=null; atlas?.Dispose(); atlas=null; template=null;
            foreach (var set in leds) if (set != null) foreach (var m in set) if (m) Object.Destroy(m);
            Array.Clear(leds, 0, leds.Length); Array.Clear(Clips, 0, States);
            if(dark) Object.Destroy(dark);
            dark=null;
            if(fade) Object.Destroy(fade);
            if(fadeBundle) fadeBundle.Unload(true);
            fadeBundle=null; fade=null;
            if (bundle) bundle.Unload(true);
            bundle = null;
        }
    }
}
