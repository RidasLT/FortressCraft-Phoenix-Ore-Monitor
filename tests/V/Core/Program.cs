using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using Ridas.OreMonitor;

class Program
{
    static int Main(string[] args)
    {
        var path=Path.GetFullPath(args[0]);
        if(!path.StartsWith(Path.GetFullPath("build/V")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)) throw new Exception();
        AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{
            string dll=n.Name=="Ridas.OreMonitor"?path:Path.Combine(args[1],n.Name+".dll");
            return File.Exists(dll) && !n.Name.StartsWith("System")?ctx.LoadFromAssemblyPath(dll):null;
        };
        return args.Length>2 ? Cases.Only(args[2]) : Cases.Run();
    }
}
sealed class Field:IVoxels,IMiningSignals
{
    public WorkSignal Signal;
    public WorkSignal Probe(Footprint map,ushort kind,double now)=>Signal;
    public readonly Dictionary<Cell,(ushort id,ushort value)> Cells=new();
    public readonly HashSet<Cell> Missing=new();
    public int Reads;
    public void Put(Cell p,int value,int id=88)=>Cells[p]=((ushort)id,(ushort)value);
    public bool Read(Cell p,out ushort id,out ushort value)
    {
        Reads++;
        if(!Cells.TryGetValue(p,out var a)) a=(1,0);
        id=a.id;value=a.value;
        return !Missing.Contains(p);
    }
}
class Cases
{
    const long O=4611686017890516992L;
    static Cell At(int x,int y=0,int z=0)=>new(O+x,O+y,O+z);
    static int pass,fail;
    static void Test(string name,bool ok)
    {
        if(ok)pass++; else fail++;
        Console.WriteLine((ok?"PASS ":"FAIL ")+name);
    }
    static byte[] Save(Record r)
    {
        using var ms=new MemoryStream(); r.Write(new BinaryWriter(ms)); return ms.ToArray();
    }
    static Record Load(byte[] bytes,Cell p)=>Record.Read(new BinaryReader(new MemoryStream(bytes)),p);
    static void Pump(Surveys reg,Field f,double now,int repeats=4)
    {
        for(int i=0;i<repeats;i++)reg.Tick(f,now,1024,100);
    }
    // One group alone, to check it against an earlier release.
    public static int Only(string group)
    {
        Console.WriteLine("Fixture DLL "+typeof(Surveys).Assembly.Location);
        if(group=="rate") Rate.Go(Test); else if(group=="ready") Ready.Go(Test); else if(group=="sleep") Sleep.Go(Test); else if(group=="busy") Busy.Go(Test); else if(group=="lamps") LampTest.Go(Test); else if(group=="restart") Restart.Go(Test); else if(group=="pause") Pause.Go(Test); else if(group=="vast") Vast.Go(Test); else if(group=="resume") Resume.Go(Test); else if(group=="intermittent") Intermittent.Go(Test); else throw new ArgumentException(group);
        Console.WriteLine($"RESULT {pass} passed, {fail} failed"); return fail;
    }
    public static int Run()
    {
        Console.WriteLine("Fixture DLL "+typeof(Surveys).Assembly.Location);
        var f=new Field(); var reg=new Surveys();
        Cell p=At(15), q=At(16), z=At(17);
        f.Put(p,4095); f.Put(q,600); f.Put(z,1000);
        f.Put(At(15,1),700,84); f.Put(At(14,1),900); f.Put(At(19),300);
        f.Missing.Add(At(18));
        var first=reg.Attach(p,null);
        Pump(reg,f,0);
        Test("partially loaded boundary never gives a partial baseline",!first.Data.Valid && first.Saved.Map==null && first.Data.Amount<0);
        f.Missing.Clear(); Pump(reg,f,1);
        Test("adjacent 3 cells, 5695 units across segment 15/16, no diagonal or unlike or nearby vein",first.Data.Amount==5695 && first.Saved.Map.Count==3 && first.Data.Percent==100);
        var other=reg.Attach(z,null); var iron=reg.Attach(At(15,1),null); Pump(reg,f,2);
        Test("shared site and independent neighbour",first.Site==other.Site && first.Site.Observers==2 && iron.Data.Amount==700 && reg.Count==2);
        Test("history incomplete, ETA not infinite",first.Data.Rate<0 && first.Data.Eta=="---" && first.Data.State==OreMonitorState.Scanning);
        for(int i=3;i<=62;i++)
        {
            f.Put(p,4095-(i-2)*2); f.Put(z,1000-(i-2)); f.Put(At(15,1),700-(i-2)*4,84);
            Pump(reg,f,i);
        }
        Test("two simulated cutters on one vein, no duplicate count",first.Data.Rate==180 && first.Data.State==OreMonitorState.Active && other.Data.Rate==180 && first.Data.Eta=="0h 31m");
        // This one was attached two seconds later, and a deposit that loses ore every second has no quiet moment: its first rate takes 61.2 s.
        for(int i=63;i<=64;i++) { f.Put(At(15,1),700-(i-2)*4,84); Pump(reg,f,i); }
        Test("independent third cutter",iron.Data.Rate==240 && iron.Data.Kind==84);
        for(int i=65;i<=122;i++) Pump(reg,f,i);
        Test("ACTIVE -> PAUSED, stopped/blocked/powerless means no losses",first.Data.Rate==0 && first.Data.State==OreMonitorState.Paused && first.Data.Eta=="∞");
        f.Put(p,3950); Pump(reg,f,123);
        // IV.R4: extraction is proven again, but there is no rate yet. dev.4 called this ACTIVE with dashes, now it is RESUMING.
        Test("PAUSED -> RESUMING, manual-like 25 unit decrement included, no rate and no time yet",first.Data.Rate<0 && first.Data.State==OreMonitorState.Resuming && first.Data.Label=="RESUMING" && first.Data.Eta=="---" && first.Data.Amount==5490 && first.Data.Baseline==5695 && first.Data.PercentText=="96.40%");
        Pump(reg,f,124);
        Test("intermittent extraction does not flicker",first.Data.Rate<0 && first.Data.State==OreMonitorState.Resuming);
        f.Missing.Add(q); Pump(reg,f,125); Pump(reg,f,125.9);
        Test("a member that cannot be read for under a second changes nothing",first.Data.Amount==5490 && first.Data.Valid && first.Data.State==OreMonitorState.Resuming);
        Pump(reg,f,126);
        Test("unloaded member preserves last amount without alerts",first.Data.Amount==5490 && !first.Data.Valid && first.Data.State==OreMonitorState.Neutral && first.Data.Rate<0);
        f.Missing.Clear(); f.Put(q,0,1); Pump(reg,f,127);
        Test("split retains original two fragments and baseline, history restarted",first.Data.Amount==4890 && first.Data.Baseline==5695 && first.Data.Rate<0);
        f.Put(p,0,1); Pump(reg,f,128);
        Test("support gone, original far branch still monitored",first.Data.Amount==940 && first.Data.Kind==88);
        byte[] bytes=Save(first.Saved);
        reg.Detach(first); reg.Detach(other); reg.Detach(iron);
        Test("cleanup last subscriber releases all surveys",reg.Count==0);
        var back=Load(bytes,p);
        var reload=reg.Attach(p,back);
        Test("saved footprint and values survive, no persisted operational state",back.Last==940 && back.Baseline==5695 && back.Map.Contains(z) && !reload.Data.Valid);
        Pump(reg,f,128);
        Test("revalidated without support after reload",reload.Data.Valid && reload.Data.Amount==940 && reload.Data.Rate<0);
        var second=reg.Attach(z,Load(bytes,z));Pump(reg,f,129);
        Test("saved compatible observers coalesce",reload.Site==second.Site);
        f.Put(At(18),240);Pump(reg,f,130);
        Test("new adjacent ore does not merge",reload.Data.Quality==Quality.Conflict && reload.Data.State==OreMonitorState.Neutral);
        f.Cells.Remove(At(18));f.Put(z,6000);Pump(reg,f,131);
        Test("refill resets rate and does not clamp percentage",reload.Data.Percent>100 && reload.Data.Baseline==5695 && reload.Data.Rate<0);
        f.Put(z,200);Pump(reg,f,132);
        Test("bulk change invalidates rate",reload.Data.Rate<0);
        for(int i=133;i<=193;i++)Pump(reg,f,i);
        Test("low while stopped",reload.Data.State==OreMonitorState.LowResource && reload.Data.Rate==0 && reload.Data.Eta=="∞");
        f.Put(z,199);Pump(reg,f,194);
        Test("low while extracting",reload.Data.State==OreMonitorState.LowResource && reload.Data.Rate<0 && reload.Data.Working && reload.Data.Eta=="---");
        f.Put(z,0,1);Pump(reg,f,195);
        Test("single zero is not final",!reload.Data.Valid && reload.Data.State==OreMonitorState.Neutral);
        f.Missing.Add(p);Pump(reg,f,196);
        Test("second pass with missing member is not depletion",reload.Data.State==OreMonitorState.Neutral);
        f.Missing.Clear(); Pump(reg,f,197);Pump(reg,f,197.3);
        Test("LOW -> DEPLETED after verified zero",reload.Data.State==OreMonitorState.Depleted && reload.Data.Rate==0 && reload.Data.Percent==0 && reload.Data.Eta=="0 min");
        reg.Detach(reload);reg.Detach(second);
        f.Put(p,600,84);var reused=reg.Attach(p,null);Pump(reg,f,200);
        Test("re-placement on iron starts from scratch",reused.Data.Kind==84 && reused.Data.Baseline==600+452 && reused.Data.Rate<0);
        reg.Detach(reused);
        var bad=reg.Attach(p,new Record(88));Pump(reg,f,201);
        Test("wrong supporting type never binds",bad.Saved.Lost && !bad.Data.Valid);reg.Detach(bad);
        f.Put(p,500,2021);var unk=reg.Attach(p,null);Pump(reg,f,202);
        Test("unknown ore, no alarm or unrelated icon",unk.Data.State==OreMonitorState.Neutral && OreCatalog.Icon(unk.Data.Kind)==null);
        Test("unknown denominator suppresses low alarm",new Reading(88,Quality.Complete,1,0,3).State==OreMonitorState.Active);
        Test("5 percent inclusive and precedence",new Reading(88,Quality.Complete,5,100,0).State==OreMonitorState.LowResource && new Reading(88,Quality.Complete,6,100,10).State==OreMonitorState.Active);
        Test("long duration and invalid rates",new Reading(88,Quality.Complete,4000000000L,4000000000L,.5).Eta=="133333333h 20m" && new Reading(88,Quality.Complete,1,2,double.NaN).Eta=="---");
        foreach(bool moving in new[]{true,false})
        {
            var a=new Field();a.Put(p,1000);
            var manager=new Surveys(); var w=manager.Attach(p,null);
            // A deposit that loses ore every second has no quiet moment, its first rate takes 61.2 s. IV.R4: run until the rate is there, so this stays ACTIVE -> LOW.
            int i0=0; for(;i0<=60 || moving && w.Data.Rate<0 && i0<80;i0++){ a.Put(p,1000-(moving?i0:0));Pump(manager,a,i0); }
            var before=w.Data.State;
            a.Put(p,50);Pump(manager,a,i0);
            Test(before+" -> LOW at threshold",before==(moving?OreMonitorState.Active:OreMonitorState.Paused) && w.Data.State==OreMonitorState.LowResource);
        }
        foreach(int n in new[]{1,10,50,100}) foreach(bool shared in new[]{true,false}) Bench(n,shared);
        var partial=new Field();var fleet=new Surveys();
        for(int i=0;i<100;i++)partial.Put(At(i),400);
        partial.Missing.Add(At(100));
        var group=Enumerable.Range(0,100).Select(i=>fleet.Attach(At(i),null)).ToList();
        Pump(fleet,partial,0,110);
        Test("100 observers share blocked frontier",group.All(w=>!w.Data.Valid) && partial.Reads<1000);
        partial.Missing.Clear(); Pump(fleet,partial,1,10);
        Test("100 partial observers recover together",group.All(w=>w.Data.Amount==40000) && fleet.Count==1);
        Response.Run(Test);
        Rate.Go(Test);
        Ready.Go(Test);
        Sleep.Go(Test);
        Busy.Go(Test);
        LampTest.Go(Test);
        Restart.Go(Test);
        Pause.Go(Test);
        Vast.Go(Test);
        Resume.Go(Test);
        Intermittent.Go(Test);
        Large();
        Console.WriteLine($"RESULT {pass} passed, {fail} failed"); return fail;
    }
    static void Bench(int n,bool shared)
    {
        var f=new Field();var reg=new Surveys();var all=new List<Watch>();
        for(int i=0;i<n;i++)
        {
            int x=shared?0:i*32;
            for(int j=0;j<16;j++) f.Put(At(x+j),4095);
            all.Add(reg.Attach(At(x+i%16),null));
        }
        int frame=0;
        while(frame<300 && all.Any(w=>!w.Data.Valid)) reg.Tick(f,frame++/60.0);
        int reads=f.Reads; int passes=all[0].Site?.Passes??0;
        const int frames=7200;
        long max=0, start=Stopwatch.GetTimestamp();long bytes=GC.GetAllocatedBytesForCurrentThread();
        for(int j=0;j<frames;j++)
        {
            long t=Stopwatch.GetTimestamp();
            reg.Tick(f,(frame+j)/60.0);
            max=Math.Max(max,Stopwatch.GetTimestamp()-t);
        }
        bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
        double avg=Stopwatch.GetElapsedTime(start).TotalMicroseconds/frames;
        Console.WriteLine($"PERF n={n} shared={shared} sites={reg.Count} firstFrames={frame} meanUS={avg:F3} peakUS={max*1e6/Stopwatch.Frequency:F1} allocBperFrame={bytes/(double)frames:F2} reads={f.Reads-reads} cycles={all[0].Site.Passes-passes}");
        Test($"n={n} shared={shared} all monitored",reg.Count==(shared?1:n) && all.All(w=>w.Data.Amount==65520 && w.Data.State==OreMonitorState.Paused));
        foreach(var w in all)reg.Detach(w);
        Test("no idle queries",reg.Tick(f,500)==0 && reg.Count==0);
    }
    static void Large()
    {
        var f=new Field();var reg=new Surveys();
        for(int x=0;x<40;x++)for(int y=0;y<40;y++)for(int z=0;z<25;z++) f.Put(At(x,y,z),65535);
        var w=reg.Attach(At(0),null);
        int frames=0,work=0;var watch=Stopwatch.StartNew();
        while(!w.Data.Valid && frames<1500)work=Math.Max(work,reg.Tick(f,frames++/60.0));
        Console.WriteLine($"LARGE 40000 members firstFrames={frames} wallMS={watch.Elapsed.TotalMilliseconds:F3} maxWork={work} reads={f.Reads}");
        Test("40k connected and 64-bit aggregate",w.Data.Amount==2621400000L && work<=1024);
        var bytes=Save(w.Saved);watch.Restart();
        for(int i=0;i<8;i++)Save(w.Saved);
        double save=watch.Elapsed.TotalMilliseconds/8; Test("compressed disk identity fits per-entity cap",bytes.Length<=4150);
        using(var crowded=new MemoryStream())
        {
            crowded.Position=524288;
            w.Saved.Write(new BinaryWriter(crowded)); crowded.Position=524288;
            var safe=Record.Read(new BinaryReader(crowded),At(0));
            Test("crowded disk segment saves only last-known information",safe.Lost && safe.Map==null && safe.Last==2621400000L);
        }watch.Restart();
        for(int i=0;i<8;i++)Load(bytes,At(0));
        Console.WriteLine($"SAVE payload={bytes.Length} writeMS={save:F3} readMS={watch.Elapsed.TotalMilliseconds/8:F3}");
        f.Missing.Add(At(39,39,24));
        for(int i=0;i<400 && w.Data.Valid;i++)reg.Tick(f,(frames+i)/60.0);
        Test("large partial last value preserved",!w.Data.Valid && w.Data.Amount==2621400000L);
        var f2=new Field();var reg2=new Surveys();
        for(int i=0;i<65537;i++)f2.Put(At(i),3000);
        var cap=reg2.Attach(At(0),null);
        for(int i=0;i<350 && cap.Data.Quality!=Quality.Limit;i++)reg2.Tick(f2,i/60.0,1024,100);
        Test("over-cap stays unavailable without false subtotal",cap.Data.Quality==Quality.Limit && !cap.Data.Valid && cap.Data.Amount<0);
    }
}
