using Ridas.OreMonitor;

// IV.R4: the first 20 s run without a rate, and without the start-up of the scene, so they read RESUMING here. In the game they are SCANNING.
// A stopped machine that starts again proves it only at the second look at its timer. In between the old, verified stop still counts.
static class Restart
{
    public static void Go(Action<string,bool> test)
    {
        foreach(float d in new[]{5f,15,30})
        {
            var p=new Cell(40,40,40); var f=new Field(); f.Put(p,9000); var reg=new Surveys(); var w=reg.Attach(p,null); w.SetDistance(d);
            string path=""; double back=-1; bool honest=true;
            for(double t=0;t<60;t+=1/60.0)
            {
                f.Signal=t<20?WorkSignal.Advancing:t<30?WorkSignal.Stopped:t<31.5?WorkSignal.Waiting:WorkSignal.Advancing; f.Put(p,9000-(int)(t/30)*12); reg.Tick(f,t,1024,100);
                var r=w.Data; string s=r.Label; if(!path.EndsWith(s)) path+=(path==""?"":" > ")+s;
                if(r.State==OreMonitorState.Paused) honest&=r.Rate==0 && r.Eta=="∞";
                if(t>=30 && back<0 && r.State==OreMonitorState.Resuming) back=t-30;
                if(r.State==OreMonitorState.Resuming) honest&=r.Rate<0 && r.Eta=="---";
            }
            Console.WriteLine(FormattableString.Invariant($"RESTART {d} m: {path}, RESUMING {back:F2} s after the machine started"));
            test($"RESTART {d} m: PAUSED changes straight to RESUMING, without SCANNING",path=="RESUMING > PAUSED > RESUMING" && back is >0 and <=2.6 && honest);
            f.Signal=WorkSignal.Stopped; for(double t=60;t<70;t+=1/60.0) reg.Tick(f,t,1024,100); bool paused=w.Data.State==OreMonitorState.Paused; double lost=-1;
            f.Signal=WorkSignal.Waiting; for(double t=70;t<90;t+=1/60.0) { reg.Tick(f,t,1024,100); if(lost<0 && w.Data.State!=OreMonitorState.Paused) lost=t-70; }
            test($"RESTART {d} m: a stop that is no longer confirmed ends after a few seconds",paused && lost is >1 and <=9.1 && w.Data.State==OreMonitorState.Scanning);
            f.Signal=WorkSignal.Stopped; for(double t=90;t<95;t+=1/60.0) reg.Tick(f,t,1024,100); f.Signal=WorkSignal.Uncertain; for(double t=95;t<96.2;t+=1/60.0) reg.Tick(f,t,1024,100);
            test($"RESTART {d} m: an unloaded machine is unknown at once",w.Data.State==OreMonitorState.Scanning && w.Data.Rate<0);
            reg.Detach(w);
        }
        // An extractor with too little power stops and starts again by itself every few seconds (OreExtractor: it goes on once it holds power for
        // one second). The monitor follows every one of these stops, as it always did, and so has no span to measure a rate in. It must not invent one.
        foreach(double supply in new[]{.8,.5,.2})
        {
            double off=1/supply, on=1/(1-supply), cycle=on+off, worked=0, worst=0, late=0; bool Runs(double t) => t%cycle<on; int turns=0; string last=""; bool invented=false;
            var p=new Cell(41,41,41); var f=new Field(); var reg=new Surveys(); var w=reg.Attach(p,null); w.SetDistance(5);
            for(double t=0;t<240;t+=1/60.0)
            {
                bool runs=Runs(t); if(runs) worked+=1/60.0; f.Signal=runs?WorkSignal.Advancing:WorkSignal.Stopped; f.Put(p,9000-(int)(worked/30)*12); reg.Tick(f,t,1024,100);
                var r=w.Data; if(t<2) continue; invented|=r.Rate>0; if(r.Label!=last) { turns++; last=r.Label; } late=(r.State is OreMonitorState.Active or OreMonitorState.Resuming)==runs ? 0 : late+1/60.0; worst=Math.Max(worst,late);
            }
            Console.WriteLine(FormattableString.Invariant($"UNDERPOWERED {supply:P0} of the power: the machine runs {on:F2} s and stands {off:F2} s, the monitor changed its state {turns} times in 238 s, at most {worst:F2} s behind the machine"));
            test(FormattableString.Invariant($"UNDERPOWERED {supply:P0}: the monitor follows the machine within 1.1 s and never invents a rate"),worst<=1.1 && !invented && turns>20);
            reg.Detach(w);
        }
    }
}
