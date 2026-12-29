using Ridas.OreMonitor;

// A chunk cannot be read for a moment whenever the game builds, digs or removes a cube in it: its lock is taken or an order is pending
// (NativeVoxels.TryRead returns false). That is not an unloaded deposit.
sealed class BusyMine:IVoxels,IMiningSignals
{
    public readonly Mine Rock; public Func<bool> Fail=()=>false; public int Failed; public BusyMine(Mine rock)=>Rock=rock;
    public bool Read(Cell p,out ushort cube,out ushort units) { bool ok=Rock.Read(p,out cube,out units); if(ok && Fail()) { Failed++; return false; } return ok; }
    public WorkSignal Probe(Footprint map,ushort kind,double now)=>Rock.Probe(map,kind,now);
}
static class Busy
{
    readonly record struct Run(double RevealAt,int LostState,int LostRate,double WorstRate,int Failed,double StaleAt,double RateBack,int Values);
    // "blocked" tells for a moment in time whether every read fails, "chance" is the risk of a single read.
    static Run Play(double seconds,Func<double,bool> blocked,double chance,int cells=1,double fps=60,float distance=5,double from=0,double stall=0)
    {
        var p=new Cell(300,300,300); var rock=new Mine(p,60000); rock.Machines.Add((7.3,12,0,double.PositiveInfinity)); var world=new BusyMine(rock); var random=new Random(4);
        var reg=new Surveys(); var w=reg.Attach(p,null); w.SetDistance(distance); var boot=new Startup(true); double reveal=-1,worst=0,stale=-1,back=-1; int state=0,rate=0,values=0; bool wasActive=true,wasRate=true; double now=0;
        for(int i=1;i<cells;i++) rock.Fill(new Cell(300+i,300,300),500);
        world.Fail=()=>blocked(now) || random.NextDouble()<chance;
        for(double t=0;t<seconds;t+=1/fps+(t<100 && t+1/fps>=100?stall:0)) // the picture may stand still once
        {
            now=t; rock.At(t); reg.Tick(world,t,1024,100); var r=w.Data;
            if(boot.Pending) { if(!boot.Ready(t,r)) continue; boot.Finish(); reveal=t; }
            bool active=r.State==OreMonitorState.Active; if(!active && wasActive) { state++; if(stale<0) stale=t; } wasActive=active;
            bool known=r.Rate>0; if(!known && wasRate) rate++; if(known && !wasRate && back<0) back=t; wasRate=known;
            if(known) { worst=Math.Max(worst,Math.Abs(r.Rate/24-1)); values++; }
        }
        reg.Detach(w); return new Run(reveal,state,rate,worst,world.Failed,stale,back,values);
    }
    public static void Go(Action<string,bool> test)
    {
        void Say(string name,Run r)=>Console.WriteLine(FormattableString.Invariant($"BUSY {name}: {r.Failed} failed reads, ACTIVE after {r.RevealAt:F1} s, state lost {r.LostState}x, rate lost {r.LostRate}x, rate off by up to {r.WorstRate:P0}"));
        var r=Play(200,_=>false,.02); Say("2% of all reads fail",r);
        test("BUSY 2% of all reads fail: start-up not prolonged, state and rate never lost",r.RevealAt is >=30 and <=36 && r.LostState==0 && r.LostRate==0 && r.WorstRate<=.02);
        r=Play(200,_=>false,.002,120); Say("120 cells, 0.2% of all reads fail",r);
        test("BUSY 120 cells, 0.2% of all reads fail: the same",r.RevealAt is >=30 and <=36 && r.LostState==0 && r.LostRate==0);
        r=Play(200,t=>t%1.5<.3,0); Say("chunk busy 0.3 s of every 1.5 s, like steady digging",r);
        test("BUSY chunk busy 0.3 s of every 1.5 s: the same",r.RevealAt is >=30 and <=36 && r.LostState==0 && r.LostRate==0 && r.WorstRate<=.02);
        r=Play(150,t=>t is >=60 and <64,0); Say("chunk away for 4 s",r);
        test("BUSY chunk away for 4 s: honest STALE after 1 to 2.5 s, rate confirmed within 2.5 s after it is back",r.LostState==1 && r.StaleAt is >=61 and <=62.5 && r.RateBack is >=64 and <=66.5 && r.WorstRate<=.02);
        r=Play(220,t=>t is >=60 and <100,0); Say("chunk away for 40 s",r);
        test("BUSY chunk away for 40 s: the same",r.LostState==1 && r.StaleAt is >=61 and <=62.5 && r.RateBack is >=100 and <=102.5 && r.WorstRate<=.02);
        // Longer than a deposit may go unread. But it was not silent, nobody asked.
        foreach(int cells in new[]{1,3000}) foreach(double still in new[]{1.5,6,20})
        {
            r=Play(200,_=>false,0,cells,60,5,0,still); Say(FormattableString.Invariant($"picture stands still for {still} s, {cells} cubes"),r);
            test(FormattableString.Invariant($"BUSY picture stands still for {still} s, {cells} cubes: ACTIVE with its rate all the time"),r.LostState==0 && r.LostRate==0 && r.WorstRate<=.02);
        }
        {
            // Building beside a vein that is still being explored must not restart the exploration for ever.
            var f=new Field(); for(int i=0;i<3000;i++) f.Put(new Cell(i,0,0),500); var mine=new Shy(f); var reg=new Surveys(); var w=reg.Attach(new Cell(0,0,0),null); int frames=0;
            while(frames<60*30 && !w.Data.Valid) { reg.Tick(mine,frames/60d,1024,100); frames++; }
            Console.WriteLine($"BUSY exploring 3000 cells with one failed read in 700: {frames} frames, {mine.Failed} failed reads");
            test("BUSY exploring a vein survives failed reads",w.Data.Valid && w.Data.Amount==1500000 && frames<=60*6);
        }
    }
    sealed class Shy:IVoxels
    {
        readonly Field f; int n; public int Failed; public Shy(Field f)=>this.f=f;
        public bool Read(Cell p,out ushort cube,out ushort units) { bool ok=f.Read(p,out cube,out units); if(++n%700!=0) return ok; Failed++; return false; }
    }
}
