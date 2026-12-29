# 🔶 FortressCraft Phoenix — Ore Monitor

<p align="center">
  <img src="docs/images/artwork/ore-monitor-menu-icon.png" alt="Ore Monitor meniu piktograma (žaidimo piktograma su DEMO duomenimis)" width="380">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/versija-0.5.0-orange" alt="Versija 0.5.0">
  <img src="https://img.shields.io/badge/b%C5%ABsena-READY%20FOR%20OWNER%20LIVE%20TEST-yellow" alt="Būsena: READY FOR OWNER LIVE TEST">
  <img src="https://img.shields.io/badge/Unity-6000.2.7f2-lightgrey" alt="Unity 6000.2.7f2">
  <img src="https://img.shields.io/badge/HDRP-17.2-lightgrey" alt="HDRP 17.2">
  <img src="https://img.shields.io/badge/saugykla-privati-blue" alt="Privati saugykla">
</p>

FortressCraft Phoenix modas, kuris prideda statomą prietaisą **Ore Monitor**. Prietaisas statomas ant rūdos telkinio ir savo ekrane rodo, kiek rūdos liko, koks buvo pradinis kiekis, kiek per minutę iškasama ir kada telkinys išseks. Būseną rodo ir spalvotos LED juostos bei garsas. Saugykloje yra modo kodas, Unity rinkinių projektas, modelio ir tekstūrų šaltiniai, bandymai, laboratorijos įrankiai ir visų etapų ataskaitos.

**Projekto autorius: Ridas**

| | |
| --- | --- |
| Dabartinė versija | **0.5.0**, bandomoji (prerelease), laukia Rido bandymo žaidime |
| Stabili versija | Nėra |
| Modo ID | `Ridas.OreMonitor` |
| Žaidimas | FortressCraft Phoenix 1.00d Early Access, Unity 6000.2.7f2, HDRP 17.2, Direct3D 12 |
| Atsisiųsti | [GitHub Releases](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases) (privatu) |
| Dokumentai | [docs/README.md](docs/README.md) |

## Turinys

