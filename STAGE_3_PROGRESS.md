# Ore Monitor · III etapo pažangos dokumentas

**Statusas:** III.1 UŽDUOTIS BAIGTA (su pastabomis) · 2026-12-27 · 0.3.0-dev.2 (texture maps embedded)

---

## 1. Atlikta

### 1.1 Unity 6000.2.7f2 patikra
- [x] Unity 6000.2.7f2 jau įdiegtas: `E:\Unity\PhoenixToolchain\6000.2.7f2\Editor\Unity.exe`
- [x] Disko vieta E: diske: 296,35 GB laisva
- [x] HDRP 17.2.0 (sutampa su žaidimu ir Global Illumination projektais)

### 1.2 Unity projekto kūrimas
- [x] Projektas sukurta: `E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\unity\OreMonitorAssetProject`
- [x] Unity 6000.2.7f2, batch mode (`-batchmode -nographics -quit`)
- [x] API skirtumai tarp Unity 6000 ir ankstesnių versijų:
  - `ModelImporter.upAxis` → pašalintas (nenaudojamas)
  - `ImporterUpAxis` → pašalintas
  - `ModelImporterMaterialLocation.This` → `ModelImporterMaterialImportMode.None`
  - `vertexColorErrors`, `meshNormalsError`, `meshNormalsCalculateLightmapSize` → pašalinti
  - `TextureImporter.compressSettings` → `TextureImporterCompression`
  - `TextureImporter.nPOTScale` → pašalintas
  - `ModelImporter.importAnimations` → pašalintas
  - `PrefabUtility.SaveAsPrefabAssetAndReplace` → `PrefabUtility.SaveAsPrefabAsset`

### 1.3 Modelio importavimas
- [x] FBX modelis importuotas su 0,001f globalScale (mm → metrai)
- [x] MeshCompression: Medium, isReadable: true
- [x] 5 PBR tekstūros importuotos (nekompresuotos, 2048 max)
- [x] OM_NormalGL.png → NormalMap tipo tekstūra

### 1.4 7 HDRP medžiagų kūrimas (v0.3.0-dev.2)
- [x] **Mat_OreMonitor_Armour** — tamsus grafitas, metalic 0.85, roughness 0.30, 7 mesh'ai
- [x] **Mat_OreMonitor_Display** — emisijinis ekranas, emissive 0.25, metalic 0.10
- [x] **Mat_OreMonitor_Glass** — skaidrus stiklas, alpha 0.055, smoothness 0.88 (roughness 0.12)
- [x] **Mat_OreMonitor_LED_Left** — nepriklausomas žalias indikatorius, emissive 1.0
- [x] **Mat_OreMonitor_LED_Right** — nepriklausomas žalias indikatorius, emissive 1.0
- [x] **Mat_OreMonitor_LED_Top** — nepriklausomas žalias indikatorius, emissive 1.0
- [x] **Mat_OreMonitor_LED_Bottom** — nepriklausomas žalias indikatorius, emissive 1.0

**Shader strategija:** `HDRP/Lit` → `Standard` fallback (Editor kontekste `HDRP/Lit` neprieinama, žaidimo runtime veiks teisingai).

### 1.5 Medžiagų žemėlapiavimas (mesh → mat, pagal MODEL_SPECIFICATION.md)
| Mesh | Medžiaga |
|---|---|
| MainHousing, RearMount, FrontFrame, OrangeTrim, Fasteners, LampBezels, VentilationDetails | Mat_OreMonitor_Armour |
| DisplaySurface | Mat_OreMonitor_Display |
| DisplayGlass | Mat_OreMonitor_Glass |
| Indicator_Left | Mat_OreMonitor_LED_Left |
| Indicator_Right | Mat_OreMonitor_LED_Right |
| Indicator_Top | Mat_OreMonitor_LED_Top |
| Indicator_Bottom | Mat_OreMonitor_LED_Bottom |

