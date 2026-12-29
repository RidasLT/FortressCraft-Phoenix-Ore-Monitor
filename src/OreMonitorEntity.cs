using System.IO;
using System.Threading;
using UnityEngine;

namespace Ridas.OreMonitor
{
    // Native block owns its coordinates. A change to the neighbouring ore never moves this entity.
    public sealed class OreMonitorEntity : SegmentEntity
    {
        readonly OreMonitorMod owner;
        GameObject model;
        volatile byte face;
        volatile bool retired;
        long ox, oy, oz;
        byte shownFace;

        public OreMonitorEntity(OreMonitorMod mod, ModCreateSegmentEntityParameters p)
            : base(eSegmentEntity.Mod, p.X,p.Y,p.Z,Vector3.zero,p.Segment)
        {
            owner=mod;
            face=(byte)(p.Flags & 63);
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
            byte f=face;
            var current=model;
            if (current && shownFace==f && ox==world.mOriginX && oy==world.mOriginY && oz==world.mOriginZ) return;
            var n=OreMonitorPlacement.Normal(f);
            if (n==Vector3.zero) return;
            ox=world.mOriginX; oy=world.mOriginY; oz=world.mOriginZ;
            shownFace=f;
            var pivot=OreMonitorPlacement.Pivot(world.GetCoordsToUnity(mnX,mnY,mnZ),n);
            var rotation=OreMonitorPlacement.Rotation(n);
            if (current) current.transform.SetPositionAndRotation(pivot,rotation);
            else model=owner.Spawn(pivot,rotation);
            if (retired || mbDelete) Release();
        }
        void Release()
        {
            var old=Interlocked.Exchange(ref model,null);
            if (!ReferenceEquals(old,null)) owner.Release(old);
        }
        public override void UnitySuspended() => Release();
        public override void DropGameObject() { Release(); base.DropGameObject(); }
        public override void OnDelete() { retired=true; Release(); base.OnDelete(); }
        public override void CleanUp() { retired=true; Release(); base.CleanUp(); }
        public override bool IsPassable() => true;
        public override bool ShouldNetworkUpdate() => false;
        public override bool ShouldSave() => true;
        public override int GetVersion() => 1;
        public override void Write(BinaryWriter writer) => writer.Write(face);
        public override void Read(BinaryReader reader,int entityVersion)
        {
            if (entityVersion!=1) return;
            byte saved=reader.ReadByte();
            if (saved==1 || saved==2 || saved==4 || saved==8 || saved==16 || saved==32) face=saved;
        }
        public override string GetPopupText() => "Ore Monitor | DEMO";
    }
}

