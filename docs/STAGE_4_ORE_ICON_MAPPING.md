# Rūdos pavadinimai ir piktogramos

Šaltiniai – įdiegto Phoenix 1.00d TerrainData.xml, OreExtractor.ConvertToRawOre ir BaseScanner.TryGetOreChart. Įskiepis tikrina skaitinį tipą ir XML raktą. Pavadinimo raidžių dydis pritaikytas dev.5 ekranui. Klaustukas reiškia, kad šiam blokui savininkas nepateikė atskiros piktogramos.

| CubeType | Key | Name | Failas arba ženklas | Išvesties atitikmuo, jei keičiasi |
|---:|---|---|---|---:|
|84|IronOre|Iron Ore|Iron.png|1302|
|85|LithiumOre|Lithium Ore|Lithium.png|1303|
|86|GoldOre|Gold Ore|Gold.png|1304|
|87|CoalOre|Coal|Coal.png| |
|88|CopperOre|Copper Ore|Copper.png|1300|
|89|TinOre|Tin Ore|Tin.png|1301|
|90|ChromiumOre|Chromium Ore|Chromium.png| |
|91|MolybdenumOre|Molybdenum Ore|Molybdenum.png| |
|93|Magmacite|Magmacite|?| |
|94|Uranium|Uranium|?| |
|150|NickelOre|Nickel Ore|Nickel.png|1305|
|151|TitaniumOre|Titanium Ore|Titanium.png|1306|
|152|CrystalDeposit|Crystal Deposit|Diamond.png| |
|153|BiomassGrowth|Biomass|?| |
|170|EnrichedCoal|Enriched Coal|?| |
|171|InfusedCoal|Infused Coal|?| |
|610|ResinInfusedCoal|Resin-Infused Coal|?| |

152 turi IconName „Diamond Ore“, o BaseScanner jį vadina eCrystal. Todėl piktograma yra Diamond, užrašas CRYSTAL DEPOSIT. DiamondCrystal yra kito įrašo reikšmė. 153 IconName yra Emeralds. Jo Name yra Biomass. Pirmojo testo aptikta painiava ištaisyta. Atskiri anglies gaminiai netapatinami su natūralia anglimi. 92 yra SuperHardRock, išimtis palikta. Nežinomas arba neatitinkantis XML ID nepriimamas kaip nauja atrama.

Šie 17 įrašų neturi atskirų Values porūšių. Sparse yra, pavyzdžiui, 88 IconName dalis. Keičiantis sodrumui to paties bloko tipas ir piktograma išlieka. 1300–1306 neturi Voxel žymos. Jų T0–T5 reiškia apdorojimo pakopas, pvz., 1300 turi Raw, Treated, Processed, Refined, High-Grade ir Pure Copper Ore. Į telkinio vienetus jų neįtraukiame. Priimtino tvirtinimo nereikia suprasti kaip garantijos, kad konkretus blokas pasaulyje generuojamas ar iškasamas kiekvienu kasėju. Jei pirmas pilnas tyrimas randa vien nulius, rodoma UNAVAILABLE.

## Šaltinių ir kopijų patikra

Visi 11 pavadinimų ir didžiosios raidės sutapo. Failai aplanke assets/icons/ores/enhanced turi .webp plėtinį, tačiau visi vienuolika turi PNG antraštę, 1024 × 1024 RGBA, realų skaidrumą ir tarpinę alfą. ICC profilio nėra. Spalvas traktuojame kaip sRGB. Visiems šaltiniams atskirai užrašytos ribos, fonas, dalinai skaidrūs taškai ir išvesties failų dydis [icons.csv](../logs/IV/icons.csv).

Atskiri fono likučiai rasti toliau kaip 6 taškai nuo bet kurio alfa >30/255 taško kvadratinėje kaimynystėje. Didžiausia jų alfa 7/255. Daugiausia tokių taškų rasta Molybdenum (55 726). Valoma tik kopijoje. Arti kubo paliktos visos pusiau skaidrios briaunos. Kūno ribos siekia maždaug 914 × 948 taškus. Centravimas vienodais sveikųjų taškų poslinkiais kiekvienai ašiai, be tempimo ar spalvinimo. Mažinimas su iš anksto padauginta alfa ir Lanczos, įrašas PNG RGBA su sRGB žyma. Failai [256](../assets/icons/ores/runtime/256) ir [512](../assets/icons/ores/runtime/512) liko projekte.

Unity matavo 2 883 584 B ir 11 534 336 B išskleisto RGBA vienuolikai vaizdų. Rinkinyje tik 256 px PNG. Ekrano piktograma užima 204 × 204 taškus. Dekoduojama vieną kartą pagal naudojamą mineralą, laikoma bendroje CPU atmintyje. Saugojimui taikomas nenuostolingas PNG, trumpalaikė dekodavimo tekstūra sunaikinama. Mip lygiai priklauso galutiniam šviečiančiam ekranui, todėl būtent jie dalyvauja dev.5 atstumo filtravime.
