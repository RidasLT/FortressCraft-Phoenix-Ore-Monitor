# IV.R3 · Garso patikra

Ridas ir ChatGPT · 2026-12-28 · Claude · v0.4.0-dev.4

Kiekviena būsena groja jai skirtą Rido failą 100 % šaltinio garsumu. Tai patvirtinta palyginus įrašytą modulio garsą su originalais, o ne pagal failų vardus: **PASS** laboratorijoje. Ar garsas pakankamas žaidimo triukšme: **NOT TESTED**.

## Būsenos, failai ir nuostatos

| Būsena | Originalas assets/audio | Klipas moduje | Trukmė | Šaltinio garsumas | Girdima iki | Kartojimas |
|---|---|---|---:|---:|---:|---|
| SCANNING | ZS_Active.wav | RF_Active | 15,00 s | 100 % | 5 m | nuolat |
| ACTIVE | ZS_Active.wav | RF_Active | 15,00 s | 100 % | 5 m | nuolat |
| PAUSED | GS_Paused.wav | RF_Paused | 6,12 s | 100 % | 20 m | kas 30 s |
| LOW RESOURCE | RS_LowResource.wav | RF_LowResource | 3,32 s | 100 % | 20 m | kas 15 s |
| DEPLETED | BS_Depleted.wav | RF_Depleted | 1,96 s | 100 % | 20 m | kas 5 s |

Dev.3 garsumai buvo 12 %, 30 %, 37,5 % ir 45 %. Jie pakeisti, o ne padauginti. Ribos ir kartojimas liko tie patys.

## Ar tikrai groja tas failas

Kiekvienos būsenos garsas įrašytas iš „Unity“ garso išėjimo ir palygintas su visais keturiais originalais. 1,0000 reiškia tapatų signalą.

@IDENTITY_TABLE@

SCANNING sutapimas mažesnis tik todėl, kad pasigirsdama kilpa per ketvirtį sekundės pagarsėja nuo nulio. Be šios pradžios jis taip pat 1,0000.

Papildomai lyginti patys klipai, kuriuos modulis užkrauna žaidimo metu: visų keturių koreliacija su originalu 1,00000, skirtumas nuo išvestinės kopijos žemiau −270 dB. Žurnalas – [identity-zip](../logs/IVR3/identity-zip.log).

## Garso kelias

| Grandis | Rasta | Būklė |
|---|---|---|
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

@LOUDNESS_TABLE@

Dev.3 iš 3 m ACTIVE buvo 20 dB tylesnis už DEPLETED. Todėl galėjo atrodyti, kad girdisi tik BS_Depleted, nors kiti failai taip pat grojo. Dev.4 šis skirtumas @GAP3@ dB. ACTIVE specialiai lieka tyliausias, nes tai nuolatinis fonas.

## Silpnėjimas tolstant

Bendras lygis (RMS, dBFS) skirtingu atstumu. Nuo ribos išėjimas lygus nuliui.

@CURVE_TABLE@

Silpnėjimas tiesinis, didžiausias nuokrypis @CURVE_DEV@ dB. Lygis kiekvienoje ausyje −3,01 dB žemiau failo, nes „Unity“ vieną kanalą po lygiai padalija abiem ausims. Tai didžiausias galimas 3D šaltinio garsumas. Žurnalas – [audio-curve](../logs/IVR3/audio-curve-zip.log).

## Laikas ir perėjimai

- Signalų pradžios per bandymą: PAUSED @SIG_PAUSED@ s, LOW RESOURCE @SIG_LOW@ s, DEPLETED @SIG_DEPL@ s. Pirmas signalas suskamba iš karto. Žurnalas – [audio-signals](../logs/IVR3/audio-signals-zip.log).
- Iš SCANNING į ACTIVE pereina tas pats šaltinis. Per @KEEP@ s grojimo padėtis nė karto nešoktelėjo ([audio-scene](../logs/IVR3/audio-scene-zip.log)).
- 34 s kilpa groja be tarpo, ilgiausia tyla 0,00 s ([audio-loop](../logs/IVR3/audio-loop-zip.log)).
- Keičiantis būsenai senas garsas nutrūksta iš karto. Vienas monitorius niekada negroja dviejų garsų.

## Iškraipymai ir daug monitorių

Esant 100 % garsumui, keli tuo pačiu metu paleisti aliarmai susidėdavo iki +4,6 dBFS ir garsas būdavo iškraipomas ([prieš pataisą](../logs/IVR3/audio-before-crowd.log)). Dabar skirtingų monitorių signalai pradedami bent 0,35 s vienas po kito, o visi arčiausi spėja per 1,5 s.

@CROWD_TABLE@

Vienu metu skamba daugiausia trys artimiausios kilpos ir keturi signalai. Žurnalas – [audio-crowd](../logs/IVR3/audio-crowd-zip.log).

## Ką patikrinti žaidime

1. Stovėk 1 m nuo ACTIVE monitoriaus. Kilpa turi būti aiškiai girdima, nuo 5 m – tyla.
2. Žurnale rask keturias eilutes „First sound“. Pavyzdys iš laboratorijos: „First sound ACTIVE: clip RF_Active, 15.00 s, volume 1.000, game 1.000, 1.60 m of 5 m, playing True, silenced False, mixer none“. Žaidime vietoje „mixer none“ turi būti „mixer Gameplay“, o vietoje „game 1.000“ – pasirinktas pagrindinis garsumas.
3. Jei „playing True“, „silenced False“ ir „volume 1.000“, bet ACTIVE vis tiek negirdėti, garsą slepia žaidimo mikseris arba triukšmas.

ACTIVE kopija siekia −6,9 dBFS, todėl ją dar galima pagarsinti iki 6,9 dB be iškraipymo. To nedariau: užduotyje prašoma 100 % šaltinio garsumo ir nestiprinti aklai. Sprendimą palieku Ridui po bandymo.

Garsų platinimo teisės nepatvirtintos, todėl leidimas lieka privatus.
