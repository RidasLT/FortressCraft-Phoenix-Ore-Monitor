# Ore Monitor · IV.R1 · v0.4.0-dev.2

**Ridui ir ChatGPT** · 2026-12-28 · Codex (Astra) · **READY FOR OWNER LIVE TEST**

Privatus leidimas paruoštas Rido bandymui. Žaidimo ir Steam nepaleidau, dev.2 neįdiegiau. Žaidime lieka dev.1. Naujos versijos bandymas žaidime – **NOT TESTED**.

[Bandymo ZIP](../releases/testing/v0.4.0-dev.2/Ridas.OreMonitor-0.4.0-dev.2.zip) · [Instrukcija](../releases/testing/v0.4.0-dev.2/OWNER_INSTRUCTIONS_LT.md) · [62 GPU kadrai](STAGE_4_R1_GALLERY.html) · [Priežasčių analizė](STAGE_4_R1_ROOT_CAUSE_ANALYSIS.md) · [Našumas](STAGE_4_R1_PERFORMANCE.md) · [Darbų eiga](STAGE_4_R1_PROGRESS.md)

## Sprendimas

Dev.1 žalios ir geltonos būsenų nustatymas buvo priklausomas nuo minutės netekimo istorijos. Kol jos trūko, įprasto telkinio juostos buvo juodos ir variklio kilpa nepasileisdavo. Paskutinis netekimas galėjo toliau palaikyti žalią ir teigiamą ETA net sustojus mašinai. Dabar darbo požymiai vertinami atskirai nuo statistikos ir ekrano perėjimo. Pirmiausia verta patikrinti vieną paprastą Ore Extractor su pilna talpykla ir variklio girdimumą iš 0,5–1 m.

**Savininko patvirtinta istorija.** Dev.4 FAIL LIVE – nematomas, be garso, statymas ir nuėmimas veikė. Dev.5 savininkas patvirtino matomą korpusą su savo tekstūromis, įskaitomą ekraną, sklandų blankimą ir liejimąsi, erdvinį garsą, DEMO perjungimą, visas keturias LED spalvas ir gerą vaizdą ant rūdos. Šis vaizdas išsaugotas. Dev.1 PARTIAL – matė informaciją, kintantį likutį, greitį, ETA, girdėjo PAUSED. Skundėsi tamsia pradžia, maždaug 10–15 s vėlavimais, nepastebėta geltona, negirdimu ACTIVE, per silpnomis juostomis, piktogramomis ir staigiais skaičių pasikeitimais. Kiekių tikslumas iš to nenustatomas. [Žurnalas](../logs/IVR1/owner-dev1-filtered.log) neturi kiekvienos būsenos laiko žymų ar žaidimo mikso. Tikslaus konkretaus vėlavimo ir negirdimumo paaiškinimas **PARTIAL**.

## Ką daro dev.2

