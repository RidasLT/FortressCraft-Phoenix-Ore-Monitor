# „FortressCraft Phoenix“ · Ore Monitor · IV etapas

**Ridui ir ChatGPT · 2026-12-27 · Ridas.OreMonitor 0.4.0-dev.1**

## READY FOR OWNER LIVE TEST

Parengtas vietinio Survival bandymo paketas. Naujo leidimo bandymas pačiame žaidime – **NOT TESTED**. Ekrane skaičiuojamas susietoje gysloje likęs kiekis ir jo sumažėjimas per minutę. Gamybai į sandėlį įtakos turi papildomi žaidimo koeficientai. Svarbiausia bandant įsitikinti, kad pirmas visas matavimas, realus kasimas ir sugrįžimas iš užkrautos srities ribų duoda teisingus rezultatus.

[ZIP](../releases/testing/v0.4.0-dev.1/Ridas.OreMonitor-0.4.0-dev.1.zip) · [Instrukcija](../releases/testing/v0.4.0-dev.1/OWNER_INSTRUCTIONS_LT.md) · [49 GPU kadrai](STAGE_4_GALLERY.html) · [Eiga](STAGE_4_PROGRESS.md)

| Patikros lygis | Rezultatas | Ką tai patvirtina |
|---|---|---|
| [Kompiliavimas](../logs/IV/compile.log) | PASS | netstandard2.1 Release, 0 klaidų, 0 įspėjimų. Pakartotinai atskiroje vietoje sukurta DLL baitas į baitą atitinka ZIP |
| [Dev.5 kontrolė](../logs/IV/baseline.log) | PASS 44/44 | Ankstesnio paketo vietinės sutartys prieš keitimus |
| [Įdiegtos žaidimo bibliotekos](../logs/IV/native-zip.log) | PASS 57/57 | Įkėliklis, XML, receptas, daikto grąžinimo taisyklė, 17 taikinių, 11 piktogramų, 24 orientacijos, v1→v2, du segmentai |
| [Vienetinės ir modeliuotos patikros](../logs/IV/core-zip.log) | PASS 55/55 | Telkiniai, atsargos, imtys, būsenos, įrašai, bendras darbas ir ribos |
| [GPU ir ekranas](../logs/IV/field-zip.log) | PASS 17/17 | 13 rodmenų atvejų ir du GRD režimai |
| [Tvirtinimas](../logs/IV/mount-zip.log) ir [atstumas](../logs/IV/fade-zip.log) | PASS 4/4 ir 7/7 | 6 pusės po 4 padėtis, grįžimas, 185 atstumai |
| [Garsas](../logs/IV/audio-zip.log) | PASS 21/21 | Laboratorijos garso išvestis, slopimas, kartojimas, tyla ir išvalymas |
| [Gyvavimo ciklai](../logs/IV/leak-zip.log) ir [našumas](../logs/IV/perf-zip.log) | PASS 7/7 ir 6/6 | 4 000 vaizdų sukūrimo ir pašalinimo ciklų, iki 100 vienu metu, 4K |
| Tiksli pokyčio priežastis | PARTIAL | Patikimas kiekio skirtumas. Mašinos, žaidėjo ir identiško tiesioginio duomenų pakeitimo visais atvejais atskirti nepavyksta |
| Naujas leidimas realiame pasaulyje | NOT TESTED | Nebuvo paleistas nei žaidimas, nei Steam. Į Mods niekas neįdiegta |

## Ką Ridas patvirtino žaidime

**v0.3.0-dev.4 – FAIL LIVE.** Pastatytas prietaisas nematomas, garso nesigirdėjo. Statymas ir nuėmimas veikė.

**v0.3.0-dev.5 – veikiantis etalonas.** Ridas matė ant rūdos tinkamai atrodantį prietaisą, teisingas savo tekstūras, aiškiai įskaitomą ekraną, tolygų liejimąsi ir blankimą pagal atstumą. Erdvinis garsas girdimas ir slopsta tolstant. Rankinis DEMO veikė, LED teisingai perėjo visas keturias spalvas. Savininką tenkina išvaizda ir atstumo efektai. Tai atnaujina ankstesnės III.R2 ataskaitos žinias po jos paskelbimo.

