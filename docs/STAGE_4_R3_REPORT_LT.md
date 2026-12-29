# Ore Monitor · IV.R3 · v0.4.0-dev.4

**Ridui ir ChatGPT** · 2026-12-28 · Claude · **READY FOR OWNER LIVE TEST**

Paketas paruoštas Rido bandymui. Žaidimo ir „Steam“ nepaleidau, dev.4 neįdiegiau, žaidime lieka dev.3. Viskas, kas toliau pažymėta PASS, patikrinta laboratorijoje. Tikrame žaidime dev.4 yra **NOT TESTED**.

[Bandymo ZIP](../releases/testing/v0.4.0-dev.4/Ridas.OreMonitor-0.4.0-dev.4.zip) · [Bandymo instrukcija](../releases/testing/v0.4.0-dev.4/OWNER_INSTRUCTIONS_LT.md) · [Galerija](STAGE_4_R3_GALLERY.html) · [Priežastys](STAGE_4_R3_ROOT_CAUSE_ANALYSIS.md) · [Garso patikra](STAGE_4_R3_AUDIO_VERIFICATION.md) · [Našumas](STAGE_4_R3_PERFORMANCE.md) · [Darbų eiga](STAGE_4_R3_PROGRESS.md)

## Svarbiausia

- Visų Rido nurodytų trūkumų priežastys rastos, pakartotos su dev.3 ir ištaisytos.
- Prie dirbančio kasėjo SCANNING dabar trunka apie 31 s. Kasėjas kerta kas 30 s, todėl anksčiau tikro greičio nėra iš ko apskaičiuoti.
- Tikrinant rasti ir ištaisyti dar septyni dev.3 trūkumai. Svarbiausias: su dviem kasėjais pirmasis greitis galėjo būti iki trijų kartų per didelis.
- Laukia trys Rido sprendimai: LED spalvų variantas, ACTIVE garsumas ir kaip rodyti kasėją, kuriam trūksta energijos. Jie aprašyti žemiau.

## Dvylika priėmimo punktų

| Nr. | Reikalavimas | Laboratorijoje išmatuota | Laboratorija | Žaidimas |
| ---: | --- | --- | --- | --- |
| 1 | Balta mirksi, kol duomenys tikrai paruošti | Paleidimas 31,5 s, o vėluojant įrodymams 55,0 s. Visą laiką balta 1 s ir tamsu 1 s | PASS | NOT TESTED |
| 2 | Žalia kartu su greičiu ir ETA | Pirmame žaliame kadre visi skaičiai jau galutiniai, skirtumas 0 taškų | PASS | NOT TESTED |
| 3 | Kasėjo sustojimas pastebimas kaip anksčiau | Geltona, 0 ir ∞ per 1,0 s | PASS | NOT TESTED |
| 4 | Kiekviena būsena groja savo failą | Įrašyto garso ir originalo sutapimas 0,9966–1,0000 | PASS | NOT TESTED |
| 5 | Visi šaltiniai 100 % | Visų būsenų šaltinio garsumas 1,000 | PASS | NOT TESTED |
| 6 | Garsas silpnėja tolstant | Tiesiškai, nuo 5 m arba 20 m visiška tyla | PASS | NOT TESTED |
| 7 | Ekranas palaipsniui blunka ir liejasi | Su Rido vaizdo nuostatomis: 15 m 84 %, 20 m 61 %, 25 m 40 %, 30 m 18 %, nuo 35 m 0 % | PASS | NOT TESTED |
| 8 | Nuo 35 m rodmenys visiškai išjungti | Komponentas išjungtas kiekviename kadre nuo 35 m, šviesesnių taškų 0 | PASS | NOT TESTED |
| 9 | Penkios LED animacijos | Didžiausias nuokrypis nuo laiko 17 ms, vienas kadras trunka 17 ms | PASS | NOT TESTED |
| 10 | Emisija 5 kartus stipresnė | Juostos ašyje lygiai 5,00 karto, krašte 1 kartas, vidutiniškai apie 2,4. Lygi 5 kartų emisija išblukina spalvas. Laukia Rido sprendimo | PARTIAL | NOT TESTED |
| 11 | Juostos matomos be Global Illumination | Matomos nuo 10 iki 120 m, su „Bloom“ ir be jo | PASS | NOT TESTED |
| 12 | Vaizdas, įrašai ir našumas išsaugoti | Korpusas, stiklas, tekstūros ir piktogramos tapatūs dev.3, 100 monitorių prideda 0,57 ms | PASS | NOT TESTED |

## Priežastys ir pataisos

