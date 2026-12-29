# „FortressCraft Phoenix“ · Ore Monitor · III.R1

**Ridui ir „ChatGPT“ · 2026-12-27 · Ridas.OreMonitor · 0.3.0-dev.4**

**READY FOR OWNER LIVE TEST** – eksperimentinis leidimas pirmajam rankiniam bandymui **naujame vietiniame „Survival“ pasaulyje**. Žaidime dar neišbandytas. Pirmiausia patikrink, ar atsiranda receptas, ar matosi tikrasis modelis ir ar tą patį daiktą galima atgauti.

[Įdiegimas, bandymas ir pašalinimas](../releases/testing/v0.3.0-dev.4/OWNER_INSTRUCTIONS_LT.md) · [10 kadrų ir etalonų galerija](STAGE_3_RECOVERY_GALLERY.html) · [27 išskleisto paketo patikros](../logs/R1/extracted-native.log) · [D3D12 žurnalas](../logs/R1/visual05.log)

## Paketas

```text
E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\testing\v0.3.0-dev.4\Ridas.OreMonitor-0.3.0-dev.4.zip
E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\v0.3.0-dev.4\Ridas.OreMonitor-0.3.0-dev.4.zip
```

Abiejose vietose tas pats **26 796 905 baitų ZIP**. Pakanka vienos kopijos. SHA-256 yra `CFE8483CADAB603663F0C28C3E8D36B78D04FCF27DA1B550E2AA2C492440C513`. Greta yra `SHA256SUMS.txt`, `CHANGELOG.md` ir `OWNER_INSTRUCTIONS_LT.md`. Patikrinau abiejų katalogų kontrolines sumas. ZIP išskleidžiau į atskirą bandymo katalogą ir palyginau visus [aštuonis failus](../logs/R1/packaged-files.sha256). Žaidimo bibliotekų, originalių modelių šaltinių, garsų ir kūrimo failų ZIP viduje nėra.

## Ką radau ankstesniame darbe

Peržiūrėjau I etapo specifikaciją, ataskaitą ir „Blender“ kadrus, II etapo tyrimą, ataskaitą, C# ir projekto konfigūraciją, II ir III eigos dokumentus, III ataskaitą, eilę, galutinę suvestinę, redaktoriaus scenarijus, žurnalus, išlikusius rinkinius ir dev.3 instrukcijas. Ankstesnėse III.1–III.5 išvadose liko nesėkmingų ir neatliktų patikrų. Dev.3 sėkmingas kompiliavimas jų neišsprendė.

| Ankstesnis rezultatas | III.R1 patikra ir pataisa |
|---|---|
| „HDRP“ kūrimas naudojo „Standard“. Pakeistas šešėliuoklio pavadinimas pilko pakaitalo kode. | Senas projektas neturėjo HDRP paketo, veikė „Gamma“ režimu. „Unity“ įkėlė dev.1, abi dev.2 kopijas ir dev.3 su „Standard“. Naujos medžiagos sukurtos iš tikro „HDRP/Lit“. Pilko pakaitalo ir URP kelio aktyviame kode nebeliko. |
| Sprendimas pagal failo dydį ir medžiagų GUID. | Patikrinti realūs adresai, priklausomi objektai, priskyrimai, šešėliuoklio palaikymas, tekstūros, egzempliorių geometrija ir GPU kadrai. |
| Devyni „balti“ kadrai. | Visų devynių senų PNG kiekvienas pikselis yra RGB (205, 205, 205). Ankstesnis „batch_render2.log“ rodo „NullGfxDevice“. Be to, importo mastelis buvo 0,001. Senų vaizdų nekeičiau. |
| Neužregistruotas daiktas. Tuščios rūdos žymos, leidimas pagal iškasamą kiekį, kryptis visada aukštyn. | Native XML registruoja daiktą, bloką ir receptą. Tikrinama pasirinkta rūda, paviršiaus kryptis ir gretimas langelis. |
| Registruotas nedalomas raktas OreMonitor, tikrintas vien bloko reikšmės apdorojimas, imituota tyrimų stotis. | Dabar registruojamas tik vardinis bloko raktas Ridas.OreMonitor.Block. SegmentEntity valdo savą modelį, nesinaudoja kitos mašinos objektu. |
| Kiekvienam įrenginiui kartotas įkėlimas, long koordinatės verstos į float, šalinimas nepilnas. | Vienas rinkinys įskiepiui, koordinatės per žaidimo GetCoordsToUnity, scenos kūrimas ir sunaikinimas „Unity“ gijoje. |
| Dev.3 instrukcijos siūlė netinkamą katalogą, „BepInEx“ žurnalą ir neteisingai teigė, kad pasaulio duomenys nesikeis. | Naudojamas vietinis modų įkėliklis, „Player.log“ ir atskiras pasaulis. Jo modų susiejimai gali išlikti ir po išmontavimo. |

