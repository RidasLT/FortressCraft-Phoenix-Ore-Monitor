using System.Collections;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lab
{
    // Raw pictures for the inventory icon: the shipped model, green state, on black and on white. scripts/R2/icons.py cuts out and scales them.
    public static class IconTest
    {
        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(64, 64); yield return s.Frames(3); s.GameGrade(); s.NoBloom(); s.Room(1.9f); s.Sun(new Vector3(-1.2f, 1.5f, 2), new Color(1, .95f, .88f), 4); s.Sun(new Vector3(1.6f, .4f, 1.2f), new Color(.8f, .9f, 1), 1.5f);
            var bank = DeviceTest.Load(); bank.Create(Vector3.zero, Quaternion.identity); s.Target(4096, 4096, false); yield return s.Frames(40);
            foreach (var (name, side, height) in new[] { ("Inventory", 36f, 14f), ("Menu", -19f, 9f) })
            {
                float t = side * Mathf.Deg2Rad; var eye = new Vector3(-Mathf.Sin(t), Mathf.Tan(height * Mathf.Deg2Rad), Mathf.Cos(t)) * 3.2f; s.Cam.fieldOfView = 22; s.Look(eye, new Vector3(0, 0, .081f));
                foreach (var (tag, c) in new[] { ("black", Color.black), ("white", Color.white) }) { s.Hd.backgroundColorHDR = c; yield return s.Frames(10); s.Capture($"{name}_{tag}"); }
            }
            bank.Dispose();
        }
    }
}
