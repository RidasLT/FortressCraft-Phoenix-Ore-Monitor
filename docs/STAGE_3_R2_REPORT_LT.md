# „FortressCraft Phoenix“ · Ore Monitor · III.R2

**Ridui ir „ChatGPT“ · 2026-12-27 · Ridas.OreMonitor · 0.3.0-dev.5**

## READY FOR OWNER LIVE TEST

Radau, kodėl dev.4 prietaiso nesimatė, ir tai ištaisiau. Laboratorijoje su žaidimo vaizdo nustatymais dev.4 dingsta lygiai taip, kaip aprašei, o dev.5 matomas. Įdėtos tavo tekstūros. Veikia DEMO ekranas, blankimas pagal atstumą ir keturios būsenos su garsais.

Žaidimo nepaleidau, todėl **niekas šioje ataskaitoje nėra PASS LIVE**. „Lab“ reiškia atskirą „Unity“ 6000.2.7f2 grotuvą su žaidimo HDRP nustatymais, Direct3D 12 ir RTX 4090. Jame veikia tas pats įskiepis ir tas pats rinkinys kaip pakete.

[Bandymo instrukcija](../releases/testing/v0.3.0-dev.5/OWNER_INSTRUCTIONS_LT.md) · [Vaizdų galerija](STAGE_3_R2_GALLERY.html) · [Eigos lentelė](STAGE_3_R2_PROGRESS.md)

| Etapas | Lab | Žaidime |
|---|---|---|
| R2.1 Nematomas prietaisas | PASS | NOT TESTED |
| R2.2 Tvirtinimas ir dydis | PASS | NOT TESTED |
| R2.3 Nuosavos tekstūros | PASS | NOT TESTED |
| R2.4 DEMO ekranas | PASS | NOT TESTED |
| R2.5 Ekranas pagal atstumą | PASS | NOT TESTED |
| R2.6 LED ir garsas | PASS | NOT TESTED |
| R2.7 Piktograma | PASS | NOT TESTED |
| R2.8 Našumas ir paketas | PASS | NOT TESTED |

Tai, ką patvirtinai su dev.4 (registracija, receptas, statymas ant rūdos, atmetimas, nuėmimas), nepakeista, bet su dev.5 žaidime dar nekartota.

## 1. Kodėl prietaiso nesimatė

Žaidimas objektus piešia per HDRP režimą „GPU Resident Drawer“. Tavo nustatymuose jis įjungtas, tą patį rodo ir tavo bandymo žurnalas. Šiam režimui šešėliuoklis privalo turėti atskirus variantus (`DOTS_INSTANCING_ON`). dev.4 rinkinyje yra nuosava „HDRP/Lit“ kopija, o „Unity“, ją kurdama, tuos variantus pašalino, nes toks buvo numatytasis mūsų projekto nustatymas (`m_BrgStripping = 0`). Modelis pasaulyje buvo, visos 13 dalių įjungtos, bet vaizdo plokštė jo nepiešė ir jokios klaidos nerašė.

Įrodymas – bandymas, kuriame keičiamas tik vienas dalykas. Skaičius rodo, kiek ekrano taškų užima prietaisas.

| Rinkinys | Režimas išjungtas | Režimas įjungtas, kaip žaidime |
|---|---:|---:|
| Originalus dev.4 | 70 233 | **0** |
| dev.4 turinys, perkurtas su žaidimo HDRP nustatymais | 70 233 | **0** |
| Tas pats, pakeistas tik `m_BrgStripping` | 70 233 | **70 233** |
| Galutinis dev.5 paketas | 67 819 | **67 819** |

| dev.4, režimas išjungtas | dev.4, režimas įjungtas | dev.5, režimas įjungtas |
|---|---|---|
| ![dev.4 matomas](../assets/renders/unity/dev.5/cause_dev4_drawer_off.png) | ![dev.4 nematomas, lieka tik kontrolinis kubas](../assets/renders/unity/dev.5/cause_dev4_drawer_on.png) | ![dev.5 matomas](../assets/renders/unity/dev.5/cause_dev5_drawer_on.png) |

