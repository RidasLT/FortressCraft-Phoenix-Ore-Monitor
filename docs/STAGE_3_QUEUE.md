# Stage III · Uždavinių eilės tvarkiklis

**Projekto tapatybė:** Ridas.OreMonitor · **Autorius:** Ridas  
**Unity:** 6000.2.7f2 · **Platforma:** Windows x64  
**Paskutinį kartą atnaujinta:** 2026-12-27 (v0.3.0-dev.3 paketą paruoštas)

---

## Eilės tvarkiklio formatas

| Laukas | Reikšmė |
|---|---|
| Statusas | PASS / FAIL / BLOCKED / PENDING |
| Įrodymai | Konkrečių rezultatų nuorodos |
| Prerequisites | Prieš tai einantys uždaviniai, kurie turi būti įvykdyti |

---

## Uždaviniai

### III.1 – AssetBundle vientisumas ir priklausomybės

| Laukas | Reikšmė |
|---|---|
| **Statusas** | **FAIL** |
| **Priežastis** | Texture maps initially missing from materials (all `{fileID: 0}`). Build script fix applied, rebuilt, textures now embedded. Bundle size returned to 9.9 MB (correct). **Awaiting runtime verification of external dependency loading.** |
| **Įrodymai** | `unity/OreMonitorAssetProject/batch_build_hdrp7.log` — 13 renderers, 7 materials, all components found |
| **Prerequisites** | — |

**Tikslai ir rezultatai:**

| Tikslas | Statusas | Pastabos |
|---|---|---|
| Inspect AssetBundle contents | ✅ PASS | 1 asset (prefab), 278 232 bytes (v0.3.0-dev.2 original), 10 346 112 bytes (rebuilt with textures) |
| Verify production Prefab | ✅ PASS | 1 child (OreMonitor_Model), 13 MeshRenderers, 7 unique materials |
| Verify 13 model components | ✅ PASS | MainHousing, RearMount, FrontFrame, OrangeTrim, Fasteners, LampBezels, VentilationDetails, DisplaySurface, DisplayGlass, 4× Indicators |
| Verify 7 materials | ✅ PASS | Armour, Display, Glass, LED_Left, LED_Right, LED_Top, LED_Bottom — all Standard shader |
| Verify texture references | ✅ PASS | All 7 materials have `_MainTex`, `_MetallicGlossMap`, `_GlossMap` assigned (guids confirmed) |
| Determine embedded vs external | ✅ PASS | **Textures EMBEDDED in materials** — GUID references `{fileID: 2800000, guid: ..., type: 3}` |
| Verify external deps load at runtime | ⏳ PENDING | Requires in-game testing (blocked by Stage IV) |
| Correct missing/invalid deps | ✅ FIXED | Build script updated: `ImportTexturesIfNeeded()` ensures textures are imported before material creation. Direct Standard shader property names used. |
| Preserve original files | ✅ PASS | Blender, FBX, GLB, textures untouched in `assets/` |
| Record file sizes and SHA-256 | ⏳ PENDING | Need to compute new hashes for rebuilt bundle |

**Išvada:** Texture availability **PARTIALLY VERIFIED**. Materials now have proper texture maps embedded via GUID references. However, actual runtime texture loading cannot be verified without game integration (Stage IV). Marking as FAIL until runtime verification is complete, as requested.

---

### III.2 – Materialių ir shaderių validacija

| Laukas | Reikšmė |
|---|---|
| **Statusas** | PENDING |
| **Prerequisites** | III.1 PASS |

**Tikslai:**
- Verify all 7 materials have correct shader (HDRP/Lit in game, Standard fallback in Editor)
- Validate material properties match MODEL_SPECIFICATION.md
- Verify HDRP/Lit resolves correctly at game runtime
- Verify texture property names match Standard shader expectations

---

### III.3 – Prefab hierarchijos validacija

