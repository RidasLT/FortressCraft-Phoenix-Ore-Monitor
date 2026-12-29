using UnityEditor;
using UnityEngine;
using System.IO;

public static class ReadoutBuild
{
    public static void Build()
    {
        var dest=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../build/IVR1/transition"));
        Directory.CreateDirectory(dest);
        const string source="Assets/Ridas/Shaders/ReadoutFade.shader";
        var item=new AssetBundleBuild{assetBundleName="oremonitor_fade",assetNames=new[]{source},addressableNames=new[]{"ReadoutFade"}};
        var m=BuildPipeline.BuildAssetBundles(dest,new[]{item},BuildAssetBundleOptions.StrictMode|BuildAssetBundleOptions.ChunkBasedCompression,BuildTarget.StandaloneWindows64);
        if(!m || m.GetAllDependencies(item.assetBundleName).Length!=0 || ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(source)))
            throw new InvalidDataException("Readout shader failed");
        Debug.Log("IVR1 blit shader compiled "+dest);
    }
}
