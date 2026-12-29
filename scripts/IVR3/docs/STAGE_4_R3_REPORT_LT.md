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
|---:|---|---|---|---|
| 1 | Balta mirksi, kol duomenys tikrai paruošti | Paleidimas @START_ACTIVE@ s, o vėluojant įrodymams @START_LATE@ s. Visą laiką balta 1 s ir tamsu 1 s | PASS | NOT TESTED |
| 2 | Žalia kartu su greičiu ir ETA | Pirmame žaliame kadre visi skaičiai jau galutiniai, skirtumas 0 taškų | PASS | NOT TESTED |
| 3 | Kasėjo sustojimas pastebimas kaip anksčiau | Geltona, 0 ir ∞ per @STOP@ s | PASS | NOT TESTED |
| 4 | Kiekviena būsena groja savo failą | Įrašyto garso ir originalo sutapimas @IDENTITY_MIN@–1,0000 | PASS | NOT TESTED |
| 5 | Visi šaltiniai 100 % | Visų būsenų šaltinio garsumas 1,000 | PASS | NOT TESTED |
| 6 | Garsas silpnėja tolstant | Tiesiškai, nuo 5 m arba 20 m visiška tyla | PASS | NOT TESTED |
| 7 | Ekranas palaipsniui blunka ir liejasi | Su Rido vaizdo nuostatomis: @VIEW_OWN@ | PASS | NOT TESTED |
| 8 | Nuo 35 m rodmenys visiškai išjungti | Komponentas išjungtas kiekviename kadre nuo 35 m, šviesesnių taškų 0 | PASS | NOT TESTED |
| 9 | Penkios LED animacijos | Didžiausias nuokrypis nuo laiko @LED_ERROR@ ms, vienas kadras trunka 17 ms | PASS | NOT TESTED |
| 10 | Emisija 5 kartus stipresnė | Juostos ašyje lygiai 5,00 karto, krašte 1 kartas, vidutiniškai apie 2,4. Lygi 5 kartų emisija išblukina spalvas. Laukia Rido sprendimo | PARTIAL | NOT TESTED |
| 11 | Juostos matomos be Global Illumination | Matomos nuo 10 iki 120 m, su „Bloom“ ir be jo | PASS | NOT TESTED |
| 12 | Vaizdas, įrašai ir našumas išsaugoti | Korpusas, stiklas, tekstūros ir piktogramos tapatūs dev.3, 100 monitorių prideda @GRD100@ ms | PASS | NOT TESTED |

## Priežastys ir pataisos

- **Žalia be skaičių.** Kodas laikė monitorių pasiruošusiu, kai žinomas likutis ir matyti, kad kasėjas dirba. Greičio nereikalavo. Dabar SCANNING baigiasi tik turint visus duomenis, o juostos, būsena ir skaičiai pasikeičia tame pačiame kadre.
- **Tylu.** Šaltinių garsumas buvo 12–45 %, o tolstant dar mažėjo. Iš 3 m ACTIVE buvo 20 dB tylesnis už DEPLETED. Failai buvo priskirti teisingai. Dabar visi šaltiniai 100 %, o skirtingų monitorių aliarmai pradedami vienas po kito, kad kartu neiškraipytų garso.
- **Blukimo nematyti.** Šviesa mažinta per silpnai ir matuota prieš žaidimo spalvų apdorojimą. Iš 20 m Ridas matė dar @DEV3_20@ % ryškumo. Dabar kreivė skaičiuojama pagal tai, ką mato žaidėjas, o nuo 35 m rodmenų komponentas išjungiamas.
- **Blankios juostos.** Žalia juosta ekrane pasiekdavo 55 %, raudona 18 % didžiausio skaisčio. Dabar juostos ašyje emisija 5 kartus stipresnė.
- **Žalia nejuda.** Alsavimo animacija dar nebuvo sukurta. Dabar veikia visos penkios animacijos pagal vieną bendrą laikrodį.

Laboratorijos PASS nesutapo su žaidimu, nes bandymai tikrino ne tai, ką mato ir girdi žaidėjas. [Visa analizė](STAGE_4_R3_ROOT_CAUSE_ANALYSIS.md).

## Paleidimas

| Atvejis | Dev.3 | Dev.4 |
|---|---|---|
@READY_TABLE@

Niekada nerodomas spėjamas greitis ar ETA. Jei kasėjo būsenos neįmanoma nustatyti, monitorius lieka SCANNING. Miegant, pabundant ir vėl paleidus kasėją 10 s laukimas nekartojamas.

## Garsas

@SOUND_LEVELS@

Kaip ir prašyta, tai šaltinio garsumas, o ne esamos reikšmės padidinimas. ACTIVE kopija su dar III etape pridėtu +20,1 dB nekeista ir papildomai nestiprinta. Keli aliarmai vienu metu garso nebeiškraipo: 100 monitorių bandyme viršūnė @CROWD_PEAK@ dBFS. [Visi matavimai](STAGE_4_R3_AUDIO_VERIFICATION.md).

## Ekranas