- **Žalia be skaičių.** Kodas laikė monitorių pasiruošusiu, kai žinomas likutis ir matyti, kad kasėjas dirba. Greičio nereikalavo. Dabar SCANNING baigiasi tik turint visus duomenis, o juostos, būsena ir skaičiai pasikeičia tame pačiame kadre.
- **Tylu.** Šaltinių garsumas buvo 12–45 %, o tolstant dar mažėjo. Iš 3 m ACTIVE buvo 20 dB tylesnis už DEPLETED. Failai buvo priskirti teisingai. Dabar visi šaltiniai 100 %, o skirtingų monitorių aliarmai pradedami vienas po kito, kad kartu neiškraipytų garso.
- **Blukimo nematyti.** Šviesa mažinta per silpnai ir matuota prieš žaidimo spalvų apdorojimą. Iš 20 m Ridas matė dar 83 % ryškumo. Dabar kreivė skaičiuojama pagal tai, ką mato žaidėjas, o nuo 35 m rodmenų komponentas išjungiamas.
- **Blankios juostos.** Žalia juosta ekrane pasiekdavo 55 %, raudona 18 % didžiausio skaisčio. Dabar juostos ašyje emisija 5 kartus stipresnė.
- **Žalia nejuda.** Alsavimo animacija dar nebuvo sukurta. Dabar veikia visos penkios animacijos pagal vieną bendrą laikrodį.

Laboratorijos PASS nesutapo su žaidimu, nes bandymai tikrino ne tai, ką mato ir girdi žaidėjas. [Visa analizė](STAGE_4_R3_ROOT_CAUSE_ANALYSIS.md).

## Paleidimas

| Atvejis | Dev.3 | Dev.4 |
| --- | --- | --- |
| Kasėjas dirba | ACTIVE po 10,0 s, greičio ir ETA nėra | ACTIVE po 31,3 s, 24 per min., 6h 15m |
| Kasėjo darbas patvirtinamas tik po 25 s | ACTIVE po 25,2 s, greičio ir ETA nėra | ACTIVE po 55,5 s, 24 per min., 6h 15m |
| Kasėjas stovi | PAUSED po 10,0 s, 0 ir ∞ | PAUSED po 10,0 s, 0 ir ∞ |
| Kasėjas sustoja 14-ą sekundę | ACTIVE po 10,0 s, greičio ir ETA nėra | PAUSED po 14,1 s, 0 ir ∞ |
| Vietovė pilnai užsikrauna tik per 13 s, kasėjas stovi | PAUSED po 13,1 s, 0 ir ∞ | PAUSED po 13,8 s, 0 ir ∞ |
| Likę mažiau nei 5 %, kasėjas dirba | LOW RESOURCE po 10,0 s, greičio ir ETA nėra | LOW RESOURCE po 31,3 s, 4 per min., 0h 10m |
| Likę mažiau nei 5 %, kasėjas stovi | LOW RESOURCE po 10,0 s, 0 ir ∞ | LOW RESOURCE po 10,0 s, 0 ir ∞ |
| Iškasta | DEPLETED po 10,0 s, 0 ir 0 min | DEPLETED po 10,0 s, 0 ir 0 min |
| Įkeltas pasaulis, kasėjas stovi | PAUSED po 0,0 s, 0 ir ∞ | PAUSED po 0,0 s, 0 ir ∞ |
| Įkeltas pasaulis, kasėjas dirba | ACTIVE po 0,0 s, greičio ir ETA nėra | ACTIVE po 31,3 s, 24 per min., 0h 33m |

Niekada nerodomas spėjamas greitis ar ETA. Jei kasėjo būsenos neįmanoma nustatyti, monitorius lieka SCANNING. Miegant, pabundant ir vėl paleidus kasėją 10 s laukimas nekartojamas.

## Garsas

| Būsena | Failas | Garsumas dev.3 | Garsumas dev.4 | Girdima iki | Kartojimas | Lygis iš 1 m, dB(A) |
| --- | --- | ---: | ---: | ---: | --- | ---: |
| SCANNING | ZS\_Active.wav | 12 % | **100 %** | 5 m | nuolat | −45,9 → −27,4 |
| ACTIVE | ZS\_Active.wav | 12 % | **100 %** | 5 m | nuolat | −45,9 → −27,4 |
| PAUSED | GS\_Paused.wav | 30 % | **100 %** | 20 m | kas 30 s | −40,3 → −29,8 |
| LOW RESOURCE | RS\_LowResource.wav | 37,5 % | **100 %** | 20 m | kas 15 s | −34,2 → −25,6 |
| DEPLETED | BS\_Depleted.wav | 45 % | **100 %** | 20 m | kas 5 s | −30,7 → −23,8 |

