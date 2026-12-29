# Ore Monitor 0.5.0 · Rido bandymas žaidime

> Kopija iš vietinio `releases/testing/v0.5.0/OWNER_INSTRUCTIONS_LT.md`. Pakeista tik tiek: asmeninis aplanko kelias pakeistas į `%LOCALAPPDATA%`. Originalas į leidimą neįkeltas, nes jame yra vartotojo vardas.

Privatus V etapo leidimas vietiniam „Survival“ režimui. Bandyk atskiroje pasaulio kopijoje. Garso licencijos viešam platinimui nepatvirtintos. Kūrėjo versijos nėra: tai vienintelis 0.5.0 failas.

Prie kiekvieno bandymo parašyk PASS, FAIL arba NOT TESTED. Neatlikto bandymo nelaikyk pavykusiu. Vienas žaidimo blokas atitinka 1 m. Svarbiausia šiame leidime: 3 skyrius (D3 žiedas ir G1 grąžtas), 4 skyrius (RESUMING su pertrūkiais), 5 skyrius (LED spalvos), 6 skyrius (aplinkos šviesa), 7 skyrius (žiūrėjimo kampas) ir 8 skyrius (DLSS ir GI).

## 1. Įdiegimas

1. Uždaryk žaidimą. Bandomo pasaulio ir dabartinio modo (dev.5) kopijas pasidėk už „Mods“ ribų.
2. Iškelk iš „Mods“ visą aplanką Ridas.OreMonitor. Versijų nesujunk ir seno aplanko nepalik „Mods“ kitu vardu, nes žaidimas jį ras.
3. Išskleisk Ridas.OreMonitor-0.5.0.zip į **%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods**. Turi atsirasti Ridas.OreMonitor\1\mod.config, o greta jo plugin_Ridas.OreMonitor.dll. Kontrolinės sumos yra SHA256SUMS.txt faile.
4. Paleisk žaidimą ir žurnale rask „[OreMonitor] Ridas 0.5.0 registered“. Jei versija kita, bandymą sustabdyk.
5. Toje pačioje vietoje turi būti „Verified bundle“ eilutė, kaip dev.5. Jei žurnale yra „Missing ore icon“, „LCD“ ar kita klaida su [OreMonitor], parašyk ją visą.

Žurnalas: %USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log. Nusikopijuok jį prieš kitą žaidimo paleidimą, nes jis perrašomas.

## 2. Paleidimas (kaip dev.5)

| Nr. | Ką daryti | Kas turi įvykti |
|---|---|---|
| P1 | Pastatyk monitorių ant telkinio, kurį kasa dirbantis kasėjas. | Baltos juostos sekundę šviečia, sekundę visiškai tamsios. Rodoma SCANNING ir brūkšneliai, girdima darbo kilpa. Tai trunka apie 30 s, kartais iki minutės. |
| P2 | Lauk P1 pabaigos. | Vienu metu atsiranda žalios juostos, ACTIVE, likutis, BASE, procentai, greitis ir ETA. |
| P3 | Pastatyk monitorių ant telkinio be kasėjo arba su išjungtu. | Balta 10 s, tada geltona PAUSED, 0 ir ∞. |

## 3. D3 žiedas, G1 grąžtas, laikrodis ir telemetrija

Patogiausia nufilmuoti telefonu iš 1–2 m.

| Nr. | Ką daryti | Kas turi įvykti |
|---|---|---|
| A1 | Žiūrėk į ACTIVE monitorių. | Aplink rūdos piktogramą žydras segmentuotas žiedas sukasi pagal laikrodžio rodyklę, vienas apsisukimas per 6 s. Pati piktograma nejuda ir nesikeičia. Statinio oktagono nebėra. |
| A2 | Toliau žiūrėk į ACTIVE. | Apačioje kairėje vietoj kirtiklio yra žydras grąžtas. Rėmas ir atramos stovi, sukasi tik vidinis grąžtas, apie vieną ciklą per sekundę. Laikrodžio rodyklė sukasi, telemetrijos žymės bėga į dešinę. |
| A3 | Nutrauk kasėjui energiją (PAUSED). | Grąžtas iškart sustoja ramybės padėtyje, laikrodis ir telemetrija sustoja. Žiedas toliau sukasi. |
| A4 | Atkurk energiją (RESUMING). | Grąžtas ir telemetrija vėl juda, laikrodžio rodyklė stovi (ETA „---“). Žiedas sukasi. |
| A5 | Pažiūrėk į SCANNING monitorių. | Žiedas sukasi, telemetrija bėga lėčiau, grąžtas stovi. |
| A6 | Pažiūrėk į DEPLETED monitorių (7 skyriaus pasaulio kopijoje). | Žiedas sustoja tame kampe, kuriame buvo, be šuolio. Grąžtas stovi. |
| A7 | Atsitrauk nuo 5 iki 35 m. | Laikrodis ir telemetrija nuo 8 iki 12 m tolygiai sustoja. Žiedas ir grąžtas lieka su ekranu iki 35 m, toliau ekranas juodas kaip dev.5. |
| A8 | Pastatyk 10 ar daugiau monitorių ir pasižiūrėk FPS. | FPS kritimo neturi būti matyti. Laboratorijoje 100 matomų monitorių 4K kadrą pailgina iki 0,4 ms daugiau nei dev.5. Su 1–50 monitorių skirtumas tokio pat dydžio kaip matavimo triukšmas. |

