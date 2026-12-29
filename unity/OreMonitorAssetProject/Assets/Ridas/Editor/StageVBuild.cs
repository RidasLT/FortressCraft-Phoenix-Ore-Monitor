using UnityEditor;
using UnityEngine;
using System;
using System.IO;

// Compile only the display material (including its instanced variants), the unchanged glyph transition pass and the two
// owner-approved Stage V LCD icons (D3 ring, G1 drill sheet). The owner-tested model/audio bundle stays byte-identical.
// -stageOut <folder under build/V> selects the output folder (default build/V/approved, the clock and telemetry build).
public static class StageVBuild
{
    const string Ring="Assets/Ridas/LCD/D3_Ring_Transparent.png", Drill="Assets/Ridas/LCD/G1_Drill_2D_SpriteSheet.png";
    const string PanelSource="Assets/Ridas/Materials/Mat_OreMonitor_Display.mat";
    const string PanelLcd="Assets/Ridas/LCD/Mat_OreMonitor_Display_LCD.mat", Placeholder="Assets/Ridas/LCD/LCD_EmissionPlaceholder.asset";

    // The owner's display material names RF_Panel_Active (imported 2048 x 1024, 10.7 MB of GPU memory) as its emission map. Every screen
    // replaces that map with its own readout at run time, so the picture never shows. The LCD bundle carries a derived copy instead:
    // the same shader, keywords, passes and values, only a 4 x 4 black placeholder as the map. The owner's material stays unchanged.
    static Material LcdPanel()
    {
        var source=AssetDatabase.LoadAssetAtPath<Material>(PanelSource);
        if(!source) throw new InvalidDataException("Missing "+PanelSource);
        var black=AssetDatabase.LoadAssetAtPath<Texture2D>(Placeholder);
        if(!black)
        {
            black=new Texture2D(4,4,TextureFormat.RGBA32,false,false){name="LCD_EmissionPlaceholder"};
            black.SetPixels32(new Color32[16]);
            black.Apply(false,false);
            AssetDatabase.CreateAsset(black,Placeholder);
        }
        AssetDatabase.DeleteAsset(PanelLcd);
        var copy=new Material(source){name="Mat_OreMonitor_Display_LCD"};
        copy.SetTexture("_EmissiveColorMap",black);
        AssetDatabase.CreateAsset(copy,PanelLcd);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(PanelLcd,ImportAssetOptions.ForceUpdate);
        copy=AssetDatabase.LoadAssetAtPath<Material>(PanelLcd);
        var shader=source.shader;
        string Keys(Material m) { var k=m.shaderKeywords; Array.Sort(k); return string.Join(" ",k); }
        bool same=copy.shader==shader && Keys(copy)==Keys(source) && copy.renderQueue==source.renderQueue &&
            copy.enableInstancing==source.enableInstancing && copy.doubleSidedGI==source.doubleSidedGI && copy.globalIlluminationFlags==source.globalIlluminationFlags;
        foreach(var pass in new[]{"TransparentDepthPrepass","TransparentDepthPostpass","TransparentBackface","RayTracingPrepass","MOTIONVECTORS","Forward","GBuffer","DepthOnly","ShadowCaster"})
            same&=copy.GetShaderPassEnabled(pass)==source.GetShaderPassEnabled(pass);
        for(int i=0;i<shader.GetPropertyCount();i++)
        {
            string name=shader.GetPropertyName(i);
            switch(shader.GetPropertyType(i))
            {
                case UnityEngine.Rendering.ShaderPropertyType.Color: same&=copy.GetColor(name)==source.GetColor(name); break;
                case UnityEngine.Rendering.ShaderPropertyType.Vector: same&=copy.GetVector(name)==source.GetVector(name); break;
                case UnityEngine.Rendering.ShaderPropertyType.Float:
                case UnityEngine.Rendering.ShaderPropertyType.Range: same&=copy.GetFloat(name)==source.GetFloat(name); break;
                case UnityEngine.Rendering.ShaderPropertyType.Int: same&=copy.GetInteger(name)==source.GetInteger(name); break;
                case UnityEngine.Rendering.ShaderPropertyType.Texture:
                    same&=name=="_EmissiveColorMap" ? copy.GetTexture(name)==black : copy.GetTexture(name)==source.GetTexture(name); break;
            }
        }
        if(!same) throw new InvalidDataException("Derived LCD panel material differs from "+PanelSource);
        Debug.Log($"LAB panel {PanelLcd}: shader {shader.name}, keywords [{Keys(copy)}], queue {copy.renderQueue}, emission map {black.width}x{black.height} placeholder instead of {source.GetTexture("_EmissiveColorMap")?.name}");
        return copy;
    }

