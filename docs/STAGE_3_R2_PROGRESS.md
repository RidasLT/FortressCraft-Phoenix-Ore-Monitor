# III.R2 · Ridas.OreMonitor · 0.3.0-dev.5 · eiga

**Etapas baigtas laboratorijoje. READY FOR OWNER LIVE TEST.** Žaidimas nepaleistas, todėl nė viena eilutė nereiškia PASS LIVE. „Lab“ – atskiras „Unity“ 6000.2.7f2 grotuvas su žaidimo HDRP nustatymais, RTX 4090, Direct3D 12, tikrinamas išskleistas galutinis paketas.

[Ataskaita](STAGE_3_R2_REPORT_LT.md) · [Galerija](STAGE_3_R2_GALLERY.html) · [Bandymo instrukcija](../releases/testing/v0.3.0-dev.5/OWNER_INSTRUCTIONS_LT.md)

| Etapas | Lab | Žaidime | Kas patikrinta |
|---|---|---|---|
| R2.1 Nematomas prietaisas | **PASS** | NOT TESTED | Priežastis įrodyta vieno kintamojo bandymu. dev.5 abiem piešimo režimais užima tą patį plotą |
| R2.2 Tvirtinimas ir dydis | **PASS** | NOT TESTED | 24 padėtys, tarpas 0,000 mm, telpa langelyje, tekstas atsisuka į žaidėją (4 iš 4) |
| R2.3 Nuosavos tekstūros | **PASS** | NOT TESTED | 25 failai patikrinti, palyginta su „Blender“ etalonu iš nepakeistų failų |
| R2.4 DEMO ekranas | **PASS** | NOT TESTED | Įskaitomas iš 1,2–3 m, taip pat su žibintu (3 iš 3) ir sumažinta raiška (9 iš 9) |
| R2.5 Ekranas pagal atstumą | **PASS** | NOT TESTED | 5–50 m be šuolių ir mirgėjimo, 40 m visiškai tamsus (7 iš 7) |
| R2.6 LED ir garsas | **PASS** | NOT TESTED | Garsas 19 iš 19, LED spalvos 8 iš 8, LED iš toli 3 iš 3 |
| R2.7 Piktograma | **PASS** | NOT TESTED | Nupiešta iš galutinio rinkinio, 64 × 64 RGBA, žaidimo įkėliklis ją perskaito |
| R2.8 Našumas, paketas, instrukcijos | **PASS** | NOT TESTED | Sutartys 44 iš 44, valymas 7 iš 7, našumas 6 iš 6, kontrolinės sumos sutampa. Visi bandymai pakartoti su ZIP iš `releases` (`logs/R2/published-*.log`) |

Su dev.4 savininkas žaidime patvirtino registraciją, receptą, statymą ant rūdos, atmetimą ir nuėmimą. Šios dalys nepakeistos, su dev.5 jas reikia pakartoti.

## Kodėl prietaiso nesimatė

Žaidimas piešia per HDRP „GPU Resident Drawer“. Šiam režimui šešėliuoklis turi turėti `DOTS_INSTANCING_ON` variantus. dev.4 rinkinys turi savo „HDRP/Lit“ kopiją, o ją kuriant „Unity“ tuos variantus pagal numatytąjį nustatymą (`m_BrgStripping = 0`) pašalino. Objektas scenoje buvo, bet vaizdo plokštė jo nepiešė ir klaidos nerašė.

| Rinkinys | Variantai | Režimas išjungtas | Režimas įjungtas (kaip žaidime) |
|---|---|---:|---:|
| dev.4, originalus | pašalinti | 70 233 px | **0 px** |
| dev.4 turinys, perkurtas su žaidimo HDRP nustatymais | pašalinti | 70 233 px | **0 px** |
| Tas pats, pakeistas tik šis nustatymas | palikti | 70 233 px | **70 233 px** |
| **dev.5, galutinis paketas** | palikti | 67 819 px | **67 819 px** |

Kūrimas nutrūksta, jei kurio nors praėjimo variantų trūksta.

## Sprendimai

- Vienas objektas su keturiomis dalimis (korpusas, stiklas, ekranas, LED) ir 7 atskiromis medžiagomis. Geometrija ta pati: 23 398 trikampiai, didžiausias padėties skirtumas nuo FBX 0,0001 mm.
- `LODGroup` saugo prietaisą nuo žaidimo taisyklės slėpti viską, kas mažiau nei 1 % ekrano aukščio. Bandyme be jos LED dingo tarp 45 ir 60 m, su ja matomi ir iš 120 m.
- „Substance Painter“ naudojo savo UV išklotinę, kuri nesutampa su FBX. Ji atkurta iš savininko `.spp` ir pritaikyta kiekvienam trikampiui.
- Ekrano ir LED paviršius visiškai matinis. Su eksportuotu glotnumu žibintas skaičius nublukindavo (kontrastas 1,1–2,5, dabar bent 3,7).
- Žaidimas mažina vaizdo raišką ir ją atkuria STP metodu. Pirmasis liejimo variantas tada rodė dvigubas raides (iki 5,5 karto aštresnius kraštus), šešėliuoklis pataisytas (iki 1,1 karto).
- Garsą groja 7 bendri šaltiniai. Prietaisas savo „AudioSource“ neturi.
- ZS_Active buvo apie 20 dB tylesnis už kitus garsus, mono kopija pagarsinta 20,1 dB.
- DEMO būsenas perjungia žaidimo „Interact“ veiksmas (numatytasis klavišas E). Valdiklis yra viename faile `src/OreMonitorDemo.cs`, būsena neįrašoma.
- Įrašymo formatas nepakeistas. dev.4 įrašai atsidaro su dev.5 ir atvirkščiai.

## Kas neišbandyta

- Viskas pačiame žaidime, taip pat tikro pasaulio įkėlimas ir kadrų dažnis.
- Veikimas kartu su DLSS Enabler, Global Illumination ir Fog Research.
- Garsų licencija nepatvirtinta, viešai platinti negalima.

## Pakeitimai anksčiau buvusiuose failuose

Iš 476 pradžioje užfiksuotų failų 448 nepakeisti, tarp jų visi originalūs modeliai, tekstūros, garsai, „Painter“ projektas ir ankstesni leidimai. Pakeista:

- įskiepio kodas ir jo kūrimo failai `src`;
- „Unity“ projekto `GraphicsSettings.asset` ir `QualitySettings.asset`;
- dešimt III.R1 redaktoriaus failų **perkelta** (ne ištrinta) iš `unity/OreMonitorAssetProject/Assets/Editor` į `unity/OreMonitorAssetProject/Archive~/R1/Editor`.

Pilna atsarga yra `backups/R2`.
