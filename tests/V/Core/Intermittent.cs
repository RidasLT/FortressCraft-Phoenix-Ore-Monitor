using Ridas.OreMonitor;

// The real survey scheduler and Window, driven by independent machine and voxel observations.
static class Intermittent
{
    sealed class Pair : IVoxels, IMiningSignals
    {
        internal readonly Cell a=new(200,40,20), b=new(300,40,20);
        internal readonly Field world=new();
        public bool Read(Cell p,out ushort cube,out ushort units)=>world.Read(p,out cube,out units);
        public WorkSignal Probe(Footprint map,ushort kind,double now)=>map.Root.Equals(a)?world.Signal:WorkSignal.Advancing;
    }
    public static void Go(Action<string,bool> test)
    {
        const WorkSignal on=WorkSignal.Advancing, off=WorkSignal.Stopped;
        foreach(int d in new[]{5,15,30})
        {
            var f=new Pair(); var s=new Surveys();
            var w=s.Attach(f.a,null); w.SetDistance(d); var other=s.Attach(f.b,null);
            bool held=true,motion=true,live=true,isolated=true,stopped=true,early=true;
            var first=default(Reading); int at=-1; long min=60000;
            for(int t=0;t<=230;t++)
            {
                // A verified stop, twelve 3 s runs interrupted for 7 s each, stable work with
                // a different rate, an ordinary stop, a short restart and a long interruption.
                bool runs=t>=15 && (t<135 ? (t-15)%10<3 : t<215 || t>=216 && t<220);
                f.world.Signal=runs?on:off;
                int amount=60000-9*Math.Clamp((t-15)/10,0,12)-12*Math.Max(0,(t-109)/30)-(t>=224?25:0);
                f.world.Put(f.a,amount);
                f.world.Put(f.b,50000-6*((t+21)/30));
                s.Tick(f,t,1024,100);
                var r=w.Data;
                motion&=r.Extracting==runs;
                if(t>=15 && t<135)
                {
                    held&=r.State==OreMonitorState.Resuming && r.Working && r.Rate==-1 && r.Eta=="---" &&
                        OreMonitorSettings.SoundFor(r.State)==OreMonitorState.Active;
                    live&=r.Valid && r.Kind==88 && r.Baseline==60000 && r.Amount-amount is >=0 and <=9 && r.PercentText!="---%";
                    min=Math.Min(min,r.Amount);
                }
                if(t>=135 && t<215)
                {
                    if(r.State==OreMonitorState.Active && at<0) { at=t; first=r; }
                    if(at<0) early&=r.State==OreMonitorState.Resuming && r.Rate==-1 && r.Eta=="---";
                    else early&=r.Rate==24 && r.State==OreMonitorState.Active;
                }
                if(t==215 || t>=228) stopped&=r.State==OreMonitorState.Paused && r.Rate==0 && r.Eta=="∞";
                if(t>=216 && t<228) stopped&=r.State==OreMonitorState.Resuming && r.Rate==-1 && r.Eta=="---";
                if(t>=40) isolated&=w.Site!=other.Site && other.Data.State==OreMonitorState.Active && other.Data.Rate==12;
            }
            Console.WriteLine($"VINTER {d} m: intermittent minimum {min}, stable ACTIVE after {at-135} s, {first.Rate}/min");
            test($"VINTER {d} m: 120 s in RESUMING despite 7 s gaps, dashes and same audio",held);
            test($"VINTER {d} m: activity follows every probe even while the label is held",motion);
            test($"VINTER {d} m: ore, BASE, decreasing amount and percentage remain available",live && min<=59901);
            test($"VINTER {d} m: fresh full cycle after last interruption, never the intermittent rate",early && at-135 is >=30 and <=62 && first.Rate==24 && first.Eta!="---");
            test($"VINTER {d} m: every sample during the eight-second stop confirmation, manual loss ignored",stopped);
            test($"VINTER {d} m: neighbouring deposit maintains its separate rate",isolated);
            s.Detach(w); s.Detach(other);
        }
        {
            var p=new Cell(30,50,60); var f=new Field(); var s=new Surveys(); var w=s.Attach(p,null);
            Reading Observe(int at,WorkSignal sig,int amount=1000)
            {
                f.Signal=sig; f.Put(p,amount); s.Tick(f,at,1024,100); return w.Data;
            }
            Observe(0,off); Observe(1,on); var gap=Observe(2,off); var run=Observe(3,on); var hold=Observe(4,off);
            test("VINTER equal LCD numbers still publish changes in physical motion",!gap.Extracting && run.Extracting && !hold.Extracting &&
                gap.Equals(hold) && !hold.Equals(run) && hold.Label==run.Label && hold.Rate==run.Rate && hold.Amount==run.Amount);
            var low=Observe(5,off,50); var cutting=Observe(6,on,49); var interrupted=Observe(7,off,49);
            test("VINTER exact 5% BASE warning during a short interruption, work and interruption again",
                new[]{low,cutting,interrupted}.All(r=>r.State==OreMonitorState.LowResource && r.Rate==-1 && r.Eta=="---") &&
                !low.Extracting && cutting.Extracting && !interrupted.Extracting);
            Observe(8,off,0); var empty=Observe(9,off,0);
            test("VINTER confirmed zero overrides interrupted LOW RESOURCE",empty.State==OreMonitorState.Depleted && empty.Amount==0 && empty.Rate==0 && !empty.Extracting);
            s.Detach(w);
        }
        {
            // Returning from sleep with a previously valid pace must not resurrect it through a stop.
            var p=new Cell(9,3,8); var f=new Field(); var s=new Surveys(); var w=s.Attach(p,null);
            bool held=true,old=false;
            for(int t=0;t<115;t++)
            {
                w.SetDistance(t is >=65 and <80 ? 40 : 5);
                f.Signal=t<80?on:t<82?off:t%4==0?off:on;
                f.Put(p,10000-12*((t+18)/30)); s.Tick(f,t,1024,100);
                if(t==64) old=w.Data.Rate==24;
                if(t>=82) held&=w.Data.State==OreMonitorState.Resuming && w.Data.Rate==-1;
            }
            test("VINTER confirmed stop on wake clears the previously measured pace",old && held);
            f.Signal=WorkSignal.Uncertain; s.Tick(f,115,1024,100);
            test("VINTER an unknown machine is never kept as active evidence",w.Data.State==OreMonitorState.Scanning && !w.Data.Working && !w.Data.Extracting && w.Data.Rate<0);
            s.Detach(w);
        }
        foreach(bool rebuild in new[]{false,true})
        {
            var p=new Cell(7,12,15); var f=new Field(); f.Put(p,9000); var s=new Surveys(); var w=s.Attach(p,null);
            void Tick(int at,WorkSignal signal) { f.Signal=signal; s.Tick(f,at,1024,100); }
            Tick(0,off); Tick(1,on); Tick(2,off); Tick(3,on);
            int before=f.Reads;
            if(rebuild) s.Detach(w); else w.SetDistance(35);
            for(int t=4;t<30;t++) Tick(t,off);
            bool sleeping=f.Reads==before;
            if(rebuild) w=s.Attach(p,w.Saved,w.Pace); else w.SetDistance(5);
            Tick(30,WorkSignal.Waiting); Tick(31,off);
            bool pausedMotion=!w.Data.Extracting && w.Data.State==OreMonitorState.Resuming && w.Data.Rate<0;
            Tick(32,on); Tick(33,WorkSignal.Waiting);
            bool sustainedMotion=w.Data.Extracting && w.Data.State==OreMonitorState.Resuming && w.Data.Rate<0;
            Tick(34,off); Tick(35,WorkSignal.Waiting);
            test($"VINTER {(rebuild?"rebuild":"wake")}: restart intent survives, single waiting polls preserve motion or confirmed interruption",
                sleeping && pausedMotion && sustainedMotion && !w.Data.Extracting && w.Data.State==OreMonitorState.Resuming && w.Data.Eta=="---");
            s.Detach(w);
        }
        {
            var p=new Cell(8,12,15); var f=new Field(); var s=new Surveys(); var w=s.Attach(p,null);
            bool stable=true;
            for(int t=0;t<=130;t++)
            {
                f.Signal=t%17==0?WorkSignal.Waiting:WorkSignal.Advancing;
                f.Put(p,9000-12*((t+18)/30)); s.Tick(f,t,1024,100);
                if(t>=40) stable&=w.Data.State==OreMonitorState.Active && w.Data.Rate==24 && w.Data.Extracting && w.Data.Eta!="---";
            }
            test("VINTER continuous work with isolated missed timer probes has stable motion and ETA",stable);
            s.Detach(w);
        }
        {
            var p=new Cell(23,12,15); var f=new Field(); var s=new Surveys(); var w=s.Attach(p,null); bool stable=true;
            for(int t=0;t<=130;t++)
            {
                f.Signal=WorkSignal.NoLink; f.Put(p,9000-12*((t+18)/30)); s.Tick(f,t,1024,100);
                if(t>=12) stable&=w.Data.Extracting;
            }
            test("VINTER loss-only fallback keeps motion between regular 30 s cuts",stable && w.Data.Rate==24);
            s.Detach(w);
        }
    }
}