Nėra Rido patvirtinimo visoms šešioms pusėms, tiksliam grąžintų vienetų skaičiui, iškastai atramai, segmentų ir įrašų ciklams, kiekvieno klipo garsumui ar suderinamumui su grafikos modais. Šių rezultatų nepriskiriu nei dev.5, nei IV etapui.

## Žaidimo duomenys ir skaičiavimas

Patikrinta Windows 11 Pro, i9-10900K, 63,9 GiB RAM, RTX 4090 24 GB, 3840 × 2160. Phoenix 1.00d, Unity 6000.2.7f2, HDRP 17.2.0, žaidimo žurnale D3D12 FL12.1. Laboratorija naudojo projekto OreMonitorLab.exe per D3D12. Pirmą kartą GPU atminties buvo mažai. Ji atsilaisvino savarankiškai. Kitų programų nestabdžiau.

Pirminiai duomenys yra X:\Steam\steamapps\common\FortressCraft  Phoenix\FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll ir Default\Data\TerrainData.xml. [Metodai, laukai ir išklotinės eilutės](STAGE_4_NATIVE_ORE_RESEARCH.md) · [Duomenų architektūra ir ribos](STAGE_4_DATA_ARCHITECTURE.md).

- OreGenerator, CrystalOreGenerator ir BioMassOreGenerator nustato vietines reikšmes. DiskSerialiser saugo tipą, kryptį ir mValue. Patikimo visos gyslos identifikatoriaus ir pradinės sumos nerasta. WaypointMachine.SearchNeighbour sumuoja Segment.GetCubeData(...).mValue atskirai nuo tūrio. OreExtractor mažina šią reikšmę ir gali palikti 1 iki galutinio išvalymo. Jo MonitorOreRemoved apima tik to kasėjo darbą. BaseOreMonitor yra analizatorių suvestinė. SurvivalDigScript ir MBOreExtractorDrill turi atskirus kelius.
- Nuo atramos einama tik per šešias bendras sienas, tuo pačiu CubeType. Pradžioje reikia viso perimetro ir pakartotinio narių patvirtinimo. Ryšį išlaiko koordinatės, priklausymo medis ir bendra bazė. Kiekvienas narys sumuojamas vieną kartą į long. Iškasus jungtį lieka abiejų dalių suma. Nauja jungtis už patvirtintų ribų stabdo patvirtinimą. Tiesiogiai besiliečiančių vienodų natūralių generacijų vietinis žaidimo algoritmas neatskiria.
- A varianto nepatvirtino išsaugoti duomenys. C varianto PeakOre gali reikšti vėlesnį stebėtą maksimumą. **B variantas laikinas, laukia Rido vertinimo. BASE yra pirmas patvirtintas visas kiekis**, įskaitant jau pradėtą kasti telkinį. Procentai = 100 × likutis / BASE. Padidėjimas išsaugomas su tuo pačiu vardikliu. Daugiau kaip 100 % rodoma skaičiais be klaidingos užpildytos juostos.
- Neaptikta universalaus priežastį turinčio įvykio prieinamame modo API. Apklausos tikslas apie 1 s. LOSS / MIN = (ankstesnis kiekis − dabartinis kiekis) × 60 / praėjusios sekundės, slenkantis bent 60 s langas. Vienu metu kasančių mašinų ir rankinio kasimo poveikis įtraukiamas vieną kartą. Kūrybinis režimas, nepilni duomenys, augimas ir atpažinti masiniai pakeitimai neįskaitomi kaip gavyba. Greito tikro kasimo atveju konservatyvus filtras irgi gali pradėti naują langą. Smulkus administracinis sumažinimas gali būti neatskiriamas nuo kasimo. Administracinių pakeitimų per bandymą nedaryk.
- Laikas yra likutis padalytas iš teigiamo greičio, apvalinama aukštyn iki minutės. Patvirtintas sustojimas su likučiu duoda ∞. Trūkstant duomenų rodoma --. Du patvirtinti nuliai duoda kiekį, procentą, laiką ir greitį 0. Visiškai nulinė pirmoji imtis be buvusio teigiamo telkinio išsekimo neįrodo.

