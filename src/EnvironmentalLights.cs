using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Ridas.OreMonitor
{
    // The four side windows throw real diffuse light along the supporting surface. Never change the pipeline.
    // A scene owns a bounded pool. Each set lives under its current model, including during world-origin shifts.
    internal sealed class EnvironmentalLights
    {
        const int Maximum=10;
        const float Hysteresis=.35f, HandoffSeconds=.18f;
        readonly Group[] groups;
        readonly OreMonitorView[] nearest;
        readonly bool rectangles;

        internal EnvironmentalLights()
        {
            var hd=GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset;
            var limits=hd.currentPlatformRenderPipelineSettings.lightLoopSettings;
            rectangles=ShaderConfig.s_AreaLights!=0 && limits.maxAreaLightsOnScreen>=4;
            int available=rectangles ? limits.maxAreaLightsOnScreen : limits.maxPunctualLightsOnScreen;
            // Both Phoenix presets allow 64 rectangles. Leave at least 24 to the world on these presets.
            int budget=available<4 ? 0 : Math.Min(Maximum,Math.Max(1,available*5/32));
            groups=new Group[budget];
            nearest=new OreMonitorView[budget];
        }

        static float Rank(OreMonitorView v) => v.EyeDistance-(v.HasLights ? Hysteresis : 0);

        static bool Supported(OreMonitorView v,IVoxels world,double clock)
        {
            // A shared deposit can survive the loss of just this monitor's support. Check that one cell only,
            // once per second for candidates. Tolerate a transient busy segment, never a confirmed empty cell.
            if(clock>=v.CheckSupport)
            {
                if(world.Read(v.Tracker.Support,out ushort id,out _))
                {
                    ushort original=v.Tracker.Saved.Kind;
                    v.SupportUntil=OreCatalog.Key(id)!=null && (original==0 || original==id) ? clock+2 : 0;
                    v.CheckSupport=clock+1;
                }
                else v.CheckSupport=clock+.25;
            }
            return clock<v.SupportUntil;
        }

        internal void Update(List<OreMonitorView> views,IVoxels world,double clock,float step,float green,float yellow)
        {
            if(groups.Length==0) return;
            int n=0;
            // Stable insertion by distance, with a preference for current owners near the last slot.
            // Never use renderer.isVisible: it includes secondary cameras and can lag camera movement.
            foreach(var v in views)
            {
                v.WantsLights=false;
                if(v.Asleep || world==null) { v.CheckSupport=v.SupportUntil=0; continue; }
                float rank=Rank(v);
                if(n==nearest.Length && rank>=Rank(nearest[n-1]) || !Supported(v,world,clock)) continue;
                int seat=Math.Min(n,nearest.Length-1);
                while(seat>0 && Rank(nearest[seat-1])>rank) { nearest[seat]=nearest[seat-1]; seat--; }
                nearest[seat]=v;
                if(n<nearest.Length) n++;
            }
            for(int i=0;i<n;i++) nearest[i].WantsLights=true;

            foreach(var g in groups)
            {
                if(g==null || !g.Owner.HasLights) continue;
                var v=g.Owner;
                if(!v.WantsLights && (v.Asleep || world==null || clock>=v.SupportUntil)) g.Off();
                else g.Drive(step,green,yellow);
            }

            for(int i=0;i<n;i++)
            {
                var v=nearest[i]; nearest[i]=null;
                if(v.HasLights) continue;
                // A disabled group stays under the old model. Prefer that set when it wakes, even if
                // another slot is free earlier in the pool. Two sets must never share the same owner.
                int next=groups.Length;
                for(int slot=0;slot<groups.Length;slot++)
                {
                    var candidate=groups[slot];
                    if(candidate?.Owner==v) { next=slot; break; }
                    if(next==groups.Length && (candidate==null || !candidate.Owner.HasLights)) next=slot;
                }
                if(next==groups.Length) continue; // an outgoing group will finish its fade shortly
                var g=groups[next]??=new Group(v,rectangles);
                g.Assign(v);
                g.Drive(step,green,yellow);

            }
        }

        internal void Remove(OreMonitorView v)
        {
            for(int i=0;i<groups.Length;i++)
                if(groups[i]?.Owner==v)
                {
                    if(v.Model) groups[i].Off();
                    groups[i]=null; // Scene.Remove destroys these children with the model
                }
        }

        sealed class Group
        {
            readonly Light[] lamps=new Light[4];
            readonly float peak;
            public OreMonitorView Owner { get; private set; }
            float gain,power;
            Color tint;

            public Group(OreMonitorView v,bool rectangles)
            {
                Owner=v;
                peak=rectangles ? 12f : .015f; // nits, or candela for the restricted-pipeline fallback
                // generate_model.py: lateral lenses at z=.115, half-lengths .105 and .081, 13 mm high.
                // Start 1 mm outside their surfaces. One-sided emission faces away from the housing.
                lamps[0]=Create("Top",Vector3.up,.379f,.210f,rectangles);
                lamps[1]=Create("Bottom",Vector3.down,.379f,.210f,rectangles);
                lamps[2]=Create("Left",Vector3.left,.491f,.162f,rectangles);
                lamps[3]=Create("Right",Vector3.right,.491f,.162f,rectangles);
            }

            Light Create(string name,Vector3 edge,float offset,float length,bool area)
            {
                var child=new GameObject("Ore Monitor "+name);
                child.transform.SetParent(Owner.Model.transform,false);
                child.transform.localPosition=edge*offset+Vector3.forward*.115f;
                child.transform.localRotation=Quaternion.LookRotation(area ? edge : edge-Vector3.forward*.65f,Vector3.forward);
                var light=child.AddComponent<Light>();
                light.enabled=false;
                light.type=area ? LightType.Rectangle : LightType.Spot;
                var data=child.AddComponent<HDAdditionalLightData>();
                if(area) data.SetAreaLightSize(new Vector2(length,.013f));
                else { light.spotAngle=104; light.innerSpotAngle=60; }
                light.shadows=LightShadows.None;
                light.lightUnit=area ? LightUnit.Nits : LightUnit.Candela;
                light.range=.155f;
                light.intensity=0;
                data.volumetricDimmer=0;
                data.affectSpecular=false;
                data.includeForRayTracing=false;
                data.displayAreaLightEmissiveMesh=false;
                return light;
            }

            public void Assign(OreMonitorView v)
            {
                if(Owner!=v)
                {
                    foreach(var light in lamps) light.transform.SetParent(v.Model.transform,false);
                    Owner=v;
                }
                v.HasLights=true;
            }

            public void Off()
            {
                if(power>0)
                    foreach(var light in lamps) { light.enabled=false; light.intensity=0; }
                power=gain=0;
                Owner.HasLights=false;
            }

            public void Drive(float step,float green,float yellow)
            {
                gain=Mathf.MoveTowards(gain,Owner.WantsLights ? 1 : 0,step/HandoffSeconds);
                if(gain<=0 && !Owner.WantsLights) { Off(); return; }
                var lamp=Owner.Lamp;
                float level=lamp==Lamp.Green ? green : lamp==Lamp.Yellow ? yellow : 1;
                OreMonitorLamps.Output(lamp,level,out Color colour,out float factor);
                float distance=1-Mathf.InverseLerp(OreMonitorSettings.DisplayClearUntil,OreMonitorSettings.DisplayDarkFrom,Owner.EyeDistance);
                float value=peak*factor*gain*distance*distance;
                bool changeTint=value>0 && !tint.Equals(colour);
                if(power==value && !changeTint) return;
                foreach(var light in lamps)
                {
                    if(changeTint) light.color=colour;
                    if(value!=power) light.intensity=value;
                    if((power>0)!=(value>0)) light.enabled=value>0;
                }
                power=value;
                if(changeTint) tint=colour;
            }
        }
    }
}