Kaip ir prašyta, tai šaltinio garsumas, o ne esamos reikšmės padidinimas. ACTIVE kopija su dar III etape pridėtu +20,1 dB nekeista ir papildomai nestiprinta. Keli aliarmai vienu metu garso nebeiškraipo: 100 monitorių bandyme viršūnė −2,3 dBFS. [Visi matavimai](STAGE_4_R3_AUDIO_VERIFICATION.md).

## Ekranas

Matomas ryškumas su Rido vaizdo nuostatomis, 80° matymo laukas, be artinimo. 100 % yra vidutinis ryškumas iš 5–10 m.

| Atstumas | 5 m | 10 m | 15 m | 20 m | 25 m | 30 m | 34 m | 35 m | 40 m | 45 m |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dev.3 | 101 % | 101 % | 93 % | 83 % | 62 % | 37 % | 18 % | 14 % | 0 % | 0 % |
| Dev.4 | 100 % | 100 % | 84 % | 61 % | 40 % | 18 % | 1 % | 0 % | 0 % | 0 % |
| Rodmenų komponentas dev.4 | įjungtas | įjungtas | įjungtas | įjungtas | įjungtas | įjungtas | įjungtas | išjungtas | išjungtas | išjungtas |

Blukimas nepriklauso nuo 1, 2 ir 5 s skaičių atnaujinimo. Einant nuo 5 iki 45 m ir atgal didžiausias pokytis tarp dviejų kadrų 2,9 %, ties 35 m 1,9 %. Grįžus po dešimties minučių tikras likutis rodomas po 0,02 s, greitis ir ETA po 1,0 s, BASE ta pati. Įjungus ir išjungus GPU Resident Drawer rezultatai sutampa.

Tie patys GPU kadrai priartinti, kad būtų matyti skirtumas. Nieko nepiešta ir netamsinta ranka. Visi dešimt atstumų yra [galerijoje](STAGE_4_R3_GALLERY.html).

|  | 10 m | 20 m | 25 m | 30 m | 35 m |
| --- | --- | --- | --- | --- | --- |
| Dev.3 | ![dev.3, 10 m](../assets/renders/unity/v0.4.0-dev.4/near_100_dev3.webp) | ![dev.3, 20 m](../assets/renders/unity/v0.4.0-dev.4/near_200_dev3.webp) | ![dev.3, 25 m](../assets/renders/unity/v0.4.0-dev.4/near_250_dev3.webp) | ![dev.3, 30 m](../assets/renders/unity/v0.4.0-dev.4/near_300_dev3.webp) | ![dev.3, 35 m](../assets/renders/unity/v0.4.0-dev.4/near_350_dev3.webp) |
| Dev.4 | ![dev.4, 10 m](../assets/renders/unity/v0.4.0-dev.4/near_100_dev4.webp) | ![dev.4, 20 m](../assets/renders/unity/v0.4.0-dev.4/near_200_dev4.webp) | ![dev.4, 25 m](../assets/renders/unity/v0.4.0-dev.4/near_250_dev4.webp) | ![dev.4, 30 m](../assets/renders/unity/v0.4.0-dev.4/near_300_dev4.webp) | ![dev.4, 35 m](../assets/renders/unity/v0.4.0-dev.4/near_350_dev4.webp) |

## LED

| Būsena | Reikalauta | Išmatuota paveiksluose |
| --- | --- | --- |
| SCANNING | balta 1000 ms, tamsu 1000 ms | 1000–1017 ms |
| ACTIVE | žalia, 3000 ms, 40–100 % | 100 → 42 → 100 %, tamsiausia po 1,50 s |
| PAUSED | geltona, 5000 ms, 40–100 % | 100 → 40 → 100 %, tamsiausia po 2,50 s |
| LOW RESOURCE | raudona 600 ms, tamsu 600 ms | 600 ms |
| DEPLETED | balta 250 ms, raudona 250 ms, be tamsos | 250 ms, skaistis nenukrinta žemiau 33 % |

Visos keturios juostos viename kadre skiriasi iki 4,2 %. Animacija tęsiasi ir tada, kai ekranas išjungtas. 40 % reiškia matomą šviesą: pačią emisiją tenka sumažinti iki 18 %, nes žaidimo spalvų kreivė tamsėjimą susilpnina.

**Emisijos reikšmės** (tiesinė RGB, „exposure weight“ 0):