| Prioritetas | Sąlyga | Šviesa ir garsas |
|---|---|---|
| DEPLETED | Po patvirtinto teigiamo kiekio du pilni nuliai | Balta, 30 %, kas 5 s, 20 m |
| LOW RESOURCE | Likutis teigiamas ir ne daugiau kaip 5 % | Raudona, 25 %, kas 15 s, 20 m. Greitis ir ETA išlieka tikri |
| ACTIVE | Patikimas teigiamas kiekio netekimas | Žalia, 8 %, kilpa, 5 m |
| PAUSED | Patikimas visas langas be netekimo | Geltona, 20 %, kas 30 s, 20 m |
| Atskiras duomenų patikimumas | SCANNING, MEASURING, STALE, CHANGED, SCAN LIMIT ar UNAVAILABLE | Prigesintos juostos, tyla. LAST žymi paskutinę patvirtintą sumą. Patikimai žemas likutis turi pirmenybę net renkant greičio istoriją |

## Rūdos, vaizdas ir garsas

[Visa 17 tipų lentelė, variantai ir originalų patikra](STAGE_4_ORE_ICON_MAPPING.md). Piktogramos siejamos su 84 Iron, 85 Lithium, 86 Gold, 87 Coal, 88 Copper, 89 Tin, 90 Chromium, 91 Molybdenum, 150 Nickel, 151 Titanium ir 152 Diamond. Pastarasis vietiniame XML vadinamas Crystal Deposit ir turi Diamond Ore piktogramą. 93, 94, 153, 170, 171 ir 610 turi tikrą pavadinimą ir neutralų klaustuką. 92 SuperHardRock ir išvesties 1300–1306 netinka tvirtinti. Visi 11 .webp iš tiesų yra 1024 × 1024 RGBA PNG. [Matavimai](../logs/IV/icons.csv) patvirtina ir nežymias alfa šiukšles. Išvesties failai parengti atskirai, spalvos sRGB. 204 taškų ikonai pasirinkti 256 px PNG. Dekoduotos vienuolikos piktogramų atminties palyginimas 2,75 MiB ir 11 MiB.

### Tikri GPU kadrai su bandymo duomenimis

| Aktyvus vario telkinys | Pasiekta 5 % riba |
|---|---|
| ![Aktyvus](../assets/renders/unity/v0.4.0-dev.1/field_ore00.png) | ![Kritinė riba](../assets/renders/unity/v0.4.0-dev.1/field_ore10.png) |
| ![Nepilni duomenys](../assets/renders/unity/v0.4.0-dev.1/field_ore12.png) | ![Šešios pusės](../assets/renders/unity/v0.4.0-dev.1/mount_six_a.png) |
| Nutrūkus stebėjimui matomas LAST | Ant dirbtinio rūdos bloko |

Dev.5 rinkinys, medžiagos, tekstūros, stiklas, LODGroup, keturios juostos ir HDRP variantai neperkurti. Rinkinyje tebėra senų skydelių išteklių ir patvirtinta inventoriaus iliustracija. Normalus ekrano kelias jų duomenų nerodo. E valdiklio kode nebėra. Abiem GRD režimais išmatuota po 989 905 matomo prietaiso taškus. [Kadrų kilmė ir sumos](../logs/IV/evidence.json), [taškų analizė](../logs/IV/visual-zip.log). 13 iš arti darytų bandymų tikrintos keturios juostos ir penkios teksto sritys. Mažiausias šviesio 98 ir 25 procentilių kontrasto santykis iš pažymėtų sričių 9,79. Trūkstamų reikšmių brūkšneliams matuota jų užimama sritis, nes pilno laiko stačiakampyje jie užima mažiau kaip 2 %. Tai nėra visų žaidimo apšvietimų įskaitomumo garantija.

**Regresija ir pataisa.** Pirmas dinaminis ekranas viršijo ankstesnę 1,5 % per 25 cm ribą (FAIL, 2,59 %). Vien matmenų keitimas nepadėjo. Pasirinkau tiesinės šviesos mip grandinę RGB111110Float, 1152 × 704, blankimo laipsnį sumažinau iš 1,5 į 1,4. Liejimo plotis 0,1 m, ribos 10–40 m ir pats šešėliuoklis išliko. [Bandytos kreivės](../logs/IV/fade-sweep.log). Galutinis žingsnis 1,48 % (PASS). Ties 10, 20, 30 ir 40 m santykinis ryškumas 100 %, 65,7 %, 14,9 % ir 0 %. Dev.5 ataskaitoje ties 20 ir 30 m buvo 64 % ir 13 %. Ties 40 m ekrano skirtumas nuo išjungto nulio. LED pokytis 0 %.

