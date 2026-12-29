# IV.R1 · Matavimai iš dev.2 ZIP

2026-12-28 · i9-10900K, RTX 4090 24 GB, 63,9 GiB RAM, Windows 11 Pro. Unity 6000.2.7f2, HDRP 17.2.0, D3D12. Šaltiniai – [simuliacija](../logs/IVR1/core-zip.log), [vietinės klasės](../logs/IVR1/native-zip.log), [4K laboratorija](../logs/IVR1/perf-zip.log). Tikras žaidimo pasaulis NOT TESTED.

## Paleidimas ir reakcija

Simuliacija naudoja tikrą išarchyvuoto įskiepio planuoklį ir atminties blokus. 60 modeliuojamų kadrų per sekundę. Skiriamas rodmenų gavimo laikas nuo darbo nustatymo ir greičio istorijos. Rodmenims nėra priverstinio 10 ar 15 s laukimo.

| Scenarijus | Iki pirmos visos sumos |
|---|---:|
| 1, 10, 50 ir 100 stebėtojų viename 16 blokų telkinyje | po 1 kadrą |
| 1, 10, 50 ir 100 atskirų 16 blokų telkinių | 1, 1, 4 ir 6 kadrai visai grupei |
| 40 000 blokų, 2 621 400 000 vnt. | 79 kadrai, apie 1,32 s modelio laiko, 16,712 ms realaus testo vykdymo |
| 40 000 blokų grandinė, bandymo riba 64 žingsniai kadrui | 1 251 kadras, 20,85 s. Ties 15 s dar nebuvo išgalvotos sumos |

40 000 blokų atvejis naudojo 134 400 skaitymų, daugiausia 1 024 žingsnius per kadrą. Įrašas 759 B, jau suspausto įrašo rašymas į atmintį 0,001 ms, perskaitymas ir atkūrimas 3,093 ms. Tai ne fizinio disko ar pirmo glaudinimo sparta. Apklausos bendras tikslas 0,85 ms kadrui, stabdoma tarp darbų. Vienas veiksmas, gijos pristabdymas ar atminties tvarkymas gali jį viršyti. 120 s mažų telkinių kilpoje didžiausia užfiksuota reikšmė 783,8 µs 50 atskirų telkinių bandyme. Kitame pradiniame bandyme užfiksuota ir [1,681 ms](../logs/IVR1/core-alpha.log).

| Kamera | Periodas | Per 60 s | Startas | Paskutinis sustojimas | Atsigavimas |
|---|---:|---:|---:|---:|---:|
| 5 m | 1 s | 60 | 0,9 s | 0,9 s | 0,9 s |
| 15 m | 2 s | 30 | 1,9 s | 1,9 s | 1,9 s |
| 30 m | 5 s | 12 | 4,9 s | 4,9 s | 4,9 s |
| ≥40 m | miegas | 0 | – | – | tik priartėjus |

Signalai keisti 0,1 s po periodų ribos ties 0,1, 70,1 ir 80,1 s. Tai vienos pasirinktos fazės imtys, ne realaus žaidimo delsos garantija ar atsitiktinių bandymų vidurkis. Vietinių OreExtractor laukų bandyme pilna saugykla ir antro kasėjo galios netektis duoda PAUSED per tą pačią sėkmingą apklausą. Iki atskiro mažo telkinio be kasėjo pauzės reikia dviejų nepakitusių intervalų ir bent 2 s. Dideliuose telkiniuose ir stringant segmentams intervalas gali pailgėti.

## Bendri stebėtojai ir miegas

[GRID eilutės](../logs/IVR1/core-zip.log) matuoja 3 600 kadrų po parengimo su nekintančiais 16 blokų telkiniais. Lentelėje vidutinė pagrindinės gijos trukmė µs/kadrui. Kiekvienoje poroje pirmas skaičius yra atskiri telkiniai, antras – vienas bendras.

| Kiekis | 5 m | 15 m | 30 m | 40 m |
|---:|---:|---:|---:|---:|
| 1 | 0,129 / 0,128 | 0,116 / 0,119 | 0,110 / 0,110 | 0,077 / 0,082 |
| 10 | 0,794 / 0,300 | 0,655 / 0,286 | 0,571 / 0,279 | 0,376 / 0,218 |
| 50 | 4,259 / 0,990 | 3,203 / 0,970 | 2,582 / 0,963 | 1,370 / 0,728 |
| 100 | 9,952 / 0,997 | 8,761 / 0,988 | 3,018 / 0,986 | 1,146 / 0,866 |

- 100 atskirų telkinių skaitymų skaičius artėjant miego ribai mažėjo nuo 492 000 iki 246 000, 98 400 ir 0. Bendram telkiniui atitinkamai 4 920, 2 460, 984 ir 0. Prie 5 m vienas bendras stebėjimas sumažino skaitymų skaičių 99 %.
- Visose GRID imtyse po parengimo užregistruota 0 B paskyrimų ir 0 Gen0 surinkimų. Čia nėra Unity grafikos, tikro registro konkurencijos, naujų skaičių formatavimo ar išsaugojimo.
- 5 ir 25 m prietaisų pora naudojo vieną stebėtoją. Atitraukus artimąjį liko du atnaujinimai per 10 s. Abiem užmigus 600 kadrų nebuvo skaitymų. Priartėjus iškart patvirtintas naujas 2 000 likutis iš BASE 9 000, be greičio šuolio. 120 ribos kirtimų per 2 s ir paskutinė patikra sukėlė 9 apėjimus, 63 skaitymus. Kartotiniai pažadinimai sujungiami per 0,25 s.

