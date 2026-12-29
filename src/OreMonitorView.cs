using UnityEngine;

namespace Ridas.OreMonitor
{
    // One monitor in the scene: its model, what it shows now, and its places in the sound scheduler and in the deposit surveys.
    public sealed class OreMonitorView
    {
        public readonly GameObject Model;
        public readonly MeshRenderer Display, Leds; // the information, and the four strips
        readonly MeshRenderer blank;                // the black surface that stays when the information is off
        public readonly IOreMonitorDevice Device;
        public readonly OreMonitorAudio.Emitter Sound;
        public readonly Watch Tracker;
        public OreMonitorState State { get; internal set; } // of the lamps and the sound
        public Lamp Lamp { get; internal set; }=Lamp.White;
        public Reading Shown { get; internal set; }         // on the screen
        public bool Asleep { get; internal set; }
        public ScreenMap Screen { get; internal set; }      // shared with every monitor of the same deposit, null while there is nothing to show
        internal OreMonitorState Voice=OreMonitorState.Neutral;
        internal double Since, Trust, KeepUntil; // start of the state, until when it holds without a confirmation, end of the reserve of a hidden screen
        internal double StaleSince=double.NaN;   // first frame of an unreadable moment
        internal bool Initialized;
        // Environmental light allocation belongs to the view, never to its shared deposit or screen.
        internal float EyeDistance;
        internal double CheckSupport, SupportUntil;
        internal bool HasLights, WantsLights;
        internal OreMonitorView(GameObject model,IOreMonitorDevice device,OreMonitorAudio.Emitter sound,Watch tracker)
        {
            Model=model; Device=device; Sound=sound; Tracker=tracker;
            Display=OreMonitorAssets.Part(model,"Display"); Leds=OreMonitorAssets.Part(model,"LED"); blank=OreMonitorAssets.Part(model,"DisplayOff");
        }
        internal void Show(OreMonitorAssets assets,ScreenMap screen) { assets.Show(Display,screen); blank.enabled=false; }
        // The approved hard cut-off: the renderer of the information is switched off. Casing, glass, lamps and the black surface are other renderers.
        internal void Hide(OreMonitorAssets assets) { assets.Hide(Display); blank.enabled=true; }
    }
}
