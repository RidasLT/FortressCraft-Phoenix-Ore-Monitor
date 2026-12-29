using System;
using System.Collections.Generic;
using System.Threading;
using System.Reflection;

namespace Ridas.OreMonitor
{
    // Called lazily once per batch of due surveys. The game list has no public writer lock.
    // Enumerate with version checking, reject torn samples and never alter the registry.
    internal sealed class NativeMiners
    {
        const int Limit=1024;
        struct Sample
        {
            public Cell Target,Location;
            public ushort Cube;
            public long Removed;
            public ushort Raw;
            public WorkSignal Signal;
            public float Timer;
            public double Progress;
        }
        Dictionary<OreExtractor,Sample> current=new Dictionary<OreExtractor,Sample>();
        Dictionary<OreExtractor,Sample> scratch=new Dictionary<OreExtractor,Sample>();
        // 1.00d exposes a read-only cumulative counter to BaseOreMonitor. Bind once, avoid boxing per poll.
        static readonly Func<OreExtractor,long> removed=BindCounter();
        static Func<OreExtractor,long> BindCounter()
        {
            try
            {
                var getter=typeof(OreExtractor).GetProperty("MonitorOreRemoved",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)?.GetGetMethod(true);
                return getter==null?null:(Func<OreExtractor,long>)Delegate.CreateDelegate(typeof(Func<OreExtractor,long>),getter);
            }
            catch(ArgumentException) { return null; }
            catch(MemberAccessException) { return null; }
        }
        // Keep only coordinates, not objects from unloaded segments.
        readonly Dictionary<Cell,Sample> missing=new Dictionary<Cell,Sample>();
        readonly List<Cell> resolved=new List<Cell>();
        double stamp=double.NegativeInfinity;
        bool available;
        internal void Suspend()
        {
            if(current.Count==0) return;
            foreach(var sample in current.Values)
                if(missing.Count<Limit) missing[sample.Location]=sample;
            current.Clear(); scratch.Clear(); stamp=double.NegativeInfinity;
        }
        internal void Clear()
        {
            current.Clear(); scratch.Clear(); missing.Clear(); stamp=double.NegativeInfinity;
        }
        internal WorkSignal Probe(Footprint map,ushort kind,double now,NativeVoxels world)
        {
            if(now!=stamp)
            {
                available=Capture(now,world); stamp=now;
                if(!available) scratch.Clear();
            }
            if(!available) return WorkSignal.Uncertain;
            WorkSignal result=WorkSignal.NoLink;
            ushort raw=OreExtractor.ConvertToRawOre(kind);
            foreach(var m in current.Values)
            {
                if(m.Raw!=raw || !map.Contains(m.Target)) continue;
                if(m.Signal==WorkSignal.Advancing) return m.Signal;
                if(result==WorkSignal.NoLink || m.Signal==WorkSignal.Uncertain ||
                    (m.Signal==WorkSignal.Waiting && result!=WorkSignal.Uncertain) ||
                    (m.Signal==WorkSignal.Stopped && result==WorkSignal.Blocked)) result=m.Signal;
            }
            foreach(var m in missing.Values)
                if(m.Raw==raw && map.Contains(m.Target)) return WorkSignal.Uncertain;
            // A complete registry with no associated machines is idle. Mere quantity loss is not machine evidence.
            return result==WorkSignal.NoLink ? WorkSignal.Blocked : result;
        }
        bool Capture(double now,NativeVoxels world)
        {
            var list=EntityManager.maOreExtractors;
            if(list==null || list.Count>Limit) return false;
            scratch.Clear();
            try
            {
                foreach(var e in list)
                {
                    if(e==null) continue;
                    if(scratch.Count>=Limit) return false;
                    var s=e.mSegment;
                    bool unavailable=s==null || s.IsRetiring || s.mbDestroyed || !s.mbInitialGenerationComplete || s.mbLoading || s.mbLoadRequested;
                    if(e.mbDelete && !unavailable) continue;
                    var state=e.State;
                    ushort raw=e.mnOreType;
                    long x=Volatile.Read(ref e.ExtractionX),y=Volatile.Read(ref e.ExtractionY),z=Volatile.Read(ref e.ExtractionZ);
                    var target=x!=0 ? new Cell(x,y,z) :
                        new Cell(Volatile.Read(ref e.EntryX),Volatile.Read(ref e.EntryY),Volatile.Read(ref e.EntryZ));
                    float timer=Volatile.Read(ref e.mrTimeUntilNextOre);
                    long count=removed==null ? -1 : removed(e);
                    var location=new Cell(e.mnX,e.mnY,e.mnZ);
                    if(e.State!=state || e.mnOreType!=raw || x!=Volatile.Read(ref e.ExtractionX) ||
                        y!=Volatile.Read(ref e.ExtractionY) || z!=Volatile.Read(ref e.ExtractionZ) ||
                        (x==0 && (target.X!=Volatile.Read(ref e.EntryX) || target.Y!=Volatile.Read(ref e.EntryY) || target.Z!=Volatile.Read(ref e.EntryZ))) ||
                        s!=e.mSegment || (!unavailable && (e.mbDelete || s.IsRetiring || s.mbLoading || s.mbDestroyed))) return false;
                    bool known=current.TryGetValue(e,out var old);
                    if(target.X==0 || raw==0 || unavailable)
                    {
                        if(known) { target=old.Target; raw=old.Raw; }
                        if(target.X!=0 && raw!=0) scratch[e]=new Sample{Raw=raw,Target=target,Location=location,Cube=e.mCube,
                            Signal=WorkSignal.Uncertain,Progress=double.NegativeInfinity,Removed=-1,Timer=float.NaN};
                        continue;
                    }
                    var m=new Sample{Raw=raw,Target=target,Timer=timer,Location=location,Cube=e.mCube,
                        Signal=WorkSignal.Waiting,Progress=double.NegativeInfinity,Removed=count};
                    // Reuse the states already read here. No additional probes or power measurements.
                    if(e.IsGunked() || state==OreExtractor.eState.eOutOfStorage || state==OreExtractor.eState.eOutOfStorageVeinDepleted ||
                        state==OreExtractor.eState.eIdleForever || state==OreExtractor.eState.eDrillStuck)
                        m.Signal=WorkSignal.Blocked;
                    else if(state==OreExtractor.eState.eOutOfPower || state==OreExtractor.eState.eOutOfPowerVeinDepleted)
                        m.Signal=WorkSignal.Stopped;
                    else if((state==OreExtractor.eState.eMining || state==OreExtractor.eState.eVeinDepleted) &&
                        known && old.Raw==raw && old.Target.Equals(target) &&
                        stamp<now && now-stamp<=7)
                    {
                        // UpdateMining and UpdateVeinDepleted decrement this timer only after a power debit.
                        // The timer is activity evidence, never a source of resource quantities.
                        bool cut=old.Removed>=0 && count>old.Removed;
                        m.Progress=cut || (timer<old.Timer && timer>=0) ? now : old.Progress;
                        if(now-m.Progress<=1.25) m.Signal=WorkSignal.Advancing;
                    }
                    scratch[e]=m;
                }
            }
            catch(InvalidOperationException) { return false; }
            if(list!=EntityManager.maOreExtractors) return false;
            foreach(var pair in current)
            {
                if(scratch.ContainsKey(pair.Key)) continue;
                var prior=pair.Value;
                if(missing.Count>=Limit && !missing.ContainsKey(prior.Location)) return false;
                missing[prior.Location]=prior;
            }
            foreach(var m in scratch.Values) missing.Remove(m.Location);
            resolved.Clear();
            foreach(var pair in missing)
            {
                // Disappearance from the list alone also occurs on CleanUp. Verify the old block changed.
                if(world.Read(pair.Key,out ushort cube,out _) && cube!=pair.Value.Cube) resolved.Add(pair.Key);
            }
            foreach(var location in resolved) missing.Remove(location);
            (current,scratch)=(scratch,current); scratch.Clear(); return true;
        }
    }
}