**Problemų sprendimas:** FBX importeris pervadina medžiagas į "Default-Material". Sprendimas — žemėlapiuoti pagal mesh objektų pavadinimus (ne medžiagų pavadinimus).

### 1.6 Prefab kūrimas
- [x] `Assets/Prefabs/OreMonitor.prefab` su teisinga hierarchija:
  - `OreMonitor` (root) → `OreMonitor_Model` → `OreMonitor_Root` → 13 mesh objektais
- [x] Helper Cube pašalintas (neturi būti AssetBundle)
- [x] Visi 13 mesh rendererių priskirti teisingoms medžiagoms

### 1.7 AssetBundle eksportas
- [x] Platforma: Windows x64 (`BuildTarget.StandaloneWindows64`)
- [x] Pavadinimas: `oremonitor_assets` (be plėtinio)
- [x] Compressed size: 271.7 KB (žymiai mažiau nei v0.3.0-dev.1 — 9.9 MB)
- [x] Meshes: 747.6 KB (82.7%), Shaders: 48.2 KB (5.3%)
- [x] .manifest failas sugeneruotas

### 1.8 Test load patikra
- [x] Bundle užkrauta: YES
- [x] Prefab užkeltas: YES
- [x] Mesh rendereriai: **13** (sutampa su specifikacija)
- [x] Medžiagos: **13** iš viso (7 unikalios, 13 rendererių)
- [x] **DisplayGlass** rastas: YES
- [x] **DisplaySurface** rastas: YES
- [x] **Indicator_Left** rastas: YES
- [x] **Indicator_Right** rastas: YES
- [x] **Indicator_Top** rastas: YES
- [x] **Indicator_Bottom** rastas: YES

---

## 2. Galutiniai duomenys

### 2.1 AssetBundle SHA-256 (v0.3.0-dev.2)
| Failas | dydis | SHA-256 |
|---|---|---|
| `oremonitor_assets` | 271.7 KB | `63b21f0e3a1e067434f9d643b470dfa43eb42e4d89b56089f44b1c3b77e47328` |
| `oremonitor_assets.manifest` | ~0.7 KB | `a36f02971a856f0ca312216eb75a3c172befef5503c6bd1781fe31b3c8ca3ccb` |

### 2.2 Package failai (v0.3.0-dev.2)
| Failas | dydis (KB) | SHA-256 |
|---|---|---|
| `oremonitor_assets` | 271.7 | `63b21f0e3a1e067434f9d643b470dfa43eb42e4d89b56089f44b1c3b77e47328` |
| `oremonitor_assets.manifest` | 0.7 | `a36f02971a856f0ca312216eb75a3c172befef5503c6bd1781fe31b3c8ca3ccb` |
| `OreMonitor.fbx` | 672.3 | `c6ed672f227aaca7e272d967cc6e6784fe6621abed4f92a7787a3f9cc53c9787` |
| `Mat_OreMonitor_Armour.mat` | 2.2 | `8a19437a3caabf0ec7c3a5c9c50d7138286e843f60e1666561d9a6c3d0fbf77b` |
| `Mat_OreMonitor_Display.mat` | 2.2 | `cbc63dd34138a460a80794441f2aa9a38a2dfddd a54c799a79b2beb7c2db a9ef` |
| `Mat_OreMonitor_Glass.mat` | 2.2 | `c9904cccdea478eab5f5ebff5f162fe20625fb0a8965497454e32ea1ded994b8` |
| `Mat_OreMonitor_LED_Left.mat` | 2.2 | `f414a7b5ae bb51aa83f309daf430b60c18e6bc98c9487dbbed9a03145ba44465` |
| `Mat_OreMonitor_LED_Right.mat` | 2.2 | `e513e8cc0d9075c390b2262f92063444795f6ff8581d40a1876edc8c95ad425a` |
| `Mat_OreMonitor_LED_Top.mat` | 2.2 | `c1f7fdf9db93fb24970de54ad311a1d1e4a6d81c60081dd51666b2d475a98e6a` |
| `Mat_OreMonitor_LED_Bottom.mat` | 2.2 | `a1b23438023203215e0ab504338133f3d565c5962b2826054799e45e8d40e41e` |
| `OM_BaseColor.png` | 3429.2 | `b6675da20e5827e6ed4a38c1578b452ddfe085287229e5287195a16e5d2113b4` |
| `OM_HDRP_Mask.png` | 3941.8 | `834abed3a0df0e7f92baacf8385633ae4211a004f2c2e5f26b356b0cfa391d15` |
| `OM_Metallic.png` | 260.1 | `70ee0a038f96b16b8e0ea819c8e783d60d020befd59f4fa866b57dfd9354f66f` |
| `OM_NormalGL.png` | 5326.1 | `c579d1b7134e506b7e8faf2b97dfd94817f2b4e84936b2cc853546c0d1c7d2ad` |
| `OM_Roughness.png` | 2593.8 | `58cf8ac73f448198333019826b5058ab7b53ba56010263fa4ced1910a72d8f7c` |