**Panaudota pakartotinai.** Patvirtintas modelis, visa geometrija, penki originalūs PNG, I etapo studijos apšvietimas piktogramoms, kortelės generatorius, esamas „Unity“ projektas, C# projektas, įskiepio identifikatoriai ir įėjimo taškai. Išlaikytos senos darbo kopijos `backups/R1`. Perrašyta neveikusi registracijos, tvirtinimo, modelio gyvavimo ciklo ir redaktoriaus medžiagų bei kadrų kūrimo dalis. Nebaigtų statistikos ir CustomData ruošinių nebėra kompiliuojamuose failuose.

## Aplinka, rinkiniai ir HDRP

[Patikrinta aplinka](../logs/R1/environment.json) – „Windows 11 Pro“, „FortressCraft Phoenix“ 1.00d Early Access iš HUDManager, vienoda žaidėjo ir redaktoriaus 6000.2.7f2 revizija 2b518236b676, RTX 4090, 24 564 MiB. Ankstesnis žaidimo žurnalas patvirtina D3D12, o šio darbo įrodymas yra atskira redaktoriaus D3D12 sesija. Žaidimo HDRP DLL produkto versija 0.0.0.0. Joje esantis šaltinio paketo identifikatorius `com.unity.render-pipelines.high-definition@01f8b51ba9fc` sutapo su redaktoriaus paketu, kurio package.json nurodo **17.2.0**.

| Rinkinys | Baitai | Nustatyta |
|---|---:|---|
| dev.1 | 10 339 940 | Įkeltos 13 dalių. Ekranui, stiklui ir indikatoriams teko ta pati Main medžiaga. |
| Tarpinis dev.2 kūrimas | apie 271,7 KiB | batch_build_hdrp6.log rodo 0 KiB tekstūrų, 747,6 KiB FBX, septynias medžiagas ir integruotą šešėliuoklį. Tarpinis failas tarp išlikusių kopijų nerastas. |
| Išlikusios dev.2 ir dev.3 | 10 346 742 kiekvienas | Abi dev.2 kopijos ir dev.3 sutampa baitų lygmeniu. batch_build_hdrp7.log jau yra 53,3 MiB nesuspaustų tekstūrų. Įkėlus rastos BaseColor, NormalGL ir Metallic nuorodos, naudojamas „Standard“. |
| dev.4 | 32 079 094 | LZ4, HDRP/Lit, 7 medžiagos, 5 PBR tekstūros ir 2880 × 1760 statinis DEMO ekranas. Nėra priklausomybių nuo kitų rinkinių. |

Mažas tarpinis failas gautas neįtraukus tekstūrų į priklausomybių grandinę. Vėlesnis scenarijus jas vėl priskyrė. Dydžio sumažėjimas neatspindėjo optimizavimo. [Senų rinkinių įkėlimas](../logs/R1/preflight.log) ir [naujo kūrimo žurnalas](../logs/R1/build01.log) atskiria šiuos rezultatus.