1. **Pradžia.** Kuriant modelį jau paruoštas SCANNING. Nuo pirmo kadro visos keturios juostos baltos, 1 s įjungtos ir 1 s išjungtos pagal tą patį laikrodį. Rodoma žinoma rūda arba UNKNOWN. Likutis ir BASE „--- ---“, procentai „---%“, juosta tuščia, greitis ir laikas „---“. Patikrinti laukai atsiveria nepriklausomai. Papildomo laukimo nėra. Daliai telkinių pirmoji balta fazė baigsis iki pirmo užgesimo.
2. **Darbas ir sustojimas.** Į telkinio pirmines koordinates taikančių vietinių Ore Extractor darbo laikmačių mažėjimas arba patvirtintas netekimas rodo darbą. Jei vienas kasėjas užstrigęs, kito progresas išsaugo ACTIVE. Aiškus paskutinio sustojimas nutraukia kilpą, pašalina teigiamą greitį, įjungia PAUSED, 0, ∞ ir perspėjimo tvarkaraštį. Iki 5 % imtinai pirmenybė tenka LOW RESOURCE. Dar kartą pradėjus kasti renkama nauja istorija. Patikimo viešo universalaus įvykio nerasta, taikoma apklausa. Be ryšio su įprastu kasėju remiamasi netekimais ir dviem nepakitusiais intervalais, mažiausiai 2 s.
3. **Išsekimas.** Du sėkmingi nuliniai patikrinimai su bent 0,25 s tarpu po galiojančios BASE. DEPLETED iš karto rodo 0, seną BASE, 0.00 %, tuščią juostą, 0 ir „0 min“. Balta šviesa pastovi. Vien atramos pašalinimas, trūkstamas segmentas, pirmas nežinomas nulis ar mašinos eVeinDepleted šios būsenos nesukelia.
4. **Matavimas.** LOSS / MIN yra stebimų mValue vienetų sumažėjimas per žaidimo minutę, apimantis rankinį kasimą. Jis gali skirtis nuo pagamintų daiktų kiekio. Imamas maždaug 60 s slenkantis langas. Ankstyvas įvertis galimas po bent dviejų sumažėjimų ir bent 5 s nuo pirmojo, atmetant neaiškų laiką iki pirmo sumažėjimo. Esant mažai istorijos rodomi brūkšneliai. ETA lygi likučio ir teigiamo greičio santykiui, apvalintam aukštyn iki minutės. Nėra nepriklausomo atgalinio skaičiavimo.
5. **Tikslumas.** 2 691 097 iš 2 691 716 rodoma 99.98 %. Įprastai du ženklai, kai reikia saugoti ribą – >99.99 %, <0.01 % arba >100.00 %. Be vardiklio rodoma „---%“. Aliarmui lyginama tikroji dalis. Virš BASE esantis kiekis neužmaskuojamas pilna juosta.
6. **Atstumas.** Atstumas iki kameros lemia bendrą apklausą. Iki 10 m įskaitytinai 1 s, virš 10 iki 20 m įskaitytinai 2 s, virš 20 iki 40 m neįskaitytinai 5 s. Jei artimiausias stebėtojas bent už 40 m, aktyvių apėjimų ir ekrano perėjimų nėra. Lieka ryšys, BASE ir paskutinė LED būsena. Jei ji buvo SCANNING, lieka tik baltos fazės perjungimas. Po 2 s atlaisvinama nebenaudojama rodmenų tekstūra. Grįžtant patikra užsakoma iškart, istorija per miegą neskaičiuojama. Pakartotines užklausas ties riba riboja 0,25 s. Vienas telkinys turi vieną apklausą ir bendrą ekraną. Arčiau esantis prietaisas gali atnaujinti ir tolimesnį.
7. **Skaičių perėjimai.** Pagal papildomą Rido pavedimą pakeistiems laukams ir juostai taikoma 150 ms. Įprastu atveju senas tekstas pritemsta, 75 ms taške visą eilutę pakeičia nauja, ši paryškėja. Vienu metu matomas vienas skaičius, niekada jo tarpinė reikšmė. Juostos kraštas slenka pagal glotnią kreivę. Keičiantis būsenai nauji duomenys matomi jau nuo pirmo kadro, tik paryškėja. Patvirtintas nulis iškart ištuština juostą. Būsena, LED ir garsas nelaukia šio efekto. Nekintančios suformatuotos reikšmės nejuda. Bendras GPU perėjimas skaičiuojamas kartą per ekraną per kadrą. Tai vienintelė papildomai patvirtinta išimtis statiniams rodmenims.
8. **Garsas.** Išlaikytas dev.5 garso rinkinys su jau atlikta +20,1 dB išvestinės ACTIVE kopijos korekcija. Papildomai nestiprinta. SCANNING ir ACTIVE dalijasi tuo pačiu varikliu 8 % iki 5 m. Patikrinama, ar rezervuota kilpa tikrai groja. „Unity“ išėjime pradžia 0,00 s, perjungiant tęsiamas tas pats mėginys, 34 s be tarpo. Iš 1 m ACTIVE −47,5 dBFS, PAUSED −36,7 dBFS. Variklį gali užgožti žaidimas. Trijų signalų intervalai 30, 15 ir 5 s, garsumas 20, 25 ir 30 %, riba 20 m. Išbandytas nutraukimas, slopinimas, išjungimas ir grįžimas. Perpildytoje scenoje prioritetą turi arčiausi 3 varikliai ir 4 signalai.
9. **LED ir piktogramos.** Žalia ir geltona emisija sustiprintos, raudonos ir baltos spalvos išsaugotos. GPU juostų centrai RGB 131/218/73, 227/196/61, 230/39/27 ir 225/227/229. SCANNING fazės 0, 1 ir 2 s davė baltą, juodą ir baltą visose keturiose juostose. Visi 11 kubų jau buvo dev.1. Pataisytas skaidrių kampų jungimas su pagrindu. [Atskiras palyginimas](../logs/IVR1/measure-zip.log) kiekvienai ekrano sričiai iš 11 PNG atrinko teisingą vaizdą, koreliacijos 0,935–0,957. [ID ir pavadinimai](STAGE_4_ORE_ICON_MAPPING.md) apima ir šešis tipus be savos piktogramos.
10. **Išvaizda ir tvirtinimas.** Modelis, grafito ir oranžinės tekstūros, stiklas, inventoriaus piktograma, tvirtinimas ir pagrindinis HDRP rinkinys iš dev.5. GRD abiem režimais matomi 989 853 pakitę pikseliai. 24 padėtys ir 48 stebėjimo kryptys viršui bei apačiai, didžiausias tarpas 0,000 mm. 10, 20, 30 ir 40 m skaisčiai 100, 65,7, 14,9 ir 0 %. Didžiausias pokytis per 25 cm buvo 1,48 %. Grįžus vaizdas atsistatė.

