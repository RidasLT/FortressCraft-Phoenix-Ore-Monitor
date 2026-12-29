using System;

namespace Ridas.OreMonitor
{
    public enum WorkSignal { NoLink, Advancing, Waiting, Stopped, Uncertain }
    public interface IMiningSignals
    {
        WorkSignal Probe(Footprint map,ushort kind,double now);
    }

    // Activity is independent of the statistical window. Only complete scans enter either path.
    internal sealed class Activity
    {
        readonly Window history=new Window();
        bool running,paused,linked,manual;
        int still;
        double since=double.NaN, lastWork;
        long previous=-1;
        WorkSignal prior;
        internal void Reset()
        {
            running=paused=linked=manual=false;
            previous=-1; still=0; since=double.NaN; prior=WorkSignal.NoLink; history.Reset();
        }
        internal Reading Observe(ushort id,long amount,long baseline,WorkSignal signal,double now,double gap)
        {
            if(amount==0) { Reset(); return new Reading(id,Quality.Complete,0,baseline,0); }
            bool loss=previous>=0 && amount<previous;
            bool direct=signal==WorkSignal.Advancing;
            bool blocked=signal==WorkSignal.Stopped;
            bool dropped=linked && signal==WorkSignal.NoLink;
            // A machine can fill its bin on the very tick that yields the final drop.
            // A later drop with every machine still offline is independent loss (e.g. hand mining).
            bool stop=(blocked && prior!=WorkSignal.Stopped) || (dropped && !loss);
            if(signal!=WorkSignal.Uncertain) linked=signal!=WorkSignal.NoLink;
            if(double.IsNaN(since)) since=now;
            if(stop || (blocked && !loss && !manual)) Pause();
            else if(direct || loss)
            {
                if(paused) history.Reset();
                running=true; paused=false; still=0; since=lastWork=now;
                manual=!direct && (blocked || signal==WorkSignal.NoLink);
            }
            else if(signal==WorkSignal.Waiting || signal==WorkSignal.Uncertain)
            {
                // Starting, searching or a changing machine list cannot prove a positive rate.
                if(!running || now-lastWork>Math.Max(2.1,gap))
                { running=paused=false; history.Reset(); }
                still=0; since=now;
            }
            else
            {
                // No matching native extractor. Require a complete stationary interval
                // across at least two reconciliations. No stale 60-second green tail.
                if(previous>=0 && ++still>=2 && now-since>=2) Pause();
            }
            prior=signal; previous=amount;
            double rate=paused ? 0 : history.Sample(now,amount,gap);
            if(!paused && (rate==0 || !running)) rate=-1;
            return new Reading(id,rate<0?Quality.Sampling:Quality.Complete,amount,baseline,rate,running);
        }
        void Pause()
        {
            running=manual=false; paused=true; history.Reset();
        }
    }
}
