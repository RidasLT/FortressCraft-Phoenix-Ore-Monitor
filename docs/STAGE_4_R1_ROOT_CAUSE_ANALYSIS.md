# IV.R1 · Priežastys ir pataisos

Ridas ir ChatGPT · 2026-12-28 · vertintas 1.00d ir v0.4.0-dev.1. IV.R1 pakeitimai skirti dev.2.

## Ką iš tiesų matė Ridas

- v0.3.0-dev.4 – FAIL LIVE. Buvo galima padėti ir nuimti, bet nesimatė prietaiso ir nesigirdėjo garso.
- v0.3.0-dev.5 – savininkas žaidime patvirtino matomą prietaisą, jo tekstūras ir gerą vaizdą ant rūdos, skaitomą ekraną, sklandų liejimąsi bei blankimą, erdvinį garso silpnėjimą, rankinį DEMO perjungimą ir keturias LED spalvas. Ši išvaizda ir atstumo efektai savininkui tiko. Demonstracinis valdymas liko istorinis.
- v0.4.0-dev.1 – PARTIAL. Matė rūdos informaciją, besikeičiantį likutį, greitį ir laiko įvertį, girdėjo PAUSED signalą. Pradžioje juostos tamsios, iki ekrano ir žalios šviesos apie 10–15 s. Po talpyklos prisipildymo nematė geltonos spalvos, laikas liko apie 10–15 s. Negirdėjo ACTIVE. Rodmenys atrodė lėti, skaičiai keitėsi staigiai, LED per silpni, laukiamų piktogramų ir animacijų nepastebėjo. Tai neįrodo kiekių ar greičio tikslumo.
- v0.4.0-dev.2 – NOT TESTED žaidime. Savininko bandymo išvados neperkeltos į naują versiją.

## Patikrinami šaltiniai

[Filtruotas savininko Player.log](../logs/IVR1/owner-dev1-filtered.log), [pradinės sumos](../logs/IVR1/before.csv), [senoji apklausa](../backups/IVR1/src/Survey.cs), [senieji rodmenys](../backups/IVR1/src/Deposit.cs), [senasis valdiklis](../backups/IVR1/src/OreMonitorMod.cs) ir [dev.5 ataskaita](STAGE_3_R2_REPORT_LT.md). Įdiegti 21/21 failai sutapo su dev.1. Žurnale registruota 0.4.0-dev.1, modelis kamera matytas už 43,3 m su InstancedDrawing, priimti du statymai ant 89 ir vienas ant 88, užkrauti keturi įrašai. Pirmasis modelis nebūtinai buvo ką tik pastatytas prietaisas. Žurnale nėra kiekvienos imties, garso išėjimo, ekrano vaizdo ar būsenų laiko žymių.

| Požymis | Dev.1 mechanizmas ir įrodymų riba | Dev.2 veiksmas |
|---|---|---|
| Juodos juostos pradžioje | Finding ir įprastas Sampling be greičio rinkosi Neutral. Pasyvūs paviršiai be emisijos. | Balta SCANNING jau sukuriant modelį, parengtas ekranas su brūkšneliais, keturios juostos pagal vieną nuo žaidimo spartos nepriklausomą laikrodį. |
| Pradžia, vėluojanti žalia | Sumai reikėjo užbaigti paiešką ir patikrą. Teigiamai būsenai be įspėjimo reikėjo visos 60 žaidimo sekundžių istorijos. Informacija ir būsena galėjo atsirasti skirtingu metu. | Pirmas kadras baltas. Patikrinti dydžiai pateikiami atskirai. Darbo požymis nepriklauso nuo greičio lango. |
| Nėra lauktos geltonos, ETA tęsiasi | PAUSED reikėjo nulinio viso lango netekimo. Vieno ankstesnio kasimo užteko žaliai ir teigiamam įverčiui. Naujas arba nutrauktas stebėjimas grįždavo į neutralią būseną. | Sustojus paskutiniam susietam kasėjui iškart per sėkmingą patikrą išvaloma istorija, rodoma 0 ir ∞. Esant mažam likučiui pirmenybę išsaugo raudona. |
| Lėti duomenys | Dev.1 taikė bendrą maždaug 1 s periodą nepriklausomai nuo atstumo. Neužbaigtas segmentas, eilėje laukiantis pakeitimas ar užimta spyna stabdė apėjimą. Buvo pakartojimai ir du įkėlimai per kadrą. | 1/2/5 s pagal artimiausią stebėtoją, nuo 40 m miegas. Tolygiai dalijamas piešimo biudžetas, sklandus optinis efektas nepririštas prie apklausų. |
| ACTIVE negirdimas | Pradžioje Neutral apskritai nepaleisdavo kilpos. Veikiantys šaltiniai 8 %, iki 5 m, ankstesnis prioritetas 160, kiti garsai ir maršrutas turi įtakos. Sustabdytas kilpos šaltinis galėjo likti rezervuotas. | SCANNING naudoja ACTIVE, patikra skatinama iškart, prioritetas 128, trumpas įvedimas iki 8 %, nutrūkusi kilpa atkuriama. |
| LED silpni | Išjungimo logika patvirtinta. Likęs ryškumo vertinimas priklauso nuo aplinkos ir ekspozicijos. | Žalios emisijos daugiklis 1 → 1,28, geltonos 1,4 → 1,48. Raudona 1,4 ir balta 2,0 paliktos spalvų atpažįstamumui. |
| Piktogramos | Visi 11 failų buvo įdiegti. Dev.1 perrašydavo apvadą skaidrių kampų RGB. Klaidingo tipo, trūkstamo failo ar DEMO perrašymo įrodymų nerasta. | Alfa kompozicija ant esamo pagrindo, tikrų GPU kadrų palyginimas su visomis 11 alternatyvų. D3 žiedo ir šviestuvų čia neturi būti. |
| Staigus rodmenų pakeitimas | Visas ekranas keičiamas vienu įkėlimu. | Pakeistiems laukams taikomas apie 150 ms perėjimas. Paaiškinimas pateiktas ataskaitoje. |

