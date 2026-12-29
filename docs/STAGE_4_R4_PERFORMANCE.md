# IV.R4 · Našumas ir ištekliai

Ridas ir ChatGPT · 2026-12-28 · Claude · v0.4.0-dev.5

Atskirai nurodoma, kas išmatuota (MATUOTA) ir kas tik įvertinta (ĮVERTINIMAS). Visi matavimai atlikti laboratorijos grotuvu be tinklo, žaidimas nepaleistas. Laboratorijos ribos: **PASS AUTOMATED**. Žaidimo pasaulyje: **NOT TESTED**.

## Aplinka

RTX 4090 24 GB, i9-10900K, 64 GB, Windows 11 Pro, „Unity“ 6000.2.7f2, HDRP, Direct3D 12, 3840 × 2160. GRD reiškia „GPU Resident Drawer“, kurį naudoja žaidimas. Bandyti failai, išskleisti iš galutinio ZIP (žurnalai `logs/IVR4/perf*-zip.log`). Našumo bandymai leisti po vieną.

## dev.4 ir dev.5 poromis (MATUOTA)

Poros paleistos pakaitomis (dev.4, dev.5, dev.5, dev.4, dev.4, dev.5), kad abi versijos patektų į tą pačią kompiuterio būseną. dev.4 – IV.R3 išleistas ZIP su IV.R3 laboratorija, dev.5 – rc2 su IV.R4 laboratorija. Matuojanti dalis (LoadTest.cs) abiejose ta pati. Žurnalai `logs/IVR4/pair-dev4-*.log`, `pair-dev5-*.log`, suvestinė `logs/IVR4/pairs-rc2.txt`.

| Matavimas | dev.4 (1 / 2 / 3) | dev.5 (1 / 2 / 3) | Vidurkis dev.4 → dev.5 |
|---|---|---|---|
| Rinkinio patikra ir įkėlimas, pirmas monitorius, ms | 65 / 76 / 89 | 77 / 86 / 91 | 77 → 85 |
| 100 monitorių prideda prie 4K kadro, GRD, ms | 0,54 / 0,39 / 0,86* | 0,39 / 0,44 / 0,38 | 0,60 → 0,40 |
| 100 monitorių prideda, be GRD, ms | 0,82 / 0,76 / 0,83 | 0,86 / 0,92 / 0,91 | 0,80 → 0,90 |
| 100 kintančių ekranų, kadro mediana, ms | 9,50 / 8,98 / 9,60 | 9,00 / 9,09 / 8,48 | 9,36 → 8,86 |
| 100 ekranų įkėlimas į GPU, vidurkis, ms per kadrą | 3,85 / 3,53 / 3,85 | 3,49 / 3,61 / 3,36 | 3,74 → 3,49 |

\* Šiame paleidime kontrolė be monitorių nukrypo 0,21 ms (riba 0,20 ms), todėl jis pažymėtas nepatikimu (FAIL „measurement is steady enough“). Jis nepašalintas ir įtrauktas į vidurkį.

Išvada. GRD kelias, kurį naudoja žaidimas, nepablogėjo. Be GRD dev.5 trijuose paleidimuose buvo vidutiniškai 0,09 ms lėtesnis. Tai mažiau už 0,2 ms kontrolės ribą. Naujo piešimo darbo dev.5 neturi, todėl priežastis nenustatyta. Pirmas monitorius per seansą įkeliamas vidutiniškai 8 ms ilgiau. Galutiniame ZIP paleidime išmatuota 99 ms, riba 120 ms. Tikėtina priežastis – vienkartinis ACTIVE kilpos sudarymas (žr. žemiau).

## Galutinis ZIP (MATUOTA)

| Monitorių | GRD prideda, ms | Be GRD prideda, ms |
|---:|---:|---:|
| 0, kontrolė | −0,02 | −0,03 |
| 1 | 0,21 | 0,18 |
| 10 | 0,24 | 0,17 |
| 50 | 0,27 | 0,47 |
| 100 | 0,34 | 0,89 |

- Pirmas monitorius: rinkinio patikra ir įkėlimas 99 ms, pirmas modelis 1,0 ms, pirmas kadras 12 ms. Tekstūros 44 MB, bendros visiems monitoriams.
- Pagrindinė gija, 100 budinčių monitorių: vidurkis 152 µs, mediana 36 µs kadrui, 700 rūdos skaitymų per sekundę. 100 miegančių už 87 m: 17 µs, rūdos neskaito.
- LED, 100 monitorių su GRD: „kvėpuojanti“ žalia prideda 0,068 ms, DEPLETED balta ir raudona – 0,059 ms. Riba 0,5 ms.
- Garsai, 100 budinčių monitorių 2 m atstumu: 196 µs kadrui, vienu metu ne daugiau kaip 7 garsai. Miegant garsų nėra.
- Visi 33 našumo patikrinimai: PASS AUTOMATED.

## ACTIVE kilpa pirmyn ir atgal

| Kas | Reikšmė | Rūšis |
|---|---|---|
| Kilpos ilgis | 1 439 998 pavyzdžiai, 48 kHz mono, 30,000 s | MATUOTA (`audio-loop-zip.log`) |
| Kada sudaroma | Vieną kartą, kai įkeliamas rinkinys. Kadrų metu – niekada. | PASS STATIC (OreMonitorAssets.cs) |
| Dekodavimas | Šaltinis nuskaitomas vieną kartą (GetData), paskui jo duomenys atlaisvinami (UnloadAudioData) | PASS STATIC |
| Atmintis kadrų metu | Naujų paskirstymų nėra. Būsenų žurnalas rašomas tik pasikeitus būsenai, ne daugiau kaip 200 eilučių. | PASS STATIC. Paskirstymų skaitiklis reikalauja „development“ grotuvo, kuris atidaro tinklo prievadą, todėl IV.R4 nepaleistas: BLOCKED |
| Papildoma garso atmintis | Apie +1,4–2,9 MB: nauja kilpa 2,9–5,8 MB, atėmus atlaisvintą 1,4–2,9 MB šaltinį, priklausomai nuo to, kaip „Unity“ saugo PCM | ĮVERTINIMAS |
| Papildomas įkėlimo laikas | Apie +8 ms vieną kartą per seansą | MATUOTA poromis, priskyrimas kilpai – ĮVERTINIMAS |
| Garso šaltiniai | Tas pats bendras pool, ne daugiau kaip 7 vienu metu, papildomų AudioSource nėra | PASS AUTOMATED (`audio-loop`, `audio-crowd`, `perf-sound`) |

## Ko nepatikrinta

- Paskirstymų kiekis kadrui (memory suite): BLOCKED. Jam reikia „development“ grotuvo su tinklo prievadu, o užkardos išimtys draudžiamos.
- Našumas žaidimo pasaulyje su DLSS ir PhoenixGlobalIllumination: NOT TESTED.
