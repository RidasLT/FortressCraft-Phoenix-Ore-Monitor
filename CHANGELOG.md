# Pakeitimų istorija

Projekto autorius: Ridas

Trumpa kiekvienos versijos santrauka. Visas kiekvieno paketo aprašas yra jo `CHANGELOG.md` GitHub Releases ir vietiniame `releases/testing/v<versija>/` aplanke. Paketų būsenos ir kontrolinės sumos: [releases/README.md](releases/README.md).

Būsenos žodžiai: PASS LIVE – patikrinta žaidime; PASS AUTOMATED – praėjo automatiniai bandymai laboratorijoje; NOT TESTED – nebandyta.

## Saugykla · 2026-12-29

- Sukurta privati GitHub saugykla. Pridėti README, AGENTS, PROJECT_STATUS, PROJECT_RESUME, CONTRIBUTING, SECURITY, dokumentų rodyklė, architektūra, kūrimo aprašas, žinomos problemos, pamokos, optimizuoti vaizdai, saugyklos patikra ir GitHub Actions.
- Modo kodas, rinkiniai ir paketai nepakeisti. Iš keturių ataskaitų pašalinti asmeniniai keliai ir Unity licencijos serijos numeris. Originalai lieka vietinėje atsarginėje kopijoje.

## 0.5.0 · 2026-12-29 · V etapas

READY FOR OWNER LIVE TEST. Žaidime NOT TESTED.

- **D3 žiedas** aplink rūdos piktogramą, 6 s per apsisukimą. Statinis oktagonas pašalintas. Piktograma sumažinta nuo 204 iki 144 px.
- **G1 grąžtas** vietoj kirtiklio, 16 kadrų po 60 ms. Sukasi tik tada, kai kasėjas iš tikrųjų kasa.
- **Laikrodis ir telemetrija**: rodyklė sukasi tik su tikru ETA, žymės bėga tik kasant ar SCANNING metu. Nuo 8 iki 12 m sustoja.
- **LED** pagal Rido patvirtintą hex paletę. Raudona vėl raudona, ne oranžinė.
- **Aplinkos šviesa**: 4 HDRP stačiakampės šviesos 10 artimiausių prietaisų.
- **LCD žiūrėjimo kampas** ir **stabilesnis RESUMING**: trumpi energijos pertrūkiai nebeperjungia į PAUSED, PAUSED tik po 8 s.
- Laboratorijoje: 42 rinkiniai, 1019 patikrų, 0 nepavyko. Mutantai 33/33.
- Darbą pradėjo Codex agentas Astra, užbaigė Claude. Kas ką padarė: [docs/STAGE_5_REPORT_LT.md](docs/STAGE_5_REPORT_LT.md).

## 0.4.0-dev.5 · 2026-12-28 · IV.R4 etapas

Ridas išbandė žaidime: 11 iš 12 punktų PASS LIVE (Rido pranešimas V etapo užsakyme). DLSS ir GI NOT TESTED.

- Nauja būsena **RESUMING** tarp PAUSED ir ACTIVE: juostos balta / žalia po 250 ms.
- ACTIVE garsas grojamas pirmyn ir atgal kaip 30 s kilpa be šuolio.
- Būsenų pasikeitimai įrašomi į Player.log.
- LED OFF fazė visiškai tamsi. Iškasus telkinį ranka, juostos prieš DEPLETED nebeužgęsta.

## 0.4.0-dev.4 · 2026-12-28 · IV.R3 etapas

Žaidimo rezultatas neužrašytas.

- SCANNING trunka bent 10 s ir baigiasi, kai žinomi visi rodmenys. Žalios juostos, ACTIVE ir skaičiai atsiranda tame pačiame kadre.
- Greitis skaičiuojamas iš pilnų maždaug 30 s kasėjo ciklų.
- Visų būsenų garsumas 100 %. Blukimas nuo 10 iki 35 m, nuo 35 m ekranas išjungiamas. LED emisija 5 kartus stipresnė.

## 0.4.0-dev.3 · 2026-12-28 · IV.R2 etapas

Žaidime: dalis veikė (SCANNING balta ir žalia), garsai per tylūs, ACTIVE negirdimas, blukimas nematomas, LED per blankūs. Visi laboratorijos bandymai buvo praėję.

- SCANNING bent 10 s, darbo požymiai tikrinami atskirai, garsai 50 % garsesni, 11 rūdų piktogramų tiesiai rinkinyje.

## 0.4.0-dev.2 · 2026-12-28 · IV.R1 etapas

Žaidime NOT TESTED.

- Pradžioje SCANNING, atskirtos darbo būsenos, slenkanti LOSS / MIN statistika, bendras stebėjimas su miegu nuo 40 m, rinkinys `oremonitor_fade`.

## 0.4.0-dev.1 · 2026-12-27 · IV etapas

Žaidime PARTIAL.

- Tikri telkinio duomenys: sujungta rūdos gysla, tikri vienetai, BASE, LOSS / MIN, ETA. Būsenos, LED ir garsas valdomi automatiškai. 11 Rido rūdų piktogramų.

## 0.3.0-dev.5 · 2026-12-27 · III.R2 etapas

Ridas žaidime patvirtino: prietaisas matomas, teisingos tekstūros, aiškus ekranas, blukimas, erdvinis garsas, keturios LED spalvos (DEMO duomenys).

- Ištaisytas nematomas prietaisas: rinkinyje trūko GPU Resident Drawer šešėliuoklio variantų.
- Rido Substance Painter tekstūros, DEMO ekranas, keturios būsenos su LED ir garsu.

## 0.3.0-dev.4 · 2026-12-27 · III etapo atkūrimas

FAIL LIVE: prietaisas nematomas, garso nėra. Statymas ir nuėmimas veikė.

- Pirmas žaidimo paketas `Ridas.OreMonitor`: Rido modelis, HDRP medžiagos, receptas iš 1 Copper Bar, statymas šešiomis kryptimis.

## Ankstesni bandymai · 2026-12-26–27

- **0.3.0-dev.1–dev.3** (III etapas): medžiagų, rinkinio ir pirmojo `Ridas.OreMonitor` įskiepio bandymai. Tik vietiniai aplankai.
- **0.2.0-dev.1-InferSSD** (II etapas): pirmasis įskiepis su senu techniniu ID `InferSSD.OreMonitor`. Tik vietinis aplankas.
- **0.1.0-review.1** (I etapas): sugeneruotas 3D modelis ir Blender vaizdai Rido peržiūrai. Ne modas.
