using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Ridas.OreMonitor;
using Object=UnityEngine.Object;
using static R1Build;
using static Ridas.OreMonitor.OreMonitorPlacement;

public static class R1Visual
{
    static Light Sun(Vector3 source,Color tint,float lux)
    {
        var go=new GameObject("Soft key");
        var l=go.AddComponent<Light>(); l.type=LightType.Directional;
        go.AddComponent<HDAdditionalLightData>();
        go.transform.rotation=Quaternion.LookRotation(-source);
        l.color=tint; l.lightUnit=LightUnit.Lux; l.intensity=lux*.72f;
        return l;
    }
    static GameObject Ore()
    {
        // Isolated studio prop. One metre cube with irregular copper-rich inclusions.
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name="Simulated copper ore"; go.transform.position=new Vector3(0,0,-.5f);
        var mat=new Material(Shader.Find("HDRP/Lit"));
        var tex=new Texture2D(512,512,TextureFormat.RGBA32,true);
        var colors=new Color[512*512];
        for(int i=0;i<colors.Length;i++) {
            float x=i%512/512f,y=i/512/512f;
            float noise(float k)=>Mathf.PerlinNoise(x*k+1.3f,y*k+3.8f);
            float stone=noise(16)*.26f+noise(62)*.32f+noise(259)*.42f;
            float v=noise(7)*.5f+noise(37)*.28f+stone*.22f;
            colors[i]=(v>.576f?new Color(1,.53f,.24f):new Color(.43f,.49f,.55f))*(stone+.24f);
        }
        tex.SetPixels(colors); tex.Apply();
        mat.SetTexture("_BaseColorMap",tex); mat.SetFloat("_Smoothness",.15f);
        HDMaterial.ValidateMaterial(mat);
        go.GetComponent<Renderer>().sharedMaterial=mat;
        go.SetActive(false); return go;
    }
    static void Tests(OreMonitorAssets bank, GameObject main)
    {
        var parts=main.GetComponentsInChildren<MeshRenderer>();
        var names="MainHousing RearMount FrontFrame OrangeTrim DisplaySurface DisplayGlass LampBezels Fasteners VentilationDetails Indicator_Left Indicator_Right Indicator_Top Indicator_Bottom".Split(' ');
        Check(names.All(n=>parts.Count(r=>r.name==n)==1),"part names");
        var display=parts.Single(x=>x.name=="DisplaySurface");
        var bounds=parts.First().bounds;
        foreach(var p in parts) bounds.Encapsulate(p.bounds);
        Check((bounds.size-new Vector3(.98f,.756f,.162f)).magnitude<.0001f && Mathf.Abs(bounds.min.z)<.0001f,"bounds");
        Debug.Log("R1 instantiated size "+bounds.size.ToString("F7")+" back="+bounds.min.z);
        var clones=Enumerable.Range(1,99).Select(i=>bank.Create(Vector3.right*i*3,Quaternion.identity)).ToArray();
        var mesh=parts.Select(x=>x.GetComponent<MeshFilter>().sharedMesh).ToArray();
        foreach(var go in clones) {
            var group=go.GetComponentsInChildren<MeshRenderer>();
            for(int i=0;i<13;i++) Check(group[i].sharedMaterial==parts[i].sharedMaterial && group[i].GetComponent<MeshFilter>().sharedMesh==mesh[i],"resource copy");
        }
        foreach(var go in clones) Object.DestroyImmediate(go);
        Debug.Log("R1 100 instances shared all 13 meshes and 7 materials, 99 destroyed");
        var normals=new[]{Vector3.up,Vector3.down,Vector3.forward,Vector3.back,Vector3.right,Vector3.left};
        for(int i=0;i<6;i++){
            var n=normals[i]; int f=1<<i;
            bool accept(bool ore,bool empty,int sign=1)=>Allowed(ore,empty,f,(int)n.x*sign,(int)n.y*sign,(int)n.z*sign);
            Check(accept(true,true) && !accept(false,true) && !accept(true,false) && !accept(true,true,-1),"support");
            Check(Normal(f|192)==n,"flag");
            var pivot=Pivot(n-Vector3.one*.5f,n);
            main.transform.SetPositionAndRotation(pivot,Rotation(n));
            Check((pivot-n*.5f).sqrMagnitude<1e-8 && Vector3.Dot(display.bounds.center-pivot,n)>.132f && Vector3.Dot(main.transform.forward,n)>.9999f,"face");
            Debug.Log("R1 face "+f+" "+n+" pivot "+pivot+" screen "+display.bounds.center.ToString("F5")+" ore-only/empty check passed");
        }
        main.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        Check(!Allowed(true,true,0,0,0,0) && !Allowed(true,true,3,0,0,0),"invalid flags");
    }
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var gpu=SystemInfo.graphicsDeviceName;
        Debug.Log("R1 GPU "+gpu+" "+SystemInfo.graphicsDeviceType+" "+SystemInfo.graphicsDeviceVersion);
        Check(gpu.Contains("4090") && SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D12,"D3D12 hardware required");
        ShaderUtil.allowAsyncCompilation=false;
        var initCam=new GameObject("Initialize HDRP").AddComponent<Camera>();
        initCam.gameObject.AddComponent<HDAdditionalCameraData>();
        initCam.targetTexture=RenderTexture.GetTemporary(128,128,24);
        initCam.Render();
        var target=initCam.targetTexture; initCam.targetTexture=null; RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(initCam.gameObject);
        Debug.Log("R1 active "+RenderPipelineManager.currentPipeline+" "+Shader.Find("HDRP/Lit").isSupported);
        var bank=new OreMonitorAssets();
        var path=Path.Combine(Output,OreMonitorAssets.FileName);
        string hash=File.ReadAllText(Root+"/build/R1/bundle.sha256").Trim();
        try { bank.Load(path,"invalid"); throw new Exception("hash bypass"); } catch(InvalidDataException e){Check(e.Message.Contains("SHA-256"),e.Message);}
        bank.Load(path,hash); bank.Load(path,hash);
        var bundle=AssetBundle.GetAllLoadedAssetBundles().Single(b=>b.name==OreMonitorAssets.FileName);
        Debug.Log("R1 addresses "+string.Join(" ",bundle.GetAllAssetNames()));
        foreach(string map in new[]{"metallic","roughness"}){
            var t=bundle.LoadAsset<Texture2D>("assets/textures/om_"+map+".png");
            Check(t && t.width==2048 && t.height==2048,map);
            Debug.Log("R1 extra "+t.name+" "+t.format);
        }
        var model=bank.Create(Vector3.zero,Quaternion.identity);
        Tests(bank,model);
        var lights=new[]{Sun(new Vector3(1,1.5f,2),new Color(1,.91f,.82f),5.6f),
            Sun(new Vector3(-2,.2f,1),new Color(.77f,.88f,1),3.8f),
            Sun(new Vector3(-1,1,-2),new Color(.85f,.91f,1),6),
            Sun(new Vector3(1,-.8f,-1),new Color(.91f,.84f,.81f),2.8f)};
        var ore=Ore();
        var v=new GameObject("Studio").AddComponent<Volume>(); v.isGlobal=true; v.priority=100;
        v.sharedProfile=ScriptableObject.CreateInstance<VolumeProfile>();
        v.sharedProfile.Add<VisualEnvironment>(true).skyType.Override(0);
        v.sharedProfile.Add<Fog>(true).enabled.Override(false);
        var indirect=v.sharedProfile.Add<IndirectLightingController>(true);
        indirect.indirectDiffuseLightingMultiplier.Override(0);
        indirect.reflectionLightingMultiplier.Override(0);
        var exposure=v.sharedProfile.Add<Exposure>(true); exposure.mode.Override(ExposureMode.Fixed); exposure.fixedExposure.Override(0);
        v.sharedProfile.Add<Tonemapping>(true).mode.Override(TonemappingMode.None);
        var bloom=v.sharedProfile.Add<Bloom>(true); bloom.intensity.Override(.26f); bloom.threshold.Override(.9f);
        var cam=new GameObject("Camera").AddComponent<Camera>();
        var hd=cam.gameObject.AddComponent<HDAdditionalCameraData>();
        hd.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;
        hd.backgroundColorHDR=new Color(.012f,.019f,.029f,1);
        hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
        cam.nearClipPlane=.01f; cam.farClipPlane=25; cam.enabled=false;
        const int W=1600,H=1200;
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        cam.targetTexture=rt;
        var png=new Texture2D(W,H,TextureFormat.RGB24,false);
        var dir=Root+"/assets/renders/unity/dev.4";
        Directory.CreateDirectory(dir);
        void Shot(string filename,Vector3 eye,Vector3 target,float fov){
            cam.fieldOfView=fov;
            cam.transform.position=eye; cam.transform.LookAt(target);
            for(int i=0;i<3;i++) cam.Render();
            Check(RenderPipelineManager.currentPipeline is HDRenderPipeline,"No active HDRP");
            var prev=RenderTexture.active; RenderTexture.active=rt;
            png.ReadPixels(new Rect(0,0,W,H),0,0); png.Apply(); RenderTexture.active=prev;
            File.WriteAllBytes(Path.Combine(dir,filename+".png"),png.EncodeToPNG());
            Debug.Log("R1 rendered "+filename+" "+RenderPipelineManager.currentPipeline.GetType().Name);
        }
        var middle=Vector3.forward*.08f;
        Shot("01_front",new Vector3(1.13f,.56f,2.22f),middle,22);
        Shot("02_side",new Vector3(2.13f,.08f,.19f),middle,26);
        Shot("03_rear",new Vector3(-.65f,.33f,-2.15f),middle,23);
        Shot("04_glass",new Vector3(-.37f,.16f,1.62f),Vector3.forward*.1325f,23);
        var leds=model.GetComponentsInChildren<MeshRenderer>().Where(x=>x.name.StartsWith("Indicator_")).ToArray();
        var mpb=new MaterialPropertyBlock();
        void State(string name,Color color) {
            mpb.SetColor("_EmissiveColor",color);
            foreach(var led in leds) led.SetPropertyBlock(mpb);
            Shot(name,new Vector3(0,0,2.25f),middle,23);
        }
        Shot("05_green",new Vector3(0,0,2.25f),middle,23);
        var glass=model.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="DisplayGlass");
        glass.enabled=false;
        Shot(Path.Combine(Root,"logs/R1/without_glass"),new Vector3(0,0,2.25f),middle,23);
        glass.enabled=true;
        State("06_yellow",new Color(2.4f,1.48f,.008f)); State("07_red",new Color(2.4f,.006f,.005f)); State("08_white",Color.white*3.6f);
        foreach(var led in leds) led.SetPropertyBlock(null);
        mpb.SetColor("_EmissiveColor",new Color(2.4f,.006f,.005f));
        leds.Single(l=>l.name=="Indicator_Top").SetPropertyBlock(mpb);
        Shot(Path.Combine(Root,"logs/R1/only_top_red"),new Vector3(0,0,2.25f),middle,23);
        foreach(var led in leds) led.SetPropertyBlock(null);
        ore.SetActive(true);
        Shot("09_ore",new Vector3(-1.9f,1.32f,2.75f),Vector3.back*.41f,27);
        ore.SetActive(false);
        foreach(var l in lights)l.intensity*=.082f;
        hd.backgroundColorHDR=new Color(.001f,.0015f,.0025f,1);
        Shot("10_dark",new Vector3(-.85f,.42f,2.1f),middle,24);
        cam.targetTexture=null; RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(png); Object.DestroyImmediate(model);
        bank.Dispose(); bank.Dispose();
        Check(!bank.Ready,"failed to dispose");
        bank.Load(path,hash);
        Object.DestroyImmediate(bank.Create(Vector3.zero,Quaternion.identity)); bank.Dispose();
        Debug.Log("R1 VISUAL RUN COMPLETE 10 views + 2 controls, reload + dispose OK");
    }
}




