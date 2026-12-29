# Ore Monitor · V etapas · v0.5.0

Ridas ir ChatGPT · 2026-12-29 · Claude (perėmė darbą iš Codex Astra)

Būsenos žodžiai: **PASS LIVE** – patikrinta žaidime; **PASS AUTOMATED** – praėjo automatinis bandymas laboratorijoje; **PASS STATIC** – patikrinta skaitant kodą ar failus; **PARTIAL**; **FAIL**; **NOT TESTED**; **BLOCKED**. Žaidimas ir „Steam“ nepaleisti, todėl PASS LIVE šiame leidime nėra.

**Būsena: READY FOR OWNER LIVE TEST.** V etapas nepriimtas. Jį priima Ridas ir ChatGPT po bandymo žaidime. VI etapas nepradėtas. „Steam Workshop“ leidimas neruoštas.

## Astra ir Claude: kas ką padarė

Astra (Codex) dirbo 2026-12-29 12:39–12:55 ir sustojo pasiekusi naudojimo limitą, vykdydama `stage.ps1 rc1; check.ps1 rc1 c`. Jos atsarginės kopijos (dev.5 būklė prieš darbą): `backups/V/src`, `backups/V/OreMonitorDisplay.hlsl`. Claude perskaitė jos sesijas, šaltinius ir žurnalus, paleido visus jos bandymus ir tęsė nuo tos vietos.

| Sritis | Astra (Codex) | Claude |
|---|---|---|
| RESUMING stabilumas | Padaryta: 8 s sustojimo patvirtinimas, WorkSignal.Blocked, Reading.Extracting ir Intermittent, Core Intermittent.cs. Jos ataskaita: core 341/341, native 81/81. | Patikrinta: visi bandymai praeina ir su galutiniu leidimu. Kodas nekeistas. |
| LED hex paletė | Padaryta: hex spalvos, DimRed, lęšio spalva, Core LampTest.cs. Raudonos emisija sumažinta iki 0,63, todėl glow:colours krito (49/56). | Pataisyta raudona: emisija grąžinta į dev.5 (1,375; 0; 0,069), lęšis lieka #FF0000. glow:colours 56/56. Pritaikyti LampTest.cs ir LedTest.cs. |
| Aplinkos šviesa | Padaryta: EnvironmentalLights.cs, SupportTest.cs. Bandymas nepaleistas. | Paleista pirmą kartą: support 24/24. Kodas nekeistas. |
| Žiūrėjimo kampas | Padaryta: šešėliavimo kodas, AngleTest.cs. Bandymas nepaleistas. | Paleista pirmą kartą: angle 32/32. Kodas nekeistas. |
| Laikrodis ir telemetrija | Padaryta pagal Rido patvirtinimą („Patvirtinu abu“). | Pataisytas scene:start bandymas, kuris krito dėl animacijos fazės tarp dviejų kadrų (10/12 → 12/12). Kodas nekeistas. |
| D3 žiedas, G1 grąžtas | Nepradėta: pažymėta BLOCKED, nes trūko galutinių failų. | Padaryta viskas: veidas be oktagono ir kirtiklio, LCD bundle su abiem piktogramomis, šešėliavimas, valdymas iš plugin, MotionTest.cs perrašytas ir įjungtas. |
| Našumas | MatrixTest.cs parašytas, nepaleistas. | Paleista: matrix, perf ir poros dev.5 / 0.5.0. Rastos ir pataisytos dvi regresijos: pirmo monitoriaus vėlavimas (138 → 108 ms galutiniame ZIP, riba 120, dev.5 – 112) ir 10,7 MiB nereikalingų tekstūrų LCD bundle (58 → 47 MiB, dev.5 – 44). Pridėta atminties patikra. |
| Mutantai, leidimas, ataskaita | Parašytas 1 mutantas (stop-confirmation-too-short), nepaleistas. Leidimas ir ataskaita nepradėti. | Padaryta: 3 nauji mutantai, visi 33 paleisti (33/33 sugauti), release.ps1, pairs.ps1, sums.ps1, pictures.py, ZIP, dokumentai, ši ataskaita. |
| HTML peržiūra | Sukurta `docs/design/OreMonitor_Animation_Preview.html` (patvirtinimo vartams). | Pagal visuotinę taisyklę naujų peržiūrų nekurta. Astros failas paliktas, į paketą nepatenka. |

## 1. Santrauka

- **D3 žiedas**: patvirtintas skaidrus žiedas sukasi aplink nekintamą rūdos piktogramą pagal laikrodžio rodyklę, 6 s per apsisukimą. Statinis oktagonas pašalintas iš veido.
- **G1 grąžtas** vietoj kirtiklio: patvirtinti 16 kadrų po 60 ms. Sukasi tik vidinis grąžtas ir tik tada, kai kasėjas iš tikrųjų kasa. Kasimui sustojus, grąžtas iškart grįžta į ramybės kadrą.
- **Laikrodis ir telemetrija** (Astra, Rido patvirtinta): rodyklė sukasi tik su tikru ETA, žymės bėga tik kasant arba SCANNING būsenoje.
- **LED** pagal užsakymo hex paletę ir laikus. Raudona pataisyta: vėl raudona, ne oranžinė.
- **Aplinkos šviesa**: 4 HDRP stačiakampės šviesos kiekvienam iš 10 artimiausių monitorių, apie 9 cm ant atramos paviršiaus.
- **LCD žiūrėjimo kampas** (Astra) ir **stabilesnis RESUMING** (Astra).
- Automatiniai bandymai su failais, išskleistais iš galutinio ZIP: 42 rinkiniai, 1019 patikrų, 0 nepavyko – **PASS AUTOMATED** (dev.5: 38 rinkiniai, 874). Mutantai: 33 iš 33 sugauti (dev.5: 29/29). Saugomi failai: 14 119 iš 14 134 nepakeisti, 15 skirtumų – Rido dev.5 įdiegimas ir kito modo atnaujinimas 2026-12-28, ne V etapas.
- Žaidime nieko nepatikrinta: **NOT TESTED**. DLSS ir GI: **NOT TESTED**. Tai daro Ridas pagal OWNER_INSTRUCTIONS_LT.md.