Šaltas 60 s langas pats savaime nepaaiškina savininko išmatuotų 10–15 s. Bendra anksčiau pradėta istorija, paskutinės netekties amžius, segmentų būklė ir žaidimo laikas gali keisti delsą. Nėra pagrindo priskirti konkretaus seanso vėlavimo vienam iš jų. Pirminė 43,3 m distancija viršijo tiek vaizdo, tiek garso ribą. Savininkui priėjus tai nepaaiškintų viso simptomo.

## Žaidimo mechanizmas

Skaityta tik lokali 1.00d Assembly-CSharp.dll kopija, SHA-256 8BFB8D05EEDBAC32748D5A920D041D3823595D2B34FCB74EE8523983924A976E. Vietinės dekompiliacijos OreExtractor.cs 577–581 ir 1162 eilutėse registruojama ir šalinama iš EntityManager.maOreExtractors. GameManager išvalo registrą. UpdateState (1410–1520) aprašo užsikimšimą, pilną saugyklą, užstrigusį grąžtą ir energijos grįžimą. UpdateMining (1839–1928) bei UpdateVeinDepleted (nuo 2120) mažina laikmatį po energijos nurašymo. Pirmasis paprastai atstato iki 30, kai pagamina. Net eVeinDepleted gali dar kasti. Iš šio pavadinimo telkinio nulio nesprendžiame.

[NativeMiners](../src/NativeMiners.cs) skaito tik vietinius laukus, tikrina tą patį rūdos produktą per ConvertToRawOre ir tikslią Extraction koordinatę, jei jos nėra, Entry. Sulygina pakartotinai perskaitytą taikinį ir būseną. Nėra viešo visų kasimo būdų įvykio su laiko žyma ar bendra rašytojo spyna. Registro pakeitimas skaitant ar daugiau nei 1024 įrašai reiškia nepatikimą signalą. Kraunamos ir šalinamos mašinos praleidžiamos. Tai ribotos apklausos, be žaidimo kodo įterpimo ar pasaulio keitimo. Nėra atominės kelių gijų momentinės nuotraukos.

[Activity](../src/Mining.cs) renkasi darbo požymį, jei bent vienas atitinkamas laikmatis mažėja. Trumpai išlaikomas paskutinis progresas ties ciklo persisukimu. Aiški pilnos saugyklos, energijos stokos, užsikimšimo, užstrigimo ar neveiklos būsena sustabdo rodymą, jei nėra kito veikiančio ar dar neaiškaus kasėjo. Atsijungęs paskutinis žinomas kasėjas be naujo nuostolio irgi stabdo. Vien žyma eMining neįrodo darbo. Dingus ryšiui su segmentu galiojančios sumos nesukuriame.

Neturint susieto Ore Extractor, įskaitant rankinę gavybą ir kitas mašinas, darbo įrodymas yra išmatuotas netekimas. Bent du nepakitę intervalai ir bent 2 s leidžia spręsti apie pauzę. Retas periodinis kirtimas be tiesioginio signalo tarp kirčių gali atrodyti sustojęs. Pripildžius talpyklą paskutinio kirčio metu, sustojimo požymis turi pirmenybę. Atskiras vėlesnis kasimas gali vėl sukelti ACTIVE.

## Garsas ir vaizdas

ZS_Active.wav originalas dev.5 ataskaitoje matuotas apie −41,4 LUFS. Išvestinė kopija jau sustiprinta 20,1 dB. Tas pats pagrindinio rinkinio SHA-256, keistas tik leidimo valdymas. PauseAudioRouting.RouteSource parenka žaidimo grupę erdviniam šaltiniui, gali veikti pauzės ir aplinkos filtrai. PauseMenusRuntime taiko Master Volume. [Garso teste](../logs/IVR1/audio-zip.log) maršruto vietoje skaičiuotas 3D šaltinių prijungimas, naudotas tikras Unity AudioRenderer ir klausytojo garsumas. Konkretaus žaidimo mikserio, SFX nustatymų ir savininko girdimumo bandymas lieka atviras.

Alpha versijos teste priverstinai sustabdytas šaltinis neatsigavo su isVirtual patikra. Pataisa įvertina atkūrimo būklę, pauzę, laiko skalę ir 0,25 s apsaugą nuo kartotinio paleidimo. Beta, kandidato ir ZIP bandymai patvirtina atkūrimą. Šis atkuriamas gedimo kelias dar neįrodo, kad jis įvyko savininko sesijoje.

Pagrindinis dev.5 HDRP rinkinys su išlaikytais DOTS_INSTANCING_ON variantais neperrinktas. [Rūdos ID lentelė](STAGE_4_ORE_ICON_MAPPING.md) ir [šaltinių alfa duomenys](../logs/IV/icons.csv) tebėra aktualūs. Originalai pavadinti .webp, turinys PNG 1024 × 1024 RGBA. Naudojamos patvirtintos 256 × 256 išvestinės, išsaugotos ir 512 × 512. Rodmuo 1152 × 704, piktograma 204 × 204 nuo (66, 99) skaičiuojant nuo viršaus. Bazinis ekrano paveikslas ir savininko kristalų kraštai nepakeisti.
