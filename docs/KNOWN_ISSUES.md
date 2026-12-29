# Žinomos problemos ir apribojimai

Projekto autorius: Ridas · būsena 0.5.0, 2026-12-29

Šaltinis – [STAGE_5_REPORT_LT.md](STAGE_5_REPORT_LT.md) 18 skyrius ir ankstesnės ataskaitos. Kiekviena eilutė turi būseną. Naujų klaidų čia nėra: 0.5.0 žaidime dar nebandytas.

## Nepatikrinta

| Kas | Būsena | Pastaba |
| --- | --- | --- |
| 0.5.0 žaidime | NOT TESTED | Laboratorijos PASS nėra PASS LIVE. 0.4.0-dev.3 praėjo visus laboratorijos bandymus ir vis tiek klydo žaidime |
| DLSS | NOT TESTED | Laboratorijoje DLSS nėra. Išbandyta TAA ir STP iš 30 % raiškos: LED OFF be likučio, spalvos teisingos. Modas DLSS nustatymų nekeičia |
| Phoenix Global Illumination | NOT TESTED | Modas nuo jo nepriklauso. Aplinkos šviesos neįtrauktos į „ray tracing“ |
| Atsarginės taškinės šviesos | PASS STATIC | Abu Phoenix HDRP nustatymai leidžia stačiakampes šviesas, todėl šis kelias laboratorijoje nepasiekiamas |
| Atminties bandymas | BLOCKED | Kūrėjo grotuvas atidaro tinklo prievadą ir prašo ugniasienės išimties. Naujų objektų skaičius kadre nematuotas; nuotėkio bandymas praeina |
| Visos šešios statymo pusės, tikslus grąžintų vienetų skaičius, iškasta atrama | NOT TESTED žaidime | Ridas to dar nepatvirtino |
| 10–100 prietaisų žaidime | NOT TESTED | Laboratorijoje 100 prietaisų: iki +0,38 ms prieš dev.5 |
| Kitos vaizdo plokštės ir Windows versijos | NOT TESTED | Tikrinta tik RTX 4090, Windows 11 Pro |

## Žinomos ribos

- **G1 grąžtas nuo 14 m beveik nematomas.** Kadrų skirtumas tik keli pikseliai. D3 žiedas matomas.
- **Molibdeno piktogramos atsarga maža.** Laboratorijos vaizdo analizėje 144 px molibdenas laimi 0,9542 prieš 0,9517 artimiausią rūdą. Visos 11 rūdų atpažintos. Tai analizės riba, ne žaidimo klaida. Ridas tikrina N3 punkte.
- **Nuolat energijos trūkstantis kasėjas gali ilgai likti RESUMING**, greitis ir ETA „---“. Taip suprojektuota, laukia Rido patvirtinimo (R1–R7).
- **Našumas.** 100 matomų prietaisų 4K kadrą pailgina nuo +0,02 iki +0,38 ms prieš dev.5. Pagrindinė gija +3–25 µs.
- **Vaizdo atmintis.** 47 MiB modo tekstūrų (dev.5 – 44 MiB): D3 žiedas 1,3 MiB ir G1 grąžtas 2,0 MiB.
- **Receptas laikinas.** 1 Copper Bar. Galutinis receptas laukia Rido sprendimo.
- **Tik Unity 6000.2.7f2, HDRP ir Direct3D 12.** Kitaip modelis neįkeliamas.
- **Stebėjimo dydis ribotas.** Visi stebimi telkiniai kartu – iki 128 telkinių ir 262 144 rūdos blokų. Viršijus rodoma SCAN LIMIT.
- **Garsų licencijos nepatvirtintos.** Saugykla ir leidimai lieka privatūs.

## Saugykla

- `docs/STAGE_*` ataskaitos, `docs/*_dev*.md` ir HTML galerijos yra įrašai. Jose esančios nuorodos į `logs/`, `build/`, `backups/`, `assets/renders/` ir `releases/` veikia tik Rido kompiuteryje, nes šie aplankai į Git neįrašomi.
- `docs/design/OreMonitor_Animation_Preview.html`, `scripts/V/preview.html`, `preview_data.py` ir `check_preview.cjs` sukurti 2026-12-29 12:48–12:54, Astros (Codex) darbo metu. Jie palikti, į paketą nepatenka. Naujų tokių failų be Rido prašymo nekurti.
- `assets/models/OreMonitor.blend` į saugyklą neįtrauktas: Blender suspaustame faile įrašė asmeninį aplanko kelią, o Rido originalo keisti negalima. Saugykloje yra `.fbx` ir `.glb` eksportai.
- `tools/AssemblyInspector/` turi tik projekto failą, šaltinio nėra.
- Piktogramų PNG metaduomenyse (`assets/icons/*.png`, atvaizduota Blender) Blender įrašė projekto aplanko kelią `E:\AI-Projects\...`. Vartotojo vardo jame nėra, originalai nekeisti.
- Ankstesnių etapų scenarijai (`scripts/R1` … `scripts/IVR4`) rodo į tų etapų `build/` ir `logs/` aplankus.
