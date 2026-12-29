# IV.R3 · Priežastys ir pataisos

Ridas ir ChatGPT · 2026-12-28 · Claude · žaidimas 1.00d · vertinta v0.4.0-dev.3, pataisos skirtos v0.4.0-dev.4

Visų penkių Rido nurodytų trūkumų priežastys rastos ir pakartotos laboratorijoje su tuo pačiu dev.3 moduliu, kuris įdiegtas žaidime. Tikrinant rasti dar septyni dev.3 trūkumai, kurių Ridas neminėjo, ir septyni, kurie atsirado rengiant dev.4. Visi ištaisyti ir pakartotinai išbandyti. Žaidime dev.4 dar **NOT TESTED**.

## Ką Ridas matė žaidime su dev.3

| Veikė | Neveikė arba neaišku |
|---|---|
| SCANNING juostos mirksi baltai | SCANNING baigiasi dar neturint greičio ir ETA |
| ACTIVE juostos šviečia žaliai | Žalios juostos užsidega anksčiau už skaičius |
| Sustojus kasėjui iš karto geltona, greitis ir ETA pašalinami | Visi garsai labai tylūs, ACTIVE beveik negirdimas, gal girdisi tik BS_Depleted |
| Gretimi monitoriai nepriklausomi | Ekranas tolstant matomai neblunka |
| Garsas tolstant silpnėja | LED per blankios, žalia šviesa nejuda, geltonos ir raudonos animacija nepatikrinta |

Ankstesni laboratorijos PASS šių pastebėjimų nepaneigia. Kodėl jie nesutapo, paaiškinta žemiau.

## Kaip tikrinta