| Spalva | Dev.3 | Pamatinė | Dev.4 juostos ašyje, ×5 |
| --- | ---: | ---: | ---: |
| Žalia | 0,052 / 1,280 / 0,009 | 0,052 / 1,280 / 0,009 | 0,262 / 6,400 / 0,045 |
| Geltona | 1,454 / 0,798 / 0,004 | 1,454 / 0,798 / 0,004 | 7,269 / 3,992 / 0,022 |
| Raudona | 1,375 / 0,018 / 0,016 | 1,375 / 0,000 / 0,069 | 6,875 / 0,000 / 0,345 |
| Balta | 1,552 / 1,694 / 1,929 | 1,552 / 1,694 / 1,929 | 7,758 / 8,469 / 9,647 |

**Kodėl 10 punktas PARTIAL.** Užduotyje prašoma ir 5 kartų emisijos, ir atpažįstamų spalvų. Abiejų per visą juostos plotį pasiekti nepavyko: lygi 5 kartų emisija žalią, geltoną ir raudoną paverčia balkšvomis. Todėl 5 kartai palikti juostos ašyje, o į kraštus emisija mažėja iki 1 karto, vidutiniškai apie 2,4 karto. Raudonos atspalvis pataisytas, kad nevirstų oranžine. Abu variantai greta:

| 3 m tamsoje | Dev.3 | Lygi 5 kartų emisija | Dev.4 |
| --- | ---: | ---: | ---: |
| Žalia | 130, 217, 72, sodrumas 67 %, skaistis 55 % | 230, 250, 195, sodrumas 22 %, skaistis 89 % | 199, 239, 152, sodrumas 37 %, skaistis 76 % |
| Geltona | 227, 195, 60, sodrumas 73 %, skaistis 56 % | 253, 245, 185, sodrumas 27 %, skaistis 90 % | 245, 228, 139, sodrumas 43 %, skaistis 77 % |
| Raudona | 229, 38, 27, sodrumas 88 %, skaistis 18 % | 255, 163, 158, sodrumas 38 %, skaistis 50 % | 251, 113, 116, sodrumas 55 %, skaistis 34 % |
| Balta | 225, 227, 228, sodrumas 1 %, skaistis 76 % | 251, 251, 252, sodrumas 0 %, skaistis 97 % | 242, 243, 243, sodrumas 1 %, skaistis 89 % |

|  | Dev.3 | Lygi 5 kartų emisija | Dev.4 |
| --- | --- | --- | --- |
| Žalia | ![Žalia, dev.3](../assets/renders/unity/v0.4.0-dev.4/glow_dark_green_dev3.webp) | ![Žalia, lygi 5 kartų emisija](../assets/renders/unity/v0.4.0-dev.4/glow_dark_green_flat5.webp) | ![Žalia, dev.4](../assets/renders/unity/v0.4.0-dev.4/glow_dark_green_dev4.webp) |
| Geltona | ![Geltona, dev.3](../assets/renders/unity/v0.4.0-dev.4/glow_dark_yellow_dev3.webp) | ![Geltona, lygi 5 kartų emisija](../assets/renders/unity/v0.4.0-dev.4/glow_dark_yellow_flat5.webp) | ![Geltona, dev.4](../assets/renders/unity/v0.4.0-dev.4/glow_dark_yellow_dev4.webp) |
| Raudona | ![Raudona, dev.3](../assets/renders/unity/v0.4.0-dev.4/glow_dark_red_dev3.webp) | ![Raudona, lygi 5 kartų emisija](../assets/renders/unity/v0.4.0-dev.4/glow_dark_red_flat5.webp) | ![Raudona, dev.4](../assets/renders/unity/v0.4.0-dev.4/glow_dark_red_dev4.webp) |

## Kaip tikrinta

| Rūšis | Kas tikra, kas imituota | Patikros | Rezultatas |
| --- | --- | --- | --- |
| Simuliacija | Tikras modulis. Rūda, kasėjai ir laikas imituoti | 260 iš 260, [core](../logs/IVR3/core-zip.log) | PASS |
| Izoliuotos žaidimo klasės | Tikros 1.00d žaidimo klasės ir failai, be veikiančio pasaulio | 80 iš 80, [native](../logs/IVR3/native-zip.log) | PASS |
| „Unity“ vaizdo ir garso laboratorija | Tikras modulis ir rinkinys, RTX 4090, tikri GPU kadrai ir garso išėjimas. Rūda ir laikas imituoti | 456 iš 456, 31 rinkinys | PASS |
| Garso tapatybė ir piktogramos | Įrašytas garsas ir kadrai palyginti su originalais | 5 būsenos, [identity](../logs/IVR3/identity-zip.log) ir 11 rūdų, [pixels](../logs/IVR3/pixels-zip.log) | PASS |
| Rido bandymas žaidime | Tikras pasaulis, mikseris, DLSS ir kiti modai | – | **NOT TESTED** |