    static string Arg(string name, string fallback)
    {
        var a=Environment.GetCommandLineArgs();
        for(int i=0;i<a.Length-1;i++) if(a[i]==name) return a[i+1];
        return fallback;
    }

    // Exact pixels: no compression, no resize, sRGB, mipmaps for the distance blur, clamped so frames and the ring never wrap.
    static Texture2D Icon(string path)
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(importer==null) throw new InvalidDataException("Missing "+path);
        importer.textureType=TextureImporterType.Default;
        importer.textureShape=TextureImporterShape.Texture2D;
        importer.sRGBTexture=true;
        importer.alphaSource=TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency=true;
        importer.mipmapEnabled=true;
        importer.mipmapFilter=TextureImporterMipFilter.BoxFilter;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.isReadable=false;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.filterMode=FilterMode.Trilinear;
        importer.anisoLevel=8;
        importer.maxTextureSize=1024;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        var platform=importer.GetPlatformTextureSettings("Standalone");
        platform.overridden=true; platform.format=TextureImporterFormat.RGBA32; platform.maxTextureSize=1024;
        platform.textureCompression=TextureImporterCompression.Uncompressed;
        importer.SetPlatformTextureSettings(platform);
        importer.SaveAndReimport();
        var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!t || t.format!=TextureFormat.RGBA32 || t.mipmapCount<2) throw new InvalidDataException("Unexpected import of "+path+" "+(t?t.format+" mips "+t.mipmapCount:"null"));
        Debug.Log($"LAB icon {path} {t.width}x{t.height} {t.format} mips {t.mipmapCount} sRGB {importer.sRGBTexture}");
        return t;
    }

    public static void Build()
    {
        var dest=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../build/V/"+Arg("-stageOut","approved")));
        Directory.CreateDirectory(dest);
        const string fade="Assets/Ridas/Shaders/ReadoutFade.shader";
        const string panel=PanelLcd;
        Icon(Ring); Icon(Drill); LcdPanel();
        var item=new AssetBundleBuild{assetBundleName="oremonitor_fade",assetNames=new[]{fade,panel,Ring,Drill},
            addressableNames=new[]{"ReadoutFade","PanelV","D3Ring","G1Drill"}};
        var m=BuildPipeline.BuildAssetBundles(dest,new[]{item},BuildAssetBundleOptions.StrictMode |
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.ForceRebuildAssetBundle,BuildTarget.StandaloneWindows64);
        var shader=AssetDatabase.LoadAssetAtPath<Material>(panel).shader;
        if(!m || m.GetAllDependencies(item.assetBundleName).Length!=0 || ShaderUtil.ShaderHasError(shader) ||
            ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(fade)))
            throw new InvalidDataException("LCD shader failed");
        foreach(var message in ShaderUtil.GetShaderMessages(shader))
            Debug.Log($"LAB shader message {message.severity} {message.message} line {message.line}");
        Debug.Log("LAB bundle textures "+string.Join(", ",AssetDatabase.GetDependencies(new[]{fade,panel,Ring,Drill},true)));
        Debug.Log("LAB panel, readout, D3 ring and G1 drill compiled "+dest);
    }
}
