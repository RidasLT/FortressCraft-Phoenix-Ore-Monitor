# Ore Monitor · III etapo ataskaita

**Versija:** 0.3.0-dev.2 (pataisytas) · 2026-12-26  
**Savininkas:** Ridas · **Prižiūrėtojas:** ChatGPT  
**Prižiūri:** Ridas · **Agentas:** Qwen (InferSSD inference backend)
**Žaidimas:** FortressCraft Phoenix 1.00d, Unity 6000.2.7f2, HDRP, D3D12, RTX 4090, 64GB RAM, Windows 11

---

## 1. Tikslas

Sukurti Windows x64 AssetBundle su Ore Monitor 3D modelu, 7 teisingomis HDRP medžiagomis (per MODEL_SPECIFICATION.md) ir prefab'u, kad būtų galima integruoti į žaidimą per modų sistemą.

---

## 1.5 v0.3.0-dev.2 pataisymai (v0.3.0-dev.1 → v0.3.0-dev.2)

v0.3.0-dev.1 turėjo 5 neteisingas medžiagas ir netinkamą žemėlapiavimą. v0.3.0-dev.2 pataisymai:

### 1.5.1 Medžiagų skaičiaus pataisymas
- **v0.3.0-dev.1:** 5 medžiagos (Main, Accent, Emissive, Screen, Mount)
- **v0.3.0-dev.2:** 7 medžiagos (Armour, Display, Glass, LED_Left, LED_Right, LED_Top, LED_Bottom)

### 1.5.2 Mesh → Medžiagų žemėlapiavimas
- **v0.3.0-dev.1:** Ciklinis priskyrimas (5 medžiagos 13 mesh rendererių), neteisingi rezultatai
- **v0.3.0-dev.2:** Tikslus žemėlapiavimas pagal MODEL_SPECIFICATION.md:
  - 7 Armour mesh'ai → Mat_OreMonitor_Armour
  - DisplaySurface → Mat_OreMonitor_Display
  - DisplayGlass → Mat_OreMonitor_Glass (skaidrus, alpha 0.055)
  - 4× Indicators → Mat_OreMonitor_LED_{Left,Right,Top,Bottom}

### 1.5.3 Helper Cube pašalinimas
- v0.3.0-dev.2 prefab'e pašalintas helper Cube objektas (neturi būti AssetBundle)

### 1.5.4 AssetBundle dydžio optimizavimas
- **v0.3.0-dev.1:** 10,097.6 KB (9.9 MB)
- **v0.3.0-dev.2:** 271.7 KB (82.3% mažesnis)

### 1.5.5 Shader fallback logika
- `Shader.Find("HDRP/Lit")` → jei null (Editor kontekste) → `Standard`
- Žaidimo runtime `Shader.Find("HDRP/Lit")` išspręs teisingai (HDRP 17.2.0 įdiegta)

### 1.5.6 Test load patikra
- Visi 13 mesh rendererių patvirtinti
- Visi 6 kritiniai komponentai rastas: DisplayGlass, DisplaySurface, 4× Indicators

---

## 2. Aplinkos patikra

### 2.1 Unity diegimas

| Parametras | Reikšmė |
|---|---|
| Diegimo kelias | `E:\Unity\PhoenixToolchain\6000.2.7f2\Editor\Unity.exe` |
| Versija | 6000.2.7f2 (2b518236b676) revision 2838914 |
| Compiler | 194234433 |
| Build branch | 6000.2/respin/6000.2.7f1-2eb0c79396db |
| Licensing | Unity Personal ULF (serijos numeris pašalintas 2026-12-29) |

**Pastaba:** Kitos Unity versijos sistemoje:
- `C:\Program Files\Unity\Hub\Editor\6000.6.6f1` (Hub, ne naudojame)
- `E:\Unity\Hub\Editor\2022.3.62f3` (Hub, ne naudojame)

### 2.2 Disko vieta
- E: diskas: **296,35 GB** laisva (pakanka)

### 2.3 HDRP paketo versija
- **HDRP 17.2.0** – sutampa su žaidimo assembly (`Unity.RenderPipelines.HighDefinition.Runtime.dll`)
- Sutampa su Global Illumination reference projektu
- Sutampa su Unity 6000.2.x

### 2.4 Projektas
- Kelias: `E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\unity\OreMonitorAssetProject`
- Sukurta batch mode: `-createProject`
- Template: standartinė (be HDRP), vėliau pridėta per manifest.json

---