## 2. Pakeisti failai

Lyginama su dev.5 (`backups/V/src`, `backups/V/OreMonitorDisplay.hlsl`). A – Astra, C – Claude.

| Failas | Kas | Pakeitimas |
|---|---|---|
| src/Mining.cs | A | 8 s sustojimo patvirtinimas RESUMING metu, Blocked → iškart PAUSED, Reset(resumeOnWake). |
| src/NativeMiners.cs | A | Stopped (energija) ir Blocked (užsikimšęs, pilnas, įstrigęs, nėra mašinos) atskirti. |
| src/Deposit.cs | A | Reading.Extracting ir Intermittent, Equals su jais. |
| src/Survey.cs | A | Pace.Resuming, RESUMING išlieka perstačius vaizdą. |
| src/OreMonitorView.cs | A | EyeDistance, CheckSupport, SupportUntil, HasLights, WantsLights. |
| src/EnvironmentalLights.cs | A | Naujas: 4 stačiakampės šviesos, telkinys iki 10 monitorių, atsarginės taškinės šviesos. |
| src/Lamps.cs | A | Lamp.DimRed, Lens(), Output() šviesoms. |
| src/OreMonitorSettings.cs | A, C | A: hex paletė, versija 0.5.0. C: raudonos emisija (1,375; 0; 0,069) ir toneBlue parametras, RingRevolution 6 s, DrillFrameTime 0,06 s, DrillFrames 16. |
| src/Screen.cs | A, C | A: laikrodžio ir telemetrijos fazės. C: rūdos piktograma 144 px tiesinėje šviesoje, D3 ir G1 fazės bei vėliavos, sustojusio žiedo kampas. |
| src/OreMonitorScene.cs | A, C | A: šviesų atnaujinimas, Breathe lygis. C: fazės skelbiamos visiems budintiems monitoriams su judančiu ekranu (D3/G1 matomi iki 35 m). |
| src/OreMonitorAssets.cs | A, C | A: lęšio spalva ir atspindys. C: D3/G1 tekstūros iš LCD bundle, naujas LCD bundle SHA, abiejų bundle failų skaitymas ir SHA-256 skaičiuojami lygiagrečiai fone, ne pagrindinėje gijoje. |
| src/OreMonitor.csproj, src/mod.config | A | Versija 0.5.0, išvestis build/V/plugin. |
| unity/…/Shaders/OreMonitorDisplay.hlsl | A, C | A: laikrodis, telemetrija, žiūrėjimo kampas. C: D3 ir G1 sluoksniai. |
| unity/…/Editor/StageVBuild.cs | A, C | A: sukurtas. C: perrašytas, LCD bundle su D3Ring ir G1Drill, importo nustatymų patikra; skydelio medžiaga išvedama iš Rido medžiagos (žr. žemiau). |
| unity/…/Assets/Ridas/LCD/ | C | Nepakeistos patvirtintų D3 ir G1 PNG kopijos. Mat_OreMonitor_Display_LCD.mat – išvestinė Rido Mat_OreMonitor_Display.mat kopija: viskas identiška (šešėliavimas, raktažodžiai, eilė 2225, visos reikšmės, StageVBuild tai patikrina), tik _EmissiveColorMap vietoje RF_Panel_Active (4096 × 2048, niekada nerodomas, nes plugin ten įdeda ekrano tekstūrą) įdėtas 4 × 4 juodas laikiklis LCD_EmissionPlaceholder.asset. Rido medžiaga nepakeista. |
| OreMonitor/Face.png (pakete) | C | Iš dev.5 veido pašalinti tik oktagonas ir kirtiklis (scripts/V/face.py, 6523 pikseliai; visa kita patikrinta kaip identiška). |
| OreMonitor/oremonitor_fade (pakete) | C | LCD bundle: skydelio šešėliavimas, skaitmenų perėjimas, D3 ir G1. SHA-256 ED8798A2…42CA (build/V/lcd2). Ankstesnis 724D970D…E153 (build/V/lcd) nešė RF_Panel_Active kopiją, +10,7 MiB. |
| tests/V/Core | A, C | A: Intermittent.cs, LampTest.cs. C: LampTest.cs raudonai. |
| tests/V/Harness | A, C | A: AngleTest.cs, SupportTest.cs, MatrixTest.cs. C: MotionTest.cs perrašytas ir įjungtas; SceneTest.cs ir LedTest.cs pritaikyti; Studio.Phases(); LoadTest.cs – nauja tekstūrų atminties patikra (< 49 MiB). |
| scripts/V | A, C | A: nukopijuoti ir pritaikyti IV.R4 įrankiai. C: face.py, release.ps1, pairs.ps1, pairs.py, sums.ps1, pictures.py; measure.py ir mutants.py papildyti; check.ps1 ir mutants.py naudoja projekto Pillow ir NumPy (build/R2/pylib). |

