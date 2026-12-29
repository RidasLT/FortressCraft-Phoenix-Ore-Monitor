# Kaip tęsti projektą

Projekto autorius: Ridas · atnaujinta 2026-12-29

Kūrimas sustabdytas po V etapo. 0.5.0 laukia Rido bandymo žaidime. Šis puslapis skirtas tam, kas tęs darbą: žmogui arba DI agentui. Pirmiausia perskaitykite [AGENTS.md](AGENTS.md).

## 1. Pirmas žingsnis

Nieko nekeiskite, kol Ridas nepateikė 0.5.0 bandymo rezultatų pagal [docs/releases/v0.5.0/OWNER_INSTRUCTIONS_LT.md](docs/releases/v0.5.0/OWNER_INSTRUCTIONS_LT.md):

- bandymų numeriai su PASS, FAIL arba NOT TESTED;
- visos `Player.log` eilutės su `[OreMonitor]`;
- vaizdo įrašai A1–A4, R3, S1–S2 ir X1.

Tada:

1. Kiekvieną FAIL atkurkite laboratorijoje prieš taisydami. Pamoka iš 0.4.0-dev.3: laboratorijos PASS nereiškia, kad žaidime veiks.
2. Rido sprendimus (žr. [PROJECT_STATUS.md](PROJECT_STATUS.md)) užrašykite prieš keisdami kodą.
3. Naujas leidimas – nauja versija. 0.5.0 paketo nekeiskite.

## 2. Žinomi faktai

- Kodas `src/` dabar duoda 0.5.0 įskiepį baitas į baitą (`FFACBDB4…2D75`). Jei kompiliuojant gaunasi kitas, vadinasi, pasikeitė kodas, kompiliatorius arba žaidimo DLL.
- Žaidimo DLL imami iš įdiegto žaidimo per `GamePath`. Numatytasis kelias yra `src/OreMonitor.csproj`.
- Rinkinių kontrolinės sumos įrašytos kode: `src/BundleIdentity.cs` (`oremonitor_assets`) ir `src/OreMonitorAssets.cs` (`oremonitor_fade`). Pakeitus rinkinį, reikia pakeisti ir sumą, ir paleisti visus bandymus.
- LCD rinkinys kuriamas Unity metodu `StageVBuild.Build` (`unity/OreMonitorAssetProject/Assets/Ridas/Editor/StageVBuild.cs`). Skydelio medžiaga yra išvestinė Rido medžiagos kopija su 4 × 4 laikikliu, kad į rinkinį nepatektų nereikalinga 10,7 MiB tekstūra.
- Veidas `Face.png` kuriamas `scripts/V/face.py`.
- Atminties bandymas BLOCKED: kūrėjo grotuvas atidaro tinklo prievadą, o ugniasienės išimčių prašyti negalima.
- Garsų viešo platinimo teisės nepatvirtintos.

## 3. Kur kas yra

| Ko reikia | Kur |
| --- | --- |
| Kaip veikia modas | [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) |
| Kaip kompiliuoti ir bandyti | [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) |
| Bandymų rezultatai | [docs/testing/README.md](docs/testing/README.md) |
| Žinomos problemos | [docs/KNOWN_ISSUES.md](docs/KNOWN_ISSUES.md) |
| Pamokos | [docs/LESSONS_LEARNED.md](docs/LESSONS_LEARNED.md) |
| Paskutinio etapo ataskaita | [docs/STAGE_5_REPORT_LT.md](docs/STAGE_5_REPORT_LT.md) |
| Patvirtintas V etapo dizainas | [docs/design/STAGE_5_APPROVED_VISUAL_DESIGN.md](docs/design/STAGE_5_APPROVED_VISUAL_DESIGN.md) |
| Būsimi reikalavimai | [docs/ORE_MONITOR_FUTURE_REQUIREMENTS_LT.md](docs/ORE_MONITOR_FUTURE_REQUIREMENTS_LT.md) |
| Užduotys | [Issues](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/issues) |

## 4. Galimi darbai po Rido bandymo

Tik Ridui patvirtinus. Terminų nėra.

- Galutinis receptas: 1 Charged Lithium Coil, 10 Copper Wire, 3 Fortified PCB, 1 Gold Foil, 1 Copper Housing, 1 Power Storage Block MK1. Laikinas vario receptas pašalinamas.
- Tyrimo atrakinimas – nepatvirtintas, laukiama Rido ekrano nuotraukų.
- VI etapo nustatymų architektūra: išorinis garsų aplankas, `config.ini`, patikra. Atskiros kūrėjo versijos ir `developer.cfg` nebus.
- Paleidimo ekrano animacija.
- Suderinamumas su Phoenix Global Illumination ir Ray Tracing.
- 10–100 prietaisų našumas žaidime.
