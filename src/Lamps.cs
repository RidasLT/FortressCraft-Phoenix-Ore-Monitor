using System;
using UnityEngine;

namespace Ridas.OreMonitor
{
    public enum Lamp : byte { Dark, White, Green, Yellow, Red, SteadyGreen, DimRed }

    // What the four strips do in each state, as pure functions of the seconds since that state began.
    // The display refresh, the display fade and sleep have no part in it, so none of them can disturb the lamps.
    public static class OreMonitorLamps
    {
        public static Lamp At(OreMonitorState state,double seconds)
        {
            switch(state)
            {
                case OreMonitorState.Scanning: return First(seconds,OreMonitorSettings.ScanBlink) ? Lamp.White : Lamp.Dark;
                case OreMonitorState.LowResource: return First(seconds,OreMonitorSettings.LowBlink) ? Lamp.Red : Lamp.DimRed;
                case OreMonitorState.Depleted: return First(seconds,OreMonitorSettings.DepletedBlink) ? Lamp.White : Lamp.Red;
                case OreMonitorState.Resuming: return First(seconds,OreMonitorSettings.ResumeBlink) ? Lamp.White : Lamp.SteadyGreen;
                case OreMonitorState.Active: return Lamp.Green;
                case OreMonitorState.Paused: return Lamp.Yellow;
                default: return Lamp.Dark;
            }
        }
        // Two phases of equal length, the first one leads.
        static bool First(double seconds,double phase) => seconds%(2*phase)<phase;

        // The physical lens uses the exact sRGB endpoints. The HDR source has its own gain:
        // preserve the tested breathing curve without multiplying by the lens darkness twice.
        internal static Color Lens(Lamp lamp,float brightness)
        {
            var l=OreMonitorSettings.Lamps[(int)lamp];
            return Color.Lerp(l.Dim,l.Surface,(float)((brightness-OreMonitorSettings.BreathLow)/(1-OreMonitorSettings.BreathLow)));
        }
        internal static void Output(Lamp lamp,float brightness,out Color colour,out float factor)
        {
            var l=OreMonitorSettings.Lamps[(int)lamp];
            colour=l.Surface;
            factor=OreMonitorSettings.EmissionFor(brightness)*l.Glow*OreMonitorSettings.LedEmission/10f;
        }

        // Brightness seen on the screen, 1 at the start of every cycle. Steady for the lamps that switch.
        public static float Breath(OreMonitorState state,double seconds)
        {
            double cycle=state==OreMonitorState.Active ? OreMonitorSettings.ActiveBreath : state==OreMonitorState.Paused ? OreMonitorSettings.PausedBreath : 0;
            if(cycle<=0) return 1;
            double half=(1-OreMonitorSettings.BreathLow)*.5;
            return (float)(1-half+half*Math.Cos(2*Math.PI*(seconds%cycle)/cycle));
        }
    }
}
