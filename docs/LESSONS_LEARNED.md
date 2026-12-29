# Pamokos

Projekto autorius: Ridas

Kas nepavyko, kodėl ir ką dabar darome kitaip. Šaltiniai – etapų ataskaitos ir priežasčių analizės.

## 0.3.0-dev.4: prietaisas žaidime nematomas

- **Kas atsitiko.** Ridas pastatė prietaisą, bet jo nesimatė ir negirdėjo. Statymas veikė.
- **Priežastis.** Žaidimas piešia per HDRP „GPU Resident Drawer“. Šiam režimui šešėliuoklis turi turėti `DOTS_INSTANCING_ON` variantus. Kuriant rinkinį Unity juos pagal numatytąjį nustatymą išmetė.
- **Kaip rasta.** Laboratorijoje įjungus GRD dev.4 prietaisas dingo, liko tik kontrolinis kubas ([vaizdas](images/defects/v0.3.0-dev.4-invisible.jpg)).
- **Pamoka.** Laboratorija turi naudoti tuos pačius žaidimo piešimo nustatymus. Rinkinio kūrimas dabar nutraukiamas, jei trūksta GRD variantų. Ataskaita: [STAGE_3_R2_REPORT_LT.md](STAGE_3_R2_REPORT_LT.md).

## 0.4.0-dev.3: laboratorijoje viskas praėjo, žaidime ne

Ridas matė: žalia juosta užsidegdavo anksčiau už skaičius, garsai labai tylūs, ekranas tolstant matomai neblunka, LED per blankios ir nejuda. Priežastys ([STAGE_4_R3_ROOT_CAUSE_ANALYSIS.md](STAGE_4_R3_ROOT_CAUSE_ANALYSIS.md)):

- **Blukimas** matuotas prieš žaidimo spalvų apdorojimą ir priartinančiu objektyvu. ACES suspaudžia šviesias spalvas, o akis tamsėjimą jaučia silpniau. Dabar matuojama po apdorojimo, žaidėjo kamera.
- **Garsas.** Bandymas tikrino, ar kilpa groja be tarpų, bet būsenų garsumo tarpusavyje nelygino. ACTIVE buvo 20 dB tylesnis už DEPLETED. Dabar visų būsenų šaltinis 100 % ir lyginamas lygis.
- **Paleidimas.** Bandymas tikrino 10 s trukmę, o žalia be greičio buvo laikoma teisinga. Dabar SCANNING baigiasi tik kai žinomi visi rodmenys.
- **LED.** Bandymas tikrino atspalvį, ne skaistį po spalvų apdorojimo. Dabar matuojama ašyje ir lyginama su ekranu.
- **Pamoka.** Bandymas turi tikrinti tai, ką mato ir girdi žmogus, o ne tik tai, kad kažkas veikia. Laboratorijos PASS nėra PASS LIVE.

## Greitis iš pavienių netekčių

0.4.0-dev.3 greitį skaičiavo iš pavienių rūdos netekčių. Su dviem kasėjais pirmas skaičius buvo iki 3 kartų per didelis. Dabar skaičiuojama tik iš pilnų maždaug 30 s kasėjo ciklų, priimami 29,6–30,6 s ciklai.

## PAUSED ir RESUMING šokinėjimas

Kasėjui trumpai trūkstant energijos, 0.4.0-dev.5 šokinėjo tarp PAUSED ir RESUMING. 0.5.0 RESUMING metu PAUSED įjungia tik po 8 s nepertraukiamo sustojimo arba iškart, jei kasėjas užsikimšęs ar pilnas.

## Raudona LED tapo oranžine

Žaidimo ACES kreivė stiprią grynai raudoną šviesą pasuka į oranžinę. Sumažinus emisiją (0,63), raudona 10 m atstumu tapo per blanki ir vis tiek oranžinė. 0.5.0 grąžino dev.5 emisiją (1,375; 0; 0,069): 5 % mėlynos tik emisijoje, medžiaga lieka #FF0000.

## Nereikalinga tekstūra rinkinyje

Pirmasis V etapo LCD rinkinys su Rido skydelio medžiaga įsitraukė 4096 × 2048 tekstūrą, kurios ekranas niekada nerodo: +10,7 MiB ir lėtesnis pirmas įkėlimas (138 ms). Dabar naudojama išvestinė medžiagos kopija su 4 × 4 laikikliu, o bandymas saugo, kad tekstūrų būtų mažiau nei 49 MiB.

## Dokumentai

IV.R2 etapas paliko tik eigą ir galeriją, be ataskaitos ir priežasčių. Teiginio „336 iš 336“ nebuvo galima susieti su reikalavimais. Dabar kiekvienas etapas baigiasi ataskaita su bandymų lentele, žurnalais ir būsenos žodžiais.
