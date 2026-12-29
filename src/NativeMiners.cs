using System;
using System.Collections.Generic;
using System.Threading;

namespace Ridas.OreMonitor
{
    // Called lazily once per batch of due surveys. The game list has no public writer lock.
    // Enumerate with version checking, reject torn samples and never alter the registry.
    internal sealed class NativeMiners
    {
        const int Limit=1024;
        struct Sample
        {
            public Cell Target;
            public ushort Raw;
            public WorkSignal Signal;
            public float Timer;
            public double Progress;
        }
        Dictionary<OreExtractor,Sample> current=new Dictionary<OreExtractor,Sample>();
        Dictionary<OreExtractor,Sample> scratch=new Dictionary<OreExtractor,Sample>();
        double stamp=double.NegativeInfinity;
        bool available;
        internal void Clear()
        {
            current.Clear(); scratch.Clear(); stamp=double.NegativeInfinity;
        }
        internal WorkSignal Probe(Footprint map,ushort kind,double now)
        {
            if(now!=stamp)
            {
                available=Capture(now); stamp=now;
                if(!available) { current.Clear(); scratch.Clear(); }
            }
            if(!available) return WorkSignal.Uncertain;
            WorkSignal result=WorkSignal.NoLink;
            ushort raw=OreExtractor.ConvertToRawOre(kind);
            foreach(var m in current.Values)
            {
                if(m.Raw!=raw || !map.Contains(m.Target)) continue;
                if(m.Signal==WorkSignal.Advancing) return m.Signal;
                if(result==WorkSignal.NoLink || m.Signal==WorkSignal.Waiting) result=m.Signal;
            }
            return result;
        }
        bool Capture(double now)
        {
            var list=EntityManager.maOreExtractors;
            if(list==null || list.Count>Limit) return false;
            scratch.Clear();
            try
            {
                foreach(var e in list)
                {
                    if(e==null || e.mbDelete) continue;
                    if(scratch.Count>=Limit) return false;
                    var s=e.mSegment;
                    if(s==null || s.IsRetiring || !s.mbInitialGenerationComplete || s.mbLoading) continue;
                    var state=e.State;
                    ushort raw=e.mnOreType;
                    long x=Volatile.Read(ref e.ExtractionX),y=Volatile.Read(ref e.ExtractionY),z=Volatile.Read(ref e.ExtractionZ);
                    var target=x!=0 ? new Cell(x,y,z) :
                        new Cell(Volatile.Read(ref e.EntryX),Volatile.Read(ref e.EntryY),Volatile.Read(ref e.EntryZ));
                    float timer=Volatile.Read(ref e.mrTimeUntilNextOre);
                    if(e.State!=state || e.mnOreType!=raw || x!=Volatile.Read(ref e.ExtractionX) ||
                        y!=Volatile.Read(ref e.ExtractionY) || z!=Volatile.Read(ref e.ExtractionZ) ||
                        (x==0 && (target.X!=Volatile.Read(ref e.EntryX) || target.Y!=Volatile.Read(ref e.EntryY) || target.Z!=Volatile.Read(ref e.EntryZ))) ||
                        e.mbDelete || s!=e.mSegment || s.IsRetiring) return false;
                    if(target.X==0 || raw==0) continue;
                    var m=new Sample{Raw=raw,Target=target,Timer=timer,Signal=WorkSignal.Waiting,Progress=double.NegativeInfinity};
                    if(e.IsGunked() || state==OreExtractor.eState.eOutOfPower || state==OreExtractor.eState.eOutOfStorage ||
                        state==OreExtractor.eState.eOutOfPowerVeinDepleted || state==OreExtractor.eState.eOutOfStorageVeinDepleted ||
                        state==OreExtractor.eState.eIdleForever || state==OreExtractor.eState.eDrillStuck)
                        m.Signal=WorkSignal.Stopped;
                    else if((state==OreExtractor.eState.eMining || state==OreExtractor.eState.eVeinDepleted) &&
                        current.TryGetValue(e,out var old) && old.Raw==raw && old.Target.Equals(target) &&
                        stamp<now && now-stamp<=7)
                    {
                        // UpdateMining and UpdateVeinDepleted decrement this timer only after a power debit.
                        // The timer is activity evidence, never a source of resource quantities.
                        m.Progress=timer<old.Timer && timer>=0 ? now : old.Progress;
                        if(now-m.Progress<=1.25) m.Signal=WorkSignal.Advancing;
                    }
                    scratch[e]=m;
                }
            }
            catch(InvalidOperationException) { return false; }
            if(list!=EntityManager.maOreExtractors) return false;
            (current,scratch)=(scratch,current); scratch.Clear(); return true;
        }
    }
}
