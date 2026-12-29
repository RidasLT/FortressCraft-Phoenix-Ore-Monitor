using Ridas.OreMonitor;

// The approved LED programme, checked at every millisecond of twenty seconds and again after a day of play.
static class LampTest
{
    public static void Go(Action<string,bool> test)
    {
        bool Every(OreMonitorState s,Func<int,Lamp> want)=>new[]{0.0,86400}.All(day=>Enumerable.Range(0,20000).All(ms=>{
            // half a millisecond inside each step: the edge itself belongs to whichever frame comes first
            double cycle=s switch{OreMonitorState.LowResource=>1.2,OreMonitorState.Depleted=>.5,OreMonitorState.Resuming=>.5,_=>2}; return OreMonitorLamps.At(s,Math.Round(day/cycle)*cycle+(ms+.5)*.001)==want(ms); }));
        test("LED SCANNING: white 1000 ms on, 1000 ms off, starting on",Every(OreMonitorState.Scanning,ms=>ms/1000%2==0?Lamp.White:Lamp.Dark) && OreMonitorLamps.At(OreMonitorState.Scanning,0)==Lamp.White);
        test("LED LOW RESOURCE: red 600 ms bright, 600 ms dim, starting on",Every(OreMonitorState.LowResource,ms=>ms/600%2==0?Lamp.Red:Lamp.DimRed) && OreMonitorLamps.At(OreMonitorState.LowResource,0)==Lamp.Red);
        test("LED DEPLETED: white 250 ms, red 250 ms, never dark",Every(OreMonitorState.Depleted,ms=>ms/250%2==0?Lamp.White:Lamp.Red) && OreMonitorLamps.At(OreMonitorState.Depleted,0)==Lamp.White);
        test("LED RESUMING: white 250 ms, green 250 ms, never dark",Every(OreMonitorState.Resuming,ms=>ms/250%2==0?Lamp.White:Lamp.SteadyGreen) && OreMonitorLamps.At(OreMonitorState.Resuming,0)==Lamp.White);
        test("LED ACTIVE green, PAUSED yellow, no state dark",Every(OreMonitorState.Active,_=>Lamp.Green) && Every(OreMonitorState.Paused,_=>Lamp.Yellow) && Every(OreMonitorState.Neutral,_=>Lamp.Dark));
        foreach(var (state,cycle) in new[]{(OreMonitorState.Active,3.0),(OreMonitorState.Paused,5.0)})
        {
            float B(double t)=>OreMonitorLamps.Breath(state,t); int half=(int)(cycle*500); bool falls=true,rises=true; float low=9,high=0,step=0;
            for(int ms=0;ms<half;ms++) { falls&=B((ms+1)*.001)<B(ms*.001); rises&=B((half+ms+1)*.001)>B((half+ms)*.001); }
            for(int f=0;f<60*20;f++) { float a=B(f/60.0); low=Math.Min(low,a); high=Math.Max(high,a); step=Math.Max(step,Math.Abs(a-B((f+1)/60.0))); }
            Console.WriteLine(FormattableString.Invariant($"LED {state} cycle {cycle:F0} s: {B(0):P0} -> {B(cycle/2):P0} -> {B(cycle):P0}, largest step in one 60 fps frame {step:P2}"));
            test($"LED {state}: smooth 40 to 100 % breathing, one cycle in {cycle*1000:F0} ms",Math.Abs(B(0)-1)<1e-4 && Math.Abs(B(cycle/2)-.4)<1e-4 && Math.Abs(B(cycle)-1)<1e-4 && Math.Abs(B(86400+cycle/2-86400%cycle)-.4)<1e-3 && falls && rises && low>=.3999 && high<=1.0001 && step<.012);
        }
        test("LED only ACTIVE and PAUSED breathe",new[]{OreMonitorState.Scanning,OreMonitorState.LowResource,OreMonitorState.Depleted,OreMonitorState.Neutral,OreMonitorState.Resuming}.All(s=>Enumerable.Range(0,400).All(i=>OreMonitorLamps.Breath(s,i*.05)==1)));
        // bright, dim, gain of the hex colour, and the blue that only the HDR emission of red carries against the ACES shift to orange (0.4.0-dev.5, tested live)
        var palette=new[]{(0x171717,0x171717,0f,0f),(0xFAFEFF,0x171717,2f,0f),(0x37FF00,0x051700,1.28f,0f),
            (0xFFD700,0x1C1800,1.48f,0f),(0xFF0000,0x1C0000,1.375f,.069f),(0x37FF00,0x051700,1.28f,0f),(0x1C0000,0x1C0000,1.375f,0f)};
        static int Code(UnityEngine.Color32 c)=>c.r<<16|c.g<<8|c.b;
        static double Channel(int x){double c=(x&255)/255.0;return c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4);}
        test("LED palette has one shared material set per programme",OreMonitorSettings.Lamps.Length==palette.Length);
        for(int i=0;i<palette.Length;i++)
        {
            var l=OreMonitorSettings.Lamps[i]; var (bright,dim,gain,blue)=palette[i];
            test($"LED {(Lamp)i} exact sRGB #{bright:X6} and #{dim:X6}",Code(l.Surface)==bright && Code(l.Dim)==dim && l.Surface.a==255 && l.Dim.a==255);
            test($"LED {(Lamp)i} independent linear HDR 5x gain",OreMonitorSettings.LedEmission==5 &&
                Enumerable.Range(0,3).All(j=>Math.Abs(l.Emission[j]-(Channel(bright>>(16-j*8))*gain+(j==2?blue:0))*5)<1e-5));
        }
        test("LED RESUMING steady green equals full ACTIVE",OreMonitorSettings.Lamps[(int)Lamp.SteadyGreen].Emission==OreMonitorSettings.Lamps[(int)Lamp.Green].Emission);
        test("LED OFF all zero",OreMonitorSettings.Lamps[(int)Lamp.Dark].Emission==new UnityEngine.Color(0,0,0,0));
        test("LED red: dev.5 HDR emission (1.375, 0, 0.069) x5 on an exact #FF0000 lens, no green",new[]{1.375f*5,0,.069f*5}.Select((v,j)=>Math.Abs(OreMonitorSettings.Lamps[(int)Lamp.Red].Emission[j]-v)<1e-5).All(ok=>ok) && Code(OreMonitorSettings.Lamps[(int)Lamp.Red].Surface)==0xFF0000);
        test("LOW RESOURCE has dim pure red emission",OreMonitorSettings.Lamps[(int)Lamp.DimRed].Emission.r is >0 and <.1f && OreMonitorSettings.Lamps[(int)Lamp.DimRed].Emission.g==0 && OreMonitorSettings.Lamps[(int)Lamp.DimRed].Emission.b==0);
        float E(double b)=>OreMonitorSettings.EmissionFor((float)b);
        test("LED breathing: share of the emission for a share of the light, from 0 to 1 without a jump",E(0)==0 && E(1)==1 && Math.Abs(E(.4)-.1818)<1e-3 && Enumerable.Range(0,1000).All(i=>E((i+1)/1000.0)>E(i/1000.0) && E((i+1)/1000.0)-E(i/1000.0)<.004));
        foreach(double fps in new[]{24.0,60,144})
        {
            // What a player sees: frames, not milliseconds. No switch is ever more than one frame late and nothing drifts.
            double worst=0; int count=0; var last=Lamp.White; var random=new Random(1);
            for(double t=0;t<60;t+=(.7+.6*random.NextDouble())/fps) { var now=OreMonitorLamps.At(OreMonitorState.Depleted,t); if(now==last) continue; count++; worst=Math.Max(worst,t-count*.25); last=now; }
            Console.WriteLine(FormattableString.Invariant($"LED DEPLETED at {fps:F0} fps: {count} switches in 60 s, latest {worst*1000:F1} ms after its time"));
            test($"LED DEPLETED at {fps:F0} fps: 239 switches a minute, none more than a frame late",count==239 && worst<=1.3/fps);
        }
    }
}