Matomas ryškumas su Rido vaizdo nuostatomis, 80° matymo laukas, be artinimo. 100 % yra vidutinis ryškumas iš 5–10 m.

@VIEW_TABLE@

Blukimas nepriklauso nuo 1, 2 ir 5 s skaičių atnaujinimo. Einant nuo 5 iki 45 m ir atgal didžiausias pokytis tarp dviejų kadrų @WALK_STEP@ %, ties 35 m @WALK_CUT@ %. Grįžus po dešimties minučių tikras likutis rodomas po @JUMP_AMOUNT@ s, greitis ir ETA po @JUMP_RATE@ s, BASE ta pati. Įjungus ir išjungus GPU Resident Drawer rezultatai sutampa.

Tie patys GPU kadrai priartinti, kad būtų matyti skirtumas. Nieko nepiešta ir netamsinta ranka. Visi dešimt atstumų yra [galerijoje](STAGE_4_R3_GALLERY.html).

@VIEW_PICTURES@

## LED

@LED_TABLE_REPORT@

Visos keturios juostos viename kadre skiriasi iki @STRIPS@ %. Animacija tęsiasi ir tada, kai ekranas išjungtas. 40 % reiškia matomą šviesą: pačią emisiją tenka sumažinti iki 18 %, nes žaidimo spalvų kreivė tamsėjimą susilpnina.

**Emisijos reikšmės** (tiesinė RGB, „exposure weight“ 0):

@EMISSION_TABLE@

**Kodėl 10 punktas PARTIAL.** Užduotyje prašoma ir 5 kartų emisijos, ir atpažįstamų spalvų. Abiejų per visą juostos plotį pasiekti nepavyko: lygi 5 kartų emisija žalią, geltoną ir raudoną paverčia balkšvomis. Todėl 5 kartai palikti juostos ašyje, o į kraštus emisija mažėja iki 1 karto, vidutiniškai apie 2,4 karto. Raudonos atspalvis pataisytas, kad nevirstų oranžine. Abu variantai greta:

@COLOUR_TABLE@

@GLOW_PICTURES@

## Kaip tikrinta

@EVIDENCE_TABLE@

- Iš viso @TOTAL@ patikros @SUITES@ rinkiniuose, 0 klaidų. Kiekvienas rinkinys leistas du kartus: su paruoštais failais ir su failais, išskleistais iš galutinio ZIP. Lentelėje antrasis kartas.
- Ar patikros apskritai pastebi klaidas, patikrinta į modulį po vieną įrašius @MUTANTS_ALL@ skirtingas klaidas. Pastebėta @MUTANTS@.
- Pirmasis dev.4 ZIP išlaikė visas tuometines patikras, bet vienos specialiai įrašytos klaidos jos nepastebėjo. Aiškinantis rasta ir tikra klaida prie milžiniškų telkinių. Paketas pakeistas dar prieš perduodant.
- @PROTECTED@ saugomų failų sumos sutampa su padarytomis prieš darbą: originalai, ankstesni leidimai, įdiegtas dev.3 ir visi kiti modai.
- Statymas ant šešių pusių, atmetamas paprastas akmuo, įrašymas ir įkėlimas, taip pat receptas 1 „Copper Bar“ → 1 „Ore Monitor“ išbandyti su tikromis žaidimo klasėmis, bet ne pasaulyje.

## Našumas

@PERF_SHORT@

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
- Trims ir daugiau kasėjų, stebimiems toliau nei 20 m, greitis gali skirtis iki @RATE_FAR@ %.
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

- [Ridas.OreMonitor-0.4.0-dev.4.zip](../releases/testing/v0.4.0-dev.4/Ridas.OreMonitor-0.4.0-dev.4.zip), @ZIP_SIZE@ B, 11 failų viename Ridas.OreMonitor/1 aplanke
- ZIP SHA-256 @ZIP_SHA@
- DLL SHA-256 @DLL_SHA@
- [SHA256SUMS](../releases/testing/v0.4.0-dev.4/SHA256SUMS.txt) · [pakeitimai](../releases/testing/v0.4.0-dev.4/CHANGELOG.md) · [išskleistų failų sumos](../logs/IVR3/unpacked.sha256)
- Grįžti galima prie [dev.3](../releases/testing/v0.4.0-dev.3), žingsniai pateikti instrukcijos 9 skyriuje.

Nuo dev.3 skiriasi mod.config, DLL ir pagrindinis vaizdo bei garso rinkinys. Piktogramos, šriftas, perėjimo rinkinys ir meniu paveikslas tie patys. Testų ir redaktoriaus failų pakete nėra. Viešai neplatinta, garso teisės nepatvirtintos.

[V etapo projektas](design/STAGE_5_APPROVED_VISUAL_DESIGN.md) papildytas pagal užduoties 12 punktą. D3 žiedas, G1 grąžtas, laikrodis, telemetrija, papildomos šviesos ir išorinės nuostatos nepradėti.

## Tiksli bandymo instrukcija

Žemiau visas failo OWNER_INSTRUCTIONS_LT.md tekstas iš leidimo.

@INSTRUCTIONS@