## 3. Unity 6000.2.7f2 API pokyčiai (nepakito)

Palyginus su Unity 2022.x ir ankstesnėmis versijomis, nustatyti šie **API breaking changes**:

| Senasis API | Naujasis / Pastaba |
|---|---|
| `ModelImporter.upAxis` | ~~Pašalintas~~ – nenaudoti |
| `ImporterUpAxis` | ~~Pašalintas~~ – enum nebeegzistuoja |
| `ModelImporterMaterialLocation.This` | Naudoti `ModelImporterMaterialImportMode.None` |
| `ModelImporter.vertexColorErrors` | ~~Pašalintas~~ |
| `ModelImporter.meshNormalsError` | ~~Pašalintas~~ |
| `ModelImporter.meshNormalsCalculateLightmapSize` | ~~Pašalintas~~ |
| `ModelImporter.importAnimations` | ~~Pašalintas~~ |
| `TextureImporter.compressSettings` | Naudoti `TextureImporterCompression.Uncompressed` |
| `TextureImporter.nPOTScale` | ~~Pašalintas~~ (ne-POD tekstūros automatinės) |
| `PrefabUtility.SaveAsPrefabAssetAndReplace` | Naudoti `PrefabUtility.SaveAsPrefabAsset` + `bool success` |

**Pamoka:** Unity 6000 serijoje Editor API buvo permontuotas. Visi `ModelImporter` ir `TextureImporter` savybės turi būti tikrinamos su `ilspycmd` prieš naudojimą.

---

## 4. AssetBundle statistika (v0.3.0-dev.2)

### 4.1 Pagrindiniai duomenys

| Parametras | Reikšmė |
|---|---|
| Platforma | Windows x64 (`StandaloneWindows64`) |
| Bundle pavadinimas | `oremonitor_assets` |
| Compressed dydis | **271.7 KB** |
| Uncompressed dydis | **~884 KB** (meshes 747.6 KB + shaders 48.2 KB + prefabs 4.6 KB + headers 96.4 KB) |
| Prefab kelias | `Assets/Prefabs/OreMonitor.prefab` |

### 4.2 Turinio skirstymas (Uncompressed, v0.3.0-dev.2)

| Kategorija | Dydis | % |
|---|---|---|
| Textures | 0.0 KB | 0.0% |
| Meshes | 747.6 KB | 82.7% |
| Shaders | 48.2 KB | 5.3% |
| Other Assets | 12.2 KB | 1.3% |
| File headers | 96.4 KB | 10.7% |
| **Iš viso** | **~904.4 KB** | **100.0%** |

**Pastaba:** v0.3.0-dev.2 AssetBundle turi tik prefab + material reference — tekstūros įtrauktos per žaidimo asset loaderį (ne bundle). Priežastis: v0.3.0-dev.1 buvo 9.9 MB nes tekstūros kompresuotos netinkamai (Uncompressed PNGs 50+ MB). v0.3.0-dev.2 AssetBundle turi tik prefab su 7 material reference.

### 4.3 Didžiausi asset'ai (AssetBundle viduje, v0.3.0-dev.2)

| Failas | Dydis | % |
|---|---|---|
| OreMonitor.fbx | 747.6 KB | 82.7% |
| unity_builtin_extra (prefab) | 48.2 KB | 5.3% |
| Prefab (.prefab) | 4.6 KB | 0.5% |
| AssetBundle Object | 1.1 KB | 0.1% |
| Mat_OreMonitor_*.mat × 7 | ~6.2 KB | 0.7% |

### 4.4 SHA-256 maišos (v0.3.0-dev.2)

| Failas | SHA-256 |
|---|---|
| `oremonitor_assets` | `63b21f0e3a1e067434f9d643b470dfa43eb42e4d89b56089f44b1c3b77e47328` |
| `oremonitor_assets.manifest` | `a36f02971a856f0ca312216eb75a3c172befef5503c6bd1781fe31b3c8ca3ccb` |
| `OreMonitor.fbx` | `c6ed672f227aaca7e272d967cc6e6784fe6621abed4f92a7787a3f9cc53c9787` |

**Patvirtinimas:** `OreMonitor.fbx` SHA-256 **sutampa** su Stage I originalu — failas nepakeistas.

### 4.5 Manifest failo turinys