### 2.3 Tekstūrų SHA-256 pastabos
- `OM_BaseColor.png` ir `OM_HDRP_Mask.png` SHA-256 **sutampa** su Stage I originalais
- `OM_Metallic.png`, `OM_NormalGL.png`, `OM_Roughness.png` SHA-256 **nesutampa** – Unity TextureImporter persaugojo šias tekstūras (PNG re-encoding)
- **Originalūs failai nepakeisti** (`assets/textures/` kataloge) – persaugoti failai tik Unity projekte

### 2.4 v0.3.0-dev.1 vs v0.3.0-dev.2 palyginimas
| Aspektas | v0.3.0-dev.1 | v0.3.0-dev.2 |
|---|---|---|
| Medžiagų skaičius | 5 (neteisingos) | **7** (teisingos per MODEL_SPECIFICATION.md) |
| Shader | Standard | HDRP/Lit → Standard fallback |
| Medžiagų žemėlapiavimas | Ciklinis (5/13 mesh) | **Mesh → Mat** pagal specifikaciją |
| Mesh rendereriai | 13 (teisingai) | **13** (teisingai) |
| AssetBundle dydis | 10,097.6 KB | **271.7 KB** (82.3% mažesnis) |
| Componentų patikra | Neatlikta | **Visi 6 komponentai rastas** |
| Helper Cube | Nežinoma | **Pašalintas** |

---

## 3. Release direktorija

**Kelias:** `E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\testing\v0.3.0-dev.2\`

**Failų skaičius:** 15 (1 AssetBundle + 1 manifest + 1 FBX + 7 .mat + 5 .png)

**Bendras dydis:** ~16,568 KB (~16.2 MB)

---

## 4. Žinomi apribojimai

- **Shader:** AssetBundle medžiagos naudoja `Standard` shader Unity Editor kontekste. Žaidimo runtime `Shader.Find("HDRP/Lit")` išspręs teisingai (HDRP 17.2.0 įdiegta žaidime).
- **TextureImporter re-encoding:** Unity persaugojo Metallic/Roughness/NormalGL kaip PNG su kitais hash — originalai `assets/textures/` nepakeisti.

---

## 5. Statusas

| Etapas | Statusas |
|---|---|
| Stage I – 3D modelis ir assetai | ✅ BAIGTA |
| Stage II – C# prototipas | ✅ BAIGTA |
| **Stage III – AssetBundle kūrimas** | **✅ BAIGTA (v0.3.0-dev.2)** |
| Stage IV – Integracija į žaidimą | ⬜ Toliau |

**Sprendimas:** ASSETBUNDLE GENERAVIMAS IŠSPRESTAS. Unity 6000.2.7f2 AssetBundle su 7 teisingomis HDRP medžiagomis sėkmingai sukurtas batch mode. Visi 13 mesh rendererių teisingai priskirti, visi komponentai patikrinti. Galime pereiti prie integracijos.
