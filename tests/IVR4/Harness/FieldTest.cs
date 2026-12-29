using System;
using System.Collections;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Ridas.OreMonitor;
using Object=UnityEngine.Object;
using Debug=UnityEngine.Debug;
namespace Lab
{
    public sealed class FieldTest:IVoxels
    {
        readonly Cell support=new Cell(4611686017890517007,1,2);
        ushort kind,amount;
        bool missing;
        public bool Read(Cell p,out ushort id,out ushort q)
        {
            bool member=p.Equals(support) || p.Equals(support.Next(0));
            id=member && amount>0?kind:(ushort)1; q=member?amount:(ushort)0;
            return !missing;
        }
        public static ushort[] Ids={88,84,86,87,89,85,90,91,150,151,152,153};
        public static Reading Sample(int i)
        {
            var f=new FieldTest {kind=Ids[i%Ids.Length],amount=12000};
            var reg=new Surveys(); var watch=reg.Attach(f.support,null);
            for(int j=0;j<=61;j++)
            {
                if(i%4==0) f.amount-=5;
                if(i%4==2) f.amount=(ushort)(12000-190*Math.Min(60,j));
                if(i%4==3 && j>=60) f.amount=0;
                reg.Tick(f,j,100,100);
            }
            if(i==12) { f.missing=true; for(double t=62;t<63.5;t+=.25) reg.Tick(f,t,100,100); } // unreadable for more than a second
            return watch.Data;
        }
        public static IEnumerator Go(RenderPipelineAsset on,RenderPipelineAsset off)
        {
            var s=new Studio(1440,1080); Studio.Use(on); yield return s.Frames(4);
            s.GameGrade(); s.Room(1); s.Sun(new Vector3(1.2f,1.5f,2),new Color(1,.95f,.88f),2.2f);
            var bank=DeviceTest.Load();
            var model=bank.Create(Vector3.zero,Quaternion.identity);
            var screen=bank.NewScreen();
            var middle=new Vector3(0,0,.08f);
            void Distance(float metres)
            {
                s.Look(middle+Vector3.forward*metres,middle); OreMonitorAssets.SetEye(s.Cam.transform.position);
                s.Cam.fieldOfView=2*Mathf.Atan(.45f/metres)*Mathf.Rad2Deg;
            }
            Distance(2);
            yield return s.Frames(24);
            var boot=new Startup(true);
            var live=new Reading(89,Quality.Complete,266185,266185,0);
            boot.Begin(0); var init=boot.Cover(0,live);
            screen.Update(init);
            Result.Check("scan placeholders",init.Label=="SCANNING" && init.Rate<0 && init.Amount<0 && init.Eta=="---" && init.PercentText=="---%",init.Label);
            for(int t=0;t<=10;t++)
            {
                var presented=boot.Ready(t,live)?live:boot.Cover(t,live); screen.Update(presented);
                bank.Show(model,presented.State,screen); bank.Light(OreMonitorAssets.Part(model,"LED"),OreMonitorLamps.At(presented.State,t));
                yield return s.Frames(10); s.Capture("scan"+t);
                Result.Check("boot "+t,t==10?presented.State==OreMonitorState.Paused:!presented.Valid,presented.Label);
            }
            var pct=new Reading(88,Quality.Complete,2691097,2691716,619);
            screen.Update(pct); bank.Show(model,pct.State,screen);
            yield return s.Frames(10); s.Capture("precision");
            var from=new Reading(88,Quality.Complete,90000,100000,600);
            var to=new Reading(88,Quality.Complete,30000,120000,905);
            screen.Update(from); bank.Show(model,from.State,screen);
            yield return s.Frames(8); s.Capture("before");
            screen.Update(to,0);
            foreach(int ms in new[]{0,40,70,80,110,150})
            {
                screen.Advance(ms/1000.0);
                yield return s.Frames(5); s.Capture("step"+ms);
                Result.Check("numeric fade "+ms+"ms",screen.Animating==(ms<150),"");
            }
            screen.Update(to,.16); Result.Check("identical reading idle",!screen.Animating,"");
            screen.Update(new Reading(88,Quality.Complete,30000,120000,905.001),.17);
            Result.Check("identical formatted fields idle",!screen.Animating,"");
            screen.Update(from,.18); screen.Suspend();
            Result.Check("sleep cancels work and invalidates partial texture",!screen.Animating && !screen.Matches(from),"");
            screen.Update(from); screen.Update(new Reading(88,Quality.Complete,90000,100000,0),.3);
            bank.Show(model,OreMonitorState.Paused,screen);
            yield return s.Frames(5); s.Capture("instantStop"); screen.Advance(.46);
            screen.Update(new Reading(88,Quality.Complete,0,100000,0),.5);
            bank.Show(model,OreMonitorState.Depleted,screen);
            yield return s.Frames(5); s.Capture("instantEmpty"); screen.Advance(.66);
            for(int i=0;i<=12;i++)
            {
                Reading data=Sample(i);
                Result.Check("observed "+data.Kind,i==12 ? data.State==OreMonitorState.Neutral : (int)data.State==i%4,data.Label+" "+data.Amount+"/"+data.Baseline+" "+data.Rate+" "+data.Eta);
                screen.Update(data); bank.Show(model,data.State,screen);
                yield return s.Frames(10); s.Capture("ore"+i.ToString("00"));
            }
            var resources=System.Linq.Enumerable.Single(AssetBundle.GetAllLoadedAssetBundles(),v=>v.Contains("Icon_Tin"));
            long mem=0,bytes=0;
            foreach(ushort id in Ids)
            {
                string k=OreCatalog.Icon(id);
                if(k==null) continue;
                var pic=new Texture2D(2,2,TextureFormat.RGBA32,false);
                pic.LoadImage(resources.LoadAsset<TextAsset>("Icon_"+k).bytes);
                mem+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(pic);
                bytes+=pic.GetPixels32().Length*4L;
                Object.Destroy(pic);
            }
            Debug.Log($"LAB icon comparison 256 Unity runtime bytes {mem} decoded RGBA {bytes}");
            var sw=Stopwatch.StartNew();
            var a=Sample(0); var b=Sample(1);
            sw.Restart(); for(int k=0;k<60;k++) screen.Update(k%2==0?a:b);
            Debug.Log($"LAB readout main thread {sw.Elapsed.TotalMilliseconds/60:F3} ms/change, including texture upload submission");
            screen.Update(a); bank.Show(model,a.State,screen);
            foreach(float d in new float[]{5,10,20,30,34,35,45,2})
            {
                Distance(d); yield return s.Frames(10); s.Capture("distance"+d);
            }
            int first=0;
            foreach(var pipe in new[]{off,on})
            {
                Studio.Use(pipe); model.SetActive(false); yield return s.Frames(18); var blank=s.Capture(null);
                model.SetActive(true); yield return s.Frames(16); var shot=s.Capture(pipe==off?"classic":"drawer");
                int pixels=Studio.Changed(blank,shot,s.W,0,s.W);
                Result.Check("active drawer matches selection",Studio.DrawerActive()==(pipe==on),pipe.name);
                Result.Check("same visible device in both modes",pixels>100000 && (first==0 || Math.Abs(first-pixels)<first*.01),pixels+" px");
                first=pixels;
                screen.Update(to,3);
                screen.Advance(3.07); yield return s.Frames(5);
                var dim=s.Capture(null);
                screen.Advance(3.16); yield return s.Frames(5);
                var final=s.Capture(null);
                screen.Update(a); yield return s.Frames(6);
                Result.Check("fade visible, restored in "+pipe.name, Studio.Changed(shot,dim,s.W,520,850)>500 &&
                    Studio.Changed(dim,final,s.W,520,850)>500 && Studio.Changed(shot,s.Capture(null),s.W,520,850)<500,"");
            }
            Object.Destroy(model); screen.Dispose(); yield return s.Frames(2); bank.Dispose();
        }
    }
}
