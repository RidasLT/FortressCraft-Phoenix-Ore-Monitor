using System;
using System.Collections;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lab
{
    // Float measurements use the shipped display, a fixed camera and the independent player eye.
    // The final PNGs instead move the actual camera and eye together in the production scene.
    public static class AngleTest
    {
        static double Mean(Studio s,Color[] pixels,RectInt r)
        {
            double sum=0;
            for(int y=r.yMin;y<r.yMax;y++)
                for(int x=r.xMin;x<r.xMax;x++)
                {
                    Color c=pixels[y*s.W+x];
                    sum+=.2126*c.r+.7152*c.g+.0722*c.b;
                }
            return sum/(r.width*r.height);
        }

        static Vector3 Ray(float degrees,bool vertical=false)
        {
            float radians=degrees*Mathf.Deg2Rad;
            return Vector3.forward*Mathf.Cos(radians)+(vertical ? Vector3.up : Vector3.right)*Mathf.Sin(radians);
        }

        // Independent reference for the approved implementation, in linear emitted light.
        static double Expected(float degrees)
        {
            double x=Math.Max(0,Math.Min(1,Math.Cos(degrees*Math.PI/180)/.96));
            return .035+.965*x*x*(3-2*x);
        }

        public static IEnumerator Go(RenderPipelineAsset drawer,RenderPipelineAsset classic)
        {
            Studio.Use(drawer);
            var s=new Studio(768,512); s.NoBloom(); s.Target(768,512,true);
            yield return s.Frames(5);
            AudioSource voice=null;
            using var stage=new Stage(a=>{ a.mute=true; voice=a; });
            var vein=stage.Pit.Add(88,48000).Machine(2,8,100);
            var v=stage.Place(vein,Vector3.zero,false);
            var centre=v.Display.bounds.center;
            stage.Eye=centre+Vector3.forward*2;
            stage.Skip(85,.1);
            stage.Peak(v,Lamp.Green);
            Result.Check("angular test has genuine calculated ACTIVE numbers",v.State==OreMonitorState.Active &&
                v.Shown.Rate>0 && v.Shown.Eta!="---" && v.Display.enabled,$"{v.Shown.Label} {v.Shown.Rate} {v.Shown.Eta}");

            s.Cam.fieldOfView=2*Mathf.Atan(.42f/2)*Mathf.Rad2Deg;
            s.Look(centre+Vector3.forward*2,centre);
            var panel=Natural.Box(s,.323f,.18f,centre.z);
            var strip=Natural.Box(s,.06f,.005f,.16f);
            strip.y=Mathf.RoundToInt(s.Cam.WorldToScreenPoint(new Vector3(0,.323f,.16f)).y)-strip.height/2;
            var fixedReading=v.Shown;
            var fixedMaterial=v.Display.sharedMaterial;
            var fixedTexture=fixedMaterial.GetTexture("_EmissiveColorMap");
            var orientation=Quaternion.identity;
            var focus=centre;
            double light=0,led=0;
            IEnumerator Sample(float distance,float theta,bool vertical=false)
            {
                OreMonitorAssets.SetEye(focus+orientation*Ray(theta,vertical)*distance);
                yield return s.Frames(2);
                var pixels=s.Measure();
                light=Mean(s,pixels,panel);
                led=Mean(s,pixels,strip);
            }

            foreach(var pipe in new[]{drawer,classic})
            {
                Studio.Use(pipe); yield return s.Frames(7);
                string mode=pipe==drawer?"drawer":"classic";
                yield return Sample(40,0); double black=light;
                yield return Sample(5,0); double full=light-black, stripLevel=led;
                Result.Check(mode+" real display and LED emit above background",full>.004 && stripLevel>.02,
                    $"display {full:G5}, background {black:G5}, strip {stripLevel:G5}");
                double previous=1,worst=0,step=0,rise=0,lampError=0;
                for(int angle=0;angle<=90;angle++)
                {
                    yield return Sample(5,angle);
                    double ratio=(light-black)/full;
                    worst=Math.Max(worst,Math.Abs(ratio-Expected(angle)));
                    step=Math.Max(step,Math.Abs(ratio-previous));
                    rise=Math.Max(rise,ratio-previous);
                    lampError=Math.Max(lampError,Math.Abs(led/stripLevel-1));
                    previous=ratio;
                    if(angle%15==0 || angle==85)
                        Debug.Log(FormattableString.Invariant($"LAB LCD {mode} angle={angle} distance=5 linear={ratio:F5} expected={Expected(angle):F5}"));
                }
                Result.Check(mode+" measured angle curve at all 91 angles",worst<.012 && previous>.024 && previous<.046,
                    $"max absolute error {worst:P3}, grazing {previous:P3}");
                Result.Check(mode+" smooth, monotonic angular response",step<.032 && rise<.0025,
                    $"largest change per degree {step:P3}, rise {rise:P3}");
                Result.Check(mode+" angle leaves physical strips alone",lampError<.005,$"max change {lampError:P4}");

                foreach(float d in new[]{10f,22.5f,30f})
                {
                    yield return Sample(d,0); double front=light-black;
                    double want=Math.Pow(1-(d-10)/25,2);
                    double tolerance=d==10 ? .01 : .13; // blur changes mean radiance in the inset crop
                    Result.Check($"{mode} {d} m on-axis distance factor preserved",Math.Abs(front/full/want-1)<tolerance,
                        $"normalized {front/full:F5}, nominal {want:F5}");
                    double error=0;
                    foreach(float angle in new[]{-75f,-45f,30f,60f,85f})
                    {
                        yield return Sample(d,angle);
                        error=Math.Max(error,Math.Abs((light-black)/front-Expected(angle)));
                    }
                    yield return Sample(d,60,true);
                    error=Math.Max(error,Math.Abs((light-black)/front-Expected(60)));
                    Result.Check($"{mode} {d} m angle multiplies the blurred display in either axis",error<.015,
                        $"worst angular error {error:P3}, combined at 60 degrees {(light-black)/full:P3}");
                }
                yield return Sample(35.1f,75);
                Result.Check(mode+" shader keeps oblique display dark beyond cutoff",Math.Abs(light-black)<.0001,$"residual {light-black:E3}");

                // Rotate and translate the actual model while leaving the photographed area invariant.
                orientation=Quaternion.Euler(0,90,0);
                var shift=new Vector3(42,-33,51);
                stage.Scene.Move(v,shift,orientation);
                focus=shift+orientation*centre;
                s.Look(focus+orientation*Vector3.forward*2,focus);
                yield return s.Frames(5);
                yield return Sample(5,0); double rotated=light-black;
                yield return Sample(5,60);
                Result.Check(mode+" response follows panel normal across origin shift",Math.Abs(rotated/full-1)<.02 &&
                    Math.Abs((light-black)/rotated-Expected(60))<.012,$"face {rotated/full:P3}, 60 degrees {(light-black)/rotated:P3}");
                orientation=Quaternion.identity; focus=centre;
                stage.Scene.Move(v,Vector3.zero,orientation);
                s.Look(centre+Vector3.forward*2,centre);
                yield return s.Frames(5); yield return Sample(5,0);
                Result.Check(mode+" original brightness and screen restored",Math.Abs((light-black)/full-1)<.01 &&
                    v.Shown.Equals(fixedReading) && v.Display.sharedMaterial==fixedMaterial &&
                    fixedMaterial.GetTexture("_EmissiveColorMap")==fixedTexture && !v.Display.HasPropertyBlock(),"");
            }

            Studio.Use(drawer); yield return s.Frames(6);
            stage.Eye=centre+Ray(70)*2; stage.Step();
            Result.Check("oblique near eye keeps the ACTIVE loop and its linear settings",voice && voice.loop &&
                voice.clip==stage.Bank.Clips[(int)OreMonitorState.Active] && voice.rolloffMode==AudioRolloffMode.Linear &&
                Mathf.Abs(voice.minDistance-.5f)<.001f && Mathf.Abs(voice.maxDistance-5)<.001f,"");
            stage.Eye=centre+Ray(60)*34.99f; stage.Step();
            Result.Check("34.99 m at 60 degrees still awake",v.Display.enabled && !v.Asleep,"");
            stage.Eye=centre+Vector3.forward*35; stage.Step();
            var blank=OreMonitorAssets.Part(v.Model,"DisplayOff");
            Result.Check("35 m hardware shutdown",!v.Display.enabled && blank.enabled && v.Asleep,"");
            stage.Eye=centre+Ray(75)*37; stage.Skip(2.5);
            Result.Check("oblique sleep releases the readout, not the lens",v.Screen==null && stage.Scene.Screens==0 &&
                blank.enabled && !v.Display.enabled && v.Leds.enabled && v.Asleep,"");
            stage.Eye=centre+Ray(55)*2; stage.Skip(3,.05);
            Result.Check("returning at an angle restores the ore display",v.Screen!=null && v.Display.enabled && !blank.enabled &&
                !v.Asleep && v.Shown.Valid && v.Shown.Kind==88 && v.Shown.Baseline==fixedReading.Baseline,v.Shown.Label);

            // Same device, support and telemetry. Actual perspective changes, no post-processing of captures.
            s.Target(1920,1440,false); s.Cam.fieldOfView=30;
            Natural.Wall(v.Model,2); s.Room(.18f); s.GameGrade();
            s.Sun(new Vector3(1.2f,1.5f,2),new Color(1,.95f,.88f),.6f);
            stage.Eye=centre+Vector3.forward*2; stage.Skip(70,.1); stage.Peak(v,Lamp.Green);
            yield return s.Frames(32);
            foreach(int degrees in new[]{0,45,70,82})
            {
                stage.Eye=centre+Ray(degrees)*2;
                stage.Step();
                s.Look(stage.Eye.Value,centre);
                yield return s.Frames(8);
                s.Capture($"lcd_{degrees:00}");
            }
        }
    }
}