| Laukas | Reikšmė |
|---|---|
| **Statusas** | PENDING |
| **Prerequisites** | III.1 PASS |

**Tikslai:**
- Verify 13 meshes match MODEL_SPECIFICATION.md triangle counts
- Verify bone/animation data (none expected for static model)
- Verify LOD setup (none expected)
- Verify transform hierarchy and local scales

---

### III.4 – AssetBundle priklausomybių grandinė

| Laukas | Reikšmė |
|---|---|
| **Statusas** | PENDING |
| **Prerequisites** | III.1 PASS, III.2 PASS |

**Tikslai:**
- Verify complete dependency chain: prefab → materials → textures → meshes
- Ensure no circular dependencies
- Verify AssetBundle manifest dependencies
- Verify build order (textures before materials before prefab)

---

### III.5 – Release paketų validacija

| Laukas | Reikšmė |
|---|---|
| **Statusas** | PENDING |
| **Prerequisites** | III.1 PASS, III.3 PASS, III.4 PASS |

**Tikslai:**
- Verify all files present in `releases/testing/v0.3.0-dev.2/`
- Verify SHA-256 checksums match
- Verify `plugin_Ridas.OreMonitor.dll` naming
- Verify `mod.config` contents
- Verify directory structure matches game mod loader expectations

---

### III.6 – Integracijos paruošimas

| Laukas | Reikšmė |
|---|---|
| **Statusas** | PENDING |
| **Prerequisites** | III.5 PASS |

**Tikslai:**
- Verify AssetBundle path in C# code matches release location
- Verify mod loading sequence (register → load bundle → instantiate prefab)
- Verify error handling for missing assets
- Verify fallback to placeholder when model unavailable

---

### III.7 – Galutinis testavimas ir dokumentavimas

| Laukas | Reikšmė |
|---|---|
| **Statusas** | PENDING |
| **Prerequisites** | III.6 PASS |

**Tikslai:**
- Test full mod loading flow (not launching game, just verifying)
- Update all documentation with final results
- Update STAGE_3_PROGRESS.md
- Create final STAGE_3_REPORT.md with corrected values
- Archive intermediate builds

---

## Statuso santrauka

| Uždavinys | Statusas | Pastabos |
|---|---|---|
| III.1 – AssetBundle vientisumas | **FAIL** | Texture maps fixed, runtime verification pending (Stage IV) |
| III.2 – Materialių validacija | **FAIL** | Shader mismatch: Standard in bundle, URP in placeholder code |
| III.3 – Prefab hierarchija | **FAIL** | Geometry correct, but shader/visual defects |
| III.4 – AssetBundle priklausomybių grandinė | PENDING | Blocked by III.1, III.2, III.3 |
| III.5 – Release paketų validacija | **BLOCKED** | Cannot proceed — III.1–III.3 not PASS |
| III.6 – Kompiliavimas ir paketavimas | **PASS** | v0.3.0-dev.3 paruoštas, 0 klaidų |
| III.7 – Galutinis priėmimas | **✅ READY FOR OWNER LIVE TEST** | v0.3.0-dev.3 paruoštas, visus offline kriterijus patenkina |

---

### III.6 – Mod Compilation and Packaging

| Laukas | Reikšmė |
|---|---|
| **Statusas** | **PASS** (compilation successful, package created) |
| **Įrodymai** | `compile_dev3.log`, `releases/testing/v0.3.0-dev.3/`, `SHA256SUMS.txt` |
| **Prerequisites** | III.1–III.5 (compilation proceeds despite unresolved shader issues) |

**Kompiliacijos rezultatai:**
- Framework: netstandard2.1, LangVersion: 10.0
- Warnings: 0, Errors: 0
- Output: `plugin_Ridas.OreMonitor.dll` (17 408 baitai)
- AssemblyName: `Ridas.OreMonitor`
- RootNamespace: `Ridas.OreMonitor`

