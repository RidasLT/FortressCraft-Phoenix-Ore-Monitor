using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Lab
{
    public static class Entry
    {
        public static IEnumerator Run(MonoBehaviour host, RenderPipelineAsset drawer, RenderPipelineAsset classic, Material control)
        {
            Debug.Log($"LAB env {Application.unityVersion} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} editor={Application.isEditor} batch={Application.isBatchMode}");
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12) throw new Exception("D3D12 required");
            switch (Studio.Arg("-labTest"))
            {
                case "control": Studio.Use(drawer); var empty=new Studio(256,256); yield return empty.Frames(60); Debug.Log("LAB HDRP only. No plugin, bundle, or monitor."); break;
                case "angle": DeviceTest.Bind(); yield return Later(() => AngleTest.Go(drawer,classic)); Result.Done(); break;
                case "support": DeviceTest.Bind(); yield return Later(() => SupportTest.Go(drawer,control)); Result.Done(); break;
                case "matrix": DeviceTest.Bind(); yield return Later(() => MatrixTest.Go(drawer)); Result.Done(); break;
                case "motion": DeviceTest.Bind(); yield return Later(() => MotionTest.Go(drawer)); Result.Done(); break;
                case "range": DeviceTest.Bind(); yield return Later(()=>RangeTest.Go(drawer,classic)); Result.Done(); break;
                case "field": DeviceTest.Bind(); yield return Later(() => FieldTest.Go(drawer,classic)); Result.Done(); break;
                case "drawer": yield return DrawerTest.Run(drawer, classic, control); break;
                case "audio": Studio.Use(drawer); yield return new Studio(64, 64).Frames(3); DeviceTest.Bind(); yield return Later(() => AudioTest.Go()); Result.Done(); break;
                case "look": DeviceTest.Bind(); yield return Later(() => LookTest.Go(drawer)); break;
                case "calib": DeviceTest.Bind(); yield return Later(() => CalibTest.Go(drawer)); Result.Done(); break;
                case "fade": DeviceTest.Bind(); yield return Later(() => FadeTest.Go(drawer)); Result.Done(); break;
                case "mount": DeviceTest.Bind(); yield return Later(() => MountTest.Go(drawer)); Result.Done(); break;
                case "far": DeviceTest.Bind(); yield return Later(() => FarTest.Go(drawer, classic)); Result.Done(); break;
                case "perf": DeviceTest.Bind(); yield return Later(() => Studio.Arg("-labPart") == null ? PerfTest.Go(drawer, classic) : Studio.Arg("-labPart") == "sound" ? PerfTest.Sounds(drawer) : PerfTest.Running(drawer, classic)); Result.Done(); break;
                case "memory": DeviceTest.Bind(); yield return Later(() => PerfTest.Sounds(drawer)); Result.Done(); break;
                case "leak": DeviceTest.Bind(); yield return Later(() => LeakTest.Go(drawer)); Result.Done(); break;
                case "lamp": DeviceTest.Bind(); yield return Later(() => LampTest.Go(drawer)); Result.Done(); break;
                case "scale": DeviceTest.Bind(); yield return Later(() => ScaleTest.Go(drawer)); Result.Done(); break;
                case "view": DeviceTest.Bind(); yield return Later(() => ViewTest.Go(drawer, classic)); Result.Done(); break;
                case "ladder": DeviceTest.Bind(); yield return Later(() => LadderTest.Go(drawer)); break;
                case "glow": DeviceTest.Bind(); yield return Later(() => GlowTest.Go(drawer, classic)); Result.Done(); break;
                case "scene": DeviceTest.Bind(); yield return Later(() => SceneTest.Go(drawer, classic)); Result.Done(); break;
                case "led": DeviceTest.Bind(); yield return Later(() => LedTest.Go(drawer)); Result.Done(); break;
                case "same": DeviceTest.Bind(); yield return Later(() => SameTest.Go(drawer, classic)); Result.Done(); break;
                case "clock": yield return ClockTest.Go(); break;
                case "icon": DeviceTest.Bind(); yield return Later(() => IconTest.Go(drawer)); break;
                default: throw new ArgumentException("-labTest");
            }
        }
        // The plugin types must only be touched after Bind().
        static IEnumerator Later(Func<IEnumerator> test) => test();
    }

    // Does the exact shipped bundle draw with the game's two pipelines? The control cube uses the player's own HDRP/Lit.
    public static class DrawerTest
    {
        public static IEnumerator Run(RenderPipelineAsset drawer, RenderPipelineAsset classic, Material control)
        {
            string plugin = Studio.Arg("-labPlugin"), bundle = Studio.Arg("-labBundle"), tag = Studio.Arg("-labTag", "x");
            var s = new Studio(1280, 720); s.Sun(new Vector3(1, 1.5f, 2), Color.white, 4f);
            s.Look(new Vector3(.75f, .35f, 3.2f), new Vector3(.75f, 0, 0));
            var type = Assembly.LoadFrom(plugin).GetType("Ridas.OreMonitor.OreMonitorAssets", true);
            string sha; using (var h = System.Security.Cryptography.SHA256.Create()) using (var f = File.OpenRead(bundle)) sha = BitConverter.ToString(h.ComputeHash(f)).Replace("-", "");
            foreach (var pipe in new[] { classic, drawer })
            {
                Studio.Use(pipe); yield return s.Frames(6);
                string mode = pipe == drawer ? "drawerON" : "drawerOFF";
                Debug.Log($"LAB pipeline {pipe.name} active={GraphicsSettings.currentRenderPipeline?.name} residentDrawer={Studio.DrawerActive()} lit={s.Hd.renderingPathCustomFrameSettings.litShaderMode}");
                yield return s.Frames(6); var empty = s.Capture(null);
                var bank = Activator.CreateInstance(type, true);
                type.GetMethod("Load").Invoke(bank, new object[] { bundle, sha });
                var device = (GameObject)type.GetMethod("Create").Invoke(bank, new object[] { Vector3.zero, Quaternion.identity });
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.transform.position = new Vector3(1.5f, 0, .1f); cube.transform.localScale = Vector3.one * .7f;
                cube.GetComponent<Renderer>().sharedMaterial = control;
                yield return s.Frames(30); var shot = s.Capture(tag + "_" + mode);
                int cut = 0; { var p = s.Cam.WorldToScreenPoint(new Vector3(.8f, 0, 0)); cut = Mathf.RoundToInt(p.x); }
                bool flip = s.Cam.WorldToScreenPoint(Vector3.zero).x > cut;
                int devicePixels = flip ? Studio.Changed(empty, shot, s.W, cut, s.W) : Studio.Changed(empty, shot, s.W, 0, cut);
                int controlPixels = flip ? Studio.Changed(empty, shot, s.W, 0, cut) : Studio.Changed(empty, shot, s.W, cut, s.W);
                var parts = device.GetComponentsInChildren<MeshRenderer>();
                Debug.Log($"LAB RESULT {tag} {mode} residentDrawer={Studio.DrawerActive()} device_pixels={devicePixels} control_pixels={controlPixels} renderers={parts.Length} enabled={parts.Count(r => r.enabled)} active={device.activeInHierarchy} gpuDrivenAllowed={parts.Count(Studio.Allowed)} layer={device.layer} bounds={parts[0].bounds}");
                foreach (var m in parts.Select(r => r.sharedMaterial).GroupBy(m => m.shader).Select(g => g.First()))
                    Debug.Log($"LAB SHADER {tag} {m.shader.name} DOTS_INSTANCING_ON in keyword space={m.shader.keywordSpace.FindKeyword("DOTS_INSTANCING_ON").isValid} of {m.shader.keywordSpace.keywordCount}");
                foreach (var r in parts) Studio.Allow(r, false);
                yield return s.Frames(6); var opted = s.Capture(null);
                Debug.Log($"LAB OPTOUT {tag} {mode} device_pixels_without_gpu_driven={(flip ? Studio.Changed(empty, opted, s.W, cut, s.W) : Studio.Changed(empty, opted, s.W, 0, cut))}");
                Object.Destroy(device); Object.Destroy(cube); yield return s.Frames(3);
                ((IDisposable)bank).Dispose(); yield return s.Frames(3);
            }
        }
    }
}