Nepakeista: oremonitor_assets (modelis, tekstūros, stiklas, garsai; D9C544DC…36B9F2), Marks.bin, Menu_256.png, BlockPreview, XML, rūdų piktogramų failai. Iš 11 paketo failų pasikeitė 4: plugin, mod.config, Face.png ir oremonitor_fade.

## 3. RESUMING (Astra)

Kriterijai, dokumentuoti pagal užsakymo §3 (Rido „10 s“ nėra fiksuotas):

| Kada | Kas rodoma |
|---|---|
| Sustojęs kasėjas vėl kasa | RESUMING iškart, greitis ir ETA „---“, ACTIVE kilpa |
| RESUMING metu kasėjui trūksta energijos (Stopped) | Lieka RESUMING. Grąžtas ir telemetrija sustoja per pirmą apklausą. Vidurkis pradedamas iš naujo |
| Sustojimas trunka 8 s be pertraukos | PAUSED (5 s pertrūkiai energijos trūkumo įrašuose + 1 s apklausa + 2 s atsarga) |
| Užsikimšęs, pilnas, įstrigęs, mašinos nėra (Blocked) | PAUSED iškart |
| Kasama be pertraukos, kol įprastas 60 s vidurkis duoda greitį iš pilnų ciklų | ACTIVE. Laboratorijoje 31–40 s po paskutinio sustojimo |
| LOW RESOURCE ar DEPLETED | Visada svarbesni už RESUMING |

Rezultatai: Core VINTER 5/15/30 m: „120 s in RESUMING despite 7 s gaps“, „every sample during the eight-second stop confirmation“, „fresh full cycle after last interruption, never the intermittent rate“, LOW RESOURCE ir DEPLETED pirmenybė – **PASS AUTOMATED** (core 342/342). GPU: motion „an interrupted cutter stays RESUMING with activity on/off/on and no ETA“ – **PASS AUTOMATED**. Žaidime: **NOT TESTED**.

## 4. D3 žiedas (Claude)

- Šaltinis: `docs/design/references/D3/D3_Ring_Transparent.png`, nekeistas (SHA-256 3DF5CA0E…4114), bundle kaip D3Ring, 512 × 512 RGBA32, 10 mip lygių, be suspaudimo.
- Vieta: centras ten pat, kur buvo piktogramos centras (168; 201 LCD pikseliai), spindulys 140 px, iki pavadinimo teksto lieka 7 px. Žiedo vidinė anga 78,75 px.
- Rūdos piktograma: ta pati, iš to paties bundle, tik sumažinta nuo 204 iki 144 px (proporcijos išlaikytos), kad matoma kubo dalis (~75 px spindulys) tilptų į angą. Mažinama tiesinėje šviesoje su premultiplied alfa. Piktograma niekada nejuda: GPU bandymas „ore icon 0“ pikselių pokyčio visose būsenose.
- Judesys: pagal laikrodžio rodyklę, 6 s per apsisukimą, tolygiai. GPU matavimas: 6,0° per 0,1 s, trys žingsniai iš eilės ACTIVE ir PAUSED, atitikimas 1,00. Po 6 s vaizdas identiškas pradžiai.
- Kada sukasi: SCANNING, ACTIVE, PAUSED, RESUMING, LOW RESOURCE (telkinys analizuojamas). Sustoja: DEPLETED, STALE, CHANGED, SCAN LIMIT, UNAVAILABLE. Sustojęs žiedas lieka tame kampe, kurį rodė paskutinį kartą (GPU: „DEPLETED holds the D3 ring where it stopped“, 0 pikselių šuolio). **Rido sprendimas**: ar žiedas turi suktis ir PAUSED būsenoje.
- Rezultatas: **PASS AUTOMATED** (motion 26/26). Žaidime: **NOT TESTED**.

## 5. G1 grąžtas (Claude)

- Šaltinis: `docs/design/references/G1/G1_Drill_2D_SpriteSheet.png`, nekeistas (SHA-256 D3EF2DE5…24F0), bundle kaip G1Drill, 512 × 768 (4 × 4 kadrai po 128 × 192). GIF kadrai patikrinti kaip identiški lapo kadrams, 0 kadras identiškas G1_Drill_2D_Static.png.
- Vieta: vietoj kirtiklio, centras (131; 555,5), mastelis 0,7 (89,6 × 134,4 px). Kirtiklis pašalintas iš veido.
- Judesys: 16 kadrų po 60 ms (960 ms ciklas), kaip GIF. Rėmas ir atramos nejuda: GPU „frame pixels 0“ per visus 16 kadrų; keičiasi tik grąžto sritis.
- Kada sukasi: tik kai Reading.Extracting (tikras kasimo įrodymas) ir ne SCANNING, PAUSED, DEPLETED. Kasimui sustojus (taip pat trumpai RESUMING metu) grąžtas iškart rodo 0 kadrą.
- Rezultatas: **PASS AUTOMATED** (motion: „drill runs while extracting, stops with the extraction and runs again“, „cycles its 16 frames, only the internal drill moves“, „short interruption stops … the drill only on the affected device“). Žaidime: **NOT TESTED**.

## 6. Laikrodis (Astra, Rido patvirtinta)

Rodyklė sukasi 8 s per apsisukimą tik tada, kai kasama ir ETA baigtinis (Rate > 0). RESUMING, PAUSED, SCANNING ir DEPLETED – rodyklė stovi. Nuo 8 iki 12 m tolygiai sustoja. GPU: „clock turns clockwise in eight seconds and returns to noon“ – **PASS AUTOMATED**. Žaidime: **NOT TESTED**.