- Iš viso 796 patikros 33 rinkiniuose, 0 klaidų. Kiekvienas rinkinys leistas du kartus: su paruoštais failais ir su failais, išskleistais iš galutinio ZIP. Lentelėje antrasis kartas.
- Ar patikros apskritai pastebi klaidas, patikrinta į modulį po vieną įrašius 23 skirtingas klaidas. Pastebėta 23 iš 23.
- Pirmasis dev.4 ZIP išlaikė visas tuometines patikras, bet vienos specialiai įrašytos klaidos jos nepastebėjo. Aiškinantis rasta ir tikra klaida prie milžiniškų telkinių. Paketas pakeistas dar prieš perduodant.
- 1274 saugomų failų sumos sutampa su padarytomis prieš darbą: originalai, ankstesni leidimai, įdiegtas dev.3 ir visi kiti modai.
- Statymas ant šešių pusių, atmetamas paprastas akmuo, įrašymas ir įkėlimas, taip pat receptas 1 „Copper Bar“ → 1 „Ore Monitor“ išbandyti su tikromis žaidimo klasėmis, bet ne pasaulyje.

## Našumas

- 100 matomų monitorių prie 4K kadro prideda 0,57 ms, 50 – 0,40 ms, 10 – 0,23 ms, 1 – 0,13 ms. Kontrolė be monitorių per visus paleidimus nukrypo iki 0,26 ms.
- LED animacijos 100 monitorių keičia kadro laiką 0,03 ms (ACTIVE) ir 0,21 ms (DEPLETED). Tai matavimo paklaidos dydžio skirtumai: ir vieno monitoriaus matavimas parodė iki 0,24 ms.
- Pats modas 100 budinčių monitorių pagrindinėje gijoje vidutiniškai užima 0,18 ms per kadrą. Miegant rūdos skaitymų, garsų ir ekranų yra 0.
- Vienu metu skamba ne daugiau kaip septyni garsai. Pastačius ir nuėmus 4000 monitorių, atmintyje nieko nelieka.

[Visi matavimai](STAGE_4_R3_PERFORMANCE.md). Ankstesnių etapų teiginys „0 baitų per kadrą“ rėmėsi skaitikliu, kuris visada rodo nulį. Matavimą pakeičiau. Tikras rezultatas geras: kol skaičiai nesikeičia, naujų objektų nesukuriama.

## Rido sprendimai

1. **LED spalvos.** Dabar juostos ašis 5 kartus ryškesnė, kraštai silpnesni ir spalvos atpažįstamos. Kitas variantas – lygi 5 kartų emisija, ryškesnė, bet balkšva. Rekomenduoju dabartinį.
2. **ACTIVE garsumas.** Šaltinis jau 100 %. Jei žaidime vis dar per tylu, pačią kopiją galima pagarsinti iki 6,9 dB be iškraipymo. Be Rido sutikimo to nedariau.
3. **Kasėjas, kuriam trūksta energijos.** Jis pats kas kelias sekundes sustoja ir vėl pradeda, todėl monitorius pakaitomis rodo geltoną ir žalią, o greičio nerodo. Taip veikė ir dev.3. Rodmuo teisingas, bet neramus. Galima trumpus sustojimus praleisti, tada sustojimas būtų pastebimas vėliau.

## Žinomos ribos

- Įkėlus pasaulį, monitorius toliau nei 35 m mirksi baltai, kol prieinama arčiau. Tada dirbančiam kasėjui greitis matuojamas apie 31 s.
- Kasėją paleidus iš naujo, ACTIVE rodoma iš karto, o greitis ir ETA apie 31 s lieka brūkšneliai. Prie daugelio kasėjų iki 65 s.
- Jei monitoriui miegant kasimo tempas pasikeitė, greitis taip pat matuojamas iš naujo.
- Ką tik grįžus, ekrane iki 1 s gali būti užrašas SCANNING, nors juostos jau rodo teisingą būseną. Prie milžiniško telkinio užrašas laikosi, kol jis perskaitomas.
- Trims ir daugiau kasėjų, stebimiems toliau nei 20 m, greitis gali skirtis iki 7,3 %.
- Telkinys, didesnis nei 65 536 kubai, rodomas kaip SCAN LIMIT. Kai pakrauta daugiau nei 1024 kasėjai, ACTIVE nerodoma.
- Palaikomas vietinis „Survival“ režimas.

## Ko laboratorija neįrodo

- Ar garsai pakankami tarp žaidimo mašinų. Tikro žaidimo mikserio laboratorijoje nėra.
- Kaip ryškumas ir blukimas atrodo Rido ekrane su DLSS ir PhoenixGlobalIllumination.
- Kaip greitai reaguojama tikrame pasaulyje, kur telkiniai, kasėjai ir segmentai kraunasi kartu.

