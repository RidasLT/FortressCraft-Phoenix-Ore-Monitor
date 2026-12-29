# IV.R3 · Našumas ir ištekliai

Ridas ir ChatGPT · 2026-12-28 · Claude · v0.4.0-dev.4

100 matomų monitorių prie 4K kadro prideda @GRD100@ ms. Naujų LED animacijų kainos nuo matavimo paklaidos atskirti nepavyko. Toliau nei 35 m modas neskaito rūdos, nepiešia rodmenų ir negroja garsų. Laboratorijos ribos: **PASS**. Žaidimo pasaulyje: **NOT TESTED**.

## Aplinka

RTX 4090 24 GB, i9-10900K, 64 GB, Windows 11 Pro, „Unity“ 6000.2.7f2, HDRP 17.2.0, Direct3D 12, 3840 × 2160. Bandyti failai, išskleisti iš galutinio ZIP. Našumo bandymai leisti po vieną. GRD reiškia „GPU Resident Drawer“, kurį naudoja žaidimas. Laboratorijos scenoje nėra žaidimo pasaulio, todėl svarbus skirtumas, o ne visas kadro laikas.

## Kiek prideda matomi monitoriai

Aštuoni pakaitiniai matavimai su monitoriais ir be jų. Kontrolės eilutė rodo šio paleidimo paklaidą. Kituose paleidimuose ji siekė iki @CONTROL_MOST@ ms, todėl mažų skirtumų nereikia sureikšminti.

@FRAME_TABLE@

Pirmas monitorius per seansą vieną kartą pristabdo vaizdą: rinkinio patikra ir įkėlimas @FIRST_LOAD@ ms, pirmas modelis @FIRST_MODEL@ ms, pirmas kadras @FIRST_FRAME@ ms. Žurnalas – [perf](../logs/IVR3/perf-zip.log).

## Kiek laiko užima pats modas

Visas modo darbas pagrindinėje gijoje per kadrą, mikrosekundėmis. Budintys monitoriai stovi arti ir kas sekundę skaito savo telkinius.

@SCENE_TABLE@

Lėčiausias 1 % kadrų yra tie, kuriuose perpiešiami ekranai. Įprastai per kadrą jų būna iki dviejų, keičiantis būsenai – dar iki dviejų. Žurnalas – [perf-scene](../logs/IVR3/perf-scene-zip.log).

## LED animacijos

Pridėtas kadro laikas, palyginti su nejudančia šviesa. Aštuoni pakaitiniai matavimai.

@LED_TABLE@

Didžiausią skirtumą, @LED_MOST@ ms, parodė vieno monitoriaus matavimas. Vadinasi, tokio dydžio skirtumai yra matavimo paklaida. Jei animacija ką nors kainuoja, tai mažiau.

Animacija nekuria medžiagų. Visi vienos spalvos monitoriai naudoja tas pačias keturias medžiagas, kuriose per kadrą pakeičiama viena reikšmė, todėl GRD neprarandamas. Mirksinčios būsenos tik pakeičia paruoštą medžiagą. Žurnalas – [perf-leds](../logs/IVR3/perf-leds-zip.log).

## Garsai

Monitoriai visų keturių garsinių būsenų, 2 m ir 82 m nuo klausytojo.

@SOUND_TABLE@

Visiems monitoriams bendri septyni garso šaltiniai: trys kilpos ir keturi signalai. Žurnalas – [perf-sound](../logs/IVR3/perf-sound-zip.log).

## Kai keičiasi visi ekranai

Blogiausias atvejis: visų monitorių skaičiai keičiasi kas sekundę ir rodomas 150 ms perėjimas.

@SCREEN_TABLE@

Vaizdo atmintis: bendros tekstūros @TEXTURES@ MB, kiekvienam atskiram ekranui 4,12 MiB. Prie to paties telkinio stovintys monitoriai naudoja vieną ekraną. Nuo 35 m nebenaudojamas ekranas po 2 s atlaisvinamas.

## Atmintis

