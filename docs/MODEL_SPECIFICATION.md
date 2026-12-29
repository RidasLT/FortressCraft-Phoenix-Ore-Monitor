# Ore Monitor · modelio specifikacija

**I etapas · 0.1.0-review.1 · 2026-12-26**  
Ridas · Prižiūri: Ridas

[Peržiūros galerija](PERZIURA.html) · [Etalono palyginimas](../assets/renders/15_Comparison.png) · [Patikros duomenys](validation.json)

## Mastelis ir ašys

Modelio plotis **980 mm**, aukštis **756 mm**, didžiausias gylis **162 mm**. Storis sudaro 16,5 % pločio. Tai preliminarus dydis. Plotis pasirinktas pagal eskizą, aukštis pagal jo pagrindinio vaizdo siluetą. Galutinis žaidimo mastelis lieka atviras.

„Blender“ vienetas yra metras. Koordinatės generatoriuje aprašytos milimetrais ir konvertuojamos kuriant viršūnes. `OreMonitor_Root` yra tuščias objektas galinės atraminės plokštumos centre, taške (0, 0, 0). X ašis nukreipta į dešinę, Z į viršų, ekranas žiūri išilgai −Y. Korpuso ribos metrais yra X nuo −0,490 iki 0,490, Y nuo −0,162 iki 0 ir Z nuo −0,378 iki 0,378. Priekinio ekrano plokštuma yra Y = −0,1325.

Sukant visą šaknį priekinė normalė gali sutapti su bet kurios iš šešių kubo sienų išorine normale. Demonstracijose grindims panaudotas −90° posūkis apie X, luboms +90°, sienai 0°. Tvirtinimas tik iliustruojamas. Žaidimo koordinačių ir pasukimo elgseną reikės patikrinti po importo. FBX eksportas nustatytas į `-Z Forward / Y Up` su `FBX_SCALE_UNITS`, GLB naudoja Y aukštyn.

## Konstrukcija

Po viena šaknimi yra 13 tiesioginių redaguojamų tinklų. Kiekvienas turi po vieną medžiagos lizdą. Susijusios smulkios detalės išlaikytos atskiromis geometrijos salomis. „Edit Mode“ režimu dalį galima pasirinkti užvedus pelę ir paspaudus `L`. Nuožulnos suformuotos tinkle. Jų parametrus taip pat galima keisti generatoriuje.

| Objektas | Trikampiai | Paskirtis |
|---|---:|---|
| `MainHousing` | 2 808 | Sluoksniuotas grafito korpusas ir sandūros |
| `RearMount` | 2 500 | Lygi atrama, įgilinta galinė plokštė ir kontaktinės zonos |
| `FrontFrame` | 2 664 | Aštuonkampis ekraną saugantis metalinis rėmas |
| `OrangeTrim` | 2 240 | Ištisinė oranžinė juosta ir kampiniai intarpai |
| `DisplaySurface` | 6 | Vienpusis aštuonkampis, skirtas dinaminiam vaizdui |
| `DisplayGlass` | 92 | 1,5 mm storio apsauginis stiklas |
| `Indicator_Left`, `Indicator_Right`, `Indicator_Top`, `Indicator_Bottom` | 4 × 184 | Kiekvieno indikatoriaus priekinis ir šoninis langeliai turi vieną bendrą to indikatoriaus medžiagą |
| `LampBezels` | 5 168 | Metaliniai lizdai, vidinės briaunos ir tarpinės |
| `Fasteners` | 1 888 | Po keturis priekinius ir galinius tvirtinimo varžtus |
| `VentilationDetails` | 5 296 | Įstrižos grotelės, šoninės angos ir indikatorių įdėklai |
| **Iš viso** | **23 398** | **12 088 pradinio tinklo viršūnės** |

Po FBX importo gauta 12 088, po GLB importo be viršūnių sujungimo 47 301 viršūnė. GLB saugo atskirus įrašus ties UV ir normalių sandūromis. Abiem atvejais trikampių kiekis toks pat. Tai vienas detalumo lygis. Galimas tolesnis mažinimas pirmiausia vertintinas grotelėse ir lempų lizduose. Realaus daugelio įrenginių našumo matavimų nėra.

## PBR ir UV

Bazinis rinkinys yra `assets/textures/`. Visi penki PNG yra 2048 × 2048. Korpusas, tvirtinimai ir rėmas naudoja vieną bendrą `OM | Armour atlas` medžiagą su septyniomis apdailos zonomis. Likusios šešios medžiagos skirtos stiklui, ekranui ir keturiems LED. Metalo, dangų, apdirbtų briaunų ir tamsių tarpinių skirtumus formuoja atlasas, geometrija ir paviršiaus savybės.

| Failas | Baitai | Turinys ir paskirtis |
|---|---:|---|
| `OM_BaseColor.png` | 3 511 485 | sRGB, bazinė spalva be ekrano turinio |
| `OM_Metallic.png` | 266 312 | Linijinis metališkumas |
| `OM_Roughness.png` | 2 656 057 | Linijinis šiurkštumas |
| `OM_NormalGL.png` | 5 453 932 | Liestinės erdvės normalės, +Y |
| `OM_HDRP_Mask.png` | 4 036 391 | Linijinis RGBA, paruoštas būsimam HDRP bandymui |

