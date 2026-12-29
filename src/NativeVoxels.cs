using System.Threading;

namespace Ridas.OreMonitor
{
    public sealed class NativeVoxels : IVoxels, IMiningSignals
    {
        readonly NativeMiners miners=new NativeMiners();
        WorldFrustrum local;
        public WorldFrustrum Local; // native fixture also supplies this reference
        public void SleepMiners() => miners.Suspend();
        public void ResetMiners() { miners.Clear(); local=null; }
        public WorkSignal Probe(Footprint map,ushort kind,double now)
        {
            if(!ReferenceEquals(local,Local)) { miners.Clear(); local=Local; }
            return Local==null?WorkSignal.Uncertain:miners.Probe(map,kind,now,this);
        }
        public bool Read(Cell p,out ushort cube,out ushort units)
        {
            cube=units=0;
            if(Local==null || !Local.ContainsCoords(p.X,p.Y,p.Z)) return false;
            return TryRead(Local.GetSegment(p.X,p.Y,p.Z),p,out cube,out units);
        }
        public static bool TryRead(Segment s,Cell p,out ushort cube,out ushort units)
        {
            cube=units=0;
            object gate=s?.mQueueLock;
            if(gate==null || !Monitor.TryEnter(gate)) return false;
            try
            {
                if(s.IsRetiring || s.mbLoading || s.mbLoadRequested || !s.IsSegmentInAGoodState() || !s.mbInLocalFrustrum || !s.mbInitialGenerationComplete ||
                    s.baseX!=(p.X & ~15L) || s.baseY!=(p.Y & ~15L) || s.baseZ!=(p.Z & ~15L)) return false;
                if(s.maBuildOrders!=null && s.maBuildOrders.TryGetLatest(new BuildOrder {
                    x=(byte)(p.X&15), y=(byte)(p.Y&15), z=(byte)(p.Z&15) },out _)) return false;
                if(!s.mbIsEmpty && (s.maCubes?.Length!=4096 || s.maCubeData?.Length!=4096)) return false;
                cube=s.GetCube(p.X,p.Y,p.Z);
                if(cube==0 || cube==ushort.MaxValue) return false;
                units=s.GetCubeData(p.X,p.Y,p.Z).mValue;
                return !s.IsRetiring && s.mbInitialGenerationComplete && s.mbInLocalFrustrum &&
                    cube==s.GetCube(p.X,p.Y,p.Z) && units==s.GetCubeData(p.X,p.Y,p.Z).mValue;
            }
            finally { Monitor.Exit(gate); }
        }
    }
}
