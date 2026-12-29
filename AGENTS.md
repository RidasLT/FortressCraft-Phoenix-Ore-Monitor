# Ore Monitor · taisyklės agentams ir kūrėjams

**Projekto autorius: Ridas**

Privalomos ir nuolatinės taisyklės kiekvienam DI agentui ir žmogui. Kūrimas sustabdytas po V etapo (0.5.0), kol Ridas išbandys 0.5.0 žaidime. Pradėkite nuo [PROJECT_RESUME.md](PROJECT_RESUME.md) ir nieko nepradėkite be Rido užsakymo. Prieš keisdami ką nors, perskaitykite [PROJECT_STATUS.md](PROJECT_STATUS.md), [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), [docs/KNOWN_ISSUES.md](docs/KNOWN_ISSUES.md) ir paskutinę etapo ataskaitą [docs/STAGE_5_REPORT_LT.md](docs/STAGE_5_REPORT_LT.md).

## Autorius

- Projekto autorius visada yra **Ridas**: README, dokumentuose, leidimų aprašuose, pakeitimų sąrašuose, padėkose ir kiekvienoje būsimoje užduotyje. „Savininkas“ dokumentuose reiškia Ridą.
- Joks DI agentas nėra autorius. DI pagalbą galima paminėti kaip pagalbą.
- Techniniai identifikatoriai (`Ridas.OreMonitor`, `InferSSD` senuose paketuose, failų ir klasių vardai) nekeičiami. Išleisti failai dėl jų nekeičiami.

## Paskirtis ir ribos

Vienas FortressCraft Phoenix modas: statomas prietaisas Ore Monitor, kuris rodo rūdos telkinio likutį, pradinį kiekį, iškasimo greitį ir likusį laiką, su LED juostomis, garsu ir aplinkos šviesa.

- Tik žaidimo įkroviklis `FortressCraftMod`. Jokio BepInEx, Harmony, injekcijos ar papildomo įkroviklio.
- Naujų funkcijų, karkasų, paketų tvarkyklių ar sprendimų nepridėkite be Rido užsakymo. Nesusijusių klaidų netaisykite pakeliui: užrašykite jas [docs/KNOWN_ISSUES.md](docs/KNOWN_ISSUES.md).
- Neperrašykite veikiančio kodo be priežasties. Nekeiskite failų vien tam, kad jie atitiktų šabloną, ir nelaužykite kelių.
- Kiti projektai (Phoenix Global Illumination, Control Center ir kt.) yra nepriklausomi. Jų nekeiskite ir jų failais nesinaudokite.
- Steam Workshop: nieko neruoškite, neįkelkite ir nekeiskite be atskiro Rido leidimo.

## Architektūra trumpai

Žaidimo logika (`Survey`, `Deposit`, `Mining`, `NativeMiners`, `NativeVoxels`) neliečia Unity scenos ir veikia ir žaidimo įkėlimo gijose. Scena (`OreMonitorScene`, `Screen`, `Lamps`, `EnvironmentalLights`, `OreMonitorAudio`) veikia tik pagrindinėje gijoje. Rinkiniai `oremonitor_assets` ir `oremonitor_fade` įkeliami tik tada, kai jų SHA-256 sutampa su kode įrašytais. Išsamiai: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Katalogų struktūra

| Kelias | Paskirtis | Git |
| --- | --- | --- |
| `src/` | Modo kodas, `mod.config`, XML | taip |
| `unity/OreMonitorAssetProject/` | Unity projektas rinkiniams. `Library/`, `Temp/`, `Logs/`, `UserSettings/` neįtraukiami | taip |
| `assets/` | Modelis (I etapas, pagal Rido pavyzdį), tekstūros, garsai, piktogramos. `assets/renders/`, `assets/experiments/`, `assets/review_only/` ir `.blend` failai lieka tik vietoje | taip, išskyrus išvardytus |
| `tests/<etapas>/` | Kiekvieno etapo bandymai. Seni etapai – įrašai, jų nekeiskite | taip |
| `scripts/<etapas>/` | Kiekvieno etapo laboratorijos ir pakavimo scenarijai | taip |
| `tools/` | Projekto įrankiai. `tools/Blender/`, `tools/python/` ir archyvai lieka tik vietoje | dalinai |
| `docs/` | Dokumentai, ataskaitos, dizaino nuorodos, vaizdai | taip |
| `releases/testing/v<versija>/` | Paruošti paketai. Tik vietoje, ZIP yra GitHub Releases | ne |
| `releases/stable/` | Tik Rido žaidime patvirtinti paketai | ne |
| `build/` | Tik generuojami failai, laboratorijos grotuvas, projekto Python bibliotekos | ne |
| `logs/<etapas>/` | Bandymų žurnalai | ne |
| `backups/<etapas ar data>/` | Atsarginės kopijos su kontrolinėmis sumomis. Niekada neperrašyti | ne |
| `archive/` | Senos medžiagos archyvas. Netrinti | ne |

## Darbo eiga

