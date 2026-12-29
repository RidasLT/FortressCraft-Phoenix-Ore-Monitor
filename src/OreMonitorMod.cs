using System;
using System.IO;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Ridas.OreMonitor
{
    public sealed class OreMonitorMod : FortressCraftMod
    {
        public const string ModId = "Ridas.OreMonitor";
        public const string DeviceEntityKey = ModId + ".Block";
        public const string ItemKey = ModId + ".Item";
        readonly OreMonitorAssets assets = new OreMonitorAssets();
        readonly HashSet<GameObject> visuals = new HashSet<GameObject>();
        readonly ConcurrentQueue<GameObject> released = new ConcurrentQueue<GameObject>();
        string bundlePath;
        bool failed, closed;
        float nextNotice;

        public override ModRegistrationData Register()
        {
            bundlePath = Path.Combine(Path.GetDirectoryName(GetType().Assembly.Location), "OreMonitor", OreMonitorAssets.FileName);
            var data = new ModRegistrationData();
            data.RegisterEntityHandler(DeviceEntityKey);
            data.OnPerformItemAction = Use;
            Debug.Log("[OreMonitor] Ridas 0.3.0-dev.4 registered. Static DEMO. Bundle " + bundlePath);
            return data;
        }

        public override void CreateSegmentEntity(ModCreateSegmentEntityParameters p, ModCreateSegmentEntityResults result)
        {
            // Called on simulation/load threads too. Never touch the Unity scene here.
            if (p.Type == eSegmentEntity.Mod && TerrainData.mEntries[p.Cube]?.Key == DeviceEntityKey)
                result.Entity = new OreMonitorEntity(this, p);
        }

        bool EnsureAssets()
        {
            if (closed || failed) return false;
            if (!(RenderPipelineManager.currentPipeline is HDRenderPipeline)) return false;
            if (assets.Ready) return true;
            try { assets.Load(bundlePath, BundleIdentity.Sha256); return true; }
            catch (Exception e)
            {
                failed = true;
                Debug.LogError("[OreMonitor] Model disabled. " + e);
                return false;
            }
        }
        internal GameObject Spawn(Vector3 position, Quaternion rotation)
        {
            if (!EnsureAssets()) return null;
            try
            {
                var model = assets.Create(position, rotation);
                visuals.Add(model);
                return model;
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogError("[OreMonitor] Instantiate failed. " + e);
                return null;
            }
        }
        internal void Release(GameObject model)
        {
            if (!ReferenceEquals(model, null)) released.Enqueue(model);
        }
        void LateUpdate()
        {
            while (released.TryDequeue(out var model))
                if (visuals.Remove(model) && model) Destroy(model);
        }
        void OnDestroy()
        {
            closed = true;
            foreach (var model in visuals) if (model) { model.SetActive(false); Destroy(model); }
            visuals.Clear();
            assets.Dispose();
        }
        void Notice(string message)
        {
            if (Time.unscaledTime < nextNotice) return;
            nextNotice = Time.unscaledTime + 1.5f;
            Debug.Log("[OreMonitor] " + message);
            if (UIManager.instance != null) UIManager.instance.SetInfoText(message, 1.5f, true);
        }
        void Use(ModItemActionParameters action)
        {
            if (action.ItemToUse == null || !ItemEntry.mEntriesByKey.TryGetValue(ItemKey, out var item) ||
                action.ItemToUse.mnItemID != item.ItemID || action.Consume) return;
            try
            {
                var local = action.Consumer?.mLocalPlayer;
                if (!WorldScript.mbIsServer || WorldScript.meGameMode != eGameMode.eSurvival ||
                    local == null || local.mPlayer == null || local.mPlayer.mBuildItem != item.ItemID)
                {
                    Notice("Ore Monitor requires local Survival and the selected hotbar item.");
                    return;
                }
                var pick = local.mPlayerBlockPicker;
                if (pick == null || pick.selectBlockSegment == null || pick.selectFaceSegment == null ||
                    !IsOre(pick.selectBlockType)) { Notice("Ore Monitor requires an exposed ore face."); return; }
                if (!TerrainData.mEntriesByKey.TryGetValue(DeviceEntityKey, out var block) ||
                    !ReferenceEquals(block.ModEntityHandler,this) || !EnsureAssets())
                {
                    Notice("Ore Monitor model or entity unavailable. Check Player.log.");
                    return;
                }
                if (TryMount(local, pick, block))
                {
                    // Native PlayerConsumer owns stack decrement. No second debit or manual refund.
                    action.Consume = true;
                    Debug.Log("[OreMonitor] Build accepted. Face " + pick.selectFaceDir + " on ore " + pick.selectBlockType);
                }
                else Notice("Select a clear, permitted face of a loaded ore block.");
            }
            catch (Exception e) { Debug.LogError("[OreMonitor] Use failed. " + e); }
        }
        public static bool IsOre(ushort cube)
        {
            if (cube < 2 || cube >= TerrainData.mEntries.Length || !CubeHelper.IsOre(cube)) return false;
            var e = TerrainData.mEntries[cube];
            // Phoenix categorizes Super Hard Rock as Ore. Keep stone out of the mounting targets.
            return e != null && e.Key != "SuperHardRock" && !e.hasEntity && !e.Hidden && e.tags != null &&
                e.tags.Contains(TerrainData.eTags.Voxel) && e.tags.Contains(TerrainData.eTags.Ore);
        }
        static bool Pending(Segment s, long x, long y, long z)
        {
            var cell = new BuildOrder { x=(byte)(x&15), y=(byte)(y&15), z=(byte)(z&15) };
            return s.maBuildOrders != null && s.maBuildOrders.TryGetLatest(cell, out _);
        }
        static bool TryMount(LocalPlayerScript local, PlayerBlockPicker p, TerrainDataEntry block)
        {
            long x=p.selectFaceX, y=p.selectFaceY, z=p.selectFaceZ;
            long sx=p.selectBlockX, sy=p.selectBlockY, sz=p.selectBlockZ;
            var world=local.mPlayerFrustrum;
            var source=p.selectBlockSegment;
            var target=p.selectFaceSegment;
            var permission=BuildPermissionScript.instance;
            if (world == null || permission == null || world.GetSegment(sx,sy,sz)!=source || world.GetSegment(x,y,z)!=target ||
                !NetworkServerPermissions.CanIBuild(block.CubeType,block.DefaultValue,local.mPlayer.mBuildPermission) ||
                !permission.CanIBuildOn(p.selectBlockType,p.selectBlockValue,block.CubeType) ||
                !permission.CanIBuildAtHeight(block.CubeType,block.DefaultValue,sy)) return false;
            // Check for pending edits at both cells, including cross-segment faces. Never wait on a second lock.
            if (!Monitor.TryEnter(source.mQueueLock)) return false;
            try
            {
                if (!Monitor.TryEnter(target.mQueueLock)) return false;
                try
                {
                    if (source.IsRetiring || target.IsRetiring || Pending(source,sx,sy,sz) || Pending(target,x,y,z)) return false;
                    var ore=source.GetCube(sx,sy,sz);
                    if (!OreMonitorPlacement.Allowed(ore==p.selectBlockType && IsOre(ore),target.GetCube(x,y,z)==1,
                        p.selectFaceDir,x-sx,y-sy,z-sz)) return false;
                    return world.BuildOrientation(target,x,y,z,block.CubeType,block.DefaultValue,(byte)p.selectFaceDir);
                }
                finally { Monitor.Exit(target.mQueueLock); }
            }
            finally { Monitor.Exit(source.mQueueLock); }
        }
    }
}