Tik skaitymui peržiūrėtas „FortressCraft-Phoenix-Global-Illumination“ `src/shaders/loader/PhoenixShaderBundle.cs` ir jo kūrimo manifestas. Pritaikytos vieno savininko, SHA-256, tikslaus adreso, palaikymo ir išteklių atlaisvinimo patikros. Kito modo failų nereikia. Rinkinio SHA-256 `A9C5BD960944EBA4EDE1F2ECEF540821ABDD73DDE05CCEBDD36FA685F4374ACE` įrašytas į DLL. Klaidingas kontrolinis kodas bandyme atmestas.

„Unity“ projekte nustatyta „Linear“, HDRP resursai ir „Windows“ D3D12. Visos septynios medžiagos parengtos per HDMaterial.ValidateMaterial. „Forward“ praėjimas ir shader.isSupported patikrinti įkėlus. Korpusas naudoja sRGB bazinę spalvą ir tiesines normalės bei kaukės tekstūras. NormalGL yra +Y, žalias kanalas neapverstas, tangentės MikkTSpace. Patikrinus visus 4 194 304 kaukės pikselius R atitinka metalą, G yra 255, B yra 0, A lygu 255 minus šiurkštumas. Metalo ir glotnumo intervalai 0–1. Atskiri Metallic ir Roughness failai prieinami rinkinyje, medžiagai užtenka jų duomenų kaukėje. Stiklo alfa 0,055, glotnumas 0,88, permatoma eilė 3000. Ekranas ir keturi atskiri LED naudoja emisiją.

## Vaizdinis rezultatas

![Dešimt HDRP kadrų](../logs/R1/Unity.png)

`assets/renders/unity/dev.4/` yra dešimt 1600 × 1200 kadrų. Peržiūrėjau visus greta [I etapo vaizdų](../logs/R1/Blender.png). Įskaitomas DEMO tekstas, taisyklinga kryptis, oranžinė juosta, tamsus metalas, ventiliacijos angos, plokščias galas, keturi šviesos langeliai ir storis. HDRP studijoje priekinės briaunos šviesesnės ir stiklo atspindys silpnesnis nei „Cycles“. Rūdos kubas yra vietinės scenos imitacija. Žaidimo ekspozicija ir tikras rūdos reljefas dar nematyti.

Pirmoji patikra prieš HDRP kameros inicializavimą atmetė stiklo medžiagą. Po inicializavimo aptikau peršvietimą. Pašalinau numatyto dangaus ir netiesioginio apšvietimo poveikį studijos scenai. Po trečios serijos pakoregavau tonų atvaizdavimą, nes geltona buvo per panaši į raudoną. Penkta serija galutinė. [Vaizdų analizė](../logs/R1/images.json) atmetė tuščius ir peršviestus kontrolinius kadrus, aptiko keturias spalvas visuose keturiuose langeliuose. Papildomame kadre tik viršutinis LED tapo raudonas. Išjungus stiklą vidutinis absoliutus ekrano kanalo skirtumas buvo 1,178 iš 255, fone 0. Tai rodo subtilų, matuojamą poveikį.

Žurnale liko redaktoriaus prieigos rakto, „Curl 60“ ir D3D12 įkėlimo buferio pranešimai. Pastarasis susijęs su 20 275 200 baitų užklausa, viršijusia 16 777 216 baitų buferį. Tekstūra įkelta visu dydžiu, matoma kadruose, pakartotinis įkėlimas pavyko. Procesas baigėsi kodu 0. Saugumo parametrų nekeičiau.

## Veikimas ir ribos

