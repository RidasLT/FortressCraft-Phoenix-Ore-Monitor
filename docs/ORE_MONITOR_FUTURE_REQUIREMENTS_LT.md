# Ore Monitor · patvirtinti vėlesnių etapų reikalavimai

Išsaugota pagal Rido III.R1 užduotį. Šios funkcijos leidime 0.3.0-dev.4 neįgyvendintos. Reikės atskiro leidimo darbams.

- Ekrane rodyti rūdos tipą, sujungto telkinio likutį ir procentą, išgavimo spartą per minutę ir laiką iki išsekimo. Vieno bloko kiekio ar bendros visų telkinių sumos nelaikyti to telkinio atsargomis. Sustojus gavybai su teigiamu likučiu rodyti ∞, išsekus – 0.
- Balta šviečia pastoviai, kai telkinys išsekęs. Raudona mirksi sparčiau, kai liko daugiau nei 0 ir ne daugiau kaip 5 %. Žalia švelniai pulsuoja vykstant gavybai, geltona lėtai pulsuoja sustojus. Pirmenybę turi balta, paskui raudona, tada žalia arba geltona.
- Įjungimo animacija, ekrano skenavimo linija, tolygūs būsenų ir progreso juostos perėjimai.
- Labai silpnas indikatoriaus spalvos švytėjimas ant atramos maždaug 5–10 cm už prietaiso kraštų. Neapšviesti ekrano ir gretimų blokų. Išnykus atramai efektą išjungti. Pirmenybė vietiniam šešėliuoklio efektui.
- Erdvinis garsas su tolygiu slopinimu pagal atstumą. Žalios būsenos ZS_Active.wav tyliai kartojamas nuolat iki 5 m, pradinis lygis 8 %. Geltonos GS_Paused.wav kas 30 s, raudonos RS_LowResource.wav kas 15 s, baltos BS_Depleted.wav kas 5 s. Pastarųjų trijų pradinis lygis 20 %, atstumas iki 20 m. Saugoti originalus assets/audio/.
- Galutinis vieno prietaiso receptas yra 1 Charged Lithium Coil, 10 Copper Wire, 3 Fortified PCB, 1 Gold Foil, 1 Copper Housing ir 1 Power Storage Block MK1. Įrenginys veiks savarankiškai be išorinio maitinimo, įkrovimo ar baterijos keitimo. Bandomąjį vario receptą pašalinti iš viešo leidimo.
- Tyrimo atrakinimo tvarka nepatvirtinta. Laukiama Rido ekranvaizdžių apie Lithium Ore skenavimą, Research Station ir Laboratory. Iki tol tyrimo sąlygų nekurti.
- Tikėtina 10–50 įrenginių, praktinė riba apie 100. Pirmiausia įvertinti tikrą našumą žaidime, išlaikyti originalų modelį ir bendrus išteklius.