Dev.5 mono garso kopijos, įskaitant ACTIVE +20,1 dB, nepakitusios. Septyni erdviniai balsai, iki trijų kilpų ir keturių signalų. Signalai laboratorijoje pakartoti kas 30, 15 ir 5 s, kilpa tikrinta 34 s. Ties 5 arba 20 m pasiekta tyla. Bendras garsumas per pusę davė 0,500 santykį, ties nuliu tyla. Žaidimo kode naudojamas PauseAudioRouting.RouteSource, faktinis žaidimo maišytuvas, atskirų klipų girdimumas žaidėjo vietoje lieka Rido bandymui.

## Gyvavimo ciklas ir apribojimai

Native SegmentEntity koordinatės ir flags išlieka. V1 veidas perskaitomas, senam įrenginiui su atrama bazė nustatoma dabar. Jei atramos nebėra ir narystė nežinoma, įrenginys lieka vietoje be pramanyto ryšio. V2 įrašo tipą, narystės medį, bazę ir paskutinę sumą. Po įkėlimo vyksta pakartotinis tyrimas, greičio istorija pradedama iš naujo. Įrašymo testas su dviem vietiniais Segment, WorldFrustrum ir BuildOrderQueue objektais bei dirbtiniais duomenimis parodė 5800 → 5775, o pašalinus atramą ir įkėlus liko 2675 su ta pačia 5800 baze. Fizinis inventoriaus paėmimas ir pasaulio disko ciklas liko žaidimo bandymui.

Ribos yra 65 536 blokai gysloje, 128 telkiniai ir 262 144 patvirtinti blokai bendrai. Apkrova iki 1 024 žingsnių, laiko tikslas 0,85 ms tarp žingsnių. Ilgesniems apėjimams rodmuo vėluoja. Atskirų gijų darbo negalima sustabdyti atominei viso pasaulio imčiai, todėl naujausias pokytis gali matytis kitame cikle. Neužkrauti segmentai nesukuriami. Jei narystė net suglaudinta netelpa į 4096 B arba rašant segmento buferis jau pasiekė 512 KiB, išlaikomi paskutiniai skaičiai ir nežinomo ryšio žyma. Po tokio įkėlimo reikia pastatyti iš naujo. Neatitinkančios ar vėliau sujungtos gyslos sąmoningai nesumuojamos.

## Našumo matavimai

4K kadrą „Unity“ grotuve sudaro pagrindinės gijos ir GPU darbas su sinchronizuotu pikselio nuskaitymu. Lentelėje pateiktas skirtumas tarp tos pačios sienos su monitoriais ir be jų. 8 kaitaliojamų bandymų vidurinių reikšmių vertinimas, kontrolė −0,09 ms su GRD ir +0,02 ms be jo. Mažus skirtumus vertinti atsargiai. Atskirai matuotas pagrindinės gijos darbas keičiant kiekvieno ekrano rodmenį kartą per 60 kadrų per 120 kadrų seką. Šių dviejų matavimų nereikėtų laikyti viso žaidimo laiku.

| Įrenginiai | GRD įj. pridėta / visas kadras, ms | GRD išj. pridėta / visas, ms | Atnaujinimų vid. / p95, ms kadrui | Atskirų ekranų atmintis, MiB |
|---:|---:|---:|---:|---:|
|1|0,12 / 4,06|0,17 / 4,49|0,036 / 0,000|4,12|
|10|0,21 / 4,26|0,19 / 4,45|0,482 / 2,320|41,25|
|50|0,39 / 4,31|0,63 / 4,72|1,619 / 2,185|206,25|
|100|0,56 / 4,49|0,83 / 5,12|3,044 / 3,773|412,50|

