using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Globalization;
using Ridas.OreMonitor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Lab
{
    public static class RangeTest
    {
        const int W=1440,H=960;
        static float Lum(Color32 c) => .2126f*Mathf.GammaToLinearSpace(c.r/255f)+.7152f*Mathf.GammaToLinearSpace(c.g/255f)+.0722f*Mathf.GammaToLinearSpace(c.b/255f);
        static (double light,double sharp,double led) Read(Color32[] pixels)
        {
            double total=0,energy=0,edges=0;
            for(int y=270;y<690;y++) for(int x=360;x<1080;x++)
            {
                int i=y*W+x; float l=Lum(pixels[i]),dx=Lum(pixels[i+1])-l,dy=Lum(pixels[i+W])-l;
                total+=l;energy+=l*l;edges+=dx*dx+dy*dy;
            }
            return (total/(720*420),edges/Math.Max(1e-9,energy),Lum(pixels[849*W+W/2]));
        }
        public static IEnumerator Go(RenderPipelineAsset on,RenderPipelineAsset off)
        {
            var s=new Studio(W,H);Studio.Use(on);yield return s.Frames(5); s.Room(.35f);s.NoBloom();
            var bank=DeviceTest.Load();
            var model=bank.Create(new Vector3(259.5f,250,297.5f),Quaternion.identity);
            var display=model.transform.Find("Display").GetComponent<MeshRenderer>();
            var map=bank.NewScreen();var reading=new Reading(89,Quality.Complete,266185,289000,45,true);
            map.Update(reading);bank.Show(model,reading.State,map);
            var centre=display.bounds.center;
            void Aim(float d)
            {
                s.Look(centre+Vector3.forward*d,centre);s.Cam.fieldOfView=2*Mathf.Atan(.42f/d)*Mathf.Rad2Deg;
                OreMonitorAssets.SetEye(s.Cam.transform.position);
            }
            var bundle=AssetBundle.GetAllLoadedAssetBundles().Single(b=>b.Contains("Icon_Tin"));
            foreach(var id in FieldTest.Ids.Take(11))
            {
                string k=OreCatalog.Icon(id);
                var png=bundle.LoadAsset<TextAsset>("Icon_"+k);
                File.WriteAllBytes(Path.Combine(Studio.Arg("-labOut"),k+".png"),png.bytes);
                Result.Check("bundled "+id+" -> "+k,png.bytes.Length>2000,png.bytes.Length+" bytes");
            }
            var panel=Shader.GetGlobalVector("_OreMonitorPanel");
            var range=Shader.GetGlobalVector("_OreMonitorDistance");
            Debug.Log($"LAB OPTICS {display.sharedMaterial.shader.name} centre={centre:F5} mpb={display.HasPropertyBlock()} range={range:F4} panel={panel:F4} mipCount={map.Material.GetTexture("_EmissiveColorMap").mipmapCount}");
            foreach(var pipe in new[]{on,off})
            {
                Studio.Use(pipe);Aim(5);yield return s.Frames(22);
                string mode=pipe==on?"on":"off";
                Result.Check("GRD "+mode,Studio.DrawerActive()==(pipe==on),pipe.name);
                double last=2,full=0,sharp=0,led=0;
                bank.HideReadout(model);yield return s.Frames(6);double black=Read(s.Capture(null)).light;
                bank.Show(model,reading.State,map);
                foreach(int d in new[]{5,10,15,20,25,30,34,35,40,45})
                {
                    Aim(d);yield return s.Frames(7);var pixels=s.Capture(mode+d);
                    var a=Read(pixels);var eye=Shader.GetGlobalVector("_OreMonitorEye");
                    float actual=bank.Distance(model,eye);
                    if(d==5){full=a.light-black;sharp=a.sharp;led=a.led;}
                    double relative=(a.light-black)/full,detail=a.sharp/sharp;
                    double t=Math.Max(0,Math.Min(1,(actual-range.x)/(range.y-range.x)));
                    double brightness=Math.Pow(1-t,range.z),blur=t>0?panel.y*Math.Pow(t,range.w):0;
                    Debug.Log(FormattableString.Invariant($"LAB RANGE {mode} d={actual:F4} intensity={brightness:F6} blurMM={blur*1000:F4} measured={relative:F6} detail={detail:F6} LED={a.led:F6}"));
                    bool ok=Math.Abs(actual-d)<.002 && full>.005 && led>.03 && Math.Abs(a.led/led-1)<.05 &&
                        (d<=10 ? Math.Abs(relative-1)<.01 : d>=35 ? Math.Abs(relative)<.002 : relative>brightness*.9-.01 && relative<brightness+.12 && relative<last) /* white text is brighter than an 8-bit picture can show, so the measured share is a little higher */ &&
                        (d!=20 || detail<.5) && (d!=30 || detail<.15);
                    Result.Check("GPU distance "+mode+" "+d,ok,"");
                    last=relative;
                    if(d>=35)
                    {
                        bank.HideReadout(model);yield return s.Frames(5);
                        int diff=Studio.Changed(pixels,s.Capture(null),W,360,1080,2);
                        Result.Check("shader matches independent black screen "+d,diff<5,diff+" pixels");
                        bank.Show(model,reading.State,map);
                    }
                }
                Aim(5);yield return s.Frames(7);
                Result.Check("return to 5m",Math.Abs((Read(s.Capture(mode+"back")).light-black)/full-1)<.01,"");
                // Secondary camera close to glass while player remains 45 metres away.
                OreMonitorAssets.SetEye(centre+Vector3.forward*45);yield return s.Frames(5);
                Result.Check("player eye wins over render camera",Math.Abs(Read(s.Capture(mode+"secondary")).light-black)<.0002,"");
                Aim(25);yield return s.Frames(6);
                var before=s.Capture(mode+"pre");var value=Shader.GetGlobalVector("_OreMonitorEye");
                map.Update(new Reading(89,Quality.Complete,180018,289000,112,true),0);map.Advance(.070);
                yield return s.Frames(4);var mid=s.Capture(mode+"mid");
                map.Advance(.151);yield return s.Frames(4);var after=s.Capture(mode+"post");
                Result.Check("150 ms while dimmed "+mode,Studio.Changed(before,mid,W,530,1090)>200 && Studio.Changed(mid,after,W,530,1090)>200 &&
                    Shader.GetGlobalVector("_OreMonitorEye")==value && !map.Animating && !display.HasPropertyBlock() &&
                    (Read(after).light-black)/full<.3,"");
                map.Update(reading);
            }
            Object.Destroy(model);map.Dispose();yield return s.Frames(3);bank.Dispose();
        }
    }
}