- Įdiegti failai sutapo su dev.3 leidimu. Aplanke dar likę vienuolika nebenaudojamų dev.1 failų OreMonitor/Ores/*.png. Vadinasi, Ridas tikrai bandė dev.3.
- [Rido žurnalo ištrauka](../logs/IVR3/owner-dev3-filtered.log) apima dvi dev.3 sesijas. GPU Resident Drawer įjungtas, modo klaidų nėra. Pirmoji ACTIVE kilpa tikrai grojo: RF_Active, garsumas 0,120, 3,44 m, žaidimo grupė Gameplay.
- Kiekvienam trūkumui pirma parašytas bandymas, kuris su klaidingu moduliu nepavyksta, ir tik tada taisyta. Lentelėse nurodyti abu žurnalai.
- Vaizdo bandymai atkuria tai, ką mato žaidėjas: 80° matymo laukas, 4K, žaidimo ACES spalvų apdorojimas. Antras vaizdas naudoja Rido nuostatas, perskaitytas iš žaidimo failų: ekspozicija +3, kontrastas −20, temperatūra 15, Bloom 0,01 ir mažos raiškos piešimas. Laboratorijoje jis 1152 × 648, Rido DLSS Ultra Performance piešia 1344 × 756, todėl bandymas šiek tiek griežtesnis.

## Penkios pagrindinės priežastys

| Požymis | Priežastis dev.3 | Įrodymas | Dev.4 |
|---|---|---|---|
| **Žalia anksčiau už skaičius** | Kodas laikė ACTIVE pasiruošusia, kai žinomas likutis ir matyti, kad kasėjas dirba. Greičio nereikalavo. Jis išmatuojamas tik per pilną, maždaug 30 s kasėjo ciklą. | [ready-dev3](../logs/IVR3/ready-dev3.log): ACTIVE po 10,01 s, greitis nežinomas, laikas „---“ | Paleidimas baigiasi tik turint rūdą, likutį, BASE, procentus, veiklą, greitį ir ETA. Juostos ir skaičiai pasikeičia tame pačiame kadre. [scene-start](../logs/IVR3/scene-start-zip.log): ACTIVE po @START_ACTIVE@ s, pirmas žalias kadras nuo galutinio vaizdo nesiskiria nė vienu tašku |
| **Tylūs garsai** | Šaltinio garsumas buvo 12 % (ACTIVE), 30 % (PAUSED), 37,5 % (LOW RESOURCE) ir 45 % (DEPLETED). Tolstant jis dar mažėja tiesiškai iki nulio, o ACTIVE riba tik 5 m. | [Garso patikra](STAGE_4_R3_AUDIO_VERIFICATION.md): iš 3 m ACTIVE buvo 20 dB tylesnis už DEPLETED | Visoms būsenoms 100 %. ACTIVE iš 3 m garsesnis @ACTIVE_GAIN@ dB |
| **Nematomas blukimas** | Šviesa mažinta per silpnai ir vertinta ne taip, kaip mato akis. Iš 20 m ekranas dar atrodė 82–88 % pradinio ryškumo, iš 30 m – 29–40 %. Kreivė baigėsi tik ties 40 m. Tada ekranui uždėta tamsi medžiaga, bet pats rodmenų komponentas liko įjungtas. | [view-dev3](../logs/IVR3/view-dev3.log): 15 iš 25 patikrų nepavyko | Kreivė perskaičiuota pagal matomą ryškumą, nuo 35 m rodmenų komponentas išjungiamas. [view-own](../logs/IVR3/view-own-zip.log): @VIEW_OWN@ |
| **Blankios LED** | Emisija buvo 1,28 (žalia) – 1,93 (balta). Po žaidimo spalvų apdorojimo žalia juosta pasiekdavo tik 55 %, raudona 18 % didžiausio ekrano skaisčio. | [glow-compare](../logs/IVR3/glow-compare-zip.log), 3 m tamsoje | Juostos ašyje emisija 5 kartus didesnė, visoms spalvoms tas pats daugiklis. Žalia @LIGHT_GREEN@ %, raudona @LIGHT_RED@ % |
| **Žalia nejuda** | Alsavimo animacijos dev.3 nebuvo. [Kode](../backups/IVR3/src/OreMonitorSettings.cs) mirksi tik SCANNING, kitos būsenos šviečia pastoviai, nes animacijos buvo numatytos V etapui. | [lamps-before](../logs/IVR3/lamps-before.log): su dev.3 veikimu 7 iš 10 patikrų nepavyko | Visos penkios animacijos pagal vieną bendrą laikrodį |

Dėl spėjimo, kad girdėti tik BS_Depleted: failai būsenoms buvo priskirti teisingai ir visi keturi grojo. DEPLETED buvo garsiausias, todėl toks įspūdis suprantamas.

## Kodėl laboratorijos PASS nesutapo su žaidimu

- **Blukimas.** IV.R2 matavo šviesos kiekį prieš žaidimo spalvų apdorojimą ir priartinančiu objektyvu, kuris ekraną visada rodė vienodo dydžio. Taip matuojant iš 20 m liko 65,7 % ([IV.R2 žurnalas](../logs/IVR2/fade-zip.log)). ACES suspaudžia šviesias spalvas, o akis tamsėjimą jaučia silpniau nei prietaisas, todėl žaidėjas matė 82–88 %. Be to, IV.R2 blukimą dar susilpnino: kreivės laipsnis grąžintas iš 1,65 į 1,4, kad pokytis tilptų į 1,5 % ribą, kurią bandymas nusistatė pats ([IV.R2 eiga](STAGE_4_R2_PROGRESS.md)).
- **Garsas.** Bandymas tikrino, ar kilpa groja be tarpų ir nutyla ties riba. Tylus signalas šias patikras išlaiko. Būsenų garsumas tarpusavyje nelygintas.
- **Paleidimas.** Bandymas tikrino 10 s trukmę ir būseną. Žalia be greičio laikyta teisinga, nes nuo IV.R1 laukai galėjo atsirasti atskirai.
- **LED.** Bandymas tikrino atspalvį ir įsijungimą. Pastovi žalia šviesa buvo laukiamas rezultatas.
- **Dokumentai.** IV.R2 paliko tik eigą ir galeriją. Ataskaitos, našumo ir priežasčių dokumentų nėra, todėl teiginio „336 iš 336“ negalima susieti su konkrečiais reikalavimais.

## Dar septyni dev.3 trūkumai

Pirmi šeši pakartoti su pačiu dev.3 moduliu. [Bendras žurnalas](../logs/IVR3/defects-dev3.log).

| Trūkumas dev.3 | Kas vykdavo | Dev.4 |
|---|---|---|
| **Klaidingas greitis.** Skaičiuotas iš pavienių netekčių, o ne iš pilnų kasėjo ciklų. | [rate-dev3](../logs/IVR3/rate-dev3.log): su dviem kasėjais pirmas skaičius iki 3 kartų per didelis, su vienu vėliau klaida iki 50 % | Tik pilni ciklai. Tikram 29,88 s ciklui paklaida iki 0,4 % ([core](../logs/IVR3/core-zip.log)) |
| **Baltas mirktelėjimas grįžus.** Kaskart priėjus iš toli būsena nustatoma iš naujo. | Juostos 1,0 s, prie 60 000 kubų 2,5 s rodė baltą SCANNING | Juostos laiko paskutinę patvirtintą būseną. [scene-vast](../logs/IVR3/scene-vast-zip.log): 0 kadrų kitos būsenos |
| **Pauzės meniu ir kitas langas.** Pasaulis stovi, bet matavimo laikas ėjo toliau. | Jau po 5 s pauzės ACTIVE virsdavo SCANNING, greitis dingdavo | Pauzė iš matavimo išimama. Po 5, 60 ir 600 s tas pats ACTIVE ir greitis |
| **Trumpai užimtas segmentas.** Kol žaidimas keičia vietovę, vieną kitą kubą perskaityti nepavyksta. | Prie 120 kubų ir 0,2 % nesėkmių būsena per 3 min dingdavo 40 kartų | Nesėkmės iki 1 s ignoruojamos, ilgesnės sąžiningai rodomos |
| **Baltas mirktelėjimas paleidus kasėją.** | [restart-dev3](../logs/IVR3/restart-dev3.log): PAUSED → SCANNING → ACTIVE | PAUSED → ACTIVE per 2,1–2,4 s |
| **Milžiniški telkiniai.** Kasėjai tikrinti tik tarp dviejų telkinio apėjimų. | Prie keturių 60 000 kubų telkinių sustojimas pastebėtas po 3,58 s | Tikrinama kas sekundę. [scene-giants](../logs/IVR3/scene-giants-zip.log): @GIANT_STOP@ s |
| **Nutildomi aliarmai.** „Unity“ vienu metu groja 32 garsus. Aliarmų prioritetas buvo toks pat kaip žaidimo mašinų. | [audio-before-rivals](../logs/IVR3/audio-before-rivals.log): su tuo pačiu prioritetu tarp 60 mašinų nutildyti visi trys aliarmai | Prioritetas 64. [audio-rivals](../logs/IVR3/audio-rivals-zip.log): girdimos visos būsenos |

## Kas ištaisyta rengiant dev.4

Šios klaidos buvo mano juodraščiuose arba išryškėjo dėl naujų reikalavimų. Į žaidimą jos nepateko.

| Trūkumas | Prieš | Po |
|---|---|---|
| **Milžiniški telkiniai su nauju paleidimu.** Ilgas apėjimas laikytas tyla. Prie 60 000 kubų ir 15 kadrų per sekundę SCANNING niekada nesibaigdavo, o grįžus juostos tapdavo baltos arba tamsios. | [vast-before](../logs/IVR3/vast-before.log): 7 iš 15 nepavyko, [giants-before](../logs/IVR3/giants-before.log): 6 iš 8 | Skaitymo laikas nebelaikomas tyla. Abu bandymai be klaidų |
| **Aliarmai vienu metu.** Esant 100 % garsumui keli tos pačios būsenos signalai susidėdavo ir garsas iškraipydavosi. | [audio-before-crowd](../logs/IVR3/audio-before-crowd.log): iki +4,6 dBFS | Tarp skirtingų monitorių pradžių bent 0,35 s. [audio-crowd](../logs/IVR3/audio-crowd-zip.log): iki @CROWD_PEAK@ dBFS, iškraipytų mėginių 0 |
| **Siena už tamsaus ekrano.** Išjungus rodmenis, ties 35 m staiga atsiverdavo korpuso sienelė. | [scene-walk-1](../logs/IVR3/scene-walk-1.log): šuolis 9,6 % | Už rodmenų yra juoda plokštelė. [scene-walk](../logs/IVR3/scene-walk-zip.log): ties 35 m @WALK_CUT@ % |
| **Greitis po tolimos kelionės.** Žaidimui iš naujo sukūrus modelį, žalia juosta su brūkšneliais degė 30,5 s. | [scene-trip-a](../logs/IVR3/scene-trip-a.log): 2 iš 16 nepavyko | Išmatuotas tempas išsaugomas ir patikrinamas. [scene-trip](../logs/IVR3/scene-trip-zip.log): @TRIP@ s |
| **Tikslus 30,0 s langas.** Pirmas naujas skaičiavimas laukė lygiai 30 s, o tikras ciklas trumpesnis. | [rate-cycle-before](../logs/IVR3/rate-cycle-before.log): klaida iki 49 % | Priimami 29,6–30,6 s ciklai |
| **Netolygios juostos.** Rido modelio juostų tekstūros koordinatės išdėstytos vėduokle, todėl naujas emisijos profilis juostose skyrėsi. | [scene-lamps-1](../logs/IVR3/scene-lamps-1.log): 27,5 % | Profiliui skirtas atskiras koordinačių sluoksnis išvestiniame tinkle. Originalas nepakeistas. Skirtumas iki @STRIPS@ % |
| **Tamsios juostos pabudus.** Kol telkinys skaitomas, juostos akimirkai užgesdavo. | [scene-walk-2](../logs/IVR3/scene-walk-2.log): skaistis nukrisdavo iki 2 % | Juostos laiko būseną iki patvirtinimo. Mažiausias skaistis @LEAST@ % |

Milžiniškų telkinių klaidą atskleidė ne įprasta patikra, o tikslinis gedimo bandymas: į modulį specialiai įrašoma po vieną klaidą ir žiūrima, ar patikros ją pastebi. Pirmą kartą pastebėta 19 iš 20. Aiškinantis, kodėl viena kopija nepastebėta, rasta ir tikra klaida. Todėl pirmasis dev.4 ZIP Ridui neperduotas ir pakeistas antruoju. Jo failai ir žurnalai išsaugoti aplankuose [superseded](../build/IVR3/superseded/first-zip) ir [first-zip](../logs/IVR3/first-zip).

## Atmestos prielaidos

- PhoenixCC +3 ekspozicija juostų nestiprina, nes jų emisija nuo ekspozicijos nepriklauso.
- Modas matuoja atstumą nuo tikros kameros iki ekrano centro. Neteisingos padėties įrodymų nėra.
- Dev.5 ir dev.3 ekrano šešėliuoklis nesiskiria taip, kad blukimas galėtų dingti.
- Kitas agentas tuo pačiu metu projekto nekeitė. Veikė tik „Unity Hub“ ir licencijavimo programa.

## Žaidimo mechanizmas

- Kasėjas kerta kas 150 žaidimo atnaujinimų. Vienas trunka apie 199,3 ms, todėl tarp kirčių praeina 29,88–29,91 s ([clock-1](../logs/IVR3/clock-1.log), [clock-2](../logs/IVR3/clock-2.log)). Vieno kasėjo greitį sąžiningai galima pateikti tik po pilno ciklo, todėl SCANNING prie dirbančio kasėjo trunka apie 31 s, o ne 10 s.
- Vaizdui sustojus 1,5 s, žaidimo laikas Time.time prailgėja tik 0,333 s, o kasėjai dirba toliau. Matavimas dabar remiasi tikru laiku.
- Meniu ir kito lango metu pasaulis stovi. Šis laikas iš matavimo išimamas.
- Užimto segmento žaidimas trumpam neleidžia skaityti. Tai nėra išsikrovęs telkinys.
- Modas skaito iki 1024 pakrautų kasėjų. Jei jų daugiau, darbo įrodymo nėra ir ACTIVE nerodoma.

## Kas lieka neįrodyta

- Ar 100 % garsumo pakanka žaidimo triukšme. Tikro žaidimo mikserio laboratorijoje nėra.
- Kaip blukimą, ryškumą ir 5 kartų emisiją Ridas įvertins savo ekrane su DLSS ir PhoenixGlobalIllumination.
- Ar kasėjo reakcijos laikas žaidime sutampa su izoliuotais bandymais.

Tam skirta [bandymo instrukcija](../releases/testing/v0.4.0-dev.4/OWNER_INSTRUCTIONS_LT.md).
