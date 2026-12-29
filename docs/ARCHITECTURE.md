# Architektūra

Projekto autorius: Ridas · būsena 0.5.0

Šis puslapis aprašo, kaip veikia 0.5.0. Kiekvieno etapo sprendimų priežastys yra etapų ataskaitose ([docs/README.md](README.md)).

## Paketas

ZIP išskleidžiamas į žaidimo `Mods` aplanką:

```text
Ridas.OreMonitor/1/
├── mod.config                       modo ID, pavadinimas, aprašas
├── plugin_Ridas.OreMonitor.dll      modo kodas iš src/
├── BlockPreview/Ridas.OreMonitor.png
├── OreMonitor/
│   ├── oremonitor_assets            modelis, medžiagos, Rido tekstūros, stiklas, garsai, rūdų piktogramos
│   ├── oremonitor_fade              LCD šešėliuoklė, skaitmenų perėjimas, D3 žiedas, G1 grąžtas
│   ├── Face.png                     ekrano fonas
│   ├── Marks.bin                    iš anksto nupiešti ekrano ženklai ir žodžiai
│   └── Menu_256.png                 meniu piktograma
└── Xml/                             blokas, receptas, terrain įrašas
```

Katalogas `1` yra žaidimo įkroviklio versijos numeris, todėl `mod.config` `<Version>` visada `1`.

## Sluoksniai

```mermaid
flowchart LR
    subgraph Žaidimo gijos
        M[OreMonitorMod] --> E[OreMonitorEntity]
        E --> S[Survey]
        S --> D[Deposit / Footprint]
        S --> MI[Mining]
        NV[NativeVoxels] --> S
        NM[NativeMiners] --> MI
    end
    subgraph Pagrindinė gija
        SC[OreMonitorScene] --> V[OreMonitorView]
        V --> SCR[Screen]
        V --> L[Lamps]
        V --> EL[EnvironmentalLights]
        V --> AU[OreMonitorAudio]
        A[OreMonitorAssets] --> SC
    end
    E -. IOreMonitorDevice .-> SC
```

| Failas | Atsakomybė |
| --- | --- |
| `OreMonitorMod.cs` | Registruoja bloką ir daiktą, tikrina statymo vietą (rūda, ne akmuo), kviečia sceną `LateUpdate` metu. Statymą ir daikto nurašymą atlieka žaidimas |
| `OreMonitorEntity.cs` | Vienas pastatytas blokas (`SegmentEntity`). Laiko savo koordinates, įrašo ir įkelia telkinio duomenis |
| `OreMonitorPlacement.cs` | Statymo kryptis ir pasukimas pagal žaidimo `selectFaceDir`. Tekstas ant sienos stovi tiesiai, ant viršaus ir apačios atsisuka į statantį žaidėją |
| `Deposit.cs` | Telkinio narystė (`Footprint`): paieška į plotį per šešias sienas, tas pats rūdos tipas. Po paieškos narystė nekinta, net jei telkinys suskyla |
| `Survey.cs` | Telkinio stebėjimas: likutis, BASE, greitis (`Pace`), miegas toli nuo žaidėjo. Keli prietaisai ant to paties telkinio naudoja vieną stebėjimą. Visi stebėjimai kartu – iki 128 telkinių ir 262 144 rūdos blokų, toliau SCAN LIMIT |
| `Mining.cs` | Kada baigiasi SCANNING, kada PAUSED, RESUMING ir ACTIVE. RESUMING metu PAUSED tik po 8 s nepertraukiamo sustojimo arba iškart, jei kasėjas užsikimšęs ar pilnas |
| `NativeMiners.cs` | Skaito susietų kasėjų skaitiklius ir būseną. Registro nekeičia, sugadintas imtis atmeta |
| `NativeVoxels.cs` | Skaito žaidimo blokus ir kasimo požymius |
| `OreCatalog.cs` | 17 atpažįstamų rūdos tipų. 11 turi Rido piktogramas, kiti – neutralų ženklą |
| `OreMonitorSettings.cs` | Visos derinamos reikšmės: būsenos, LED spalvos ir laikai, blukimas, garsas, D3 ir G1 laikai |
| `OreMonitorScene.cs` | Visi prietaisai prie žaidėjo: modeliai, LED, ekranai, garsai. Tik pagrindinė gija, žaidimo tipų nenaudoja |
| `OreMonitorView.cs` | Vienas prietaisas scenoje: modelis, rodomas vaizdas, vieta garso ir šviesų eilėse |
| `Screen.cs` | LCD vaizdas: bendras atlasas, rūdos piktograma 144 px, skaičiai, D3, G1, laikrodžio ir telemetrijos fazės |
| `Lamps.cs` | Ką keturios LED juostos daro kiekvienoje būsenoje, kaip grynos laiko funkcijos |
| `EnvironmentalLights.cs` | 4 HDRP stačiakampės šviesos 10 artimiausių prietaisų, atsarginės taškinės šviesos |
| `OreMonitorAudio.cs` | 3 kilpų ir 4 signalų balsai visiems prietaisams, artimiausi pirmiausia |
| `OreMonitorAssets.cs` | Rinkinių SHA-256 skaičiavimas fone ir patikra, medžiagos, bendros tekstūros |
| `BundleIdentity.cs` | `oremonitor_assets` SHA-256 |

