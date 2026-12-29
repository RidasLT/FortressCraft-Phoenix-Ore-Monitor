# Ore Monitor · Ridas · 0.3.0-dev.5

**Eksperimentas vienam žaidėjui.** Svarbiausias klausimas – ar pastatytas prietaisas pagaliau matomas. Toliau tikrinamos tekstūros, ekranas, atstumo efektas ir garsai. Skaičiai ekrane pavyzdiniai. Bandyk tame pačiame bandomajame pasaulyje kaip su dev.4 arba naujame. Pagrindinio pasaulio su šia versija neatidaryk.

## Prieš įdiegiant: greita patikra su dev.4 (neprivaloma)

Taip tikrame žaidime pasitvirtintų, kodėl prietaiso nesimatė.

1. Dar su dev.4 įkelk bandomąjį pasaulį ir atsistok ten, kur stovi nematomas monitorius.
2. Pauzės meniu atidaryk **Settings → Graphics** (lietuviškai **Grafika**) ir ties **GPU Resident Drawer** pasirink **Off** (**Išjungta**). Pakeitimas galioja iškart.
3. Jei monitorius atsirado, priežastis patvirtinta. Grąžink **On** (**Įjungta**) ir uždaryk žaidimą.

## Įdiegimas

1. Uždaryk žaidimą.
2. Failų naršyklėje atidaryk `%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods`.
3. Aplanką `Ridas.OreMonitor` (jame dabar dev.4) perkelk į kitą vietą už Mods ribų ir pasilik. Jo prireiks, jei norėsi grįžti. Dviejų versijų failų nesuliek.
4. Išskleisk `Ridas.OreMonitor-0.3.0-dev.5.zip` ir jame esantį aplanką `Ridas.OreMonitor` nukopijuok į Mods. Turi gautis toks kelias:

```text
%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\Ridas.OreMonitor\1\mod.config
```

5. Paleisk žaidimą. Modų valdyme (**Mod Management**) turi būti **Ore Monitor**, versija **1**, aprašyme – **0.3.0-dev.5**. Naujame pasaulyje modą dar reikia įjungti, kaip darei su dev.4. Jei žaidimas vėl paklaus dėl trečiosios šalies kodo, patvirtink tik tada, jei pasitiki šiuo paketu.

Pirmą kartą siūlau bandyti išjungus kitus grafikos modus (Phoenix DLSS Enabler, Phoenix Global Illumination, Phoenix Fog Research). Kai viskas veiks, įjunk juos ir palygink.

## Bandymas

### 1. Ar prietaisas matomas

Jei bandomajame pasaulyje liko nematomų dev.4 prietaisų, įkėlus pasaulį jie turi pasirodyti patys. Jei neliko, pasigamink naują: **Manufacturing Plant**, **1 Copper Bar** → **1 Ore Monitor**. Pastatyk ant rūdos.

Turi matytis tamsaus metalo korpusas, nutrinti oranžiniai LED gaubtai, keturios žalios juostelės ir ekranas su **COPPER ORE**, **248,560 / 365,000** ir **DEMO**. Jei nieko nesimato, eik į skyrių „Jei vis tiek nesimato“.

### 2. Tvirtinimas

- Pastatyk po vieną ant viršaus, apačios ir visų keturių šonų. Galinė plokštė turi liestis su rūda, be tarpo ir nesmigdama į ją. Prietaisas užima beveik visą bloko plotį (0,98 m), o viršuje ir apačioje lieka po 12 cm rūdos, nes išlaikytos tavo modelio proporcijos.
- Ant šonų tekstas visada pastatomas tiesiai. Ant viršaus ir apačios jis atsisuka į tave. Nusitaikius į pastatytą prietaisą **R** pasuka jį po 90°.
- Ant paprasto akmens ar statybinio bloko statyti neturi leisti.

### 3. Ekranas

Skaityk iš 1–3 m. Perjunk žibintą (**L**: silpnas, vidutinis, stiprus, išjungtas) ir pažiūrėk, ar skaičiai lieka įskaitomi. Šviesoje stiklo įbrėžimai bus ryškesni, taip nupiešta tavo tekstūroje. Jei žibinto atspindys pataikys tiksliai į skaičius, šviesi dėmė dalį jų uždengs. Tada pasislink per pusę žingsnio.

### 4. Atstumas

