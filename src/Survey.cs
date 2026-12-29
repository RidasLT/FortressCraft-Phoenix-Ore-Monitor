using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Ridas.OreMonitor
{
    // A measured rate with the amount and the time that belong to it. Outlives a sleep, an unreadable moment and the model of the monitor.
    public readonly struct Pace
    {
        internal readonly Reading Data;
        internal readonly double At;
        internal Pace(Reading data,double at) { Data=data; At=at; }
        internal bool Resuming => Data.Working && Data.Rate<0;
    }

    // Only one discovery owns the frontier. Reconciliation thereafter walks the frozen membership,
    // including mined gaps, and checks the outside boundary for changes. Never follows a new seam.
    public sealed class Survey
    {
        public Record Saved { get; private set; }
        public Reading Data { get; private set; }
        public int Observers { get; internal set; }
        public int Passes { get; private set; }
        public bool Ready => Saved.Map!=null;
        public double Next { get; private set; }
        internal readonly Cell Start;
        internal Footprint map;
        readonly Activity activity=new Activity();
        internal int Period=1,Demand;
        double lastWake=double.NegativeInfinity;
        double maxGap=4;
        internal void Excuse(double seconds) => maxGap+=seconds; // until the next complete pass
        internal void RequestFresh(double now)
        {
            // A second screen can wake while another observer kept this survey running.
            if(Period>0 && cursor==0 && Ready)
                Next=Math.Min(Next,Math.Max(now,lastValid+.25));
        }
        internal void Schedule(int interval,double now)
        {
            if(interval==Period) return;
            int old=Period; Period=interval;
            if(interval==0)
            {
                Keep(); activity.Reset(rest.Resuming); cursor=0; previous=false; confirmZero=false;
                Present(Quality.Finding);
                return;
            }
            if(old==0)
            {
                // A real wake is due immediately. Coalesce repeated boundary crossings
                // within a quarter second, without polling during sleep.
                Next=now>=lastWake ? Math.Max(now,lastWake+.25) : now;
                if(Next==now) lastWake=now; lastValid=double.NegativeInfinity;
                maxGap=interval+3;
            }
            else if(interval<old)
            {
                Next=Math.Min(Next,Math.Max(now,lastValid+.25));
            }
            else if(cursor==0 && Data.Valid) Next=lastValid+interval;
            maxGap=Math.Max(maxGap,interval+3);
        }
        internal Pace Last => Data.Rate>=0 || Data.Working ? new Pace(Data,lastValid) : rest;
        Pace rest;
        void Keep() => rest=Last;
        // The last rate holds again if the machines run and the deposit has lost what that rate predicts, give or take one 30 s run of every
        // machine and the drift between their clock and this one. If not, or if they stand still, it is measured anew.
        void Recall()
        {
            var old=rest.Data;
            if(old.Rate<=0 || !Data.Valid || Data.Rate<0 && !Data.Working) return;
            double lost=old.Amount-Data.Amount, due=old.Rate*(lastValid-rest.At)/60;
            if(Data.Rate<0 && Math.Abs(lost-due)<=old.Rate/2+due*.005) Data=activity.Resume(Data,old.Rate);
            rest=default;
        }
        int cursor;
        long sum;
        ushort[] values, nextValues;
        bool[] gone, nextGone;
        bool previous, suspicious, confirmZero;
        double nextSignal;
        internal bool Poll(IMiningSignals feed,double now)
        {
            // A pass that is due looks for itself. One over a large deposit takes seconds, so the machines are looked at in between.
            if(!Data.Valid || Data.Amount==0 || now<nextSignal || cursor==0 && now>=Next) return false;
            nextSignal=now+1;
            Data=activity.Observe(Saved.Kind,Data.Amount,Saved.Baseline,
                feed.Probe(map,Saved.Kind,now),now,maxGap,false);
            Recall();
            return true;
        }
        double lastValid=double.NegativeInfinity, began, read;
        internal Survey(Cell support,Record saved,Pace last=default)
        {
            Start=support; Saved=saved; map=saved.Map; rest=last;
            if(last.Resuming) activity.Reset(true); // rebuilt view, same restart, no rate
            if (map!=null) Allocate();
            Present(saved.Lost?Quality.Unknown:Quality.Finding); // a saved deposit is being read too, not yet unreadable
        }
        void Allocate()
        {
            values=new ushort[map.Count]; nextValues=new ushort[map.Count];
            gone=new bool[map.Count]; nextGone=new bool[map.Count];
        }
        void Present(Quality q) => Data=new Reading(Saved.Kind,q,Saved.Last,Saved.Baseline);
        // The game takes hold of a chunk for a moment whenever it builds, digs or removes a cube there. The pass then waits at the same
        // cell. Only a longer silence means that the deposit cannot be read.
        double busy=double.NaN;
        internal bool Waiting => !double.IsNaN(busy);
        void Hold(double now)
        {
            if(!Waiting) busy=now;
            if(now-busy>=(Ready?1:.5)) Invalidate(Quality.Stale,now);
            else Next=now+(Data.Valid || !Ready?.03:.2);
        }
        internal void Invalidate(Quality q,double now)
        {
            busy=double.NaN;
            if(q==Quality.Stale) Keep(); else rest=default;
            activity.Reset(); confirmZero=false; cursor=0; sum=0; suspicious=false;
            // Keep the failed prefix until the scheduler retires this discovery.
            Next=now+(q==Quality.Limit?30:1);
            Present(q);
        }
        internal void Expire(double now)
        {
            if(Data.Valid && (now-lastValid>maxGap || now<lastValid))
            {
                Keep(); activity.Reset(); Present(Quality.Stale);
                if(now<lastValid) Next=now;
            }
        }
        internal void Step(IVoxels world,double now,int available)
        {
            if (cursor==0) { began=now; suspicious=false; sum=0; }
            if(map==null) map=new Footprint(Start);
            var p=map.Cells[cursor];
            if(!world.Read(p,out ushort id,out ushort units)) { Hold(now); return; }
            bool discovering=map.Tree==null;
            if (!Ready && (id!=Saved.Kind || OreCatalog.Key(id)==null))
            {
                // The original anchor has gone before we could prove a footprint.
                if(cursor==0) Saved=new Record(Saved.Kind,lost:true);
                Invalidate(cursor==0?Quality.Unknown:Quality.Stale,now); return;
            }
            // All sides first, so that a cell can be repeated.
            Span<ushort> side=stackalloc ushort[6];
            for(int dir=0;dir<6;dir++)
            {
                Cell n=p.Next(dir);
                if(!map.Contains(n) && !world.Read(n,out side[dir],out _)) { Hold(now); return; }
            }
            busy=double.NaN;
            if(cursor>0) maxGap+=now-read; // the time in which a large deposit is being read is no silence
            read=now;
            byte bits=0;
            for(int dir=0;dir<6;dir++)
            {
                Cell n=p.Next(dir);
                if(map.Contains(n) || side[dir]!=Saved.Kind) continue;
                if(!discovering) { Invalidate(Quality.Conflict,now); return; }
                if(map.Count>=available || !map.Add(n)) { Invalidate(Quality.Limit,now); return; }
                bits|=(byte)(1<<dir);
            }
            if(discovering) map.FinishCell(bits);
            else
            {
                bool removed=id!=Saved.Kind;
                if ((removed && id!=1 && !(previous && gone[cursor])) ||
                    (!removed && ((previous && gone[cursor]) || Saved.Last==0 && units>0)))
                { Invalidate(Quality.Conflict,now); return; }
                if(removed) units=0;
                nextGone[cursor]=removed;
                nextValues[cursor]=units;
                // Do not call refills or a bulk edit ordinary mining. Normal in-place losses include
                // the manual gun (25/100/400) and several cutters acting between two observations.
                if(previous && (units>values[cursor] || values[cursor]-units>1600 ||
                    (removed && !gone[cursor] && values[cursor]>400))) suspicious=true;
            }
            sum+=units;
            if(++cursor<map.Count) return;
            cursor=0; Passes++;
            if(discovering)
            {
                Allocate();
                Next=now;
                return;
            }
            if(!Ready)
            {
                // Confirmed membership before accepting the initial total. An initially empty
                // or unvalued resource must never manufacture a depletion notification.
                if(sum==0) { Invalidate(Quality.Unknown,now); return; }
                Saved=new Record(Saved.Kind,map,sum,sum);
            }
            if(sum==0 && !confirmZero)
            {
                Invalidate(Quality.Stale,now); confirmZero=true; Next=now+.25; return;
            }
            confirmZero=sum==0;
            bool reset=suspicious || sum>Saved.Last || now-began>maxGap;
            if(reset) activity.Reset();
            (gone,nextGone)=(nextGone,gone); (values,nextValues)=(nextValues,values); previous=true;
            if(Saved.Last!=sum) Saved=new Record(Saved.Kind,map,Saved.Baseline,sum);
            var signal=world is IMiningSignals feed ? feed.Probe(map,Saved.Kind,now) : WorkSignal.NoLink;
            Data=activity.Observe(Saved.Kind,sum,Saved.Baseline,signal,now,maxGap);
            lastValid=now; nextSignal=now+1; maxGap=Period+3;
            Recall();
            Next=Math.Max(began+Period,now+.55);
        }
    }

    public sealed class Watch
    {
        public readonly Cell Support;
        public Survey Site { get; internal set; }
        internal double Retry;
        internal bool Waking;
        public int Period { get; private set; }=1;
        public static int Cadence(float distance) => distance<=10?1:distance<=20?2:distance<OreMonitorSettings.DisplayDarkFrom?5:0;
        public void SetDistance(float distance)
        {
            int next=Cadence(distance);
            if(Period==0 && next!=0) { Waking=true; Retry=0; waiting=Quality.Finding; }
            Period=next;
        }
        internal Record retained;
        public Pace Pace { get; internal set; } // from the time before this watch began, and again when it has ended
        internal Quality waiting;
        public Record Saved => Site?.Saved ?? retained;
        public Reading Data => Site?.Data ?? new Reading(retained.Kind,waiting,retained.Last,retained.Baseline);
        internal Watch(Cell p,Record saved)
        { Support=p; retained=saved; waiting=saved.Lost?Quality.Unknown:Quality.Finding; }
    }

    public sealed class Surveys
    {
        const int MaxSites=128, MaxMembers=262144;
        readonly List<Survey> sites=new List<Survey>();
        readonly List<Watch> pending=new List<Watch>();
        Survey discovering;
        Footprint blocked;
        ushort blockedType;
        double retryBoundary, ticked=double.NaN;
        Quality blockedQuality;
        int turn, used;
        public int Count => sites.Count;
        public Watch Attach(Cell support,Record saved,Pace last=default)
        {
            var w=new Watch(support,saved??new Record()) { Pace=last };
            if(!w.Saved.Lost) pending.Add(w);
            owners.Add(w); return w;
        }
        public void Detach(Watch w)
        {
            owners.Remove(w); pending.Remove(w);
            var s=w.Site;
            if(owners.Count==0) blocked=null;
            if(s==null) return;
            w.retained=s.Saved; w.Pace=s.Last; w.Site=null;
            if(--s.Observers!=0) return;
            if(s==discovering) discovering=null;
            if(s.Ready) used-=s.Saved.Map.Count;
            sites.Remove(s);
        }
        void Connect(Watch w,Survey s)
        {
            pending.Remove(w); w.Site=s; w.retained=null; s.Observers++;
        }
        void Resolve(IVoxels world,double now)
        {
            // Give saved associations precedence over a new monitor on the same vein.
            int k=-1;
            for(int i=0;i<pending.Count;i++)
            {
                Watch a=pending[i];
                if(a.Period==0 || a.Retry>now) continue;
                if(a.retained.Map!=null) { k=i; break; }
                if(k<0 && discovering==null) k=i;
            }
            if(k<0) return;
            var w=pending[k]; var r=w.retained;
            w.Retry=now+1;
            if(r.Map==null)
            {
                if(!world.Read(w.Support,out ushort cube,out _)) { w.waiting=Quality.Stale; return; }
                if(OreCatalog.Key(cube)==null || (r.Kind!=0 && r.Kind!=cube))
                {
                    w.retained=new Record(r.Kind==0?cube:r.Kind,lost:true);
                    pending.RemoveAt(k); w.waiting=Quality.Unknown; return;
                }
                if(r.Kind==0) w.retained=r=new Record(cube);
                if(blocked!=null && now<retryBoundary && blockedType==cube && blocked.Contains(w.Support))
                { w.waiting=blockedQuality; w.Retry=retryBoundary; return; }
            }
            foreach(var existing in sites)
            {
                if(!existing.Ready || existing.Saved.Kind!=r.Kind || !existing.Saved.Map.Contains(w.Support)) continue;
                if(r.Map!=null && (!existing.Saved.Map.Root.Equals(r.Map.Root) ||
                    !existing.Saved.Map.Tree.AsSpan().SequenceEqual(r.Map.Tree) || existing.Saved.Baseline!=r.Baseline))
                { w.waiting=Quality.Conflict; return; }
                if(existing.Period==0 || w.Period<existing.Period) existing.Schedule(w.Period,now);
                Connect(w,existing); return;
            }
            if(sites.Count>=MaxSites || used+(r.Map?.Count??1)>MaxMembers)
            { w.waiting=Quality.Limit; return; }
            var s=new Survey(w.Support,r,w.Pace){Period=w.Period};
            if(!s.Ready) discovering=s; else used+=r.Map.Count;
            sites.Add(s); Connect(w,s);
        }
        // Single main-thread pump, never one budget per entity. Max seven reads per work item.
        public int Awake { get; private set; }
        public int Tick(IVoxels world,double now,int budget=1024,double millis=.85)
        {
            long start=Stopwatch.GetTimestamp();
            long ticks=(long)(millis*Stopwatch.Frequency/1000);
            if(now>=retryBoundary) blocked=null;
            // While the picture stood still, nobody could ask. That is no silence of a deposit.
            double still=now-ticked-.5; ticked=now;
            var feed=world as IMiningSignals;
            Awake=0;
            foreach(var site in sites) site.Demand=0;
            foreach(var w in owners)
            {
                if(w.Period==0) continue;
                Awake++;
                var site=w.Site;
                if(w.Waking) { site?.RequestFresh(now); w.Waking=false; }
                if(site!=null && (site.Demand==0 || site.Demand>w.Period)) site.Demand=w.Period;
            }
            foreach(var site in sites)
            {
                site.Schedule(site.Demand,now);
                if(site.Period==0) continue;
                if(still>0) site.Excuse(still);
                site.Expire(now);
            }
            // Forget a partially built tree only. The anchor stays queued for fresh discovery.
            if(discovering!=null && discovering.Period==0)
            {
                foreach(var w in owners) if(w.Site==discovering)
                {
                    w.retained=discovering.Saved; w.Site=null; pending.Add(w); break;
                }
                sites.Remove(discovering); discovering=null;
            }
            if(Awake==0) return 0;
            int work=0, idle=0;
            while(work<budget && (work==0 || Stopwatch.GetTimestamp()-start<ticks))
            {
                if(pending.Count>0 && (work%16==0 || sites.Count==0))
                {
                    Resolve(world,now);
                    work++;
                }
                if(sites.Count==0 || work>=budget) break;
                if(idle>=sites.Count)
                {
                    if(pending.Count==0 || discovering!=null) break;
                    int before=pending.Count;
                    Resolve(world,now); work++;
                    if(pending.Count==before) break;
                    idle=0; continue;
                }
                if(turn>=sites.Count) turn=0;
                var s=sites[turn++];
                if(s.Period==0 || s.Saved.Lost) { idle++; continue; }
                // Signal-only observations never walk the deposit or feed the rate window.
                if(feed!=null && s.Poll(feed,now)) work++;
                if(s.Next>now) { idle++; continue; }
                idle=0; work++;
                s.Step(world,now,MaxMembers-used);
                if(s!=discovering) continue;
                if(s.Ready) { used+=s.Saved.Map.Count; discovering=null; }
                else if(s.Next>now && !s.Waiting)
                {
                    // A blocked frontier cannot stall other deposits.
                    for(int i=0;i<owners.Count;i++)
                    {
                        var w=owners[i];
                        if(w.Site!=s) continue;
                        Detach(w); owners.Add(w);
                        if(!w.Saved.Lost)
                        {
                            blocked=s.map; blockedType=s.Saved.Kind;
                            retryBoundary=s.Next; blockedQuality=s.Data.Quality;
                        }
                        w.Retry=s.Next; w.waiting=s.Data.Quality;
                        if(!w.Saved.Lost) pending.Add(w);
                        break;
                    }
                }
            }
            return work;
        }
        readonly List<Watch> owners=new List<Watch>();
    }
}
