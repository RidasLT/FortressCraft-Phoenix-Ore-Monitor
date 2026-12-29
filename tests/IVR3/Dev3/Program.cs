using System.Runtime.Loader;
using Ridas.OreMonitor;

// Which of the defects found on the way were already in the installed 0.4.0-dev.3? Compiled against its own module, so nothing here can come from dev.4.
// The scenes are those of Core/Pause.cs, Core/Busy.cs and Core/Vast.cs. dev.3 measured with Time.timeAsDouble, which the pause menu of the game does not hold.
class Program
{
    static int Main(string[] args)
    {
        var path=Path.GetFullPath("build/IVR3/repro/dev3/Ridas.OreMonitor.dll");
        AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{ string dll=n.Name=="Ridas.OreMonitor"?path:Path.Combine(args[0],n.Name+".dll"); return File.Exists(dll) && !n.Name.StartsWith("System")?ctx.LoadFromAssemblyPath(dll):null; };
        return Old.Go();
    }
}
// Deposits side by side, one machine on each, 12 units per cut. The machine signal behaves like NativeMiners.
sealed class Rocks:IVoxels,IMiningSignals
{
    const long Apart=100000; readonly int count,cubes; readonly double[] seen; public readonly double[] Stop; public double Now; public Func<bool> Fail=()=>false; public int Failed; double worked;
    public Rocks(int count,int cubes) { this.count=count; this.cubes=cubes; seen=new double[count]; Stop=new double[count]; for(int i=0;i<count;i++) { seen[i]=double.NegativeInfinity; Stop[i]=double.PositiveInfinity; } }
    public static Cell At(int k)=>new(Apart*(k+1),5,5);
    int First(int k) { double t=Math.Min(Now,Stop[k])-2.3-7.1*k; return 60000-12*(t<0?0:1+(int)(t/29.9)); }
    public bool Read(Cell p,out ushort cube,out ushort units)
    {
        cube=1; units=0; if(Fail()) { Failed++; return false; } long k=p.X/Apart-1,i=p.X%Apart; if(p.Y!=5 || p.Z!=5 || k<0 || k>=count || i>=cubes) return true;
        cube=88; units=(ushort)(i==0?First((int)k):500); return true;
    }
    public WorkSignal Probe(Footprint map,ushort kind,double t)
    {
        int k=(int)(map.Root.X/Apart-1); double before=seen[k]; seen[k]=t; bool moved=Now>worked; worked=Now; // a frozen timer proves nothing
        return Now>=Stop[k] ? WorkSignal.Stopped : moved && t-before is >0 and <=7 ? WorkSignal.Advancing : WorkSignal.Waiting;
    }
}
static class Old
{
    static int fail;
    static void Say(string name,bool ok,string what) { if(!ok) fail++; Console.WriteLine($"{(ok?"PASS":"FAIL")} {name}: {what}"); }
    public static int Go()
    {
        Console.WriteLine("Fixture DLL "+typeof(Surveys).Assembly.Location);
        foreach(double seconds in new[]{5.0,60,600})
        {
            var rock=new Rocks(1,1); var reg=new Surveys(); var w=reg.Attach(Rocks.At(0),null); w.SetDistance(5); double time=0; var path=new List<string>();
            void Frame(bool paused) { time+=1/60.0; if(!paused) rock.Now+=1/60.0; reg.Tick(rock,time,1024,100); }
            for(int i=0;i<60*75;i++) Frame(false); string before=w.Data.Label;
            void Look() { if(path.LastOrDefault()!=w.Data.Label) path.Add(w.Data.Label); }
            for(int i=0;i<60*seconds;i++) { Frame(true); Look(); } for(int i=0;i<60*70;i++) { Frame(false); Look(); }
            Say($"pause menu {seconds:F0} s keeps ACTIVE",before=="ACTIVE" && path.Count==1,before+", then "+string.Join(" > ",path));
        }
        foreach(var (name,cells,chance,busy) in new[]{("2 % of all reads fail",1,.02,false),("0.2 % of all reads fail, 120 cubes",120,.002,false),("chunk busy 0.3 s of every 1.5 s",1,0.0,true)})
        {
            var rock=new Rocks(1,cells); var random=new Random(4); var reg=new Surveys(); var w=reg.Attach(Rocks.At(0),null); w.SetDistance(5); double time=0,first=-1; int bad=0,lost=0; bool last=true;
            rock.Fail=()=>busy && time%1.5<.3 || random.NextDouble()<chance;
            for(int i=0;i<60*180;i++) { time+=1/60.0; rock.Now=time; reg.Tick(rock,time,1024,100); bool on=w.Data.State==OreMonitorState.Active; if(on && first<0) first=time; if(first>=0 && !on) { bad++; if(last) lost++; } last=on || first<0; }
            Say(name+": ACTIVE is reached and kept",first>=0 && bad==0,FormattableString.Invariant($"{rock.Failed} failed reads in 180 s, ACTIVE {(first<0?"never":$"after {first:F1} s")}, then lost {lost} times, {bad/60.0:F1} s in all"));
            reg.Detach(w);
        }
        foreach(var (n,fps) in new[]{(1,60),(1,15),(2,30),(4,60)})
        {
            var rock=new Rocks(n,60000); var reg=new Surveys(); var all=Enumerable.Range(0,n).Select(k=>reg.Attach(Rocks.At(k),null)).ToArray(); double time=0; foreach(var w in all) w.SetDistance(5);
            void Step() { time+=1.0/fps; rock.Now=time; reg.Tick(rock,time,1024,1000); }
            double Until(Func<bool> done,double most) { double from=time; while(!done() && time-from<most) Step(); return done()?time-from:-1; }
            double first=Until(()=>all.All(w=>w.Data.State==OreMonitorState.Active),200); for(double end=time+30;time<end;) Step();
            rock.Stop[0]=time; double stop=Until(()=>all[0].Data.State==OreMonitorState.Paused,60);
            Say($"{n} x 60000 cubes at {fps} fps: ACTIVE, and a stop is seen within 1.1 s",first>=0 && stop is >=0 and <=1.1,FormattableString.Invariant($"ACTIVE {(first<0?"never within 200 s":$"after {first:F1} s")}, stop seen {(stop<0?"never within 60 s":$"after {stop:F2} s")}"));
        }
        // Back after 60 s beyond the sleep distance. Outside a start-up dev.3 gave the lamps the state of the reading directly (OreMonitorMod.LateUpdate).
        foreach(int cubes in new[]{1,2100,60000})
        {
            var rock=new Rocks(1,cubes); var reg=new Surveys(); var w=reg.Attach(Rocks.At(0),null); double time=0; w.SetDistance(5); var path=new List<string>(); int other=0;
            void Step() { time+=1/60.0; rock.Now=time; reg.Tick(rock,time,1024,1000); }
            for(int i=0;i<60*75;i++) Step(); string before=w.Data.State.ToString(); w.SetDistance(80); for(int i=0;i<60*60;i++) Step(); w.SetDistance(5); double back=time;
            for(int i=0;i<60*8;i++) { Step(); string s=w.Data.State.ToString(); if(s!=before) other++; if(path.LastOrDefault()?.EndsWith(s)!=true) path.Add(FormattableString.Invariant($"{time-back:F2} s:{s}")); }
            Say($"back at {cubes} cubes: the lamps stay {before}",other==0,string.Join(" > ",path)+$", {other} pictures in another state");
        }
        Console.WriteLine($"RESULT {fail} of 13 failed"); return fail;
    }
}
