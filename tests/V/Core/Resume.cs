using Ridas.OreMonitor;

// IV.R4: RESUMING. A stopped machine starts again: extraction is proven, but no reliable rate exists yet. The deposit, its amount, BASE and
// percentage stay as they are, rate and time show dashes, and ACTIVE follows only when the 60 s measurement (Window) gives a rate.
static class Resume
{
    sealed class Path
    {
        readonly List<string> steps=new();
        // From the first ACTIVE on. Before it the scene covers everything with SCANNING (Startup), which this survey-only test does not run.
        public void See(Reading r) { if(steps.Count==0 && r.State!=OreMonitorState.Active) return; if(steps.Count==0 || steps[^1]!=r.Label) steps.Add(r.Label); }
        // The survey confirms an empty deposit with a second look a quarter of a second later and is STALE in between. The scene keeps the last
        // reading through it (OreMonitorScene, KeepStale), so the player never sees that step. The scene test in the laboratory checks the pictures.
        public string Seen => ToString().Replace(" > STALE > DEPLETED"," > DEPLETED");
        public override string ToString() => string.Join(" > ",steps);
    }
    public static void Go(Action<string,bool> test)
    {
        // Reading: what RESUMING is, and what keeps priority over it
        test("RESUMING: extraction proven, no rate yet",new Reading(88,Quality.Sampling,500,1000,-1,true).State==OreMonitorState.Resuming && new Reading(88,Quality.Sampling,500,1000,-1,true).Label=="RESUMING");
        test("RESUMING shows amount, BASE and percentage, and dashes for rate and time",new Reading(88,Quality.Sampling,500,1000,-1,true) is var r0 && r0.Amount==500 && r0.Baseline==1000 && r0.PercentText=="50.00%" && r0.Eta=="---" && r0.Rate<0 && r0.Valid);
        test("LOW RESOURCE and DEPLETED keep priority over RESUMING",new Reading(88,Quality.Sampling,50,1000,-1,true).State==OreMonitorState.LowResource && new Reading(88,Quality.Complete,0,1000,-1,true).State==OreMonitorState.Depleted);
        test("a measured rate is ACTIVE, a verified stop PAUSED, no evidence SCANNING",new Reading(88,Quality.Complete,500,1000,24,true).State==OreMonitorState.Active && new Reading(88,Quality.Complete,500,1000,0,false).State==OreMonitorState.Paused && new Reading(88,Quality.Sampling,500,1000,-1,false).State==OreMonitorState.Scanning);
        test("RESUMING never ends a start-up: SCANNING stays until the rate is known",!Startup.Complete(new Reading(88,Quality.Sampling,500,1000,-1,true)) && Startup.Complete(new Reading(88,Quality.Complete,500,1000,24,true)));
        test("RESUMING plays the ACTIVE loop with its volume and range, no sound of its own",OreMonitorSettings.SoundFor(OreMonitorState.Resuming)==OreMonitorState.Active && ReferenceEquals(OreMonitorSettings.Of(OreMonitorState.Resuming),OreMonitorSettings.Of(OreMonitorState.Active)) && OreMonitorSettings.Known(OreMonitorState.Resuming) && !OreMonitorSettings.Known(OreMonitorState.Scanning) && !OreMonitorSettings.Known(OreMonitorState.Neutral));
        test("RESUMING is the last state, every older index and setting stays",(int)OreMonitorState.Resuming==6 && (int)OreMonitorState.Active==0 && (int)OreMonitorState.Depleted==3 && OreMonitorSettings.States.Length==4);

        foreach(float d in new[]{5f,15,30})
        {
            // PAUSED -> RESUMING -> ACTIVE
            var p=new Cell(70,70,70); var mine=new Mine(p,60000); mine.Machines.Add((7.3,12,0,75)); mine.Machines.Add((4.1,12,90,double.PositiveInfinity));
            var reg=new Surveys(); var w=reg.Attach(p,null); w.SetDistance(d); var path=new Path();
            double resumed=-1, active=-1; bool honest=true, kept=true, noRescan=true; Survey site=null; Footprint map=null; long baseline=0; Reading first=default;
            for(double t=0;t<180;t+=1/60.0)
            {
                mine.At(t); reg.Tick(mine,t,1024,100); var r=w.Data; if(t>2) path.See(r);
                if(t>=60 && site==null && r.State==OreMonitorState.Active) { site=w.Site; map=w.Saved.Map; baseline=r.Baseline; }
                if(t<90) continue;
                if(site!=null) noRescan&=ReferenceEquals(w.Site,site) && ReferenceEquals(w.Saved.Map,map);
                if(r.State==OreMonitorState.Resuming)
                {
                    if(resumed<0) resumed=t-90;
                    honest&=r.Rate<0 && r.Eta=="---" && r.Label=="RESUMING" && r.Working; // never 0, never the old 24, never infinite
                    kept&=r.Valid && r.Kind==88 && r.Baseline==baseline && Math.Abs(r.Amount-mine.Left(t))<=12 && r.PercentText!="---%";
                }
                if(active<0 && r.State==OreMonitorState.Active) { active=t-90; first=r; }
            }
            Console.WriteLine(FormattableString.Invariant($"RESUME {d} m: {path}, RESUMING {resumed:F2} s after the restart, ACTIVE {active:F2} s after it with {first.Rate:0.##}/min, {first.Eta}"));
            test($"RESUME {d} m: PAUSED > RESUMING > ACTIVE, no SCANNING and no second start-up",path.ToString()=="ACTIVE > PAUSED > RESUMING > ACTIVE");
            test($"RESUME {d} m: RESUMING within 2.6 s of the restart",resumed is >0 and <=2.6);
            test($"RESUME {d} m: while RESUMING rate and time are dashes, never 0, never the old rate",honest);
            test($"RESUME {d} m: while RESUMING ore, amount, BASE and percentage stay valid",kept);
            test($"RESUME {d} m: the deposit is not scanned again",noRescan && site!=null);
            // The rate comes from whole runs of the machine, so it cannot be ready before one run has passed, and the existing 60 s design limits the wait.
            test($"RESUME {d} m: ACTIVE only with a reliable rate, after one run of the machine and within the 60 s measurement",active is >=29.6 and <=62 && Math.Abs(first.Rate-24)<=.5 && first.Eta!="---" && first.Eta!="∞");
            reg.Detach(w);

            // PAUSED -> RESUMING -> PAUSED
            mine=new Mine(p,60000); mine.Machines.Add((7.3,12,0,75)); mine.Machines.Add((4.1,12,90,104)); reg=new Surveys(); w=reg.Attach(p,null); w.SetDistance(d); path=new Path(); double again=-1;
            for(double t=0;t<130;t+=1/60.0) { mine.At(t); reg.Tick(mine,t,1024,100); if(t>2) path.See(w.Data); if(t>=104 && again<0 && w.Data.State==OreMonitorState.Paused) again=t-104; }
            Console.WriteLine(FormattableString.Invariant($"RESUME {d} m, stopped again: {path}, PAUSED {again:F2} s after the second stop, {w.Data.Rate}/min, {w.Data.Eta}"));
            // V: loss of motion is immediate, the label now waits eight seconds for a confirmed stop.
            test($"RESUME {d} m: PAUSED > RESUMING > PAUSED, the second stop confirmed after 8 s plus polling, 0 and endless",path.ToString()=="ACTIVE > PAUSED > RESUMING > PAUSED" && again is >=8 and <=10.2 && w.Data.Rate==0 && w.Data.Eta=="∞");
            reg.Detach(w);

            // RESUMING -> LOW RESOURCE and RESUMING -> DEPLETED: ore taken by hand while the machine has just started again
            foreach(bool all in new[]{false,true})
            {
                mine=new Mine(p,60000); mine.Machines.Add((7.3,12,0,75)); mine.Machines.Add((4.1,12,90,double.PositiveInfinity)); double dig=100; mine.Extra=t=>t<dig?0:all?60000:57500;
                reg=new Surveys(); w=reg.Attach(p,null); w.SetDistance(d); path=new Path(); double seen=-1; bool fair=true; var want=all?OreMonitorState.Depleted:OreMonitorState.LowResource; Reading at=default; bool wasResuming=false;
                for(double t=0;t<120;t+=1/60.0)
                {
                    mine.At(t); reg.Tick(mine,t,1024,100); var r=w.Data; if(t>2) path.See(r);
                    if(t>=dig-.5 && t<dig) wasResuming=r.State==OreMonitorState.Resuming;
                    if(t>=dig && seen<0 && r.State==want) { seen=t-dig; at=r; }
                    if(t>=dig && r.State==OreMonitorState.LowResource) fair&=r.Rate<0 ? r.Eta=="---" : r.Rate>=0; // no invented rate after the dig
                }
                string name=all?"DEPLETED":"LOW RESOURCE";
                Console.WriteLine(FormattableString.Invariant($"RESUME {d} m -> {name}: {path}, {name} {seen:F2} s after the dig, {at.Amount} of {at.Baseline}, {at.PercentText}, {Atlas_Rate(at)}/min, {at.Eta}"));
                bool values=all ? at.Amount==0 && at.Rate==0 && at.Eta=="0 min" && at.PercentText=="0.00%" && w.Data.State==OreMonitorState.Depleted
                                : at.Amount<=3000 && at.Amount>0 && at.Baseline==60000 && (at.Rate<0 ? at.Eta=="---" : true) && fair;
                test($"RESUME {d} m: RESUMING -> {name} within {w.Period+1.6:0.#} s, critical state first, honest values",wasResuming && seen>=0 && seen<=w.Period+1.6 && values && path.Seen=="ACTIVE > PAUSED > RESUMING > "+name);
                reg.Detach(w);
            }
        }
    }
    static string Atlas_Rate(Reading r) => r.Rate<0?"---":r.Rate.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture);
}