III.R1 kadrai to neparodė, nes tuometiniuose HDRP nustatymuose šis režimas buvo išjungtas.

**Kaip tai patvirtinti pačiame žaidime.** Kol dar įdiegtas dev.4, atsistok prie nematomo monitoriaus ir **Settings → Graphics → GPU Resident Drawer** perjunk į **Off**. Pakeitimas galioja iškart. Jei monitorius atsiras, priežastis patvirtinta.

### Ką pataisiau

- **Variantai palikti** (`m_BrgStripping` = KeepAll). Kūrimas nutrūksta su klaida, jei jų trūksta bent vienam praėjimui.
- **Pridėta `LODGroup`.** Tas pats režimas slepia viską, kas mažiau nei 1 % ekrano aukščio. Bandyme be jos LED dingo tarp 45 ir 60 m, su ja matomi ir iš 120 m.
- **Pastovus bandymas.** Tikras įskiepis ir rinkinys piešiami abiem režimais, ir plotas turi sutapti.
- **Įrašas žurnale.** Pirmas pasaulyje atsiradęs modelis į `Player.log` įrašo vietą, atstumą iki kameros ir piešimo režimą.

### Ką dar tikrinau

| Sritis | Išvada |
|---|---|
| Esybės kūrimas ir gyvavimas | Veikia. Tavo žurnale yra `Build accepted`, nuėmimas pavyko |
| Modelio registravimas žaidimo sąraše | Modams vietos nėra, žr. 2 skyrių |
| Pagrindinė gija | Modelis kuriamas tik žaidimo kvietime `UnityUpdate`, kuris vyksta pagrindinėje gijoje |
| Rinkinio įkėlimas, objekto ir dalių įjungimas | Veikė ir dev.4: 13 dalių, visos įjungtos |
| Sluoksniai ir kamera | Sluoksnis 0. Žaidimo kamera pagal atstumą slepia tik 21 ir 27 sluoksnius |
| Padėtis, mastelis, kryptis | Teisingi, prietaisas telpa savo langelyje |
| **HDRP šešėliuoklio suderinamumas** | **Čia buvo klaida** |
| Segmento iškrovimas ir valymas | Pastačius ir pašalinus 4000 prietaisų nelieka nieko |

## 2. Tvirtinimas ir dydis

**Kaip tai daro žaidimas.** Fakelas (Torch) modelį gauna iš fiksuoto žaidimo sąrašo (`SpawnableObjectManagerScript.maSpawnableObjects`, atskiri įrašai grindims, sienai ir luboms). Modo blokui žaidimas grąžina tuščią reikšmę. Todėl prietaisas žaidimo modelio atsisako (`RefuseGameObject`) ir savą susikuria žaidimo kvietime `UnityUpdate`. Pašalina jį `UnitySuspended`, `DropGameObject`, `OnDelete` ir `CleanUp`. Atskiros kūrimo sistemos nėra.

**Dydis.** 0,98 m pločio, 0,76 m aukščio, 0,16 m storio, bloko siena – 1 × 1 m. Pločio daugiau nebėra, o aukštis mažesnis, nes modelis netempiamas.

**Kryptys.** Patikrintos 24 padėtys: šešios pusės po keturis pasukimus. Vaizdas iš priekio visur vienodas. Tarpas iki rūdos 0,000 mm, už bloko ribų neišsikiša. Ant šonų tekstas stovi tiesiai, ant viršaus ir apačios atsisuka į žaidėją. Žaidimo sukimo veiksmas (R) pasuka prietaisą po 90°.

| Ant rūdos | Šonas prie rūdos |
|---|---|
| ![Prietaisas ant rūdos](../assets/renders/unity/dev.5/09_on_ore_block.png) | ![Galinė plokštė liečia rūdą](../assets/renders/unity/dev.5/contact_edge.png) |

**Išlikimas.** Prietaisas saugo savo langelį, pusę ir pasukimą, nuo atraminės rūdos nepriklauso. Įrašymo formatas nepakeistas: dev.4 įrašas atsidaro su dev.5 ir atvirkščiai. Tikro pasaulio įkėlimo netikrinau.