## Ką dar reikia žinoti

- **Dvi naujos „Windows“ ugniasienės taisyklės.** Atminčiai matuoti naudotas „Unity“ kūrimo grotuvas per pirmus du paleidimus siuntė savo paieškos pranešimus į vietinį tinklą, o „Windows“ sukūrė dvi leidžiančias įeinančio ryšio taisykles failui build\ivr3\player-dev\oremonitorlab.exe. Tai buvo nenumatyta. Nuo tada grotuvas veikia tik šio kompiuterio viduje. Taisyklių nešalinau, nes tam reikia administratoriaus teisių ir Rido sutikimo. Moduliui jos nereikalingos.
- **Laboratorijos grotuvo užlūžimai.** Du bandymai baigdamiesi užlūžo jau įrašę rezultatus. Pakartoti nepavyko. Pats modas tuo metu buvo pašalintas, bet priežastis nenustatyta.
- **Trūkstami IV.R2 dokumentai.** IV.R2 ataskaitos, našumo ir priežasčių dokumentų nėra. Jų neatkūriau.

## Paketas ir apimtis

- [Ridas.OreMonitor-0.4.0-dev.4.zip](../releases/testing/v0.4.0-dev.4/Ridas.OreMonitor-0.4.0-dev.4.zip), 15 864 076 B, 11 failų viename Ridas.OreMonitor/1 aplanke
- ZIP SHA-256 3351C7C21B735B4BE42E1C5315794875A6EB0F08FC88FC8430F451ECACF4410E
- DLL SHA-256 75B8A11658A6EEFFBA9AB00EE90CC13F164EF83773874986C498EF3ED856DCC6
- [SHA256SUMS](../releases/testing/v0.4.0-dev.4/SHA256SUMS.txt) · [pakeitimai](../releases/testing/v0.4.0-dev.4/CHANGELOG.md) · [išskleistų failų sumos](../logs/IVR3/unpacked.sha256)
- Grįžti galima prie [dev.3](../releases/testing/v0.4.0-dev.3), žingsniai pateikti instrukcijos 9 skyriuje.

Nuo dev.3 skiriasi mod.config, DLL ir pagrindinis vaizdo bei garso rinkinys. Piktogramos, šriftas, perėjimo rinkinys ir meniu paveikslas tie patys. Testų ir redaktoriaus failų pakete nėra. Viešai neplatinta, garso teisės nepatvirtintos.

[V etapo projektas](design/STAGE_5_APPROVED_VISUAL_DESIGN.md) papildytas pagal užduoties 12 punktą. D3 žiedas, G1 grąžtas, laikrodis, telemetrija, papildomos šviesos ir išorinės nuostatos nepradėti.

## Tiksli bandymo instrukcija

Žemiau visas failo OWNER_INSTRUCTIONS_LT.md tekstas iš leidimo.

Privatus IV.R3 leidimas vietiniam „Survival“ režimui. Bandyk atskiroje pasaulio kopijoje. Garso licencijos viešam platinimui nepatvirtintos.

Prie kiekvieno bandymo parašyk PASS, FAIL arba NOT TESTED. Neatlikto bandymo nelaikyk pavykusiu. Vienas žaidimo blokas atitinka 1 m.

### 1. Įdiegimas

1. Uždaryk žaidimą. Bandomo pasaulio ir dabartinio modo kopijas pasidėk už „Mods“ ribų.
2. Iškelk iš „Mods“ visą aplanką Ridas.OreMonitor. Dabar jame yra dev.3 ir vienuolika nebereikalingų dev.1 failų OreMonitor\Ores\*.png. Versijų nesujunk ir seno aplanko nepalik „Mods“ kitu vardu, nes žaidimas jį ras.
3. Išskleisk Ridas.OreMonitor-0.4.0-dev.4.zip į %USERPROFILE%\AppData\Local\ProjectorGames\FortressCraftPhoenix\Mods. Turi atsirasti Ridas.OreMonitor\1\mod.config, o greta jo plugin_Ridas.OreMonitor.dll. ZIP kontrolinė suma yra SHA256SUMS.txt faile.
4. Paleisk žaidimą ir žurnale rask „[OreMonitor] Ridas 0.4.0-dev.4 registered“. Jei versija kita, bandymą sustabdyk.

Žurnalas: %USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log. Nusikopijuok jį prieš kitą žaidimo paleidimą, nes jis perrašomas.

### 2. Paleidimas

