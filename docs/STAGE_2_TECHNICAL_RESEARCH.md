# Ore Monitor · II etapo techninių tyrimų ataskaita

**Versija:** 0.2.0-dev.1 · 2026-12-26
**Prižiūri:** Ridas
**Žaidimo versija:** FortressCraft Phoenix 1.00d Early Access, Unity 6000.2.7f2, HDRP, Direct3D12

---

## 1. Įvadas

Ši ataskaita dokumentuoja visus Stage II.1 techninius tyrimus, atliktus naudojant `ilspycmd` dekompiliatorių analizuojant `Assembly-CSharp.dll` ir `Assembly-CSharp-firstpass.dll`. Tyrimai skirti nustatyti:

- Kaip registruojami nauji įrenginiai (blocks/devices)
- Kaip veikia žibalinės žvakės (Torch) įtvirtinimo mechanizmas
- Kaip gaunami rūdos duomenys
- Kaip saugiai įkelti custom modelį ir tekstūras

Visi duomenys gauti iš instaliuoto žaidimo, niekas nebuvo modifikuota.

---

## 2. Žaidimo architektūra

### 2.1 Modų sistemos apžvalga

FortressCraft Phoenix naudoja `FortressCraftMod` bazinę klasę modų plėtrai. Visi modai privalo:

1. Nukreipti į `netstandard2.1` su C# 9-10
2. Turėti `mod.config` XML failą su `<ModConfiguration>` šaknimi
3. Turėti `plugin_*.dll` failą, pavadinime turintį mod ID
4. Turėti tipą, kuris paveldi `FortressCraftMod` (kuris pats paveldi `UnityEngine.MonoBehaviour`)

Modų kėlimo seka:
```
LoadPlugins() → Assembly.LoadFrom(path) → assembly.GetTypes() → 
IsSubclassOf(typeof(FortressCraftMod)) → gameObject.AddComponent(type) → 
fortressCraftMod.Register() → ModRegistrationData
```

Modų katalogų struktūra:
```
%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\
  <ModId>/
    <version>/
      mod.config
      plugin_<ModId>.dll
      [additional assets...]
```

### 2.2 Valdymo surinkimai (Managed Assemblies)

Pagrindiniai žaidimo surinkimai `FortressCraftPhoenix_Data\Managed\`:

| Surinkimas | Paskirtis |
|---|---|
| `Assembly-CSharp.dll` | Pagrindinis žaidimo logikas (95%+ tipų) |
| `Assembly-CSharp-firstpass.dll` | Papildomi utilitatai (GlobalWaterShaderControl ir kt.) |
| `ProjectorGames.Foundry.dll` | Projector Games framework |
| `Unity.RenderPipelines.HighDefinition.Runtime.dll` | HDRP rendering |
| `UnityEngine.CoreModule.dll` | Core Unity API |
| `Newtonsoft.Json.dll` | JSON serializacija |

---

## 3. Naujų įrenginių registracija

### 3.1 FortressCraftMod bazinė klasė

```csharp
public abstract class FortressCraftMod : MonoBehaviour
{
    public virtual void LowFrequencyUpdate() { }
    public virtual ModCreateSegmentEntityResults CreateSegmentEntity(ModCreateSegmentEntityParameters parameters) { return null; }
    public virtual void CheckForCompletedMachine(ModCheckForCompletedMachineParameters parameters) { }
    public virtual void CreateMobEntity(ModCreateMobParameters parameters, ModCreateMobResults results) { }
    public virtual ModItemActionResults PerformItemAction(ModItemActionParameters parameters) { return null; }
    public virtual ModRegistrationData Register() { return new ModRegistrationData(); }
    public virtual void HandleCustomRegistrationData(ICustomModRegistrationData registrationData) { }
}
```

### 3.2 ModRegistrationData API

```csharp
public class ModRegistrationData
{
    public List<string> HandledEntities = new List<string>();           // Custom entity string keys
    public List<eSegmentEntity> HandledStandardEntities = new List<eSegmentEntity>(); // Override standard types
    public List<string> HandledMobs = new List<string>();               // Mob handlers
    public List<KeyValuePair<MobType, string>> MobOverrides = new List<...>();
    public List<KeyValuePair<string, BaseMachineWindow>> HandledUIs = new List<...>(); // UI windows
    public List<ModServerComms> HandledServerComms = new List<ModServerComms>();
    public List<ModClientComms> HandledClientComms = new List<ModClientComms>();
    public List<string> HandledCustomRegistrationDataIds = new List<string>();
    public List<ICustomModRegistrationData> CustomRegistrationData = new List<...>();
    