## Įrodymai ir ribos

| Galutinio išskleisto ZIP bandymas | Rezultatas | Ką patikrina |
|---|---|---|
| [Kompiliavimas](../logs/IVR1/compile.log) | PASS | 0 klaidų, 0 įspėjimų. Pakartotinai gauta identiška DLL |
| [Simuliacija](../logs/IVR1/core-zip.log) | PASS 105/105 | Sumos, daliniai segmentai, tikslumas, miegas, 1–100 prietaisų, istorija |
| [Žaidimo klasės izoliuotame procese](../logs/IVR1/native-zip.log) | PASS 70/70 | Tikri tipai, XML, registras su valdomais laukais, dvi Segment struktūros, dev.5 v1 ir dev.1 v2 serializacija |
| [Unity ekranas](../logs/IVR1/field-zip.log) ir [garsas](../logs/IVR1/audio-zip.log) | PASS 29/29 ir 26/26 | Faktinis GPU ir AudioRenderer, sintetiniai rodmenys |
| [Tvirtinimas](../logs/IVR1/mount-zip.log) ir [blankimas](../logs/IVR1/fade-zip.log) | PASS 4/4 ir 7/7 | 3D orientacija, prisilietimas, atstumas, stabilumas |
| [Valymas](../logs/IVR1/leak-zip.log) ir [apkrova](../logs/IVR1/perf-zip.log) | PASS 7/7 ir 6/6 | 4 000 modelių ciklas, du piešimo režimai, 4K, balsų valdymas |
| Ilgalaikė atmintis | PARTIAL | Po LAB COMPLETE yra JobTempAlloc ir buferių įspėjimų. Objektų surašymas papildomų monitoriaus objektų nerado |
| Tikras dev.2 pasaulis | NOT TESTED | Tikri kiekiai, laikas, garsas, išėmimas į inventorių, išsaugojimas ir atkūrimas laukia savininko |

Iš viso 254 patikros. Kandidato ir papildomo VRAM bandymo antrą kartą neskaičiuoju. Mažiems telkiniams visa suma gauta per 1–6 modeliuojamus kadrus. 40 000 blokų per 1,32 s modelio laiko. Apribojus bandymo našumą iki 64 žingsnių per kadrą, tyrimas truko 20,85 s ir nepateikė išgalvotos sumos. Iš 5, 15 ir 30 m iš anksto suplanuotas sustojimo signalas aptiktas po 0,9, 1,9 ir 4,9 s. Tikras segmentų laukimas, kasėjų registras, žaidimo sparta ir ekranų eilė šį laiką gali pailginti.

