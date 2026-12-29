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
        readonly Material[] displays = new Material[States];
        readonly Material[][] leds = new Material[States][]; // bottom, left, right, top
        Task<string> checksum;
        AssetBundle bundle;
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
                var display = Part(source, "Display").sharedMaterial;
                var lamps = Part(source, "LED").sharedMaterials;
                for (int i = 0; i < States; i++)
                {
                    string state = ((OreMonitorState)i).ToString();
                    var panel = bundle.LoadAsset<Texture2D>("Panel_" + state);
                    Clips[i] = bundle.LoadAsset<AudioClip>("Audio_" + state);
                    Require(panel && Clips[i], "Missing panel or sound " + state);
                    displays[i] = Copy(display, state);
                    displays[i].SetTexture("_EmissiveColorMap", panel);
                    leds[i] = new Material[lamps.Length];
                    Color colour = OreMonitorSettings.States[i].Led;
                    for (int n = 0; n < lamps.Length; n++)
                    {
                        leds[i][n] = Copy(lamps[n], state);
                        leds[i][n].SetColor("_BaseColor", colour * OreMonitorSettings.LedSurface);
                        leds[i][n].SetColor("_EmissiveColor", colour.linear * OreMonitorSettings.States[i].Glow);
                    }
                }
                var size = Part(source, "Display").GetComponent<MeshFilter>().sharedMesh.bounds.size;
                Shader.SetGlobalVector("_OreMonitorDistance", new Vector4(OreMonitorSettings.DisplayClearUntil, OreMonitorSettings.DisplayDarkFrom, OreMonitorSettings.DisplayFadePower, 0));
                Shader.SetGlobalVector("_OreMonitorPanel", new Vector4(OreMonitorSettings.DisplayEmission, OreMonitorSettings.DisplayBlurAtDark, size.x, size.y));
                prefab = source;
                Debug.Log("[OreMonitor] Verified bundle, model, 4 displays, 4 sounds. " + SystemInfo.graphicsDeviceName);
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
            Show(model, OreMonitorState.Active);
            return model;
        }
        public void Show(GameObject model, OreMonitorState state)
        {
            Part(model, "Display").sharedMaterial = displays[(int)state];
            Part(model, "LED").sharedMaterials = leds[(int)state];
        }
        public void Dispose()
        {
            prefab = null;
            foreach (var m in displays) if (m) Object.Destroy(m);
            foreach (var set in leds) if (set != null) foreach (var m in set) if (m) Object.Destroy(m);
            Array.Clear(displays, 0, States); Array.Clear(leds, 0, States); Array.Clear(Clips, 0, States);
            if (bundle) bundle.Unload(true);
            bundle = null;
        }
    }
}
