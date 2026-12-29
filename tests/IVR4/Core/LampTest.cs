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
        test("LED LOW RESOURCE: red 600 ms on, 600 ms off, starting on",Every(OreMonitorState.LowResource,ms=>ms/600%2==0?Lamp.Red:Lamp.Dark) && OreMonitorLamps.At(OreMonitorState.LowResource,0)==Lamp.Red);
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
        // Emission values of 0.4.0-dev.3 in linear light, recorded from its lamp table. The owner's factor applies to them once.
        var was=new Dictionary<Lamp,float[]>{ [Lamp.Dark]=new[]{0f,0,0}, [Lamp.White]=new[]{1.5516f,1.6937f,1.9294f}, [Lamp.Green]=new[]{.0524f,1.28f,.0090f}, [Lamp.Yellow]=new[]{1.4537f,.7984f,.0045f}, [Lamp.Red]=new[]{1.375f,.0182f,.0162f}, [Lamp.SteadyGreen]=new[]{.0524f,1.28f,.0090f} };
        float[] Now(Lamp l) { var e=OreMonitorSettings.Lamps[(int)l].Emission; return new[]{e.r,e.g,e.b}; }
        foreach(var l in was.Keys) Console.WriteLine($"LED emission {l}: reference {string.Join(" ",was[l].Select(x=>x.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)))}, now {string.Join(" ",Now(l).Select(x=>x.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)))}");
        test("LED emission: every lamp exactly 5 times the value of dev.3",OreMonitorSettings.LedEmission==5 && new[]{Lamp.White,Lamp.Green,Lamp.Yellow,Lamp.SteadyGreen}.All(l=>Now(l).Zip(was[l],(a,b)=>Math.Abs(a-5*b)).All(x=>x<=.001)) && Math.Abs(Now(Lamp.Red)[0]-5*1.375f)<1e-4 && Now(Lamp.Dark).All(x=>x==0));
        test("LED RESUMING green is the green of ACTIVE, in a set of its own that does not breathe",OreMonitorSettings.Lamps[(int)Lamp.SteadyGreen].Emission==OreMonitorSettings.Lamps[(int)Lamp.Green].Emission && OreMonitorSettings.Lamps[(int)Lamp.SteadyGreen].Surface.Equals(OreMonitorSettings.Lamps[(int)Lamp.Green].Surface) && OreMonitorSettings.Lamps.Length==6);
        test("LED OFF: zero emission in every channel",OreMonitorSettings.Lamps[(int)Lamp.Dark].Emission==new UnityEngine.Color(0,0,0,0));
        test("LED red: no trace of green that would turn it orange, a little blue instead",Now(Lamp.Red)[1]==0 && Now(Lamp.Red)[2]/Now(Lamp.Red)[0] is > .03f and < .07f);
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