**Rūdos patikra** ta pati: iš 404 žaidimo blokų priimama 17 rūdų, akmuo, pastatai ir mašinos atmetami.

## 3. Tavo tekstūros

Rasti 25 PNG aplanke `assets/textures/Ridas_Final`, visi 2048 × 2048, ir projektas `Ridas_Final.spp`. FBX medžiagų pavadinimai sutampa su tavo septyniais rinkiniais.

| Rinkinys | BaseMap | Metalas (R) | AO (G) | Detalės (B) | Glotnumas (A) | Normalės |
|---|---|---|---|---|---|---|
| AR cover (stiklas) | spalva ir skaidrumas, alfa 0,05–0,51 | 0–85 | 255 | 0 | 121–235 | plokščios |
| Armour atlas (korpusas) | spalva, neskaidri | 30–237 | 0–255 | 0 | 103–255 | yra |
| Display | viena spalva 8, 12, 16 | 0 | 255 | 0 | 204 | plokščios |
| LED × 4 | viena spalva 57, 255, 20 | 0 | 255 | 0 | 191 | plokščios |

### Trūkstami ir netinkami kanalai

- **Opacity** reikia tik stiklui. Jis yra BaseMap alfa kanale ir tinkamas. Kitos medžiagos lieka neskaidrios.
- **AO** nupieštas tik korpusui. Kitur 255, o tai neutrali reikšmė, taisyti nereikėjo.
- **Emissive** yra tik LED. Korpusui, stiklui ir ekranui jo nereikia.
- **Normalės** yra +Y krypties, kaip reikia „Unity“. Žalio kanalo neverčiau.
- **20 iš 25 failų yra vienos spalvos.** Jų reikšmės įrašytos medžiagose kaip skaičiai. Penki tikri paveikslai nukopijuoti baitas į baitą.
- **Viena tikra klaida: kita UV išklotinė.** „Painter“ tekstūros nupieštos ant kitos išklotinės nei FBX. Uždėjus jas tiesiai ant FBX, vaizdas subyrėtų. Išklotinę atkūriau iš tavo `.spp` ir pritaikiau visiems 23 398 trikampiams. Forma nepasikeitė, didžiausias skirtumas nuo FBX – 0,0001 mm.

### Ar atitinka tavo projektą

Kairėje tavo nepakeisti failai „Blender“ programoje, dešinėje – galutinis rinkinys.

![Palyginimas su „Blender“](../assets/renders/unity/dev.5/compare_blender_unity.png)

| Priekis | Etalonas, RGB | dev.5, RGB |
|---|---|---|
| Oranžiniai dažai | 106, 64, 37 | 107, 62, 33 |
| Metalas | 71, 71, 72 | 69, 69, 69 |
| LED | 84, 254, 42 | 57, 251, 22 |

Kontūras sutampa 99,3–99,7 %. Įbrėžimai ir nusidėvėjimas yra tose pačiose vietose (koreliacija 0,80–0,88).

### Kur sąmoningai nukrypau nuo eksporto

| Kas | Eksporte | dev.5 | Kodėl |
|---|---|---|---|
| Ekrano ir LED paviršius | nemetalinis, glotnumas 0,80 ir 0,75 | visiškai matinis | Nuo žibinto ekranas nublukdavo, skaičių kontrastas krisdavo iki 1,1 |
| LED emisija | 5,0 | 1,0–2,0 pagal būseną | Prie stipresnės emisijos žaidimo tonų korekcija raudoną paverčia oranžine, žalią – gelsva |
| LED pagrindo spalva | 100 % | 20 % | Ryškioje šviesoje išblukdavo būsenos spalva |
| Korpuso AO stiprumas | 1,0 | 0,75 | Toks buvo tavo „Painter“ peržiūros nustatymas |
| Stiklo atspindžiai | – | silpnėja kartu su skaidrumu | Taip juos rodo ir „Painter“ |

