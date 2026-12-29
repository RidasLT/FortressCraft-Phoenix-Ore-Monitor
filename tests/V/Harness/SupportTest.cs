using System;
using System.Collections;
using System.Linq;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object=UnityEngine.Object;

namespace Lab
{
    // The shipping scene creates the lights. Only the support, machine telemetry and clock are simulated.
    public static class SupportTest
    {
        static readonly Vector3[] Edge={Vector3.up,Vector3.down,Vector3.left,Vector3.right};
        static readonly string[] Side={"Top","Bottom","Left","Right"};
        static float Sample(Studio s,Color[] px,Vector3 p)
        {
            var uv=s.Cam.WorldToScreenPoint(p);
            float sum=0;
            for(int y=-2;y<=2;y++)
                for(int x=-2;x<=2;x++)
                    sum+=px[((int)uv.y+y)*s.W+(int)uv.x+x].maxColorComponent;
            return sum/25;
        }

        public static IEnumerator Go(RenderPipelineAsset drawer,Material control)
        {
            Studio.Use(drawer);
            var s=new Studio(1600,1200);
            s.NoBloom(); s.Target(1600,1200,true);
            s.Cam.orthographic=true; s.Cam.orthographicSize=.635f;
            s.Look(Vector3.forward*2,Vector3.zero);
            yield return s.Frames(5);
            var wall=new Material(control);
            wall.SetColor("_BaseColor",new Color(.65f,.65f,.65f));
            wall.SetFloat("_Metallic",0);
            var panel=LookTest.Block(Vector3.back*.5f,wall);
            panel.transform.localScale=new Vector3(2,2,1);
            int original=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
            using(var stage=new Stage())
            {
                var vein=stage.Pit.Add(88,60000,2).Machine(2,4,100);
                var v=stage.Place(vein,Vector3.zero);
                stage.Skip(.30);
                var lights=v.Model.GetComponentsInChildren<Light>(true);
                Result.Check("four real HDRP rectangles in SCANNING",lights.Length==4 && lights.All(l=>l.type==LightType.Rectangle && l.enabled && l.lightUnit==LightUnit.Nits && l.intensity>0),$"{v.State} {v.Lamp} count={lights.Length}");
                if(lights.Length!=4) yield break;
                bool hardware=true,placement=true;
                for(int i=0;i<4;i++)
                {
                    var l=lights.Single(a=>a.name=="Ore Monitor "+Side[i]);
                    var data=l.GetComponent<HDAdditionalLightData>();
                    hardware&=l.shadows==LightShadows.None && l.range<=.16f && data && !data.affectSpecular && data.volumetricDimmer==0 &&
                        !data.includeForRayTracing && !data.displayAreaLightEmissiveMesh && Mathf.Abs(data.shapeWidth-(i<2?.210f:.162f))<.0001f && Mathf.Abs(data.shapeHeight-.013f)<.0001f;
                    foreach(int face in new[]{1,2,4,8,16,32})
                    {
                        var rotation=OreMonitorPlacement.Rotation(OreMonitorPlacement.Normal(face),1);
                        var shift=new Vector3(3,-6,2);
                        stage.Scene.Move(v,shift,rotation);
                        placement&=Vector3.Dot(l.transform.forward,rotation*Edge[i])>.999f &&
                            Vector3.Distance(l.transform.position,shift+rotation*(Edge[i]*(i<2?.379f:.491f)+Vector3.forward*.115f))<.0001f;
                    }
                    stage.Scene.Move(v,Vector3.zero,Quaternion.identity);
                }
                Result.Check("lateral window sizes, no shadows, specular, volume, RT or visible emitter mesh",hardware,"");
                Result.Check("four outward normals and four positions on all six mount faces after an origin shift",placement,"");
                float peak=lights[0].intensity;
                Result.Check("SCANNING light colour at the white peak",lights.All(l=>((Color32)l.color).Equals(new Color32(250,254,255,255)) && l.intensity==peak),$"{lights[0].color} {peak} nits");
                // Float A/B with only the four light components toggled. Expose the hidden area of the
                // backing for a direct check that the rectangles do not shine inwards through the case.
                var renderers=v.Model.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
                foreach(var r in renderers) r.enabled=false;
                yield return s.Frames(6); var on=s.Measure();
                foreach(var l in lights) l.enabled=false;
                yield return s.Frames(5); var off=s.Measure();
                foreach(var l in lights) l.enabled=true;
                foreach(var r in renderers) r.enabled=true;
                for(int i=0;i<4;i++)
                {
                    float Excess(float cm)
                    {
                        var at=Edge[i]*((i<2?.378f:.490f)+cm*.01f);
                        return Sample(s,on,at)-Sample(s,off,at);
                    }
                    float max=0;
                    for(int k=1;k<=20;k++) max=Mathf.Max(max,Excess(k));
                    int reach=0;
                    for(int k=1;k<=20;k++) if(Excess(k)>=max*.10f) reach=k;
                    Result.Check($"{Side[i]} support receives light, no rear or remote spill",max>.0005f && Excess(5)>.0001f && Excess(-4)<max*.01f && Excess(20)<max*.01f,
                        $"peak {max:G4}, behind {Excess(-4):G4}, +5/+10/+15/+20 cm {Excess(5):G4}/{Excess(10):G4}/{Excess(15):G4}/{Excess(20):G4}");
                    Result.Check($"{Side[i]} 10% reach around 5–10 cm",reach>=5 && reach<=11,$"{reach} cm (1 cm grid)");
                }
                stage.Eye=Vector3.forward*(22.5f+.1325f); stage.Step();
                Result.Check("display and light use same squared distance response at 22.5 m",lights.All(l=>Mathf.Abs(l.intensity/peak-.25f)<.002f),$"{lights[0].intensity/peak:P2}");
                stage.Eye=Vector3.forward*36; stage.Step();
                Result.Check("asleep turns off every light independently of the white indicators",v.Asleep && v.Lamp==Lamp.White && lights.All(l=>!l.enabled && l.intensity==0),"");
                stage.Eye=Vector3.forward*2; stage.Skip(.25);
                Result.Check("approach reuses the same four lights",lights.All(l=>l.enabled && l.intensity==peak) && v.Model.GetComponentsInChildren<Light>().Length==4,"");
                stage.Skip(.75);
                Result.Check("SCANNING OFF phase: all four are dark",v.Lamp==Lamp.Dark && lights.All(l=>!l.enabled && l.intensity==0),$"{v.State} {v.Lamp}");
                stage.Skip(92,.1);
                stage.Peak(v,Lamp.Green);
                s.Cam.orthographic=false; s.Cam.fieldOfView=31;
                s.Target(1920,1440,false);
                s.GameGrade();
                s.Look(stage.Eye.Value,new Vector3(0,0,.09f));
                yield return s.Frames(5); s.Capture("support_active_dark");
                Result.Check("ACTIVE lights follow the physical strips",v.State==OreMonitorState.Active && lights.All(l=>l.enabled && l.color.g>.95f && l.color.r<.3f && l.color.b<.02f),$"{v.State} {lights[0].color} {lights[0].intensity} nits");
                float green=lights[0].intensity;
                float stripPeak=v.Leds.sharedMaterial.GetColor("_EmissiveColor").g;
                stage.Skip(1.5);
                float relative=v.Leds.sharedMaterial.GetColor("_EmissiveColor").g/stripPeak;
                Result.Check("dim green pulse never cuts out or lags the HDR emission",lights.All(l=>l.enabled && l.intensity>0 && l.intensity<green && Mathf.Abs(l.intensity/green-relative)<.001f && l.color.g>.95f && l.color.b<.01f),$"{lights[0].color} {lights[0].intensity} nits, emission {relative:P3}");
                stage.Skip(1.5);
                Object.Destroy(panel); Object.Destroy(wall);
                Natural.Wall(v.Model,2);
                s.Room(.04f); s.Sun(new Vector3(1,1,2),Color.white,.24f);
                yield return s.Frames(32); s.Capture("support_active_ore");
                // ID still maps to this deposit, but this particular monitor's anchor is gone.
                vein.Extra=_=>60000;
                stage.Skip(2);
                Result.Check("loss of support disables spill only",lights.All(l=>!l.enabled) && v.Leds.enabled && v.Display.enabled && !v.Asleep,$"{v.State}");
                stage.Scene.Remove(v);
                yield return s.Frames(2);
                Result.Check("removed device leaves no light components",lights.All(l=>!l),"");
                var many=Enumerable.Range(0,30).Select(i=>stage.Place(stage.Pit.Add(84,500),Vector3.right*i)).ToArray();
                stage.Skip(.35);
                int Count()=>many.Sum(m=>m.Model.GetComponentsInChildren<Light>().Count(l=>l.enabled));
                Result.Check("30 monitors respect the 40-light budget",Count()==40 && many.Take(10).All(m=>m.Model.GetComponentsInChildren<Light>().Length==4),$"{Count()} enabled");
                stage.Eye=new Vector3(29,0,2); stage.Skip(.5);
                Result.Check("budget transfers to nearer devices without duplicate lights",Count()==40 && many.Sum(m=>m.Model.GetComponentsInChildren<Light>().Length)==40 && many.Skip(20).All(m=>m.Model.GetComponentsInChildren<Light>().Length==4),$"{Count()} enabled");
                stage.Eye=Vector3.forward*40; stage.Skip(.3);
                int reads=stage.Pit.Reads;
                stage.Skip(2);
                Result.Check("all sleeping: zero active lights and zero support reads",Count()==0 && reads==stage.Pit.Reads,$"{Count()} enabled, {stage.Pit.Reads-reads} reads");
            }
            yield return s.Frames(4);
            int after=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
            Result.Check("scene disposal clears every set, only studio sun added",after==original+1,$"original {original} final {after}");
        }
    }
}