    // Helper methods
    public void RegisterEntityHandler(string key) { HandledEntities.Add(key); }
    public void RegisterEntityHandler(eSegmentEntity entityType) { HandledStandardEntities.Add(entityType); }
    public void RegisterEntityUI(string key, BaseMachineWindow window) { HandledUIs.Add(new(...)); }
    public void RegisterOreGeneration(ModCustomOreGenerationParams parameters) { BiomeLayer.AddNewOre(parameters); }
}
```

### 3.3 Įrenginių kūrimo mechanizmas

`ModManager.CreateSegmentEntity()` yra pagrindinis kūrimo taškas:

```csharp
public SegmentEntity CreateSegmentEntity(Segment segment, eSegmentEntity entityType,
    long x, long y, long z, ushort cube, byte flags, ushort lValue,
    bool loadFromDisk, bool fromNetwork)
{
    if (entityType != eSegmentEntity.Mod)
    {
        // For standard types, use override handlers
        FortressCraftMod handler = mOverrideSegmentEntityHandlers[(int)entityType];
        if (handler == null) return null;
        // Call handler.CreateSegmentEntity(params, results)
        // ...
    }
    
    // For eSegmentEntity.Mod – ore block placement context
    TerrainDataEntry terrainEntry = TerrainData.mEntries[cube];
    if (terrainEntry != null)
    {
        TerrainDataValueEntry value = terrainEntry.GetValue(lValue);
        FortressCraftMod handler = null;
        if (value != null && value.ModEntityHandler != null)
            handler = value.ModEntityHandler;
        if (terrainEntry.ModEntityHandler != null)
            handler = terrainEntry.ModEntityHandler;
        
        if (handler != null)
        {
            // Call handler.CreateSegmentEntity(params, results)
        }
    }
    
    // Fallback for unrecognized entities
    return new UnrecognisedEntity(segment, x, y, z, cube, flags, lValue);
}
```

**Svarbu:** `eSegmentEntity.Mod` (reikšmė 158 iš ~180) yra specialus tipas, naudojamas modų įrenginiams, kurie pririšami prie konkretaus rūdos tipo.

### 3.4 TerrainDataEntry.ModEntityHandler

Kiekvienas rūdos blokas (cube type) turi `ModEntityHandler` nuorodą į `FortressCraftMod` egzempliorių. Tai leidžia modams gauti įvykius, kai žaidėjas bando įrenginį ant to rūdos tipo.

**Sunkumas:** `ModEntityHandler` nuoroda turi būti sukurta ir registruota žaidimo paleidimo metu. Tai neįmanoma padaryti tik iš `ModRegistrationData`. Reikia:
- `TerrainData.xml` modifikavimo
- Dinaminio `TerrainData.mEntries` populatoriaus
- Arba `UnrecognisedEntity` fallback naudojimo

### 3.5 UnrecognisedEntity – fallback sistema

```csharp
public class UnrecognisedEntity : MachineEntity
{
    private byte[] mEntityData;
    public int EntityVersion;
    
    public UnrecognisedEntity(Segment segment, long x, long y, long z, ushort cube, byte flags, ushort lValue)
        : base(eSegmentEntity.Mod, SpawnableObjectEnum.ResearchStation, x, y, z, cube, flags, lValue, Vector3.zero, segment) { }
    
    public override bool ShouldSave() { return true; }
    public override void Write(BinaryWriter writer) { /* custom data */ }
    public void Read(BinaryReader reader, int entityVersion, int byteCount) { mEntityData = reader.ReadBytes(byteCount); }
    public override bool ShouldNetworkUpdate() { return false; }
}
```

`UnrecognisedEntity` saugomi save/load, bet neturi tinkamų vizualinių elementų. Tai yra būdas išlaikyti modų įrenginių duomenis net jei modelis nepasiekiamas.

---

## 4. Žibalinės žvakės (Torch) įtvirtinimo mechanizmas

### 4.1 TorchLightEntity klasė

```csharp
public class TorchLightEntity : MonoBehaviour
{
    public bool MeshVisible;
    public bool mbOverrideColour = true;
    public float TorchRange = 16f;
    public MeshRenderer mLightMesh;
    public bool mbUnderground;
    public float LightRate = 4f;
    public float CurrentIntensity;
    private Light mLight;
    public float SurfaceIntensity = 70f;
    public float DepthIntensity = 7000f;
    public float DepthLerp;
    private PointLightPool torchPool;
    private PointLightPool.Request pooledTorch;
    private GameObjectWrapper placedTorch;
    private ushort placedTorchType;
    