**Rekomendacija.** Iš labai arti dažų nusidėvėjimo kraštai atrodo kvadratuoti. Taip pat jie atrodo ir tavo nepaliestuose failuose, nes korpusui 2048 × 2048 atlase tenka 0,44 taško milimetrui. Eksportavus korpusą 4096 × 4096 kraštai būtų dvigubai smulkesni.

## 4. DEMO ekranas

![Ekranas iš arti](../assets/renders/unity/dev.5/04_display_closeup.png)

Keturi paruošti skydeliai, po vieną būsenai. Kiekviename yra rūda, likęs ir pradinis kiekis, procentai, eigos juosta, greitis per minutę, likęs laikas, būsena ir žyma DEMO. Skaičiai tarpusavyje sutampa, pavyzdžiui, 248 560 vnt. po 320 per minutę yra 12 h 57 min. Tikras rūdos skaičiavimas neįjungtas.

Kontrastas matuotas lyginant tekstą su jo fonu. Riba – 3.

| Sąlygos | Mažiausias kontrastas |
|---|---|
| 1,2–3 m, be žibinto | 8,4 |
| 1,2–3 m su žibintu, 27 padėtys ir stiprumai | 3,7 |
| Žibinto atspindys tiksliai ekrano viduryje | 5–7 iš 7 reikšmių virš ribos |
| Žaidimas sumažinęs raišką iki 55 % / 32 % | 7,3 / 5,5 |
| Raiška 23 %, iki 2 m | 4,5 |

Pirmas variantas su žibintu buvo neįskaitomas, todėl ekranas tapo matinis. Papildomų šviesos šaltinių nėra.

![Ekranas su žibintu](../assets/renders/unity/dev.5/headlamp_standing.png)

## 5. Ekranas pagal atstumą

| Atstumas | Ryškumas | Kraštų aštrumas |
|---|---:|---:|
| iki 10 m | 100 % | 100 % |
| 15 m | 89 % | 72 % |
| 20 m | 64 % | 16 % |
| 25 m | 35 % | 4 % |
| 30 m | 13 % | 2 % |
| 35 m | 2 % | – |
| nuo 40 m | 0 | – |

| 10 m | 20 m | 30 m | 40 m |
|---|---|---|---|
| ![10 m](../assets/renders/unity/dev.5/distance_10m.png) | ![20 m](../assets/renders/unity/dev.5/distance_20m.png) | ![30 m](../assets/renders/unity/dev.5/distance_30m.png) | ![40 m](../assets/renders/unity/dev.5/distance_40m.png) |

Kadrai daryti pro ilgą objektyvą, kad matytųsi pats efektas. Žaidėjo akimis prietaisas iš toli daug mažesnis, tie vaizdai yra galerijoje.

- **Kaip veikia.** Mažas priedas prie „HDRP/Lit“: kiekvienam ekrano taškui apskaičiuojamas atstumas iki kameros, pagal jį mažinamas ryškumas ir imamas minkštesnis tekstūros lygis (mip) keturiais mėginiais. Nėra papildomų kamerų, „RenderTexture“ ar viso vaizdo efektų.
- **Tolygu.** Per 25 cm ryškumas pakinta daugiausia 1,5 %. Stovint vaizdas nemirga. Nuėjus ir grįžus jis tas pats.
- **Tik ekranas.** LED nesikeičia visai, korpusas – iki 2,8 % (dėl mažesnio dydžio kadre).
- **40 m** vaizdas sutampa su išjungto ekrano vaizdu taškas į tašką.
- **Derinimas.** Ribos, kreivė, liejimasis ir ryškumas yra faile [OreMonitorSettings.cs](../src/OreMonitorSettings.cs). Rinkinio perkurti nereikia, tik įskiepį.

**Radinys dėl žaidimo raiškos.** Žaidimas pats sumažina vaizdo raišką ir paskui ją padidina, o tavo DLSS modas režime „UltraPerformance“ piešia 1344 × 756 ir didina iki 4K. Pirmasis mano variantas tada rodė dvigubas raides, 25–30 m kraštai buvo 4–5,5 karto aštresni nei turėtų. Ištaisiau, dabar skirtumas ne didesnis kaip 1,1 karto. Tikrinta su žaidimo STP metodu, su pačiu DLSS modu – ne.

