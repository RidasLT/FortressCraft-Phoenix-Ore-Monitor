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
    // The approved look: the model of this bundle and the one of 0.4.0-dev.3 under the same camera, light, readout and dark lamps, compared pixel by pixel.
    // -labOther <bundle of dev.3>
    public static class SameTest
    {
        static readonly (string name, Vector3 eye, float fov)[] Views = { ("front", new Vector3(0, 0, 1.9f), 34), ("left", new Vector3(1.5f, .5f, 1.5f), 32), ("right", new Vector3(-1.6f, -.2f, 1.2f), 32), ("above", new Vector3(.2f, 1.7f, 1.1f), 32), ("below", new Vector3(-.3f, -1.5f, 1.3f), 32), ("edge", new Vector3(1.9f, .1f, .25f), 30), ("close", new Vector3(.28f, -.12f, .55f), 40) };
        public static IEnumerator Go(RenderPipelineAsset drawer, RenderPipelineAsset classic)
        {
            var s = new Studio(1600, 1200); Studio.Use(drawer); yield return s.Frames(4); s.NoBloom(); s.Room(1); s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), 2.2f); s.Hd.antialiasing = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.None;
            string now = Studio.Arg("-labBundle"), then = Studio.Arg("-labOther"); var pictures = new Dictionary<string, Color32[]>(); Texture readout = null; int icons = 0; var parts = new Dictionary<string, string>();
            foreach (var (tag, path) in new[] { ("dev4", now), ("dev3", then), ("again", now), ("old", then) }) // each bundle twice: how much do two loads of the same bundle differ?
            {
                OreMonitorAssets bank = null; AssetBundle bundle; if (tag == "dev4") { bank = DeviceTest.Load(); bundle = AssetBundle.GetAllLoadedAssetBundles().Single(b => b.Contains("Icon_Tin")); } else bundle = AssetBundle.LoadFromFile(path);
                if (tag == "dev4") { var map = bank.NewScreen(); map.Update(new Reading(88, Quality.Complete, 18200, 24000, 42)); yield return s.Frames(2); var src = (RenderTexture)map.Material.GetTexture("_EmissiveColorMap"); var copy = new RenderTexture(src.descriptor); copy.Create(); for (int m = 0; m < src.mipmapCount; m++) Graphics.CopyTexture(src, 0, m, copy, 0, m); copy.filterMode = src.filterMode; copy.anisoLevel = src.anisoLevel; copy.wrapMode = src.wrapMode; readout = copy; }
                var model = Object.Instantiate(bundle.LoadAsset<GameObject>("OreMonitor"), Vector3.zero, Quaternion.identity); var display = OreMonitorAssets.Part(model, "Display"); display.material.SetTexture("_EmissiveColorMap", readout); var leds = OreMonitorAssets.Part(model, "LED"); var dark = leds.sharedMaterials.Select(m => { var d = new Material(m); d.SetColor("_EmissiveColor", Color.black); d.SetColor("_BaseColor", new Color(.03f, .04f, .045f)); return d; }).ToArray(); leds.sharedMaterials = dark;
                foreach (var pipe in new[] { drawer, classic })
                {
                    Studio.Use(pipe); yield return s.Frames(8);
                    foreach (var v in Views) { s.Look(v.eye, new Vector3(0, 0, .08f)); s.Cam.fieldOfView = v.fov; OreMonitorAssets.SetEye(v.eye); yield return s.Frames(6); pictures[tag + (pipe == drawer ? " drawer " : " classic ") + v.name] = (Color32[])s.Capture(pipe == drawer ? $"{v.name}_{tag}" : null).Clone(); }
                }
                if (tag == "again" || tag == "old") { Object.Destroy(model); yield return s.Frames(3); bundle.Unload(true); yield return s.Frames(3); continue; }
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>().Where(r => r.name != "DisplayOff")) { var m = r.GetComponent<MeshFilter>().sharedMesh; string look = $"{m.vertexCount} vertices, {m.bounds.size:F4}, " + string.Join("/", r.sharedMaterials.Select(x => x.shader.name + ":" + (x.HasProperty("_BaseColorMap") && x.GetTexture("_BaseColorMap") ? x.GetTexture("_BaseColorMap").name : "-"))); if (tag == "dev4") parts[r.name] = look; else Result.Check($"part {r.name}: same size, vertices, shader and texture", parts[r.name] == look, look); }
                if (tag == "dev4") foreach (var id in FieldTest.Ids.Take(11)) { var k = "Icon_" + OreCatalog.Icon(id); parts[k] = DeviceTest.Hash(bundle.LoadAsset<TextAsset>(k).bytes); } else foreach (var id in FieldTest.Ids.Take(11)) { var k = "Icon_" + OreCatalog.Icon(id); if (parts[k] == DeviceTest.Hash(bundle.LoadAsset<TextAsset>(k).bytes)) icons++; }
                Object.Destroy(model); yield return s.Frames(3); if (bank != null) bank.Dispose(); else bundle.Unload(true); yield return s.Frames(3);
            }
            Result.Check("all eleven ore icons are byte for byte those of dev.3", icons == 11, $"{icons}");
            foreach (string mode in new[] { "drawer", "classic" }) foreach (var v in Views)
            {
                (int n, int any, int most, int ink) Compare(string one, string two)
                {
                    var a = pictures[$"{one} {mode} {v.name}"]; var b = pictures[$"{two} {mode} {v.name}"]; int n = 0, any = 0, most = 0, ink = 0; for (int i = 0; i < a.Length; i++) { int d = Math.Max(Math.Abs(a[i].r - b[i].r), Math.Max(Math.Abs(a[i].g - b[i].g), Math.Abs(a[i].b - b[i].b))); most = Math.Max(most, d); if (d > 0) any++; if (d > 2) n++; if (a[i].r + a[i].g + a[i].b > 30) ink++; } return (n, any, most, ink);
                }
                var c = Compare("dev4", "dev3"); var self = Compare("dev4", "again"); var old = Compare("dev3", "old"); var late = Compare("again", "old");
                Debug.Log($"LAB SAME {mode} {v.name}: dev.4 against dev.3 {c.n} pixels (any {c.any}, most {c.most}), second loads {late.n} ({late.any}, {late.most}). Two loads of dev.4 {self.n} ({self.any}, {self.most}), two loads of dev.3 {old.n} ({old.any}, {old.most})");
                // The very first model of a session differs from every later one by rounding, whichever bundle it comes from. So the second loads are compared.
                Result.Check($"{mode} {v.name}: same picture as dev.3", late.n <= 2 && late.ink > 100000, $"{late.n} of {late.ink} pixels differ");
            }
        }
    }
}
