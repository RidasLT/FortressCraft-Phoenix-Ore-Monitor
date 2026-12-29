using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
public static class R1Preflight {
 public static void Run() {
   Debug.Log("R1 GPU "+SystemInfo.graphicsDeviceType+" "+SystemInfo.graphicsDeviceName);
   if(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12) throw new Exception("Require D3D12");
   PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
   PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Direct3D11});
   var root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
   foreach (var f in Directory.GetFiles(root+"/releases/testing","oremonitor_assets",SearchOption.AllDirectories)) {
      var b=AssetBundle.LoadFromFile(f);
      Debug.Log("R1 Old "+f+" "+string.Join(",",b.GetAllAssetNames()));
      var ob=UnityEngine.Object.Instantiate(b.LoadAsset<GameObject>("assets/prefabs/oremonitor.prefab"));
      foreach(var r in ob.GetComponentsInChildren<MeshRenderer>()){
        var m=r.sharedMaterial;
        Debug.Log("R1 "+r.name+" "+r.bounds+" "+r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3+" "+m.name+" "+m.shader.name+" "+string.Join(",",m.GetTexturePropertyNames().Where(n=>m.GetTexture(n)!=null).Select(n=>n+"="+m.GetTexture(n).name+" "+m.GetTexture(n).width)));
      }
      UnityEngine.Object.DestroyImmediate(ob); b.Unload(true);
   }
 }
}
