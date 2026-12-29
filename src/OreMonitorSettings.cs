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
        public readonly Color32 Dim;
        public readonly Color Reference;  // linear emission, before the common gain
        internal readonly float Glow;
        public Color Emission => Reference * OreMonitorSettings.LedEmission;
        // toneBlue: linear blue added to the HDR emission only, never to the material colour. The game's ACES curve turns strong pure red orange.
        internal OreMonitorLampSettings(uint bright, uint dim, float glow, float toneBlue=0)
        {
            static Color32 Hex(uint rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            Surface=Hex(bright); Dim=Hex(dim); Glow=glow;
            Reference=new Color(Linear(Surface.r),Linear(Surface.g),Linear(Surface.b))*glow+new Color(0,0,toneBlue,0);
        }
        // The sRGB curve without the engine, so the settings can be read outside Unity too.
        static float Linear(byte value) { double v=value/255.0; return (float)(v<=.04045 ? v/12.92 : Math.Pow((v+.055)/1.055,2.4)); }
    }

    // Every value meant for later tuning. Only the plugin has to be rebuilt after a change, not the asset bundle.
    public static class OreMonitorSettings
    {
        public const string Version = "0.5.0";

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
            new OreMonitorLampSettings(0x171717,0x171717,0f), // SCANNING off
            new OreMonitorLampSettings(0xFAFEFF,0x171717,2f),
            new OreMonitorLampSettings(0x37FF00,0x051700,1.28f),
            new OreMonitorLampSettings(0xFFD700,0x1C1800,1.48f),
            // Red keeps the HDR emission the owner tested live in 0.4.0-dev.5, (1.375, 0, 0.069): the lens is exactly #FF0000, the trace of blue holds the hue red under ACES.
            new OreMonitorLampSettings(0xFF0000,0x1C0000,1.375f,.069f),
            new OreMonitorLampSettings(0x37FF00,0x051700,1.28f), // independent steady green
            new OreMonitorLampSettings(0x1C0000,0x1C0000,1.375f), // LOW RESOURCE dim phase, still emitting; too faint for ACES to shift, so pure red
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

        // LED animations in seconds. SCANNING white/off, LOW RESOURCE red/dim red, DEPLETED white/red.
        public const double ScanBlink = 1;
        public const double LowBlink = .6;
        public const double DepletedBlink = .25;
        public const double ResumeBlink = .25;    // RESUMING white/green
        // ACTIVE green and PAUSED yellow breathe: length of a whole cycle, and the lowest brightness seen on the screen.
        public const double ActiveBreath = 3;
        public const double PausedBreath = 5;
        public const double BreathLow = .4;

        // LCD icons approved for Stage V (docs/design/references/README_ASTRA.md). D3: the ring turns clockwise once in this many seconds.
        // G1: the 16 frames of the drill sheet, 60 ms each, 960 ms a cycle, exactly as the supplied GIF and SVG.
        public const double RingRevolution = 6;
        public const double DrillFrameTime = .06;
        public const int DrillFrames = 16;

        // SCANNING and RESUMING play the ACTIVE loop, so it runs on without a restart when ACTIVE follows.
        public static OreMonitorState SoundFor(OreMonitorState state) => state==OreMonitorState.Scanning || state==OreMonitorState.Resuming ? OreMonitorState.Active : state;
        // A state the machines have shown, as opposed to SCANNING and to an unreadable deposit.
        public static bool Known(OreMonitorState state) => state<=OreMonitorState.Depleted || state==OreMonitorState.Resuming;
        public static OreMonitorStateSettings Of(OreMonitorState state) => States[(int)SoundFor(state)];
    }
}
