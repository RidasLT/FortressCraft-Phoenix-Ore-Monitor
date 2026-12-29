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
    // Distance effect of the shipped shader and settings. A telephoto view keeps the panel equally large at every distance, so only the effect changes.
    public static class FadeTest
    {
        internal const int W = 1152, H = 768;
        internal static float bright, sharp, led, casing; internal static Color[] px;
        static float Lum(Color c) => c.r * .2126f + c.g * .7152f + c.b * .0722f;
        internal static IEnumerator At(Studio s, float d, int frames = 3)
        {
            OreMonitorAssets.SetEye(new Vector3(0,0,.1325f+d));
            s.Look(new Vector3(0, 0, .1325f + d), new Vector3(0, 0, .1325f)); s.Cam.fieldOfView = 2 * Mathf.Atan(.42f / d) * Mathf.Rad2Deg; yield return s.Frames(frames); px = s.Measure();
            // The panel is .72 x .44 m, the picture 1.26 x .84 m. Inner part only, clear of the frame.
            int x0 = (int)(W * (.5f - .33f / 1.26f)), x1 = W - x0, y0 = (int)(H * (.5f - .19f / .84f)), y1 = H - y0; double sum = 0, grad = 0, sq = 0;
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { float a = Lum(px[y * W + x]), gx = Lum(px[y * W + x + 1]) - a, gy = Lum(px[(y + 1) * W + x]) - a; sum += a; sq += a * a; grad += gx * gx + gy * gy; }
            bright = (float)(sum / ((x1 - x0) * (y1 - y0))); sharp = sq > 0 ? (float)(grad / sq) : 0;
            led = Lum(px[(int)(H * (.5f + .3225f / .84f)) * W + W / 2]); double c = 0; int n = 0;
            for (int y = 0; y < H; y++) for (int x = (int)(W * .165f); x < W * .185f; x++) { c += Lum(px[y * W + x]); n++; }
            casing = (float)(c / n);
        }
        internal static bool Panel(int i) { float x = (i % W + .5f) / W - .5f, y = (i / W + .5f) / H - .5f; return Mathf.Abs(x) < .33f / 1.26f && Mathf.Abs(y) < .19f / .84f; }
        // Largest difference on the panel and on everything else, with its place
        internal static (float panel, float rest, string where) Diff(Color[] a, Color[] b)
        {
            float p = 0, r = 0; int at = 0; for (int i = 0; i < a.Length; i++) { float d = Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Abs(a[i].g - b[i].g), Mathf.Abs(a[i].b - b[i].b)); if (Panel(i)) p = Mathf.Max(p, d); else if (d > r) { r = d; at = i; } }
            return (p, r, $"{((at % W + .5f) / W - .5f) * 1.26f:F3},{((at / W + .5f) / H - .5f) * .84f:F3}");
        }
        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(64, 64); yield return s.Frames(3); s.NoBloom(); s.Room(.35f); s.Cam.farClipPlane = 400; s.Target(W, H, true);
            var bank = DeviceTest.Load(); var model = bank.Create(Vector3.zero, Quaternion.identity); using var panel=bank.NewScreen(); var sample=FieldTest.Sample(0); panel.Update(sample); bank.Show(model,sample.State,panel); yield return s.Frames(40);
            // Zero reference: the same scene with the readout switched off
            var on = Shader.GetGlobalVector("_OreMonitorPanel"); Shader.SetGlobalVector("_OreMonitorPanel", new Vector4(0, on.y, on.z, on.w)); yield return At(s, 40); float dark = bright; Shader.SetGlobalVector("_OreMonitorPanel", on);
            if(Studio.Arg("-sweep")=="yes")
            {
                foreach(var pair in new[]{(1.5f,.1f),(1.5f,.095f),(1.5f,.105f),(1.5f,.09f),(1.4f,.1f),(1.32f,.1f),(1.25f,.1f)})
                {
                    Shader.SetGlobalVector("_OreMonitorPanel",new Vector4(on.x,pair.Item2,on.z,on.w));
                    Shader.SetGlobalVector("_OreMonitorDistance",new Vector4(10,40,pair.Item1,0));
                    yield return At(s,10); float b0=bright-dark,last=1,peak=0,where=0;
                    for(int j=1;j<=94;j++)
                    {
                        float d=10+j*.25f; yield return At(s,d); float b=(bright-dark)/b0;
                        if(last-b>peak){peak=last-b;where=d;}
                        last=b;
                    }
                    Debug.Log($"LAB SWEEP power={pair.Item1} blur={pair.Item2} max={peak:P4} at {where}");
                }
                bank.Dispose(); yield break;
            }
            var row = new Dictionary<float, (float b, float s, float led, float casing)>(); var dist = Enumerable.Range(0, 185).Select(i => 4 + i * .25f).ToArray();
            foreach (float d in dist) { yield return At(s, d); row[d] = (bright - dark, sharp, led, casing); }
            float full = row[5].b, crisp = row[5].s; float B(float d) => row[d].b / full; float S(float d) => row[d].s / crisp;
            Debug.Log("LAB FADE brightness " + string.Join("  ", new[] { 5f, 8, 10, 12, 15, 18, 20, 25, 30, 35, 38, 40, 45, 50 }.Select(d => $"{d}m {B(d):P1}")));
            Debug.Log("LAB FADE sharpness " + string.Join("  ", new[] { 5f, 8, 10, 12, 15, 18, 20, 25, 30, 35, 38 }.Select(d => $"{d}m {S(d):P1}")));
            Result.Check("0-10 m: full brightness and sharpness", dist.Where(d => d <= 10).All(d => Mathf.Abs(B(d) - 1) < .01f && Mathf.Abs(S(d) - 1) < .06f), $"10 m: {B(10):P1}, {S(10):P1}");
            Result.Check("about 20 m: mildly blurred, less bright", B(20) > .45f && B(20) < .8f && S(20) > .1f && S(20) < .8f, $"brightness {B(20):P0}, edge sharpness {S(20):P0}");
            Result.Check("about 30 m: strongly blurred and faint", B(30) > .04f && B(30) < .25f && S(30) < S(20) * .5f, $"brightness {B(30):P0}, edge sharpness {S(30):P0}");
            yield return At(s, 40); var lit = (Color[])px.Clone(); Shader.SetGlobalVector("_OreMonitorPanel", new Vector4(0, on.y, on.z, on.w)); yield return At(s, 40); var off = Diff(lit, px); Shader.SetGlobalVector("_OreMonitorPanel", on); float worst = off.panel; Debug.Log($"LAB FADE 40 m against switched off: panel {off.panel:E1}, rest {off.rest:E1} at {off.where}");
            Result.Check("40 m and beyond: no display emission at all", worst < 1e-4f && dist.Where(d => d >= 40).All(d => Mathf.Abs(B(d)) < 1e-3f), $"largest pixel difference to a switched-off panel {worst:E1}");
            float step = 0, rise = 0; for (int i = 1; i < dist.Length; i++) { step = Mathf.Max(step, Mathf.Abs(B(dist[i]) - B(dist[i - 1]))); if (dist[i] > 10.25f) rise = Mathf.Max(rise, B(dist[i]) - B(dist[i - 1])); }
            Result.Check("no visible step anywhere between 4 and 50 m", step < .015f && rise < .002f, $"largest change within 25 cm {step:P2}, largest rise {rise:P2}");
            Result.Check("LED and casing ignore the distance", dist.All(d => Mathf.Abs(row[d].led / row[5].led - 1) < .01f && Mathf.Abs(row[d].casing / row[5].casing - 1) < .06f), $"LED {dist.Max(d => Mathf.Abs(row[d].led / row[5].led - 1)):P2}, casing {dist.Max(d => Mathf.Abs(row[d].casing / row[5].casing - 1)):P2} at most");
            // Less than one brightness step of an 8-bit screen counts as identical. Standing still: identical frames. Coming back: the same picture as before leaving.
            float flicker = 0; yield return At(s, 25); var first = (Color[])px.Clone(); for (int f = 0; f < 10; f++) { yield return s.Frames(1); var now = Diff(s.Measure(), first); flicker = Mathf.Max(flicker, now.panel); if (f == 9) Debug.Log($"LAB FADE frame to frame: panel {now.panel:E1}, rest {now.rest:E1} at {now.where}"); }
            yield return At(s, 45); yield return At(s, 25); float back = Diff(px, first).panel;
            Result.Check("no flicker, and approaching restores the same picture", flicker < 1 / 255f && back < 1 / 255f, $"frame to frame {flicker:E1}, after leaving and returning {back:E1}");

            // Pictures: what the player sees at 4K, with the game's normal 80 degree view and with its own 20 degree zoom
            s.Target(3840, 2160, false); s.GameGrade(); s.GameCamera(1); s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), 1f);
            var basis = model.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial; var ore = LookTest.Rock(basis, true, 1); var rock = LookTest.Rock(basis, false, 2);
            for (int x = -3; x <= 3; x++) for (int y = -2; y <= 2; y++) LookTest.Block(new Vector3(x, y, -.5f), x == 0 && y == 0 ? ore : rock);
            foreach (float d in new[] { 5f, 10, 20, 30, 40 }) foreach (float fov in new[] { 80f, 20f })
            {
                OreMonitorAssets.SetEye(new Vector3(0,0,d)); s.Look(new Vector3(0, 0, d), Vector3.zero); s.Cam.fieldOfView = fov; yield return s.Frames(32); s.Capture($"d{d:00}_fov{fov:00}");
            }
            foreach (float d in new[] { 5f, 10, 20, 30, 40 }) { OreMonitorAssets.SetEye(new Vector3(0,0,d)); s.Look(new Vector3(0, 0, d), Vector3.zero); s.Cam.fieldOfView = 2 * Mathf.Atan(.5f / d) * Mathf.Rad2Deg; yield return s.Frames(32); s.Capture($"d{d:00}_panel"); }
            bank.Dispose();
        }
    }
}