![30 m: visa raiška, 32 % prieš pataisą, 32 % po pataisos](../assets/renders/unity/dev.5/scaled_30m.png)

Kairėje visa raiška, viduryje 32 % prieš pataisą, dešinėje 32 % dabar.

## 6. LED ir garsas

| ACTIVE | PAUSED | LOW RESOURCE | DEPLETED |
|---|---|---|---|
| ![ACTIVE](../assets/renders/unity/dev.5/05_state_active.png) | ![PAUSED](../assets/renders/unity/dev.5/06_state_paused.png) | ![LOW RESOURCE](../assets/renders/unity/dev.5/07_state_lowresource.png) | ![DEPLETED](../assets/renders/unity/dev.5/08_state_depleted.png) |

LED spalva ekrane tamsoje ir ryškioje šviesoje skiriasi daugiausia 2 vienetais iš 255. Bendras vaizdo švytėjimas ir apšvietimas nekeičiami.

| Būsena | Failas | Girdimas iki | Kartojasi | Garsumas | Lygis 1 m | Lygis 10 m | Riboje |
|---|---|---:|---|---:|---:|---:|---|
| Žalia | ZS_Active | 5 m | be pertraukos | 8 % | −47 dB | – | tyla |
| Geltona | GS_Paused | 20 m | kas 30 s | 20 % | −37 dB | −43 dB | tyla |
| Raudona | RS_LowResource | 20 m | kas 15 s | 25 % | −36 dB | −41 dB | tyla |
| Balta | BS_Depleted | 20 m | kas 5 s | 30 % | −33 dB | −39 dB | tyla |

- **Garsumas žaidime.** Šioje žaidimo versijoje yra tik bendras garsumas (Master Volume), atskiro efektų garsumo ar nutildymo mygtuko nėra. Garsai jo klauso: per pusę sumažinus lygis krinta per pusę, ties 0 – visiška tyla.
- **Vienu metu.** Visus prietaisus aptarnauja septyni bendri erdviniai šaltiniai: iki trijų nuolatinių garsų ir iki keturių signalų, pirmenybė artimiausiems. Prietaisas savo šaltinio neturi, todėl seno ir naujo garso sumaišyti negali.
- **Nutraukimas.** Nuėmus prietaisą ar iškrovus segmentą garsas dingsta iškart.
- **Failai.** Originalai stereo ir nepaliesti. Erdviniam garsui padarytos mono kopijos su labai trumpu pradžios ir pabaigos perėjimu, kad nespragsėtų.
- **ZS_Active buvo apie 20 dB tylesnis už kitus** (−41,4 LUFS, kiti apie −21). Kopiją pagarsinau 20,1 dB. Kitaip 8 % garsumo beveik nesigirdėtų.
- **Nuolatinio garso siūlė.** Per 34 s nerasta nei tarpo, nei spragtelėjimo.

**DEMO perjungimas.** Nusitaikius į prietaisą, žaidimo „Interact“ veiksmas (E) pereina į kitą būseną. Statymas, kasimas ir sukimas lieka savo vietoje. Būsena neįrašoma. Visas valdiklis yra viename faile [OreMonitorDemo.cs](../src/OreMonitorDemo.cs), ištrynus jį funkcija dingsta.

## 7. Piktograma

![Nauja piktograma](../assets/icons/dev.5/Inventory_256.png)

Tikras modelis su tavo tekstūromis, žalia būsena ir DEMO ekranu, pasuktas 36°, fonas skaidrus. Žaidimui skirtas dydis tas pats, 64 × 64. Dideli originalai yra `assets/icons/dev.5`, senos piktogramos nepaliestos. Modų sąraše žaidimas savos piktogramos ir toliau nerodo, jo meniu nekeičiau.

## 8. Našumas

Išmatuota laboratorijoje: 4K, RTX 4090, visi prietaisai kadre ir apšviesti. Tai prietaisų pridėtas laikas vienam kadrui, visas kadras truko 4–5 ms.

