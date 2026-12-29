using System;
using System.Collections.Generic;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lab
{
    // Shorthand for older tests that set one monitor by hand. Whatever concerns the behaviour of the mod runs the real scene below.
    static class Rig
    {
        public static void Show(this OreMonitorAssets bank, GameObject model, OreMonitorState state, ScreenMap screen = null)
        {
            bank.Show(OreMonitorAssets.Part(model, "Display"), screen); OreMonitorAssets.Part(model, "DisplayOff").enabled = false; bank.Light(OreMonitorAssets.Part(model, "LED"), OreMonitorLamps.At(state, 0));
        }
        public static void HideReadout(this OreMonitorAssets bank, GameObject model) { bank.Hide(OreMonitorAssets.Part(model, "Display")); OreMonitorAssets.Part(model, "DisplayOff").enabled = true; }
    }

    // Ore deposits with machines that cut on their own 30 s timers. All of them take their ore from the first cube, the others only have to be read. The signal behaves like NativeMiners: a running machine
    // proves itself only at the second look at its timer, and not after a pause of more than 7 s.
    sealed class Pit : IVoxels, IMiningSignals
    {
        public sealed class Vein
        {
            public const int Rest = 10; // units in each of the other cubes
            public Cell At; public ushort Kind; public int Start, Cubes = 1; public double Seen = double.NegativeInfinity; public Func<double, int> Extra = _ => 0; public bool Hidden; public double Unproven; // until then the machine is there, but its timer tells nothing yet
            public readonly List<(double phase, int units, double from, double to)> Machines = new List<(double, int, double, double)>();
            // Plain loops: PerfTest counts the managed objects of a frame, and none of them may come from here.
            public int Left(double t)
            {
                int left = Start - Extra(t); foreach (var m in Machines) { double end = Math.Min(t, m.to) - m.from - m.phase; if (end >= 0) left -= m.units * (1 + (int)(end / 30)); }
                return (Cubes - 1) * Rest + Math.Max(0, left);
            }
            public bool Runs(double t) { foreach (var m in Machines) if (t >= m.from && t < m.to) return true; return false; }
            public Vein Machine(double phase, int units, double from = 0, double to = double.PositiveInfinity) { Machines.Add((phase, units, from, to)); return this; }
        }
        readonly Dictionary<long, Vein> veins = new Dictionary<long, Vein>(); public double Now; public int Reads; // by X, a deposit is one cube thick
        public Vein Add(ushort kind, int amount, int cubes = 1) { var v = new Vein { At = new Cell(4611686017890517007 + 40L * veins.Count, 21, -7), Kind = kind, Start = amount, Cubes = cubes }; veins.Add(v.At.X, v); return v; }
        public void Stop(double at) { foreach (var v in veins.Values) for (int i = 0; i < v.Machines.Count; i++) { var m = v.Machines[i]; v.Machines[i] = (m.phase, m.units, m.from, Math.Min(m.to, at)); } }
        public bool Read(Cell p, out ushort cube, out ushort units)
        {
            Reads++; cube = 1; units = 0; if (!veins.TryGetValue(p.X, out var v)) return true; long y = p.Y - v.At.Y, z = p.Z - v.At.Z; if (y < 0 || y > 63 || z < 0 || y + 64 * z >= v.Cubes) return true;
            int left = y + z > 0 ? Vein.Rest : v.Left(Now) - (v.Cubes - 1) * Vein.Rest; if (left > 0) { cube = v.Kind; units = (ushort)left; } return !v.Hidden;
        }
        public WorkSignal Probe(Footprint map, ushort kind, double now)
        {
            foreach (var v in veins.Values)
            {
                if (v.Kind != kind || !map.Contains(v.At)) continue;
                double before = v.Seen; v.Seen = now; if (now < v.Unproven) return WorkSignal.Waiting; if (!v.Runs(now)) return WorkSignal.Stopped; double age = now - before; return age > 0 && age <= 7 ? WorkSignal.Advancing : WorkSignal.Waiting;
            }
            return WorkSignal.Stopped;
        }
    }
    sealed class Stand : IOreMonitorDevice
    {
        public Startup Boot { get; } public Cell Support { get; } public Record Checkpoint { get; private set; } public int Published, Changes;
        public Stand(Cell support, bool placed, Record saved) { Support = support; Boot = new Startup(placed); Checkpoint = saved ?? new Record(); }
        public void Publish(Watch source, Reading shown, bool textChanged) { Checkpoint = source.Saved; Published++; if (textChanged) Changes++; }
    }
    // The mod's own scene, assets and sound scheduler. Only the ore, the machines and the clock are simulated.
    sealed class Stage : IDisposable
    {
        public readonly OreMonitorAssets Bank; public readonly OreMonitorAudio Sound; public readonly OreMonitorScene Scene; public readonly Pit Pit = new Pit(); readonly GameObject host;
        public double Clock = 100; public Vector3? Eye = Vector3.forward; public bool Live = true;
        public Stage(Action<AudioSource> route = null) { Bank = DeviceTest.Load(); host = new GameObject("Lab mod"); Sound = new OreMonitorAudio(Bank.Clips, host.transform, route ?? (a => a.mute = true)); Scene = new OreMonitorScene(Bank, Sound); }
        public OreMonitorView Place(Pit.Vein vein, Vector3 at, bool placed = true, Record saved = null) => Scene.Add(new Stand(vein.At, placed, saved), at, Quaternion.identity, Clock);
        public void Step(double dt = 1 / 60.0) { Clock += dt; Pit.Now = Clock; Scene.Update(Pit, Live, Eye, Clock, Clock, (float)dt); }
        public void Skip(double seconds, double dt = 1 / 60.0) { for (double end = Clock + seconds - 1e-6; Clock < end;) Step(dt); }
        // To the brightest moment of a breathing lamp, so pictures from different distances can be compared
        public void Peak(OreMonitorView v, Lamp lamp)
        {
            int id = Shader.PropertyToID("_EmissiveColor"); float top = OreMonitorSettings.Lamps[(int)lamp].Emission.maxColorComponent * .995f; for (int i = 0; i < 400 && v.Leds.sharedMaterials[0].GetColor(id).maxColorComponent < top; i++) Step();
        }
        public void Dispose() { Scene.Dispose(); Sound.Dispose(); Bank.Dispose(); Object.Destroy(host); }
    }
}
