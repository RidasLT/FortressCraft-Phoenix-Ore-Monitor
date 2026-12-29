# IV.R3 · Garso patikra

Ridas ir ChatGPT · 2026-12-28 · Claude · v0.4.0-dev.4

Kiekviena būsena groja jai skirtą Rido failą 100 % šaltinio garsumu. Tai patvirtinta palyginus įrašytą modulio garsą su originalais, o ne pagal failų vardus: **PASS** laboratorijoje. Ar garsas pakankamas žaidimo triukšme: **NOT TESTED**.

## Būsenos, failai ir nuostatos

| Būsena | Originalas assets/audio | Klipas moduje | Trukmė | Šaltinio garsumas | Girdima iki | Kartojimas |
| --- | --- | --- | ---: | ---: | ---: | --- |
| SCANNING | ZS_Active.wav | RF_Active | 15,00 s | 100 % | 5 m | nuolat |
| ACTIVE | ZS_Active.wav | RF_Active | 15,00 s | 100 % | 5 m | nuolat |
| PAUSED | GS_Paused.wav | RF_Paused | 6,12 s | 100 % | 20 m | kas 30 s |
| LOW RESOURCE | RS_LowResource.wav | RF_LowResource | 3,32 s | 100 % | 20 m | kas 15 s |
| DEPLETED | BS_Depleted.wav | RF_Depleted | 1,96 s | 100 % | 20 m | kas 5 s |

Dev.3 garsumai buvo 12 %, 30 %, 37,5 % ir 45 %. Jie pakeisti, o ne padauginti. Ribos ir kartojimas liko tie patys.

## Ar tikrai groja tas failas

Kiekvienos būsenos garsas įrašytas iš „Unity“ garso išėjimo ir palygintas su visais keturiais originalais. 1,0000 reiškia tapatų signalą.

| Įrašyta būsena | ZS\_Active.wav | GS\_Paused.wav | RS\_LowResource.wav | BS\_Depleted.wav |
| --- | ---: | ---: | ---: | ---: |
| SCANNING | **0,9966** | 0,01 | 0,01 | 0,02 |
| ACTIVE | **1,0000** | 0,01 | 0,01 | 0,02 |
| PAUSED | 0,02 | **1,0000** | 0,18 | 0,11 |
| LOW RESOURCE | 0,02 | 0,34 | **1,0000** | 0,11 |
| DEPLETED | 0,05 | 0,45 | 0,15 | **1,0000** |

SCANNING sutapimas mažesnis tik todėl, kad pasigirsdama kilpa per ketvirtį sekundės pagarsėja nuo nulio. Be šios pradžios jis taip pat 1,0000.

Papildomai lyginti patys klipai, kuriuos modulis užkrauna žaidimo metu: visų keturių koreliacija su originalu 1,00000, skirtumas nuo išvestinės kopijos žemiau −270 dB. Žurnalas – [identity-zip](../logs/IVR3/identity-zip.log).

## Garso kelias

| Grandis | Rasta | Būklė |
| --- | --- | --- |
| Originalūs WAV | Visų keturių SHA-256 sutampa su sumomis, išsaugotomis prieš IV.R3 | PASS |
| Išvestinės kopijos | 48 kHz, vienas kanalas. ACTIVE kopija dar III etape sustiprinta 20,1 dB, kitos trys nekeistos. Dev.4 jų neliečia ir papildomai nestiprina | PASS |
| AssetBundle | Yra visi keturi klipai, užkraunami iš karto | PASS |
| Klipo priskyrimas | Pagal lentelę aukščiau, patikrinta įrašu | PASS |
| AudioSource | Garsumas 1,000, 3D, be Doplerio, tiesinis silpnėjimas nuo 0,5 m iki ribos, prioritetas 64 | PASS |
| Atstumas | Skaičiuojamas nuo tikro klausytojo, o ne nuo atsitiktinės kameros | PASS |
| Paleidimas ir tęsimas | Sustabdyta arba išjungta kilpa paleidžiama iš naujo, pašalinus monitorių garsas nutrūksta iš karto, šaltinių nelieka | PASS |
| „Unity“ balsų riba | Vienu metu groja 32 garsai. Tarp 60 garsių mašinų girdimos visos mūsų būsenos | PASS |
| Žaidimo grupė | Šaltinis prijungiamas per žaidimo PauseAudioRouting. Rido dev.3 žurnale įrašyta grupė Gameplay | PASS dev.3 žurnale, dev.4 NOT TESTED |
| Žaidimo mikseris ir „Master Volume“ | Pagal žaidimo failus grupė Gameplay žaidimo metu garso nekeičia. Pagrindinį garsumą ir nutildymą modulis paiso | NOT TESTED žaidime |

## Kiek garsiau nei dev.3

Lygis vienoje ausyje su A filtru, kai monitorius tiesiai priekyje. Apskaičiuotas iš modulio užkrautų klipų ir išmatuotos silpnėjimo kreivės. Šis matas artimiausias girdimam garsumui. Skirtumas 10 dB maždaug atitinka dvigubai garsesnį įspūdį.

