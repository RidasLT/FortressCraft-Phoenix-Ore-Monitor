using Ridas.OreMonitor;
using System.Diagnostics;

static class Response
{
    public static void Run(Action<string,bool> test)
    {
        var p=new Cell(100,100,100);
        Reading P(long a,long b)=>new Reading(88,Quality.Complete,a,b,0);
        test("percent exact and boundary safety",P(2691097,2691716).PercentText=="99.98%" && P(100,100).PercentText=="100.00%" &&
            P(99999,100000).PercentText==">99.99%" && P(1,100000).PercentText=="<0.01%" && P(0,100000).PercentText=="0.00%" &&
            P(50001,1000000).State==OreMonitorState.Paused && P(50000,1000000).State==OreMonitorState.LowResource && P(1,0).PercentText=="---%");
        test("ON, OFF, ON at exact seconds",Enumerable.Range(0,6001).All(i=>OreMonitorSettings.ScanLight(i*.001)==(i/1000%2==0)));
        test("inclusive ranges",new float[]{0,10,10.1f,20,20.1f,39.99f,40,80}.Select(Watch.Cadence).SequenceEqual(new[]{1,1,2,2,5,5,0,0}));
        foreach(var d in new[]{5,15,30})
        {
            var f=new Field{Signal=WorkSignal.Waiting}; f.Put(p,8000);
            var reg=new Surveys(); var w=reg.Attach(p,null); w.SetDistance(d);
            int last=-1; bool cadence=true, zero=false, resumed=false; double start=-1,stop=-1,restart=-1;
            for(int i=0;i<=60*105;i++)
            {
                double t=i/60d;
                f.Signal=t<.1?WorkSignal.Waiting:t<70.1?WorkSignal.Advancing:t<80.1?WorkSignal.Stopped:WorkSignal.Advancing;
                f.Put(p,8000-(int)Math.Min(t,70)-(int)Math.Max(t-80,0));
                int n=f.Reads;reg.Tick(f,t,1024,100);
                if(n!=f.Reads) { if(last>=0 && i-last!=60*w.Period) cadence=false; last=i; }
                if(w.Data.State==OreMonitorState.Active && start<0) start=t-.1;
                if(t==70) test("rolling measured before stop "+d,w.Data.Rate==60);
                if(t>=70.1 && stop<0 && w.Data.State==OreMonitorState.Paused)
                {stop=t-70.1;zero=w.Data.Rate==0 && w.Data.Eta=="∞";}
                if(t>=80.1 && restart<0 && w.Data.State==OreMonitorState.Active)
                {restart=t-80.1;resumed=w.Data.Rate<0 && w.Data.Eta=="---";}
            }
            Console.WriteLine($"RESPONSE d={d} period={w.Period} startS={start:F3} stopS={stop:F3} restartS={restart:F3} cycles={w.Site.Passes-1}");
            test("cadence, stop, restart and rebuilt history "+d,cadence && zero && resumed && w.Data.Rate==60 && new[]{start,stop,restart}.All(a=>a>=0 && a<=w.Period));
        }
        {
            var f=new Field();f.Put(p,9000);
            var reg=new Surveys();var a=reg.Attach(p,null);var b=reg.Attach(p,null);
            a.SetDistance(5);b.SetDistance(25);
            for(int i=0;i<=600;i++)reg.Tick(f,i/60d,1024,100);
            test("one shared near and far observer",a.Site==b.Site && a.Site.Passes==12 && a.Data.State==OreMonitorState.Paused);
            a.SetDistance(40);for(int i=601;i<=1200;i++)reg.Tick(f,i/60d,1024,100);
            test("only far remains, two updates over 10s",b.Site.Passes==14);
            b.SetDistance(45);f.Put(p,2000); f.Reads=0;
            for(int i=1201;i<=1800;i++)reg.Tick(f,i/60d);
            test("sleep no reads, retained map",f.Reads==0 && a.Saved.Map!=null && !a.Data.Valid);
            a.SetDistance(5);reg.Tick(f,30.1,1024,100);
            test("immediate wake, no false delta",a.Data.Amount==2000 && a.Data.Baseline==9000 && a.Data.Rate<0 && a.Data.State==OreMonitorState.Scanning);
            f.Put(p,1999);reg.Tick(f,31.2,1024,100);test("manual drop active",a.Data.Working);
            reg.Tick(f,32.2,1024,100);reg.Tick(f,33.3,1024,100);
            test("stationary fallback",a.Data.State==OreMonitorState.Paused);
            f.Reads=0;
            for(int i=0;i<120;i++){a.SetDistance(i%2==0?40.1f:39.9f);reg.Tick(f,34+i/60d,1024,100);}
            reg.Tick(f,36.3,1024,100);
            Console.WriteLine($"WAKE crossings=120 reads={f.Reads} passes={f.Reads/7} baseline={a.Data.Baseline}");
            test("coalesced crossings",f.Reads<=9*7 && a.Data.Amount==1999 && a.Data.Rate<0);
            reg.Detach(a);reg.Detach(b);test("no sleeping cache",reg.Count==0);
        }
        {
            var f=new Field();for(int i=0;i<40000;i++)f.Put(new Cell(i,0,0),500);
            var s=new Surveys();var w=s.Attach(new Cell(0,0,0),null);
            int j=0;bool safe=true;
            while(j<2000 && !w.Data.Valid)
            {
                s.Tick(f,j++/60d,64,100);
                if(j<=900 && (w.Data.Amount>=0 || w.Data.State!=OreMonitorState.Scanning))safe=false;
            }
            Console.WriteLine($"THROTTLED frames={j} simS={j/60d:F3}");
            test("over 15s no invented totals",safe && j>900 && w.Data.Amount==20000000);
        }
        foreach(int n in new[]{1,10,50,100})foreach(bool shared in new[]{false,true})foreach(int d in new[]{5,15,30,40})
        {
            var f=new Field();var s=new Surveys();var all=new List<Watch>();
            for(int i=0;i<n;i++)
            {
                int x=shared?0:i*32;
                for(int j=0;j<16;j++)f.Put(new Cell(x+j,0,0),1000);
                all.Add(s.Attach(new Cell(x+i%16,0,0),null));
            }
            for(int i=0;i<300;i++)s.Tick(f,i/60d);
            foreach(var w in all)w.SetDistance(d);
            for(int i=300;i<900;i++)s.Tick(f,i/60d);
            f.Reads=0; int gc=GC.CollectionCount(0),passes=all[0].Site.Passes;
            long start=Stopwatch.GetTimestamp(),alloc=GC.GetAllocatedBytesForCurrentThread();
            const int frames=3600;
            for(int i=900;i<900+frames;i++){foreach(var w in all)w.SetDistance(d); s.Tick(f,i/60d);}
            long size=GC.GetAllocatedBytesForCurrentThread()-alloc;
            double us=Stopwatch.GetElapsedTime(start).TotalMicroseconds/frames;
            int cycles=all[0].Site.Passes-passes;
            Console.WriteLine($"GRID n={n} shared={shared} d={d} us={us:F3} reads={f.Reads} cycles={cycles} allocB={size} gc0={GC.CollectionCount(0)-gc}");
            test($"grid {n}/{shared}/{d}",s.Count==(shared?1:n) && (d==40?f.Reads==0:Math.Abs(cycles-60/Watch.Cadence(d))<=1));
        }
    }
}
