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
        test("inclusive ranges",new float[]{0,10,10.1f,20,20.1f,34.99f,35,80}.Select(Watch.Cadence).SequenceEqual(new[]{1,1,2,2,5,5,0,0}));
        {
            var f=new Field{Signal=WorkSignal.Advancing}; f.Put(p,10000);
            var reg=new Surveys(); var near=reg.Attach(p,null);var far=reg.Attach(p,null);
            near.SetDistance(30);far.SetDistance(30);
            reg.Tick(f,0,1024,100);reg.Tick(f,.01,1024,100);
            far.SetDistance(35);reg.Tick(f,1,1024,100);
            f.Put(p,9970); far.SetDistance(30);reg.Tick(f,2,1024,100);
            test("shared site wakes before 5s, no duplicate pass",near.Site==far.Site && far.Data.Amount==9970 && near.Site.Passes==3);
        }
        foreach(int ready in new[]{2,5,10,13,20,35,62,999})
        {
            // The amount is known from the start, the rate only after "ready" seconds.
            var boot=new Startup(true);
            int reveal=-1; bool hidden=true, whole=true;
            for(int i=0;i<=70*60;i++)
            {
                double t=i/60d;
                var a=new Reading(89,t<ready?Quality.Sampling:Quality.Complete,266185,266185,t<ready?-1:240,true);
                if(boot.Pending && boot.Ready(t,a)) { boot.Finish(); reveal=i; whole=a.Rate==240 && a.Eta=="18h 30m" && a.PercentText=="100.00%"; }
                if(!boot.Pending) continue;
                var c=boot.Cover(t,a);
                hidden&=c.Kind==89 && c.Amount<0 && c.Baseline==0 && c.Rate<0 && c.PercentText=="---%" && c.Eta=="---" && c.State==OreMonitorState.Scanning;
            }
            Console.WriteLine($"START ready={ready} revealFrame={reveal} fps=60");
            test("startup hidden until every value is ready "+ready,hidden && whole && reveal==(ready==999?-1:60*Math.Max(10,ready)));
        }
        var fresh=new Startup(true); fresh.Begin(1); fresh.Begin(8); // the second one: its model was built again
        test("placement directly to PAUSED, view recreated",!fresh.Ready(10.999,P(9,10)) && fresh.Cover(10.999,P(9,10)).State==OreMonitorState.Scanning &&
            fresh.Ready(11,P(9,10)) && P(9,10).State==OreMonitorState.Paused && P(9,10).Eta=="∞");
        test("a loaded monitor has no artificial delay, but the same demand for complete data",new Startup(false).Ready(0,P(9,10)) &&
            !new Startup(false).Ready(9999,new Reading(89,Quality.Sampling,9,10,-1,true)));
        test("nothing is complete without ore, BASE, activity and rate",!Startup.Complete(new Reading(0,Quality.Complete,9,10,0)) && !Startup.Complete(new Reading(2021,Quality.Complete,9,10,0)) &&
            !Startup.Complete(P(9,0)) && !Startup.Complete(new Reading(88,Quality.Sampling,9,10,-1,true)) && !Startup.Complete(new Reading(88,Quality.Stale,9,10)) &&
            Startup.Complete(P(0,10)) && Startup.Complete(new Reading(88,Quality.Complete,9,10,3,true)));
        {
            var f=new Field{Signal=WorkSignal.Advancing};
            var s=new Surveys();var a=s.Attach(p,null);bool valid=true;
            for(int i=0;i<=158;i++)
            {
                f.Put(p,5000-10*Math.Min(3,i/30)); s.Tick(f,i,1024,100);
                // Cuts at 30, 60 and 90 s: exactly 20/min while they keep coming. Then none for 68 s with the machine still working:
                // the rolling minute may fall, but it is never a stop, a zero or an endless time.
                valid&=a.Data.Working && (i<32 || (i<120 ? a.Data.Rate==20 : a.Data.Rate>0) && a.Data.Eta!="∞" && a.Data.Eta!="---");
            }
            test("30s cycles measured 20/min, a gap of over 60s with native work is not a stop",valid);
            f.Signal=WorkSignal.Stopped;s.Tick(f,159,1024,100);
            f.Put(p,4900);s.Tick(f,160,1024,100);
            test("manual loss during verified stop never starts the motor",a.Data.Rate==0 && a.Data.Eta=="∞");
            f.Signal=WorkSignal.Uncertain;s.Tick(f,161,1024,100);
            test("unknown no false stop or zero",a.Data.Rate<0 && a.Data.State==OreMonitorState.Scanning);
            f.Signal=WorkSignal.Advancing;s.Tick(f,162,1024,100);
            test("resume before measurements",a.Data.Working && a.Data.Rate<0 && a.Data.Eta=="---");
        }
        foreach(var d in new[]{5,15,30})
        {
            var f=new Field{Signal=WorkSignal.Waiting}; f.Put(p,8000);
            var reg=new Surveys(); var w=reg.Attach(p,null); w.SetDistance(d);
            int last=-1; bool cadence=true, zero=false, resumed=false; double start=-1,stop=-1,restart=-1;
            for(int i=0;i<=60*155;i++) // this deposit loses ore every second and so has no quiet moment: a rebuilt rate needs 61.2 s after the restart
            {
                double t=i/60d;
                f.Signal=t<.1?WorkSignal.Waiting:t<70.1?WorkSignal.Advancing:t<80.1?WorkSignal.Stopped:WorkSignal.Advancing;
                f.Put(p,8000-(int)Math.Min(t,70)-(int)Math.Max(t-80,0));
                int n=f.Reads;reg.Tick(f,t,1024,100);
                if(n!=f.Reads) { if(last>=0 && i-last!=60*w.Period) cadence=false; last=i; }
                // IV.R4: work proven before a rate exists is RESUMING here. In the game the start-up covers it with SCANNING (Startup).
                if(w.Data.State is OreMonitorState.Active or OreMonitorState.Resuming && start<0) start=t-.1;
                if(t==70) test("rolling measured before stop "+d,w.Data.Rate==60);
                if(t>=70.1 && stop<0 && w.Data.State==OreMonitorState.Paused)
                {stop=t-70.1;zero=w.Data.Rate==0 && w.Data.Eta=="∞";}
                if(t>=80.1 && restart<0 && w.Data.State==OreMonitorState.Resuming)
                {restart=t-80.1;resumed=w.Data.Rate<0 && w.Data.Eta=="---" && w.Data.Label=="RESUMING";}
            }
            Console.WriteLine($"RESPONSE d={d} period={w.Period} startS={start:F3} stopS={stop:F3} restartS={restart:F3} cycles={w.Site.Passes-1}");
            test("cadence, stop, restart and rebuilt history "+d,cadence && zero && resumed && w.Data.Rate==60 && w.Data.State==OreMonitorState.Active && new[]{start,stop,restart}.All(a=>a>=0 && a<=w.Period));
        }
        {
            var f=new Field();f.Put(p,9000);
            var reg=new Surveys();var a=reg.Attach(p,null);var b=reg.Attach(p,null);
            a.SetDistance(5);b.SetDistance(25);
            for(int i=0;i<=600;i++)reg.Tick(f,i/60d,1024,100);
            test("one shared near and far observer",a.Site==b.Site && a.Site.Passes==12 && a.Data.State==OreMonitorState.Paused);
            a.SetDistance(35);for(int i=601;i<=1200;i++)reg.Tick(f,i/60d,1024,100);
            test("only far remains, two updates over 10s",b.Site.Passes==14);
            b.SetDistance(36);f.Put(p,2000); f.Reads=0;
            for(int i=1201;i<=1800;i++)reg.Tick(f,i/60d);
            test("sleep no reads, retained map",f.Reads==0 && a.Saved.Map!=null && !a.Data.Valid);
            a.SetDistance(5);reg.Tick(f,30.1,1024,100);
            test("immediate wake, no false delta",a.Data.Amount==2000 && a.Data.Baseline==9000 && a.Data.Rate<0 && a.Data.State==OreMonitorState.Scanning);
            f.Put(p,1999);reg.Tick(f,31.2,1024,100);test("manual drop active",a.Data.Working);
            reg.Tick(f,32.2,1024,100);reg.Tick(f,33.3,1024,100);
            test("a short gap is not a stop",a.Data.Working);
            f.Signal=WorkSignal.Stopped; reg.Tick(f,34.3,1024,100);
            test("verified stop",a.Data.State==OreMonitorState.Paused);
            f.Reads=0;
            for(int i=0;i<120;i++){a.SetDistance(i%2==0?35.1f:34.9f);reg.Tick(f,35+i/60d,1024,100);}
            reg.Tick(f,37.3,1024,100);
            Console.WriteLine($"WAKE crossings=120 reads={f.Reads} passes={f.Reads/7} baseline={a.Data.Baseline}");
            test("coalesced crossings, verified stop",f.Reads<=9*7 && a.Data.Amount==1999 && a.Data.Rate==0);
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
        foreach(int n in new[]{1,10,50,100})foreach(bool shared in new[]{false,true})foreach(int d in new[]{5,15,30,35})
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
            test($"grid {n}/{shared}/{d}",s.Count==(shared?1:n) && (d==35?f.Reads==0:Math.Abs(cycles-60/Watch.Cadence(d))<=1));
        }
    }
}