## 4. RESUMING su pertrūkiais

Bandymui reikia kasėjo, kuriam galima nutraukti ir vėl atkurti energiją (laidas, jungiklis ar baterija).

| Nr. | Ką daryti | Kas turi įvykti |
|---|---|---|
| R1 | Kai rodoma ACTIVE su greičiu, nutrauk energiją. | Per 1–2 s geltona PAUSED, lėtai „kvėpuoja“ (5 s ciklas), greitis 0, ETA ∞. |
| R2 | Atkurk energiją. | Per 1–3 s RESUMING: juostos baltai 250 ms, žaliai 250 ms. Greitis ir ETA „---“. Iki 5 m girdima ACTIVE kilpa. |
| R3 | Kol rodoma RESUMING, nutrauk energiją 3–7 s ir vėl atkurk. Pakartok kelis kartus. | Lieka RESUMING. PAUSED neturi pasirodyti. Pertrūkio metu grąžtas ir telemetrija stovi, užrašas lieka RESUMING. |
| R4 | Kol rodoma RESUMING, nutrauk energiją ilgiau nei 10 s. | Apie 8 s po sustojimo įsijungia PAUSED. |
| R5 | Atkurk energiją ir nieko nedaryk. | Po 30–40 s, ne vėliau kaip po minutės, juostos žalios ir „kvėpuoja“ (3 s ciklas). Ekrane ACTIVE, atsiranda greitis ir ETA. Garsas tęsiasi be pertrūkio. |
| R6 | Kai kasėjas pilnas arba užsikimšęs, pažiūrėk į monitorių. | PAUSED iškart, be 8 s laukimo. |
| R7 | Žurnale rask eilutes „State“. | Pvz. „State PAUSED -> RESUMING“, „State RESUMING -> ACTIVE“ su laiku. Atsiųsk jas visas. |

## 5. LED juostos ir spalvos

Visos keturios juostos turi keistis kartu.

| Nr. | Būsena | Animacija | Patikra |
|---|---|---|---|
| L1 | SCANNING | balta 1000 ms, OFF 1000 ms | 5 žybsniai per 10 s, OFF visiškai tamsi |
| L2 | ACTIVE | žalia „kvėpuoja“, 3000 ms ciklas | 10 ciklų per 30 s |
| L3 | PAUSED | geltona „kvėpuoja“, 5000 ms ciklas | 6 ciklai per 30 s |
| L4 | LOW RESOURCE | raudona 600 ms, tamsiai raudona 600 ms | 10 žybsnių per 12 s, tamsiai raudona dar šiek tiek šviečia |
| L5 | RESUMING | balta 250 ms, žalia 250 ms | 10 porų per 5 s, tamsos tarpe nėra |
| L6 | DEPLETED | balta 250 ms, raudona 250 ms | 10 porų per 5 s, tamsos tarpe nėra |

L7. **Spalvos.** Dieną ir tamsoje: raudona turi būti raudona, ne oranžinė; geltona ir žalia neturi virsti baltomis; tarpinių spalvų (pvz., oranžinės tarp raudonos ir geltonos) būti neturi. Jei raudona tau atrodo oranžinė ar per blanki, nufilmuok ir parašyk, kokiu atstumu ir su kokiu apšvietimu.

L8. **OFF fazė.** Tamsioje vietoje prieik prie SCANNING monitoriaus 1–2 m atstumu. OFF fazėje juostos visiškai tamsios, be švytėjimo ir be „uodegos“.

## 6. Aplinkos šviesa

Geriausia tamsoje (naktį ar požemyje), monitorius ant rūdos sienos ar grindų.

