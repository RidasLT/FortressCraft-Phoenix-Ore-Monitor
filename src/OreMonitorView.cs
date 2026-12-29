using UnityEngine;

namespace Ridas.OreMonitor
{
    // One visible monitor: its model in the scene and its place in the sound scheduler.
    public sealed class OreMonitorView
    {
        public readonly GameObject Model;
        public readonly OreMonitorAudio.Emitter Sound;
        public OreMonitorView(GameObject model, OreMonitorAudio.Emitter sound) { Model = model; Sound = sound; }
    }
}
