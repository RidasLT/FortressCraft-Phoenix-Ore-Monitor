# Projekto būsena

Projekto autorius: Ridas · atnaujinta 2026-12-29

## Dabar

| | |
| --- | --- |
| Paskutinė versija | **0.5.0** (V etapas), 2026-12-29 |
| Būsena | **READY FOR OWNER LIVE TEST**. V etapas nepriimtas. Jį priima Ridas ir ChatGPT po bandymo žaidime |
| Žaidime patikrinta | 0.4.0-dev.5: 11 iš 12 punktų PASS LIVE (Rido pranešimas). DLSS ir GI NOT TESTED |
| Stabilus leidimas | Nėra. `releases/stable/` tuščias |
| VI etapas | Nepradėtas. Pradedamas tik Ridui leidus |
| Steam Workshop | Neruošta. Draudžiama be Rido leidimo |
| Saugykla | Privati: <https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor> |

## 0.5.0 paketas

| | |
| --- | --- |
| ZIP | `Ridas.OreMonitor-0.5.0.zip`, SHA-256 `7583BA0F0E520F9DECBF1173A5432D14E419F74CACF59880370FB97D4100E548` |
| Įskiepis | `plugin_Ridas.OreMonitor.dll`, SHA-256 `FFACBDB4EFEF850C8322302D4F761BEFF305197C042E56A124FAFB21D2CF2D75`. Iš `src` atkuriamas baitas į baitą |
| Modelio ir garso rinkinys | `oremonitor_assets`, SHA-256 `D9C544DC67AEB710DB82550F93CACAAF394170E202278E17687F750D5D36B9F2`, nepakeistas nuo dev.5 |
| LCD rinkinys | `oremonitor_fade`, SHA-256 `ED8798A2F073090E63E2C6CD1D1C565AEFDA4E2CDDCA86F3E7730B995D7342CA` |
| Vietinis aplankas | `releases/testing/v0.5.0/` (į Git neįrašomas) |

## 0.5.0 bandymai

| Patikra | Rezultatas |
| --- | --- |
| Bandymai su failais iš galutinio ZIP | PASS AUTOMATED: 42 rinkiniai, 1019 patikrų, 0 nepavyko (dev.5: 38 rinkiniai, 874) |
| Mutantai | PASS AUTOMATED: 33 iš 33 sugauti |
| Našumas, 100 prietaisų | nuo +0,02 iki +0,38 ms prieš dev.5 |
| Pirmo prietaiso įkėlimas | 108 ms (riba 120) |
| Tekstūrų atmintis | 47 MiB (riba 49, dev.5 44) |
| Atminties bandymas | BLOCKED: kūrėjo grotuvas atidaro tinklo prievadą |
| Žaidime, DLSS, Phoenix Global Illumination | NOT TESTED |

Išsamiai: [docs/STAGE_5_REPORT_LT.md](docs/STAGE_5_REPORT_LT.md), [docs/testing/README.md](docs/testing/README.md).

## Laukia Rido sprendimo

- Ar D3 žiedas turi suktis PAUSED būsenoje (dabar sukasi PAUSED ir LOW RESOURCE, sustoja DEPLETED ir neutraliose būsenose).
- Rūdos piktograma sumažinta nuo 204 iki 144 px, kad tilptų žiedo viduje.
- Tamsioji hex spalva naudojama kaip lęšio spalva LED „kvėpavimo“ dugne.
- Raudonos emisijoje yra 5 % mėlynos (medžiaga lieka #FF0000), kad ACES kreivė nepaverstų jos oranžine.
- Laikrodis ir telemetrija sustoja nuo 8 iki 12 m, D3 ir G1 lieka matomi iki 35 m.
- Galutinis receptas ir tyrimo atrakinimas (žr. Issues).

## Žinomi apribojimai

[docs/KNOWN_ISSUES.md](docs/KNOWN_ISSUES.md).

## Etapai

| Etapas | Versija | Ataskaita |
| --- | --- | --- |
| I | 0.1.0-review.1 | [docs/STAGE_1_REPORT.md](docs/STAGE_1_REPORT.md) |
| II | 0.2.0-dev.1-InferSSD | [docs/STAGE_2_REPORT.md](docs/STAGE_2_REPORT.md) |
| III | 0.3.0-dev.1 … dev.3 | [docs/STAGE_3_REPORT.md](docs/STAGE_3_REPORT.md), [docs/STAGE_3_FINAL_SUMMARY.md](docs/STAGE_3_FINAL_SUMMARY.md) |
| III atkūrimas | 0.3.0-dev.4 | [docs/STAGE_3_RECOVERY_REPORT_LT.md](docs/STAGE_3_RECOVERY_REPORT_LT.md) |
| III.R2 | 0.3.0-dev.5 | [docs/STAGE_3_R2_REPORT_LT.md](docs/STAGE_3_R2_REPORT_LT.md) |
| IV | 0.4.0-dev.1 | [docs/STAGE_4_REPORT_LT.md](docs/STAGE_4_REPORT_LT.md) |
| IV.R1 | 0.4.0-dev.2 | [docs/STAGE_4_R1_REPORT_LT.md](docs/STAGE_4_R1_REPORT_LT.md) |
| IV.R2 | 0.4.0-dev.3 | [docs/STAGE_4_R2_PROGRESS.md](docs/STAGE_4_R2_PROGRESS.md) |
| IV.R3 | 0.4.0-dev.4 | [docs/STAGE_4_R3_REPORT_LT.md](docs/STAGE_4_R3_REPORT_LT.md) |
| IV.R4 | 0.4.0-dev.5 | [docs/STAGE_4_R4_REPORT_LT.md](docs/STAGE_4_R4_REPORT_LT.md) |
| V | 0.5.0 | [docs/STAGE_5_REPORT_LT.md](docs/STAGE_5_REPORT_LT.md) |
