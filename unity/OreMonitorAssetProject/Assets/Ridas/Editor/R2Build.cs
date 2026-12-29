using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

// Stage III.R2 runtime bundle. Works only on derived copies under Assets/Ridas, never on the owner's originals.
public static class R2Build
{
    const string Home = "Assets/Ridas/", Model = Home + "Models/OreMonitor.fbx", Prefab = Home + "OreMonitor.prefab";
    const float Tolerance = 5e-5f; // metres, FBX import against the Substance Painter mesh
    static readonly string[] States = { "Active", "Paused", "LowResource", "Depleted" };
    static readonly string[] Leds = { "Bottom", "Left", "Right", "Top" };
    static readonly string[] Armour = { "RearMount", "MainHousing", "FrontFrame", "OrangeTrim", "Fasteners", "LampBezels", "VentilationDetails" };
    static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../build/R2/bundle"));

    static void Check(bool ok, string reason) { if (!ok) throw new InvalidDataException("R2 " + reason); }
    static T Asset<T>(string path) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(Home + path); Check(a, "missing " + path); return a; }
    static Texture2D Map(string name) => Asset<Texture2D>("Textures/RF_" + name + ".png");

    public static void Build()
    {
        var t = DateTime.Now;
        Pipeline(); Import(); MakePrefab(); Bundle();
        Debug.Log($"R2 BUILD OK in {(DateTime.Now - t).TotalSeconds:F0} s");
    }

    // ROOT CAUSE FIX (R2.1). The game draws with HDRP's GPU Resident Drawer. A bundle carries its own HDRP/Lit, so its
    // DOTS_INSTANCING_ON variants must be kept here. With the Unity default they are stripped and nothing is drawn.
    static void Pipeline()
    {
        var classic = Asset<HDRenderPipelineAsset>("Pipeline/GameHD_Classic.asset"); var drawer = Asset<HDRenderPipelineAsset>("Pipeline/GameHD_Drawer.asset");
        GraphicsSettings.defaultRenderPipeline = classic;
        int level = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = drawer; }
        QualitySettings.SetQualityLevel(level, false);
        var g = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
        g.FindProperty("m_BrgStripping").intValue = (int)BatchRendererGroupStrippingMode.KeepAll;
        g.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        Check(EditorGraphicsSettings.batchRendererGroupShaderStrippingMode == BatchRendererGroupStrippingMode.KeepAll, "GPU Resident Drawer variants are not kept");
        Check(QualitySettings.activeColorSpace == ColorSpace.Linear, "linear colour space");
        Check(PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64).Contains(GraphicsDeviceType.Direct3D12), "Direct3D12 shaders");
        Debug.Log($"R2 pipeline default={classic.name} quality={drawer.name} brg={EditorGraphicsSettings.batchRendererGroupShaderStrippingMode}");
    }

    static void Import()
    {
        var m = (ModelImporter)AssetImporter.GetAtPath(Model);
        m.globalScale = 1; m.useFileScale = true; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None;
        m.materialImportMode = ModelImporterMaterialImportMode.None; m.importAnimation = false; m.isReadable = true; m.SaveAndReimport();
        foreach (var file in Directory.GetFiles(Home + "Textures", "*.png"))
        {
            string path = file.Replace('\\', '/'), name = Path.GetFileNameWithoutExtension(path);
            bool normal = name.EndsWith("_Normal"), panel = name.StartsWith("RF_Panel"), linear = normal || name.EndsWith("_MaskMap");
            var t = (TextureImporter)AssetImporter.GetAtPath(path);
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (!normal) t.sRGBTexture = !linear;
            t.convertToNormalmap = false; t.flipGreenChannel = false; // measured: the exported maps are already +Y (OpenGL)
            t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false;
            t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = true; t.isReadable = false;
            t.filterMode = FilterMode.Trilinear; t.anisoLevel = panel ? 16 : 8; t.wrapMode = panel ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.ignoreMipmapLimit = panel; // a low texture quality setting must not blur the readout
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Standalone", overridden = true, maxTextureSize = 4096, compressionQuality = 100,
                textureCompression = TextureImporterCompression.CompressedHQ, format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7
            });
            t.SaveAndReimport();
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Check(a.format == (normal ? TextureFormat.BC5 : TextureFormat.BC7) && a.width == (panel ? 4096 : 2048) && a.height == 2048, $"texture {name} is {a.width}x{a.height} {a.format}");
            Debug.Log($"R2 texture {name} {a.width}x{a.height} {a.format} mips={a.mipmapCount} sRGB={!linear}");
        }
        foreach (var s in States)
        {
            var c = (AudioImporter)AssetImporter.GetAtPath(Home + "Audio/RF_" + s + ".wav");
            c.forceToMono = false; c.loadInBackground = false; c.ambisonic = false;
            var d = c.defaultSampleSettings; d.loadType = AudioClipLoadType.DecompressOnLoad; d.compressionFormat = AudioCompressionFormat.PCM;
            d.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; d.preloadAudioData = true; c.defaultSampleSettings = d; c.SaveAndReimport();
            var a = Asset<AudioClip>("Audio/RF_" + s + ".wav");
            Check(a.channels == 1 && a.frequency == 48000, "mono clip " + s);
            Debug.Log($"R2 audio {s} {a.length:F3} s mono {a.frequency} Hz");
        }
    }

    // The owner painted on Substance Painter's own UV layout, which differs from the FBX. Positions identify each triangle.
    static Dictionary<string, (Vector3[] p, Vector2[] uv)> PainterUv()
    {
        var parts = new Dictionary<string, (Vector3[], Vector2[])>();
        using var r = new BinaryReader(File.OpenRead(Home + "Data/PainterUV.bytes"));
        Check(Encoding.ASCII.GetString(r.ReadBytes(4)) == "RFUV", "PainterUV header");
        for (int n = r.ReadInt32(); n > 0; n--)
        {
            string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); int count = r.ReadInt32() * 3;
            var p = new Vector3[count]; var uv = new Vector2[count];
            for (int i = 0; i < count; i++) { float x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(); p[i] = new Vector3(-x, y, z); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
            parts.Add(name, (p, uv));
        }
        return parts;
    }

    // Corner UVs for an imported triangle list. Mirroring x reverses the winding, so only odd corner orders can match.
    static Vector2[] Match(string part, Vector3[] at, (Vector3[] p, Vector2[] uv) src, ref float worst)
    {
        Check(src.p.Length == at.Length, part + " triangle count");
        const float cell = 2e-4f; var grid = new Dictionary<Vector3Int, List<int>>();
        Vector3Int Key(Vector3 a, Vector3 b, Vector3 c) => Vector3Int.RoundToInt((a + b + c) / 3 / cell);
        for (int i = 0; i < src.p.Length; i += 3)
        {
            var k = Key(src.p[i], src.p[i + 1], src.p[i + 2]);
            if (!grid.TryGetValue(k, out var list)) grid[k] = list = new List<int>();
            list.Add(i);
        }
        var uv = new Vector2[at.Length]; var used = new bool[at.Length]; var orders = new[] { new[] { 0, 2, 1 }, new[] { 2, 1, 0 }, new[] { 1, 0, 2 } };
        for (int i = 0; i < at.Length; i += 3)
        {
            var k = Key(at[i], at[i + 1], at[i + 2]); float best = float.MaxValue; int tri = -1; int[] order = null;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                if (grid.TryGetValue(k + new Vector3Int(x, y, z), out var list))
                    foreach (int j in list)
                    {
                        if (used[j]) continue;
                        foreach (var o in orders)
                        {
                            float e = Mathf.Max((at[i] - src.p[j + o[0]]).magnitude, (at[i + 1] - src.p[j + o[1]]).magnitude, (at[i + 2] - src.p[j + o[2]]).magnitude);
                            if (e < best) { best = e; tri = j; order = o; }
                        }
                    }
            Check(tri >= 0 && best <= Tolerance, $"{part} triangle {i / 3} has no counterpart in the Painter mesh ({best})");
            used[tri] = true; worst = Mathf.Max(worst, best);
            for (int c = 0; c < 3; c++) uv[i + c] = src.uv[tri + order[c]];
        }
        return uv;
    }

    static Mesh Merge(string name, Transform root, Dictionary<string, MeshRenderer> model, string[][] submeshes, Dictionary<string, (Vector3[] p, Vector2[] uv)> painter, ref float worst)
    {
        var weld = new Dictionary<(Vector3, Vector3, Vector2), int>(); var pos = new List<Vector3>(); var nor = new List<Vector3>(); var uvs = new List<Vector2>();
        var lists = new List<int[]>();
        foreach (var group in submeshes)
        {
            var idx = new List<int>();
            foreach (var part in group)
            {
                var r = model[part]; var mesh = r.GetComponent<MeshFilter>().sharedMesh; var m = root.worldToLocalMatrix * r.transform.localToWorldMatrix; var nm = m.inverse.transpose;
                Check(m.determinant > 0 && mesh.subMeshCount == 1, part + " mirrored or split");
                var tri = mesh.triangles; var v = mesh.vertices; var n = mesh.normals; var own = mesh.uv;
                var at = tri.Select(i => m.MultiplyPoint3x4(v[i])).ToArray();
                var uv = painter == null ? tri.Select(i => own[i]).ToArray() : Match(part, at, painter[part], ref worst);
                for (int i = 0; i < tri.Length; i++)
                {
                    var key = (at[i], nm.MultiplyVector(n[tri[i]]).normalized, uv[i]);
                    if (!weld.TryGetValue(key, out int id)) { weld[key] = id = pos.Count; pos.Add(key.Item1); nor.Add(key.Item2); uvs.Add(key.Item3); }
                    idx.Add(id);
                }
            }
            lists.Add(idx.ToArray());
        }
        var made = new Mesh { name = "OreMonitor_" + name, indexFormat = pos.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        made.SetVertices(pos); made.SetNormals(nor); made.SetUVs(0, uvs); made.subMeshCount = lists.Count;
        for (int i = 0; i < lists.Count; i++) made.SetTriangles(lists[i], i);
        made.RecalculateBounds(); made.RecalculateTangents(); MeshUtility.SetMeshCompression(made, ModelImporterMeshCompression.Off); MeshUtility.Optimize(made);
        Debug.Log($"R2 mesh {name} vertices={made.vertexCount} triangles={lists.Sum(l => l.Length) / 3} submeshes={made.subMeshCount} {made.indexFormat} bounds={made.bounds.center:F4}/{made.bounds.size:F4}");
        made = Save(made, "Meshes/" + made.name + ".asset");
        var so = new SerializedObject(made); so.FindProperty("m_IsReadable").boolValue = false; so.ApplyModifiedPropertiesWithoutUndo();
        return made;
    }

    static T Save<T>(T made, string path) where T : Object
    {
        var old = AssetDatabase.LoadAssetAtPath<T>(Home + path);
        if (!old) { AssetDatabase.CreateAsset(made, Home + path); return made; }
        EditorUtility.CopySerialized(made, old); Object.DestroyImmediate(made); EditorUtility.SetDirty(old); return old;
    }

    // Seven independent sets, as painted. A flat exported map is one colour, so it becomes the same material constant.
    static Material Make(string slot, Action<Material> set, string shader = "HDRP/Lit")
    {
        var lit = Shader.Find("HDRP/Lit"); Check(lit && lit.isSupported, "HDRP/Lit");
        var m = new Material(lit) { name = "Mat_OreMonitor_" + slot };
        m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMax", 1); set(m);
        Check(HDMaterial.ValidateMaterial(m), "material " + slot);
        if (shader != "HDRP/Lit")
        {
            // Same surface and keywords on the display shader. HDRP's validator only knows its own shaders.
            var own = Shader.Find(shader); Check(own && own.isSupported && !ShaderUtil.ShaderHasError(own), shader);
            var d = new Material(own) { name = m.name }; d.CopyPropertiesFromMaterial(m); d.renderQueue = m.renderQueue;
            foreach (var tag in new[] { "MOTIONVECTORS", "TransparentDepthPrepass", "TransparentDepthPostpass", "TransparentBackface", "DistortionVectors" }) d.SetShaderPassEnabled(tag, m.GetShaderPassEnabled(tag));
            d.SetTexture("_EmissiveColorMap", Map("Panel_Active")); // after validation: the stock emission and its keyword stay off
            Object.DestroyImmediate(m); m = d;
        }
        Debug.Log($"R2 material {m.name} {m.shader.name} queue={m.renderQueue} keywords={string.Join(" ", m.shaderKeywords)}");
        return Save(m, "Materials/" + m.name + ".mat");
    }
    // For the light-emitting surfaces behind glass and lenses: the exported colour, but fully matte and with almost no reflection of its own. The export
    // (metallic 0, smoothness 0.75-0.8) mirrors the game's headlamp as a white patch over the readout and bleaches the LED colour. See LampTest.
    static void Matte(Material m, Color32 colour) { m.SetColor("_BaseColor", colour); m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", 0); }

    static void MakePrefab()
    {
        var root = new GameObject("OreMonitor");
        try
        {
            var source = Object.Instantiate(Asset<GameObject>("Models/OreMonitor.fbx"), root.transform, false);
            var model = source.GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r => r.name);
            Check(model.Count == 13, "FBX parts");
            // Pivot on the mounting plane, +Z out of the screen, +Y towards the top indicator.
            Vector3 Centre(string id) => model[id].bounds.center;
            source.transform.rotation = Quaternion.Inverse(Quaternion.LookRotation(Centre("DisplaySurface").normalized, (Centre("Indicator_Top") - Centre("Indicator_Bottom")).normalized)) * source.transform.rotation;

            var painter = PainterUv(); float worst = 0;
            var meshes = new[]
            {
                Merge("Body", root.transform, model, new[] { Armour }, painter, ref worst),
                Merge("Glass", root.transform, model, new[] { new[] { "DisplayGlass" } }, painter, ref worst),
                Merge("Display", root.transform, model, new[] { new[] { "DisplaySurface" } }, null, ref worst), // dynamic UV0, 0 to 1
                Merge("LED", root.transform, model, Leds.Select(l => new[] { "Indicator_" + l }).ToArray(), painter, ref worst)
            };
            Debug.Log($"R2 uv largest position difference FBX/Painter {worst * 1000:F4} mm");
            Object.DestroyImmediate(source);

            var glow = new Color32(57, 255, 20, 255);
            var looks = new[]
            {
                new[] { Make("Armour", m => {
                    m.SetTexture("_BaseColorMap", Map("Armour_BaseMap")); m.SetTexture("_MaskMap", Map("Armour_MaskMap")); m.SetTexture("_NormalMap", Map("Armour_Normal"));
                    m.SetFloat("_NormalScale", 1); m.SetFloat("_AORemapMin", .25f); // the owner's viewport used ao_intensity 0.75
                }) },
                new[] { Make("Glass", m => {
                    m.SetTexture("_BaseColorMap", Map("Glass_BaseMap")); m.SetTexture("_MaskMap", Map("Glass_MaskMap")); // alpha = the owner's opacity and scratches
                    m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0); m.SetFloat("_TransparentZWrite", 0); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 0); // reflections follow the opacity, as in Substance Painter
                }) },
                new[] { Make("Display", m => { Matte(m, new Color32(8, 12, 16, 255)); m.SetColor("_EmissiveColor", Color.black); }, "Ridas/OreMonitor Display") },
                Leds.Select(l => Make("LED_" + l, m => { Matte(m, glow); m.SetColor("_EmissiveColor", ((Color)glow).linear * 3); m.SetFloat("_EmissiveExposureWeight", 0); })).ToArray()
            };
            string[] names = { "Body", "Glass", "Display", "LED" }; var bounds = new Bounds(); long triangles = 0; var renderers = new List<Renderer>();
            for (int i = 0; i < names.Length; i++)
            {
                var go = new GameObject(names[i]); go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[i]; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = looks[i]; renderers.Add(r);
                r.shadowCastingMode = i == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                Check(looks[i].Length == meshes[i].subMeshCount, names[i] + " material slots");
                bounds.Encapsulate(meshes[i].bounds); for (int s = 0; s < meshes[i].subMeshCount; s++) triangles += meshes[i].GetIndexCount(s) / 3;
            }
            // The game culls any renderer under 1 % of the screen height unless a LODGroup owns it. That would hide the whole monitor beyond about 58 m at 80 degrees.
            var lod = root.AddComponent<LODGroup>(); lod.fadeMode = LODFadeMode.None; lod.SetLODs(new[] { new LOD(.003f, renderers.ToArray()) }); lod.RecalculateBounds();
            Check(triangles == 23398, "triangles " + triangles);
            Check((bounds.size - new Vector3(.98f, .756f, .162f)).magnitude < 2e-4f && Mathf.Abs(bounds.min.z) < 1e-4f, "size or pivot " + bounds);
            Check(meshes[2].bounds.center.z > .132f && meshes[3].GetSubMesh(3).bounds.center.y > .3f && meshes[3].GetSubMesh(0).bounds.center.y < -.3f, "orientation");
            Check(looks.SelectMany(l => l).Distinct().Count() == 7, "seven material sets");
            Check(PrefabUtility.SaveAsPrefabAsset(root, Prefab), "prefab"); AssetDatabase.SaveAssets();
            Debug.Log($"R2 prefab renderers={renderers.Count} materials=7 triangles={triangles} bounds={bounds.center:F4}/{bounds.size:F4}");
        }
        finally { Object.DestroyImmediate(root); }
    }

    public static void BuildIVR2()
    {
        // Use the already approved prefab, texture imports, audio clips and material settings.
        Pipeline();
        Bundle("IVR2");
    }
    // Same approved geometry, textures, icons and sounds. New are the light distribution of the LED strips and the fade of the display.
    public static void BuildIVR3()
    {
        var t = DateTime.Now;
        Pipeline(); Lenses(); Passive(); Bundle("IVR3");
        Debug.Log($"R2 BUILD OK in {(DateTime.Now - t).TotalSeconds:F0} s");
    }

    // A strip has a front lens (22 mm high) and a thin one on the outer edge of the housing (13 mm). One flat emission that can be seen from afar burns
    // out to a pale colour over the whole width. As behind a real diffuser, all of it leaves on the centre line and a fifth on the rim, where the colour stays pure.
    const float Rim = .2f, LensPower = 4;
    static void Lenses()
    {
        const string map = Home + "Lens/RF_LED_Glow.png"; const int W = 512, H = 256; const float Width = .23f, Height = .115f; // metres covered by the map
        var old = Asset<Mesh>("Meshes/OreMonitor_LED.asset"); var made = Object.Instantiate(old); Readable(made, true);
        made.name = "OreMonitor_LED_Lens"; var p = made.vertices; var uv = new Vector2[p.Length]; var size = new Vector2[4]; var parts = new List<(int kind, int along, int across, Vector3 centre, int[] points)>();
        for (int s = 0; s < Leds.Length; s++) foreach (bool front in new[] { true, false })
        {
            int along = Leds[s] == "Bottom" || Leds[s] == "Top" ? 0 : 1, across = front ? 1 - along : 2, kind = (front ? 0 : 2) + along;
            var points = made.GetTriangles(s).Distinct().Where(i => p[i].z > .14f == front).ToArray(); var b = new Bounds(p[points[0]], Vector3.zero); foreach (int i in points) b.Encapsulate(p[i]);
            var full = new Vector2(b.size[along], b.size[across]); Check(size[kind] == Vector2.zero || (size[kind] - full).magnitude < 1e-4f, "lens size " + Leds[s]);
            size[kind] = full; parts.Add((kind, along, across, b.center, points));
        }
        // The four outlines above each other in one map, at the same scale
        float gap = (Height - size.Sum(v => v.y)) / 5, top = 0; var row = new float[4]; for (int k = 0; k < 4; k++) { row[k] = top + gap + size[k].y / 2; top += gap + size[k].y; }
        Check(gap > .004f && size.Max(v => v.x) < Width - .004f, "lens map layout");
        foreach (var part in parts) foreach (int i in part.points)
            uv[i] = new Vector2(.5f + (p[i][part.along] - part.centre[part.along]) / Width, (row[part.kind] + p[i][part.across] - part.centre[part.across]) / Height);
        made.SetUVs(1, uv);
        Check(made.vertices.SequenceEqual(p) && made.bounds == old.bounds && made.vertexCount == old.vertexCount, "LED geometry changed");
        var source = Object.Instantiate(old); Readable(source, true);
        Check(source.vertices.SequenceEqual(p) && source.normals.SequenceEqual(made.normals) && source.tangents.SequenceEqual(made.tangents) && source.uv.SequenceEqual(made.uv) &&
            Enumerable.Range(0, 4).All(s => source.GetTriangles(s).SequenceEqual(made.GetTriangles(s))), "the owner's LED mesh and UV must stay"); Object.DestroyImmediate(source);

        // 0 on the centre line of a lens, 1 on its outline
        float Off(int k, float x, float y) { float h = size[k].y / 2; return new Vector2(Mathf.Max(Mathf.Abs(x) - (size[k].x / 2 - h), 0), y - row[k]).magnitude / h; }
        float Glow(float d) => Rim + (1 - Rim) * Mathf.Pow(Mathf.Cos(Mathf.PI / 2 * Mathf.Clamp01(d)), LensPower);
        var value = new float[W * H]; var sum = new double[4]; var count = new int[4];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            float mx = ((x + .5f) / W - .5f) * Width, my = (y + .5f) / H * Height; int k = Enumerable.Range(0, 4).OrderBy(n => Off(n, mx, my) * size[n].y).First(); float d = Off(k, mx, my);
            value[y * W + x] = (d - 1) * size[k].y / 2 < 3 * Width / W ? Glow(d) : -1; if (d <= 1) { sum[k] += Glow(d); count[k]++; }
        }
        float mean = (float)(sum[0] / count[0]); // between the lenses, so distant mip levels keep the brightness
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false, true); t.SetPixels(value.Select(v => { if (v < 0) v = mean; return new Color(v, v, v, 1); }).ToArray());
        Directory.CreateDirectory(Path.GetDirectoryName(map)); File.WriteAllBytes(map, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(map, ImportAssetOptions.ForceSynchronousImport);
        var import = (TextureImporter)AssetImporter.GetAtPath(map); import.textureType = TextureImporterType.Default; import.sRGBTexture = false; import.mipmapEnabled = true; import.isReadable = false; import.npotScale = TextureImporterNPOTScale.None;
        import.alphaSource = TextureImporterAlphaSource.None; import.filterMode = FilterMode.Trilinear; import.anisoLevel = 8; import.wrapMode = TextureWrapMode.Clamp;
        import.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 1024, compressionQuality = 100, textureCompression = TextureImporterCompression.CompressedHQ, format = TextureImporterFormat.BC7 });
        import.SaveAndReimport(); var glow = Asset<Texture2D>("Lens/RF_LED_Glow.png"); Check(glow.width == W && glow.height == H && glow.format == TextureFormat.BC7, "lens map import");

        Readable(made, false); MeshUtility.SetMeshCompression(made, ModelImporterMeshCompression.Off); made = Save(made, "Meshes/OreMonitor_LED_Lens.asset");
        foreach (var l in Leds)
        {
            var m = Asset<Material>("Materials/Mat_OreMonitor_LED_" + l + ".mat"); m.SetTexture("_EmissiveColorMap", glow); m.SetFloat("_UVEmissive", 1); m.SetColor("_UVMappingMaskEmissive", new Color(0, 1, 0, 0));
            Check(HDMaterial.ValidateMaterial(m) && m.IsKeywordEnabled("_EMISSIVE_COLOR_MAP") && m.GetFloat("_EmissiveExposureWeight") == 0, "LED material " + l); EditorUtility.SetDirty(m);
        }
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try { root.transform.Find("LED").GetComponent<MeshFilter>().sharedMesh = made; Check(PrefabUtility.SaveAsPrefabAsset(root, Prefab), "prefab"); } finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        Debug.Log(FormattableString.Invariant($"R2 lenses front {size[0] * 1000:F1} and {size[1] * 1000:F1} mm, side {size[2] * 1000:F1} and {size[3] * 1000:F1} mm, power {LensPower}, rim {Rim}, mean {string.Join(" ", sum.Select((v, k) => (v / count[k]).ToString("F3", System.Globalization.CultureInfo.InvariantCulture)))}"));
    }
    // From 35 m the renderer of the information is off. The black surface of the display stays then, as a plain part without any emission.
    // Without it the casing behind would show through, brighter than a dark screen, and the display would light up a little just when it switches off.
    static void Passive()
    {
        var plain = Make("DisplayOff", m => { Matte(m, new Color32(8, 12, 16, 255)); m.SetColor("_EmissiveColor", Color.black); });
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var display = root.transform.Find("Display"); var off = root.transform.Find("DisplayOff");
            if (!off) { off = new GameObject("DisplayOff", typeof(MeshFilter), typeof(MeshRenderer)).transform; off.SetParent(root.transform, false); }
            off.localPosition = display.localPosition; off.localRotation = display.localRotation; off.localScale = display.localScale; off.gameObject.layer = display.gameObject.layer;
            off.GetComponent<MeshFilter>().sharedMesh = display.GetComponent<MeshFilter>().sharedMesh; var r = off.GetComponent<MeshRenderer>(); r.sharedMaterial = plain; r.shadowCastingMode = ShadowCastingMode.Off; r.enabled = false;
            var lod = root.GetComponent<LODGroup>(); var all = root.GetComponentsInChildren<Renderer>(true); Check(all.Length == 5 && lod.GetLODs().Length == 1, "renderers"); lod.SetLODs(new[] { new LOD(lod.GetLODs()[0].screenRelativeTransitionHeight, all) }); lod.RecalculateBounds();
            Check(PrefabUtility.SaveAsPrefabAsset(root, Prefab), "prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }
    static void Readable(Mesh mesh, bool on)
    {
        var so = new SerializedObject(mesh); so.FindProperty("m_IsReadable").boolValue = on; so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Bundle(string stage=null)
    {
        bool liveIcons=stage!=null;
        string dest=liveIcons ? Path.GetFullPath(Path.Combine(Application.dataPath, "../../../build/"+stage+"/bundle")) : Output;
        Census.Seen.Clear(); Directory.CreateDirectory(dest);
        var assets = new List<(string name, string path)> { ("OreMonitor", Prefab) };
        foreach (var s in States) { assets.Add(("Panel_" + s, Home + "Textures/RF_Panel_" + s + ".png")); assets.Add(("Audio_" + s, Home + "Audio/RF_" + s + ".wav")); }
        if(liveIcons)
        {
            const string target=Home+"Data/OreIcons/";
            Directory.CreateDirectory(target);
            foreach(string k in "Titanium Tin Nickel Molybdenum Lithium Iron Gold Diamond Copper Coal Chromium".Split(' '))
            {
                string png=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../assets/icons/ores/runtime/256",k+".png"));
                File.Copy(png,target+k+".bytes",true);
                assets.Add(("Icon_"+k,target+k+".bytes"));
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
        var build = new AssetBundleBuild { assetBundleName = "oremonitor_assets", assetNames = assets.Select(a => a.path).ToArray(), addressableNames = assets.Select(a => a.name).ToArray() };
        var manifest = BuildPipeline.BuildAssetBundles(dest, new[] { build }, BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode | BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.StandaloneWindows64);
        Check(manifest && manifest.GetAllDependencies(build.assetBundleName).Length == 0, "bundle or outside dependency");
        foreach (var shader in new[] { "HDRP/Lit", "Ridas/OreMonitor Display" })
        {
            Check(!ShaderUtil.ShaderHasError(Shader.Find(shader)), "shader errors in " + shader);
            foreach (var pass in new[] { "GBuffer", "Forward", "DepthOnly", "ShadowCaster" })
            {
                Census.Seen.TryGetValue(shader + "/" + pass, out var c);
                Debug.Log($"R2 variants {shader}/{pass} total={c.all} gpu_resident_drawer={c.drawer}");
                Check(c.drawer > 0, $"{shader}/{pass} has no GPU Resident Drawer variant, the game would draw nothing");
            }
        }
        string file = Path.Combine(dest, build.assetBundleName);
        using var sha = SHA256.Create(); using var f = File.OpenRead(file);
        Debug.Log($"R2 bundle {f.Length} bytes sha256={BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "")}");
    }

    // Runs after HDRP's own strippers and sees what really goes into the bundle.
    sealed class Census : IPreprocessShaders
    {
        public static readonly Dictionary<string, (int all, int drawer)> Seen = new Dictionary<string, (int, int)>();
        public int callbackOrder => int.MaxValue;
        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (snippet.shaderType != ShaderType.Fragment) return;
            var dots = new ShaderKeyword(shader, "DOTS_INSTANCING_ON"); string key = shader.name + "/" + snippet.passName;
            Seen.TryGetValue(key, out var c);
            Seen[key] = (c.all + data.Count, c.drawer + data.Count(d => d.shaderKeywordSet.IsEnabled(dots)));
        }
    }
}