| Būsena, dev.3 → dev.4 | 1 m, dB(A) | 3 m, dB(A) | 10 m, dB(A) | Garsiau |
| --- | ---: | ---: | ---: | ---: |
| ACTIVE | −45,9 → −27,4 | −51,9 → −33,5 | tyla | 18,4 dB |
| PAUSED | −40,3 → −29,8 | −41,2 → −30,8 | −45,8 → −35,4 | 10,4 dB |
| LOW RESOURCE | −34,2 → −25,6 | −35,1 → −26,6 | −39,7 → −31,2 | 8,5 dB |
| DEPLETED | −30,7 → −23,8 | −31,7 → −24,7 | −36,3 → −29,3 | 7,0 dB |

Dev.3 iš 3 m ACTIVE buvo 20 dB tylesnis už DEPLETED. Todėl galėjo atrodyti, kad girdisi tik BS_Depleted, nors kiti failai taip pat grojo. Dev.4 šis skirtumas 9 dB. ACTIVE specialiai lieka tyliausias, nes tai nuolatinis fonas.

## Silpnėjimas tolstant

Bendras lygis (RMS, dBFS) skirtingu atstumu. Nuo ribos išėjimas lygus nuliui.

| Būsena | 0,5 m | 1 m | 2 m | 3 m | 4,9 m | 5 m | 10 m | 15 m | 19 m | 20 m |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| ACTIVE | −24,4 | −25,5 | −28,0 | −31,5 | −57,5 | tyla | tyla | tyla | tyla | tyla |
| PAUSED | −22,9 | −23,1 | −23,6 | −24,1 | – | −25,2 | −28,7 | −34,7 | −48,7 | tyla |
| LOW RESOURCE | −23,7 | −23,9 | −24,4 | −24,9 | – | −26,0 | −29,5 | −35,5 | −49,5 | tyla |
| DEPLETED | −24,4 | −24,6 | −25,1 | −25,6 | – | −26,6 | −30,2 | −36,2 | −50,2 | tyla |

Silpnėjimas tiesinis, didžiausias nuokrypis 0,02 dB. Lygis kiekvienoje ausyje −3,01 dB žemiau failo, nes „Unity“ vieną kanalą po lygiai padalija abiem ausims. Tai didžiausias galimas 3D šaltinio garsumas. Žurnalas – [audio-curve](../logs/IVR3/audio-curve-zip.log).

## Laikas ir perėjimai

- Signalų pradžios per bandymą: PAUSED 0,0 / 30,1 / 60,1 s, LOW RESOURCE 0,0 / 15,0 / 30,1 s, DEPLETED 0,0 / 5,0 / 10,1 s. Pirmas signalas suskamba iš karto. Žurnalas – [audio-signals](../logs/IVR3/audio-signals-zip.log).
- Iš SCANNING į ACTIVE pereina tas pats šaltinis. Per 23,6 s grojimo padėtis nė karto nešoktelėjo ([audio-scene](../logs/IVR3/audio-scene-zip.log)).
- 34 s kilpa groja be tarpo, ilgiausia tyla 0,00 s ([audio-loop](../logs/IVR3/audio-loop-zip.log)).
- Keičiantis būsenai senas garsas nutrūksta iš karto. Vienas monitorius niekada negroja dviejų garsų.

## Iškraipymai ir daug monitorių

Esant 100 % garsumui, keli tuo pačiu metu paleisti aliarmai susidėdavo iki +4,6 dBFS ir garsas būdavo iškraipomas ([prieš pataisą](../logs/IVR3/audio-before-crowd.log)). Dabar skirtingų monitorių signalai pradedami bent 0,35 s vienas po kito, o visi arčiausi spėja per 1,5 s.

| Monitoriai | Garsų vienu metu | Viršūnė be tarpo, dBFS | Viršūnė dev.4, dBFS | Iškraipytų mėginių be tarpo | Dev.4 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 100 × ACTIVE | 3 | −6,8 | −7,5 | 0 | 0 |
| 100 × PAUSED | 4 | 2,7 | −4,1 | 6744 | 0 |
| 100 × LOW RESOURCE | 4 | 4,1 | −5,8 | 4096 | 0 |
| 100 × DEPLETED | 4 | 3,2 | −5,8 | 13 728 | 0 |
| 100 įvairių būsenų | 7 | 4,6 | −2,3 | taip | 0 |

Vienu metu skamba daugiausia trys artimiausios kilpos ir keturi signalai. Žurnalas – [audio-crowd](../logs/IVR3/audio-crowd-zip.log).

## Ką patikrinti žaidime

1. Stovėk 1 m nuo ACTIVE monitoriaus. Kilpa turi būti aiškiai girdima, nuo 5 m – tyla.
2. Žurnale rask keturias eilutes „First sound“. Pavyzdys iš laboratorijos: „First sound ACTIVE: clip RF_Active, 15.00 s, volume 1.000, game 1.000, 1.60 m of 5 m, playing True, silenced False, mixer none“. Žaidime vietoje „mixer none“ turi būti „mixer Gameplay“, o vietoje „game 1.000“ – pasirinktas pagrindinis garsumas.
3. Jei „playing True“, „silenced False“ ir „volume 1.000“, bet ACTIVE vis tiek negirdėti, garsą slepia žaidimo mikseris arba triukšmas.

ACTIVE kopija siekia −6,9 dBFS, todėl ją dar galima pagarsinti iki 6,9 dB be iškraipymo. To nedariau: užduotyje prašoma 100 % šaltinio garsumo ir nestiprinti aklai. Sprendimą palieku Ridui po bandymo.

Garsų platinimo teisės nepatvirtintos, todėl leidimas lieka privatus.