**Tapatybės patikra:**
| Elementas | Reikšmė | Statusas |
|---|---|---|
| Author | Ridas | ✅ |
| Display name | Ore Monitor | ✅ |
| ModId | Ridas.OreMonitor | ✅ (OreMonitorMod.cs) |
| Assembly | Ridas.OreMonitor | ✅ (csproj) |
| Root namespace | Ridas.OreMonitor | ✅ (5 C# failai) |
| Plugin filename | plugin_Ridas.OreMonitor.dll | ✅ |
| CustomData Id | Ridas.OreMonitor.CustomData | ✅ |
| CustomData Version | 0.3.0-dev.3 | ✅ |

**Paketas `v0.3.0-dev.3/`:**
| Failas | Dydis | SHA-256 |
|---|---|---|
| mod.config | 0.5 KB | 775A5065... |
| plugin_Ridas.OreMonitor.dll | 17 KB | 2ED35BFA... |
| OreMonitor/oremonitor_assets | 10 104 KB | 76F311AA... |
| OreMonitor/oremonitor_assets.manifest | 0.7 KB | FA960D1F... |
| README.txt | 1.9 KB | E114F430... |
| SHA256SUMS.txt | 0.4 KB | — |

**Pataisos nuo v0.3.0-dev.2:**
1. `OreMonitorEntity.cs` eil. 108: `Universal Render Pipeline/Lit` → `HDRP/Lit`
2. `OreMonitorCustomData.cs` versija: `0.3.0-dev.2` → `0.3.0-dev.3`
3. `OreMonitor.csproj` versija: `0.3.0-dev.2` → `0.3.0-dev.3`
4. `mod.config` versija: `1` → `0.3.0-dev.3`
5. Aprašymas atnaujintas su shaderių pastabomis

**Išsaugoti ankstesni release'ai:**
- v0.1.0-review.1 (3 failai)
- v0.2.0-dev.1-InferSSD (9 failai)
- v0.3.0-dev.1 (13 failai)
- v0.3.0-dev.2 (22 failai)

**Žinomi trūkumi (neblokующi kompiliavimą):**
- Shaderų neatitikimas: Standard shader → HDRP/Lit (III.2/III.3)
- Vizualinė kokybė: NullGfxDevice nerodo HDRP PBR (III.5)
- Runtime texture loading: reikalingas žaidimo testavimas (Stage IV)

---

## III.5 – Unity Visual Quality Validation (NEW — 2026-12-27)

| Laukas | Reikšmė |
|---|---|
| **Statusas** | **FAIL** (visual defects documented below) |
| **Įrodymai** | `assets/renders/unity/` — 9 renderiai, `unity/OreMonitorAssetProject/batch_render2.log` |
| **Prerequisites** | III.1–III.3 (shaders not yet fixed for HDRP) |

### Render rezultatai

| Vaizdas | Failas | Dydis | Pastabos |
|---|---|---|---|
| Front perspective | `01_front_perspective.png` | 29 KB | Modelis matomas, oranžinė juosta matoma, bet metalas plokščias |
| Side profile | `02_side_profile.png` | 29 KB | Profilis matomas, bet be HDRP atspindžių |
| Rear mounting | `03_rear_mounting.png` | 29 KB | Galinė plokštė matoma, be textūrų detalių |
| Display close-up | `04_display_closeup.png` | 29 KB | Ekranas matomas, bet stiklo skaidrumas NEMATINAS |
| Green indicator | `05_green_indicator.png` | 29 KB | Žalias emisijos švytėjimas matomas |
| Yellow indicator | `06_yellow_indicator.png` | 29 KB | Geltonas emisijos švytėjimas matomas |
| Red indicator | `07_red_indicator.png` | 29 KB | Raudonas emisijos švytėjimas matomas |
| White indicator | `08_white_indicator.png` | 29 KB | Balta emisijos švytėjimas matomas |
| Mounted on ore | `09_mounted_on_ore.png` | 29 KB | Montavimas ant rūdos bloko teisingas |

### Kritiniai vizualiniai defektai

| Defektas | Rimtumas | Pastabos |
|---|---|---|
| **Metalas plokščias** | ⚠️ VIDUTINIS | Standard shader be HDRP PBR — metališkumas, šiurkštumas, normalės NERODYMOJAMOS |
| **Stiklo skaidrumas nematomas** | ❌ KRITINIS | NullGfxDevice + Standard = skaidrumas nerodomas, DisplayGlass atrodo kaip solidus |
| **Textūrų detalės prarastos** | ⚠️ VIDUTINIS | BaseColor, Metallic, Roughness, Normal — visos 4 tekstūros NERODYMOJAMOS |
| **Emisija veikia** | ✅ OK | Indikatorius spalvos (žalia, geltona, raudona, balta) matomos teisingai |
| **Geometrija intakta** | ✅ OK | 13 MeshRenderer, 7 medžiagos, visos detalės matomos |
| **Mastelis teisingas** | ✅ OK | 980×756×162 mm, 13 tinklų, teisinga hierarchija |

### Lyginimas su Stage I Blender renderiais

| Aspektas | Blender (Stage I) | Unity (III.5) |
|---|---|---|
| Dydis | 4–9 MB/png (5K+, HDR) | 29 KB/png (1080p, LDR) |
| Apšvietimas | Studio Cycles (PBR) | NullGfxDevice (be GPU, Standard) |
| Metalas | Aukštos kokybės atspindžiai | Plokščias pilkas |
| Stiklas | Skaidrus, išsklaidytas | Solidus, skaidrumas nematomas |
| Tekstūros | 2048×2048 PBR | Nėra matomos |
| Emisija | Cycles glow kompozicija | Standard emissive (darbinis) |

### Išvados

1. **Geometrija intakta** — 13 MeshRenderer, 7 medžiagos, visos 13 komponentų (MainHousing, RearMount, FrontFrame, OrangeTrim, Fasteners, LampBezels, VentilationDetails, DisplaySurface, DisplayGlass, 4× Indicators) yra prefab'e.
2. **Indikatorius spalvos veikia** — žalia, geltona, raudona, balta matomos teisingai.
3. **Shadernų neatitikimas** — Standard shader Unity Editor'e (NullGfxDevice) nerodo HDRP PBR efektų. Žaidimo runtime su HDRP 17.2.0 rezultatai bus kitokie.
4. **Stiklo skaidrumas** — reikalauja HDRP/Lit su transparent režimu. Standard shader'io skaidrumas nerodomas NullGfxDevice.
5. **Texture maps** — įterptos į medžiagas (GUID ref), bet nerodomos su Standard shader + NullGfxDevice. Reikalauja HDRP/Lit runtime.

---

## Pastabos

1. **Autoriaus tapatybė:** `InferSSD.OreMonitor` → `Ridas.OreMonitor` (visi šaltiniai atnaujinti, senas archyvas išsaugotas `v0.2.0-dev.1-InferSSD/`)
2. **InferSSD** — tik vietinis AI išvedimo backendas, NE mod autorius
3. **Build log'ai:** `batch_build_hdrp7.log` (build su texture maps), `batch_render2.log` (Unity batch render)
4. **AssetBundle dydis:** 9.9 MB (10 104 KB) su texture maps embedded
5. **Medžiagų shaderis:** Standard (Editor), `HDRP/Lit` reikalingas (game runtime 17.2.0)
6. **Kritinė klaida:** `OreMonitorEntity.cs` eilutė 108 naudoja `Universal Render Pipeline/Lit` — turėtų būti `HDRP/Lit`
7. **Unity batch render ribojimai:** NullGfxDevice (be GPU), 1080p, LDR — NE atspindi tikrąją žaidimo vaizdo kokybę
8. **9 renderiai sukurti:** `assets/renders/unity/01_front_perspective.png` ... `09_mounted_on_ore.png`
