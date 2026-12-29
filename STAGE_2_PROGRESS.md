# Ore Monitor · II etapo pažangos dokumentas

**Statusas:** TYRIMAS BAIGTAS · PROTOTIPAS KURIAMAS · 2026-12-26 · 0.2.0-dev.1

---

## 1. Atlikta

### 1.1 Preflight patikros
- [x] Nuskaityta `docs/STAGE_1_REPORT.md`
- [x] Nuskaita `docs/MODEL_SPECIFICATION.md`
- [x] Patikrinti 3D modelio failai (`OreMonitor.blend`, `.fbx`, `.glb`)
- [x] Patikrintos 5 PBR tekstūros (2048×2048 PNG)
- [x] Patikrinti 4 audio WAV failai
- [x] Nuskaita egzistuojančių skriptų sąrašas (`scripts/`)
- [x] Sugeneruoti SHA-256 visų originalių gaminių failų maišos

### 1.2 SHA-256 originalūs duomenys
| Failas | SHA-256 |
|---|---|
| `assets/models/OreMonitor.blend` | A19427B4731C820F59F5CDFEF67299A054DB9792CF06E66988345B454DAB9C14 |
| `assets/models/OreMonitor.fbx` | C6ED672F227AACA7E272D967CC6E6784FE6621ABED4F92A7787A3F9CC53C9787 |
| `assets/models/OreMonitor.glb` | 7377A8AB3F0CDB81C98DC8BA9DF2424292D2F3426B2CF15323E73B73FE5602C5 |
| `assets/textures/OM_BaseColor.png` | B6675DA20E5827E6ED4A38C1578B452DDFE085287229E5287195A16E5D2113B4 |
| `assets/textures/OM_HDRP_Mask.png` | 834ABED3A0DF0E7F92BAACF8385633AE4211A004F2C2E5F26B356B0CFA391D15 |
| `assets/textures/OM_Metallic.png` | 70EE0A038F96B16B8E0EA819C8E783D60D020BEFD59F4FA866B57DFD9354F66F |
| `assets/textures/OM_NormalGL.png` | C579D1B7134E506B7E8FAF2B97DFD94817F2B4E84936B2CC853546C0D1C7D2AD |
| `assets/textures/OM_Roughness.png` | 58CF8AC73F448198333019826B5058AB7B53BA56010263FA4CED1910A72D8F7C |
| `assets/audio/ZS_Active.wav` | 1EFAB4FE36C77256B1D7B9D1FA2C32BBD5D243664056EBD586EB5A55D51FB9A0 |
| `assets/audio/GS_Paused.wav` | D08DBAEA9931643B5A8EA31A58D2276AED693F38B67572161C32DF8BF419FC39 |
| `assets/audio/RS_LowResource.wav` | A9F7719CAB87217B9BC2C6BF5DE7CDC5853557511B9B999B4E48DF5F6D26E40E |
| `assets/audio/BS_Depleted.wav` | C7820E1F22E5BD74CEB0F88E394550255006810AC6FC59EFC1BD66987936B4F2 |

### 1.3 Etapo II.1 – Techniniai tyrimai
- [x] `FortressCraftMod` bazinės klasės dekompiliavimas (ilspycmd)
- [x] `ModRegistrationData` registracijos API tyrimas
- [x] `ModManager` modų įkėlimo mechanizmo tyrimas
- [x] `ModManager.CreateSegmentEntity` – naujų įrenginių kūrimo mechanizmas
- [x] `eSegmentEntity` visų standartinių įrenginių sąrašas
- [x] `SpawnableObjectEnum` – visų spawnable objektų sąrašas
- [x] `TorchLightEntity` – žibalinio žvakės įtvirtinimo mechanizmas
- [x] `BaseOreMonitor` – rūdos duomenų stebėjimo sistema
- [x] `OreExtractor` – išgrynojimo būsenos ir duomenys
- [x] `NetworkOreMonitorState` – tinklo būsenos formatas
- [x] `ModMappings` – naujų ID priskyrimas (Item: 10000+, Cube: 48897+, Mob: 1+)
- [x] `SegmentEntity` ir `UnrecognisedEntity` – mod įrenginių saugojimas
- [x] `TerrainDataEntry.ModEntityHandler` – rūdos blokų asociacija
- [x] `GameObjectWrapper` – išdėstymo padėties valdymas
- [x] `SpawnableObjectManagerScript` – prefabų generavimas
- [x] `ModItemActionParameters` / `ModItemActionResults`
- [x] `eGameObjectWrapperType` – tipo enum

### 1.4 Etapo II.2 – Prototipo kūrimas
- [x] `src/` aplanko struktūra sukurta
- [x] `build/`, `tests/`, `releases/testing/` aplankai sukurta
- [x] `OreMonitor.csproj` sukurta su 17 assembly nuorodomis
- [x] `OreMonitorMod.cs` pagrindinė mod klasė (243 eilutės)
- [x] `OreMonitorEntity.cs` segment entity klasė (287 eilutės)
- [x] `OreMonitorData.cs` duomenų struktūros (132 eilutės)
- [x] `OreMonitorPlacement.cs` išdėstymo validacija (172 eilutės)
- [x] `OreMonitorCustomData.cs` custom registracijos duomenys (81 eilutės)
- [x] `mod.config` sukonfigūruota
- [x] Build sėkmingas: 0 warning, 0 error (17 920 baitų DLL)
- [x] Eksperimentinis mod paketas sukurtas `releases/testing/v0.2.0-dev.1/`
- [x] `STAGE_2_PROGRESS.md` sukurtas ir atnaujintas
- [x] `STAGE_2_TECHNICAL_RESEARCH.md` sukurtas (400+ eilučių)
- [x] `STAGE_2_REPORT.md` sukurtas (Lietuvių kalba, 14 skyriai)
- [x] SHA-256 patikros visoms paketo failams