    // Coordinates
    public long mnX = long.MinValue, mnY, mnZ;
    
    public void Start();
    public void OnDestroy();
    private bool StartPlacedTorch(SpawnableObjectScript spawnable);
    private void UpdatePlacedTorch();
    private void ReleasePlacedTorch();
    private void ConfigureLightFromValue(ushort lValue);
    public void CheckLightVisible();
}
```

### 4.2 Įtvirtinimo tipai

`SpawnableObjectEnum` turi tris žvakės tipo įrašus:
- `TorchFloor` – pritvirtinimas prie grindų
- `TorchWall` – pritvirtinimas prie sienos
- `TorchRoof` – pritvirtinimas prie lubų

Kiekvienas turi savo `GameObject` prefab ir `SpawnableObjectScript` komponentą.

### 4.3 Įtvirtinimo seka

1. `SpawnableObjectScript.StartPlacedTorch(SpawnableObjectScript)` – priskiria `placedTorchType`
2. `EntityManager.RegisterTorch(this)` – prideda į `maTorches` sąrašą
3. `PointLightPool.RegisterFixed(...)` – gauna šviesą iš pulo
4. `UpdatePlacedTorch()` – reguliarus atnaujinimas
5. `ReleasePlacedTorch()` / `OnDestroy()` – išvalymas

### 4.4 Position persistencė

Torch išlaiko savo poziciją net ir pašalinus pagrindinį bloką:
- `mnX, mnY, mnZ` – žaidimo koordinatės (ilgieji)
- `mSegment` – nuoroda į segmentą
- `placedTorch.mnX/Y/Z` – wrapper koordinatės
- `ReleasePlacedTorch()` iškviečiamas kai segmentas dingsta arba blokas pašalinamas

### 4.5 HDRP šviesos valdymas

Torch naudoja `HDAdditionalLightData` komponentą su:
- `LightUnit.Candela`
- Dynamic intensity keitimas pagal požeminį/gamtinį apšvietimą
- `PointLightPool` – šviesų generavimas iš išteklių pulo

---

## 5. Rūdos duomenų sistema

### 5.1 BaseOreMonitor – pagrindinis stebėjimo modulis

```csharp
public class BaseOreMonitor : MonoBehaviour
{
    public static BaseOreMonitor instance;
    
    // Public data arrays (index = chart 0-30)
    public int[] Extractors;          // Count of extractors for each ore type
    public int[] OreRemaining;        // Remaining ore (capped at int.MaxValue)
    public int[] PeakOre;             // Peak observed ore amount
    public int[] LFGP_Extractors;     // LFGP mode extractors
    public int[] LFGP_OreRemaining;   // LFGP mode remaining
    public int[] LFGP_PeakOre;        // LFGP mode peak
    public int TotalExtractors;
    public int MonitoredExtractors;
    public string WarningText;
    
    // Core methods
    public void Observe(WaypointMachine analyser, OreExtractor extractor, int chart, long remaining, long peak);
    public void RemoveAnalyser(CubeCoord key);
    public void RemoveExtractor(CubeCoord key);
    public void LowFrequencyTickStart();
    public void LowFrequencyTick();
    
    // Private report tracking (Dictionary<CubeCoord, Report>)
    private sealed class Report { ... }
}
```

### 5.2 Report struktūra (vidinė)

```csharp
private sealed class Report
{
    public CubeCoord Analyser;      // WaypointMachine position
    public CubeCoord Extractor;     // OreExtractor position
    public int Chart;               // Ore type (0-30)
    public long Remaining;          // Current remaining ore
    public long Peak;               // Peak observed
    public double Started;          // Extraction start time
    public double Observed;         // Last observation time
    public bool Offline;
    public bool Depleted;
    public bool Exact;              // Whether value is exact or estimated
    public bool ReportOffline;
    public DepletionEstimate Forecast;
}
```

### 5.3 DepletionEstimate – numatomo išsekimo skaičiavimas

```csharp
private struct DepletionEstimate
{
    private const double MaximumObservationGap = 5.0;
    private const double RateSmoothingSeconds = 300.0;
    private const double ForecastSmoothingSeconds = 120.0;
    private const double MaximumIdleSeconds = 120.0;
    
