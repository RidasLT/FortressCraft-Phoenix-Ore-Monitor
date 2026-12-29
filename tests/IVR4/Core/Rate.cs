using Ridas.OreMonitor;

// The rate a player would read, sampled at real frame times. Every native extractor removes ore on a fixed 30 s timer
// (OreExtractor.mrTimeUntilNextOre = 30, OreCollectionRate = 1), so the true rate of a steady deposit is exactly two cuts a minute per machine.
static class Rate
{
    internal readonly record struct Run(double FirstAt,double First,double Worst,double WorstAt,int Changes,double True,double Last);
    // machines: phase of the first cut in seconds, units per cut, time from which the machine runs
    internal static Run Simulate((double phase,int units,double from)[] machines,float distance,double fps,int seed,double seconds=300,double judgeFrom=0,double cycle=30,double stall=0)
    {
        var p=new Cell(500,500,500); var f=new Field{Signal=WorkSignal.Advancing}; const int start=65000; f.Put(p,start);
        var reg=new Surveys(); var w=reg.Attach(p,null); w.SetDistance(distance);
        var random=new Random(seed); double t=0,firstAt=-1,first=0,worst=0,worstAt=0,last=-1; int changes=0;
        double truth=machines.Sum(m=>m.units*60/cycle);
        while(t<seconds)
        {
            // Cuts happen on the simulation thread between two frames.
            int gone=machines.Sum(m=>t<m.from+m.phase?0:m.units*(1+(int)((t-m.from-m.phase)/cycle)));
            f.Put(p,start-gone); reg.Tick(f,t,1024,100);
            double rate=w.Data.Rate;
            if(rate>=0)
            {
                if(firstAt<0) { firstAt=t; first=rate; }
                if(Math.Abs(rate-last)>.05*truth) changes++;
                last=rate; double off=Math.Abs(rate/truth-1); if(t>=judgeFrom && off>worst) { worst=off; worstAt=t; }
            }
            t+=(.8+.4*random.NextDouble())/fps; if(stall>0 && random.NextDouble()<1/(12*fps)) t+=stall*random.NextDouble(); // every 12 s on average
        }
        reg.Detach(w); return new Run(firstAt,first,worst,worstAt,changes,truth,last);
    }
    public static void Go(Action<string,bool> test)
    {
        var crowd=new Random(5); var busy=Enumerable.Range(0,40).Select(_=>(crowd.NextDouble()*30,12,0.0)).ToArray();
        var sets=new (string name,(double,int,double)[] m,double limit,double judge)[] {
            ("one machine",new[]{(7.3,12,0.0)},.02,0), ("two machines 0.4 s apart",new[]{(7.3,12,0.0),(7.7,12,0)},.02,0), ("two machines 5.5 s apart",new[]{(7.3,12,0.0),(12.8,12,0)},.02,0),
            ("two machines 14 s apart",new[]{(3.1,12,0.0),(17.1,20,0)},.02,0), ("three machines",new[]{(2.2,12,0.0),(9.9,12,0),(23.4,30,0)},.02,0), ("forty machines",busy,.12,0),
            ("a second machine joins after 100 s, judged one minute later",new[]{(7.3,12,0.0),(4.0,12,100)},.02,195) };
        foreach(var (name,m,limit,judge) in sets)
        {
            double first=0,worst=0,latest=0,earliest=999; string at=""; int flips=0;
            foreach(float d in new[]{5f,15,30}) foreach(double fps in new[]{30.0,60,144}) for(int seed=0;seed<4;seed++)
            {
                var r=Simulate(m,d,fps,seed,300,judge); first=Math.Max(first,Math.Abs(r.First/r.True-1)); latest=Math.Max(latest,r.FirstAt<0?999:r.FirstAt); earliest=Math.Min(earliest,r.FirstAt); flips=Math.Max(flips,r.Changes);
                if(r.Worst>worst) { worst=r.Worst; at=$"d={d} fps={fps} t={r.WorstAt:F0}s"; }
            }
            Console.WriteLine($"RATE {name}: first value after {earliest:F1} to {latest:F1} s, off by up to {first:P0}, worst {worst:P0}{(at==""?"":" ("+at+")")}, changed up to {flips} times in 300 s of steady mining");
            test($"steady mining, {name}: every displayed rate is within {limit:P0} of the true rate",worst<=limit);
            test($"{name}: no rate before every machine had its full 30 s cycle, none later than 75 s",earliest>=30 && latest<=75);
        }
        {
            double worst=0; foreach(float d in new[]{5f,15}) for(int seed=0;seed<12;seed++) worst=Math.Max(worst,Simulate(new[]{(7.3,12,0.0),(12.8,12,0)},d,60,seed,300,0,29.9,1.5).Worst);
            Console.WriteLine($"RATE two machines, picture stands still for up to 1.5 s every 12 s: off by up to {worst:P1}"); test("a picture that stands still for up to 1.5 s: every displayed rate is within 3 % of the true rate",worst<=.03);
        }
        // Their thread sleeps between two updates and counts 200 ms whatever that took. 150 updates took 29.88 to 29.90 s in the laboratory player
        // (ClockTest), a busy factory needs longer. The clock of the monitor never fits exactly.
        foreach(double cycle in new[]{29.7,29.88,30.2,30.5}) foreach(var (name,m) in new[]{ ("one machine",new[]{(7.3,12,0.0)}), ("two machines 5.5 s apart",new[]{(7.3,12,0.0),(12.8,12,0)}), ("three machines",new[]{(2.2,12,0.0),(9.9,12,0),(23.4,30,0)}) })
        {
            var rows=new List<string>(); double worst=0,distant=0,latest=0,earliest=999; int flips=0;
            foreach(float d in new[]{5f,15,30})
            {
                double off=0; for(int seed=0;seed<4;seed++) { var r=Simulate(m,d,60,seed,300,0,cycle); off=Math.Max(off,r.Worst); flips=Math.Max(flips,r.Changes); latest=Math.Max(latest,r.FirstAt<0?999:r.FirstAt); earliest=Math.Min(earliest,r.FirstAt); }
                rows.Add(FormattableString.Invariant($"{d} m {off:P1}")); if(d>20) distant=off; else worst=Math.Max(worst,off);
            }
            Console.WriteLine(FormattableString.Invariant($"RATE {name}, one cut every {cycle} s: off by up to {string.Join(", ",rows)}, changed up to {flips} times in 300 s, first value after {earliest:F1} to {latest:F1} s"));
            test(FormattableString.Invariant($"one cut every {cycle} s, {name}: every displayed rate is within 3 % of the true rate, 10 % beyond 20 m where the deposit is read every 5 s, none later than 75 s"),worst<=.03 && distant<=.1 && earliest>=29.6 && latest<=75);
        }
    }
}
