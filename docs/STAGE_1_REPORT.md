# Ore Monitor · I etapo ataskaita

**READY FOR OWNER VISUAL REVIEW**  
2026-12-26 · 0.1.0-review.1 · Ridui ir ChatGPT · parengė Astra

Sukurtas redaguojamas aštuonkampis įrenginys su įleistu priekiniu ekranu, apsauginiu stiklu, keturiais nepriklausomais indikatoriais ir plokščia galine atrama. Rido vizualinis patvirtinimas dar negautas. Darbas sustabdytas po I etapo.

[Atverti vietinę galeriją](PERZIURA.html) · [Visi 14 vaizdų viename lape](../assets/renders/16_Overview.png) · [Interaktyvios peržiūros GLB](../assets/review_only/OreMonitor_Demo.glb) · [Techninė specifikacija](MODEL_SPECIFICATION.md)

![Kairėje patvirtinto etalono fragmentas, dešinėje tikras naujo modelio vaizdas](../assets/renders/15_Comparison.png)

## Ką vertinti

Pagrindinis palyginimas rodo [originalo](../assets/reference/OreMonitor_Reference.png) ištrauką ir [atskirą „Cycles“ kadrą](../assets/renders/17_WallDetail.png) iš panašios perspektyvos. Vertinimui svarbiausi korpuso santykis su ekranu, metalo šviesumas, indikatorių plotis ir papildomi šoniniai langeliai. Visuose kadruose rodomas tas pats modelis.

- Išlaikytas platus siluetas, įleistas ekranas didžiajame fasade, metalinės pakopos, oranžinės juostos ir keturi šviesos moduliai. Hologramos, laidų, antenos ir stovo nėra.
- Eskizo dydžių schemoje abi kraštinės pažymėtos 0,98 m, o gylis apie 0,18 m. Pagrindinis eskizo vaizdas yra platesnis nei aukštas. Pagal jį parinkta **0,980 × 0,756 × 0,162 m** geometrija. Matmenys preliminarūs.
- Metalas šaltesnio tono, kampinės grotelės taisyklingesnės, siauri šoniniai LED langeliai matomi ir iš įstrižo kampo. Priekiniai šviesos moduliai turi kryptinius įdėklus. Galinės atramos piešinys suprojektuotas atskirai, nes etalonas nerodo visos nugarėlės.
- Rūdos piktograma, šriftas, juostos segmentų skaičius, akmens tekstūra ir studijos aplinka skiriasi. Segmentai užpildyti pagal pateiktą pavyzdinį procentą. Oranžinė apdaila visose būsenose vienoda.
- Vadovautasi rašytine užduotimi. Žalioje demonstracijoje rodoma **12h 57m**, nors etalone yra 12h 56m. Išsekus rodoma **0 min**. Begalybės ženklas matomas geltonoje, sustabdytos gavybos būsenoje.

## Failai ir aplinka

Projekto šaknis yra `E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor`. Peržiūros paketas yra `E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\v0.1.0-review.1\OreMonitor-0.1.0-review.1.zip`. Išskleidus ZIP, galerija atidaroma per `docs\PERZIURA.html`. Kataloguose `tools`, `archive` ir `backups` laikomi vietiniai įrankiai, tarpiniai bandymai ir kopijos. Jų ZIP nėra.

| Failas | Baitai | Paskirtis |
|---|---:|---|
| [OreMonitor.blend](../assets/models/OreMonitor.blend) | 12 385 277 | Redaguojamas šaltinis su įterptais paviršių žemėlapiais |
| [OreMonitor.fbx](../assets/models/OreMonitor.fbx) | 688 396 | Importo kandidatas su nuorodomis į gretimą tekstūrų katalogą |
| [OreMonitor.glb](../assets/models/OreMonitor.glb) | 16 171 732 | Savarankiška 3D peržiūra be demonstracinio teksto |
| [OreMonitor_Demo.glb](../assets/review_only/OreMonitor_Demo.glb) | 16 595 788 | Peržiūros kopija su įterpta statine žalia kortele |
| [PBR tekstūros](../assets/textures/) | 15 924 177 | Penki 2048 × 2048 PNG, įskaitant HDRP kaukę |