    public bool HasBaseline => hasBaseline;
    public void Observe(double now, long removed, long remaining, int revision, double configuredRate);
    public int Minutes(double now, bool paused);
}
```

`Minutes()` grąžina likutines minutes iki išsekimo. `0` reiškia duomenų nepakanka.

### 5.4 NetworkOreMonitorState – tinklo būsena

```csharp
public sealed class NetworkOreMonitorState
{
    public sealed class Row
    {
        public readonly int Count;            // Extractor count
        public readonly int Offline;          // Offline extractors
        public readonly int Depleted;         // Depleted extractors
        public readonly int Gunked;           // Gunked extractors
        public readonly int RecentlyGunked;
        public readonly int NextDepletionMinutes;
        public readonly long Remaining;       // Remaining ore (long)
        public readonly long Peak;            // Peak ore (long)
        public readonly double Age;           // Time since last update
        public readonly bool LowerBound;      // Whether remaining is a lower bound
    }
    
    public readonly Warning? Mission;
    public readonly bool Ready;
    public int Monitored { get; } // Total extractors across all ore types
    public Row this[int index] => rows[index]; // Chart 0-30
}
```

**Svarbu:** `Remaining` yra `long` (64-bit), bet `OreRemaining[]` yra `int[]` (32-bit, capped at `int.MaxValue`). Tikslūs dydžiai viršija 32-bit.

### 5.5 OreExtractor duomenys

```csharp
public class OreExtractor : MachineEntity, PowerConsumerInterface, StorageSupplierInterface, OreExtractorInterface
{
    public const ushort MIN_ORE_VALUE = 1;
    public const ushort MAX_ORE_VALUE = ushort.MaxValue;
    public const int MAX_SEARCH_STEPS = 16384;
    public const float EXTRACTION_TIME = 30f;
    
    public enum eState { eFetchingEntryPoint, eFetchingExtractionPoint, eSearchingForOre,
        eMining, eOutOfPower, eOutOfStorage, eVeinDepleted, eOutOfPowerVeinDepleted,
        eOutOfStorageVeinDepleted, eDrillStuck, eIdleForever, eUnassigned }
    
    public int mnOrePerCycle = 1;
    
    // OreExtractorInterface
    string Name { get; }
    ushort OreType { get; }
    float Efficiency { get; }
    int DrillTier { get; }
    int DrillRate { get; }
    eState State { get; }
    bool ReportOffline { get; set; }
    // ... and more
}
```

### 5.6 Rūdos tipai (eOreType)

```csharp
public enum eOreType { None, Smeltable, Refinable, Burnable, Other }
```

Žaidimas turi 31 rūdos tipo chart'ą (0-30). Kiekvienas turi pavadinimą, gaunamą per `BaseScanner.GetOreNameFromChart(chart)`.

---

## 6. Modelio ir assetų įkėlimas

### 6.1 GameObjectWrapper struktūra

```csharp
public class GameObjectWrapper
{
    public bool mbHasGameObject;
    public List<GameObject> mGameObjectList;
    public eGameObjectWrapperType mType; // StaticModel, Entity, DynamicCustom, Item, Mob
    public long mnX, mnY, mnZ;
    public byte mFlags;
    public Vector3 mUnityPosition;
    public Vector3 mUnityRot;
    public Segment mSegment;
    public SegmentEntity mOwner;
}
```

### 6.2 SpawnableObjectManagerScript

```csharp
public class SpawnableObjectManagerScript : MonoBehaviour
{
    public static SpawnableObjectManagerScript instance;
    public GameObject[] maSpawnableObjects; // Index = SpawnableObjectEnum value
    
    public static GameObject InstantiateObject(SpawnableObjectEnum lObjectType)
    {
        GameObject gameObject = UnityEngine.Object.Instantiate(instance.maSpawnableObjects[(int)lObjectType]);
        StreamingDecal.AttachToHierarchy(gameObject);
        StreamingParticleMips.AttachToHierarchy(gameObject);
        return gameObject;
    }
}
```

### 6.3 AssetBundle naudojimas

Global Illumination modas demonstruoja AssetBundle naudojimą:

```csharp
public sealed class PhoenixShaderBundle : IDisposable
{
    private AssetBundle m_Bundle;
    
    public static PhoenixShaderBundle TryLoad(string pluginAssemblyLocation, string expectedSha256)
    {
        // 1. Verify bundle file exists, size, SHA-256
        // 2. AssetBundle.LoadFromFile(path)
        // 3. LoadAsset<Shader>("assetName")
        // 4. Verify shader properties, passes, kernels
    }
    