100 ekranų su GRD prie pastovaus 4K kadro pridėjo 0,53 ms, ankstesnis dev.1 matavimas 0,56 ms. 100 kas sekundę kintančių ekranų atnaujinimas pagrindinėje gijoje vidutiniškai 3,456 ms/kadrui, visas sinchronizuotas kadras su piešimu 8,785 ms mediana. 50 atitinkamai 1,926 ir 6,938 ms. Tai laboratorijos reikšmės. 100 bendrų stebėtojų vietoje 492 000 skaitymų atliko 4 920 per modeliuojamą minutę, miegant 0. [Visa metodika ir atminties ribos](STAGE_4_R1_PERFORMANCE.md).

**Kas tebėra ribota.** Vietinis Survival šeimininkas. Vienos rūšies šešiomis sienomis susiję blokai sudaro telkinį. BASE yra pirmas visas patikimai stebėtas kiekis, kuris jau galėjo būti sumažėjęs. Užšaldytas pirminis žemėlapis išlaiko perskirtas dalis. Gretimas naujas telkinys, užimtas segmentas, didelis pakeitimas ar prarasta atrama dar iki pirmo patvirtinimo gali nutraukti stebėjimą arba istoriją. Apėjimas nėra vienalaikė pasaulio kopija. Nepalaikomų ar retai kertančių mašinų pauzės sprendžiamos pagal matomus netekimus. Nuolat neužbaigtas registras ar nepilni segmentai gali palikti neapibrėžtą būseną.

Vienai gyslai iki 65 536 langelių, aktyvių stebėjimo vietų iki 128, iš viso 262 144 nariai, įrašomai ryšio struktūrai iki 4 096 B. Netilpus ar perkrautame segmento įrašymo buferyje lieka paskutinė informacija be patikimai atkuriamo žemėlapio. Pakartotinai padėtas daiktas ankstesnio telkinio duomenų nesineša. Įrašų versija išlieka 2. Inventoriaus grąžinimą pagrindžia žaidimo XML ir vietinė mechanika, o visas realaus inventoriaus ciklas nebuvo paleistas.

## Paketas ir apimtis

- Prašytas ZIP – E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\testing\v0.4.0-dev.2\Ridas.OreMonitor-0.4.0-dev.2.zip
- Standartinis identiškas ZIP – E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\v0.4.0-dev.2\Ridas.OreMonitor-0.4.0-dev.2.zip
- 15 717 956 B, SHA-256 105B8C129E525EDBA214B2EACB3B2C3D65ED6B7E149DF34233FB82CCF1E90B32
- DLL SHA-256 F97EA006D235C15290A4E50F2C144F0AC844F7E1325869EF2D42E738C3F701C5
- [SHA256SUMS](../releases/testing/v0.4.0-dev.2/SHA256SUMS.txt) · [pakeitimai](../releases/testing/v0.4.0-dev.2/CHANGELOG.md) · [22 failų sąrašas](../logs/IVR1/unpacked.sha256) · [patikros rezultatas](../logs/IVR1/verify.log)
- Grįžimui išsaugotas dev.1 ZIP B26E865671BB13F4106DC5CC6229835055CC174C76ECBBC24215E2AF36101FD6 ir dev.5 ZIP 10686D19CD18B8FAAF4B08B5A9C157EDEA5AC39F5ED80E8BC1D0919311B5C065.

Ridas · Ore Monitor · Ridas.OreMonitor · plugin_Ridas.OreMonitor.dll. Viduje vienas Ridas.OreMonitor/1 medis, 22 failai. Nuo dev.1 skiriasi mod.config, DLL, papildyti teksto ženklai Marks.bin ir naujas 17 978 B perėjimo rinkinys oremonitor_fade. Testų, redaktoriaus failų ir DEMO valdymo nėra. Abi kopijos vienodos. Ankstesnės versijos, originalai, žaidimo failai ir pasauliai palikti nepakeisti. Viešai neplatinta.