## 7. Telemetrija (Astra, Rido patvirtinta)

Devynios vienodos žymės ant esamos skiriamosios linijos. Šviesos banga bėga į dešinę kas 2 s, kai kasama, ir kas 3 s SCANNING būsenoje. Nė viena žymė nerodo rūdos kiekio ar greičio, netikrų duomenų nėra. Kasimui sustojus, žymės stovi. GPU: „nine separated ticks sweep right, with a slower scan“, „activity repeats at 2 s, scanning at 3 s“ – **PASS AUTOMATED**. Žaidime: **NOT TESTED**.

## 8. LED spalvos (Astra, raudona – Claude)

| Būsena | Užsakymas | Lęšis (tiksli hex) | Išmatuota laboratorijoje | Būsena |
|---|---|---|---|---|
| SCANNING | balta / OFF 1000 ms | #FAFEFF / #171717 | fazės 1000–1017 ms, OFF šviesa 0,000 | PASS AUTOMATED |
| ACTIVE | žalia, 3000 ms | #37FF00 / #051700 | 100 % → 41 % → 100 %, didžiausias žingsnis 1,1 % | PASS AUTOMATED |
| PAUSED | geltona, 5000 ms | #FFD700 / #1C1800 | 100 % → 44 % → 100 % | PASS AUTOMATED |
| LOW RESOURCE | raudona 600 ms | #FF0000 / #1C0000 | fazės 600 ms, tamsi fazė 1 % šviesos, ne OFF | PASS AUTOMATED |
| RESUMING | balta / žalia 250 ms | | fazės 250–267 ms, tamsos tarpe nėra | PASS AUTOMATED |
| DEPLETED | balta / raudona 250 ms | | fazės 250 ms, tamsos tarpe nėra | PASS AUTOMATED |