100 skirtingų nuolat kintančių telkinių bandyme atnaujinimų pikas 6,477 ms. Vienas pakeitimas atskirame teste vidutiniškai užėmė 1,820 ms įskaitant įkėlimo pateikimą. Vieną telkinį matantys prietaisai dalijasi ekranu, nepakitę rodmenys neperpiešiami. Pradedant sesiją rinkinio įkėlimas 59 ms, pirmo modelio sukūrimas 0,8 ms, pirmas kadras 12 ms. Įkeltų bendrų tekstūrų prieaugis pagal Unity apie 44 MB. [Visos sistemos GPU imtys](../logs/IV/gpu-zip.csv) svyravo nuo 3254 iki 7260 MiB, įskaitant kitas programas. Vien modui tenkanti VRAM OS lygmeniu neatskirta. 100 garso šaltinių kandidatų planavimas iš arti 2,27 µs, toli 0,63 µs kadrui.

Atskiras .NET 10 modeliavimas, po 7200 kadrų ir 16 blokų telkinyje. Vidutinis bendro stebėjimo valdiklio laikas be Unity ir realių žaidimo užraktų.

| Prietaisai | Viena gysla, µs kadrui | Atskiros gyslos, µs kadrui | Iki pirmo visų rodmens atskirose gyslose, kadrai |
|---:|---:|---:|---:|
|1|0,345|1,514|1|
|10|0,333|2,699|1|
|50|0,308|13,015|4|
|100|0,307|9,399|7|

Viename telkinyje nuo 1 iki 100 stebėtojų liko tie patys 9840 skaitymų, 100 atskirų – 984 000. Po parengimo šioje nekintančio kiekio kilpoje išmatuota 0,00 B/kadrui. Tai neapima tekstų, naujų telkinių, Unity ir išsaugojimo. Pavienis 100 telkinių pikas 1,323 ms viršijo 0,85 ms tikslą. Bandymų dispersija matyti ir tarp 50 bei 100 stebėtojų. 40 000 blokų × 65 535 davė 2 621 400 000 vienetų. Dviem apėjimams prireikė 79 modeliuotų kadrų ir 13,989 ms testo vykdymo laiko. 759 B suspausto ryšio įrašymas iš podėlio 0,001 ms, išskleidimas ir narystės atkūrimas 3,097 ms. Tai atminties bandymas be pirmo glaudinimo ir fizinės laikmenos.

**Liekanti rizika.** Objektų surašymas po 4 000 sukūrimų nerado paliktų monitorių. Dalis „Unity“ žurnalų po LAB COMPLETE įspėja apie GraphicsBuffer, ComputeBuffer ir JobTempAlloc. Tokių įspėjimų buvo ir [dev.5 laboratorijoje](../logs/R2/dev5-drawer-pack.log). Kilmė nepatvirtinta. Nepriskiriu jų nei įskiepiui, nei varikliui be papildomo atsekimo. Ilgalaikiai resursai realiame žaidime lieka PARTIAL.

## Leidimas ir grįžimas

- E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\testing\v0.4.0-dev.1\Ridas.OreMonitor-0.4.0-dev.1.zip
- E:\AI-Projects\FortressCraft-Phoenix-Ore-Monitor\releases\v0.4.0-dev.1\Ridas.OreMonitor-0.4.0-dev.1.zip
- ZIP 15 701 641 B, SHA-256 B26E865671BB13F4106DC5CC6229835055CC174C76ECBBC24215E2AF36101FD6
- Įskiepio SHA-256 39059F0DC9C21D7CB191003F80927140045D990B61DD031741FD3DE81B9D776A
- Dev.5 HDRP rinkinio SHA-256 3D3FBBAEA8C7A5AE56A8AC632CB67002171A565BB5CBD2DE6B6D9EEA4C53E12E

Abu katalogai turi identiškus ZIP, instrukciją, pakeitimų sąrašą ir SHA256SUMS.txt. [Išskleistų failų sąrašas](../logs/IV/unpacked.sha256) apima tik 21 vykdymo failą po Ridas.OreMonitor/1. Pluginas plugin_Ridas.OreMonitor.dll, assembly ir namespace Ridas.OreMonitor, autorius Ridas. Versija 1 yra vietinio įkėliklio katalogas. [Išsaugojimo patikra](../logs/IV/preservation.log) apima 71 ankstesnį failą, tarp jų 8 įdiegto modo failai, ir 30 šaltinių aplanko atsarginių failų. Dev.5 ZIP SHA-256 10686D19CD18B8FAAF4B08B5A9C157EDEA5AC39F5ED80E8BC1D0919311B5C065, išsaugotas pradinis leidimas ir patikrinta standartinė grįžimo kopija. Garsų licencija nepatvirtinta, viešai neplatinti.

