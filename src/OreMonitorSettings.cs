using UnityEngine;

namespace Ridas.OreMonitor
{
    public enum OreMonitorState : byte { Active, Paused, LowResource, Depleted, Neutral, Scanning }

    public sealed class OreMonitorStateSettings
    {
        public readonly string Label;
        public readonly Color32 Led;    // colour meant to reach the screen
        public readonly float Glow;     // LED emission. More than about 1.5 washes green to lime and red to orange in the game's ACES grading
        public readonly float Range;    // metres, silent at and beyond this distance
        public readonly float Interval; // seconds from one start to the next, 0 = continuous loop
        public readonly float Volume;   // 0 to 1, multiplied by the game's master volume
        public OreMonitorStateSettings(string label, Color32 led, float glow, float range, float interval, float volume)
        {
            Label = label; Led = led; Glow = glow; Range = range; Interval = interval; Volume = volume;
        }
    }

    // Every value meant for later tuning. Only the plugin has to be rebuilt after a change, not the asset bundle.
    public static class OreMonitorSettings
    {
        public const string Version = "0.4.0-dev.2";

        public static readonly OreMonitorStateSettings[] States = // in OreMonitorState order
        {
            new OreMonitorStateSettings("ACTIVE",       new Color32( 57, 255,  20, 255), 1.28f, 5f,  0f, .08f),
            new OreMonitorStateSettings("PAUSED",       new Color32(253, 194,  10, 255), 1.48f,20f, 30f, .20f),
            new OreMonitorStateSettings("LOW RESOURCE", new Color32(253,  30,  28, 255), 1.4f, 20f, 15f, .25f),
            new OreMonitorStateSettings("DEPLETED",     new Color32(228, 237, 251, 255), 2.0f, 20f,  5f, .30f),
        };

        // Display readout, distances in metres from the camera. Only the readout changes, never the casing or the LEDs.
        public const float DisplayClearUntil = 10f;
        public const float DisplayDarkFrom = 40f;
        public const float DisplayFadePower = 1.4f;   // 1 = smooth step, more = dims earlier
        public const float DisplayBlurAtDark = .1f;   // blur width in metres on the panel at DisplayDarkFrom, grows slowly at first (about 6 mm at 20 m, 36 mm at 30 m)
        public const float DisplayEmission = 1.5f;

        // Sound. The nearest monitors win, the rest stay silent.
        public const int MaxLoops = 3;
        public const int MaxSignals = 4;
        public const float SoundFullUntil = .5f;      // metres, then a straight fade to zero at Range
        public const float LoopFade = .2f;            // seconds, when a loop comes into or out of range

        // Brightness of the unlit LED surface. Sunlight or a headlamp reflecting off a brighter one would wash the state colour out.
        public const float LedSurface = .2f;

        public static bool ScanLight(double seconds) => seconds>=0 && seconds%2.0<1;
        public static OreMonitorState SoundFor(OreMonitorState state) => state==OreMonitorState.Scanning ? OreMonitorState.Active : state;
        public static OreMonitorStateSettings Of(OreMonitorState state) => States[(int)SoundFor(state)];
    }
}