| Nr. | Ką daryti | Kas turi įvykti |
|---|---|---|
| S1 | Pažiūrėk į paviršių aplink monitorių. | Prie kiekvienos iš keturių juostų ant paviršiaus matyti silpna tos pačios spalvos šviesa, apie 5–10 cm. Toliau ji išnyksta. Už monitoriaus šviesos nėra. |
| S2 | Stebėk šviesą kelis ciklus. | Ji keičiasi kartu su juostomis: žalia „kvėpuoja“, SCANNING OFF fazėje visai užgęsta, RESUMING ir DEPLETED mirksi kartu. |
| S3 | Pastatyk 12 ar daugiau monitorių ir vaikščiok tarp jų. | Šviesą turi artimiausi 10. Perėjimai tarp monitorių sklandūs, be mirgėjimo. FPS nekrenta. |
| S4 | Nuimk bloką, ant kurio stovi monitorius, arba nueik toliau nei 35 m. | Šviesa ant paviršiaus išsijungia. |

## 7. LCD žiūrėjimo kampas ir atstumas

| Nr. | Ką daryti | Kas turi įvykti |
|---|---|---|
| V1 | Žiūrėk į ekraną tiesiai, tada eik į šoną. | Tiesiai pilnas ryškumas, 60° kampu apie pusė, beveik iš šono ekranas beveik tamsus. Korpusas ir LED juostos nekinta. |
| V2 | Nueik iki 45 m ir grįžk. | Blunka tolygiai kaip dev.5. Nuo 35 m ekranas juodas. Grįžus rodmenys, žiedas ir grąžtas vėl matomi. |

## 8. DLSS ir PhoenixGlobalIllumination: NOT TESTED

Laboratorijoje DLSS ir PhoenixGlobalIllumination modo paleisti negalima, todėl jų suderinamumas NOT TESTED. Modas nepriklauso nuo GI modo ir nekeičia DLSS ar HDRP nustatymų. Patikrink:

| Nr. | Ką daryti | Kas turi įvykti |
|---|---|---|
| X1 | Su savo įprastu DLSS nustatymu žiūrėk į ACTIVE monitorių iš 1–3 m. | Žiedas ir grąžtas aiškūs, be mirgėjimo ir dvigubų kontūrų. LED OFF fazė be „uodegos“. |
| X2 | Tą patį pakartok su įjungtu PhoenixGlobalIllumination. | Aplinkos šviesa ant paviršiaus matoma, be mirgėjimo ir be šviesos „nutekėjimo“ už monitoriaus. |
| X3 | Jei kas nors iš X1–X2 netvarkoje, išjunk tik DLSS, paskui tik GI ir pakartok. | Parašyk, su kuriuo nustatymu problema matoma, ir atsiųsk vaizdo įrašą. |

## 9. Kas neturėjo pasikeisti

| Nr. | Patikra |
|---|---|
| N1 | Receptas: „Manufacturing Plant“, 1 „Copper Bar“ → 1 „Ore Monitor“. Inventoriaus ir meniu piktogramos tos pačios. |
| N2 | Statymas ant visų šešių rūdos pusių, pasukimas ir nuėmimas. Paprastas akmuo atmetamas. |
| N3 | Teisinga rūda ir jos piktograma (dabar mažesnė, žiedo viduje). |
| N4 | Išsaugojus ir įkėlus pasaulį, BASE ir telkinys tie patys. |
| N5 | Garsai ir jų atstumai kaip dev.5. LOW RESOURCE nuo 5 % BASE, DEPLETED kaip dev.5. |

## 10. Ką atsiųsti

- Bandymų numerius su PASS, FAIL arba NOT TESTED ir trumpą pastabą prie kiekvieno FAIL.
- Visas žurnalo eilutes su „[OreMonitor]“.
- Vaizdo įrašą A1–A4 (žiedas ir grąžtas), R3 (pertrūkiai RESUMING metu), S1–S2 (aplinkos šviesa tamsoje) ir X1.

## 11. Grįžimas prie dev.5

1. Uždaryk žaidimą ir iškelk visą 0.5.0 aplanką Ridas.OreMonitor iš %LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods.
2. Atkurk pasiliktą dev.5 aplanko kopiją arba išskleisk releases\testing\v0.4.0-dev.5\Ridas.OreMonitor-0.4.0-dev.5.zip į tą patį „Mods“ aplanką.
3. Žurnale turi būti „[OreMonitor] Ridas 0.4.0-dev.5 registered“.
4. Jei reikia, grąžink pasaulio kopiją, padarytą prieš bandymą. Įrašų formatas nepakeistas, todėl 0.5.0 pasaulis atsidaro ir su dev.5. Pasaulio su modo blokais neatidaryk visai be modo.
