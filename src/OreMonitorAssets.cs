using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Ridas.OreMonitor
{
    // Main thread only. The plugin owns one bundle, the instances borrow its immutable resources.
    internal sealed class OreMonitorAssets : IDisposable
    {
        public const string FileName = "oremonitor_assets";
        public const string PrefabPath = "assets/prefabs/oremonitor.prefab";
        AssetBundle bundle;
        GameObject prefab;
        public bool Ready => prefab != null;
        public GameObject Create(Vector3 pivot, Quaternion facing)
        {
            if (!Ready) throw new InvalidOperationException("Model unavailable");
            return Object.Instantiate(prefab, pivot, facing);
        }
        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidDataException(message);
        }
        public void Load(string path, string expected)
        {
            if (Ready) return;
            Require(RenderPipelineManager.currentPipeline is HDRenderPipeline, "HDRP has not initialized");
            Require(Application.unityVersion == "6000.2.7f2" && GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset, "Expected 6000.2.7f2 HDRP");
            Require(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D12, "dev.4 requires Direct3D12");
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
                Require(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "") == expected, "Unexpected bundle SHA-256");
            try
            {
                bundle = AssetBundle.LoadFromFile(path);
                Require(bundle && bundle.Contains(PrefabPath), "Missing bundle or prefab");
                var source = bundle.LoadAsset<GameObject>(PrefabPath);
                Require(source, "Could not load prefab");
                var parts = source.GetComponentsInChildren<MeshRenderer>(true);
                Require(parts.Length == 13 && parts.Select(x => x.sharedMaterial).Distinct().Count() == 7, "Invalid model");
                long indices = 0;
                foreach (var r in parts)
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var m = r.sharedMaterial;
                    string slot = r.name == "DisplayGlass" ? "Glass" : r.name == "DisplaySurface" ? "Display" :
                        r.name.StartsWith("Indicator_", StringComparison.Ordinal) ? r.name.Replace("Indicator_", "LED_") : "Armour";
                    Require(r.enabled && mesh && mesh.subMeshCount == 1 && r.sharedMaterials.Length == 1 && m && m.name == "Mat_OreMonitor_" + slot, r.name);
                    indices += mesh.GetIndexCount(0);
                    #if UNITY_EDITOR
                    Debug.Log("[OreMonitor] " + r.name + " " + m.shader.name + " supported=" + m.shader.isSupported + " forward=" + m.FindPass("Forward") + " passes=" + m.passCount + " keywords=" + string.Join(",", m.shaderKeywords));
                    #endif
                    Require(m.shader && m.shader.name == "HDRP/Lit" && m.shader.isSupported && m.FindPass("Forward") >= 0, "HDRP/Lit " + r.name);
                    if (slot == "Armour")
                    {
                        Map(m, "_BaseColorMap", "OM_BaseColor");
                        Map(m, "_MaskMap", "OM_HDRP_Mask");
                        Map(m, "_NormalMap", "OM_NormalGL");
                        Require(m.IsKeywordEnabled("_MASKMAP") && m.IsKeywordEnabled("_NORMALMAP"), "PBR features");
                    }
                    else if (slot == "Glass")
                        Require(m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") && m.renderQueue == 3000 && Mathf.Abs(m.GetColor("_BaseColor").a - .055f) < .001f, "Glass alpha");
                    else
                    {
                        Require(m.GetColor("_EmissiveColor").maxColorComponent > 0, "Emission");
                        if (slot == "Display") Map(m, "_EmissiveColorMap", "Panel_Green", 2880, 1760);
                    }
                }
                Require(indices == 23398 * 3, "Invalid triangle count");
                prefab = source;
                Debug.Log("[OreMonitor] Verified HDRP/Lit, 13 parts, 23398 triangles, 7 materials, PBR + DEMO. " + SystemInfo.graphicsDeviceName);
            }
            catch { Dispose(); throw; }
        }
        static void Map(Material m, string key, string name, int w = 2048, int h = 2048)
        {
            var t = m.GetTexture(key);
            Require(t && t.name == name && t.width == w && t.height == h, "Texture " + name);
        }
        public void Dispose()
        {
            prefab = null;
            if (bundle) bundle.Unload(true);
            bundle = null;
        }
    }
}