| Prietaisų | Su GPU Resident Drawer | Be jo |
|---:|---:|---:|
| 0 (kontrolė) | −0,06 ms | −0,02 ms |
| 1 | 0,02 ms | 0,19 ms |
| 10 | 0,22 ms | 0,23 ms |
| 50 | 0,28 ms | 0,50 ms |
| 100 | 0,34 ms | 0,72 ms |

- Pakartojus matavimą skaičiai skyrėsi ne daugiau kaip 0,14 ms, todėl mažiausi skirtumai lentelėje yra matavimo paklaida.
- Pirmas prietaisas per sesiją kadrą sulaiko maždaug 60 ms. Kiti – ne.
- Tekstūros užima 69 MB vaizdo atminties, visiems prietaisams bendrai.
- Garso planavimas su 100 prietaisų trunka apie 2,3 µs per kadrą, papildomos atminties neskiria.
- 100 prietaisų pridėjo tik 500 scenos objektų: jokių naujų medžiagų, tinklelių, tekstūrų, šviesų ar kamerų.

**Vertinimas, ne matavimas.** Žaidime turėtų būti panašiai, nes prietaisai piešiami tuo pačiu būdu. Tikro žaidimo kadrų dažnio nematavau.

![100 prietaisų](../assets/renders/unity/dev.5/wall_100.png)

## 9. Kompiliavimas ir paketas

- [Kompiliavimas](../logs/R2/compile-dev5.log): 0 klaidų, 0 įspėjimų. Perkūrus iš to paties kodo gaunamas toks pat failas.
- Autorius Ridas, pavadinimas Ore Monitor, ModId ir vardų sritis `Ridas.OreMonitor`, failas `plugin_Ridas.OreMonitor.dll`. Aplankas `Ridas.OreMonitor/1` ir sveikas versijos skaičius sutampa su tuo, ko reikalauja žaidimo įkėliklis. Taip išdėstyti ir kiti tavo įdiegti modai. Versija 0.3.0-dev.5 vienoda bibliotekoje, nustatymuose ir aprašyme.
- Receptas, daiktas ir blokas nepakeisti: tie patys failai kaip tavo patikrintame dev.4.
- Išskleidus ZIP rasti lygiai [aštuoni reikalingi failai](../logs/R2/package-0.3.0-dev.5-files.sha256). Kūrimo failų, originalių garsų ar žaidimo bibliotekų nėra.

```text
releases\testing\v0.3.0-dev.5\Ridas.OreMonitor-0.3.0-dev.5.zip    14 405 877 baitai
SHA-256  10686D19CD18B8FAAF4B08B5A9C157EDEA5AC39F5ED80E8BC1D0919311B5C065
```

Greta yra `CHANGELOG.md`, `OWNER_INSTRUCTIONS_LT.md` ir `SHA256SUMS.txt`.

### Patikros su išskleistu paketu

| Bandymas | Rezultatas | Žurnalas |
|---|---|---|
| Sutartys su tikromis žaidimo bibliotekomis (įkėliklis, receptas, rūdos, kryptys, įrašymas) | 44 iš 44 | [native](../logs/R2/native-extracted-e.log) |
| Matomumas abiem piešimo režimais | plotas vienodas | [drawer](../logs/R2/dev5-drawer-final.log) |
| Tvirtinimas | 4 iš 4 | [mount](../logs/R2/dev5-mount-final.log) |
| LED iš toli | 3 iš 3 | [far](../logs/R2/dev5-far-final.log) |
| Atstumo efektas | 7 iš 7 | [fade](../logs/R2/dev5-fade-final.log) |
| Sumažinta raiška | 9 iš 9 | [scale](../logs/R2/dev5-scale-final.log) |
| Žibintas | 3 iš 3 | [lamp](../logs/R2/dev5-lamp-final.log) |
| LED spalvos | 8 iš 8 | [calib](../logs/R2/dev5-calib-final.log) |
| Garsas | 19 iš 19 | [audio](../logs/R2/dev5-audio-final.log) |
| Valymas ir pakartotinis įkėlimas | 7 iš 7 | [leak](../logs/R2/dev5-leak-final.log) |
| Našumas | 6 iš 6 | [perf](../logs/R2/dev5-perf-final.log) |