| Nr. | Ką daryti | Kas turi įvykti |
| --- | --- | --- |
| P1 | Pastatyk monitorių ant telkinio, kurį kasa dirbantis kasėjas. | Baltos juostos sekundę šviečia, sekundę ne, pradeda nuo šviesos. Rodoma SCANNING ir brūkšneliai, girdima darbo kilpa. Tai trunka apie 30 s, kartais iki minutės. |
| P2 | Lauk P1 pabaigos. | Vienu metu atsiranda žalios juostos, ACTIVE, likutis, BASE, procentai, greitis ir ETA. Žalios juostos su brūkšneliais šioje vietoje būtų klaida. |
| P3 | Pastatyk monitorių ant telkinio be kasėjo arba su išjungtu. | Balta 10 s, tada geltona PAUSED, 0 ir ∞. |
| P4 | Pastatyk monitorių prie dirbančio kasėjo ir maždaug po 15 s nutrauk jam energiją. | Per 1–2 s geltona PAUSED, 0 ir ∞. Greičio laukti nereikia. |

### 3. Kasėjo darbas

| Nr. | Ką daryti | Kas turi įvykti |
| --- | --- | --- |
| K1 | Nutrauk energiją arba pripildyk talpyklą. | Maždaug per 1 s geltona, 0 ir ∞. |
| K2 | Atkurk energiją. | Per 2–3 s iš karto ACTIVE, be balto SCANNING. Greitis ir ETA dar apie 30 s rodomi brūkšneliais, nes matuojami iš naujo. Taip ir turi būti. |
| K3 | Dviem kasėjais kask vieną telkinį ir vieną sustabdyk. | Lieka ACTIVE. Greitis sumažėja maždaug per minutę. |
| K4 | Kai rodomas greitis, dviem minutėms atidaryk pauzės meniu arba kitą langą. | Grįžus tas pats ACTIVE, greitis ir ETA. |

Jei kasėjui nuolat trūksta energijos, jis pats kas kelias sekundes sustoja ir vėl pradeda. Tada monitorius pakaitomis rodo geltoną ir žalią spalvą, o greitis lieka brūkšneliais. Taip veikė ir dev.3. Bandymams naudok kasėją, kuriam energijos pakanka. Jei norėtum, kad tokie trumpi sustojimai nebūtų rodomi, parašyk.

### 4. Garsas

Prieš bandymą paklausyk keturių failų iš assets\audio, kad atpažintum kiekvieną. Žaidime palik savo įprastą „Master Volume“ ir užsirašyk jo reikšmę.

| Būsena | Failas | Garsumas | Girdima iki | Kartojimas |
| --- | --- | ---: | ---: | --- |
| SCANNING | ZS_Active.wav | 100 % | 5 m | nuolat |
| ACTIVE | ZS_Active.wav | 100 % | 5 m | nuolat |
| PAUSED | GS_Paused.wav | 100 % | 20 m | kas 30 s |
| LOW RESOURCE | RS_LowResource.wav | 100 % | 20 m | kas 15 s |
| DEPLETED | BS_Depleted.wav | 100 % | 20 m | kas 5 s |

| Nr. | Ką daryti | Kas turi įvykti |
| --- | --- | --- |
| G1 | Prie ACTIVE stovėk 1 m, 3 m ir 5 m atstumu. | 1 m aiškiai girdima, 3 m tyliau, nuo 5 m tyla. |
| G2 | Klausyk, kai SCANNING keičiasi į ACTIVE. | Kilpa tęsiasi be pertrūkio. |
| G3 | Paklausyk PAUSED, LOW RESOURCE ir DEPLETED. | Kiekviena būsena turi savo garsą iš lentelės. Pirmas signalas suskamba iš karto, kiti pagal lentelę. |
| G4 | Žurnale rask eilutes „First sound“. | ACTIVE turi RF_Active, PAUSED – RF_Paused, LOW RESOURCE – RF_LowResource, DEPLETED – RF_Depleted. Tai tavo failų kopijos moduje. Visur „volume 1.000“, „playing True“, „mixer Gameplay“. |

Jei ACTIVE vis dar per tylus, parašyk. Šaltinio garsumas jau didžiausias, bet pačiame faile dar yra 6,9 dB atsargos.

### 5. Ekranas ir atstumas

Eik lėtai nuo 5 iki 45 m ir grįžk. Skaičiai apytiksliai, laboratorijoje išmatuoti su tavo vaizdo nuostatomis.

| Atstumas | Kiek šviesos lieka | Kas matoma |
| ---: | ---: | --- |
| iki 10 m | 100 % | aiškūs rodmenys |
| 15 m | 84 % | šiek tiek blankiau ir minkščiau |
| 20 m | 61 % | aiškiai blankiau, skaičiai lieti |
| 25 m | 39 % | skaičių beveik neįskaitysi |
| 30 m | 18 % | silpna šviesa |
| nuo 35 m | 0 % | juodas ekranas. Korpusas, stiklas ir LED juostos lieka |

