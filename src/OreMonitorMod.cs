using System;
using System.IO;
using System.Collections.Concurrent;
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
        readonly ConcurrentQueue<OreMonitorView> released = new ConcurrentQueue<OreMonitorView>();
        OreMonitorAudio sound;
        OreMonitorScene scene;
        string bundlePath;
        bool failed, closed, reported;
        float nextNotice, nextWarning;

        public override ModRegistrationData Register()
        {
            bundlePath = Path.Combine(Path.GetDirectoryName(GetType().Assembly.Location), "OreMonitor", OreMonitorAssets.FileName);
            assets.Prepare(bundlePath);
            var data = new ModRegistrationData();
            data.RegisterEntityHandler(DeviceEntityKey);
            data.OnPerformItemAction = Use;
            Debug.Log("[OreMonitor] Ridas " + OreMonitorSettings.Version + " registered. Deposit observation. Bundle " + bundlePath);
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
            try
            {
                assets.Load(bundlePath, BundleIdentity.Sha256);
                // Master volume and mute apply to every source by themselves. The game's own router adds its gameplay mixer group.
                sound = new OreMonitorAudio(assets.Clips, transform, PauseAudioRouting.RouteSource);
                scene = new OreMonitorScene(assets, sound);
                return true;
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogError("[OreMonitor] Model disabled. " + e);
                return false;
            }
        }
        internal OreMonitorView Spawn(Vector3 position, Quaternion rotation, OreMonitorEntity entity)
        {
            if (!EnsureAssets()) return null;
            try
            {
                var view = scene.Add(entity, position, rotation, Time.unscaledTimeAsDouble);
                if (!reported) Report(view.Model);
                return view;
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogError("[OreMonitor] Instantiate failed. " + e);
                return null;
            }
        }
        internal void Move(OreMonitorView view, Vector3 position, Quaternion rotation) => scene.Move(view, position, rotation);
        readonly NativeVoxels voxels=new NativeVoxels();
        readonly WorkClock work=new WorkClock();
        readonly ConcurrentDictionary<Cell,ushort> placements=new ConcurrentDictionary<Cell,ushort>();
        internal ushort TakePlacement(Cell cell) => placements.TryRemove(cell,out ushort type)?type:(ushort)0;

        // Any thread. The scene is only touched in LateUpdate.
        internal void Release(OreMonitorView view) => released.Enqueue(view);
        void LateUpdate()
        {
            work.Frame(Time.unscaledTimeAsDouble, GameManager.mbPaused);
            while (released.TryDequeue(out var view)) scene?.Remove(view);
            if (scene==null || scene.Idle) { voxels.Local=null; voxels.ResetMiners(); return; }
            var local=WorldScript.instance?.localPlayerInstance;
            var eye=local?.PlayerCamera;
            if (!eye || !eye.isActiveAndEnabled) eye=Camera.main;
            voxels.Local=WorldScript.mbIsServer && WorldScript.meGameMode==eGameMode.eSurvival ? local?.mPlayerFrustrum : null;
            scene.Update(voxels, voxels.Local!=null, eye ? eye.transform.position : (Vector3?)null,
                work.Now, Time.unscaledTimeAsDouble, Time.unscaledDeltaTime);
            if (scene.Count==0) voxels.ResetMiners(); else if (scene.Awake==0) voxels.SleepMiners();
        }
        void OnDestroy()
        {
            closed = true;
            scene?.Dispose();
            sound?.Dispose();
            assets.Dispose();
        }
        // Once per session: Player.log then shows that a model really reached the scene, where, and which drawer renders it.
        void Report(GameObject model)
        {
            reported = true;
            var hd = GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset;
            var eye = Camera.main;
            Debug.Log("[OreMonitor] First model in the scene at " + model.transform.position + ", " +
                (eye ? Vector3.Distance(eye.transform.position, model.transform.position).ToString("F1") + " m from the camera" : "no main camera") +
                ", active " + model.activeInHierarchy + ", renderers " + model.GetComponentsInChildren<Renderer>().Length +
                ", pipeline " + (hd ? hd.name + ", GPU drawer " + hd.currentPlatformRenderPipelineSettings.gpuResidentDrawerSettings.mode : "not HDRP"));
        }
        internal void Warn(string message)
        {
            if (Time.unscaledTime < nextWarning) return;
            nextWarning = Time.unscaledTime + 15;
            Debug.LogWarning("[OreMonitor] " + message);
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
            return e != null && e.Key == OreCatalog.Key(cube) && e.Key != null && e.Key != "SuperHardRock" && !e.hasEntity && !e.Hidden && e.tags != null &&
                e.tags.Contains(TerrainData.eTags.Voxel) && e.tags.Contains(TerrainData.eTags.Ore);
        }
        static bool Pending(Segment s, long x, long y, long z)
        {
            var cell = new BuildOrder { x=(byte)(x&15), y=(byte)(y&15), z=(byte)(z&15) };
            return s.maBuildOrders != null && s.maBuildOrders.TryGetLatest(cell, out _);
        }
        bool TryMount(LocalPlayerScript local, PlayerBlockPicker p, TerrainDataEntry block)
        {
            long x=p.selectFaceX, y=p.selectFaceY, z=p.selectFaceZ;
            long sx=p.selectBlockX, sy=p.selectBlockY, sz=p.selectBlockZ;
            var world=local.mPlayerFrustrum;
            var source=p.selectBlockSegment;
            var target=p.selectFaceSegment;
            var permission=BuildPermissionScript.instance;
            var view=local.PlayerCamera ? local.PlayerCamera.transform.up : Vector3.up;
            byte flags=OreMonitorPlacement.Flags(p.selectFaceDir,OreMonitorPlacement.Yaw(OreMonitorPlacement.Normal(p.selectFaceDir),view));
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
                    var at=new Cell(x,y,z);
                    if(placements.Count>=256) placements.Clear();
                    placements[at]=ore;
                    bool ok=false;
                    try { return ok=world.BuildOrientation(target,x,y,z,block.CubeType,block.DefaultValue,flags); }
                    finally { if(!ok) placements.TryRemove(at,out _); }
                }
                finally { Monitor.Exit(target.mQueueLock); }
            }
            finally { Monitor.Exit(source.mQueueLock); }
        }
    }
}

