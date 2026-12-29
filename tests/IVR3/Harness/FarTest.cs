using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Lab
{
    // The status LEDs are the long-range signal. HDRP's drawer hides small renderers, so this measures them at the player's real 4K view.
    public static class FarTest
    {
        public static IEnumerator Go(RenderPipelineAsset drawer, RenderPipelineAsset classic)
        {
            var s = new Studio(64, 64); Studio.Use(drawer); yield return s.Frames(3); s.NoBloom(); s.Hd.backgroundColorHDR = Color.black; s.Cam.fieldOfView = 80; s.Cam.farClipPlane = 400; s.Target(240, 2160, true); // the full 4K height, only the sides are cut off
            var bank = DeviceTest.Load(); var dist = new[] { 10f, 15, 20, 30, 45, 60, 80, 120 }; var sum = new Dictionary<string, float[]>();
            foreach (var (name, pipe, guard) in new[] { ("drawer", drawer, true), ("classic", classic, true), ("drawer without LODGroup", drawer, false) })
            {
                Studio.Use(pipe); yield return s.Frames(4); var model = bank.Create(Vector3.zero, Quaternion.identity); if (!guard) Object.Destroy(model.GetComponent<LODGroup>()); yield return s.Frames(10);
                // Only the LEDs shine beyond 35 m. Closer, the readout is switched off, so all light in the picture is LED light.
                var on = Shader.GetGlobalVector("_OreMonitorPanel"); Shader.SetGlobalVector("_OreMonitorPanel", Vector4.zero); var v = new float[dist.Length];
                for (int i = 0; i < dist.Length; i++)
                {
                    s.Look(new Vector3(0, 0, dist[i]), Vector3.zero); yield return s.Frames(4);
                    // Far away an LED strip is thinner than a pixel. Nine shifts within one pixel average out hit or miss.
                    float pixel = 2 * dist[i] * Mathf.Tan(40 * Mathf.Deg2Rad) / 2160;
                    for (int k = 0; k < 9; k++) { s.Cam.transform.position = new Vector3((k % 3 - 1) * pixel / 3, (k / 3 - 1) * pixel / 3, dist[i]); yield return s.Frames(1); v[i] += s.Measure().Sum(c => c.g > .02f ? c.g : 0) / 9; }
                }
                Shader.SetGlobalVector("_OreMonitorPanel", on); sum[name] = v; Debug.Log($"LAB FAR {name}: " + string.Join("  ", dist.Select((d, i) => $"{d}m {v[i]:F1}"))); Object.Destroy(model); yield return s.Frames(2);
            }
            // Light falls with the square of the distance. Anything much below that means the LEDs were hidden.
            bool Follows(float[] v) => Enumerable.Range(1, dist.Length - 1).All(i => v[i] > .5f * v[0] * dist[0] * dist[0] / (dist[i] * dist[i]));
            Result.Check("LEDs stay visible from 10 to 120 m with the game's GPU drawer", Follows(sum["drawer"]), "");
            Result.Check("and with the classic drawer", Follows(sum["classic"]), "");
            Result.Check("control: without the LODGroup this test does notice hidden LEDs", !Follows(sum["drawer without LODGroup"]), "");
            bank.Dispose();
        }
    }
}
