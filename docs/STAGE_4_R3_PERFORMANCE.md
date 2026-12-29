# IV.R3 · Našumas ir ištekliai

Ridas ir ChatGPT · 2026-12-28 · Claude · v0.4.0-dev.4

100 matomų monitorių prie 4K kadro prideda 0,57 ms. Naujų LED animacijų kainos nuo matavimo paklaidos atskirti nepavyko. Toliau nei 35 m modas neskaito rūdos, nepiešia rodmenų ir negroja garsų. Laboratorijos ribos: **PASS**. Žaidimo pasaulyje: **NOT TESTED**.

## Aplinka

RTX 4090 24 GB, i9-10900K, 64 GB, Windows 11 Pro, „Unity“ 6000.2.7f2, HDRP 17.2.0, Direct3D 12, 3840 × 2160. Bandyti failai, išskleisti iš galutinio ZIP. Našumo bandymai leisti po vieną. GRD reiškia „GPU Resident Drawer“, kurį naudoja žaidimas. Laboratorijos scenoje nėra žaidimo pasaulio, todėl svarbus skirtumas, o ne visas kadro laikas.

## Kiek prideda matomi monitoriai

Aštuoni pakaitiniai matavimai su monitoriais ir be jų. Kontrolės eilutė rodo šio paleidimo paklaidą. Kituose paleidimuose ji siekė iki 0,26 ms, todėl mažų skirtumų nereikia sureikšminti.

| Monitorių | GRD, ms (vidurinė pusė matavimų) | Be GRD, ms (vidurinė pusė matavimų) |
| --- | ---: | ---: |
| 0, kontrolė | 0,05 (−0,03 … 0,15) | −0,03 (−0,07 … 0,01) |
| 1 | 0,13 (0,08 … 0,37) | 0,19 (0,15 … 0,38) |
| 10 | 0,23 (0,17 … 0,25) | 0,09 (−0,27 … 0,15) |
| 50 | 0,40 (0,35 … 0,49) | 0,67 (0,50 … 0,85) |
| 100 | 0,57 (0,31 … 0,64) | 0,96 (0,91 … 1,06) |

Pirmas monitorius per seansą vieną kartą pristabdo vaizdą: rinkinio patikra ir įkėlimas 68 ms, pirmas modelis 1,0 ms, pirmas kadras 12 ms. Žurnalas – [perf](../logs/IVR3/perf-zip.log).

## Kiek laiko užima pats modas

Visas modo darbas pagrindinėje gijoje per kadrą, mikrosekundėmis. Budintys monitoriai stovi arti ir kas sekundę skaito savo telkinius.

| Monitorių | Budint, vidurkis | Budint, mediana | Lėčiausias 1 % kadrų | Rūdos skaitymų per s | Miegant, vidurkis | Skaitymų miegant |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 6,3 | 2,0 | 9 | 7 | 1,4 | 0 |
| 10 | 18 | 4,2 | 55 | 70 | 2,6 | 0 |
| 50 | 86 | 17,3 | 4065 | 350 | 8,7 | 0 |
| 100 | 178 | 36,1 | 4762 | 700 | 17,4 | 0 |

Lėčiausias 1 % kadrų yra tie, kuriuose perpiešiami ekranai. Įprastai per kadrą jų būna iki dviejų, keičiantis būsenai – dar iki dviejų. Žurnalas – [perf-scene](../logs/IVR3/perf-scene-zip.log).

## LED animacijos

Pridėtas kadro laikas, palyginti su nejudančia šviesa. Aštuoni pakaitiniai matavimai.

| Monitorių | ACTIVE alsavimas, ms | DEPLETED kaita, ms |
| --- | ---: | ---: |
| 1 | 0,24 | 0,04 |
| 10 | −0,09 | −0,03 |
| 50 | 0,15 | 0,09 |
| 100 | 0,03 | 0,21 |
| 100, be GRD | 0,03 | 0,06 |

Didžiausią skirtumą, 0,24 ms, parodė vieno monitoriaus matavimas. Vadinasi, tokio dydžio skirtumai yra matavimo paklaida. Jei animacija ką nors kainuoja, tai mažiau.

Animacija nekuria medžiagų. Visi vienos spalvos monitoriai naudoja tas pačias keturias medžiagas, kuriose per kadrą pakeičiama viena reikšmė, todėl GRD neprarandamas. Mirksinčios būsenos tik pakeičia paruoštą medžiagą. Žurnalas – [perf-leds](../logs/IVR3/perf-leds-zip.log).

## Garsai

Monitoriai visų keturių garsinių būsenų, 2 m ir 82 m nuo klausytojo.

| Monitorių | Arti, µs per kadrą | Garsų vienu metu | Toli, µs per kadrą | Garsų |
| --- | ---: | ---: | ---: | ---: |
| 1 | 25 | 1 | 19 | 0 |
| 10 | 45 | 7 | 28 | 0 |
| 50 | 85 | 7 | 53 | 0 |
| 100 | 219 | 7 | 87 | 0 |

Visiems monitoriams bendri septyni garso šaltiniai: trys kilpos ir keturi signalai. Žurnalas – [perf-sound](../logs/IVR3/perf-sound-zip.log).

## Kai keičiasi visi ekranai

Blogiausias atvejis: visų monitorių skaičiai keičiasi kas sekundę ir rodomas 150 ms perėjimas.

