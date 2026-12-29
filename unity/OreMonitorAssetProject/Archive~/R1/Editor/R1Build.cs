using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object=UnityEngine.Object;

public static class R1Build
{
    public static string Root => Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
    public static string Output => Path.Combine(Root,"build/R1/bundle");
    const string Model="Assets/Models/OreMonitor.fbx", Prefab="Assets/Prefabs/OreMonitor.prefab";
    static string Tex(string n) => "Assets/Textures/"+n+".png";
    public static void Check(bool test,string reason) { if(!test) throw new InvalidDataException(reason); }
    static Texture2D Map(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex(n));
    static void Pipeline()
    {
        const string path="Assets/OreMonitorHD.asset";
        var hd=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(path);
        if (!hd) { hd=ScriptableObject.CreateInstance<HDRenderPipelineAsset>(); AssetDatabase.CreateAsset(hd,path); }
        GraphicsSettings.defaultRenderPipeline=hd;
        QualitySettings.renderPipeline=hd;
        // Use the 17.2.0 HDRP Wizard's own editor-only resource initialization.
        var t=typeof(HDRenderPipeline).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDRenderPipelineGlobalSettings",true);
        var global=t.GetMethod("Ensure",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{true});
        Check(global!=null && QualitySettings.activeColorSpace==ColorSpace.Linear,"HDRP setup");
        AssetDatabase.SaveAssets();
        Debug.Log("R1 pipeline "+GraphicsSettings.currentRenderPipeline+" "+global);
    }
    static Material Make(string slot)
    {
        var shader=Shader.Find("HDRP/Lit");
        Check(shader && shader.isSupported,"HDRP/Lit unavailable");
        var mat=new Material(shader) {name="Mat_OreMonitor_"+slot};
        if(slot=="Armour"){
            mat.SetTexture("_BaseColorMap",Map("OM_BaseColor"));
            mat.SetTexture("_MaskMap",Map("OM_HDRP_Mask"));
            mat.SetTexture("_NormalMap",Map("OM_NormalGL"));
            mat.SetFloat("_NormalScale",1);
            mat.SetFloat("_MetallicRemapMax",1);
            mat.SetFloat("_SmoothnessRemapMax",1);
        } else if(slot=="Glass") {
            mat.SetFloat("_SurfaceType",1);
            mat.SetFloat("_BlendMode",0);
            mat.SetFloat("_TransparentZWrite",0);
            mat.SetFloat("_EnableBlendModePreserveSpecularLighting",0);
            mat.SetColor("_BaseColor",new Color(.12f,.23f,.31f,.055f));
            mat.SetFloat("_Smoothness",.88f);
            mat.renderQueue=3000;
        } else {
            bool display=slot=="Display";
            mat.SetColor("_BaseColor",new Color(.003f,.006f,.01f,1));
            mat.SetFloat("_Smoothness",.24f);
            if(display) mat.SetTexture("_EmissiveColorMap",Map("Panel_Green"));
            mat.SetColor("_EmissiveColor",display? Color.white*1.5f : new Color(.026f,3.6f,.055f,1));
            mat.SetFloat("_EmissiveExposureWeight",0);
        }
        Check(HDMaterial.ValidateMaterial(mat),"Material "+slot);
        string path="Assets/Materials/"+mat.name+".mat";
        var old=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(old){ EditorUtility.CopySerialized(mat,old); Object.DestroyImmediate(mat); mat=old; EditorUtility.SetDirty(old); }
        else AssetDatabase.CreateAsset(mat,path);
        Debug.Log("R1 "+slot+" "+mat.shader.name+" queue "+mat.renderQueue+" "+string.Join(" ",mat.shaderKeywords));
        return mat;
    }
    public static void Prepare()
    {
        Pipeline();
        var imp=(ModelImporter)AssetImporter.GetAtPath(Model);
        imp.globalScale=1; imp.useFileScale=true;
        imp.importNormals=ModelImporterNormals.Import;
        imp.importTangents=ModelImporterTangents.CalculateMikk;
        imp.materialImportMode=ModelImporterMaterialImportMode.None;
        imp.importAnimation=false;
        imp.isReadable=false;
        imp.SaveAndReimport();
        foreach(var name in new[]{"OM_BaseColor","OM_NormalGL","OM_HDRP_Mask","OM_Metallic","OM_Roughness","Panel_Green"}){
            var t=(TextureImporter)AssetImporter.GetAtPath(Tex(name));
            t.textureType=name=="OM_NormalGL"? TextureImporterType.NormalMap:TextureImporterType.Default;
            t.sRGBTexture=name=="OM_BaseColor" || name=="Panel_Green";
            t.convertToNormalmap=false; t.flipGreenChannel=false;
            t.alphaSource=TextureImporterAlphaSource.FromInput; t.alphaIsTransparency=false;
            t.npotScale=TextureImporterNPOTScale.None;
            t.mipmapEnabled=true; t.maxTextureSize=name=="Panel_Green"?4096:2048;
            t.textureCompression=TextureImporterCompression.Uncompressed;
            t.wrapMode=name=="Panel_Green"?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            t.isReadable=false; t.SaveAndReimport();
            Debug.Log("R1 import "+name+" "+Map(name).format+" "+Map(name).width+" sRGB="+t.sRGBTexture+" flipG="+t.flipGreenChannel);
        }
        var root=new GameObject("OreMonitor");
        var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model),root.transform,false);
        model.name="OreMonitor_Model";
        var parts=model.GetComponentsInChildren<MeshRenderer>(true);
        Vector3 center(string id)=>parts.Single(x=>x.name==id).bounds.center;
        var screen=center("DisplaySurface").normalized;
        var up=(center("Indicator_Top")-center("Indicator_Bottom")).normalized;
        Debug.Log("R1 FBX "+screen.ToString("F5")+" up "+up);
        model.transform.rotation=Quaternion.Inverse(Quaternion.LookRotation(screen,up))*model.transform.rotation;
        var mats=new Dictionary<string,Material>();
        var bounds=new Bounds();
        foreach(var r in parts){
            string slot=r.name=="DisplaySurface"?"Display":r.name=="DisplayGlass"?"Glass":r.name.StartsWith("Indicator_")?r.name.Replace("Indicator_","LED_"):"Armour";
            if(!mats.ContainsKey(slot))mats[slot]=Make(slot);
            r.sharedMaterials=new[]{mats[slot]};
            if(slot!="Armour") r.shadowCastingMode=ShadowCastingMode.Off;
            bounds.Encapsulate(r.bounds);
            Debug.Log("R1 part "+r.name+" "+r.bounds.center.ToString("F6")+" "+r.bounds.size.ToString("F6"));
        }
        Debug.Log("R1 geometry size "+bounds.size.ToString("F6")+" pivot min "+bounds.min.ToString("F6"));
        Check((bounds.size-new Vector3(.98f,.756f,.162f)).magnitude<.0002f && Mathf.Abs(bounds.min.z)<.0001f && center("DisplaySurface").z>.132f && center("Indicator_Top").y>0,"FBX axes or units");
        Check(mats.Count==7 && parts.Length==13,"Bad FBX hierarchy");
        Check(PrefabUtility.SaveAsPrefabAsset(root,Prefab),"Save prefab");
        Object.DestroyImmediate(root); AssetDatabase.SaveAssets();
    }
    public static void Build()
    {
        Prepare();
        Directory.CreateDirectory(Output);
        var build=new AssetBundleBuild{assetBundleName="oremonitor_assets",assetNames=new[]{Prefab,Tex("OM_Metallic"),Tex("OM_Roughness")}};
        var manifest=BuildPipeline.BuildAssetBundles(Output,new[]{build},BuildAssetBundleOptions.ChunkBasedCompression|BuildAssetBundleOptions.StrictMode|BuildAssetBundleOptions.ForceRebuildAssetBundle,BuildTarget.StandaloneWindows64);
        Check(manifest && manifest.GetAllDependencies(build.assetBundleName).Length==0,"Bundle dependencies");
        Debug.Log("R1 BUILT "+new FileInfo(Path.Combine(Output,build.assetBundleName)).Length+" bytes, external bundles=0");
    }
}
