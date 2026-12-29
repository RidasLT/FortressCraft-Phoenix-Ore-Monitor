using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Lab
{
    // What the owner really looks through: 80 degrees at 4K, the game's grading, optionally the low internal resolution of DLSS Ultra Performance (STP here)
    // and the owner's own colour settings. A telephoto lens or an ungraded float target shows neither the size nor the brightness a player sees.
    public static class Natural
    {
        public const int W = 3840, H = 2160; public const float Fov = 80, Zoom = 20;
        public const float Internal35 = .22f; // Studio.GameCamera factor that gives 1152 x 648, 30 %. The lab switches only in steps of a tenth, so this is a little coarser than the owner's DLSS Ultra Performance with 1344 x 756
        // FortressCraft PhoenixCC as configured on the owner's computer (read-only): exposure +3, contrast -20, temperature 15, bloom 0.01 from 0, ACES.
        public static void OwnerGrade(Studio s, bool on)
        {
            s.GameGrade();
            if (!s.Profile.TryGet(out ColorAdjustments c)) c = s.Profile.Add<ColorAdjustments>(true); c.contrast.Override(on ? -20 : 0);
            if (!s.Profile.TryGet(out WhiteBalance w)) w = s.Profile.Add<WhiteBalance>(true); w.temperature.Override(on ? 15 : 0);
            s.Profile.TryGet(out Exposure e); e.fixedExposure.Override(0); e.compensation.Override(on ? 3 : 0);
            if (on) { s.Profile.TryGet(out Bloom b); b.threshold.Override(0); b.intensity.Override(.01f); }
        }
        // Rock wall with the monitor on ore, as in a mine.
        public static List<GameObject> Wall(GameObject model, int half = 5)
        {
            var basis = model.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial; var ore = LookTest.Rock(basis, true, 1); var rock = LookTest.Rock(basis, false, 2); var all = new List<GameObject>();
            for (int x = -half; x <= half; x++) for (int y = -half + 1; y < half; y++) all.Add(LookTest.Block(new Vector3(x, y, -.5f), Mathf.Abs(x) < 2 && Mathf.Abs(y) < 2 ? ore : rock));
            return all;
        }
        public static float Level(Color32 c) => Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        // Screen rectangle of a box on the monitor, in metres from its centre
        public static RectInt Box(Studio s, float halfX, float halfY, float z)
        {
            var a = s.Cam.WorldToScreenPoint(new Vector3(halfX, -halfY, z)); var b = s.Cam.WorldToScreenPoint(new Vector3(-halfX, halfY, z));
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x)), y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y)); return new RectInt(x0, y0, Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(a.x - b.x))), Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(a.y - b.y))));
        }
        public static float[] Levels(Color32[] px, int w, RectInt r)
        {
            var v = new float[r.width * r.height]; int n = 0;
            for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) v[n++] = Level(px[y * w + x]);
            return v;
        }
        public static void Save(Studio s, Color32[] px, RectInt r, string name, int scale = 1)
        {
            if (scale < 0) // reduced: mean of the light of n x n pixels
            {
                int n = -scale, w = r.width / n, h = r.height / n; var small = new Texture2D(w, h, TextureFormat.RGB24, false); var q = new Color[w * h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { Color c = default; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) c += ((Color)px[(r.yMin + y * n + j) * s.W + r.xMin + x * n + i]).linear; q[y * w + x] = (c / (n * n)).gamma; }
                small.SetPixels(q); small.Apply(); File.WriteAllBytes(Path.Combine(s.Out, name + ".png"), small.EncodeToPNG()); Object.Destroy(small); return;
            }
            var t = new Texture2D(r.width * scale, r.height * scale, TextureFormat.RGBA32, false); var o = new Color32[r.width * r.height * scale * scale];
            for (int y = 0; y < r.height * scale; y++) for (int x = 0; x < r.width * scale; x++) { var c = px[Mathf.Clamp(r.yMin + y / scale, 0, s.H - 1) * s.W + Mathf.Clamp(r.xMin + x / scale, 0, s.W - 1)]; c.a = 255; o[y * r.width * scale + x] = c; }
            t.SetPixels32(o); t.Apply(); File.WriteAllBytes(Path.Combine(s.Out, name + ".png"), t.EncodeToPNG()); Object.Destroy(t);
        }
        public static RectInt Around(Studio s, int w, int h) => new RectInt((s.W - w) / 2, (s.H - h) / 2, w, h);
        public static void Aim(Studio s, float d, float fov)
        {
            var at = new Vector3(0, 0, .1325f); OreMonitorAssets.SetEye(at + Vector3.forward * d); s.Look(at + Vector3.forward * d, at); s.Cam.fieldOfView = fov;
        }
    }
}
