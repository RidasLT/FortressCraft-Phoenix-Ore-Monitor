using System;
using UnityEngine;

namespace Ridas.OreMonitor
{
    // Resuming is last, so that the index of every older state and of its settings stays as it was.
    public enum OreMonitorState : byte { Active, Paused, LowResource, Depleted, Neutral, Scanning, Resuming }

    public sealed class OreMonitorStateSettings
    {
        public readonly string Label;
        public readonly Color32 Led;    // status colour on the display
        public readonly float Range;    // metres, silent at and beyond this distance
        public readonly float Interval; // seconds from one start to the next, 0 = continuous loop
        public readonly float Volume;   // 0 to 1, multiplied by the game's master volume
        public OreMonitorStateSettings(string label, Color32 led, float range, float interval, float volume)
        {
            Label = label; Led = led; Range = range; Interval = interval; Volume = volume;
        }
    }
    public sealed class OreMonitorLampSettings
    {
        public readonly Color32 Surface;  // the plastic, lit by the world
        public readonly Color Reference;  // linear emission, the value used until 0.4.0-dev.3
        public Color Emission => Reference * OreMonitorSettings.LedEmission;
        public OreMonitorLampSettings(Color32 surface, Color reference) { Surface = surface; Reference = reference; }
        public OreMonitorLampSettings(Color32 colour, float glow) : this(colour, new Color(Linear(colour.r), Linear(colour.g), Linear(colour.b)) * glow) { }
        // The sRGB curve without the engine, so the settings can be read outside Unity too.
        static float Linear(byte value) { double v=value/255.0; return (float)(v<=.04045 ? v/12.92 : Math.Pow((v+.055)/1.055,2.4)); }
    }

    // Every value meant for later tuning. Only the plugin has to be rebuilt after a change, not the asset bundle.
    public static class OreMonitorSettings
    {
        public const string Version = "0.4.0-dev.5";

        // The owner's setting: every source at 100 %.
        public static readonly OreMonitorStateSettings[] States = // in OreMonitorState order
        {
            new OreMonitorStateSettings("ACTIVE",       new Color32( 57, 255,  20, 255),  5f,  0f, 1f),
            new OreMonitorStateSettings("PAUSED",       new Color32(253, 194,  10, 255), 20f, 30f, 1f),
            new OreMonitorStateSettings("LOW RESOURCE", new Color32(253,  30,  28, 255), 20f, 15f, 1f),
            new OreMonitorStateSettings("DEPLETED",     new Color32(228, 237, 251, 255), 20f,  5f, 1f),
        };

        // LED strips. The owner's test setting multiplies the reference emission once, for every lamp and in linear light. It is reached on the centre
        // line of a lens. The map in the bundle lets it fall to a fifth on the rim, because flat light this strong would turn pale over the whole strip.
        public const float LedEmission = 5f;
        public static readonly OreMonitorLampSettings[] Lamps = // in Lamp order
        {
            new OreMonitorLampSettings(new Color32( 43,  54,  59, 255), 0f),
            new OreMonitorLampSettings(new Color32(228, 237, 251, 255), 2.0f),
            new OreMonitorLampSettings(new Color32( 57, 255,  20, 255), 1.28f),
            new OreMonitorLampSettings(new Color32(253, 194,  10, 255), 1.48f),
            // The same red as before without its trace of green, which five times as strong turns into orange. A little blue keeps the hue.
            new OreMonitorLampSettings(new Color32(253,  30,  28, 255), new Color(1.375f, 0f, .069f)),
            // RESUMING: the same green, but a set of its own that never breathes. ACTIVE monitors change the emission of theirs.
            new OreMonitorLampSettings(new Color32( 57, 255,  20, 255), 1.28f),
        };
        // Share of the emission that sends this share of a strip's full light (0 to 1) to the player's eye. The tone curve of the game compresses bright light:
        // at 40 % emission a strip would still give 68 % of its light and look almost steady.
        const float ToneCurve = .5f;
        public static float EmissionFor(float brightness) => brightness * ToneCurve / (1 + ToneCurve - brightness);

        // Display readout, distances in metres from the camera. Only the readout changes, never the casing or the LEDs.
        public const float DisplayClearUntil = 10f;
        public const float DisplayDarkFrom = 35f;      // the readout is switched off here and the deposit is no longer read
        public const float DisplayFadePower = 2f;     // undoes the tone curve of the game, so the brightness on the screen falls in a nearly straight line
        public const float DisplayBlurAtDark = .24f;  // blur width in metres on the panel at DisplayDarkFrom
        public const float DisplayBlurPower = 1.35f;  // how it grows: 3 cm at 15 m, 7 cm at 20 m, 18 cm at 30 m
        public const float DisplayEmission = 1.5f;

        // Sound. The nearest monitors win, the rest stay silent.
        public const int MaxLoops = 3;
        public const int MaxSignals = 4;
        public const float SoundFullUntil = .5f;      // metres, then a straight fade to zero at Range
        public const float LoopFade = .2f;            // seconds, when a loop comes into or out of range
        // Seconds between the alarms of different monitors. The same sound started four times in one instant is four times as loud and clips.
        public const float SignalGap = .35f;

        // LED animations in seconds. SCANNING white/off, LOW RESOURCE red/off, DEPLETED white/red: length of each of the two phases.
        public const double ScanBlink = 1;
        public const double LowBlink = .6;
        public const double DepletedBlink = .25;
        public const double ResumeBlink = .25;    // RESUMING white/green
        // ACTIVE green and PAUSED yellow breathe: length of a whole cycle, and the lowest brightness seen on the screen.
        public const double ActiveBreath = 3;
        public const double PausedBreath = 5;
        public const double BreathLow = .4;

        // Brightness of the unlit LED surface. Sunlight or a headlamp reflecting off a brighter one would wash the state colour out.
        public const float LedSurface = .2f;

        // SCANNING and RESUMING play the ACTIVE loop, so it runs on without a restart when ACTIVE follows.
        public static OreMonitorState SoundFor(OreMonitorState state) => state==OreMonitorState.Scanning || state==OreMonitorState.Resuming ? OreMonitorState.Active : state;
        // A state the machines have shown, as opposed to SCANNING and to an unreadable deposit.
        public static bool Known(OreMonitorState state) => state<=OreMonitorState.Depleted || state==OreMonitorState.Resuming;
        public static OreMonitorStateSettings Of(OreMonitorState state) => States[(int)SoundFor(state)];
    }
}
