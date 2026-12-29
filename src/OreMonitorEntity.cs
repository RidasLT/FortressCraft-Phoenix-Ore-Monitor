using System.IO;
using System.Threading;
using UnityEngine;

namespace Ridas.OreMonitor
{
    // Native block owns its coordinates. A change to the neighbouring ore never moves this entity.
    public sealed class OreMonitorEntity : SegmentEntity, IOreMonitorDevice
    {
        readonly OreMonitorMod owner;
        OreMonitorView view;
        volatile byte flags;
        volatile bool retired;
        long ox, oy, oz;
        byte shownFlags;

        public byte Flags => flags; // native cube flags, see OreMonitorPlacement.Flags
        volatile Record checkpoint;
        volatile string popup="Ore Monitor | SCANNING";
        internal readonly Startup Boot;
        internal Record Checkpoint => checkpoint;
        internal Cell Support
        {
            get
            {
                var normal=OreMonitorPlacement.Normal(flags);
                return new Cell(mnX-(long)normal.x,mnY-(long)normal.y,mnZ-(long)normal.z);
            }
        }
        Startup IOreMonitorDevice.Boot => Boot;
        Cell IOreMonitorDevice.Support => Support;
        Record IOreMonitorDevice.Checkpoint => Checkpoint;
        void IOreMonitorDevice.Publish(Watch source,Reading shown,bool textChanged) => Publish(source,shown,textChanged);
        internal void Publish(Watch source,Reading a,bool textChanged)
        {
            if(retired || mbDelete) return;
            var r=source.Saved;
            if(checkpoint!=r)
            {
                checkpoint=r;
                if(mSegment!=null && !mSegment.IsRetiring) MarkDirtyDelayed();
            }
            if(textChanged)
            {
                popup="Ore Monitor | "+OreCatalog.Name(a.Kind)+" | "+a.Label+
                    (a.Amount<0?"":(a.Valid?" | ":" | LAST ")+a.Amount)+(a.Baseline>0?" | BASE "+a.Baseline:"");
                if(!ReferenceEquals(owner,null) && (a.Quality==Quality.Unknown || a.Quality==Quality.Limit || a.Quality==Quality.Conflict))
                    owner.Warn(a.Label+" cube="+a.Kind+" monitor="+mnX+","+mnY+","+mnZ);
            }
        }

        public OreMonitorEntity(OreMonitorMod mod, ModCreateSegmentEntityParameters p)
            : base(eSegmentEntity.Mod, p.X,p.Y,p.Z,Vector3.zero,p.Segment)
        {
            owner=mod;
            Boot=new Startup(!p.LoadFromDisk && !p.FromNetwork);
            flags=p.Flags;
            ushort expected=0;
            if(!p.LoadFromDisk && !p.FromNetwork && !ReferenceEquals(mod,null))
                expected=mod.TakePlacement(new Cell(p.X,p.Y,p.Z));
            checkpoint=new Record(expected,lost:p.FromNetwork);
            RefuseGameObject=true; // Keep Phoenix from requesting a built-in machine wrapper.
            RequireThreadedVis=false;
            mbNeedsUnityUpdate=true;
        }
        public override void UnityUpdate()
        {
            if (retired || mbDelete) { Release(); return; }
            var world=WorldScript.instance?.localPlayerInstance?.mPlayerFrustrum;
            if (world==null || mSegment==null || mSegment.mbDestroyed || !mSegment.mbInLocalFrustrum)
            { Release(); return; }
            byte f=flags;
            var current=view;
            bool alive=current!=null && current.Model;
            if (alive && shownFlags==f && ox==world.mOriginX && oy==world.mOriginY && oz==world.mOriginZ) return;
            var n=OreMonitorPlacement.Normal(f);
            if (n==Vector3.zero) return;
            ox=world.mOriginX; oy=world.mOriginY; oz=world.mOriginZ;
            shownFlags=f;
            var pivot=OreMonitorPlacement.Pivot(world.GetCoordsToUnity(mnX,mnY,mnZ),n);
            var rotation=OreMonitorPlacement.Rotation(n,f>>6);
            if (alive) owner.Move(current,pivot,rotation);
            else
            {
                Release();
                view=owner.Spawn(pivot,rotation,this);
            }
            if (retired || mbDelete) Release();
        }
        void Release()
        {
            var old=Interlocked.Exchange(ref view,null);
            if (old!=null) owner.Release(old);
        }
        public override void OnUpdateRotation(byte newFlags)
        {
            base.OnUpdateRotation(newFlags);
            if ((newFlags&63)==(flags&63)) flags=newFlags; // simulation thread, applied by the next UnityUpdate
        }
        public override void UnitySuspended() => Release();
        public override void DropGameObject() { Release(); base.DropGameObject(); }
        public override void OnDelete() { retired=true; Release(); base.OnDelete(); }
        public override void CleanUp() { retired=true; Release(); base.CleanUp(); }
        public override bool IsPassable() => true;
        public override bool ShouldNetworkUpdate() => false;
        public override bool ShouldSave() => true;
        public override int GetVersion() => 2;
        public override void Write(BinaryWriter writer)
        {
            writer.Write((byte)(flags&63));
            checkpoint.Write(writer);
        }
        public override void Read(BinaryReader reader,int entityVersion)
        {
            checkpoint=new Record(lost:true);
            if(entityVersion!=1 && entityVersion!=2) return;
            try
            {
                byte saved=reader.ReadByte();
                if(saved>=64 || OreMonitorPlacement.Normal(saved)==Vector3.zero) return;
                flags=(byte)((flags&192)|saved);
                checkpoint=entityVersion==1 ? new Record() : Record.Read(reader,Support);
            }
            catch(IOException) { }
            catch(InvalidDataException) { }
        }
        public override string GetPopupText() => popup;
    }
}
