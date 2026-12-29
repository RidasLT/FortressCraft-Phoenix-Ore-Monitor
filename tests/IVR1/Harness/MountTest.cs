using System;
using System.Collections;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Lab
{
    // The six faces of one ore block, placed by the plugin's own rules, judged by what the GPU draws and where the model ends up.
    public static class MountTest
    {
        static readonly (int face, string name, Vector3 normal)[] Faces =
        {
            (1, "top", new Vector3(0, 1, 0)), (2, "bottom", new Vector3(0, -1, 0)), (4, "front", new Vector3(0, 0, 1)),
            (8, "back", new Vector3(0, 0, -1)), (16, "right", new Vector3(1, 0, 0)), (32, "left", new Vector3(-1, 0, 0))
        };
        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(600, 600); yield return s.Frames(3); s.NoBloom(); s.Hd.backgroundColorHDR = Color.black;
            var bank = DeviceTest.Load(); var model = bank.Create(Vector3.zero, Quaternion.identity); using var panel=bank.NewScreen(); var data=FieldTest.Sample(0); panel.Update(data); bank.Show(model,data.State,panel); var body = model.transform.Find("Body").GetComponent<MeshRenderer>();
            var ore = new Vector3(3, 5, 7); // lower corner of the ore cell, everything else follows from it

            // What a correct monitor shows from straight ahead: only its own light, no lamps, no surroundings
            void Ahead(Vector3 middle, Vector3 normal, Vector3 up) { s.Cam.fieldOfView = 24; s.Cam.transform.SetPositionAndRotation(middle + normal * 2.4f, Quaternion.LookRotation(-normal, up)); }
            Ahead(Vector3.zero, Vector3.forward, Vector3.up); yield return s.Frames(30); var expected = s.Capture("glow_reference"); int lit = expected.Count(c => c.g > 60);

            float worstPicture = 0, worstPlane = 0, worstInside = 0; int cases = 0;
            foreach (var (face, name, normal) in Faces) for (int yaw = 0; yaw < 4; yaw++)
            {
                byte flags = OreMonitorPlacement.Flags(face, yaw); var air = ore + normal; var n = OreMonitorPlacement.Normal(flags);
                model.transform.SetPositionAndRotation(OreMonitorPlacement.Pivot(air, n), OreMonitorPlacement.Rotation(n, flags >> 6));
                var plane = ore + Vector3.one * .5f + normal * .5f; var b = body.bounds; foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) b.Encapsulate(r.bounds);
                // Behind the plate or into a neighbour's cell, in metres. Zero gap: the lowest point lies on the ore face.
                float low = Vector3.Dot(b.center - plane, normal) - Mathf.Abs(Vector3.Dot(b.extents, normal)); worstPlane = Mathf.Max(worstPlane, Mathf.Abs(low));
                var over = Vector3.Max(Vector3.Max(air - b.min, b.max - (air + Vector3.one)), Vector3.zero); worstInside = Mathf.Max(worstInside, Mathf.Max(over.x, over.y, over.z));
                var up = Vector3.ProjectOnPlane(model.transform.up, normal); Ahead(plane, normal, up); yield return s.Frames(6); var seen = s.Capture(null);
                float miss = Enumerable.Range(0, seen.Length).Count(i => Mathf.Abs(seen[i].g - expected[i].g) > 40) / (float)lit; worstPicture = Mathf.Max(worstPicture, miss); cases++;
                if (face > 2 && yaw == 0 && Vector3.Dot(model.transform.up, Vector3.up) < .999f) worstPicture = 9; // text upright on every wall
            }
            Result.Check("all 24 poses show the same readable, unmirrored display from in front", cases == 24 && lit > 5000 && worstPicture < .02f, $"{lit} lit pixels, worst pose differs in {worstPicture:P2}");
            Result.Check("the rear plate lies exactly on the ore face", worstPlane < 1e-4f, $"largest gap or overlap {worstPlane * 1000:F3} mm");
            Result.Check("the monitor stays inside its own one metre cell", worstInside < 1e-4f, $"largest overhang {worstInside * 1000:F3} mm");
            var size = body.bounds.size; Debug.Log($"LAB MOUNT device {size:F3} m on a 1 m face");

            // A player who looks at the top or bottom face from any side gets the text the right way up
            float tilt = 0;
            foreach (int face in new[] { 1, 2 }) for (int a = 0; a < 360; a += 15)
            {
                var n = OreMonitorPlacement.Normal(face); var eye = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, -1.6f) + n * 1.3f; s.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(-eye));
                var m = OreMonitorPlacement.Rotation(n, OreMonitorPlacement.Yaw(n, s.Cam.transform.up)); var top = s.Cam.transform.InverseTransformDirection(m * Vector3.up); tilt = Mathf.Max(tilt, Mathf.Abs(Mathf.Atan2(top.x, top.y)) * Mathf.Rad2Deg);
            }
            Result.Check("on top and bottom faces the text turns towards the player", tilt <= 60, $"seen from 48 directions, at most {tilt:F0} degrees off upright"); // 45 degrees on the face, a little more in perspective

            // Pictures: one ore block with a monitor on every face, and each face as a player would look at it
            s.Target(1400, 1050, false); s.Hd.backgroundColorHDR = new Color(.012f, .019f, .029f, 1); s.Hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing; s.GameGrade(); s.Room(1); s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), 2.2f);
            var basis = body.sharedMaterial; var oreLook = LookTest.Rock(basis, true, 1); var stone = LookTest.Rock(basis, false, 2); var centre = ore + Vector3.one * .5f; LookTest.Block(centre, oreLook); model.SetActive(false);
            GameObject Put(int face, Vector3 eye) { var n = OreMonitorPlacement.Normal(face); s.Look(eye, centre); var m=bank.Create(OreMonitorPlacement.Pivot(ore+n,n), OreMonitorPlacement.Rotation(n, OreMonitorPlacement.Yaw(n,s.Cam.transform.up))); bank.Show(m,data.State,panel); return m; }
            IEnumerator Shot(string name, Vector3 eye, Vector3 at, float fov) { s.Cam.fieldOfView = fov; s.Look(eye, at); yield return s.Frames(14); s.Capture(name); }
            var views = Faces.Select(f => (f.face, f.name, eye: centre + (f.normal.y != 0 ? f.normal * 2.1f + new Vector3(.75f, 0, 1.6f) : f.normal * 2.5f + Vector3.Cross(Vector3.up, f.normal) * 1.1f + Vector3.up * .55f))).ToArray();
            var all = views.Select(v => Put(v.face, v.eye)).ToArray(); yield return s.Frames(40);
            yield return Shot("six_a", centre + new Vector3(2.3f, 1.7f, 2.7f), centre, 34); yield return Shot("six_b", centre + new Vector3(-2.3f, -1.7f, -2.7f), centre, 34);
            foreach (var m in all) m.SetActive(false);
            for (int i = 0; i < 6; i++) { all[i].SetActive(true); yield return Shot("face_" + views[i].name, views[i].eye, centre + Faces[i].normal * .5f, 30); all[i].SetActive(false); }
            // Along the ore face: contact without gap or overlap
            all[2].SetActive(true); yield return Shot("contact_edge", centre + new Vector3(1.5f, .12f, .56f), centre + new Vector3(.3f, 0, .53f), 22);
            bank.Dispose();
        }
    }
}