| Patikra | Rezultatas |
|---|---|
| Kadre, kuriame nesikeičia skaičiai, sukuriama valdomų objektų | 0, nuo 1 iki 100 monitorių |
| Miegant | 0 |
| 100 monitorių, @GC_FRAMES@ kadrai su naujais skaičiais | iš viso @GC_TOTAL@ objektai, daugiausia @GC_MAX@ viename kadre |
| 4000 pastatytų, užmigdytų, pažadintų ir nuimtų monitorių | nieko nelieka |
| 100 monitorių prie 100 telkinių | 100 ekranų, nė vienos naujos LED medžiagos, tinklo, garso ar šviesos |
| 100 monitorių prie vieno telkinio | 1 ekranas |
| Modo išteklių iškrovimas ir įkėlimas tris kartus | pabaigoje tiek pat objektų, kiek po pirmojo |

Žurnalai – [memory](../logs/IVR3/memory-zip.log) ir [leak](../logs/IVR3/leak-zip.log).

**Ankstesnis „0 baitų per kadrą“ neteisingas.** IV.R1 ir IV.R2 naudotas skaitiklis „Unity“ grotuve visada grąžina nulį, net sukūrus milijoną baitų ([count-1](../logs/IVR3/count-1.log)). Šį matavimą pakeičiau: „Unity“ kūrimo variklis skaičiuoja kiekvieną naują objektą, o kontrolinis bandymas pirma patvirtina, kad dešimt naujų masyvų suskaičiuojami kaip dešimt.

## Reakcijos laikas

| Įvykis | Laikas | Bandymo rūšis |
|---|---|---|
| Kasėjas pradeda, sustoja arba pradeda vėl, 5, 15 ir 30 m | @RESPONSE@ s | simuliacija |
| Tas pats matomas ant modelio | @STOP@ s | GPU laboratorija |
| PAUSED → ACTIVE, be SCANNING | @RESTART@ s | simuliacija |
| Energija dingsta visam 100 monitorių laukui | @CUT@ s | GPU laboratorija |
| 100 monitorių vienu metu pabunda, visi ekranai pilni | @WAKE100@ s | GPU laboratorija |
| Grįžus iš 80 m likutis / greitis ir ETA | @JUMP_AMOUNT@ / @JUMP_RATE@ s | GPU laboratorija |
| Tas pats prie 60 000 kubų telkinio | @VAST_AMOUNT@ / @VAST_RATE@ s | GPU laboratorija |
| Keturi tokie telkiniai kartu | @GIANT_AMOUNT@ / @GIANT_RATE@ s | GPU laboratorija |

Atstumas keičia skaičių atnaujinimo dažnį (1, 2 ir 5 s), bet ne būsenos reakciją: kasėjai tikrinami kas sekundę iki pat 35 m.

## Palyginimas su dev.3

@DEV3_TABLE@

Abi versijos matuotos pakaitomis, po keturis kartus tame pačiame kompiuteryje ([pairs.ps1](../scripts/IVR3/pairs.ps1), žurnalai [dev.3](../logs/IVR3/pair-dev3-1.log) ir [dev.4](../logs/IVR3/pair-dev4-1.log)). Skaičiuoti visi aštuoni paleidimai, taip pat @CONTROL_OFF@ tokie, kurių kontrolė be monitorių nukrypo daugiau nei 0,2 ms. Dev.4 nėra lėtesnis: vidurkiai ne didesni, o skirtumai telpa į matavimų sklaidą.

## Ribos

- Matuota tuščioje scenoje, be žaidimo pasaulio, DLSS ir kitų modų.
- Vaizdo plokštės atminties rodmuo apima visą kompiuterį, todėl monitoriaus dalis skaičiuojama iš „Unity“ objektų dydžio.
- Du laboratorijos grotuvo paleidimai baigdamiesi užlūžo (ucrtbase.dll, 0xc0000005) jau įrašę visus rezultatus. Abu buvo bandymai, kuriantys šimtą uolienos tekstūrų. Pakartoti nepavyko. Laikau tai laboratorijos, o ne modo klaida, bet priežastis nenustatyta.
- Kūrimo variklis kartą per bandymą praneša apie negaliojantį piešinio numerį. Taip nutinka tik tada, kai laboratorija visą modą pašalina ir piešia tame pačiame kadre.