| Monitorių | Ekranų perpiešimas, vidurkis ms | 95 % kadrų iki, ms | Visas kadras, mediana ms | Ekranų atmintis, MiB |
| --- | ---: | ---: | ---: | ---: |
| 1 | 0,09 | 0,09 | 4,91 | 4,1 |
| 10 | 0,66 | 3,91 | 5,04 | 41,2 |
| 50 | 2,09 | 3,38 | 7,65 | 206,2 |
| 100 | 4,09 | 6,31 | 10,34 | 412,5 |

Vaizdo atmintis: bendros tekstūros 44 MB, kiekvienam atskiram ekranui 4,12 MiB. Prie to paties telkinio stovintys monitoriai naudoja vieną ekraną. Nuo 35 m nebenaudojamas ekranas po 2 s atlaisvinamas.

## Atmintis

| Patikra | Rezultatas |
| --- | --- |
| Kadre, kuriame nesikeičia skaičiai, sukuriama valdomų objektų | 0, nuo 1 iki 100 monitorių |
| Miegant | 0 |
| 100 monitorių, 6 kadrai su naujais skaičiais | iš viso 172 objektai, daugiausia 38 viename kadre |
| 4000 pastatytų, užmigdytų, pažadintų ir nuimtų monitorių | nieko nelieka |
| 100 monitorių prie 100 telkinių | 100 ekranų, nė vienos naujos LED medžiagos, tinklo, garso ar šviesos |
| 100 monitorių prie vieno telkinio | 1 ekranas |
| Modo išteklių iškrovimas ir įkėlimas tris kartus | pabaigoje tiek pat objektų, kiek po pirmojo |

Žurnalai – [memory](../logs/IVR3/memory-zip.log) ir [leak](../logs/IVR3/leak-zip.log).

**Ankstesnis „0 baitų per kadrą“ neteisingas.** IV.R1 ir IV.R2 naudotas skaitiklis „Unity“ grotuve visada grąžina nulį, net sukūrus milijoną baitų ([count-1](../logs/IVR3/count-1.log)). Šį matavimą pakeičiau: „Unity“ kūrimo variklis skaičiuoja kiekvieną naują objektą, o kontrolinis bandymas pirma patvirtina, kad dešimt naujų masyvų suskaičiuojami kaip dešimt.

## Reakcijos laikas

| Įvykis | Laikas | Bandymo rūšis |
| --- | --- | --- |
| Kasėjas pradeda, sustoja arba pradeda vėl, 5, 15 ir 30 m | 0,9 s | simuliacija |
| Tas pats matomas ant modelio | 1,0 s | GPU laboratorija |
| PAUSED → ACTIVE, be SCANNING | 2,1–2,4 s | simuliacija |
| Energija dingsta visam 100 monitorių laukui | 0,7 s | GPU laboratorija |
| 100 monitorių vienu metu pabunda, visi ekranai pilni | 1,7 s | GPU laboratorija |
| Grįžus iš 80 m likutis / greitis ir ETA | 0,02 / 1,0 s | GPU laboratorija |
| Tas pats prie 60 000 kubų telkinio | 1,0 / 2,0 s | GPU laboratorija |
| Keturi tokie telkiniai kartu | 4,3 / 5,4 s | GPU laboratorija |

Atstumas keičia skaičių atnaujinimo dažnį (1, 2 ir 5 s), bet ne būsenos reakciją: kasėjai tikrinami kas sekundę iki pat 35 m.

## Palyginimas su dev.3

| 100 monitorių, vidurkis (mažiausias–didžiausias) | Dev.3 | Dev.4 |
| --- | ---: | ---: |
| Pridėtas kadro laikas su GRD, ms | 0,56 (0,47–0,68) | 0,51 (0,38–0,63) |
| Pridėtas kadro laikas be GRD, ms | 0,90 (0,73–1,10) | 0,79 (0,65–0,90) |
| Visų ekranų perpiešimas kas sekundę, vidurkis ms | 4,14 (3,54–4,90) | 3,70 (3,58–3,82) |
| Visas kadras tuo metu, mediana ms | 10,00 (8,96–10,77) | 9,20 (9,06–9,34) |
| Bendros tekstūros, MB | 44 | 44 |
| Skaičiai nebeatnaujinami nuo | 40 m | 35 m |

Abi versijos matuotos pakaitomis, po keturis kartus tame pačiame kompiuteryje ([pairs.ps1](../scripts/IVR3/pairs.ps1), žurnalai [dev.3](../logs/IVR3/pair-dev3-1.log) ir [dev.4](../logs/IVR3/pair-dev4-1.log)). Skaičiuoti visi aštuoni paleidimai, taip pat 2 tokie, kurių kontrolė be monitorių nukrypo daugiau nei 0,2 ms. Dev.4 nėra lėtesnis: vidurkiai ne didesni, o skirtumai telpa į matavimų sklaidą.

## Ribos

- Matuota tuščioje scenoje, be žaidimo pasaulio, DLSS ir kitų modų.
- Vaizdo plokštės atminties rodmuo apima visą kompiuterį, todėl monitoriaus dalis skaičiuojama iš „Unity“ objektų dydžio.
- Du laboratorijos grotuvo paleidimai baigdamiesi užlūžo (ucrtbase.dll, 0xc0000005) jau įrašę visus rezultatus. Abu buvo bandymai, kuriantys šimtą uolienos tekstūrų. Pakartoti nepavyko. Laikau tai laboratorijos, o ne modo klaida, bet priežastis nenustatyta.
- Kūrimo variklis kartą per bandymą praneša apie negaliojantį piešinio numerį. Taip nutinka tik tada, kai laboratorija visą modą pašalina ir piešia tame pačiame kadre.