- [Kompiliavimas](../logs/R1/compile.log) su įdiegtomis bibliotekomis, netstandard2.1, 0 klaidų ir 0 įspėjimų. Autorius Ridas, vardas Ore Monitor, ModId, vardų sritis ir assembly Ridas.OreMonitor, DLL plugin_Ridas.OreMonitor.dll.
- ModConfiguration.Version yra int. ModManagementPanelScript tikrina atitikimą skaitiniam katalogui ir reikalauja, kad XML turintis modas nebūtų pažymėtas kaip skirtas vien klientui. Naudojama `Ridas.OreMonitor/1/mod.config`, Version 1, IsLocalMod=false, IsServerOnlyMod=false. Žaidimo XMLParser atmetė semantinę versiją, GetLatestVersionForMod ir HasPlugins aptiko išskleistą paketą. „IsLocalMod“ apibrėžia kliento režimą, diegimo vieta vis tiek yra vietinis Mods aplankas.
- XML įrašai be fiksuotų ID. Bandymui atskiro proceso atmintyje naudoti pradiniai ModMappings.Distribute numeriai 10000 ir 48897. Tikrame pasaulyje numerius parinks žaidimas. Tikras XMLParser ir ToStandardFormat perskaitė įrašus. CraftData.LinkEntries susiejo CopperBar (15) su rezultatu, CraftingManager.GetEligibleRecipes priėmė receptą be tyrimų stotyje ir atmetė asmeninėje gamyboje. ItemManager.SpawnItem sukūrė vieną daiktą. Receptas pridedamas tik su `-IncludeDevelopmentRecipe`.
- Gamybos stoties raktas yra ManufacturingPlant, receptų rinkinys Manufacturer. Žaidimo SurvivalHotBarManager ir PlayerBuilder perduoda pasirinktą daiktą PlayerConsumer. ItemActions.Custom su OnPerformItemAction tikrina rūdą ir laisvą gretimą langelį, laukiančias komandas, vietinį „Survival“, leidimą, aukštį ir modelio prieinamumą. Tik BuildOrientation priėmus užsakymą leidžiama nurašyti vieną daiktą. Komandos priėmimas negarantuoja jos vėlesnio įvykdymo. Tikras nurašymas, įvykdymas ir sąveika su kitais modais laukia bandymo.
- Iš 404 įdiegtų reljefo aprašų įskiepio patikra priima 17. Reikia CubeHelper.IsOre, Voxel ir Ore žymų, matomo bloko be objekto esybės. Sąmoningai atmetamas ir SuperHardRock, nors žaidime jis turi Ore žymą. Priimamos žaidimo rūdoms priskirtos anglys, kristalai ir biomasė. Atmesti Rock, Bedrock, ConcreteWall, ReinforcedRock, ConstructionCrate, ManufacturingPlant_Base, Torch ir klaidingas ID.
- Pagal PlayerBlockPicker vėliavas 1, 2, 4, 8, 16, 32 reiškia +Y, −Y, +Z, −Z, +X, −X. Tikras įkeltas modelis kiekviena kryptimi turėjo atramą per 0,5 m nuo rūdos centro, ekraną per 0,6325 m. Išmatuota 980,0054 × 756,0067 × 162,0285 mm. Paklaida ties galine plokštuma apie 0,014 mm. 23 398 trikampiai, 13 dalių, 7 medžiagos. Kiekvienos iš šešių krypčių vieno baito įrašymas ir skaitymas tikrintas be atramos. Nėra gravitacijos ar atramą sekančios logikos. Tikro pasaulio įrašymo ir įkėlimo netikrinau.
- Nuimama žaidimo kasimo veiksmu. Pagal SurvivalDigScript.DoNonOreDig žaidimas išmeta paimamą daiktą, todėl jį reikia surinkti. ShouldDropBlock ir TerrainData.GetCubeDropType bandymas grąžino vieną to paties ID daiktą. Įskiepis antros kopijos neprideda. Ant žemės naudojamas standartinis vardinis žaidimo paimamo daikto vaizdas UnknownItem. Inventoriuje rodoma nuosava piktograma, pastatytas modelis visada iš rinkinio. Tikro surinkimo ir pakartotinio statymo bandymas liko Ridui.
- Iš to paties prefab adreso `assets/prefabs/oremonitor.prefab` vienoje scenoje sukurta 100 egzempliorių. Patikrintos visų tinklų ir medžiagų bendros nuorodos. 99 kopijos pašalintos, likusi naudota kadrams. Patikrintas atlaisvinimas ir pakartotinis įkėlimas. Tai išteklių dalijimosi patikra. FPS, kadrų trukmė ir tikras žaidimo pasaulio segmentų gyvavimo ciklas nematuoti.

