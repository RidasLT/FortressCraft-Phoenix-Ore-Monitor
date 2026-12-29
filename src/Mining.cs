using System;

namespace Ridas.OreMonitor
{
    // Decides when SCANNING ends for the first time. Bound to the entity, not to its model or the shared survey, so a refresh, a mining
    // transition or sleep cannot start it again. No Unity calls: entities are created on the load thread.
    public sealed class Startup
    {
        public const double Minimum=10; // seconds, for a newly placed monitor. A loaded one only waits for its data.
        readonly double minimum;
        public double Started { get; private set; }=double.NaN;
        public bool Pending { get; private set; }=true;
        // For a model that is built again: the last confirmed state and the last measured rate
        public OreMonitorState Known { get; internal set; }=OreMonitorState.Scanning;
        internal Pace Pace;
        public Startup(bool placed) { minimum=placed?Minimum:0; }
        public void Begin(double now) { if(double.IsNaN(Started)) Started=now; }
        // Ore, amount, BASE, percentage, activity, rate and remaining time are known. Standing and empty deposits have an exact rate of 0.
        public static bool Complete(Reading r) => r.Quality==Quality.Complete && r.Baseline>0 && OreCatalog.Key(r.Kind)!=null && r.Eta!="---";
        public bool Ready(double now,Reading observed)
        {
            Begin(now);
            // Ordinary start-up still waits for a measured rate. An extractor already cycling
            // on and off at placement may never have one. Show its verified amounts and dashes.
            return now-Started>=minimum && (Complete(observed) || observed.Intermittent &&
                observed.Valid && observed.Baseline>0 && OreCatalog.Key(observed.Kind)!=null);
        }
        // Called in the frame in which the lamps, the status and every number change together.
        public void Finish() => Pending=false;
        // Until then: placeholders. Only a deposit that cannot be measured says so, instead of scanning for ever.
        public Reading Cover(double now,Reading observed)
        {
            Begin(now);
            bool hopeless=observed.Quality==Quality.Limit || observed.Quality==Quality.Conflict || observed.Quality==Quality.Unknown;
            return new Reading(observed.Kind,hopeless && now-Started>=minimum ? observed.Quality : Quality.Finding);
        }
    }

    // The time in which machines can work: real time without the pause menu and a lost window focus, which stop all of them. Time.time would
    // be wrong twice. In a pause it creeps on at a tenth of the speed, so every machine would soon look as if it had lost its power. While the
    // picture stands still it moves by a third of a second at most, but the machines have their own thread and go on.
    public sealed class WorkClock
    {
        double last,still;
        public double Now => last-still;
        public void Frame(double time,bool paused)
        {
            if(paused) still+=time-last;
            last=time;
        }
    }

    public enum WorkSignal { NoLink, Advancing, Waiting, Stopped, Uncertain, Blocked }
    public interface IMiningSignals
    {
        WorkSignal Probe(Footprint map,ushort kind,double now);
    }

    // Activity is independent of the statistical window. Only complete scans enter either path.
    internal sealed class Activity
    {
        readonly Window history=new Window();
        // Progress is polled every second, independently of the 1/2/5 second deposit cadence.
        // Cover the longest 5 s interruption in the low-supply traces plus one poll and 2 s
        // of jitter. This is a stop confirmation period, never a shortcut to a measured rate.
        const double StopConfirmation=8;
        bool running,paused,restarted,intermittent;
        double stoppedAt=double.NaN;
        int still;
        double since=double.NaN, sure, estimate=-1; // sure: when work or a stop was last verified
        long previous=-1;
        internal void Reset(bool resumeOnWake=false)
        {
            running=paused=intermittent=false; restarted=resumeOnWake;
            previous=-1; still=0; since=stoppedAt=double.NaN;
            estimate=-1; history.Reset();
        }
        internal Reading Observe(ushort id,long amount,long baseline,WorkSignal signal,double now,double gap,bool measurement=true)
        {
            if(amount==0) { Reset(); return new Reading(id,Quality.Complete,0,baseline,0); }
            bool loss=measurement && previous>=0 && amount<previous;
            if(double.IsNaN(since)) since=now;
            bool advancing=signal==WorkSignal.Advancing || (signal==WorkSignal.NoLink && loss);
            if(signal==WorkSignal.Stopped || signal==WorkSignal.Blocked)
            {
                // A simultaneous last cut, manual loss or delayed voxel write cannot restart a blocked extractor.
                if(signal==WorkSignal.Stopped && restarted)
                {
                    if(double.IsNaN(stoppedAt)) stoppedAt=now;
                    running=intermittent=true;
                    history.Reset();
                    if(now-stoppedAt>=StopConfirmation) Pause();
                }
                else Pause(); // first confirmed stop or hard fault
                sure=now;
            }
            else if(advancing)
            {
                if(paused || restarted && !running) { history.Reset(); estimate=-1; restarted=true; }
                stoppedAt=double.NaN;
                running=true; paused=false; still=0; since=sure=now;
            }
            else if(signal==WorkSignal.Waiting || signal==WorkSignal.Uncertain)
            {
                // No stale state for an unloaded machine. A known one may miss one progress sample, and a machine that starts again
                // proves it only at the second look at its timer.
                if(signal==WorkSignal.Uncertain || !(running || paused) || now-sure>Math.Max(2.1,gap))
                {
                    // The first timer reading after sleep cannot establish motion. Retain only
                    // restart intent until a second reading, never a cached estimate.
                    if(signal==WorkSignal.Uncertain || running || paused) restarted=false;
                    running=paused=intermittent=false; stoppedAt=double.NaN; estimate=-1; history.Reset();
                }
                still=0; since=now;
            }
            else if(measurement && previous>=0)
            {
                // Only used by loss-only observers. Allow a whole basic 30 s cycle plus sampling jitter.
                if(++still>=2 && now-since>=(running?32:2)) { Pause(); sure=now; }
            }
            if(measurement)
            {
                previous=amount;
                if(!paused && double.IsNaN(stoppedAt))
                {
                    double measured=history.Sample(now,amount,gap);
                    // Do not turn an empty window or a gap between cuts into zero or an artificial countdown.
                    if(running && measured>0) { estimate=measured; restarted=intermittent=false; }
                }
            }
            double rate=paused?0:running?estimate:-1;
            // A single missed timer observation or the gap between two loss-only samples
            // is not a stop. A confirmed interruption stops motion on its very first poll.
            return new Reading(id,rate<0?Quality.Sampling:Quality.Complete,amount,baseline,rate,running,
                running && double.IsNaN(stoppedAt),intermittent);
        }
        internal Reading Resume(Reading r,double rate)
        {
            estimate=rate; return new Reading(r.Kind,Quality.Complete,r.Amount,r.Baseline,rate,true);
        }
        void Pause()
        {
            running=restarted=intermittent=false; stoppedAt=double.NaN; paused=true; estimate=-1; history.Reset();
        }
    }
}
