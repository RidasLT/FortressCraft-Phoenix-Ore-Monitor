using System.IO;
using System.Threading;
using UnityEngine;

namespace Ridas.OreMonitor
{
    // Native block owns its coordinates. A change to the neighbouring ore never moves this entity.
    public sealed partial class OreMonitorEntity : SegmentEntity
    {
        readonly OreMonitorMod owner;
        OreMonitorView view;
        volatile byte flags;
        volatile bool retired;
        long ox, oy, oz;
        byte shownFlags;

        public byte Flags => flags; // native cube flags, see OreMonitorPlacement.Flags
        public OreMonitorState State { get; private set; } // static DEMO state, not saved

        public OreMonitorEntity(OreMonitorMod mod, ModCreateSegmentEntityParameters p)
            : base(eSegmentEntity.Mod, p.X,p.Y,p.Z,Vector3.zero,p.Segment)
        {
            owner=mod;
            flags=p.Flags;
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
                view=owner.Spawn(pivot,rotation,State);
            }
            if (retired || mbDelete) Release();
        }
        void Show(OreMonitorState state)
        {
            State=state;
            var current=view;
            if (current!=null) owner.Show(current,state);
        }
        void Release()
        {
            var old=Interlocked.Exchange(ref view,null);
            if (old!=null) owner.Release(old);
        }
        public override void OnUpdateRotation(byte newFlags)
        {
            base.OnUpdateRotation(newFlags);
            if (OreMonitorPlacement.Normal(newFlags)!=Vector3.zero) flags=newFlags; // simulation thread, applied by the next UnityUpdate
        }
        public override void UnitySuspended() => Release();
        public override void DropGameObject() { Release(); base.DropGameObject(); }
        public override void OnDelete() { retired=true; Release(); base.OnDelete(); }
        public override void CleanUp() { retired=true; Release(); base.CleanUp(); }
        public override bool IsPassable() => true;
        public override bool ShouldNetworkUpdate() => false;
        public override bool ShouldSave() => true;
        // Same single face byte as dev.4. The quarter turn is already part of the cube the game saves.
        public override int GetVersion() => 1;
        public override void Write(BinaryWriter writer) => writer.Write((byte)(flags & 63));
        public override void Read(BinaryReader reader,int entityVersion)
        {
            if (entityVersion!=1) return;
            byte saved=reader.ReadByte();
            if (saved<64 && OreMonitorPlacement.Normal(saved)!=Vector3.zero) flags=(byte)(flags & 192 | saved);
        }
        public override string GetPopupText() => "Ore Monitor | DEMO | " + OreMonitorSettings.Of(State).Label;
    }
}
