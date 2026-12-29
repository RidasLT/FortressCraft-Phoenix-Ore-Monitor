# Ore Monitor · Ridas · 0.3.0-dev.4

**Eksperimentas vienam žaidėjui. Naudok naują, atskirą „Survival“ pasaulį.** Tikslas – patikrinti prietaiso išvaizdą, montavimą ir pakartotinį naudojimą. Žaidime ši versija dar neišbandyta. Skaičiai ekrane yra demonstraciniai.

## Įdiegimas

1. Uždaryk „FortressCraft Phoenix“. Šis paketas skirtas „Phoenix“ 1.00d Early Access, „Unity“ 6000.2.7f2 su HDRP ir Direct3D 12. Pakeitus žaidimo versiją suderinamumą reikės tikrinti iš naujo.
2. Išskleisk **Ridas.OreMonitor-0.3.0-dev.4.zip** į laikiną katalogą. Viduje turi būti vienas aplankas **Ridas.OreMonitor**. Jei Mods kataloge jau yra tokio paties pavadinimo aplankas, išsaugok jį atskirai ir nesuliek versijų.
3. Nukopijuok visą **Ridas.OreMonitor** aplanką į `%USERPROFILE%\AppData\Local\ProjectorGames\FortressCraftPhoenix\Mods\`. Patikrink galutinį kelią.

```text
%USERPROFILE%\AppData\Local\ProjectorGames\FortressCraftPhoenix\Mods\Ridas.OreMonitor\1\mod.config
```

Greta konfigūracijos turi būti `plugin_Ridas.OreMonitor.dll`, `Xml`, `BlockPreview` ir `OreMonitor`. Versija meniu yra **1**. Papildomas aplankas su ZIP pavadinimu sutrukdys aptikimui. Žaidimo diegimo kataloge nieko keisti nereikia.

4. Paleisk žaidimą pats. Kuriant naują bandomąjį pasaulį atverk modų valdymą, rask **Ore Monitor**, pasirink **1** ir įjunk. Jei žaidimas įspėja apie trečiosios šalies DLL, patvirtink tik tada, jei pasitiki šiuo paketu. Žaidimas gali įsiminti sprendimą pagal modo ID. Grįžk atgal, kad pasirinkimas būtų išsaugotas. Modifikuotai sesijai žaidimas gali riboti „Steam“ statistikos įrašymą.
5. Pradėk vietinį „Survival“ pasaulį. Ši versija į pasaulio duomenis įtraukia naują bloką ir daiktą, todėl pagrindinio pasaulio su ja neatidaryk. „Creative“, tinklo ir dedikuoto serverio bandymai nenumatyti.

## Pirmas patikrinimas

1. Gamybos stotyje (**Manufacturing Plant**, žaidimo receptų rinkinys **Manufacturer**) atverk **Consumables** arba ieškok **Ore Monitor**. Reikės **1 Copper Bar**. Rezultatas – **1 Ore Monitor**. Receptui nenumatyti tyrimai ar skenavimas. Įprastos pačios stoties veikimo sąlygos išlieka. Asmeniniame gamybos meniu recepto nebus.
2. Patikrink kiekį ir piktogramą. Inventoriuje turi matytis tamsus prietaisas oranžiniu rėmeliu bei žaliais indikatoriais. Modų sąraše atskiro paveikslėlio ši žaidimo versija nerodo.
3. Perkelk prietaisą į greitosios prieigos juostą ir pasirink jį. Nusitaikyk į atvirą vario rūdos sieną. **Vieną kartą paspausk statymo veiksmą**. Pagal pradinę valdymo schemą tai „Fire1“, o „Minecraft Mode“ sukeičia statymo ir kasimo veiksmus. Nelaikyk greitojo statymo. Gretimas langelis turi būti tuščias.
4. Apžiūrėk iš priekio, šono ir tamsoje. Turi matytis tvirtinimo plokštė prie paviršiaus, prietaiso storis, aštuonkampis korpusas, oranžinis apvadas, skaidrus stiklas, keturi žali indikatoriai ir įskaitomas **DEMO**. Visų rūdų ekrane liks tas pats vario pavyzdys. Kitų LED spalvų kadrai skirti tik atskiram „Unity“ bandymui.
5. Nusitaikyk į patį monitorių. Naudok įprastą **kasimo / bloko pašalinimo** veiksmą („Fire2“ pradinėje schemoje). Žaidimas išmeta vieną paimamą daiktą. Prieik, kad jį surinktum, ir patikrink kiekį. Kol guli ant žemės, daiktas gali turėti standartinį žaidimo modelį su pavadinimu. Įsitikink, kad vėl galima jį pastatyti ir kiekis nepadvigubėjo.
6. Tuo pačiu įrenginiu išbandyk viršų, apačią ir visas keturias šonines sienas. Kiekvieną kartą ekranas turi žiūrėti į išorę. Pamėgink statyti ant akmens, statybinės sienos ir mašinos. Prietaisas turi likti inventoriuje. Negalima pakeisti užimto bloko.
7. Pastatyk monitorių ir iš kitos pusės iškask atraminę rūdą. Patikrink, kad monitorius liko toje pačioje vietoje ir nepasikeitė jo kryptis. Išsaugok bandomąjį pasaulį, įkelk jį iš naujo su tuo pačiu modų rinkiniu ir pakartok patikrą. Nuimk likusį kabantį įrenginį ir surink jį.

**Sustok**, jei recepto nėra, po statymo dingo daiktas, atsirado papildoma kopija, įrenginys nematomas, pilkas, baltas ar ryškiai rožinis arba pasaulį įkeliant rodoma klaida. Prieš kitą paleidimą išsaugok ekrano kopiją ir atitinkamą žurnalo ištrauką. Užrašyk pusę, rūdos tipą ir inventoriaus kiekį prieš bei po veiksmo.

Žurnalas yra `%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log`. Ieškok `[OreMonitor]`, `Ridas.OreMonitor`, `[Modding]` ir pirmos su tuo susijusios klaidos. Sėkmingą pradinę registraciją žymi `registered`, modelio įkėlimą – `Verified HDRP/Lit`, priimtą statybos komandą – `Build accepted`. Tikrink ir patį vaizdą.

## Pašalinimas

Pirmiausia užbaik bandomąją sesiją su įjungtu modu. Jei norėsi grįžti į tą pasaulį, išsaugok jam tą patį paketą. Išjungus modą pasaulyje gali likti registracijos įrašų ir nežinomų daiktų. Neatidaryk jo be modo kaip įprasto pasaulio.

Modų valdyme išjunk **Ore Monitor** būsimiems bandymams. Uždaryk žaidimą. Perkelk tik `Mods\Ridas.OreMonitor` už Mods katalogo ribų. Palik išsaugojimus, kitus modus ir bendrą patvirtinimų failą nepakeistus. Jei anksčiau buvai atidėjęs kitą šio modo kopiją, ją gali grąžinti į ankstesnę vietą.
