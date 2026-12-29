# III.R1 · 0.3.0-dev.4 · Ridas

**READY FOR OWNER LIVE TEST** · 2026-12-27 · Tik naujam vietiniam „Survival“ pasauliui. Gyvas bandymas neatliktas. Ankstesnio dev.3 verdikto tai nekeičia.

[Galutinė ataskaita](STAGE_3_RECOVERY_REPORT_LT.md) · [Galerija](STAGE_3_RECOVERY_GALLERY.html) · [Instrukcija](OWNER_INSTRUCTIONS_dev4_LT.md)

## Pradinė patikra

- Pradinės 98 failų SHA-256 reikšmės saugomos logs/R1/originals-before.sha256. Kodo ir „Unity“ darbo kopijų atsarga backups/R1.
- Įdiegtas UnityPlayer ir redaktorius 6000.2.7f2 (2b518236b676). RTX 4090, pradžioje laisva 21 922 MiB. Rastas integruotas HDRP 17.2.0.
- dev.3 XML versija semantinė, nėra tinkamo versijos aplanko ir gamybos recepto. Numatytasis posūkis aukštyn, rūdos žymų sąrašas tuščias, leidžiami ir kiti iškasami blokai. Pasaulinės long koordinatės verčiamos tiesiai į float. Rinkinys kraunamas kiekvienam objektui. Patikra reikalauja tikro žaidimo API.
- dev.2 abi kopijos sutampa su dev.3, 10 346 742 B. Tarpinių kūrimų žurnaluose 271 KiB su 0 KiB tekstūrų. batch_render2.log naudojo NullGfxDevice. Tikrinami visi išlikę rinkiniai naujoje D3D12 sesijoje.


## Tarpinės išvados

- Patvirtintas žaidimo 1.00d identifikatorius, lokalaus įkėliklio sveikoji versija ir paketo kelias. HDRP paketo identifikatorius 01f8b51ba9fc sutampa. Ankstesniame FBX importo faile rastas 0.001 mastelis. Originalus FBX liko nepakitęs.
- „Blender“ iš patvirtinto BLEND sukūrė abi RGBA piktogramas. Vietinis Mods sąrašas neskaito savos PNG. BlockPreview raktą naudoja ir daiktas, ir blokas.
- Naujas AssetBundle 32 079 094 B. Pirmas vizualinis bandymas atmestas dėl ankstyvos HDRP patikros. Antras atmestas dėl peršvietimo. Trečias parodė modelį, tačiau raudona ir geltona per panašios. Ketvirtajame visos būsenos atskiriamos. Papildomai tikrinamas stiklas ir atskiras viršutinis LED.
- Pirmoji .NET patikra su žaidimo XMLParser, CraftingManager, LinkEntries, SpawnItem, GetCubeDropType ir šešių krypčių išsaugojimu į atmintį sėkminga. Įrašai sintetinėje lentelėje, žaidimas nepaleistas. Atskirai pašalinamas SuperHardRock iš tinkamų atramų, nes žaidimas šią uolieną priskiria Ore.

## Galutinė patikra

| Sritis | Rezultatas |
|---|---|
| Versija ir XML | 1 katalogas, Version=1, IsLocalMod=false dėl XML, IsServerOnlyMod=false. 0.3.0-dev.3 skaitiniame lauke atmesta tikro XMLParser. |
| Modelis | 13 dalių, 23 398 trikampiai, 7 HDRP/Lit medžiagos, 5 nepakitusios 2048² PBR tekstūros. |
| GPU | visual05.log. RTX 4090, D3D12, aktyvus HDRenderPipeline. Dešimt kadrų ir dvi kontrolės. Atlikta automatinė bei vizualinė patikra. |
| Ištekliai | 100 egzempliorių naudojosi tais pačiais tinklais ir medžiagomis. Patikrintas pakartotinis įkėlimas. |
| Įskiepis ir pakuotė | Kompiliavimas 0 klaidų, 0 įspėjimų. 8 failų ZIP. Prieš pakavimą ir išskleidus po 27 sėkmingas patikras. |
| Receptas | Manufacturer, 1 Copper Bar → 1 Ore Monitor. Patikrinta stoties atranka be tyrimų, daikto sukūrimas ir vieno daikto grąžinimo nuoroda. |
| Montavimas | 17 tinkamų tipų iš 404. Netinkami atvejai atmesti. Patikrintos šešios modelio kryptys ir jų įrašymas bei atkūrimas atmintyje. |
| Piktogramos | Inventoriaus PNG 64 × 64 perskaitytas žaidimo metodu. Meniu PNG pridėtas atskirai, nes modų sąraše nėra nuosavo vaizdo lauko. |
| Vientisumas | Visi 98 prieš darbą užfiksuoti failai sutampa po darbo. Abiejų leidimo katalogų kontrolinės sumos patikrintos. |

Bandymo paketas yra E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\testing\v0.3.0-dev.4\Ridas.OreMonitor-0.3.0-dev.4.zip

ZIP SHA-256 CFE8483CADAB603663F0C28C3E8D36B78D04FCF27DA1B550E2AA2C492440C513

„Unity“ žurnalo pranešimai ir tikrinimo ribos aprašyti galutinėje ataskaitoje. Ridas žaidime dar turės patikrinti registraciją, recepto matomumą, statymą ir tikrą apskaitą, pakibimą, pakartotinį įkėlimą ir nuėmimą. Žaidimas, „Steam“ ir automatinis diegimas nepaleisti. [Būsimi reikalavimai](ORE_MONITOR_FUTURE_REQUIREMENTS_LT.md) išsaugoti. III.R1 sustabdytas ties savininko bandymu.
