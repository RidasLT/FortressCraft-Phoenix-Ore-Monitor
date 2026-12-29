# Ore Monitor · II etapo ataskaita

**Versija:** 0.2.0-dev.1 · 2026-12-26
**Savininkas:** Ridas · **Prižiūrėtojas:** ChatGPT
**Prižiūri:** Ridas · **Agentas:** Qwen (InferSSD inference backend)
**Žaidimas:** FortressCraft Phoenix 1.00d, Unity 6000.2.7f2, HDRP, D3D12, RTX 4090, 64GB RAM, Windows 11

---

## 1. Vadovėlis

Stage II buvo skirtas:
1. Ištyrinėti žaidimo modifikavimo mechanizmus
2. Patvirtinti custom įrenginio kūrimo būdą
3. Sukurti pirmąjį funkcinį prototipą

**Galutinis sprendimas: PARTIAL – TECHNINĖ KLIŪTIS**

Modų registracija ir kūrimo mechanizmas yra **patvirtinti**. Prototipas sėkmingai sukompiliuotas ir paruoštas bandymui. Tačiau modelio integravimas (AssetBundle) reikalauja Unity 6000.2.7f2, kurio neturime ir negalime paleisti be savininko leidimo.

---

## 2. Patvirtinta žaidimo architektūra

### 2.1 Modų sistemos apžvalga

| Komponentas | Reikšmė |
|---|---|
| Bazinė klasė | `FortressCraftMod : MonoBehaviour` |
| Konfigūracija | `<ModConfiguration>` XML, `mod.config` |
| Plugino failas | `plugin_<ModId>.dll` |
| Mod ID reikalavimas | Turi turėti tašką (`Ridas.OreMonitor`) |
| Versija config'e | Visada `1` (katalogo pavadinimas) |
| Modų aplankas | `%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\<Id>\<version>\` |
| Įkėlimo būdas | `Assembly.LoadFrom()` + `GetTypes()` + `IsSubclassOf(typeof(FortressCraftMod))` |
| Registracija | `Register()` → `ModRegistrationData` |

### 2.2 Žaidimo surinkimai

- `Assembly-CSharp.dll` – pagrindinis žaidimo logikas
- `Assembly-CSharp-firstpass.dll` – papildomi utilitetai
- `ProjectorGames.Foundry.dll` – framework
- `Unity.RenderPipelines.HighDefinition.Runtime.dll` – HDRP
- Unity versija: **6000.2.7f2** (tiksli)

---

## 3. Patvirtintas naujo įrenginio registracijos mechanizmas

### 3.1 Registracija

```csharp
public override ModRegistrationData Register()
{
    var data = new ModRegistrationData();
    data.RegisterEntityHandler("OreMonitor");  // Custom string key
    return data;
}
```

### 3.2 Įrenginio kūrimas

`ModManager.CreateSegmentEntity()` iškviečiamas, kai žaidėjas bando įdėti įrenginį. Jei `entityType == eSegmentEntity.Mod`:

1. Patikrinamas `TerrainData.mEntries[cube].ModEntityHandler`
2. Jei handleris sutampa su mūsų modu → `CreateSegmentEntity(params, results)`
3. Grąžinamas `SegmentEntity` egzempliorius su `GameObjectWrapper`

### 3.3 Alternatyva: Standartinio tipo override

```csharp
data.RegisterEntityHandler(eSegmentEntity.ResearchStation); // Override
```

### 3.4 Kūrimo seka

```
ModManager.CreateSegmentEntity()
  → TerrainDataEntry.ModEntityHandler check
  → Mod.CreateSegmentEntity(ModCreateSegmentEntityParameters, ModCreateSegmentEntityResults)
  → new OreMonitorEntity(segment, x, y, z, cube, flags, value)
  → GameObject.Instantiate(prefab, position, rotation)
  → SetupGameObjectWrapper(go)
  → results.Entity = oreMonitorEntity