Paskui viską pakartojau su ZIP, išskleistu iš `releases` aplanko. Visi bandymai vėl pavyko, žurnalai yra `logs/R2/published-*.log`.

Pakartoti galima iš projekto šaknies:

```powershell
& scripts\R2\test.ps1 -Tests drawer,mount,fade -Package 'build\R2\pack\e\checked\Ridas.OreMonitor\1'
```

## 10. Kas lieka neaišku

- **Viskas, ką gali parodyti tik žaidimas:** matomumas, išvaizda tikrame apšvietime, garsumas tarp žaidimo garsų, pasaulio įkėlimas, nuėjimas ir grįžimas.
- **Kiti grafikos modai.** Su DLSS Enabler, Global Illumination ir Fog Research nebandyta. Pirmą kartą geriau juos išjungti.
- **Žibinto atspindys** stikle gali uždengti dalį skaičių, jei pataiko tiesiai į juos. Stiklo tekstūra tavo, todėl jos neslopinau. Jei trukdys, tai galima sušvelninti.
- **Labai maža raiška.** Žaidimui nukritus iki 23 %, iš 3 m rūdos pavadinimas sunkiai įskaitomas. Iš 2 m įskaitomas.
- **Priartinimas (Z)** ekrano neišryškina, nes skaičiuojamas tikras atstumas.
- **Garsų licencija** nepatvirtinta. Paketas tinka tik tavo bandymui.
- **Ant žemės gulintis daiktas** tebėra standartinis žaidimo modelis, kaip ir dev.4.

## 11. Tavo bandymas

Visi žingsniai su lentelėmis yra [instrukcijoje](../releases/testing/v0.3.0-dev.5/OWNER_INSTRUCTIONS_LT.md). Trumpai:

1. **Dar su dev.4** išjunk GPU Resident Drawer ir pažiūrėk, ar monitorius atsiranda (neprivaloma).
2. **Įdiek dev.5** į `Mods\Ridas.OreMonitor\1`, dev.4 aplanką pasilik kitur.
3. **Matomumas.** Seni nematomi monitoriai turi pasirodyti patys, naujas – vos pastačius.
4. **Tvirtinimas.** Šešios pusės, sukimas R, atmetimas ant akmens.
5. **Ekranas.** Skaitymas iš 1–3 m, žibintas L.
6. **Atstumas.** Nuo 5 iki 45 m ir atgal, žymės ties 10, 20, 30 ir 40 m.
7. **Būsenos.** E perjungia keturias būsenas, prie kiekvienos patikrink spalvą, garsą, jo ribą ir kartojimą.
8. **Išlikimas.** Nuėmimas (grįžta vienas), rūdos iškasimas, įrašymas ir įkėlimas, nuėjimas toliau nei 300 m.

Atsiųsk kelias ekrano nuotraukas, `Player.log` ir trumpą atsakymą: veikia, neveikia arba nebandyta.

## 12. Ko nelietė šis darbas

Žaidimas ir „Steam“ nepaleisti, į Mods nieko neįdiegta, pasauliai, kiti modai ir ankstesni leidimai nepakeisti. Tavo „Blender“, FBX, GLB, tekstūros, garsai ir „Painter“ projektas nepakeisti, jų kontrolinės sumos sutampa su pradinėmis.

Projekte pakeitiau: įskiepio kodą `src`, „Unity“ projekto grafikos nustatymus ir į `Archive~/R1` perkėliau dešimt senų redaktoriaus failų. Ankstesnės versijos yra `backups/R2`. Iš tavo failų padarytos kopijos su pradinėmis ir naujomis sumomis surašytos [derived-assets.json](../logs/R2/derived-assets.json).

**Galutinis verdiktas: READY FOR OWNER LIVE TEST.** III.R2 baigtas, IV etapas nepradėtas.