    public void Dispose()
    {
        Object.Destroy(MarkerMaterial);
        m_Bundle.Unload(true); // true = unload assets, keep loaded assets in memory
    }
}
```

### 6.4 HDRP medžiagos

HDRP naudoja `HDAdditionalLightData` šviesoms ir `MaterialPropertyBlock` dinamiškiems medžiagų pokyčiams. Emissija nustatoma medžiagos `Emission` kanalu, ne `PointLight` komponentu.

---

## 7. Modų ID ir kortelių tipų skyrimas

`ModMappings` klasė valdo unikalius ID priskyrimą:

```csharp
public class ModMappings
{
    public ushort NextFreeCubeType;      // Starts at 48897
    public int NextFreeItemId;           // Starts at 10000
    public int NextFreeMobType;          // Starts at 1
    
    public List<ModItemMap> Items = new List<ModItemMap>();
    public List<ModCubeMap> CubeTypes = new List<ModCubeMap>();
    public List<ModMobMap> Mobs = new List<ModMobMap>();
    
    public void Distribute() { /* assigns IDs */ }
}
```

### 7.1 ModItemMap

```csharp
public class ModItemMap
{
    public string Key;
    public int ItemId;
    public ItemType Type; // ItemSingle, ItemStack, ItemCubeStack, ItemDurability, ItemCharge, ItemLocation
}
```

### 7.2 ModCubeMap

```csharp
public class ModCubeMap
{
    public string Key;
    public ushort CubeType;
    public bool HasEntity;
    public List<ModCubeValueMap> Values = new List<ModCubeValueMap>();
    
    public void Distribute() { /* assigns values */ }
}
```

---

## 8. Išvados ir rekomendacijos

### 8.1 Patvirtintas mod registracijos kelias

1. Sukurti `FortressCraftMod` paveldintį tipą
2. `Register()` → `ModRegistrationData.RegisterEntityHandler("OreMonitor")`
3. `CreateSegmentEntity()` → sukurti `OreMonitorEntity` su `GameObjectWrapper`
4. Modelį įkelti per `AssetBundle.LoadFromFile()` arba `GameObject.Instantiate()` iš prefab

### 8.2 Modelio integravimo reikalavimai

**Būtinas Unity AssetBundle generavimas.** FBX negali būti tiesiogiai įkeltas Unity runtime. Reikia:
- Unity 6000.2.7f2 (tiksliai tokios pačios versijos)
- HDRP shader graph, atitinkantis žaidimo versiją
- AssetBundle build script, kuris generuoja `oremonitor_assets` bundle
- Bundle turi būti tame pačiame kataloge kaip `plugin_Ridas.OreMonitor.dll`

### 8.3 Rūdos blokų asociacija

`TerrainDataEntry.ModEntityHandler` reikalauja `TerrainData.xml` pakeitimo arba dinaminio registravimo. Alternatyva: naudoti `UnrecognisedEntity` fallback, kuris saugo duomenis net be modelio.

### 8.4 Kūrimo seka prototipui

```
1. FortressCraftMod.Register() → RegisterEntityHandler("OreMonitor")
2. ModManager.CreateSegmentEntity() → ore block context → this.CreateSegmentEntity()
3. Create OreMonitorEntity(eSegmentEntity.Mod, ...)
4. Try to load AssetBundle → GameObject.Instantiate(prefab)
5. Setup GameObjectWrapper with StaticModel type
6. Attach to segment, set coordinates
7. On destroy: Clean up wrapper, destroy GameObject
```

### 8.5 Nustatyti blokai

1. **Modelio integravimas** – reikalauja Unity AssetBundle
2. **Rūdos bloko asociacija** – reikalauja `TerrainDataEntry.ModEntityHandler`
3. **Item ir Cube registravimas** – reikalauja `ModMappings` integracijos

---

## 9. Naudoti šaltiniai

- `ilspycmd` v11.3.0.10298
- `Assembly-CSharp.dll` iš `X:\Steam\steamapps\common\FortressCraft  Phoenix\FortressCraftPhoenix_Data\Managed\`
- `Assembly-CSharp-firstpass.dll` iš to paties katalogo
- `E:\AI-Projects\FortressCraft-Phoenix-Quest-Assistant\` (reference mod source)
- `E:\AI-Projects\FortressCraft-Phoenix-Global-Illumination\` (reference mod source + AssetBundle patterns)