Gamyba liko Manufacturing Plant už 1 Copper Bar, maitinimo jungties ir tyrimo reikalavimo nėra. Galutinis receptas ir Lithium Ore atrakinimas lieka VII etapui. [V etapo projekte](design/STAGE_5_APPROVED_VISUAL_DESIGN.md) išsaugoti visi 21.1–21.10 punktai ir vėlesnis Rido patikslinimas. D3, G1, laikrodžio, telemetrijos, dekoratyvinio paleidimo, papildomų LED pulsų, Rectangle Area Light, GI ar RTX darbai nepradėti.

## Tiksli instrukcija iš leidimo


# Rido bandymas · Ore Monitor v0.4.0-dev.2

Tik vietiniam „FortressCraft Phoenix“ 1.00d Survival pasauliui. Šis leidimas žaidime dar nebandytas. Garso licencija nepatvirtinta, todėl paketo neviešink.

## Diegimas ir grįžimas

1. Uždaryk žaidimą. Bandyk naujame pasaulyje arba atskiroje bandomojo dev.1 pasaulio kopijoje. Prieš bandymą išsaugok nepakeistą kopiją už žaidimo aplankų ribų. Pagrindinio pasaulio neatidaryk.
2. Iš %LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods iškelk visą Ridas.OreMonitor aplanką už Mods ribų. Pasilik jį grįžimui. Versijų nesuliek.
3. Išskleisk Ridas.OreMonitor-0.4.0-dev.2.zip. Į Mods įkelk jame esantį Ridas.OreMonitor aplanką. Patikrink kelią Mods\Ridas.OreMonitor\1\mod.config. Šalia turi būti plugin_Ridas.OreMonitor.dll, o po OreMonitor – oremonitor_assets, oremonitor_fade ir Ores su 11 PNG.
4. Paleisk žaidimą. „Mod Management“ ieškok „Ore Monitor“, versijos numerio 1 ir aprašo su 0.4.0-dev.2. Įjunk šiam bandymo pasauliui. Pasitikėjimą suteik tik patikrinęs, kad tai tavo vietinis paketas. Pirmiausia bandyk be kitų grafikos modų, paskui su įprastu deriniu.
5. Grįždamas uždaryk žaidimą, iškelk dev.2 aplanką, grąžink pasiliktą dev.1 arba išskleisk releases\testing\v0.4.0-dev.1\Ridas.OreMonitor-0.4.0-dev.1.zip. Atkurk prieš bandymą darytą pasaulio kopiją. Pasaulio su modo blokais neatidaryk pašalinęs modą.

## Svarbiausias bandymas

1. Manufacturing Plant iš 1 Copper Bar pagamink 1 Ore Monitor. Greitosios juostos daiktą su Build statyk ant vario arba alavo. Paprastas akmuo ir Super Hard Rock turi būti atmesti. E būsenų neperjungia.
2. Filmuok iš 1–2 m su žaidimo garsu. Užfiksuok laiką nuo pastatymo iki pirmos baltos šviesos, SCANNING, sumos ir veikimo būsenos. Pradžioje keturios baltos juostos šviečia 1 s ir gęsta 1 s kartu. Jei duomenys patikimi anksčiau, gali nespėti pamatyti pirmo užgesimo. Nežinomi kiekiai žymimi „--- ---“, procentai „---%“, greitis ir laikas „---“. Prieš patvirtinimą juosta tuščia. Ilgesnį kaip 15 s laukimą pažymėk su telkinio dydžiu ir vieta.
3. Virš 5 % likučio išbandyk veikiantį paprastą Ore Extractor. Turi pasirodyti žalia ACTIVE. Pirmiausia klausyk iš 0,5–1 m. Tylus variklis turi veikti nuo SCANNING ir tęstis be naujo starto. Skaitiniam greičiui reikia kelių nuostolių arba maždaug minutės istorijos. Užrašyk BASE ir likutį, palygink su vietiniu analizatoriumi tame pačiame telkinyje. Po 60 s palygink likučių skirtumą su LOSS / MIN. Rankinis kasimas irgi mažina likutį.
4. Leisk prisipildyti paskutinio kasėjo talpyklai. Matuok nuo paties kasėjo sustojimo. Iš 5 m tikslas apie 1–2 s iki geltonos PAUSED, 0, ∞ ir variklio nutildymo. Pakartok atjungęs energiją. Atlaisvink išėjimą ir grąžink energiją. Tikro darbo pradžia turi grąžinti ACTIVE, o greitis ir ETA gali trumpam likti nežinomi. Kai du kasėjai dirba vienoje gysloje, sustabdžius vieną, kitas turi išlaikyti ACTIVE.
5. Stebėk pasikeitusius skaičius ir juostą iš arti. Per maždaug 150 ms tekstas švelniai pritemsta ir paryškėja. Neturi susidėti du užrašai, atsirasti išgalvotų skaičių ar pulsuoti nepakitusi BASE. Skubios būsenos ir signalai neturi laukti perėjimo pabaigos. Po suvartojimo neturi likti tikslaus 100,00 %. Ekrane naudojamas dešimtainis taškas.
6. Ties 5 % ir žemiau, kol likutis teigiamas, turi likti raudona LOW RESOURCE net kasėjui sustojus. Tada tikrink 0 ir ∞. Po dviejų pilnų nulinių patikrų lauk baltos nuolatinės DEPLETED, kiekio 0, ankstesnės BASE, 0.00 %, tuščios juostos, greičio 0 ir „0 min“. Vienas likęs vienetas dar nėra nulis.