---

## 2. Patvirtinti techniniai faktai

### 2.1 Modų įkėlimas
- Modų katalogas: `%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\<ModId>\<version>\`
- Konfigūracija: `mod.config` (XML, `<ModConfiguration>` šaknis)
- Pluginas: `plugin_<ModId>.dll` (glob pattern `plugin_*.dll`)
- Mod ID turi tašką: `Ridas.OreMonitor`
- Versija mod config'e visada `1` (katalogo pavadinimas)

### 2.2 Modų registracija
- `FortressCraftMod` : `MonoBehaviour`
- `Register()` → `ModRegistrationData`
- `ModRegistrationData.RegisterEntityHandler(string key)` – custom entity raktas
- `ModRegistrationData.RegisterEntityHandler(eSegmentEntity type)` – standartinio tipo override
- `ModRegistrationData.RegisterEntityUI(string key, BaseMachineWindow)` – mašinos langas
- `ModRegistrationData.RegisterOreGeneration(ModCustomOreGenerationParams)` – rūdos generavimas

### 2.3 Įrenginių kūrimas
- `ModManager.CreateSegmentEntity()` – pagrindinis kūrimo taškas
- Jei `entityType != eSegmentEntity.Mod` → `mOverrideSegmentEntityHandlers[(int)entityType]`
- Jei `entityType == eSegmentEntity.Mod` → ieško `TerrainDataEntry[cube].ModEntityHandler`
- Modų `CreateSegmentEntity(parameters, results)` perrašomas

### 2.4 Žvakės įtvirtinimas
- `TorchLightEntity` : `MonoBehaviour`
- `SpawnableObjectEnum.TorchFloor / TorchWall / TorchRoof`
- `StartPlacedTorch()` → `SpawnableObjectScript` per `GameObjectWrapper`
- `EntityManager.RegisterTorch(this)`
- `PointLightPool` – šviesos valdymas

### 2.5 Rūdos duomenys
- `BaseOreMonitor.instance` – statinis egzempliorius
- `BaseOreMonitor.Observe(WaypointMachine analyser, OreExtractor extractor, int chart, long remaining, long peak)`
- `OreExtractor` turi: `State`, `OreType`, `DrillRate`, `MonitorOreRemoved`, `MonitorConfiguredDepletionRate`
- 31 rūdos tipo (chart 0–30)
- `NetworkOreMonitorState.Row` → `Count, Offline, Depleted, Remaining, Peak, NextDepletionMinutes`

---

## 3. Likę darbai

### 3.1 Modelio integracija (reikalauja Unity)
- [ ] FBX/GLB importo patikrinimas Unity
- [ ] AssetBundle generavimas HDRP medžiagoms
- [ ] Koordinatės sistemos suderinamumas
- [ ] HDRP medžiagų konfigūravimas

### 3.2 Gyvo testavimo reikalavimai
- [ ] Žaidimo paleidimas (savininko autorizacija)
- [ ] Mod instaliavimas į Mods aplanką
- [ ] Išdėstymo testavimas
- [ ] Modelio rodomumas
- [ ] Išdėlymo pašalinimas
- [ ] Išsaugojimo/kraunimo testas

### 3.3 Tolimesni žingsniai
- [ ] Rūdos blokų prieigos patikrinimas
- [ ] Dinaminio ekrano atvaizdavimas
- [ ] Indikatorius spalvų valdymas
- [ ] Rūdos duomenų skaitymas
- [ ] Garso sistemos integracija
- [ ] Galios ir ampetės sistema

---

## 4. Techninės kliūtys

1. **Modelio importavimas**: Reikia Unity 6000.2.7f2 arba AssetBundle generavimo įrankio. FBX neįkeliamas tiesiogiai Unity runtime.
2. **Rūdos blokų prieiga**: `TerrainDataEntry.ModEntityHandler` reikalauja `TerrainData.xml` papildymo arba dinaminio registravimo.
3. **Custom Cube Type**: `ModMappings.NextFreeCubeType = 48897` – naujas cube tipas reikalauja `modmappings.xml` integracijos.
4. **Item Registration**: `ModMappings.NextFreeItemId = 10000` – naujas item reikalauja `Items.xml` integracijos.

---

## 5. Saugos patikros
- [x] Žaidimas neįkeltas
- [x] Steam neįkeltas
- [x] Unity Editor neįkeltas
- [x] Originalūs failai nepaliesti
- [x] SHA-256 sumos išsaugotos
- [x] Žaidimo modų aplankas nepaliestas (žaidimas išjungtas)
- [x] Kiti projektai nepaliesti