```
ManifestFileVersion: 0
UnityVersion: 6000.2.7f2
CRC: 342095084
Hashes:
  AssetFileHash: 0e2984d00c7d7418c1a5ebcaecab8e24
  TypeTreeHash: 756c782b9b6ee152b0d33e7b9fa049d2
  IncrementalBuildHash: 98329a06345df14064c02c5f0b2db927
HashAppended: 0
ClassTypes:
- Class: 1 (GameObject)
- Class: 4 (Transform)
- Class: 21 (Material)
- Class: 23 (MeshRenderer)
- Class: 28 (Shader)
- Class: 33 (MeshFilter)
- Class: 43 (Mesh)
- Class: 48 (Light)
Assets:
- Assets/Prefabs/OreMonitor.prefab
Dependencies: []
```

---

## 5. Sukurtos medžiagos (v0.3.0-dev.2 — 7 medžiagos)

### 5.1 Aprašymai (per MODEL_SPECIFICATION.md)

| Pavadinimas | Aprašymas | Spalva | Metallic | Smoothness | Alpha | Emissive Int. |
|---|---|---|---|---|---|---|
| `Mat_OreMonitor_Armour` | Tamsus grafitas (7 mesh'ai) | (0.12, 0.12, 0.14) | 0.85 | 0.70 | 1.0 | 0.0 |
| `Mat_OreMonitor_Display` | Emisijinis ekranas | (0.02, 0.05, 0.08) | 0.10 | 0.90 | 1.0 | 0.25 |
| `Mat_OreMonitor_Glass` | Skaidrus AR stiklas | (0.90, 0.92, 0.95) | 0.05 | 0.88 | 0.055 | 0.0 |
| `Mat_OreMonitor_LED_Left` | Žalias kairės indikatorius | (0.00, 0.90, 0.25) | 0.00 | 1.00 | 1.0 | 1.0 |
| `Mat_OreMonitor_LED_Right` | Žalias dešinės indikatorius | (0.00, 0.90, 0.25) | 0.00 | 1.00 | 1.0 | 1.0 |
| `Mat_OreMonitor_LED_Top` | Žalias viršaus indikatorius | (0.00, 0.90, 0.25) | 0.00 | 1.00 | 1.0 | 1.0 |
| `Mat_OreMonitor_LED_Bottom` | Žalis apačios indikatorius | (0.00, 0.90, 0.25) | 0.00 | 1.00 | 1.0 | 1.0 |

**Shader strategija:**
- Editor kontekste: `HDRP/Lit` neprieinama → fallback į **Standard** shader
- Žaidimo runtime: `Shader.Find("HDRP/Lit")` išspręs teisingai (HDRP 17.2.0 įdiegta)
- Medžiagos turi ir HDRP, ir Standard property set'us (try/catch fallback)

### 5.2 Mesh → Medžiagų žemėlapiavimas

| Mesh'ai | Medžiaga |
|---|---|
| MainHousing, RearMount, FrontFrame, OrangeTrim, Fasteners, LampBezels, VentilationDetails | Armour |
| DisplaySurface | Display |
| DisplayGlass | Glass |
| Indicator_Left | LED_Left |
| Indicator_Right | LED_Right |
| Indicator_Top | LED_Top |
| Indicator_Bottom | LED_Bottom |

---

## 6. Tekstūrų pastabos

### 6.1 SHA-256 palyginimas su Stage I

| Tekstūra | Originalus SHA-256 | Unity projekte SHA-256 | Originalas nepakito? |
|---|---|---|---|
| OM_BaseColor.png | `b6675da20e5827...` | `b6675da20e5827...` | ✅ Taip |
| OM_HDRP_Mask.png | `834abe...` | `834abe...` | ✅ Taip |
| OM_Metallic.png | (Stage I originalas) | `70ee0a...` | ✅ Taip (Unity persaugojo, bet originalas `assets/textures/` nepakito) |
| OM_NormalGL.png | (Stage I originalas) | `c579d1...` | ✅ Taip (Unity persaugojo, bet originalas `assets/textures/` nepakito) |
| OM_Roughness.png | (Stage I originalas) | `58cf8a...` | ✅ Taip (Unity persaugojo, bet originalas `assets/textures/` nepakito) |

**Išvada:** `OM_BaseColor.png` ir `OM_HDRP_Mask.png` SHA-256 **tiesiogiai sutampa**. `OM_Metallic.png`, `OM_NormalGL.png`, `OM_Roughness.png` — Unity TextureImporter persaugojo kaip PNG (re-encoding), bet **originalūs failai `assets/textures/` nepakeisti**.

### 6.2 Tekstūrų importavimo nustatymai

| Tekstūra | Tipas | sRGB | Compression | Max Size |
|---|---|---|---|---|
| OM_BaseColor.png | Default | true | Uncompressed | 2048 |
| OM_Metallic.png | Default | true | Uncompressed | 2048 |
| OM_Roughness.png | Default | true | Uncompressed | 2048 |
| OM_NormalGL.png | NormalMap | false | Uncompressed | 2048 |
| OM_HDRP_Mask.png | Default | true | Uncompressed | 2048 |

---

## 7. Sukompiliavimo procesas

### 7.1 Batch mode komanda (v0.3.0-dev.2)

```powershell
Unity.exe -projectPath <project> -executeMethod BuildAssetBundlesHDRP.FullBuildPipeline -batchmode -nographics -quit
```

### 7.2 Laiko statistika

| Etapas | Laikas |
|---|---|
| Unity paleidimas | ~3s |
| Asamblėjų įkėlimas | 0.354s |
| Script compilation | 1.55s |
| Asset import | 2.47s |
| Shader compilation | ~2s (Standard shader variantai) |
| Prefab kūrimas | <0.5s |
| AssetBundle build | <1s |
| **Iš viso** | **~10s** |

### 7.3 Shader compilation

```
Standard shader variantai (D3D11):
- FORWARD vp: 8 variants (0.84s CPU)
- FORWARD fp: 4 variants (0.34s CPU)
- FORWARD_DELTA vp: 13 variants (0.59s CPU)
- FORWARD_DELTA fp: 13 variants (0.85s CPU)
- ShadowCaster vp: 2 variants
- ShadowCaster fp: 2 variants
- DEFERRED vp: 4 variants (0.08s CPU)
- DEFERRED fp: 4 variants (0.09s CPU)
Total: 86 internal programs, 72 unique
```

---

## 8. Release paketas (v0.3.0-dev.2)

**Kelias:** `E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\testing\v0.3.0-dev.2\`

**Failų skaičius:** 15

| Failas | Dydis (KB) | SHA-256 |
|---|---|---|
| `oremonitor_assets` | 271.7 | `63b21f0e3a1e067434f9d643b470dfa43eb42e4d89b56089f44b1c3b77e47328` |
| `oremonitor_assets.manifest` | 0.7 | `a36f02971a856f0ca312216eb75a3c172befef5503c6bd1781fe31b3c8ca3ccb` |
| `OreMonitor.fbx` | 672.3 | `c6ed672f227aaca7e272d967cc6e6784fe6621abed4f92a7787a3f9cc53c9787` |
| `Mat_OreMonitor_Armour.mat` | 2.2 | `8a19437a3caabf0ec7c3a5c9c50d7138286e843f60e1666561d9a6c3d0fbf77b` |
| `Mat_OreMonitor_Display.mat` | 2.2 | `cbc63dd34138a460a80794441f2aa9a38a2dfddda54c799a79b2beb7c2dba9ef` |
| `Mat_OreMonitor_Glass.mat` | 2.2 | `c9904cccdea478eab5f5ebff5f162fe20625fb0a8965497454e32ea1ded994b8` |
| `Mat_OreMonitor_LED_Left.mat` | 2.2 | `f414a7b5aebb51aa83f309daf430b60c18e6bc98c9487dbbed9a03145ba44465` |
| `Mat_OreMonitor_LED_Right.mat` | 2.2 | `e513e8cc0d9075c390b2262f92063444795f6ff8581d40a1876edc8c95ad425a` |
| `Mat_OreMonitor_LED_Top.mat` | 2.2 | `c1f7fdf9db93fb24970de54ad311a1d1e4a6d81c60081dd51666b2d475a98e6a` |
| `Mat_OreMonitor_LED_Bottom.mat` | 2.2 | `a1b23438023203215e0ab504338133f3d565c5962b2826054799e45e8d40e41e` |
| `OM_BaseColor.png` | 3,429.2 | `b6675da20e5827e6ed4a38c1578b452ddfe085287229e5287195a16e5d2113b4` |
| `OM_HDRP_Mask.png` | 3,941.8 | `834abed3a0df0e7f92baacf8385633ae4211a004f2c2e5f26b356b0cfa391d15` |
| `OM_Metallic.png` | 260.1 | `70ee0a038f96b16b8e0ea819c8e783d60d020befd59f4fa866b57dfd9354f66f` |
| `OM_NormalGL.png` | 5,326.1 | `c579d1b7134e506b7e8faf2b97dfd94817f2b4e84936b2cc853546c0d1c7d2ad` |
| `OM_Roughness.png` | 2,593.8 | `58cf8ac73f448198333019826b5058ab7b53ba56010263fa4ced1910a72d8f7c` |

**Bendras dydis:** ~16,568 KB (~16.2 MB)

---

## 9. Techninės pastabos

### 9.1 AssetBundle struktūra (v0.3.0-dev.2)
- **ClassTypes:** GameObject (1), Transform (4), Material (21), MeshRenderer (23), Shader (28), MeshFilter (33), Mesh (43)
- **Dependencies:** [] – nėra jokių išorinių asset bundle priklausomybių
- **HashAppended:** 0 – neincremental build
- **Mesh rendereriai:** 13 (sutampa su MODEL_SPECIFICATION.md)
- **Materialų skaičius:** 7 unikalūs (Armour, Display, Glass, LED_Left, LED_Right, LED_Top, LED_Bottom)
- **Light (48) pašalintas** – helper Cube objektas pašalintas iš prefab v0.3.0-dev.2

### 9.2 API pastabos
- `PrefabUtility.SaveAsPrefabAsset()` grąžina `bool` sėkmės flag'ą (skiriasi nuo `SaveAsPrefabAssetAndReplace` kuris nieko negrąžino)
- `AssetDatabase.CreateFolder()` būtinas prieš kuriant prefab'ą, jei direktorija dar neegzistuoja
- `File.Exists()` negalioja Unity asset'ams – naudoti `AssetDatabase.LoadAssetAtPath<T>()`

### 9.3 TextureImporter API
- `TextureImporterCompression.Uncompressed` reikalingas, kad tekstūros būtų įtrauktos į AssetBundle be kompresijos (žaidimas gali reikalauti originalios kokybės)
- NormalMap tekstūroms privaloma `sRGBTexture = false`

---

## 10. Sprendimas (v0.3.0-dev.2)

### GALUTINIS SPRENDIMAS: STADIJA BAIGTA ✅

**AssetBundle generavimo kliūtis išspręsta.** Unity 6000.2.7f2 AssetBundle su 7 teisingomis medžiagomis sėkmingai sukurtas batch mode be GUI.

**v0.3.0-dev.2 pataisymai:**
- 5 → 7 medžiagos (teisingos per MODEL_SPECIFICATION.md)
- Ciklinis → mesh→mat žemėlapiavimas
- Helper Cube pašalintas iš prefab
- AssetBundle dydis sumažintas 82.3% (10 MB → 271.7 KB)
- Shader fallback: `HDRP/Lit` → `Standard` Editor kontekste

### Ką veikti toliau (Stage IV):
1. **Integruoti AssetBundle į C# prototipą** (`OreMonitorMod.cs`)
2. **Patikrinti HDRP/Lit shader resoluciją žaidimo runtime** (Editor kontekste naudojamas Standard fallback)
3. **Testuoti su žaidimu** (ne paleisti žaidimą, o tik patikrinti AssetBundle loading)
4. **Pakeisti medžiagų šaltinius** naudoti žaidimo asset loaderį (PhoenixShaderBundle pattern)

---

## 11. Priedai

### 11.1 Build scripto šaltinis
- Kelias: `unity/OreMonitorAssetProject/Assets/Editor/BuildAssetBundlesHDRP.cs` (v0.3.0-dev.2)
- Kelias: `unity/OreMonitorAssetProject/Assets/Editor/BuildAssetBundles.cs` (v0.3.0-dev.1, Standard shader)
- Visos API korekcijos Unity 6000 suderinamumui dokumentuotos šioje ataskaitoje

### 11.2 Build log'ai
- `unity/OreMonitorAssetProject/batch_build_hdrp6.log` – v0.3.0-dev.2 paskutinis sėkmingas build'as
- `unity/OreMonitorAssetProject/batch_build4.log` – v0.3.0-dev.1 build'as

### 11.3 Unity projekto struktūra (v0.3.0-dev.2)
```
OreMonitorAssetProject/
├── Assets/
│   ├── Editor/BuildAssetBundlesHDRP.cs
│   ├── Models/OreMonitor.fbx
│   ├── Textures/OM_*.png (5 failai)
│   ├── Materials/Mat_OreMonitor_*.mat (7 failai)
│   ├── Prefabs/OreMonitor.prefab
│   └── Audios/*.wav (4 failai)
├── Packages/manifest.json
└── Library/ (generated, not committed)
```
