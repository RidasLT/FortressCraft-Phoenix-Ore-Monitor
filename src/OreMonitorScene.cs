using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ridas.OreMonitor
{
    // What the scene has to know about a placed monitor. The game entity implements it. The laboratory uses a stand-in,
    // so its tests run this very scene and not a copy of its rules.
    public interface IOreMonitorDevice
    {
        Startup Boot { get; }
        Cell Support { get; }      // the ore cube it was placed on
        Record Checkpoint { get; } // what was saved with it
        void Publish(Watch source,Reading shown,bool textChanged);
    }

    // All monitors near the player: models, lamps, screens, sounds and the deposit surveys behind them.
    // Main thread only. Uses Unity, but no type of the game.
    public sealed class OreMonitorScene : IDisposable
    {
        const int Paints=2, UrgentPaints=2, MaxScreens=160; // screens drawn in one frame, and how many more when a state changes
        const double KeepScreen=2, KeepLamps=3, KeepStale=1; // seconds: a hidden screen, lamps whose state is being confirmed after a sleep, one unreadable moment

        // A screen belongs to a deposit, or to a monitor without one. Monitors with nothing but placeholders for the same ore share one.
        readonly struct Key : IEquatable<Key>
        {
            readonly object owner;
            readonly int blank;
            public Key(object owner) { this.owner=owner; blank=0; }
            public Key(Reading empty) { owner=null; blank=empty.Kind<<4|(int)empty.Quality; }
            public bool Equals(Key k) => ReferenceEquals(owner,k.owner) && blank==k.blank;
            public override bool Equals(object o) => o is Key k && Equals(k);
            public override int GetHashCode() => owner==null ? blank : RuntimeHelpers.GetHashCode(owner);
        }

        readonly OreMonitorAssets assets;
        readonly OreMonitorAudio sound;
        readonly EnvironmentalLights surroundings=new EnvironmentalLights();
        readonly Surveys surveys=new Surveys();
        readonly List<OreMonitorView> views=new List<OreMonitorView>();
        readonly Dictionary<Key,ScreenMap> screens=new Dictionary<Key,ScreenMap>();
        readonly List<Key> unused=new List<Key>();
        int frame,turn,paints,reports,changes;
        const int MaxChanges=200;
        static string Name(OreMonitorState s) => s==OreMonitorState.Scanning ? "SCANNING" : s==OreMonitorState.Resuming ? "RESUMING" : s==OreMonitorState.Neutral ? "NEUTRAL" : OreMonitorSettings.Of(s).Label;
        bool green,yellow;
        double greenSince,yellowSince;

        public OreMonitorScene(OreMonitorAssets assets,OreMonitorAudio sound) { this.assets=assets; this.sound=sound; }
        public int Count => views.Count;
        public int Awake => surveys.Awake;
        public int Screens => screens.Count;
        public int Sites => surveys.Count;
        public bool Idle => views.Count==0 && screens.Count==0;

        public OreMonitorView Add(IOreMonitorDevice device,Vector3 position,Quaternion rotation,double clock)
        {
            var model=assets.Create(position,rotation);
            var boot=device.Boot; boot.Begin(clock);
            var v=new OreMonitorView(model,device,sound.Add(position),surveys.Attach(device.Support,device.Checkpoint,boot.Pace)) {
                State=boot.Known, Since=boot.Pending?boot.Started:clock, Trust=clock+KeepLamps };
            views.Add(v); Light(v,clock);
            return v;
        }
        // Phoenix shifts its local origin while the world coordinates stay.
        public void Move(OreMonitorView v,Vector3 position,Quaternion rotation)
        {
            v.Model.transform.SetPositionAndRotation(position,rotation); v.Sound.Position=position;
        }
        public void Remove(OreMonitorView v)
        {
            if(!views.Remove(v)) return;
            surroundings.Remove(v);
            surveys.Detach(v.Tracker); v.Device.Boot.Pace=v.Tracker.Pace; sound.Remove(v.Sound);
            if(v.Model) Object.Destroy(v.Model);
        }

        // Once per frame. live: the deposit may be read. now: the time in which machines work, for the measurements. clock: real time for everything seen and heard.
        public void Update(IVoxels world,bool live,Vector3? eye,double now,double clock,float step)
        {
            frame++; paints=Paints;
            if(eye.HasValue) OreMonitorAssets.SetEye(eye.Value);
            for(int i=views.Count-1;i>=0;i--)
            {
                var v=views[i];
                if(!v.Model) { Remove(v); continue; } // destroyed from outside
                v.EyeDistance=eye.HasValue ? assets.Distance(v.Model,eye.Value) : float.PositiveInfinity;
                v.Tracker.SetDistance(v.EyeDistance);
            }
            if(views.Count>0) surveys.Tick(world,now);
            bool anyGreen=false, anyYellow=false, motion=false;
            // Whoever was drawn last goes to the end of the queue, so many busy deposits cannot starve one.
            for(int i=0, first=turn;i<views.Count;i++)
            {
                int index=(first+i)%views.Count, before=paints;
                var v=views[index];
                Present(v,live,clock);
                // The D3 ring and G1 drill stay visible, blurred, up to the 35 m sleep. Only a sleeping screen needs no phase at all.
                motion|=!v.Asleep && (v.Screen==null || v.Screen.Moving);
                if(paints!=before) turn=index+1;
                Light(v,clock);
                anyGreen|=v.Lamp==Lamp.Green; anyYellow|=v.Lamp==Lamp.Yellow;
            }
            if(motion) ScreenMap.Motion(clock);
            float greenLevel=Breathe(Lamp.Green,OreMonitorState.Active,anyGreen,ref green,ref greenSince,clock);
            float yellowLevel=Breathe(Lamp.Yellow,OreMonitorState.Paused,anyYellow,ref yellow,ref yellowSince,clock);
            if(views.Count>0) surroundings.Update(views,live ? world : null,clock,step,greenLevel,yellowLevel);
            foreach(var pair in screens)
                if(pair.Value.Kept!=frame) unused.Add(pair.Key);
                else if(pair.Value.Used!=frame) pair.Value.Suspend(); // nobody sees it, so no numeric animation either
            foreach(var key in unused) { screens[key].Dispose(); screens.Remove(key); }
            unused.Clear();
            if(views.Count>0) sound.Update(sound.ListenerPosition(eye??Vector3.positiveInfinity),Time.time,step);
        }

        // Screen, lamps and sound always change together, in the same frame.
        void Present(OreMonitorView v,bool live,double clock)
        {
            var watch=v.Tracker;
            bool asleep=watch.Period==0, woke=v.Asleep && !asleep;
            if(asleep && !v.Asleep)
            {
                v.Hide(assets); Voice(v,OreMonitorState.Neutral); v.KeepUntil=clock+KeepScreen;
                if(reports<8) { reports++; Debug.Log("[OreMonitor] Display renderer off, "+OreMonitorSettings.DisplayDarkFrom+" m or more from the camera"); }
            }
            v.Asleep=asleep;
            if(woke) v.Trust=clock+KeepLamps;
            if(asleep && v.Screen!=null) { if(clock<v.KeepUntil) v.Screen.Kept=frame; else v.Screen=null; }
            // A sleeping monitor reads nothing. Its lamps still follow a deposit that a nearer monitor keeps awake anyway.
            if(asleep && (watch.Site==null || watch.Site.Period==0)) return;

            var boot=v.Device.Boot;
            var r=live ? watch.Data : new Reading(watch.Data.Kind,Quality.Stale);
            // One unreadable moment is no state of its own: the second look that confirms an empty deposit, or a chunk the game holds for a moment.
            // The last reading stays for up to a second, so the screen, the lamps and the sound go straight to what follows (IV.R4).
            if(!boot.Pending && v.Initialized && r.Quality==Quality.Stale && v.Shown.Valid && OreMonitorSettings.Known(v.State))
            {
                if(double.IsNaN(v.StaleSince)) v.StaleSince=clock;
                if(clock-v.StaleSince<KeepStale) r=v.Shown;
            }
            else v.StaleSince=double.NaN;
            bool reveal=boot.Pending && boot.Ready(clock,r);
            if(boot.Pending && !reveal) r=boot.Cover(clock,r);
            if(!asleep)
            {
                var map=Draw(v,r,reveal || r.State!=v.State,clock);
                if(map==null && v.Screen!=null && !woke) { Use(v.Screen,clock); return; } // its turn comes in one of the next frames
                if(map==null && reveal) { reveal=false; r=boot.Cover(clock,r); }
                if(woke || map!=v.Screen) v.Show(assets,map);
                v.Screen=map;
            }
            if(reveal)
            {
                boot.Finish();
                if(reports<8) { reports++; Debug.Log(FormattableString.Invariant($"[OreMonitor] Start-up complete after {clock-boot.Started:F1} s: {OreCatalog.Name(r.Kind)} {r.Label}, {r.Amount} of {r.Baseline}, {r.PercentText}, {r.Rate:0.#}/min, {r.Eta}")); }
            }
            bool changed=!v.Initialized || !r.Equals(v.Shown);
            v.Shown=r; v.Initialized=true;
            v.Device.Publish(watch,r,changed);

            var state=r.State;
            bool known=OreMonitorSettings.Known(state);
            if(known) { if(!boot.Pending) boot.Known=state; }
            // After a sleep the deposit has to be read again, many frames for a large one, and then the machines have to prove what they do.
            // That is no new start-up, so the lamps keep their last state.
            else if(!boot.Pending && OreMonitorSettings.Known(v.State))
            {
                if(r.Quality==Quality.Finding) v.Trust=clock+KeepLamps;
                if(clock<v.Trust && r.Quality is Quality.Finding or Quality.Sampling or Quality.Stale) state=v.State;
            }
            if(state!=v.State)
            {
                // For the owner's test in the game: which state followed which, and what the screen showed then. Written only on a change.
                if(changes<MaxChanges && !boot.Pending)
                {
                    changes++;
                    Debug.Log(FormattableString.Invariant($"[OreMonitor] State {Name(v.State)} -> {Name(state)} after {clock-v.Since:F1} s: {OreCatalog.Name(r.Kind)} {r.Amount} of {r.Baseline}, {r.PercentText}, {Atlas.RateText(r)}/min, {r.Eta}"));
                }
                v.State=state; v.Since=clock;
            }
            if(!asleep) Voice(v,state);
        }
        // The screen with exactly this reading, or null while it waits for its turn.
        ScreenMap Draw(OreMonitorView v,Reading r,bool urgent,double clock)
        {
            var key=r.Amount<0 ? new Key(r) : new Key((object)v.Tracker.Site??v.Tracker);
            if(!screens.TryGetValue(key,out var map) || !map.Matches(r))
            {
                if(paints<=(urgent?-UrgentPaints:0) || map==null && screens.Count>=MaxScreens) return null;
                if(map==null) screens.Add(key,map=assets.NewScreen());
                map.Update(r,clock); paints--;
            }
            Use(map,clock);
            return map;
        }
        void Use(ScreenMap map,double clock)
        {
            if(map.Animating) map.Advance(clock);
            map.Kept=map.Used=frame;
        }
        void Voice(OreMonitorView v,OreMonitorState state)
        {
            if(v.Voice==state) return;
            v.Voice=state; sound.Set(v.Sound,state,Time.time);
        }
        // Neither the distance nor the refresh of the screen has any part in this.
        void Light(OreMonitorView v,double clock)
        {
            var lamp=OreMonitorLamps.At(v.State,clock-v.Since);
            if(lamp==v.Lamp) return;
            v.Lamp=lamp; assets.Light(v.Leds,lamp);
        }
        // The first monitor starts at full brightness, the others breathe in step with it. One shared set of materials, no material per monitor.
        float Breathe(Lamp lamp,OreMonitorState state,bool used,ref bool was,ref double since,double clock)
        {
            if(used && !was) since=clock;
            was=used;
            if(!used) return 1;
            float level=OreMonitorLamps.Breath(state,clock-since);
            assets.Breathe(lamp,level);
            return level;
        }
        public void Dispose()
        {
            for(int i=views.Count-1;i>=0;i--) { if(views[i].Model) views[i].Model.SetActive(false); Remove(views[i]); }
            foreach(var map in screens.Values) map.Dispose();
            screens.Clear();
        }
    }
}