Naudotas vietoje išskleistas „Blender 4.5.18 LTS“ x64, versijos identifikatorius `4b433dc91dcc`. Programa yra `E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\tools\Blender\blender.exe`. [Oficialaus ZIP](https://download.blender.org/release/Blender4.5/blender-4.5.18-windows-x64.zip) SHA-256 sutapo su [leidėjo paskelbta suma](https://download.blender.org/release/Blender4.5/blender-4.5.18.sha256) prieš išskleidimą. Vykdyta tiesiogiai „Windows“, su „NVIDIA GeForce RTX 4090“, „Cycles“ ir „OptiX“. „Blender“ studijos įranga sukuriama tik atmintyje. Kadrams naudota iki 40 imčių, išskaidytam vaizdui iki 80.

## Vizualiniai patobulinimai

1. Pirmoje peržiūroje rėmas paslėpė groteles. Pasukus ir pakėlus menteles, aiškiai matomas tarpas tarp išorinio korpuso ir oranžinio intarpo. Varžtams suformuotos šešiakampės įdubos, sumažintas tvirtinimų tinklo sudėtingumas.
2. Tiksliai iš šono apsauginė briauna užstojo indikatorius. Pridėti siauri langeliai ir oranžiniai intarpai. Kiekvienas šoninis langelis siejamas su savo priekiniu indikatoriumi. Sumažintas paviršiaus grūdėtumas ir ekrano melsvumas.
3. Pataisytos stiklo kraštų UV projekcijos ir per plačios mažų intarpų nuožulnos. Ankstesnėje versijoje rasti 16 nulinio ploto trikampių galutinėje versijoje pašalinti.
4. Tvirtinimo scenose sumažintas per ryškus rūdos atspindys, palikta lygi kubo sąlyčio vieta. Patikslintos geltona spalva, tamsaus vaizdo kadruotė ir palyginimo rakursas. Apžiūrėti realūs kiekvieno varianto renderiai.

## Vaizdiniai įrodymai

| Nr. | „Blender“ vaizdas | Raiška |
|---|---|---:|
| 01 | [Priekinė perspektyva](../assets/renders/01_Perspective.png) | 2560 × 1920 |
| 02 | [Tiesiai iš priekio](../assets/renders/02_Front.png) | 2560 × 1920 |
| 03 | [Šoninis profilis](../assets/renders/03_Profile.png) | 1680 × 2560 |
| 04 | [Galinė atrama](../assets/renders/04_Rear.png) | 2560 × 1920 |
| 05 | [Ekranas, varžtai ir ventiliacija iš arti](../assets/renders/05_Macro.png) | 2880 × 1800 |
| 06 | [Išskaidytos dalys](../assets/renders/06_Exploded.png) | 3200 × 2048 |
| 07 | [Silpnas aplinkos apšvietimas](../assets/renders/07_Dark.png) | 2688 × 1792 |
| 08 | [Tvirtinimas ant grindų](../assets/renders/08_Floor.png) | 2880 × 1920 |
| 09 | [Tvirtinimas ant sienos](../assets/renders/09_Wall.png) | 2880 × 1920 |
| 10 | [Tvirtinimas ant lubų](../assets/renders/10_Ceiling.png) | 2880 × 1920 |
| 11 | [Žalia · vyksta gavyba](../assets/renders/11_Green.png) | 2560 × 1920 |
| 12 | [Geltona · gavyba sustabdyta, 0/min ir ∞](../assets/renders/12_Yellow.png) | 2560 × 1920 |
| 13 | [Raudona · liko 5,0 %](../assets/renders/13_Red.png) | 2560 × 1920 |
| 14 | [Balta · 0 likučio ir 0 min](../assets/renders/14_White.png) | 2560 × 1920 |

## Patikrų rezultatai

**PASS** pagal [modelių patikrą](validation.json), [kanalų palyginimą](channel_checks.json) ir [atkūrimo duomenis](rebuild.json). [Renderių sąraše](renders.json) išsaugoti 15 tikrų kadrų dydžiai ir SHA-256. 15 ir 16 numeriais pažymėti peržiūros lapai surinkti iš vaizdų, o 17 numeris yra papildomas „Cycles“ kadras.

- „Blender“ iš naujo atidarė BLEND ir į atskiras tuščias scenas importavo FBX bei abu GLB. Visur sutapo 13 tinklų pavadinimų, viena šaknis, 23 398 trikampiai, 7 medžiagos, objekto ribos ir priskyrimai. Patikrintos transformacijos, šaknies pradžia, paviršių normalės, UV0, trikampių plotai ir ekrano orientacija. Netinkamų trikampių, UV ar trūkstamų tekstūrų nerasta.
- Šaltinio detalės yra uždaros, išskyrus specialiai vienpusį ekraną. Korpuse yra susiliečiančių ir persidengiančių atskirų detalių. Vidaus susikirtimų analizė ir fizinis atsparumas netirti.
- FBX rado keturis tinkamos raiškos žemėlapius, spalvą, alfa ir emisijos parametrus. GLB tekstūros įterptos. Eksportuotojas perspėjo apie du tekstūrų mazgus vienoje glTF tekstūroje. Jis sujungė šiurkštumą ir metališkumą. Abiejų GLB kanalus palyginus su pirminiais PNG, didžiausia baito paklaida lygi 0.
- Švariai atkūrus projektą per [reproduce.ps1](../scripts/reproduce.ps1), sutapo abiejų GLB, visų penkių PBR tekstūrų ir keturių kortelių baitai. BLEND ir FBX failai skiriasi baitais, jų komponentų matmenys, skaičiai ir medžiagų priskyrimai sutampa. Pakartotinių renderių didžiausias vieno kanalo skirtumas yra 3 iš 255. Etalono failas nepakito.
- Eksportuose nėra studijos, kamerų, žaidimo šviesų ar animacijų. „Unity“, „Steam“ ir „FortressCraft Phoenix“ nepaleisti. Niekas neįkelta į išorines paslaugas.

## Ribos ir sprendimas

Nėra atlikto „Unity“ ar HDRP bandymo. Nežinoma, kaip tiksliai bus interpretuota FBX orientacija, stiklo skaidrumas, normalės, medžiagų kaukė ir emisija. Netiesioginis apšvietimas, atspindžiai, švytėjimas ir našumas naudojant daug įrenginių žaidime nepatikrinti. Ekrano duomenys ir indikatorių spalvos statiniai. Žaidimo mechanika, animacijos, modifikacijos DLL ir publikavimas neįtraukti.

**Laukiama Rido vizualinio sprendimo.** Patvirtintos stabilios versijos nėra. II etapas nepradėtas.
