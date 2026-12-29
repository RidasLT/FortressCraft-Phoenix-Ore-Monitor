using Ridas.OreMonitor;

// Deposits of tens of thousands of cubes. All deposits together get 1024 steps a frame, so one pass over them takes seconds.
// What a machine does has to be seen within a second all the same, and a deposit that is being read is not a silent one.
static class Vast
{
    // Deposits side by side, one machine on each: 12 units every 29.9 s. The signal behaves like NativeMiners, see Mine.
    sealed class Giants:IVoxels,IMiningSignals
    {
        const long Apart=100000; readonly int count,cubes; readonly double[] seen; public readonly double[] Stop,Again; public double Now; public int Reads;
        public Giants(int count,int cubes) { this.count=count; this.cubes=cubes; seen=new double[count]; Stop=new double[count]; Again=new double[count]; for(int i=0;i<count;i++) { seen[i]=double.NegativeInfinity; Stop[i]=Again[i]=double.PositiveInfinity; } }
        public static Cell At(int k)=>new(Apart*(k+1),5,5);
        static int Cuts(double t)=>t<0?0:1+(int)(t/29.9);
        int First(int k) { double first=2.3+7.1*k; return 60000-12*(Cuts(Math.Min(Now,Stop[k])-first)+Cuts(Now-Again[k]-9)); }
        public long Left(int k)=>First(k)+500L*(cubes-1);
        public bool Read(Cell p,out ushort cube,out ushort units)
        {
            Reads++; cube=1; units=0; long k=p.X/Apart-1,i=p.X%Apart; if(p.Y!=5 || p.Z!=5 || k<0 || k>=count || i>=cubes) return true;
            cube=88; units=(ushort)(i==0?First((int)k):500); return true;
        }
        public WorkSignal Probe(Footprint map,ushort kind,double t)
        {
            int k=(int)(map.Root.X/Apart-1); double before=seen[k]; seen[k]=t;
            return t>=Stop[k] && t<Again[k] ? WorkSignal.Stopped : t-before is >0 and <=7 ? WorkSignal.Advancing : WorkSignal.Waiting;
        }
    }
    public static void Go(Action<string,bool> test)
    {
        foreach(var (n,cubes,fps) in new[]{(1,5000,60),(1,60000,60),(1,60000,15),(2,60000,30),(4,60000,60)})
        {
            var mine=new Giants(n,cubes); var reg=new Surveys(); var all=Enumerable.Range(0,n).Select(k=>reg.Attach(Giants.At(k),null)).ToArray(); double t=0; bool exact=true;
            foreach(var w in all) w.SetDistance(5);
            void Step() { t+=1.0/fps; mine.Now=t; reg.Tick(mine,t,1024,1000); }
            double Until(Func<bool> done,double most) { double from=t; while(!done() && t-from<most) Step(); return done()?t-from:double.PositiveInfinity; }
            bool Whole(Watch w)=>Startup.Complete(w.Data) && w.Data.State==OreMonitorState.Active;
            double first=Until(()=>all.All(Whole),200);
            // a minute and a half of ordinary work: nothing is lost, nothing is off
            int lost=0; double worst=0; for(double end=t+90;t<end;) { Step(); foreach(var w in all) { if(!Whole(w)) lost++; else worst=Math.Max(worst,Math.Abs(w.Data.Rate/(12*60/29.9)-1)); } }
            mine.Stop[0]=t; double stop=Until(()=>all[0].Data.State==OreMonitorState.Paused && all[0].Data.Rate==0,30);
            for(double end=t+5;t<end;) Step(); mine.Again[0]=t; double start=Until(()=>all[0].Data.State==OreMonitorState.Resuming,30); Until(()=>all.All(Whole),200);
            // away and back: how long the amount takes, and how long after it the state is proven. The lamps wait three seconds for that.
            var basis=all.Select(w=>w.Data.Baseline).ToArray(); foreach(var w in all) w.SetDistance(80); for(double end=t+20;t<end;) Step(); int asleep=mine.Reads; for(double end=t+20;t<end;) Step(); asleep=mine.Reads-asleep;
            foreach(var w in all) w.SetDistance(5); double back=t; var amount=new double[n]; var proof=new double[n]; Array.Fill(amount,-1); Array.Fill(proof,-1);
            while(t<back+40 && proof.Any(p=>p<0)) { Step(); for(int k=0;k<n;k++) { var r=all[k].Data; if(r.Valid && amount[k]<0) { amount[k]=t-back; exact&=r.Baseline==basis[k] && Math.Abs(r.Amount-mine.Left(k))<=12; } if(Whole(all[k]) && proof[k]<0) proof[k]=t-back; } }
            double wait=Enumerable.Range(0,n).Max(k=>proof[k]<0?double.PositiveInfinity:proof[k]-amount[k]);
            string name=$"{n} x {cubes} cubes at {fps} fps";
            Console.WriteLine(FormattableString.Invariant($"VAST {name}: complete after {first:F1} s, then {lost} monitor frames without state or rate, rate off by up to {worst:P1}, stop seen after {stop:F2} s, restart after {start:F2} s, back: amount after {amount.Max():F2} s, proof {wait:F2} s later, reads asleep {asleep}"));
            test($"VAST {name}: becomes ACTIVE with everything and stays so",first<90 && lost==0 && worst<=.05);
            test($"VAST {name}: a stop is seen within 1.1 s, a restart within 2.2 s",stop<=1.1 && start<=2.2);
            test($"VAST {name}: after a sleep true amount and BASE, the machine proven within 2.2 s after it",exact && asleep==0 && wait<=2.2);
            foreach(var w in all) reg.Detach(w);
        }
    }
}