Įgyvendinimas src, atskiri testai tests/IV, parengimas ir įrodymų surinkimas scripts/IV, žurnalai logs/IV. [V etapo dizainas](design/STAGE_5_APPROVED_VISUAL_DESIGN.md) užfiksuotas be įgyvendinimo. Receptas nepakito. Būsimam VII etapui numatyta Charged Lithium Coil ×1, Copper Wire ×10, Fortified PCB ×3, Gold Foil ×1, Copper Housing ×1 ir Power Storage Block MK1 ×1. Tyrimų atrakinimas laukia Rido informacijos. Maitinimo jungtis neįdiegta. Kiti modai, žaidimas ir pasauliai nekeisti.

## Tiksli bandymo eiga

Toliau įtraukta paketui pridėta instrukcija.

# Ore Monitor 0.4.0-dev.1 · Rido bandymas

Skirta vietiniam vieno žaidėjo „FortressCraft Phoenix“ 1.00d Survival. Šio leidimo žaidime dar nebandėme. Naudok naują bandomąjį pasaulį arba atskirą dev.5 bandomojo pasaulio kopiją. Pagrindinio pasaulio neatidaryk. Garso licencijos dar nepatvirtintos, ZIP neviešink.

## Diegimas ir grįžimas

1. Uždaryk žaidimą. Pasidaryk bandomojo pasaulio atsarginę kopiją ir laikyk ją už žaidimo aplankų ribų. Jei neturi saugios kopijos, rinkis naują bandomąjį pasaulį.
2. Naršyklėje atidaryk %LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods. Iškelk dabartinį Ridas.OreMonitor aplanką už Mods ribų. Palik jį grįžimui. Nesuliek dviejų versijų turinio.
3. Išskleisk Ridas.OreMonitor-0.4.0-dev.1.zip ir į Mods perkelk vieną jame esantį Ridas.OreMonitor aplanką. Patikrink, ar yra %LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\Ridas.OreMonitor\1\mod.config ir šalia jo plugin_Ridas.OreMonitor.dll.
4. Paleisk žaidimą. Mod Management turi rodyti „Ore Monitor“, numerį 1, aprašyme 0.4.0-dev.1. Įjunk bandymo pasauliui. Jei žaidimas prašo pasitikėjimo, tęsk tik jei pasitiki šiuo vietiniu paketu. Pirmą matavimą daryk be papildomų grafikos modų. Nekeisk pagrindinio pasaulio nustatymų.
5. Grįždamas uždaryk žaidimą, iškelk IV aplanką, grąžink pasiliktą dev.5 arba naudok releases\testing\v0.3.0-dev.5\Ridas.OreMonitor-0.3.0-dev.5.zip. Atkurk iki IV bandymo darytą pasaulio kopiją. V2 įrašai saugo daugiau duomenų, todėl grįžimo su perrašytu pasauliu negarantuojame. Neatidaryk pasaulio su modo blokais visai be šio modo.

## Pirmas matavimas

