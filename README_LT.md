[English](README.md) | **Lietuvių**

![„Ore Monitor“ reklaminė iliustracija](images/banner.jpg)

# „Ore Monitor“ žaidimui „FortressCraft Phoenix“

**1.0.0 versija · GitHub Configurable Edition**

Projekto autorius – Ridas

**[Atsisiųsti 1.0.0 ZIP](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/download/v1.0.0/Ridas.OreMonitor-1.0.0.zip)** · [SHA-256](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/download/v1.0.0/SHA256SUMS.txt) · [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866160640)

Pritvirtinkite monitorių prie atviro rūdos paviršiaus, kad galėtumėte stebėti visą vientisą telkinį. Prietaisas veikia be išorinio maitinimo, rūdos nekasa ir aplinkiniams įrenginiams energijos netiekia.

[Diegimas ir atnaujinimas](INSTALLATION.md) · [Leidimo aprašas](RELEASE_NOTES.md) · [Paremti Ridą per „Ko-fi“](https://ko-fi.com/ridasprojects)

## Diegimas

Abiejų leidimų įskiepis vienodas. Galite keisti nustatymus ir WAV failus. Atnaujindama modą „Steam“ gali perrašyti vietinius pakeitimus.

Vienu metu naudokite vieną leidimą. Prenumeruokite modą „Steam Workshop“ arba uždarykite žaidimą, pasidarykite pasaulio atsarginę kopiją ir išskleiskite „GitHub“ ZIP į Mods aplanką. Failai turi būti tiesiogiai `%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\Ridas.OreMonitor\1` aplanke be papildomo poaplankio. Modų sąraše įjunkite „Ore Monitor“. Prieš atnaujinimą išsaugokite savo pakeistų failų kopijas.

## Pirmieji žingsniai

1. Recepto tyrimui reikia 25 tyrimo taškų ir 625 energijos vienetų.
2. Į maitinamą „Manufacturing Plant“ įdėkite 1 „Charged Lithium Coils“, 10 „Copper Wire“, 3 „Conductive PCB“, 1 „Power Core Discharger“, 1 „Copper Housing“ ir 1 „Power Storage Block“. Papildomo modulio nereikia. Vienu ciklu pagaminamas vienas monitorius.
3. Greitosios prieigos juostoje pasirinkite monitorių, nusitaikykite į atvirą rūdos paviršių, prie kurio pakanka vietos, ir spauskite „Build“. Skenavimas prasidės automatiškai.
4. Norėdami perkelti prietaisą, iškaskite patį monitorių ir pasiimkite grąžintą daiktą.

Angliškame žaidimo žinyne rasite montavimo instrukcijas ir indikatorių paaiškinimus.

![Gamybos recepto iliustracija](images/recipe.jpg)

Be pagreičio „Manufacturing Plant“ gamyba trunka 10 sekundžių, „Company Manufacturing Plant“ – 100 sekundžių. Reklaminė juosta ir recepto kortelė yra iliustracijos.

## Ekrano rodmenys

![„Ore Monitor“ LED indikatoriai](images/12_Multiple_Monitors.jpg)

*Reklaminė iliustracija. Raudoname skydelyje parašyta „STOPPED“. Žaidime sustojusią kasybą žymi geltona būsena PAUSED, o raudona spalva įspėja apie mažą rūdos likutį arba išsekusį telkinį.*

Kasybos pokyčius rodo animuotas LCD ekranas, keturios HDR juostos, aplinkos apšvietimas ir garsiniai signalai. Didysis skaičius žymi likusią rūdą. **BASE** yra pirmojo baigto skenavimo rezultatas. Procentai ir segmentinė juosta rodo, kiek pradinio kiekio liko. **LOSS / MIN** rodo kasybos greitį. Pagal jį ir likutį skaičiuojamas laikas iki išsekimo. Brūkšneliai reiškia, kad patikimų duomenų dar nepakanka.

| Būsena | Indikatorius | Reikšmė |
|---|---|---|
| SCANNING | Mirksi baltai | Renkami pradiniai duomenys. |
| ACTIVE | Pulsuoja žaliai | Nustatytas kasybos greitis. |
| PAUSED | Lėtai pulsuoja geltonai | Kasyba sustojo. Begalybės ženklas rodo, kad telkinys šiuo metu nesenka. |
| RESUMING | Kaitaliojasi balta ir žalia | Kasyba atsinaujino, rodmenys tikslinami. |
| LOW RESOURCE | Ryški ir blanki raudona | Liko ne daugiau kaip 5 % pradinio kiekio. |
| DEPLETED | Kaitaliojasi balta ir raudona | Telkinys išseko. |

Ekranas geriausiai matomas iš priekio. Toliau nei 10 m jis blėsta, o ties 35 m išsijungia. Indikatoriai lieka matomi. Gretimi monitoriai dalijasi ribotu aplinkos šviesų ir garso kanalų skaičiumi.

## Nustatymai

Uždarę žaidimą redaguokite `config.ini` šalia `mod.config`. Dešimtaines trupmenas rašykite su tašku. Paleiskite žaidimą iš naujo.

```ini
[Lighting]
RangeMultiplier=6.5
IntensityMultiplier=1.75

[LED]
EmissionMultiplier=4
```

| Parametras | Ribos | Poveikis |
|---|---|---|
| RangeMultiplier | 0.5–8 | Daugina pradinį 0,155 m šviesos nuotolį. Matomumas priklauso ir nuo paviršiaus. |
| IntensityMultiplier | 0–4 | Keičia korpuso ir aplinkos apšvietimą. Nulis išjungia vietines šviesas. |
| EmissionMultiplier | 0.25–4 | Nepriklausomai nuo aplinkos apšvietimo reguliuoja šviečiančių juostų ryškumą. |

Trūkstamoms ar netinkamoms reikšmėms taikomi numatytieji nustatymai. Galioja ir ankstesnės 0.7.0 versijos 1.1 daugiklis. Didesnis ryškumas kai kuriais HDRP ekspozicijos režimais mažina spalvų sodrumą. Geltonos šviesos pulso minimalaus ryškumo daugiklis ribojamas iki 1.1, o pikas išlieka nustatyto stiprumo.

## Pasirinktiniai garsai

Šalia `config.ini` galite sukurti aplanką `Audio`. Į jį įdėkite norimus failus ir iš naujo paleiskite žaidimą.

| Failas | Atkūrimas | Girdimumas |
|---|---|---|
| ZS_Active.wav | SCANNING, ACTIVE ir RESUMING, nuolat pirmyn ir atgal | 5 m |
| GS_Paused.wav | PAUSED, kas 30 sekundžių | 20 m |
| RS_LowResource.wav | LOW RESOURCE, kas 15 sekundžių | 20 m |
| BS_Depleted.wav | DEPLETED, kas 5 sekundes | 20 m |

Naudokite 16 bitų PCM RIFF WAV, 8 000–48 000 Hz, vieno arba dviejų kanalų, 0,1–60 sekundžių, iki 12 MiB kiekvienam failui. Du kanalai sujungiami į vieną. Trūkstant failo arba esant netinkamam formatui groja įtaisytas garsas. Pašalinę pakaitinį failą grąžinsite originalų garsą.

## Suderinamumas ir apribojimai

Ridas išbandė 1.0.0 vietiniame „Survival“ režime sistemoje „Windows“. Kelių žaidėjų režimas ir dedikuoti serveriai nepatikrinti. Pasirinkus daugiklį 4 nepavyko 61 laboratorinė vaizdo patikra, nes ryškias spalvas ir pulso fazes buvo sunkiau atskirti. Vadovaukitės būsenos užrašu arba sumažinkite daugiklį. Uždarant laboratoriją su 0.7.0 ir 1.0.0 versijomis pasirodė „Unity“ įspėjimas dėl atminties paskirstymo. Priežastis ir ilgalaikis poveikis nežinomi.
