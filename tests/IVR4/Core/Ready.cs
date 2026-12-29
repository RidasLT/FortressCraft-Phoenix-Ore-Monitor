using System.Reflection;
using Ridas.OreMonitor;

// When may SCANNING end? Real survey, real activity logic, simulated ore and machine. 60 frames a second with jitter.
// The gate is called through reflection, so the same cases also run on the released 0.4.0-dev.3 file.
static class Ready
{
    sealed class Gate
    {
        static readonly MethodInfo old=typeof(Startup).GetMethod("Present"), ready=typeof(Startup).GetMethod("Ready"), cover=typeof(Startup).GetMethod("Cover"), finish=typeof(Startup).GetMethod("Finish");
        readonly Startup boot; public Gate(bool placed)=>boot=new Startup(placed);
        public bool Pending=>boot.Pending;
        public Reading Show(double t,Reading r)
        {
            if(old!=null) return (Reading)old.Invoke(boot,new object[]{t,r});
            if(!boot.Pending) return r;
            if((bool)ready.Invoke(boot,new object[]{t,r})) { finish.Invoke(boot,null); return r; }
            return (Reading)cover.Invoke(boot,new object[]{t,r});
        }
    }
    static bool Hidden(Reading r)=>r.State==OreMonitorState.Scanning && r.Label=="SCANNING" && r.Amount<0 && r.Baseline==0 && r.Rate<0 && r.PercentText=="---%" && r.Eta=="---";
    static bool Finite(Reading r)=>r.Rate>0 && r.Eta!="---" && r.Eta!="∞" && r.Amount>0 && r.Baseline>=r.Amount && r.PercentText!="---%";
    internal readonly record struct Run(double At,Reading First,bool Covered,bool Never,int Flips);
    // signal and units left as functions of time since placement
    static Run Play(bool placed,Func<double,WorkSignal> signal,Func<double,int> left,double seconds,Record saved=null,Func<double,float> distance=null,double loads=0)
    {
        var p=new Cell(700,700,700); var f=new Field(); f.Put(p,left(0)); if(loads>0) f.Missing.Add(p.Next(0)); var reg=new Surveys(); var w=reg.Attach(p,saved); var gate=new Gate(placed);
        var random=new Random(3); double at=-1; var first=default(Reading); bool covered=true; int flips=0;
        for(double t=0;t<seconds;t+=(.8+.4*random.NextDouble())/60)
        {
            if(t>=loads) f.Missing.Clear();
            w.SetDistance(distance?.Invoke(t)??5); f.Signal=signal(t); f.Put(p,left(t)); reg.Tick(f,t,1024,100);
            var r=gate.Show(t,w.Data);
            if(at<0) { if(gate.Pending) covered&=Hidden(r); else { at=t; first=r; } }
            else if(r.Quality==Quality.Finding && w.Period!=0) flips++;
        }
        reg.Detach(w); return new Run(at,first,covered,at<0,flips);
    }
    static int Cuts(double t,double phase,int units,int start,double from=0)=>t<from+phase?start:start-units*(1+(int)((t-from-phase)/30));
    static string Tell(Run r)=>r.Never?"never revealed":FormattableString.Invariant($"revealed after {r.At:F2} s as {r.First.Label}, amount {r.First.Amount}, base {r.First.Baseline}, {r.First.PercentText}, rate {r.First.Rate:F1}, time {r.First.Eta}");
    public static void Go(Action<string,bool> test)
    {
        void Case(string name,Run r,Func<Run,bool> ok) { Console.WriteLine($"READY {name}: {Tell(r)}"); test(name,ok(r)); }
        const WorkSignal on=WorkSignal.Advancing, off=WorkSignal.Stopped, wait=WorkSignal.Waiting;
        Case("rate not known after 10 s: SCANNING goes on, then ACTIVE with every number",Play(true,_=>on,t=>Cuts(t,7.3,12,9000),120),r=>r.Covered && r.At is >=30 and <=36 && r.First.State==OreMonitorState.Active && Finite(r.First) && r.First.Rate==24);
        Case("rate not known after 30 s: SCANNING goes on",Play(true,t=>t<25?wait:on,t=>Cuts(t,8,12,9000,25),120),r=>r.Covered && r.At is >=54 and <=61 && r.First.State==OreMonitorState.Active && Finite(r.First) && r.First.Rate==24);
        Case("machine state unknown for ever: never a guess",Play(true,_=>wait,_=>9000,200),r=>r.Never && r.Covered);
        Case("confirmed stop: PAUSED right after the 10 s with rate 0 and endless time",Play(true,_=>off,_=>9000,60),r=>r.Covered && r.At is >=10 and <10.05 && r.First.State==OreMonitorState.Paused && r.First.Rate==0 && r.First.Eta=="∞" && r.First.PercentText=="100.00%");
        Case("machine stops at 14 s, before any rate: PAUSED at once",Play(true,t=>t<14?on:off,t=>Cuts(Math.Min(t,13.9),7,12,9000),60),r=>r.Covered && r.At is >=14 and <=15.2 && r.First.State==OreMonitorState.Paused && r.First.Rate==0 && r.First.Eta=="∞");
        Case("analysis needs 13 s because a chunk loads late: PAUSED when it is done",Play(true,_=>off,_=>9000,60,loads:13),r=>r.Covered && r.At is >=13 and <=14.2 && r.First.State==OreMonitorState.Paused);
        var map=Shape();
        Case("low deposit with a running machine: LOW RESOURCE only with rate and time",Play(true,_=>on,t=>Cuts(t,7.3,2,40),90,new Record(88,map,1000,40)),r=>r.Covered && r.At is >=30 and <=36 && r.First.State==OreMonitorState.LowResource && Finite(r.First) && r.First.Baseline==1000);
        Case("low deposit that stands still: LOW RESOURCE after 10 s, no endless wait for a rate",Play(true,_=>off,_=>40,60,new Record(88,map,1000,40)),r=>r.Covered && r.At is >=10 and <10.05 && r.First.State==OreMonitorState.LowResource && r.First.Rate==0 && r.First.Eta=="∞");
        Case("empty deposit, verified twice: DEPLETED after 10 s",Play(true,_=>off,_=>0,60,new Record(88,map,1000,0)),r=>r.Covered && r.At is >=10 and <10.05 && r.First.State==OreMonitorState.Depleted && r.First.Eta=="0 min");
        Case("loaded from disk, stopped machine: no artificial 10 s",Play(false,_=>off,_=>800,60,new Record(88,map,1000,900)),r=>r.Covered && r.At<1.2 && r.First.State==OreMonitorState.Paused && r.First.Baseline==1000 && r.First.Amount==800);
        Case("loaded from disk, running machine: ACTIVE only with every number",Play(false,_=>on,t=>Cuts(t,7.3,12,800),90,new Record(88,map,1000,900)),r=>r.Covered && r.At is >=30 and <=36 && r.First.State==OreMonitorState.Active && Finite(r.First) && r.First.Baseline==1000);
        {
            // An ore the monitor does not know can never be measured. It says so after the 10 s and does not blink for ever.
            var p=new Cell(700,700,700); var f=new Field(); f.Put(p,500,2021); var reg=new Surveys(); var w=reg.Attach(p,null); var gate=new Gate(true); bool early=true; string late="";
            for(int i=0;i<=900;i++) { double t=i/60d; reg.Tick(f,t,1024,100); var r=gate.Show(t,w.Data); if(t<10) early&=Hidden(r); else late=r.Label; }
            test("READY unknown ore: SCANNING for 10 s, then UNAVAILABLE, never a value",early && late=="UNAVAILABLE" && gate.Pending);
        }
        Case("no second start-up after stops, restarts and sleep",Play(true,t=>t is >60 and <75?off:on,t=>Cuts(t,7.3,12,20000),200,null,t=>t is >100 and <130 || t is >150 and <151 ? 50f : 5f),r=>r.Covered && r.At<=36 && r.Flips<=6);
    }
    static Footprint Shape()
    {
        // one saved cell, exactly as an earlier session wrote it
        var p=new Cell(700,700,700); var f=new Field{Signal=WorkSignal.Stopped}; f.Put(p,1000); var reg=new Surveys(); var w=reg.Attach(p,null); for(int i=0;i<4;i++) reg.Tick(f,i,1024,100); return w.Saved.Map;
    }
}
