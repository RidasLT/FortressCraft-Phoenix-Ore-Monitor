# Bandymai ir rezultatai

Projekto autorius: Ridas

## Būsenos žodžiai

| Žodis | Reikšmė |
| --- | --- |
| PASS LIVE | Patikrinta žaidime. Tai daro Ridas |
| PASS OFFLINE / PASS AUTOMATED | Praėjo automatinis bandymas laboratorijoje |
| PASS STATIC | Patikrinta skaitant kodą ar failus |
| PARTIAL | Dalis veikia |
| FAIL | Neveikia |
| BLOCKED | Negalima paleisti dėl išorinės priežasties |
| NOT TESTED | Nebandyta. Tai ne PASS |

## Laboratorija

Atskiras Unity 6000.2.7f2 grotuvas su žaidimo HDRP nustatymais, GPU Resident Drawer ir žaidimo spalvų apdorojimu. Jame veikia tas pats įskiepis ir tie patys rinkiniai, išskleisti iš galutinio ZIP. Kompiuteris: RTX 4090 24 GB, i9-10900K, 64 GB, Windows 11 Pro, Direct3D 12, 3840 × 2160. Žaidimo pasaulio, DLSS ir kitų modų nėra.

## 0.5.0

| | Rezultatas |
| --- | --- |
| Rinkiniai su failais iš ZIP | 42, 1019 patikrų, 0 nepavyko – PASS AUTOMATED |
| dev.5 palyginimui | 38 rinkiniai, 874 patikros |
| Mutantai | 33 iš 33 sugauti |
| Atminties bandymas | BLOCKED |
| Žaidime, DLSS, GI | NOT TESTED |

| Grupė | Rinkiniai | Patikros | Nepavyko | dev.5 |
| --- | ---: | ---: | ---: | ---: |
| new (support, angle, motion) | 3 | 82 | 0 | – |
| a (core, native, scene, range, field, led) | 14 | 629 | 0 | 583 |
| b (scene:lampsclassic, view, fade, same, mount) | 7 | 91 | 0 | 91 |
| c (audio, far, glow, leak) | 10 | 154 | 0 | 154 |
| perf (matrix, perf) | 5 | 50 | 0 | 33 |
| post (garso tapatybė, ping-pong, pikseliai) | 3 | 13 | 0 | 13 |
| **Iš viso** | **42** | **1019** | **0** | **874** |

Visa lentelė: [STAGE_5_TEST_RESULTS.md](STAGE_5_TEST_RESULTS.md). Našumas poromis: [STAGE_5_PERFORMANCE.md](STAGE_5_PERFORMANCE.md). Abu failai nukopijuoti iš paketo nepakeisti, jų nuorodos į `logs/` veikia tik Rido kompiuteryje.

## Našumas, 0.5.0 prieš 0.4.0-dev.5

| | |
| --- | --- |
| 100 matomų prietaisų, visas kadras | nuo +0,02 iki +0,38 ms (dvi serijos) |
| 1–50 prietaisų | nuo −0,3 iki +0,5 ms, matavimo triukšmo dydžio |
| Pagrindinė gija | +3–25 µs |
| Pirmas prietaiso įkėlimas | 108 ms (riba 120, dev.5 – 112) |
| Modo tekstūros | 47 MiB (riba 49, dev.5 – 44) |

## Žaidime

| Versija | Rezultatas | Šaltinis |
| --- | --- | --- |
| 0.3.0-dev.4 | FAIL LIVE: nematomas, garso nėra. Statymas ir nuėmimas veikė | [STAGE_4_REPORT_LT.md](../STAGE_4_REPORT_LT.md) |
| 0.3.0-dev.5 | Ridas patvirtino: matomas, tekstūros, ekranas, blukimas, erdvinis garsas, keturios LED spalvos (DEMO) | [STAGE_4_REPORT_LT.md](../STAGE_4_REPORT_LT.md) |
| 0.4.0-dev.1 | PARTIAL | [STAGE_4_R1_ROOT_CAUSE_ANALYSIS.md](../STAGE_4_R1_ROOT_CAUSE_ANALYSIS.md) |
| 0.4.0-dev.2 | NOT TESTED | – |
| 0.4.0-dev.3 | PARTIAL: SCANNING ir ACTIVE spalvos veikė; garsai per tylūs, blukimas nematomas, LED per blankios | [STAGE_4_R3_ROOT_CAUSE_ANALYSIS.md](../STAGE_4_R3_ROOT_CAUSE_ANALYSIS.md) |
| 0.4.0-dev.4 | Rezultatas neužrašytas | – |
| 0.4.0-dev.5 | 11 iš 12 punktų PASS LIVE, DLSS ir GI NOT TESTED | Rido pranešimas V etapo užsakyme |
| 0.5.0 | NOT TESTED, laukia Rido | [OWNER_INSTRUCTIONS_LT.md](../releases/v0.5.0/OWNER_INSTRUCTIONS_LT.md) |

## Ankstesnių etapų rezultatai

[STAGE_4_R4_TEST_RESULTS.md](../STAGE_4_R4_TEST_RESULTS.md), [STAGE_4_R4_PERFORMANCE.md](../STAGE_4_R4_PERFORMANCE.md), [STAGE_4_R3_PERFORMANCE.md](../STAGE_4_R3_PERFORMANCE.md), [STAGE_4_R3_AUDIO_VERIFICATION.md](../STAGE_4_R3_AUDIO_VERIFICATION.md), [STAGE_4_R1_PERFORMANCE.md](../STAGE_4_R1_PERFORMANCE.md).