## Atstumas, garsas ir tęstinumas

- Pastatyk du monitorius vienoje gysloje ir vieną kitoje. Palygink rodmenis. Vieno bendro telkinio duomenys gali atsinaujinti pagal artimiausią prietaisą. Vieno prietaiso dažnį tikrink atskirai 5, 15 ir 30 m atstumu, tikėkis maždaug 1, 2 ir 5 s. Vaizdas iki 10 m aiškus, paskui sklandžiai blanksta ir liejasi. Ties 40–45 m ekranas tamsus, LED gali rodyti paskutinę būseną. Palik kasėją dirbti. Kelis kartus kirsk 40 m ribą, grįžk arti ir patikrink BASE, atnaujintą likutį ir šuolio nebuvimą.
- Patikrink 11 kubų pagal galeriją. Crystal Deposit rodo Diamond. Šeši tipai be savo paveikslų rodo klaustuką. Palygink „GPU Resident Drawer“ įjungtą ir išjungtą, paskui atkurk turėtą parinktį.
- SCANNING ir ACTIVE veikia nuolat 8 % iki 5 m. PAUSED skamba 20 % kas 30 s, LOW RESOURCE 25 % kas 15 s, DEPLETED 30 % kas 5 s. Šių trijų riba 20 m. Patikrink arti, ties riba ir už jos. Pasižymėk Master Volume, galimus filtrus ir girdimumą šalia kasėjo. Nuėmus prietaisą garsas turi dingti.
- Išbandyk visas šešias puses ir pasukimą su R. Iškask atramą po BASE patvirtinimo. Monitorius turi likti ir stebėti pradinės gyslos dalis. Nuimk kasimo veiksmu, patikrink, ar grįžo vienas daiktas. Perkėlus į kitą gyslą ankstesnė BASE neturi persikelti.
- Užrašyk vietą, kryptį ir BASE. Nueik daugiau nei 300 m, grįžk, išsaugok ir įkelk bandomąjį pasaulį. Patikrink ir dev.1 prietaisą kopijoje. Dev.5 prietaisui reikia išlikusios atramos pirmai BASE. STALE, CHANGED, SCAN LIMIT ir UNAVAILABLE reiškia nepatikimą stebėjimą. LAST yra istorinis kiekis. Jis neturi sukelti pavojaus signalo.
- Jei dingsta modelis, daiktai ar rodomas klaidingas nulis, sustabdyk bandymą. Prieš kitą paleidimą išsaugok %USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log. Palyginimui pridėk [OreMonitor] eilutes, vaizdo įrašą arba nuotraukas, atstumą, rūdą, kasėjų skaičių, jų būsenas ir laikus. Neatliktus punktus žymėk NOT TESTED.