Vienas blokas yra 1 m. Pasidėk žymes už 10, 20, 30 ir 40 blokų, lėtai nueik iki 45 ir grįžk. **Z** priartina vaizdą.

| Atstumas | Ekranas |
|---|---|
| iki 10 m | visiškai aiškus |
| 20 m | šiek tiek išlietas ir blankesnis |
| 30 m | labai išlietas, vos šviečia |
| nuo 40 m | visiškai tamsus |

LED juostelės ir korpusas nesikeičia. Neturi būti šuolių, mirgėjimo ar dvigubų raidžių.

### 5. Būsenos ir garsai

Nusitaikyk į monitorių iš arti. Prie taikiklio atsiras **DEMO: next state** ir klavišas (**E**, jei nekeitei veiksmo **Machine right action**, lietuviškai **Įrenginio dešinysis veiksmas**). Kiekvienas paspaudimas pereina į kitą būseną:

| Būsena | LED | Garsas | Girdimas iki | Kartojasi |
|---|---|---|---:|---|
| ACTIVE | žalia | ZS_Active | 5 m | be pertraukos |
| PAUSED | geltona | GS_Paused | 20 m | kas 30 s |
| LOW RESOURCE | raudona | RS_LowResource | 20 m | kas 15 s |
| DEPLETED | balta | BS_Depleted | 20 m | kas 5 s |

- Perjungus būseną senas garsas nutrūksta, naujas prasideda iškart. Nuėmus prietaisą garsas dingsta.
- Žalios būsenos garsas nustatytas tyliai (8 %). Klausyk iš 1–2 m.
- Patikrink, ar garsai klauso žaidimo garsumo: **Settings → Audio → Master Volume** (lietuviškai **Garsas → Bendras garsumas**). Ties 0 turi būti visiška tyla.
- Būsena neįrašoma. Iš naujo įkėlus pasaulį visi prietaisai vėl žali.

### 6. Nuėmimas ir įrašymas

- Nuimk prietaisą įprastu kasimo veiksmu ir surink. Turi grįžti lygiai vienas.
- Iškask rūdą už prietaiso. Jis turi likti savo vietoje, ta pačia kryptimi.
- Įrašyk pasaulį, išeik į meniu ir įkelk iš naujo. Padėtis ir kryptis turi išlikti.
- Nueik toliau nei 300 m ir grįžk. Prietaisas turi pasirodyti vėl, be antros kopijos.

## Jei vis tiek nesimato

1. Pauzės meniu **Settings → Graphics → GPU Resident Drawer** perjunk į **Off**. Užsirašyk, ar prietaisas atsirado, ir grąžink **On**. Taip paaiškės, ar priežastis tebėra šis piešimo režimas.
2. Uždaryk žaidimą ir iškart nusikopijuok `%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log`. Kitas paleidimas jį pakeis.
3. Žurnale ieškok `[OreMonitor]`:

| Eilutė | Ką reiškia |
|---|---|
| `Ridas 0.3.0-dev.5 registered` | įkelta ši versija, ne dev.4 |
| `Verified bundle, model, 4 displays, 4 sounds` | rinkinys tikras ir įkeltas |
| `Build accepted` | žaidimas priėmė statymą |
| `First model in the scene at …` | modelis scenoje. Eilutėje yra vieta, atstumas iki kameros ir piešimo režimas |
| `DEMO state …` | perjungta būsena |
| `Model disabled`, `Instantiate failed`, `Use failed` | klaida. Atsiųsk visą eilutę ir tai, kas po jos |

## Grįžimas į dev.4

Uždaryk žaidimą, `Ridas.OreMonitor` iš Mods perkelk šalin ir grąžink pasiliktą dev.4 aplanką. Pasaulio keisti nereikia, įrašymo formatas tas pats. Neatidaryk bandomojo pasaulio visai be šio modo, nes jame yra jo blokų ir daiktų.

## Ką atsiųsti

Užtenka trijų dalykų: ekrano nuotraukų (iš arti, iš 20–30 m ir su žibintu), `Player.log` ir trumpo atsakymo pagal šešis punktus viršuje – veikia, neveikia arba nebandyta. Jei garsas per tylus ar per garsus, parašyk, kuris ir kiek. Garsumai, atstumai ir ryškumas keičiami viename faile.

Garsų failų niekam neplatink, kol nepatvirtinta jų licencija.