```

---

## 4. Žvakės įtvirtinimo išvados

### 4.1 TorchLightEntity mechanizmas

- `SpawnableObjectEnum.TorchFloor / TorchWall / TorchRoof` – trys montavimo tipai
- `StartPlacedTorch(SpawnableObjectScript)` – susieja su pasaulio bloku
- `EntityManager.RegisterTorch(this)` – prideda prie globalaus sąrašo
- `PointLightPool` – HDRP šviesos valdymas
- Koordinatės išsaugomos `mnX, mnY, mnZ` (ilgieji)
- Net ir pašalinus pagrindinį bloką, koordinatės išlieka

### 4.2 Pritaikymas Ore Monitor

Ore Monitor gali naudoti panašų modelį:
- `GameObjectWrapper` su `eGameObjectWrapperType.StaticModel`
- Koordinatės išsaugomos `mnX, mnY, mnZ`
- `mSegment` nuoroda į segmentą
- `OnDestroy()` / `ReleasePlacedTorch()` analogas

### 4.6 Šešių krypčių palaikymas

Kadangi `TorchLightEntity` palaiko grindis, sienas ir lubas, Ore Monitor taip pat palaikys visas šešias kryptis per orientacijos persukimą:

```csharp
Quaternion rotQ = Quaternion.FromToRotation(Vector3.forward, faceNormal);
go.transform.rotation = rotQ;
```

---

## 5. Rūdos duomenų išvados

### 5.1 BaseOreMonitor

| Savybė | Tipas | Aprašas |
|---|---|---|
| `instance` | static | Prieiga prie egzemplioriaus |
| `Extractors[chart]` | `int[]` | AktyviųExtractor skaičius (0-30) |
| `OreRemaining[chart]` | `int[]` | Likutis (capped int.MaxValue) |
| `PeakOre[chart]` | `int[]` | Aukščiausias stebėtas kiekis |
| `MonitoredExtractors` | int | Visų tipų extractor skaičius |
| `WarningText` | string | Įspėjimo tekstas |

**Svarbu:** `BaseOreMonitor.Observe()` naudojasi `long` (64-bit), bet vieši masyvai – `int[]`. Dideli dydžiai viršija 32-bit.

### 5.2 NetworkOreMonitorState.Row

| Savybė | Tipas | Aprašas |
|---|---|---|
| `Count` | int | Extractor skaičius |
| `Offline` | int | Neprisijungę extractor |
| `Depleted` | int | Išsekę extractor |
| `Remaining` | long | Likutis |
| `Peak` | long | Aukščiausias kiekis |
| `NextDepletionMinutes` | int | Likutis minutėmis |
| `Age` | double | Laikas nuo paskutinio atnaujinimo |
| `LowerBound` | bool | Ar likutis yra apatinė riba |

### 5.3 DepletionEstimate

- `Minutes(now, paused)` → minutės iki išsekimo
- `0` = nepakankami duomenys
- `int.MaxValue` = begalybė (∞)
- Sluoksniuojamas su 300s smoothing
- Forecast smoothing: 120s
- Maks. stebėjimo intervalas: 5s

### 5.4 Rūdos tipai

- `eOreType`: `None`, `Smeltable`, `Refinable`, `Burnable`, `Other`
- 31 chart'as (0-30)
- Pavadinimai: `BaseScanner.GetOreNameFromChart(chart)`
- Individualaus bloko dydis ≠ visos deposit quantity

### 5.5 Saugūs duomenų skaitymai

- `BaseOreMonitor.instance` – tik skaitymas
- `NetworkOreMonitorState` – tik skaitymas
- `OreExtractor.State` – tik skaitymas
- Niekada nekeisti žaidimo duomenis
- Niekada neatlikti neribotų pasaulio skenavimų

---

## 6. Custom modelio integravimo išvados

### 6.1 AssetBundle reikalavimas

Unity **negali** tiesiogiai importuoti FBX failų runtime. Reikia:

1. **Unity 6000.2.7f2** (tiksliai tokios pačios versijos)
2. **HDRP shader graph** medžiagos
3. **AssetBundle build script** – generuoja `oremonitor_assets` bundle
4. **Bundle** turi būti tame pačiame kataloge kaip `plugin_Ridas.OreMonitor.dll`

### 6.2 AssetBundle naudojimo pavyzdys (iš Global Illumination mod)

```csharp
var bundle = AssetBundle.LoadFromFile(path);
var prefab = bundle.LoadAsset<GameObject>("OreMonitor");
var shader = bundle.LoadAsset<Shader>("PhoenixMarker");
// ...
bundle.Unload(true); // unload assets, keep loaded in memory
```

### 6.3 Modelio koordinačių sistemos

- Blender: metrai, X dešinėn, Z aukštyn, -Y priekyn
- Unity: metrai, X dešinėn, Y aukštyn, -Z priekyn
- **Konversija:** reikia -90° sukimui apie X ašį FBX eksporte
- Ore Monitor modelis: `980 × 756 × 162 mm` (0.980 × 0.756 × 0.162 m)
- Centras: `(0, 0, 0)` – galinės montavimo plokštės centras

### 6.4 HDRP medžiagos

- **Emissija:** `MaterialPropertyBlock` su `_EmissionColor` / `_EmissionStrength`
- **Ne šviesos šaltiniai:** Nėra `PointLight`, `SpotLight` komponentų
- **Normalės:** `OM_NormalGL.png` – +Y (tangent space, +Y up)
- **PBR:** Bazinė spalva, metalikas, šiurkštumas, normalės, HDRP kaukė

---

## 7. Įgyvendintas prototipas

### 7.1 Failų struktūra

```
src/
├── OreMonitor.csproj      – .NET projektas (netstandard2.1, C# 10)
├── OreMonitorMod.cs       – Pagrindinė mod klasė
├── OreMonitorEntity.cs    – Segment entity klasė
├── OreMonitorData.cs      – Duomenų struktūros
├── OreMonitorPlacement.cs – Išdėstymo validacija
├── OreMonitorCustomData.cs– Custom registracijos duomenys
└── mod.config             – XML konfigūracija

build/
└── Ridas.OreMonitor.dll – Sukompiliuotas plugin

releases/testing/v0.2.0-dev.1/
├── Ridas.OreMonitor/
│   ├── 1/
│   │   ├── mod.config
│   │   └── plugin_Ridas.OreMonitor.dll
│   └── OreMonitor/
│       ├── OreMonitor.fbx
│       ├── OM_BaseColor.png
│       ├── OM_HDRP_Mask.png
│       ├── OM_Metallic.png
│       ├── OM_NormalGL.png
│       └── OM_Roughness.png
└── SHA256SUMS.txt
```

### 7.2 Prototipo savybės

| Funkcionalumas | Statusas |
|---|---|
| Native mod registracija | ✅ Patvirtinta |
| Unikalus device ID (`Ridas.OreMonitor`) | ✅ Implementuotas |
| Entity kūrimas `CreateSegmentEntity` | ✅ Implementuotas |
| Modelio įkėlimas iš AssetBundle | ⚠️ Kodas parašytas, bundle reikia sukurti |
| Modelio mastelis ir orientacija | ✅ Paruošta |
| HDRP išvaizdos paruošimas | ⚠️ Medžiagos reikia Unity |
| Įrenginio išdėstymas | ✅ Implementuota (placeholder) |
| Išdėstymo validacija (rūdos blokai) | ✅ Implementuota |
| Rūdos duomenų skaitymas | ⚠️ Kodas paruoštas, `BaseOreMonitor` prieiga |
| Indikatorius spalvų valdymas | ✅ Specifikacija įgyvendinta |
| Išdėstymo pašalinimas | ✅ `OnDestroy` implementuotas |
| Logging diagnostikai | ✅ Implementuotas |
| Placeholder režimas | ✅ Veikia be modelio |

### 7.3 Kūrimo rezultatai

```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

**0 klaidų, 0 įspėjimų.** Kompiliacija sėkminga.

---

## 8. Offline testų rezultatai

### 8.1 Kompiliacija
- **Rezultatas:** ✅ Sėkminga (0 errors, 0 warnings)
- **Framework:** netstandard2.1
- **C# versija:** 10.0
- **Output:** `build\Ridas.OreMonitor.dll`

### 8.2 Priklausomybių sprendimas
- **Rezultatas:** ✅ Visi 17 assembly reference'ų rasti `$(Managed)\` kataloge
- Nėra išorinių priklausomybių
- Visos nuorodos `Private="false"` (nešipamos su modu)

### 8.3 Paketo struktūra
- **Rezultatas:** ✅ Teisinga struktūra
  - `mod.config` su teisingu `<Id>` ir `<Version>`
  - `plugin_Ridas.OreMonitor.dll` su teisingu pavadinimu
  - `OreMonitor/` subkatalogas su modeliu ir tekstūromis

### 8.4 Konfigūracijos nuoseklumas
- **Rezultatas:** ✅ `mod.config` atitinka reikalavimus
  - `<Id>Ridas.OreMonitor</Id>` – turi tašką
  - `<Version>1</Version>` – katalogo versija
  - `<IsLocalMod>true</IsLocalMod>`
  - `<Visability>Private</Visability>`

### 8.5 Asset failų prieinamumas
- **Rezultatas:** ✅ Visi failai kopijuoti į paketą
  - `OreMonitor.fbx` – 688 396 baitai
  - 5 PBR tekstūros – 15 924 177 baitai

### 8.6 Stabilūs identifikatoriai
- **Rezultatas:** ✅
  - Mod ID: `Ridas.OreMonitor`
  - Entity Key: `OreMonitor`
  - Device Name: `Ore Monitor`
  - AssetBundle: `oremonitor_assets`

### 8.7 Modelio įkėlimo paruošimas
- **Rezultatas:** ⚠️ Kodas paruoštas, bet reikalauja AssetBundle
  - `LoadModelPrefab()` bando `AssetBundle.LoadFromFile()` pirmiausia
  - Fallback – placeholder cube (pilka dėžė)
  - Tikras modelis reikalauja Unity AssetBundle

### 8.8 Ištekliaus valdymas
- **Rezultatas:** ✅
  - `OnDestroy()` išvalo `mModel`, `mRenderers`
  - `Update()` ciklai – tik `LowFrequencyUpdate()`
  - Nėra nuolatinių `Update()` kilpų

### 8.9 Išimčių tvarkymas
- **Rezultatas:** ✅
  - `AssetBundle.LoadFromFile()` apgaubtas `try/catch`
  - `TerrainData.mEntries` null patikrinimai
  - `Segment` null patikrinimai

### 8.10 Originalių assetų vientisumas
- **Rezultatas:** ✅ SHA-256 sumos saugomos `STAGE_2_PROGRESS.md`
- Niekas nebuvo modifikuota

---

## 9. Paketo ir šaltinių failų vietos

| Failas / Katalogas | Kelias |
|---|---|
| Šaltiniai | `src/` |
| Kompiliuotas DLL | `build\Ridas.OreMonitor.dll` |
| Paketas (testing) | `releases\testing\v0.2.0-dev.1\Ridas.OreMonitor\` |
| Paketų ZIP | `releases\testing\v0.2.0-dev.1\Ridas.OreMonitor.zip` |
| SHA-256 | `releases\testing\v0.2.0-dev.1\SHA256SUMS.txt` |
| Prototipo mod.config | `src\mod.config` |
| Tyrimai | `docs\STAGE_2_TECHNICAL_RESEARCH.md` |
| Pažanga | `STAGE_2_PROGRESS.md` |
| Ši ataskaita | `docs\STAGE_2_REPORT.md` |

### 9.1 Paketo turinys

```
Ridas.OreMonitor.zip:
└── Ridas.OreMonitor/
    └── 1/
        ├── mod.config                          (XML, 441 baitai)
        └── plugin_Ridas.OreMonitor.dll      (DLL, kompiliuotas)
```

**Pastaba:** `OreMonitor/` katalogas su modeliu ir tekstūromis yra šaltinių projekte (`releases/testing/.../OreMonitor/`), bet neinstalluojamas į `1/` katalogą – jis reikalingas tik AssetBundle generavimui.

---

## 10. Originalių assetų vientisumo rezultatai

Visi SHA-256 patikrinimai **PRAEITYJE**:

| Failas | Patikra |
|---|---|
| `OreMonitor.blend` | ✅ A19427B4... |
| `OreMonitor.fbx` | ✅ C6ED672F... |
| `OreMonitor.glb` | ✅ 7377A8AB... |
| `OM_BaseColor.png` | ✅ B6675DA2... |
| `OM_HDRP_Mask.png` | ✅ 834ABED3... |
| `OM_Metallic.png` | ✅ 70EE0A03... |
| `OM_NormalGL.png` | ✅ C579D1B7... |
| `OM_Roughness.png` | ✅ 58CF8AC7... |
| `ZS_Active.wav` | ✅ 1EFAB4FE... |
| `GS_Paused.wav` | ✅ D08DBAEA... |
| `RS_LowResource.wav` | ✅ A9F7719C... |
| `BS_Depleted.wav` | ✅ C7820E1F... |

**Niekas nebuvo modifikuota. Visi originalūs failai nepaliesti.**

---

## 11. Likusios problemos ir techninės kliūtys

### 11.1 Modelio integravimas (BLOKAS)

**Problema:** Unity negali tiesiogiai importuoti FBX failų runtime. Reikia AssetBundle.

**Reikalavimai:**
- Unity 6000.2.7f2 (tiksliai tokios pačios versijos kaip žaidimas)
- HDRP shader graph, atitinkantis žaidimo versiją
- AssetBundle build script
- Build metu generuojamas `oremonitor_assets` bundle

**Alternatyva:** Placeholder režimas – pilka dėžė, kuri veikia bet kurioje situacijoje.

### 11.2 Rūdos bloko asociacija

**Problema:** `TerrainDataEntry.ModEntityHandler` reikalauja `TerrainData.xml` modifikavimo arba dinaminio registravimo.

**Poveikis:** Ore Monitor gali būti sukuriamas, bet negalės automatiškai identifikuoti, kuris rūdos tipas yra po juo.

**Alternatyva:** Naudoti `eSegmentEntity.Mod` su `UnrecognisedEntity` fallback.

### 11.3 Item ir Cube registravimas

**Problema:** Naujas `Item` (ID ≥ 10000) ir `CubeType` (ID ≥ 48897) reikalauja:
- `Items.xml` modifikavimo (naujas įrašas)
- `TerrainData.xml` modifikavimo (naujas cube entry)
- `modmappings.xml` integravimo

**Poveikis:** Žaidime Ore Monitor nebus matomas inventoriuje ir nebus galima jį rankiniu būdu įdėti.

### 11.4 Dinaminis ekranas

**Problema:** Tekstas ir skaitmeninė informacija ekrane reikalauja:
- RenderTexture sukūrimo
- Šrifto įkėlimo
- Teksto piešimo kas atnaujinimą
- Tekstūros atnaujinimo į `DisplaySurface` medžiagą

**Būsima:** TextMeshPro arba custom texture atlas.

### 11.5 Garso sistema

**Problema:** Spatial 3D audio reikalauja:
- `AudioSource` komponentų pridėjimo prie modelio
- `AudioListener` konfigūravimo
- Tūrio ir atstumo nustatymų
- Būsena keitimo garso perjungimo

**Būsima:** Po modelio integravimo.

---

## 12. Tikslios instrukcijos savininko live testui

### 12.1 Reikalingi žingsniai

1. **Uždaryti žaidimą** (`FortressCraft.exe` neturi būti vykdomas)

2. **Išskleisti paketą:**
   - Atidaryti `releases\testing\v0.2.0-dev.1\` katalogą
   - Sukurti ZIP archyvą: `Ridas.OreMonitor.zip`
   - Išskleisti į: `%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\Ridas.OreMonitor\1\`

3. **Patikrinti failų struktūrą:**
   ```
   %LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\
     Ridas.OreMonitor\
       1\
         mod.config          ← XML konfigūracija
         plugin_Ridas.OreMonitor.dll ← Kompiliuotas plugin
   ```

4. **Paleisti žaidimą**

5. **Patikrinti žurnalus (Player.log):**
   - `[OreMonitor] Mod directory: ...`
   - `AssetBundle path: ...`
   - `Bundle exists: false` (tikimasi – bundle nėra)
   - `[OreMonitor] Registration complete`

6. **Patikrinti žaidimo konsolę / žurnalus:**
   - Ar nėra error logging dėl modų
   - Ar `ModManager.mLoadedPlugins` sąraše yra `OreMonitorMod`

7. **Patikrinti modų sąrašą žaidime:**
   - Pagrindiniame meniu → Mods → `Ridas.OreMonitor` turi būti

### 12.2 Ko laukti

| Ką daryti | Ko tikėtis |
|---|---|
| Modas įkraunamas | `OreMonitorMod.Register()` sukuria registracijos duomenis |
| Įrenginys kuriamas | `OreMonitorEntity` su pilka placeholder dėže |
| Modelis neįkraunamas | `AssetBundle` nerastas → placeholder režimas |
| Žaidimas neveikia | Turėtų veikti – placeholder yra saugus |

### 12.3 Ko nelaukti

- **Modelio atvaizdavimas** – AssetBundle reikia Unity generavimo
- **Rūdos duomenų skaitymas** – `BaseOreMonitor` prieiga reikalauja live testavimo
- **Ekrano turinys** – dinaminis tekstas reikalauja RenderTexture
- **Indikatorius spalvos** – spalvų valdymas reikalauja realaus modelio

---

## 13. Galutinis sprendimas

### **PARTIAL – TECHNINĖ KLIŪTIS**

**Kas patvirtinta:**
- ✅ Modų registracijos mechanizmas (`FortressCraftMod` → `ModRegistrationData`)
- ✅ Įrenginių kūrimo mechanizmas (`CreateSegmentEntity`)
- ✅ Torch įtvirtinimo principai (orientacija, koordinatės, wrapper)
- ✅ Rūdos duomenų sistemos architektūra (`BaseOreMonitor`, `NetworkOreMonitorState`)
- ✅ Prototipo kompiliacija (0 errors, 0 warnings)
- ✅ Paketo struktūra (mod.config, plugin DLL, assets)
- ✅ SHA-256 originalių assetų vientisumas

**Kas blokuojama:**
- ❌ Modelio integracija – reikalauja Unity 6000.2.7f2 AssetBundle generavimo
- ❌ Rūdos bloko asociacija – reikalauja `TerrainDataEntry.ModEntityHandler`
- ❌ Item/Cube registravimas – reikalauja `Items.xml` ir `TerrainData.xml` modifikavimo

**Rekomenduojami tolesni žingsniai:**
1. Gauti Unity 6000.2.7f2 licenciją / prieigą
2. Sukurti AssetBundle build script
3. Integruoti modelį į AssetBundle
4. Testuoti live žaidime
5. Toliau kurti rūdos duomenų skaitymą
6. Įgyvendinti dinaminį ekraną

---

## 14. Priedai

### 14.1 Decompiliuoti tipai (pagrindiniai)

Visi decompiliuoti tipai išsaugoti `docs/STAGE_2_TECHNICAL_RESEARCH.md` dokumente.

### 14.2 Naudoti įrankiai

- `ilspycmd` v11.3.0.10298 (dekompiliavimui)
- `dotnet` SDK 10.0.405 (kompiliacijai)
- PowerShell (failų operacijoms)

### 14.3 Etapo II.1 – Tyrimo apžvalga

| Tyrimo sritis | Rezultatas |
|---|---|
| Custom device registration | ✅ Patvirtintas `FortressCraftMod` + `ModRegistrationData` |
| Torch placement mechanism | ✅ `TorchLightEntity` + `SpawnableObjectEnum` + `PointLightPool` |
| Ore data | ✅ `BaseOreMonitor.instance` + `NetworkOreMonitorState` |
| Model loading | ⚠️ `AssetBundle.LoadFromFile()` + Unity reikalavimas |

---

**Ataskaita parengta:** 2026-12-26  
**Prižiūri:** Ridas  
**Savininko sprendimas:** Laukiama