- [📌 Projekto būsena](#-projekto-būsena)
- [✨ Pagrindinės funkcijos](#-pagrindinės-funkcijos)
- [🖼️ Vaizdų galerija](#️-vaizdų-galerija)
- [🏗️ Projekto architektūra](#️-projekto-architektūra)
- [🧰 Technologijos](#-technologijos)
- [📂 Projekto struktūra](#-projekto-struktūra)
- [🖥️ Sistemos reikalavimai](#️-sistemos-reikalavimai)
- [🧪 Testavimo aplinka](#-testavimo-aplinka)
- [📊 Testavimo rezultatai](#-testavimo-rezultatai)
- [🛠️ Techniniai pasiekimai](#️-techniniai-pasiekimai)
- [📥 Atsisiuntimas ir diegimas](#-atsisiuntimas-ir-diegimas)
- [🎮 Naudojimas](#-naudojimas)
- [🔧 Kompiliavimas](#-kompiliavimas)
- [📦 Projekto versijos](#-projekto-versijos)
- [⚠️ Žinomi apribojimai](#️-žinomi-apribojimai)
- [🗺️ Tolesnis vystymas](#️-tolesnis-vystymas)
- [👤 Projekto autorius](#-projekto-autorius)

## 📌 Projekto būsena

| Dalis | Būsena |
| --- | --- |
| 0.5.0 (V etapas) | 🟡 **READY FOR OWNER LIVE TEST**. Laboratorijoje praėjo visi automatiniai bandymai, žaidime dar nebandyta |
| 0.4.0-dev.5 (IV.R4 etapas) | Ridas išbandė žaidime: 11 iš 12 punktų PASS LIVE (pagal Rido pranešimą V etapo užsakyme). DLSS ir GI: NOT TESTED |
| Stabilus leidimas | ⚪ Dar nėra |
| Steam Workshop | ⚪ Neruošta ir neskelbta |
| Kūrimas | ⏸️ Sustabdytas po V etapo. Laukiama Rido bandymo žaidime. VI etapas nepradėtas |

Išsamiau: [PROJECT_STATUS.md](PROJECT_STATUS.md). Kaip tęsti: [PROJECT_RESUME.md](PROJECT_RESUME.md).

## ✨ Pagrindinės funkcijos

Viskas, kas išvardyta, yra 0.5.0 versijoje. Žaidime patikrinta 0.4.0-dev.5; 0.5.0 naujovės žaidime dar NOT TESTED.

| Funkcija | Ką daro |
| --- | --- |
| 🧱 **Statomas prietaisas** | Gaminamas Manufacturing Plant. Statomas ant bet kurios iš šešių rūdos bloko pusių, sukamas ir nuimamas. Paprastas akmuo atmetamas |
| ⛏️ **Telkinio stebėjimas** | Randa visą telkinį aplink bloką ir seka, kiek rūdos liko. Pradinis kiekis (BASE) išlieka išsaugojus ir įkėlus pasaulį |
| 📟 **LCD ekranas** | Rūdos pavadinimas ir piktograma, likutis, BASE, procentai, iškasimas per minutę ir likęs laikas. Vienuolika rūdų piktogramų |
| 🚦 **Būsenos** | SCANNING, ACTIVE, PAUSED, RESUMING, LOW RESOURCE (nuo 5 % BASE) ir DEPLETED, taip pat STALE, CHANGED, SCAN LIMIT ir UNAVAILABLE |
| 💡 **LED juostos** | Keturios juostos keičia spalvą ir ritmą pagal būseną, pagal Rido patvirtintą hex paletę |
| 🔊 **Erdvinis garsas** | Atskiras garsas kiekvienai būsenai. Keli bendri 3D balsai aptarnauja visus prietaisus, artimiausius pirmiausia |
| 🌀 **D3 žiedas** | Aplink rūdos piktogramą sukasi segmentuotas žiedas, 6 s per apsisukimą, kol telkinys analizuojamas |
| 🔩 **G1 grąžtas** | Ekrano grąžtas sukasi tik tada, kai kasėjas iš tikrųjų kasa |
| 🕒 **Laikrodis ir telemetrija** | Laikrodžio rodyklė sukasi tik turint tikrą ETA. Telemetrijos žymės bėga tik kasant ar SCANNING metu. Netikrų duomenų nėra |
| 🔦 **Aplinkos šviesa** | Keturios HDRP stačiakampės šviesos apšviečia paviršių aplink prietaisą. Jas turi ne daugiau kaip 10 artimiausių prietaisų |
| 📐 **LCD žiūrėjimo kampas** | Žiūrint iš šono ekranas tamsėja kaip tikras LCD |
| 🌫️ **Blukimas nuo atstumo** | Ekranas tolygiai blunka ir nuo 35 m išsijungia. Korpusas ir LED lieka matomi |

Išsamiai: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), [CHANGELOG.md](CHANGELOG.md).

## 🖼️ Vaizdų galerija

> ⚠️ **Tikrų žaidimo nuotraukų saugykloje dar nėra.** Visi vaizdai žemiau yra laboratorijos atvaizdavimai (atskiras Unity 6000.2.7f2 HDRP grotuvas su tuo pačiu įskiepiu ir rinkiniais kaip pakete), Blender koncepcijos arba piktogramos. Kilmė ir versijos: [docs/images/README.md](docs/images/README.md).

**0.5.0: ACTIVE ekranas iš arti** (laboratorija, ne žaidimas)

![0.5.0 ACTIVE ekranas su D3 žiedu, G1 grąžtu ir laikrodžiu](docs/images/lab/v0.5.0/01-lcd-active-closeup.jpg)

**0.5.0: šešios būsenos** – ACTIVE, SCANNING, RESUMING, PAUSED, LOW RESOURCE, DEPLETED (laboratorija)

![Šešios Ore Monitor būsenos](docs/images/lab/v0.5.0/02-states.jpg)

| D3 žiedas, 0,0–0,3 s | G1 grąžto 16 kadrų |
| --- | --- |
| ![D3 žiedo sukimasis](docs/images/lab/v0.5.0/03-d3-ring.jpg) | ![G1 grąžto kadrai](docs/images/lab/v0.5.0/04-g1-drill-frames.jpg) |
| **Aplinkos šviesa tamsoje** | **Aplinkos šviesa ant rūdos** |
| ![Aplinkos šviesa tamsoje](docs/images/lab/v0.5.0/05-area-lights-dark.jpg) | ![Aplinkos šviesa ant rūdos](docs/images/lab/v0.5.0/06-area-lights-ore.jpg) |

<details>
<summary>Daugiau laboratorijos vaizdų</summary>

**0.5.0: LCD žiūrėjimo kampas 0°, 45°, 70° ir 82°** (laboratorija)
![Žiūrėjimo kampas](docs/images/lab/v0.5.0/07-viewing-angles.jpg)

**0.5.0: būsenos 14 m atstumu, žmogaus akies raiška** (laboratorija)
![Būsenos 14 m atstumu](docs/images/lab/v0.5.0/08-lcd-eye-14m.jpg)

**0.3.0-dev.5: prietaisas perspektyvoje** (laboratorija, DEMO duomenys)
![dev.5 perspektyva](docs/images/lab/v0.3.0-dev.5/01-front-perspective.jpg)

**0.4.0-dev.5: RESUMING su vario rūda** (laboratorija)
![dev.5 RESUMING](docs/images/lab/v0.4.0-dev.5/01-resuming-copper.jpg)

**0.4.0-dev.5: trys prietaisai greta** (laboratorija)
![dev.5 trys prietaisai](docs/images/lab/v0.4.0-dev.5/02-side-by-side.jpg)

</details>

<details>
<summary>Klaidos įrodymas: kodėl 0.3.0-dev.4 žaidime buvo nematomas</summary>

**0.3.0-dev.4 ir 0.3.0-dev.5 su žaidimo GPU Resident Drawer** (laboratorija). Kairėje dev.4 be GRD, viduryje dev.4 su GRD (prietaiso nėra), dešinėje dev.5 su GRD. Raudonas kubas – kontrolinis objektas. Priežastis: [docs/LESSONS_LEARNED.md](docs/LESSONS_LEARNED.md).
![dev.4 nematomumo priežastis](docs/images/defects/v0.3.0-dev.4-invisible.jpg)

</details>

<details>
<summary>I etapo koncepcija (Blender, ne žaidimo vaizdas)</summary>

**I etapo modelis pagal Rido patvirtintą pavyzdį, Blender Cycles.** Žaidime naudojama ta pati geometrija, bet su Rido Substance Painter tekstūromis ir tikru ekranu.
![I etapo perspektyva](docs/images/design/01-stage1-perspective.jpg)
![I etapo apžvalga](docs/images/design/02-stage1-overview.jpg)

</details>

## 🏗️ Projekto architektūra

```mermaid
flowchart TD
    L["Žaidimo modų įkroviklis<br/>FortressCraftMod"] --> M["OreMonitorMod<br/>registracija, statymas, receptas"]
    M --> E["OreMonitorEntity<br/>vienas pastatytas blokas"]
    E --> S["Survey ir Deposit<br/>telkinio paieška ir likutis"]
    V["NativeVoxels<br/>žaidimo blokai"] --> S
    N["NativeMiners<br/>kasėjų skaitikliai ir būsena"] --> R["Mining<br/>SCANNING pabaiga, greitis, RESUMING"]
    S --> R
    R --> ST["Būsena<br/>ACTIVE, PAUSED, LOW RESOURCE ..."]
    ST --> SC["OreMonitorScene<br/>tik pagrindinė gija"]
    A["OreMonitorAssets<br/>oremonitor_assets ir oremonitor_fade,<br/>SHA-256 patikra"] --> SC
    SC --> D["Screen<br/>LCD tekstūra, D3, G1, laikrodis"]
    SC --> LA["Lamps<br/>LED juostos"]
    SC --> EL["EnvironmentalLights<br/>4 stačiakampės šviesos"]
    SC --> AU["OreMonitorAudio<br/>bendri 3D balsai"]
    D --> H["Unity HDRP kadras"]
    LA --> H
    EL --> H
```

- **Žaidimo logika ir scena atskirtos.** Būseną skaičiuoja kodas be Unity, todėl jis veikia ir žaidimo įkėlimo gijose. Scena liečiama tik pagrindinėje gijoje.
- **Rinkiniai užrakinti kontroline suma.** Įskiepis įkelia tik tuos rinkinius, kurių SHA-256 sutampa su patikrintais.
- **Laboratorija naudoja tą pačią sceną.** Bandymų grotuvas paleidžia tą pačią `OreMonitorScene` su pakaitiniu prietaisu, o ne jos kopiją.

Išsamiai: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## 🧰 Technologijos

| Sritis | Kas naudojama |
| --- | --- |
| Modo kodas | C# 10, netstandard2.1, FortressCraft Phoenix modų API (`FortressCraftMod`, `SegmentEntity`) |
| Grafika | Unity 6000.2.7f2, HDRP 17.2, HLSL šešėliuoklė `OreMonitorDisplay.hlsl`, AssetBundle |
| Modelis | Blender 4.5 (saugykloje `.fbx` ir `.glb` eksportai), Rido Substance Painter tekstūros |
| Bandymai | .NET 10 konsolės programos, Unity HDRP laboratorijos grotuvas, Python 3 su Pillow ir NumPy, mutacijų bandymai |
| Įrankiai | PowerShell 7 scenarijai, Python scenarijai |
| Saugykla | Git, GitHub Actions (tik saugyklos patikra) |

## 📂 Projekto struktūra

| Aplankas | Turinys |
| --- | --- |
| [src/](src/) | Modo kodas, `mod.config`, žaidimo XML (blokas, receptas, terrain) |
| [unity/OreMonitorAssetProject/](unity/OreMonitorAssetProject/) | Unity projektas, iš kurio kuriami rinkiniai `oremonitor_assets` ir `oremonitor_fade` |
| [assets/](assets/) | Modelis, tekstūros, garsai, piktogramos ir Rido patvirtintas pavyzdinis vaizdas |
| [tests/](tests/) | Kiekvieno etapo bandymai: simuliacija be Unity, žaidimo klasės, GPU laboratorija |
| [scripts/](scripts/) | Laboratorijos, pakavimo, matavimo ir mutacijų scenarijai, kiekvienas etapas atskirai |
| [tools/](tools/) | Žaidimo duomenų skaitytuvas (tik skaitymui) |
| [docs/](docs/README.md) | Architektūra, kūrimas, ataskaitos, dizaino nuorodos, vaizdai |
| [releases/](releases/README.md) | Kiekvieno paketo būsena ir kontrolinės sumos. ZIP failai yra GitHub Releases |

Taisyklės žmonėms ir DI agentams: [AGENTS.md](AGENTS.md), [CONTRIBUTING.md](CONTRIBUTING.md). Saugumas: [SECURITY.md](SECURITY.md).

## 🖥️ Sistemos reikalavimai

**Žaisti:**

| | |
| --- | --- |
| Žaidimas | FortressCraft Phoenix 1.00d Early Access (su kitomis versijomis netikrinta) |
| OS | Windows (tikrinta Windows 11 Pro) |
| Grafikos API | Direct3D 12, privaloma: su kita API modelis neįkeliamas |
| Režimas | Vietinis vieno žaidėjo „Survival“ pasaulis |

**Kurti:** .NET 10 SDK, įdiegtas žaidimas (jo DLL failų saugykloje nėra), Unity 6000.2.7f2 su HDRP 17.2 rinkiniams, Python 3 su Pillow ir NumPy laboratorijos scenarijams, PowerShell 7. Daugiau: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md).

## 🧪 Testavimo aplinka

| Dalis | Modelis |
| --- | --- |
| GPU | NVIDIA GeForce RTX 4090, 24 GB |
| CPU | Intel Core i9-10900K |
| RAM | 64 GB (63,9 GiB) |
| Raiška | 3840 × 2160 |
| OS | Windows 11 Pro |
| Grafikos API | Direct3D 12, FL12.1 |
| Variklis | Unity 6000.2.7f2, HDRP 17.2.0 |
| Žaidimas | FortressCraft Phoenix 1.00d Early Access |

**Laboratorija** – atskiras Unity 6000.2.7f2 grotuvas su žaidimo HDRP nustatymais. Jame veikia tas pats įskiepis ir tie patys rinkiniai, išskleisti iš galutinio ZIP. Laboratorijoje nėra žaidimo pasaulio, DLSS ir kitų modų, todėl laboratorijos rezultatas niekada nėra PASS LIVE. Su kitomis vaizdo plokštėmis modas netikrintas.

## 📊 Testavimo rezultatai

**PASS LIVE** – patikrinta žaidime. **PASS OFFLINE** – praėjo automatiniai bandymai laboratorijoje (ataskaitose – PASS AUTOMATED). **PARTIAL** – dalinai. **BLOCKED** – negalima paleisti. **NOT TESTED** – nebandyta.

| Patikra | Būsena |
| --- | --- |
| 0.5.0 bandymai su failais iš galutinio ZIP: 42 rinkiniai, 1019 patikrų | ✅ PASS OFFLINE, 0 nepavyko |
| 0.5.0 mutacijų bandymai | ✅ PASS OFFLINE, 33 iš 33 sugauti |
| 0.5.0 įskiepis atkuriamas iš `src` baitas į baitą | ✅ PASS OFFLINE |
| 0.5.0 žaidime | ⚪ NOT TESTED |
| 0.5.0 su DLSS ir Phoenix Global Illumination | ⚪ NOT TESTED |
| 0.4.0-dev.5 žaidime | 🟡 PARTIAL: 11 iš 12 punktų PASS LIVE (Rido pranešimas) |
| 0.3.0-dev.4 žaidime | ❌ FAIL: prietaisas nematomas, garso nėra (statymas veikė) |
| Atminties bandymas | 🚫 BLOCKED: kūrėjo grotuvas atidaro tinklo prievadą, o tinklo išimčių prašyti negalima |

**Našumas, 0.5.0 lyginant su 0.4.0-dev.5** (laboratorija, 4K, RTX 4090):

| | Rezultatas |
| --- | --- |
| 100 matomų prietaisų, kadro pailgėjimas | nuo +0,02 iki +0,38 ms (dvi matavimų serijos) |
| 1–50 prietaisų | nuo −0,3 iki +0,5 ms, matavimo triukšmo dydžio |
| Pirmo prietaiso įkėlimo stabtelėjimas | 108 ms (riba 120 ms, dev.5 – 112 ms) |
| Modo tekstūros vaizdo atmintyje | 47 MiB (dev.5 – 44 MiB) |

Visos lentelės: [docs/testing/README.md](docs/testing/README.md). Kas nepavyko ir ko išmokta: [docs/LESSONS_LEARNED.md](docs/LESSONS_LEARNED.md).

## 🛠️ Techniniai pasiekimai

- **Įskiepis atkuriamas tiksliai.** Iš `src` sukompiliuotas 0.5.0 įskiepis baitas į baitą sutampa su išleistu (SHA-256 `FFACBDB4…2D75`). Taip pat patikrinti septyni ankstesni leidimai.
- **Pastovi kaina daugeliui prietaisų.** Garsą aptarnauja keli bendri balsai, ekranai su tuo pačiu telkiniu dalijasi viena tekstūra, aplinkos šviesas gauna tik 10 artimiausių prietaisų.
- **Bandymai sugauna klaidas.** 33 sąmoningai įterptos klaidos, ir visas jas bandymai rado.
- **dev.4 nematomumo priežastis rasta laboratorijoje.** Žaidimo GPU Resident Drawer nepiešė prietaiso. Tai atkurta laboratorijoje ir ištaisyta dev.5. Ridas žaidime patvirtino, kad dev.5 prietaisas matomas.
- **Rinkiniai užrakinti.** Modelio ir LCD rinkinių SHA-256 tikrinami prieš įkeliant; tekstūrų atmintis ir pirmo įkėlimo laikas saugomi bandymais.

## 📥 Atsisiuntimas ir diegimas

Saugykla privati, todėl paketus mato tik prieigą turintys žmonės.

| Paketas | Kam |
| --- | --- |
| [0.5.0](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.5.0) | Rido bandymui žaidime. Prerelease |
| [0.4.0-dev.5](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.4.0-dev.5) | Ankstesnė, žaidime išbandyta versija, grįžimui |

> ⚠️ Bandykite atskiroje pasaulio kopijoje. Vienu metu „Mods“ aplanke turi būti tik viena versija.

1. Uždarykite žaidimą. Pasidarykite pasaulio ir esamo modo kopijas už „Mods“ aplanko ribų.
2. Iškelkite iš „Mods“ seną aplanką `Ridas.OreMonitor`, jei jis yra.
3. Išskleiskite ZIP į `%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods`. Turi atsirasti `Mods\Ridas.OreMonitor\1\mod.config`.
4. Paleiskite žaidimą. Žurnale `%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log` turi būti `[OreMonitor] Ridas 0.5.0 registered`.

Kontrolinės sumos yra kiekvieno leidimo `SHA256SUMS.txt`. Visi Rido bandymo žingsniai: [docs/releases/v0.5.0/OWNER_INSTRUCTIONS_LT.md](docs/releases/v0.5.0/OWNER_INSTRUCTIONS_LT.md).

## 🎮 Naudojimas

1. Pagaminkite **Ore Monitor** Manufacturing Plant iš 1 Copper Bar. Tai laikinas bandymų receptas, galutinis dar neįdiegtas.
2. Nusitaikykite į rūdos bloką ir naudokite žaidimo **Build** veiksmą. Prietaisas atsistoja ant tos pusės, į kurią žiūrite.
3. Apie 30 s, kartais iki minutės, rodoma **SCANNING**. Paskui vienu metu atsiranda likutis, BASE, procentai, greitis ir ETA.

| LED juostos | Būsena |
| --- | --- |
| Balta 1000 ms / tamsu 1000 ms | SCANNING |
| Žalia „kvėpuoja“, 3 s | ACTIVE – kasama |
| Geltona „kvėpuoja“, 5 s | PAUSED – kasėjas sustojęs |
| Balta / žalia po 250 ms | RESUMING – kasimas atsinaujina |
| Raudona / tamsiai raudona po 600 ms | LOW RESOURCE – liko 5 % BASE ar mažiau |
| Balta / raudona po 250 ms | DEPLETED – telkinys išseko |

Modas neturi meniu ir klavišų.

## 🔧 Kompiliavimas

Reikia .NET 10 SDK ir įdiegto žaidimo. Kelias iki žaidimo nurodomas `GamePath`:

```powershell
dotnet build src -c Release -p:GamePath="<žaidimo aplankas>"
```

Įskiepis atsiranda `build/V/plugin`. Rinkiniams reikia Unity 6000.2.7f2, bandymams – laboratorijos grotuvo. Be žaidimo veikia tik saugyklos patikra, kurią vykdo ir GitHub Actions:

```powershell
python tools/check-repository.py
```

Visi bandymai, rinkiniai ir pakavimas: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md).

## 📦 Projekto versijos

| Versija | Data | Būsena |
| --- | --- | --- |
| 0.5.0 | 2026-12-29 | READY FOR OWNER LIVE TEST, žaidime NOT TESTED |
| 0.4.0-dev.5 | 2026-12-28 | Ridas išbandė žaidime, 11 iš 12 PASS LIVE |
| 0.4.0-dev.1 … dev.4 | 2026-12-27–28 | Bandomieji, žr. [releases/README.md](releases/README.md) |
| 0.3.0-dev.5 | 2026-12-27 | Ridas patvirtino: prietaisas matomas, tekstūros, ekranas, blukimas, garsas |
| 0.3.0-dev.4 | 2026-12-27 | FAIL LIVE: nematomas |

Trumpa istorija: [CHANGELOG.md](CHANGELOG.md). Visų paketų būsenos ir kontrolinės sumos: [releases/README.md](releases/README.md).

## ⚠️ Žinomi apribojimai

- **0.5.0 žaidime nebandytas.** Laboratorijos rezultatai nėra PASS LIVE.
- Receptas laikinas: 1 Copper Bar.
- Nuo 14 m G1 grąžto judesys beveik nematomas.
- Kasėjas, kuriam nuolat trūksta energijos, gali ilgai likti RESUMING.
- Aplinkos šviesų atsarginis variantas (taškinės šviesos) patikrintas tik skaitant kodą.
- Garsų viešo platinimo teisės nepatvirtintos, todėl saugykla ir leidimai lieka privatūs.
- Su DLSS, Phoenix Global Illumination ir kitomis vaizdo plokštėmis netikrinta.

Visas sąrašas: [docs/KNOWN_ISSUES.md](docs/KNOWN_ISSUES.md).

## 🗺️ Tolesnis vystymas

Pirmiausia – Rido 0.5.0 bandymas žaidime. Paskui, tik Ridui patvirtinus: galutinis receptas, tyrimo atrakinimas, išorinis garsų aplankas ir nustatymų failas, paleidimo ekrano animacija, suderinamumas su GI ir Ray Tracing, 10–100 prietaisų našumas žaidime. Terminų nėra. Žinomi faktai ir pirmas žingsnis: [PROJECT_RESUME.md](PROJECT_RESUME.md). Užduotys: [Issues](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/issues).

## 👤 Projekto autorius

**Ridas**

Kuriant naudojami DI programavimo asistentai. Jie yra įrankiai, ne autoriai.

Atvirojo kodo licencijos nėra, visos teisės priklauso autoriui. FortressCraft Phoenix, Unity ir kiti pavadinimai priklauso jų savininkams.
