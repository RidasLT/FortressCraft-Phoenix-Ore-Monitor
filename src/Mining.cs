using System;

namespace Ridas.OreMonitor
{
    // Bound to the entity, not the scene view or the shared survey. No Unity calls on the load thread.
    public sealed class Startup
    {
        public const double Minimum=10;
        public double Started { get; private set; }=double.NaN;
        public bool Pending { get; private set; }
        public Startup(bool placed) { Pending=placed; }
        public void Begin(double now) { if(Pending && double.IsNaN(Started)) Started=now; }
        public Reading Present(double now,Reading observed)
        {
            if(!Pending) return observed;
            Begin(now);
            if(now-Started<Minimum) return new Reading(observed.Kind,Quality.Finding);
            if(!observed.Valid || observed.State==OreMonitorState.Scanning)
            {
                if(observed.Quality==Quality.Limit || observed.Quality==Quality.Conflict ||
                   observed.Quality==Quality.Unknown) return new Reading(observed.Kind,observed.Quality);
                return new Reading(observed.Kind,Quality.Finding);
            }
            Pending=false;
            return observed;
        }
    }

    public enum WorkSignal { NoLink, Advancing, Waiting, Stopped, Uncertain }
    public interface IMiningSignals
    {
        WorkSignal Probe(Footprint map,ushort kind,double now);
    }

    // Activity is independent of the statistical window. Only complete scans enter either path.
    internal sealed class Activity
    {
        readonly Window history=new Window();
        bool running,paused;
        int still;
        double since=double.NaN, lastWork, estimate=-1;
        long previous=-1;
        internal void Reset()
        {
            running=paused=false; previous=-1; still=0; since=double.NaN;
            estimate=-1; history.Reset();
        }
        internal Reading Observe(ushort id,long amount,long baseline,WorkSignal signal,double now,double gap,bool measurement=true)
        {
            if(amount==0) { Reset(); return new Reading(id,Quality.Complete,0,baseline,0); }
            bool loss=measurement && previous>=0 && amount<previous;
            if(double.IsNaN(since)) since=now;
            if(signal==WorkSignal.Stopped)
            {
                // A simultaneous last cut, manual loss or delayed voxel write cannot restart a blocked extractor.
                Pause();
            }
            else if(signal==WorkSignal.Advancing || (signal==WorkSignal.NoLink && loss))
            {
                if(paused) { history.Reset(); estimate=-1; }
                running=true; paused=false; still=0; since=lastWork=now;
            }
            else if(signal==WorkSignal.Waiting || signal==WorkSignal.Uncertain)
            {
                // No stale green for an unloaded machine. Allow one missed progress sample for a known cycle.
                if(signal==WorkSignal.Uncertain || !running || now-lastWork>Math.Max(2.1,gap))
                { running=paused=false; estimate=-1; history.Reset(); }
                still=0; since=now;
            }
            else if(measurement && previous>=0)
            {
                // Only used by loss-only observers. Allow a whole basic 30 s cycle plus sampling jitter.
                if(++still>=2 && now-since>=(running?32:2)) Pause();
            }
            if(measurement)
            {
                previous=amount;
                if(!paused)
                {
                    double measured=history.Sample(now,amount,gap);
                    // Do not turn an empty window or a gap between cuts into zero or an artificial countdown.
                    if(running && measured>0 && (loss || estimate<0)) estimate=measured;
                }
            }
            double rate=paused?0:running?estimate:-1;
            return new Reading(id,rate<0?Quality.Sampling:Quality.Complete,amount,baseline,rate,running);
        }
        void Pause()
        {
            running=false; paused=true; estimate=-1; history.Reset();
        }
    }
}
