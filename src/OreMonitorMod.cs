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
        readonly HashSet<OreMonitorView> views = new HashSet<OreMonitorView>();
        readonly ConcurrentQueue<OreMonitorView> released = new ConcurrentQueue<OreMonitorView>();
        OreMonitorAudio sound;
        string bundlePath;
        bool failed, closed, reported;
        float nextNotice;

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
                var model = assets.Create(position, rotation);
                var view = new OreMonitorView(model, sound.Add(position, OreMonitorState.Scanning),entity,
                    surveys.Attach(entity.Support,entity.Checkpoint));
                views.Add(view);
                if (!reported) Report(model);
                return view;
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogError("[OreMonitor] Instantiate failed. " + e);
                return null;
            }
        }
        internal void Move(OreMonitorView view, Vector3 position, Quaternion rotation)
        {
            view.Model.transform.SetPositionAndRotation(position, rotation);
            view.Sound.Position = position;
        }
        readonly Surveys surveys=new Surveys();
        readonly NativeVoxels voxels=new NativeVoxels();
        readonly ConcurrentDictionary<Cell,ushort> placements=new ConcurrentDictionary<Cell,ushort>();
        internal ushort TakePlacement(Cell cell) => placements.TryRemove(cell,out ushort type)?type:(ushort)0;
        readonly Dictionary<object,ScreenMap> screens=new Dictionary<object,ScreenMap>();
        readonly HashSet<object> visible=new HashSet<object>();
        readonly List<OreMonitorView> drawing=new List<OreMonitorView>();
        int nextPaint;
        readonly HashSet<object> running=new HashSet<object>();
        readonly List<object> dispose=new List<object>();
        float nextDiagnostic;

        // Any thread. The scene is only touched in LateUpdate.
        internal void Release(OreMonitorView view) => released.Enqueue(view);
        void LateUpdate()
        {
            while (released.TryDequeue(out var view))
            {
                if (!views.Remove(view)) continue;
                surveys.Detach(view.Tracker);
                sound.Remove(view.Sound);
                if (view.Model) Destroy(view.Model);
            }
            visible.Clear(); running.Clear(); drawing.Clear();
            if(views.Count==0 && screens.Count==0) { voxels.Local=null; return; }
            var ear=Camera.main;
            var world=WorldScript.instance?.localPlayerInstance?.mPlayerFrustrum;
            voxels.Local=WorldScript.mbIsServer && WorldScript.meGameMode==eGameMode.eSurvival ? world : null;
            var eye=ear?ear.transform.position:Vector3.positiveInfinity;
            double now=Time.timeAsDouble, clock=Time.unscaledTimeAsDouble;
            foreach(var item in views)
            {
                item.Tracker.SetDistance(ear?Vector3.Distance(eye,item.Sound.Position):float.PositiveInfinity);
                drawing.Add(item);
            }
            if(views.Count>0) surveys.Tick(voxels,now);
            if(views.Count==0 || surveys.Awake==0) voxels.ResetMiners();
            // Round robin prevents permanent starvation on a slow frame with many changing sites.
            int paints=2, start=nextPaint;
            for(int i=0;i<drawing.Count;i++)
            {
                int index=(start+i)%drawing.Count;
                var item=drawing[index];
                if(!item.Model) { Release(item); continue; }
                var watch=item.Tracker;
                object key=(object)watch.Site??watch;
                if(watch.Period==0)
                {
                    if(!item.Sleeping)
                    {
                        item.Sleeping=true;
                        sound.Set(item.Sound,OreMonitorState.Neutral,Time.time);
                        item.HoldUntil=clock+2;
                    }
                    // No screen writes or ore queries for sleeping observers. Keep the last LED state.
                    if(clock<item.HoldUntil && item.Applied!=null) visible.Add(key);
                    else if(item.Applied!=null)
                    {
                        item.Applied=null;
                        assets.Show(item.Model,item.State,null,item.Light);
                    }
                    if(item.State==OreMonitorState.Scanning)
                    {
                        bool blink=OreMonitorSettings.ScanLight(clock-item.Started);
                        if(item.Light!=blink) { item.Light=blink; assets.Show(item.Model,item.State,item.Applied,blink); }
                    }
                    continue;
                }
                bool woke=item.Sleeping; item.Sleeping=false;
                var r=watch.Data;
                // Always render the first ON frame. No timer is imposed on completed observations.
                if(!item.Initialized)
                {
                    r=new Reading(watch.Saved.Kind,Quality.Finding);
                    if(watch.Site?.Observers>1) key=watch; // never repaint another device with startup placeholders
                }
                else if(watch.Saved.Map==null && !watch.Saved.Lost && r.Quality==Quality.Stale)
                    r=new Reading(watch.Saved.Kind,Quality.Finding);
                if(voxels.Local==null) r=new Reading(r.Kind,Quality.Stale,r.Amount,r.Baseline);
                if(r.State==OreMonitorState.Scanning && (!item.Initialized || woke || item.State!=r.State))
                    item.Started=clock;
                bool changed=!item.Initialized || !r.Equals(item.LastData);
                item.Entity.Publish(watch,r,changed);
                if(changed && (r.Quality==Quality.Unknown || r.Quality==Quality.Limit || r.Quality==Quality.Conflict)
                    && Time.unscaledTime>=nextDiagnostic)
                {
                    Debug.LogWarning("[OreMonitor] "+r.Label+" cube="+r.Kind+" monitor="+item.Entity.mnX+","+item.Entity.mnY+","+item.Entity.mnZ);
                    nextDiagnostic=Time.unscaledTime+15;
                }
                ScreenMap map=null;
                {
                    visible.Add(key); running.Add(key);
                    screens.TryGetValue(key,out map);
                    if((map==null || !map.Matches(r)) && paints>0 && (map!=null || screens.Count<128))
                    {
                        if(map==null) screens.Add(key,map=assets.NewScreen());
                        map.Update(r,clock); paints--; nextPaint=index+1;
                    }
                    else if(map!=null && map.Animating) map.Advance(clock);
                    // A queued upload cannot leave a stale alarm on the glass.
                    if(map!=null && !map.Matches(r) && (woke || !r.Valid || r.State!=item.State)) map=null;
                }
                bool light=r.State!=OreMonitorState.Scanning || OreMonitorSettings.ScanLight(clock-item.Started);
                if(woke || r.State!=item.State || item.Applied!=map || item.Light!=light)
                {
                    assets.Show(item.Model,r.State,map,light);
                    item.Light=light;
                    if(woke || item.State!=r.State) sound.Set(item.Sound,r.State,Time.time);
                    item.State=r.State; item.Applied=map;
                }
                item.Initialized=true; item.LastData=r;
            }
            dispose.Clear();
            foreach(var pair in screens)
            {
                if(!visible.Contains(pair.Key)) dispose.Add(pair.Key);
                else if(!running.Contains(pair.Key)) pair.Value.Suspend();
            }
            foreach(var key in dispose) { screens[key].Dispose(); screens.Remove(key); }
            if(views.Count>0) sound.Update(eye,Time.time,Time.unscaledDeltaTime);
        }
        void OnDestroy()
        {
            closed = true;
            sound?.Dispose();
            foreach (var view in views) if (view.Model) { view.Model.SetActive(false); Destroy(view.Model); }
            views.Clear();
            foreach(var map in screens.Values) map.Dispose(); screens.Clear();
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