## Piktogramos ir originalai

„Blender“ studijos scenarijus skaitė gamybinį BLEND ir jo neišsaugojo. [Inventorius](../assets/icons/Inventory_1024.png) pasuktas 36°, fonas skaidrus, be pagrindo, rūdos bloko ar išorinio teksto. PNG variantai 1024, 512, 256, 128, 64. ModManager.LoadBlockPreviewIconData iš išskleisto paketo perskaitė tikslius `BlockPreview/Ridas.OreMonitor.png` baitus. Sprite ir IconName raktai sutampa. 64 × 64 yra pradinė žaidimo tekstūra ir inventoriaus tempimo vaizdo dydis. LoadImage leidžia ir kitas raiškas. Mažoje piktogramoje atpažįstami kontūras, oranžinis rėmelis bei žalios lemputės, smulkūs skaičiai neįskaitomi.

[Atskiras meniu originalas](../assets/icons/Menu_1024.png) ir 256 × 256 variantas išsaugoti. ModMenuEntry, ModEntryScriptLink bei ModManagementPanelScript.ModToolkitRow neturi vietinio modo paveikslo lauko. Privalomo šio paveikslo pavadinimo ir dydžio nerasta. `OreMonitor/Menu_256.png` yra komplekte, žaidimas jo automatiškai nerodys. SteamPreview.png skirta Workshop publikavimui, todėl nesukurta.

[Pradinės sumos](../logs/R1/originals-before.sha256) ir [baigiamosios sumos](../logs/R1/originals-after.sha256) sutampa visiems 98 failams. Iš jų 44 pradiniai assets failai, įskaitant BLEND, FBX, GLB, visas tekstūras, garsus, senas peržiūras ir patvirtintus kadrus. Kitus 54 sudaro ankstesnių leidimų failai. Žaidimas ir „Steam“ nepaleisti, automatinio diegimo, pasaulių, kitų projektų ir gyvų modų pakeitimų nebuvo.

## Kaip atkartoti patikras

Nuo projekto šaknies paleidžiami `python tests/R1/images.py` ir `dotnet run --project tests/R1 -c Release -- "X:\Steam\steamapps\common\FortressCraft  Phoenix" "E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\build\R1\checked_stage02\Ridas.OreMonitor\1"`. Antras bandymas naudoja trumpalaikę proceso atmintį ir tik išskleistą kopiją. Jis nepaleidžia viso modų įkėliklio, žaidimo ar „Steam“.

Naujam kūrimui naudoti atskirą darbo kopiją, naują leidimo numerį ir naujus išvesties kelius. Redaktoriaus metodai R1Build.Build ir R1Visual.Run vykdyti atskirais procesais su `-batchmode -force-d3d12 -projectPath <projektas> -logFile <žurnalas> -executeMethod <metodas> -quit`. Prieš bandymą sinchronizuoti OreMonitorAssets.cs ir OreMonitorPlacement.cs į Assets/Editor bei naujo rinkinio maišą į build/R1/bundle.sha256 ir src/BundleIdentity.cs. Pakuojant scripts/R1/stage.ps1 tikrina šių kopijų tapatumą. Šio leidimo kūrimo ir pakavimo scenarijai palikti auditui, release.ps1 atmeta jau skirtą versiją.

**III.R1 baigtas.** Vienintelis tolesnis žingsnis – Rido bandymas pagal [lietuvišką instrukciją](OWNER_INSTRUCTIONS_dev4_LT.md). IV etapas nepradėtas.
