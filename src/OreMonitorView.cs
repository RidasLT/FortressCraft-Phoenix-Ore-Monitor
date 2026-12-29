using UnityEngine;

namespace Ridas.OreMonitor
{
    // One visible monitor: its model in the scene and its place in the sound scheduler.
    public sealed class OreMonitorView
    {
        public readonly GameObject Model;
        public readonly OreMonitorAudio.Emitter Sound;
        internal readonly OreMonitorEntity Entity;
        internal readonly Watch Tracker;
        internal ScreenMap Applied;
        internal OreMonitorState State=OreMonitorState.Scanning;
        internal bool Light=true,Sleeping;
        internal double Started=Time.unscaledTimeAsDouble;
        internal double HoldUntil;
        internal Reading LastData;
        internal bool Initialized;
        internal OreMonitorView(GameObject model, OreMonitorAudio.Emitter sound, OreMonitorEntity entity, Watch tracker)
        { Model=model; Sound=sound; Entity=entity; Tracker=tracker; }
    }
}