## GPU ir pagrindinė gija

Izoliuotas 3840 × 2160 HDRP grotuvas. Tas pats apšviestas 100 blokų fonas, 8 kaitaliojamos poros po 16 kadrų. Skirtumui naudojama porų mediana. Camera.Render ir vieno taško ReadPixels sinchronizuoja CPU su GPU. Rodomas bendras sinchronizuotas laikas. Atskiro GPU branduolio ar viso žaidimo kadro laikas neišmatuotas. Kontrolinis skirtumas be prietaisų +0,06 ms su GRD ir 0,00 ms be jo.

| Kiekis | GRD priedas / visas kadras, ms | Be GRD priedas / visas, ms | Rodmenų tekstūros, MiB |
|---:|---:|---:|---:|
| 1 | 0,16 / 4,05 | 0,10 / 4,12 | 4,12 |
| 10 | 0,16 / 4,10 | 0,17 / 4,17 | 41,25 |
| 50 | 0,36 / 4,50 | 0,62 / 4,57 | 206,25 |
| 100 | 0,53 / 4,45 | 0,84 / 4,87 | 412,50 |

[Dev.1 etalonas](../logs/IV/perf-zip.log) buvo +0,39 ms už 50 ir +0,56 ms už 100 su GRD. Pokyčiai nedideli lyginant su sklaida. Dev.2 100 prietaisų vidurinė pusė +0,47–0,53 ms, kandidatas +0,34 ms, [papildomas VRAM matavimas](../logs/IVR1/perf-vram.log) +0,62 ms. Ankstesnė apie 0,3 ms vien vaizdo orientacinė reikšmė viršyta. Rinkinio patikra ir įkėlimas 63 ms, modelio sukūrimas 0,8 ms, pirmas kadras 12 ms. Dalijamų tekstūrų prieaugis apie 44 MB.

### Skaitinių perėjimų apkrova

120 modeliuojamų kadrų po 1/60 s. Kiekvieno atskiro ekrano rodmuo pakeistas du kartus, po vieną kartą per sekundę, iki dviejų naujų įkėlimų per kadrą. Įtraukti 150 ms GPU perėjimai. Pirmoje lentelėje buvo matuojamas stabilus ekranas.

| Kiekis | Pakeitimų | Atnaujinimo CPU vid. / P95 / maks., ms | Visas sinchronizuotas kadras mediana / P95, ms | GC0 |
|---:|---:|---:|---:|---:|
| 1 | 2 | 0,077 / 0,049 / 5,070 | 4,022 / 5,033 | 0 |
| 10 | 20 | 0,570 / 2,898 / 5,695 | 4,097 / 7,324 | 2 |
| 50 | 100 | 1,926 / 3,023 / 4,038 | 6,938 / 7,865 | 0 |
| 100 | 200 | 3,456 / 4,903 / 5,617 | 8,785 / 9,827 | 1 |

Dev.1 atnaujinimų vidurkis ties 100 buvo 3,044 ms. Dabar +0,412 ms šioje imtyje. Dev.1 nebuvo tokio pat sinchroninio nuskaitymo kiekvienu dinaminio bandymo kadru. Todėl tai nėra atskirai išmatuota vien perėjimo kaina. [Atskiro pakeitimo įkėlimas](../logs/IVR1/field-zip.log) vidutiniškai 1,818 ms. Unity Mono gijos skaitiklis visur pranešė updateB=0, nors keičiant tekstą formuojamos eilutės. Šis skaitiklis nepakankamas daryti išvadą apie nulines paskyras. GC0 apima visą bandymo aplinką.

Vienam perėjimui laikinai naudojama iki dviejų 1152 × 704 keturių baitų formato paviršių be mip lygių, apie 6,19 MiB pagal matmenis. Paviršiai grąžinami Unity fondui perėjimui pasibaigus ar užmigus. Bendrai rodomas vienas telkinys naudoja vieną galutinę tekstūrą. [61 visos sistemos imtis](../logs/IVR1/gpu-perf.csv) papildomo to paties ZIP bandymo metu – 2 470–5 080 MiB. Pirmasis rinkiklis užsibaigė po vienos imties, todėl pakartotas tik apkrovos scenarijus. Imtys apima kitų procesų VRAM.

## Garsas ir valymas

[Garso planuoklio](../logs/IVR1/perf-zip.log) artimi ir tolimi kandidatai užėmė atitinkamai 0,08 / 0,03, 0,32 / 0,09, 1,28 / 0,32 ir 2,36 / 0,63 µs kadrui. Vienu metu iki 3 kilpų ir 4 signalų. [AudioRenderer](../logs/IVR1/audio-zip.log) 100 prietaisų bandyme daugiausia 7 balsai, toli 0. [Valymas](../logs/IVR1/leak-zip.log) po 4 000 sukūrimų ir pašalinimų, įskaitant apšilimą, papildomų monitoriaus objektų nepaliko. 100 stebėtojų vienoje gysloje pridėjo 500 scenos objektų be papildomų medžiagų, kamerų, šviesų ar tekstūrų.

**PARTIAL** ilgalaikiam atminties stabilumui. Po LAB COMPLETE dalyje žurnalų lieka JobTempAlloc, GraphicsBuffer ir ComputeBuffer įspėjimų. Jų būta ir ankstesniame grotuve, priežastis nepagrįsta vien objektų skaičiavimu. Atskiros realaus pasaulio imties nėra.
