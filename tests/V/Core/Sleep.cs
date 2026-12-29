using Ridas.OreMonitor;

// Walking away and back. The machines cut on their own 30 s timers and the signal behaves like NativeMiners:
// "advancing" needs two looks at a moving timer, so the first look after a sleep never proves anything.
sealed class Mine:IVoxels,IMiningSignals
{
    readonly Field rock=new(); readonly Cell at; readonly int start; double now,seen=double.NegativeInfinity,worked;
    public readonly List<(double phase,int units,double from,double to)> Machines=new(); public Func<double,int> Extra=_=>0; public double Cycle=30;
    public Mine(Cell p,int amount) { at=p; start=amount; }
    int Gone(double t)=>Extra(t)+Machines.Sum(m=>{ double end=Math.Min(t,m.to)-m.from-m.phase; return end<0?0:m.units*(1+(int)(end/Cycle)); });
    public int Left(double t)=>Math.Max(0,start-Gone(t));
    public void At(double t) { now=t; rock.Put(at,Left(t)); }
    public void Fill(Cell p,int units)=>rock.Put(p,units);
    public int Reads { get=>rock.Reads; set=>rock.Reads=value; }
    public bool Read(Cell p,out ushort cube,out ushort units)=>rock.Read(p,out cube,out units);
    public WorkSignal Probe(Footprint map,ushort kind,double t)
    {
        double before=seen; bool moved=now>worked; seen=t; worked=now; // a frozen timer proves nothing
        if(!Machines.Any(m=>t>=m.from && t<m.to)) return WorkSignal.Stopped;
        return moved && t-before is >0 and <=7 ? WorkSignal.Advancing : WorkSignal.Waiting;
    }
}
static class Sleep
{
    readonly record struct Run(double Fresh,bool AmountRight,double RateAt,double WorstRate,double Before,Reading Early,Reading End,bool Base,int AsleepReads);
    // Near for "nap" seconds, away for "away" seconds, then near again for 100 s.
    static Run Walk(Mine mine,Cell p,double nap,double away,Func<double,double> truth,Record saved=null,double fps=60)
    {
        var reg=new Surveys(); var w=reg.Attach(p,saved); double back=nap+away,fresh=-1,rateAt=-1,worst=0,before=-1; bool right=true,kept=true; int reads=0; var early=default(Reading); long basis=0;
        for(double t=0;t<back+100;t+=1/fps)
        {
            bool gone=t>=nap && t<back; w.SetDistance(gone?35f:5f); mine.At(t);
            int r=mine.Reads; reg.Tick(mine,t,1024,100); if(gone) reads+=mine.Reads-r;
            if(t<nap) { before=w.Data.Rate; basis=w.Data.Baseline; continue; }
            if(gone) continue;
            if(w.Data.Valid)
            {
                if(fresh<0) { fresh=t-back; right=w.Data.Amount==mine.Left(t); }
                kept&=w.Data.Baseline==basis;
                if(w.Data.Rate>0) { if(rateAt<0) rateAt=t-back; double real=truth(t); worst=Math.Max(worst,real<=0?99:Math.Abs(w.Data.Rate/real-1)); }
            }
            if(t-back<2.5) early=w.Data;
        }
        var end=w.Data; reg.Detach(w); return new Run(fresh,right,rateAt,worst,before,early,end,kept,reads);
    }
    public static void Go(Action<string,bool> test)
    {
        var p=new Cell(900,900,900); const double ever=double.PositiveInfinity; var crowd=new Random(9);
        Mine Of(params (double,int,double,double)[] m) { var mine=new Mine(p,60000); mine.Machines.AddRange(m); return mine; }
        void Say(string name,Run r)=>Console.WriteLine(FormattableString.Invariant($"SLEEP {name}: amount after {r.Fresh:F2} s, rate {(r.RateAt<0?"never":"after "+r.RateAt.ToString("F1")+" s")}, rate off by up to {r.WorstRate:P0}, reads asleep {r.AsleepReads}, then {r.Early.Label} {r.Early.Rate:F0}/min {r.Early.Eta}"));
        test("cadence: 1 s to 10 m, 2 s to 20 m, 5 s below 35 m, asleep from 35 m",new float[]{0,10,10.01f,20,20.01f,34.99f,35,40,80,float.PositiveInfinity}.Select(Watch.Cadence).SequenceEqual(new[]{1,1,2,2,5,5,0,0,0,0}));
        test("the screen is dark exactly where the survey sleeps",Limit()==35 && Watch.Cadence(Limit())==0 && Watch.Cadence(MathF.BitDecrement(Limit()))!=0);
        foreach(var (name,limit,m) in new (string,double,(double,int,double,double)[])[] { ("one machine",.02,new[]{(7.3,12,0.0,ever)}), ("two machines",.02,new[]{(3.1,12,0.0,ever),(17.1,20,0.0,ever)}),
            ("forty machines",.12,Enumerable.Range(0,40).Select(_=>(crowd.NextDouble()*30,12,0.0,ever)).ToArray()) })
        foreach(double away in new[]{3.0,20,47,95,600})
        {
            double real=m.Sum(a=>a.Item2*2.0); var r=Walk(Of(m),p,90,away,_=>real); Say($"{name}, away {away:F0} s",r);
            test($"SLEEP {name}, away {away:F0} s: fresh amount at once, BASE kept, no reads asleep, no false rate",r.Fresh is >=0 and <=.3 && r.AmountRight && r.Base && r.AsleepReads==0 && r.WorstRate<=limit);
            test($"SLEEP {name}, away {away:F0} s: rate and time are back within 2.5 s",r.RateAt is >=0 and <=2.5 && r.Early.State==OreMonitorState.Active && r.Early.Eta!="---");
        }
        // The runs of the machines are never exactly 30 s on the clock of the monitor, see Rate. Over an hour that adds up.
        foreach(double away in new[]{600.0,3600,14400})
        {
            int late=0; double slowest=0; for(int k=0;k<8;k++) { var mine=Of((2.1+3.7*k,12,0,ever)); mine.Cycle=29.88; var r=Walk(mine,p,90,away,_=>24.1,null,15); if(r.RateAt is <0 or >2.5 || r.WorstRate>.02 || !r.AmountRight) late++; slowest=Math.Max(slowest,r.RateAt); }
            Console.WriteLine(FormattableString.Invariant($"SLEEP one cut every 29.88 s, away {away:F0} s: rate back after at most {slowest:F1} s, {late} of 8 too late"));
            test($"SLEEP one cut every 29.88 s, away {away:F0} s: rate and time are back within 2.5 s",late==0);
        }
        {
            var r=Walk(Of((7.3,12,0,130)),p,90,95,_=>0); Say("machine stopped meanwhile",r);
            test("SLEEP machine stopped meanwhile: PAUSED, 0 and endless, never the old rate",r.RateAt<0 && r.Early.State==OreMonitorState.Paused && r.Early.Rate==0 && r.Early.Eta=="∞");
            r=Walk(Of((7.3,12,0,ever),(4,30,100,ever)),p,90,95,_=>84); Say("a second machine joined",r);
            test("SLEEP a second machine joined meanwhile: the old rate is not repeated, the new one is measured",r.RateAt is >=30 and <=62 && r.WorstRate<=.02 && r.Early.Rate<0 && r.Early.State==OreMonitorState.Resuming);
            r=Walk(Of((7.3,12,0,95),(4,12,180,ever)),p,90,95,_=>24); Say("stood still most of the time",r);
            test("SLEEP stood still for most of the time: measured anew",r.RateAt>=29 && r.Early.Rate<0);
            var dug=Of((7.3,12,0,ever)); dug.Extra=t=>t>=100?400:0; r=Walk(dug,p,90,95,_=>24); Say("400 units dug by hand",r);
            test("SLEEP ore dug by hand meanwhile: no spike, measured anew",r.RateAt>=29 && r.WorstRate<=.02 && r.Early.Rate<0);
            r=Walk(Of((7.3,12,0,ever)),p,12,20,_=>24); Say("left before the first measurement",r);
            test("SLEEP left before the first measurement: nothing to repeat",r.Before<0 && r.RateAt>=29 && r.WorstRate<=.02);
            var last=new Mine(p,96); last.Machines.Add((7.3,12,0,ever)); r=Walk(last,p,90,600,_=>0); Say("mined out meanwhile",r);
            test("SLEEP mined out meanwhile: DEPLETED only from a verified empty deposit",r.RateAt<0 && r.End.State==OreMonitorState.Depleted && r.End.Rate==0);
        }
    }
    // Compile-time constants would be frozen into this test, so ask the plugin.
    static float Limit()=>(float)typeof(OreMonitorSettings).GetField("DisplayDarkFrom").GetValue(null);
}