- Emisiją visiškai išjungia tik SCANNING OFF (spalva 0 ir juodas emisijos žemėlapis). LOW RESOURCE tamsi fazė šviečia tamsiai raudonai (#1C0000).
- Medžiagos spalva (_BaseColor) – tiksli hex. HDR emisija – atskira: hex tiesinėje šviesoje × stiprinimas × 5. Stiprinimai: balta 2, žalia 1,28, geltona 1,48 (dev.5).
- **Raudona.** Astra raudonos stiprinimą sumažino nuo dev.5 1,375 iki 0,63, nes raudona atrodė oranžinė. Tada 10 m atstumu raudona tapo per blanki (L 0,14 < 0,15), o šviesioje scenoje vis tiek oranžinė (atspalvis 12–17°). Claude grąžino tą emisiją, kurią Ridas išbandė dev.5: (1,375; 0; 0,069). Lęšis lieka tiksliai #FF0000. 5 % mėlynos tik emisijoje atsveria ACES kreivę, kuri stiprią grynai raudoną šviesą pasuka į oranžinę. Išmatuota: atspalvis 358–4°, sotis 0,54–0,64 visais atstumais iki 34 m. glow:colours 56/56.
- Tarpinių spalvų nėra: lęšis keičiamas tik tarp tos pačios spalvos tamsaus ir šviesaus varianto. **Rido sprendimas**: tamsioji hex naudojama kaip lęšio spalva „kvėpavimo“ dugne (Astros interpretacija).
- Žaidime: **NOT TESTED**.

## 9. Apšvietimas (Astra)

Kiekvienam monitoriui keturios HDRP stačiakampės („Rectangle Area“) šviesos prie viršutinio, apatinio, kairio ir dešinio lango, 1 mm už lęšio, šviečia tik į išorę. Dydžiai 210 × 13 mm ir 162 × 13 mm, kaip juostos. Spalva ir ryškumas kartu su juostomis (ta pati Lamp, tas pats kvėpavimas). Iki 12 nitų baltoje viršūnėje. Išmatuota (support 24/24): 10 % ribą šviesa pasiekia ties 9 cm, už 15 cm – 0, už monitoriaus – 0. Šešėlių, spindesio, tūrinės šviesos ir RT nėra. Atstumas silpnina šviesą taip pat kaip ekraną (22,5 m – 25 %), nuo 35 m išjungta. Nuėmus atramą išsijungia tik šviesa. **PASS AUTOMATED**. Žaidime: **NOT TESTED**.

## 10. Apšvietimo optimizavimas ir atsarginis variantas (Astra)

- Biudžetas: 5/32 žaidimo leidžiamų stačiakampių šviesų, ne daugiau kaip 10 monitorių × 4 = 40. Abiejuose „Phoenix“ nustatymuose leidžiama 64, pasauliui lieka 24.
- Šviesas gauna artimiausi monitoriai. 0,35 m histerezė ir 0,18 s perdavimas be mirgėjimo. Atrama tikrinama kartą per sekundę, tik kandidatams.
- Miegantys monitoriai (nuo 35 m) šviesų neturi ir atramos neskaito. Šviesų objektai kuriami vieną kartą ir pernaudojami.
- Atsarginis variantas: jei HDRP stačiakampių neleidžia arba jų mažiau nei 4, naudojamos 4 silpnos taškinės šviesos (0,015 cd). Laboratorijoje šis kelias neišbandytas, nes abu „Phoenix“ nustatymai leidžia stačiakampes: **PASS STATIC**.
- Matuota: 30 monitorių – 40 įjungtų šviesų; artėjant biudžetas pereina be dublikatų; visi miega – 0 šviesų, 0 skaitymų; pašalinus nelieka nė vieno šviesos komponento. **PASS AUTOMATED**.

## 11. Žiūrėjimo kampas (Astra)

LCD emisija dauginama iš lerp(0,035; 1; smoothstep(0; 0,96; cos θ)). Išmatuota (angle 32/32): tiesiai 100 %, 60° – 54,8 %, 90° – 3,5 %. Veikia kartu su blukimu nuo atstumo ir išjungimu nuo 35 m (dauginama, ne keičiama). Korpusas ir LED nekinta. **PASS AUTOMATED**. Žaidime: **NOT TESTED**.

## 12. DLSS ir GI

| Kas | Būsena |
|---|---|
| DLSS | **NOT TESTED**. Laboratorijoje DLSS nėra. Išbandyta TAA ir STP iš 30 % raiškos (kaip Rido „Ultra Performance“): LED OFF be likučio, spalvos teisingos. Modas DLSS nustatymų nekeičia. |
| PhoenixGlobalIllumination | **NOT TESTED**. Projektas nepaliestas. Modas nuo jo nepriklauso ir naujo GI nekuria. Šviesos neįtrauktos į „ray tracing“. |
| HDRP nustatymai | Nekeičiami. Šviesų skaičius ribojamas pagal žaidimo leidžiamą biudžetą. |

Rido instrukcijos: OWNER_INSTRUCTIONS_LT.md 8 skyrius (X1–X3).

## 13. Regresijos rezultatai

Paleista su failais, išskleistais iš galutinio ZIP (`build/V/unpacked`, plugin FFACBDB4…2D75), visi 42 rinkiniai iš `scripts/V/suites.psd1`. Tas pats rinkinys anksčiau praėjo ir kandidatui rc5 (`logs/V/results-rc5.md`, 1019/1019). Visa lentelė: STAGE_5_TEST_RESULTS.md (`logs/V/results-zip.md`).

| Grupė | Rinkiniai | Patikros 0.5.0 ZIP | Nepavyko | dev.5 ZIP |
|---|---:|---:|---:|---:|
| new (support, angle, motion) | 3 | 82 | 0 | – |
| a (core, native, scene, range, field, led) | 14 | 629 | 0 | 583 |
| b (scene:lampsclassic, view, fade, same, mount) | 7 | 91 | 0 | 91 |
| c (audio, far, glow, leak) | 10 | 154 | 0 | 154 |
| perf (matrix, perf) | 5 | 50 | 0 | 33 |
| post (garso tapatybė, ping-pong, pikseliai) | 3 | 13 | 0 | 13 |
| **Iš viso** | **42** | **1019** | **0** | **874 (38 rinkiniai)** |

Visi 42 – **PASS AUTOMATED**. Daugiau patikrų nei dev.5: core 297 → 342 (RESUMING ir LED paletė), native 80 → 81, perf 4 → 5 (tekstūrų atmintis), nauji support 24, angle 32, motion 26, matrix 16.

Mutantai (ar bandymai apskritai gali kristi, `scripts/V/mutants.py v050`, `logs/V/mutants-v050.txt`): vienoje šaltinio kopijoje sugadinama viena eilutė, sukompiliuojama ir paleidžiamas bandymas, kuris turi tai pastebėti, su galutinio ZIP bundle. **33 iš 33 sugauti, 0 praleista – PASS AUTOMATED.** 29 iš dev.5, 1 Astros (stop-confirmation-too-short: 4 s vietoj 8 s → core „120 s in RESUMING despite 7 s gaps“ krinta) ir 3 Claude: ring-turns-anticlockwise (motion „turns clockwise at 60 degrees“), drill-turns-without-extraction (motion „stops with the extraction“), red-led-without-tone-blue (core „dev.5 HDR emission (1.375, 0, 0.069)“). mutants.py dabar naudoja projekto NumPy (build/R2/pylib), kaip check.ps1; nieko neįdiegta.

Garso bandymas „memory“ (naujų objektų skaičiavimas) – **BLOCKED**: jam reikia „development“ grotuvo, kuris atidaro tinklo prievadą ir prašo ugniasienės išimties. Kaip ir IV.R4, nepaleistas.

Ankstesnis paleidimas: rc4 ZIP (LCD bundle 724D970D…) praėjo visas a, b ir c grupes, bet buvo pakeistas dėl atminties pataisos. Jis perkeltas į `backups/V/superseded-rc4`, žurnalai pervadinti į `*-zip-rc4`. Niekas neištrinta.

Pakeisti ar pridėti bandymai (nė vienas nepašalintas):
- scene:start ir scene:walk: lyginamuose kadruose animacijos fazės sulaikomos. Taip lyginami tik skaitmenys, ne besisukantis žiedas. Ribos nepakeistos. scene:walk vertės lieka tos pačios kaip dev.5 (84 % ir 78 %).
- led:off „no off-colour material“: leidžiama raudonos 5 % mėlyna, žalia vis dar draudžiama. Core LampTest: raudonos emisija tikrinama tiksliai.
- measure.py: rūdų atpažinimas pritaikytas 144 px piktogramai, tik žiedo nepasiekiamame apskritime. Visos 11 rūdų atpažįstamos (atitikimas 0,94–0,97).
- MotionTest.cs: Astros kirtiklio ir oktagono patikros pakeistos D3/G1 patikromis.

## 14. Našumas

Atskirai nurodoma, kas išmatuota (**MATUOTA**) ir kas tik įvertinta (**ĮVERTINIMAS**). Visi matavimai – laboratorijos „release“ grotuvu be tinklo, žaidimas nepaleistas. Aplinka: RTX 4090, i9-10900K, 64 GB, Windows 11 Pro, „Unity“ 6000.2.7f2, HDRP, Direct3D 12, 3840 × 2160, žaidimo spalvų kreivė. GRD – „GPU Resident Drawer“, kurį naudoja žaidimas. 0.5.0 – failai, išskleisti iš galutinio ZIP (`logs/V/perf*-zip.log`); dev.5 – jo galutinis ZIP (`logs/IVR4/perf*-zip.log`, plugin ED87081F…07E2). Našumo bandymai leisti po vieną.

**Kadro laikas, kurį prideda monitoriai** (MATUOTA, LoadTest.cs: 8 pakaitiniai raundai su monitoriais ir be jų, mediana):

| Monitorių | GRD dev.5, ms | GRD 0.5.0, ms | Be GRD dev.5, ms | Be GRD 0.5.0, ms |
|---:|---:|---:|---:|---:|
| 1 | 0,21 | 0,17 | 0,18 | 0,25 |
| 10 | 0,24 | 0,15 | 0,17 | 0,36 |
| 50 | 0,27 | 0,35 | 0,47 | 0,59 |
| 100 | 0,34 | 0,45 | 0,89 | 0,95 |

Kontrolė be monitorių: 0,03 ir 0,07 ms (riba 0,20). Ribos: 100 monitorių < 2 ms, 50 < 1 ms – **PASS AUTOMATED**.

**dev.5 ir 0.5.0 poromis** (MATUOTA, MatrixTest.cs, pakaitomis dev.5, 0.5.0, 0.5.0, dev.5; visas kadras su atnaujinimu, piešimu ir 1 px nuskaitymu, mediana). Dvi serijos: v1 – rc4 (tas pats kodas ir piešimas, LCD bundle dar su nereikalinga tekstūra), v2 – galutinis rc5. Visos lentelės: STAGE_5_PERFORMANCE.md šiame aplanke, žurnalai `logs/V/matrix-pair-v1-*.log`, `matrix-pair-v2-*.log`.

| Monitorių | 7 m v1 / v2, ms | 24 m v1 / v2, ms | 42 m v1 / v2, ms |
|---:|---:|---:|---:|
| 1 | +0,14 / +0,33 | −0,03 / +0,10 | −0,13 / −0,05 |
| 10 | +0,28 / −0,20 | +0,16 / +0,47 | −0,16 / +0,08 |
| 50 | −0,13 / +0,10 | −0,04 / +0,15 | −0,34 / +0,01 |
| 100 | +0,36 / +0,24 | +0,38 / +0,33 | +0,11 / +0,02 |

Išvada. Su 100 matomų monitorių 0.5.0 kadras ilgesnis nuo +0,02 iki +0,38 ms, abiejose serijose ženklas tas pats. Tikėtina priežastis (neišskaidyta): aplinkos šviesa (iki 40 stačiakampių šviesų), D3 ir G1 sluoksniai ir žiūrėjimo kampas. Su 1–50 monitorių skirtumai nuo −0,34 iki +0,47 ms, keičia ženklą tarp serijų ir yra matavimo triukšmo dydžio (pats dev.5 tarp serijų skiriasi iki 0,4 ms).

**Pagrindinė gija** (MATUOTA, perf:scene ir perf:sound, mikrosekundės per kadrą):

| Matavimas | dev.5 | 0.5.0 |
|---|---:|---:|
| 10 budinčių monitorių, vidurkis / mediana | 16,2 / 4,4 | 24,0 / 11,1 |
| 100 budinčių, vidurkis / mediana | 151,7 / 35,7 | 176,4 / 48,8 |
| 100 miegančių (87 m), vidurkis | 17,2 | 20,0 |
| 100 budinčių su garsais, vidurkis | 196,2 | 213,3 |
| 10 budinčių su garsais, vidurkis | 26,2 | 49,5 |

Riba 100 budinčių < 1000 µs – **PASS AUTOMATED**. 0.5.0 priedas – nuo 3 iki 25 µs. Tikėtina priežastis (neišskaidyta): šviesų telkinys, atramos tikrinimas kartą per sekundę ir D3/G1 fazių skelbimas.

**LED kaita** (MATUOTA, perf:leds, 100 monitorių, GRD): žalias „kvėpavimas“ −0,07 ms (dev.5 +0,07), DEPLETED balta/raudona +0,07 ms (dev.5 +0,06). Riba < 0,5 ms – **PASS AUTOMATED**.

**Atmintis ir įkėlimas** (MATUOTA):

| Matavimas | dev.5 | 0.5.0 |
|---|---:|---:|
| Modo tekstūros vaizdo plokštėje | 44 MiB | 47 MiB |
| Pirmo monitoriaus vėlavimas (patikra ir įkėlimas + modelis + kadras) | 99 + 1,0 + 12 ms | 94 + 0,9 + 13 ms |
| Proceso darbinis rinkinys su 100 monitorių (v2) | 916 MB | 916 MB |

Darbo metu rastos ir pataisytos dvi 0.5.0 regresijos: (1) LCD bundle SHA-256 skaičiavimas pagrindinėje gijoje pailgino patikrą ir įkėlimą iki 123 ms, viso pirmo monitoriaus vėlavimo – iki 138 ms (riba 120) – dabar abu failai skaitomi ir tikrinami lygiagrečiai fone; (2) skydelio medžiaga į LCD bundle įtraukė nenaudojamą RF_Panel_Active kopiją (+10,7 MiB, 58 MiB) – dabar naudojama išvestinė medžiaga su 4 × 4 laikikliu. Nauja patikra „textures stay within dev.5 plus the D3 ring and G1 drill (< 49 MiB)“ neleis tam pasikartoti.

**ĮVERTINIMAS (nematuota):** žaidime monitoriaus kaina turėtų būti panaši, nes ji priklauso nuo matomų monitorių skaičiaus, o šviesų niekada nebūna daugiau kaip 40. Žaidimo scena sudėtingesnė, todėl santykinis skirtumas FPS turėtų būti mažesnis nei laboratorijoje. DLSS su 0.5.0 nematuotas. Žaidime – **NOT TESTED** (Rido A8).

## 15. Paketas ir kontrolinė suma

Aplankas `releases/testing/v0.5.0/`:

| Failas | Kas |
|---|---|
| Ridas.OreMonitor-0.5.0.zip | Žaidimo failai: 11 failų, 19 327 034 B išskleidus, ZIP 16 824 891 B |
| SHA256SUMS.txt | ZIP, CHANGELOG.md ir OWNER_INSTRUCTIONS_LT.md kontrolinės sumos (kaip dev.5) |
| CHANGELOG.md | Pakeitimai, ribos |
| OWNER_INSTRUCTIONS_LT.md | Įdiegimas, Rido bandymai, grįžimas prie dev.5 |
| STAGE_5_REPORT_LT.md | Ši ataskaita |
| STAGE_5_TEST_RESULTS.md | Visų 42 rinkinių rezultatai iš ZIP |
| STAGE_5_PERFORMANCE.md | dev.5 / 0.5.0 porų lentelės |
| pictures/ | 11 laboratorijos atvaizdų (16 skyrius) |

ZIP SHA-256: **7583BA0F0E520F9DECBF1173A5432D14E419F74CACF59880370FB97D4100E548**. ZIP sudarytas du kartus iš to paties rc5 – abu kartus baitas į baitą tas pats.

| Failas ZIP viduje (Ridas.OreMonitor/1/) | SHA-256 | Palyginti su dev.5 |
|---|---|---|
| plugin_Ridas.OreMonitor.dll | FFACBDB4EFEF850C8322302D4F761BEFF305197C042E56A124FAFB21D2CF2D75 | pakeistas |
| mod.config | 54041480E4F728F12F3213959372606E6AA8641736F0EEE67156FD988F934EC7 | pakeistas (0.5.0) |
| OreMonitor/Face.png | 1746FEDC511C9A1D8235E6002A036F20749B5DBAF5B0335AF59CD83E7EFF839C | pakeistas (be oktagono ir kirtiklio) |
| OreMonitor/oremonitor_fade | ED8798A2F073090E63E2C6CD1D1C565AEFDA4E2CDDCA86F3E7730B995D7342CA | pakeistas (LCD, D3, G1) |
| OreMonitor/oremonitor_assets | D9C544DC67AEB710DB82550F93CACAAF394170E202278E17687F750D5D36B9F2 | nepakeistas |
| OreMonitor/Marks.bin | 0713BA8136411344C1570F57A8401E5798F536D1704CC4B3E700B68A159BD3DB | nepakeistas |
| OreMonitor/Menu_256.png | E6C2561E0C9E928C860DB04BB83D69E3B93606072BBC87AA049F87CE7FCB75E4 | nepakeistas |
| BlockPreview/Ridas.OreMonitor.png | 109F9F66232DDDB09743A03D9B7C0014294E04227CDD6A16035934AF91CE1F34 | nepakeistas |
| Xml/Items.xml | E67E5BA536E38C68094A350558869C9F5675F1EC26BE8BE4AE7AFC59CF4798C6 | nepakeistas |
| Xml/ManufacturerRecipes.xml | 8C1DB1DA58364FAA5E5CF5A62DF4A391831C3EB9E4FEDEB343770F1B6A488489 | nepakeistas |
| Xml/TerrainData.xml | ADEFDD45359224240BEC5B1BE0EC021B857F60E8EAB0B0A31458E8717D5038E4 | nepakeistas |

`release.ps1` ZIP sudaro tik tada, kai visi 42 rinkiniai praėjo su tuo pačiu plugin. Jis patikrina, kad modelio ir garso bundle, Marks.bin, meniu ir inventoriaus piktogramos yra baitas į baitą dev.5, o Face.png ir LCD bundle – užfiksuotos V etapo versijos. ZIP išskleidžiamas iš naujo ir palyginamas failas po failo (`logs/V/unpacked.sha256`). Pakete nėra jokio laboratorijos, bandymų ar kūrėjo failo – **PASS STATIC**. Į žaidimo „Mods“ aplanką niekas nediegta, „Steam Workshop“ nepaliestas.

Saugomi failai (`scripts/V/sums.ps1`, tik skaitymas, `logs/V/sums-v050.txt`, paaiškinimas `logs/V/sums-v050-notes.txt`): iš 14 134 IV.R4 saugotų failų 14 119 nepakeisti. 15 skirtumų – ne V etapo darbas, abu įvyko 2026-12-28, dar prieš V etapą: (1) Ridas įdiegė dev.5 bandymui žaidime – 3 failai Mods\Ridas.OreMonitor; visi 11 dev.5 ZIP failų sutampa su įdiegtais; (2) kitas modas InferSSD.PhoenixLithuanian atnaujintas iš 16 į 17 versiją – 12 failų aplanke 16 nebėra. `releases/testing/v0.4.0-dev.5` sutampa su savo SHA256SUMS.txt. Ugniasienė (tik skaitymas, `logs/V/firewall-v050.txt`): 891 taisyklė (IV.R4 – 887), nė vienos su OreMonitor, nė vienos šio projekto programai, nė vienos laboratorijos grotuvui.

## 16. Ekrano nuotraukos

Laboratorijos atvaizdai (ne žaidimas) iš galutinio ZIP paleidimų motion, support ir angle (`scripts/V/pictures.py zip`), `releases/testing/v0.5.0/pictures/`:

| Failas | Kas |
|---|---|
| lcd_active_closeup.png | ACTIVE iš arti: D3 žiedas, piktograma, G1 grąžtas, laikrodis, telemetrija |
| states_active_scanning_resuming_paused_low_depleted.png | Šešios būsenos vienu metu |
| d3_ring_0.0-0.3s.png | Žiedas kas 0,1 s (6°) |
| g1_drill_16_frames.png | 16 grąžto kadrų po 60 ms |
| lcd_eye_14m.png | Ekranas, žiūrint iš 14 m (laikrodis ir telemetrija sustoję) |
| area_lights_active_dark.png, area_lights_active_ore.png | Aplinkos šviesa tamsoje ir ant rūdos |
| viewing_angle_00/45/70/82.png | Žiūrėjimo kampas |

## 17. Rido kontrolinis sąrašas

OWNER_INSTRUCTIONS_LT.md: P1–P3 paleidimas, A1–A8 D3/G1/laikrodis/telemetrija, R1–R7 RESUMING, L1–L8 LED, S1–S4 aplinkos šviesa, V1–V2 kampas ir atstumas, X1–X3 DLSS ir GI, N1–N5 kas neturėjo pasikeisti, grįžimas prie dev.5.

## 18. Ribos

- **Žaidime nieko nepatikrinta** (NOT TESTED). Visa, kas čia PASS AUTOMATED, yra laboratorija. dev.3 praėjo visus laboratorijos bandymus ir vis tiek klydo žaidime.
- **DLSS ir PhoenixGlobalIllumination – NOT TESTED.** Laboratorijoje jų paleisti negalima. Rido X1–X3.
- **Atsarginės taškinės šviesos – tik PASS STATIC.** Abu „Phoenix“ HDRP nustatymai leidžia stačiakampes šviesas, todėl šis kelias laboratorijoje nepasiekiamas.
- **G1 grąžtas iš 14 m ir toliau beveik nematomas**: kadrų skirtumas tik keli pikseliai. Jo vėliava ir laikas teisingi, D3 žiedas matomas.
- **Molibdeno atpažinimo atsarga maža**: pikselių analizėje Molybdenum laimi 0,9542 prieš 0,9517. Visos 11 rūdų atpažintos, bet su 144 px piktograma molibdenas ir artimiausia rūda atrodo panašiai. Tai laboratorijos analizės riba, ne žaidimo klaida. Ridas tai tikrina N3 punkte.
- **+0,02–0,38 ms su 100 matomų monitorių** 4K kadre lyginant su dev.5 (14 skyrius). Pagrindinė gija +3–25 µs.
- **+3 MiB vaizdo atminties** (D3 ir G1 tekstūros, 47 MiB, dev.5 – 44 MiB).
- **Nuolat energijos trūkstantis kasėjas gali ilgai likti RESUMING**, greitis ir ETA „---“. Taip suprojektuota (3 skyrius), bet Ridas turi patvirtinti R1–R7.
- **„memory“ bandymas – BLOCKED** (reikia tinklo prievado). Naujų objektų skaičius kadre 0.5.0 nematuotas; LeakTest (atkūrimas, nuotėkiai) praeina.
- **Garso licencijos nepatvirtintos**, todėl leidimas privatus.
- Astros `docs/design/OreMonitor_Animation_Preview.html` paliktas projekte (ne pakete). Pagal visuotinę taisyklę nauji tokie failai nekurti.

## 19. Kūrėjo versija

Patvirtinu: yra tik vienas 0.5.0 leidimas. Nėra developer.cfg, paslėpto meniu, derinimo žaidimo metu, atskirų DLL ar nuolatinės diagnostikos sąsajos. Paketas – 11 žaidimo failų, tik plugin_Ridas.OreMonitor.dll yra kodas. Laikini laboratorijos matavimai (LcdLoadProbe – įkėlimo laikas, LcdMemoryProbe – tekstūrų atmintis) buvo tik bandymų projekte ir pašalinti; jų žurnalai `logs/V/lcdprobe-*.log`, `logs/V/lcdmem-*.log`. **PASS STATIC**.

## 20. Kitas veiksmas

Ridas įdiegia 0.5.0 pagal OWNER_INSTRUCTIONS_LT.md ir atsiunčia rezultatus bei Player.log. Laukiami Rido sprendimai:
1. D3 žiedas PAUSED būsenoje: sukasi (dabar) ar stovi.
2. Rūdos piktograma 144 px žiedo viduje: tinka ar ne.
3. Raudonos emisija su 5 % mėlynos (lęšis #FF0000): tinka ar ne.
4. LED tamsioji hex kaip lęšio spalva „kvėpavimo“ dugne: tinka ar ne.
5. Laikrodis ir telemetrija sustoja nuo 8–12 m, D3 ir G1 matomi iki 35 m: tinka ar ne.

Iki Rido peržiūros darbas sustabdytas. VI etapas nepradėtas, „Steam Workshop“ nerengta.