1. Patikrinkite, ar nedirba kitas agentas: neseniai pakeisti failai už `build/` ribų, veikiantys kompiliavimo ar bandymų procesai. Jei dirba, jo failų nekeiskite, praneškite ir laukite.
2. Prieš keisdami išleistą versiją, nukopijuokite jos `src` ir bandymus į naują `backups/<etapas>/` aplanką su kontrolinėmis sumomis.
3. Užrašykite bazinę būseną, padarykite pakeitimą, paleiskite tuos pačius bandymus.
4. Prieš kiekvieną įrašymą į Git paleiskite `python tools/check-repository.py`.
5. Užduoties pabaigoje atnaujinkite [PROJECT_STATUS.md](PROJECT_STATUS.md), [CHANGELOG.md](CHANGELOG.md) ir, jei reikia, [releases/README.md](releases/README.md).

## Leidimai ir versijos

- Kiekvienas paketas – į `releases/testing/v<versija>/`: ZIP (`Ridas.OreMonitor/1/...`), `SHA256SUMS.txt`, `CHANGELOG.md`, `OWNER_INSTRUCTIONS_LT.md`. Jį kuria `scripts/<etapas>/release.ps1` tik po to, kai visi bandymai praėjo su tais pačiais failais.
- Kiekviena versija unikali. Esamo paketo niekada neperrašykite, nekompiliuokite iš naujo ir neredaguokite.
- Versiją keiskite `src/OreMonitor.csproj` (`<Version>`) ir `src/mod.config` aprašyme. Manifesto `<Version>` lieka `1`, nes tai aplanko vardas.
- **Stabilių leidimų apsauga.** `releases/stable/` gauna versiją tik tada, kai Ridas tą patį paketą išbandė žaidime ir patvirtino. Paketas kopijuojamas ir patikrinama SHA-256, niekada neperkompiliuojamas. Šiuo metu stabilaus leidimo nėra.
- GitHub Release gauna nepakeistą ZIP, `SHA256SUMS.txt` ir `CHANGELOG.md`. Žyma dedama tik ant įrašo, kurio `src` duoda tą patį įskiepį baitas į baitą. ZIP failai į Git neįrašomi. Žymos niekada neperkeliamos.

## Bandymai

- Komandos ir etaloniniai rezultatai: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) ir [docs/testing/README.md](docs/testing/README.md).
- Būsenos žodžiai: PASS LIVE (žaidime), PASS OFFLINE / PASS AUTOMATED (laboratorijoje), PASS STATIC (skaitant kodą), PARTIAL, FAIL, BLOCKED, NOT TESTED. Laboratorijos rezultatas niekada nėra PASS LIVE. Nebandytas dalykas nėra pavykęs.
- Niekada nesilpninkite bandymo, kad jis praeitų. Bandymai su paketu leidžiami su failais, išskleistais iš galutinio ZIP.
- Pamoka iš 0.4.0-dev.3: visi laboratorijos bandymai praėjo, o žaidime buvo klaidų. Versijos neskelbkite veikiančia be Rido bandymo.

## Rido leidimai

- Žaidimo, Steam, Unity ar kitų programų nepaleiskite be aiškaus leidimo.
- Į žaidimo `Mods` aplanką nediekite be leidimo. Paprastai ZIP įdiegia pats Ridas.
- Nekeiskite žaidimo failų, kitų modų, kitų projektų, Rido išsaugotų pasaulių ir asmeninių nustatymų.
- Git įrašus, `push`, žymas, GitHub Releases, Issues, Milestones ir Actions darykite tik Ridui paprašius. Saugykla yra **privati** (<https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor>) ir tokia lieka.
- Galutinės ataskaitos – lietuviškai, trumpos, su tiksliais keliais.

## Saugumo apribojimai

- Niekada neįrašykite į Git slaptažodžių, prieigos raktų, licencijų serijos numerių, el. pašto adresų, asmeninių kelių (`C:\Users\<vardas>`), `Player.log`, išsaugotų pasaulių, žurnalų ar talpyklų. Prieš įrašymą tai tikrina `tools/check-repository.py`.
- Neprašykite prieigos raktų pokalbyje ir jų nerodykite.
- Jokio `push --force`, istorijos perrašymo ar globalių Git nustatymų keitimo. Git LFS – tik su pagrindimu ir Rido leidimu.
- Nekopijuokite į projektą žaidimo kodo, Unity paketų šaltinių ar kitų svetimų failų. Žaidimo DLL naudojami tik kompiliuojant, iš įdiegto žaidimo.
- Garsų viešo platinimo teisės nepatvirtintos. Saugyklos ir leidimų nedarykite viešų.

## Visuotinės taisyklės

Projekto autorius visada Ridas. Saugykla visada PRIVATI. Dirbama tik su šiuo projektu. Nepriklausomi projektai nekeičiami. Naujų funkcijų nepridedama be užsakymo. Veikiantis kodas be reikalo neperrašomas. Patvirtinti stabilūs failai nekeičiami. Įdiegtos programos, asmeniniai nustatymai ir išsaugoti pasauliai nekeičiami. Jokių virtualių mašinų, Hyper-V ar Windows Sandbox. Jokio DI kompiuterio valdymo ir bendro darbalaukio automatizavimo. Jokių neleistų operacinės sistemos pakeitimų, ugniasienės taisyklių ar tinklo išimčių. Jokių neleistų programų, žaidimo ar Unity paleidimų. Jokio neleisto viešo skelbimo. Jokių mokamų paslaugų. Jokio `push --force`. Jokio automatinio viešos saugyklos kūrimo. Jokių išgalvotų funkcijų ar bandymų rezultatų. Be Rido prašymo nekurkite atskirų HTML peržiūrų, animacijų demonstracijų ar dizaino demonstracinių puslapių.
