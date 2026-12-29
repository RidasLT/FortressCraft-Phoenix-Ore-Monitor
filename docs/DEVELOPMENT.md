# Kūrimas ir bandymai

Projekto autorius: Ridas · būsena 0.5.0

Visos komandos vykdomos iš projekto šaknies PowerShell 7 aplinkoje. Žaidimo, Steam ar Unity nepaleiskite be Rido leidimo (žr. [AGENTS.md](../AGENTS.md)).

## Ko reikia

| Įrankis | Kam | Saugykloje |
| --- | --- | --- |
| .NET 10 SDK | Įskiepis (netstandard2.1) ir bandymų programos (net10.0) | ne |
| Įdiegtas FortressCraft Phoenix 1.00d | Žaidimo DLL kompiliavimui (`FortressCraftPhoenix_Data\Managed`) | ne |
| Unity 6000.2.7f2 su HDRP 17.2 | Rinkiniai, laboratorijos grotuvas | ne |
| Python 3 su Pillow ir NumPy | Vaizdų matavimas, veidas, mutantai | ne. Projekto kopija – `build/R2/pylib` |
| Blender 4.5 | Modelio šaltinis `assets/models/OreMonitor.blend` (tik Rido kompiuteryje: suspaustame faile Blender įrašė asmeninį aplanko kelią). Saugykloje yra eksportai `.fbx` ir `.glb` | ne |

`build/` kuriamas vietoje ir į Git neįrašomas: įskiepis, rinkiniai, laboratorijos grotuvas `build/R2/player`, Python bibliotekos.

## Įskiepis

```powershell
dotnet build src/OreMonitor.csproj -c Release -v q -nologo --configfile scripts/V/offline.config -p:NuGetAudit=false -p:GamePath="<žaidimo aplankas>"
```

Rezultatas – `build/V/plugin/Ridas.OreMonitor.dll`. `DebugType none` ir fiksuoti nustatymai daro kompiliavimą atkuriamą: dabartinis `src` duoda SHA-256 `FFACBDB4…2D75`, tą patį kaip 0.5.0 pakete. `offline.config` neleidžia NuGet prisijungti prie tinklo.

## Rinkiniai

- `oremonitor_assets` – modelis, medžiagos, tekstūros, garsai. Nekeistas nuo 0.4.0-dev.4. Jo SHA-256 – `src/BundleIdentity.cs`.
- `oremonitor_fade` – LCD rinkinys:

```powershell
pwsh scripts/V/unity.ps1 -Project unity/OreMonitorAssetProject -Method StageVBuild.Build -Log <vardas> -Extra '-stageOut','lcd2'
```

Rezultatas – `build/V/lcd2`, žurnalas – `logs/V/<vardas>.log`. `unity.ps1` paleidžia redaktorių be lango iš `E:\Unity\PhoenixToolchain\6000.2.7f2\Editor\Unity.exe`; kitame kompiuteryje šį kelią reikia pakeisti. Pakeitus rinkinį, reikia pakeisti `LcdSum` faile `src/OreMonitorAssets.cs` ir sumą `scripts/V/release.ps1`, tada paleisti visus bandymus.

## Bandymai

| Rinkinys | Kas tikrinama | Kur veikia |
| --- | --- | --- |
| `tests/V/Core` | Būsenos, greitis, RESUMING, miegas, LED laikai – simuliacija be Unity scenos | .NET, reikia žaidimo `UnityEngine.CoreModule.dll` |
| `tests/V/Native` | Žaidimo klasių naudojimas | .NET su žaidimo DLL |
| `tests/V/Harness` | Scena, ekranas, LED spalvos, garsas, blukimas, D3, G1, šviesos, žiūrėjimo kampas, našumas, atmintis | Unity HDRP laboratorijos grotuvas, Direct3D 12 |
| `scripts/V/mutants.py` | Ar bandymai sugauna sąmoningai įterptas klaidas | Python |

Eiga (V etapas):

```powershell
pwsh scripts/V/stage.ps1 -Name <kandidatas>          # įskiepis ir paketo failai į build/V/stage/<kandidatas>
pwsh scripts/V/check.ps1 -Name <kandidatas> -Group a  # taip pat b, c, new; perf – tik vienas; post – po a ir c
pwsh scripts/V/release.ps1 -Stage <kandidatas>        # ZIP į releases/testing, išskleidžia į build/V/unpacked
pwsh scripts/V/check.ps1 -Name zip -Group a           # visi rinkiniai dar kartą su failais iš ZIP
python -I scripts/V/mutants.py <žymė>
pwsh scripts/V/pairs.ps1 -Label <žymė> -Stage <kandidatas>   # našumas prieš dev.5
```

Rinkinių sąrašas – `scripts/V/suites.psd1`. Žurnalai – `logs/V/` (į Git neįrašomi). Rezultatų lentelė – `scripts/V/results.py`.

- Grupės a, b, c gali veikti kartu. `perf` matuoja laiką ir turi veikti viena.
- Atminties rinkinys BLOCKED: jam reikia kūrėjo grotuvo, kuris atidaro tinklo prievadą ir prašo ugniasienės išimties.
- Laboratorijos rezultatas niekada nėra PASS LIVE.

## Saugyklos patikra

```powershell
python tools/check-repository.py
```

Tikrina tik į Git įrašytus failus: UTF-8, draudžiamus aplankus ir failus, failų dydį (iki 20 MB), prieigos raktus, asmeninius kelius ir el. pašto adresus, dabartinių dokumentų nuorodas, autorių pagrindiniuose dokumentuose, versijos sutapimą ir rinkinio sumą. Ją vykdo ir GitHub Actions (`.github/workflows/checks.yml`). Kitų bandymų Actions vykdyti negali, nes jiems reikia žaidimo DLL ir vaizdo plokštės.

## Ankstesni etapai

`tests/<etapas>` ir `scripts/<etapas>` (R1, R2, IV, IVR1–IVR4) yra ankstesnių etapų įrankiai. Jie palikti kaip įrašai ir gali rodyti į tų etapų `build/` ir `logs/` aplankus. Naujam darbui naudokite `scripts/V` arba nukopijuokite juos į naujo etapo aplanką.