Kaukės R kanalas yra metališkumas, G yra neutralus AO (255), B yra tuščia detalių kaukė (0), A yra glotnumas (255 − šiurkštumas). Bendro atlaso UV0 apdailos zonos kartojasi. Unikalus šešėlių įkepimas į tokį išdėstymą uždėtų šešėlius ir ant kitų paviršių. Todėl atskiras AO neįkeptas. Įdubos ir sandūros sumodeliuotos geometrija. Papildomo UV1 apšvietimo žemėlapiui nėra.

Prie BLEND pridėtos keturios naudojamos tekstūros. FBX naudoja gretimą `../textures/` katalogą, todėl perkeliant jį reikia išlaikyti `assets/models/` ir `assets/textures/` tarpusavio padėtį. GLB tekstūros įterptos, jame šiurkštumas yra G, metališkumas B kanale. HDRP kaukė yra atskira ir skirta kitai kanalų tvarkai.

## Ekranas ir indikatoriai

`DisplaySurface` matmenys 720 × 440 mm, santykis 18:11. UV0 nuo (0, 0) apačioje kairėje iki (1, 1) viršuje dešinėje, keturi kampai nukirsti po 50 mm. Vidinė rėmo anga 708 × 424 mm. Svarbų tekstą laikyti atokiau nuo briaunų. Demonstracinis formatas 2880 × 1760 px. Gamybinio ekrano medžiaga `OM | Display - dynamic UV0` turi silpną emisiją ir neturi demonstracinių vaizdų. Stiklo `OM | AR cover` alfa 0,055, šiurkštumas 0,12. Išskaidytame vaizde stiklo alfa padidinta iki 0,26, kad jį būtų galima įžiūrėti.

Keturios `OM | LED …` medžiagos nepriklausomos. Gamybinė pradinė būsena žalia. „Blender“ emisijos stiprumas 5,0, o studijos pavyzdžiuose 6,5. „Cycles“ scenose LED ir ekrano emisijos šaltinių atranka išjungta, išjungtas jų matomumas išsklaidytiems ir atspindėtiems spinduliams. Peržiūros švytėjimas sukurtas „Fog Glow“ kompozitoriuje. Šviesos, kameros ir aplinkos objektai į gamybinius failus neįtraukti.

| Statinė kortelė | Rodmuo | Likutis | Greitis | Laikas |
|---|---|---:|---:|---:|
| Žalia | MINING | 248,560 · 68.1% | 320/min | 12h 57m |
| Geltona | STOPPED | 365,000 · 100.0% | 0/min | ∞ |
| Raudona | MINING | 18,250 · 5.0% | 320/min | 57 min |
| Balta | DEPLETED | 0 · 0.0% | 0/min | 0 min |

Kortelės yra `assets/review_only/Panel_*.png`. Visi skaičiai pavyzdiniai. Būsima pirmenybė yra balta, paskui raudona, tada žalia arba geltona. Jei 0 < likutis ≤ 5 %, pirmenybė tenka raudonai. Sustojus su teigiamu likučiu būsima sąsaja turės rodyti 0/min ir ∞. Reikės atskiro dinaminio atvaizdavimo ir šrifto su U+221E. Šiame etape jokio būsenų valdiklio ar skaičiavimų nėra.

## Atkūrimas

Naudota vietinė „Windows x64“ aplinka, „Blender 4.5.18 LTS“, „Python 3.14.3“, „NumPy 2.5.5“ ir „Pillow 13.0.0“. Pavyzdinėms kortelėms ir peržiūros lapams naudojami sistemos „Bahnschrift“ ir „Arial Bold“ šriftai. Į paketą šriftai ir įrankiai neįtraukti.

Projekto šaknyje paleidus `.\scripts\reproduce.ps1` nauja kopija sukuriama `archive/rebuild-<data-ir-laikas>/`. `-SkipRenders` atkuria modelius ir patikras be vaizdų, `-Cpu` leidžia renderinti procesoriumi. Galima perduoti `-Blender` ir `-Python` vykdomųjų failų kelius. Projekto vietinės Python bibliotekos yra `tools/python/`. Atskirai išskleidus paketą reikalinga aplinka su minėtomis bibliotekomis ir „Blender“.

| Scenarijus | Veiksmas |
|---|---|
| `finishes.py` | Sukuria procedūrines medžiagas, rūdos piktogramą ir keturias korteles |
| `generate_model.py` ir `export_parts.py` | Sukuria tinklus, suformuoja UV, įrašo šaltinį ir eksportuoja modelius |
| `validate.py` | Iš naujo atidaro BLEND ir importuoja abu GLB bei FBX į tuščias scenas |
| `check_maps.py` | Palygina įterptų tekstūrų pikselius, HDRP kanalus ir originalo SHA-256 |
| `render_review.py` | Iš atidaryto BLEND sukuria atskirą laikiną studiją, renderina ir neišsaugo scenos pakeitimų |
| `review.py` | Paruošia vaizdų sąrašą, galeriją, palyginimą ir suvestinę |
| `compare_rebuild.py` | Palygina duomenis su atkurta kopija, kurios katalogas perduodamas kaip argumentas |

Pakartotinis eksportas gali keisti failų maišas dėl metaduomenų ir eksportuotojo objektų identifikatorių. Vertinant atkūrimą svarbūs geometrijos, hierarchijos, medžiagų ir vaizdų patikrų duomenys.