| Nr. | Ką daryti | Kas turi įvykti |
| --- | --- | --- |
| E1 | Nueik iki 45 m. | Blunka tolygiai, be šuolių. Žurnale atsiranda „Display renderer off, 35 m or more from the camera“. |
| E2 | Pabūk toliau nei 35 m apie 5 min ir grįžk. | Juostos visą laiką tos pačios spalvos, nė akimirkai netampa baltos. Likutis iš karto naujas, BASE ta pati, greitis ir ETA per 1–2 s, prie labai didelio telkinio iki 3 s. Senų skaičių ir greičio šuolio nėra. |
| E3 | Nueik toli, kad vietovė išsikrautų, ir po 5 min grįžk. | Tas pats kaip E2. Juostos šviečia iš karto, antro paleidimo nėra. |
| E4 | Stebėk skaičių kaitą iki 10 m, iki 20 m ir iki 35 m. | Nauji skaičiai kas 1, 2 ir 5 s, kaita trunka 150 ms. |

### 6. LED juostos

Patogiausia nufilmuoti telefonu ir suskaičiuoti ciklus. Visos keturios juostos turi keistis kartu, taip pat ir toliau nei 35 m.

| Nr. | Būsena | Animacija | Patikra |
| --- | --- | --- | --- |
| L1 | SCANNING | balta 1 s, tamsu 1 s | 5 žybsniai per 10 s |
| L2 | ACTIVE | žalia tolygiai pritemsta iki 40 % ir vėl pašviesėja | 10 ciklų per 30 s |
| L3 | PAUSED | geltona tolygiai pritemsta iki 40 % ir vėl pašviesėja | 6 ciklai per 30 s |
| L4 | LOW RESOURCE | raudona 0,6 s, tamsu 0,6 s | 10 žybsnių per 12 s |
| L5 | DEPLETED | balta 0,25 s, raudona 0,25 s, be tamsos tarpe | 10 porų per 5 s |

L6. Įvertink ryškumą dieną ir tamsoje, su PhoenixGlobalIllumination modu ir be jo. Spalvos turi būti atpažįstamos: raudona neturi virsti oranžine, geltona ir žalia neturi virsti baltomis. Emisija 5 kartus stipresnė juostos viduryje, į kraštus ji silpnėja. Lygi 5 kartų emisija per visą plotį spalvas išblukina, abu variantai parodyti docs\STAGE_4_R3_GALLERY.html. Parašyk, kuris tau tinka.

L4 ir L5 greičiausiai pamatysi ant mažo telkinio. BASE yra kiekis statymo metu, todėl LOW RESOURCE įsijungia likus 5 % to kiekio. Likutį gali iškasti ranka. Sustojus kasėjui LOW RESOURCE lieka raudona, rodo 0 ir ∞. Iškasus viską rodoma DEPLETED ir „0 min“, o monitorius lieka vietoje.

### 7. Kas neturėjo pasikeisti

| Nr. | Patikra |
| --- | --- |
| N1 | Receptas: „Manufacturing Plant“, 1 „Copper Bar“ → 1 „Ore Monitor“. |
| N2 | Statymas ant visų šešių rūdos pusių, pasukimas ir nuėmimas. Paprastas akmuo atmetamas. |
| N3 | Teisinga rūda ir jos piktograma. „Crystal Deposit“ atitinka „Diamond“. |
| N4 | Išsaugojus ir įkėlus pasaulį, BASE ir telkinys tie patys. Įkeltas monitorius toliau nei 35 m mirksi baltai, kol prieini. Tada dirbančiam kasėjui greitį matuoja apie 30 s. |
| N5 | Keli monitoriai prie skirtingų telkinių vienas kitam netrukdo. |

### 8. Ką atsiųsti

- Bandymų numerius su PASS, FAIL arba NOT TESTED ir trumpą pastabą prie kiekvieno FAIL.
- Visas žurnalo eilutes su „[OreMonitor]“. Svarbiausios: „registered“, „First model in the scene“, „Start-up complete after“, „First sound“, „Display renderer off“.
- Vaizdo įrašą nuo pastatymo iki žalios spalvos ir įrašą einant nuo 5 iki 45 m.

### 9. Grįžimas prie ankstesnės versijos

1. Uždaryk žaidimą ir iškelk visą dev.4 aplanką Ridas.OreMonitor iš „Mods“.
2. Atkurk pasiliktą modo kopiją arba išskleisk ZIP iš releases\testing\v0.4.0-dev.3.
3. Grąžink pasaulio kopiją, padarytą prieš bandymą. Pasaulio su modo blokais neatidaryk visai be modo.