1. Manufacturing Plant iš vieno Copper Bar pagamink vieną Ore Monitor. Įdėk į greitąją juostą. Su Build pastatyk ant nedidelio vario telkinio. Ant paprasto akmens ir Super Hard Rock statyti neturi leisti. E neperjungia būsenų.
2. Priėjęs iš 1–3 m patikrink korpusą, stiklą, žalią vario oksido atspalvį piktogramoje ir COPPER ORE. Rūda identifikuojama iš atramos. Crystal Deposit naudoja Diamond paveikslą. Šešiems kitiems tipams, kuriems neturime Rido paveikslo, rodomas klaustukas.
3. SCANNING reiškia, kad tikrinama gysla. BASE yra pirmas visas kiekis nuo monitoringo pradžios. Jau kastas telkinys taip pat gali pradėti nuo 100 %. Užrašyk likutį ir BASE. Jei turi to paties telkinio vietinį analizatorių, palygink ką tik baigto skenavimo sumą.
4. Palauk bent 65 s šalia nekasamo telkinio. MEASURING ir -- yra normalu renkant istoriją. Jei likutis virš 5 %, tikėkis geltonos PAUSED, 0 ir ∞. Paleisk kasėją. Skaičiai turėtų keistis maždaug kas sekundę pagal tikrus pokyčius. Žalia ACTIVE reiškia per paskutinę minutę sumažėjusį kiekį. LOSS / MIN apima ir rankinį kasimą. EST. TIME LEFT yra prognozė valandomis ir minutėmis.
5. Nufotografuok ekraną du kartus maždaug 60 s intervalu. Palygink kiekio skirtumą su LOSS / MIN. Išjunk kasėją arba užblokuok išėjimą. Iki paskutinio pokyčio išėjimo iš 60 s lango greitis gali išlikti teigiamas. Praradus stebėjimą istorija pradedama iš naujo.
6. Pastatyk antrą monitorių ant tos pačios gyslos ir trečią ant atskiros šalia esančios. Pirmi du turėtų rodyti tas pačias sumas. Įjunk du kasėjus tai pačiai gyslai. Netekimas turi būti bendras. Trečiojo rodmenys turi priklausyti tik nuo jo telkinio.
7. Iškask atramą jau užfiksavus BASE. Prietaisas lieka toje pačioje vietoje. Perskyrus telkinį stebimos abi senojo telkinio dalys. Esant nepatikimam ryšiui turi pasirodyti STALE, CHANGED arba UNAVAILABLE. LAST yra istorinis kiekis. SCAN LIMIT reiškia pasiektą ribą. Tokiu metu neturi pasigirsti įspėjimas. Savavališkai neredaguok rūdos kiekių, nes žaidimas daliai pakeitimų nenurodo priežasties.
8. Pasiekus 5 % ar mažiau turi šviesti raudona LOW RESOURCE. Sustabdžius gavybą ji lieka raudona, po minutės greitis turi tapti 0 ir laikas ∞. Balta DEPLETED galima tik visiškai išsekus telkiniui. Tuomet kiekis, procentai, greitis ir laikas lygūs nuliui. Vienas likęs vienetas tebėra likutis.

## Tvirtinimas, garsas ir išsaugojimas

- Išbandyk viršų, apačią ir keturis šonus. R turi sukti po 90°. Nuimk kasimo veiksmu, patikrink ar grįžta tiksliai vienas prietaisas. Pastatyk ant kitos rūdos ir patikrink, ar nepersikėlė seni skaičiai.
- Palygink 5, 10, 20, 30, 40 ir 45 m, tada grįžk. Iki 10 m vaizdas aiškus, ties 40 m informacija tamsi. LED spalva nepriklauso nuo vaizdo blankimo. Palygink GPU Resident Drawer On ir Off, paskui grąžink turėtą nustatymą. Atskirai palygink su savo grafikos modais.
- ACTIVE – žalia, 8 %, nuolat iki 5 m. PAUSED – geltona, 20 %, kas 30 s iki 20 m. LOW RESOURCE – raudona, 25 %, kas 15 s iki 20 m. DEPLETED – balta, 30 %, kas 5 s iki 20 m. Patikrink iš 1 m ir už ribos. Pabandyk Master Volume ties 0 ir grąžink buvusį lygį. Nuėmus prietaisą ar dingus patikimiems duomenims senas garsas turi nutilti.
- Užsirašyk BASE ir vietą. Nueik toliau nei 300 m, grįžk, patikrink vieną modelį, kryptį ir BASE. Išsaugok bandomąjį pasaulį ir įkelk iš naujo. Matavimas turi prasidėti iš naujo. Dev.5 prietaisas su išlikusia atrama pirmą kartą nustato BASE dabar. Be patikimos atramos arba neišsaugotos labai didelės gyslos atveju nuimk ir pastatyk iš naujo ant tikros rūdos.
- Jei prietaisas dingsta, matomi netikri nuliai ar dingsta daiktai, bandymą sustabdyk. Prieš kitą paleidimą išsaugok %USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log. Ieškok [OreMonitor]. Ridui ir ChatGPT palyginimui pravers ekrano nuotraukos, laikas tarp jų, rūšis, kasėjų skaičius, GRD režimas ir atskirai pažymėti dar nebandyti punktai.

**Galutinis verdiktas – READY FOR OWNER LIVE TEST.**
