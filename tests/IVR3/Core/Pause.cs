using System.Reflection;
using Ridas.OreMonitor;

// The pause menu and a lost window focus, as Phoenix 1.00d handles them (UIManager.Update, LowFrequencyThread.DoThreadedUpdate):
// no machine, no timer and no ore moves any more, but the pictures and the real time go on.
static class Pause
{
    public static void Go(Action<string,bool> test)
    {
        var p=new Cell(900,900,900);
        // A picture that stands still for 1.5 s moves Time.time by only 0.333 s (ClockTest in the laboratory), while the machines go on.
        // The plugin itself cannot run here, so look at what its frame reads.
        var frame=typeof(OreMonitorMod).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly); var il=frame.GetMethodBody().GetILAsByteArray(); var calls=new HashSet<string>();
        for(int i=0;i+4<il.Length;i++) if(il[i] is 0x28 or 0x6F) try { var m=frame.Module.ResolveMethod(BitConverter.ToInt32(il,i+1)); calls.Add(m.DeclaringType.Name+"."+m.Name); } catch(ArgumentException) { }
        test("the measurement runs on real time, which a stalled picture does not hold up",calls.Contains("WorkClock.Frame") && calls.Contains("Time.get_unscaledTimeAsDouble") && !calls.Contains("Time.get_timeAsDouble"));
        foreach(double seconds in new[]{5.0,60,600})
        {
            var mine=new Mine(p,60000); mine.Machines.Add((7.3,12,0,double.PositiveInfinity)); var reg=new Surveys(); var w=reg.Attach(p,null); w.SetDistance(5);
            var clock=new WorkClock(); double time=0,work=0; var path=new List<string>(); bool right=true;
            void Frame(bool paused)
            {
                time+=1/60.0; if(!paused) work+=1/60.0;
                mine.At(work); clock.Frame(time,paused); reg.Tick(mine,clock.Now,1024,100);
            }
            for(int i=0;i<60*75;i++) Frame(false); var before=w.Data;
            void Look() { string s=$"{w.Data.Label} {w.Data.Rate:F0}/min"; if(path.LastOrDefault()!=s) path.Add(s); right&=w.Data.Valid && w.Data.Amount<=before.Amount && w.Data.Amount-mine.Left(work) is >=0 and <=12 && w.Data.Eta!="---"; }
            for(int i=0;i<60*seconds;i++) { Frame(true); Look(); }
            for(int i=0;i<60*70;i++) { Frame(false); Look(); }
            Console.WriteLine($"PAUSE {seconds:F0} s: before {before.Label} {before.Rate:F0}/min, then {string.Join(" > ",path.Take(8))}");
            test($"PAUSE {seconds:F0} s in the menu: still ACTIVE with the same rate and a time, during it and after it",before.Rate==24 && path.Count==1 && path[0]=="ACTIVE 24/min" && right);
            reg.Detach(w);
        }
        // A machine that stops right after the pause is still noticed at once.
        {
            var mine=new Mine(p,60000); mine.Machines.Add((7.3,12,0,75)); var reg=new Surveys(); var w=reg.Attach(p,null); w.SetDistance(5); var clock=new WorkClock(); double time=0,work=0,seen=-1;
            void Frame(bool paused) { time+=1/60.0; if(!paused) work+=1/60.0; mine.At(work); clock.Frame(time,paused); reg.Tick(mine,clock.Now,1024,100); }
            for(int i=0;i<60*74;i++) Frame(false); for(int i=0;i<60*120;i++) Frame(true); bool ran=w.Data.State==OreMonitorState.Active;
            while(work<80 && seen<0) { Frame(false); if(w.Data.State==OreMonitorState.Paused) seen=work-75; }
            Console.WriteLine($"PAUSE then the machine stops: PAUSED after {seen:F2} s");
            test("PAUSE then the machine stops: PAUSED within 1.1 s",ran && seen is >=0 and <=1.1 && w.Data.Rate==0);
        }
    }
}
