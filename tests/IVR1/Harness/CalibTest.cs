using System.Collections;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lab
{
    // What the game's ACES grading makes of LED and display emission. Prints the colour that reaches the screen.
    public static class CalibTest
    {
        static string hex;
        static IEnumerator Read(Studio s, Vector3 at)
        {
            yield return s.Frames(4); var p = s.Cam.WorldToScreenPoint(at); var c = s.Capture(null)[Mathf.RoundToInt(p.y) * s.W + Mathf.RoundToInt(p.x)];
            Color.RGBToHSV(c, out float h, out float sat, out _); hex = $"{c.r:D3},{c.g:D3},{c.b:D3} h{h * 360:F0} s{sat:F2}";
        }
        public static IEnumerator Go(RenderPipelineAsset drawer)
        {
            Studio.Use(drawer); var s = new Studio(800, 600); yield return s.Frames(3); s.GameGrade();
            var bank = DeviceTest.Load(); var model = bank.Create(Vector3.zero, Quaternion.identity); var led = model.transform.Find("LED").GetComponent<MeshRenderer>();
            var lamp = new Vector3(0, .3225f, .16f); s.Cam.fieldOfView = 24; s.Look(new Vector3(0, .1f, 1.8f), new Vector3(0, .1f, .13f)); yield return s.Frames(10);
            foreach (bool bright in new[] { false, true })
            {
                if (bright) { s.Room(1); s.Sun(new Vector3(1.2f, 1.5f, 2), new Color(1, .95f, .88f), 2.2f); yield return s.Frames(40); }
                foreach (var state in LookTest.States)
                {
                    bank.Show(model, state); yield return Read(s, lamp); var c = s.Last[Mathf.RoundToInt(s.Cam.WorldToScreenPoint(lamp).y) * s.W + s.W / 2]; Color.RGBToHSV(c, out float h, out float sat, out float v);
                    Color.RGBToHSV((Color)OreMonitorSettings.Of(state).Led, out float wantHue, out float wantSat, out _); float off = Mathf.Abs(Mathf.DeltaAngle(h * 360, wantHue * 360));
                    Result.Check($"LED {state} keeps its colour {(bright ? "in bright light" : "in the dark")}", wantSat < .2f ? sat < .08f && v > .85f : off <= 12 && sat >= .7f && v > .75f, $"screen {hex}, wanted hue {wantHue * 360:F0}");
                }
            }
            if (Studio.Arg("-labSweep") == null) { bank.Dispose(); yield break; }
            IEnumerator Sweep(string name, Color c)
            {
                var mats = led.sharedMaterials.Select(m => new Material(m)).ToArray(); led.sharedMaterials = mats; string line = $"LAB LED {name}";
                foreach (float k in new[] { .5f, .75f, 1, 1.5f, 2, 3, 5 }) { foreach (var m in mats) { m.SetColor("_BaseColor", Color.black); m.SetColor("_EmissiveColor", c * k); } yield return Read(s, lamp); line += $" | x{k} {hex}"; }
                Debug.Log(line);
            }
            foreach (var state in LookTest.States) { bank.Show(model, state); Color c = OreMonitorSettings.Of(state).Led; yield return Sweep($"{state} wanted {(Color32)c}", c.linear); }
            foreach (var (name, c) in new[] { ("pure green", new Color(0, 1, 0)), ("pure red", new Color(1, 0, 0)), ("yellow .5", new Color(1, .5f, 0)), ("yellow .7", new Color(1, .7f, 0)), ("grey", new Color(1, 1, 1)) }) yield return Sweep(name, c);
            var bar = new Vector3(.299f, -.025f, .1325f);
            foreach (var state in LookTest.States.Take(3))
            {
                bank.Show(model, state); string line = $"LAB BAR {state}";
                foreach (float k in new[] { .8f, 1, 1.25f, 1.5f, 2, 3 }) { Shader.SetGlobalVector("_OreMonitorPanel", new Vector4(k, OreMonitorSettings.DisplayBlurAtDark, .72f, .44f)); yield return Read(s, bar); var white = s.Last.OrderByDescending(c => Mathf.Min(c.r, Mathf.Min(c.g, c.b))).Skip(state == OreMonitorState.Depleted ? 3000 : 60).First(); line += $" | x{k} {hex} white {white.r},{white.g},{white.b}"; }
                Debug.Log(line);
            }
            bank.Dispose();
        }
    }
}