`*.legacy.txt` failai yra seni etapų failai, nekompiliuojami.

## Gijos

- Žaidimas kuria esybes įkėlimo gijose. Todėl `Survey`, `Deposit`, `Mining` ir `NativeMiners` nenaudoja Unity scenos.
- Scena liečiama tik pagrindinėje gijoje, `LateUpdate` metu.
- Rinkinių kontrolinės sumos skaičiuojamos fone kartu su žaidimo paleidimu. Pirmo prietaiso įkėlimas laboratorijoje – 108 ms.
- Žaidimas keičia vietinės koordinačių sistemos pradžią. Pasaulio koordinatės lieka, todėl modeliai, šviesos ir garsai perkeliami kartu.

## Būsenos

| Būsena | Kada | LED |
| --- | --- | --- |
| SCANNING | Po pastatymo, kol žinomi visi rodmenys (apie 30 s) | balta / tamsu po 1000 ms |
| ACTIVE | Kasama ir žinomas greitis | žalia „kvėpuoja“, 3 s |
| PAUSED | Kasėjas sustojęs | geltona „kvėpuoja“, 5 s |
| RESUMING | Kasimas atsinaujino, greitis dar nežinomas | balta / žalia po 250 ms |
| LOW RESOURCE | Liko 5 % BASE ar mažiau | raudona / tamsiai raudona po 600 ms |
| DEPLETED | Telkinys išseko | balta / raudona po 250 ms |
| Neutrali: STALE, CHANGED, SCAN LIMIT, UNAVAILABLE | Duomenys nepatikimi arba telkinys per didelis. Užrašas rodomas ekrane | tamsios, garso nėra |

LOW RESOURCE ir DEPLETED visada svarbesni už RESUMING.

## Ekranas

- Ekrano tekstūra piešiama procesoriuje iš atlaso ir įkeliama kaip emisijos žemėlapis. Ekranai su tuo pačiu telkiniu dalijasi viena tekstūra.
- Šešėliuoklė `OreMonitorDisplay.hlsl` (`oremonitor_fade`) prideda skaitmenų perėjimą (150 ms), D3 žiedą, G1 grąžtą, laikrodį, telemetriją, žiūrėjimo kampą ir blukimą.
- Nuo 10 m vaizdas blunka, nuo 35 m informacijos atvaizdavimas išjungiamas ir telkinys nebeskaitomas. Korpusas, stiklas ir LED lieka.
- Laikrodis ir telemetrija sustoja nuo 8 iki 12 m. D3 ir G1 lieka iki 35 m.

## Rinkiniai

| Rinkinys | Kuriamas | SHA-256 įrašyta |
| --- | --- | --- |
| `oremonitor_assets` | Unity projektas `unity/OreMonitorAssetProject`, nepakeistas nuo 0.4.0-dev.4 | `src/BundleIdentity.cs` |
| `oremonitor_fade` | `StageVBuild.Build` (`Assets/Ridas/Editor/StageVBuild.cs`) | `src/OreMonitorAssets.cs` (`LcdSum`), `scripts/V/release.ps1` |

Šešėliuoklės turi GPU Resident Drawer variantus (`DOTS_INSTANCING_ON`). Be jų žaidimas prietaiso nepiešia: tai buvo 0.3.0-dev.4 klaida.

## Laboratorija

Bandymų grotuvas paleidžia tą pačią `OreMonitorScene` su pakaitiniu prietaisu, kuris įgyvendina `IOreMonitorDevice`. Taip tikrinama pati scena, o ne jos kopija. Žaidimo pasaulio, DLSS ir kitų modų laboratorijoje nėra. Daugiau: [DEVELOPMENT.md](DEVELOPMENT.md).
