# IV.R2 · Ore Monitor · 0.4.0-dev.3

2026-12-28 · Ridas ir ChatGPT · Codex (Astra)

- IV.R2.1. Peržiūrėti III.R2, IV, IV.R1 kodas, ataskaitos, žurnalai, galerija ir patvirtintas V etapo projektas. Ankstesnių trijų ZIP kopijos išskleistos tik build/IVR2. Dev.2 šaltiniai nukopijuoti į backups/IVR2. Kontrolinės sumos [before.csv](../logs/IVR2/before.csv). Git saugyklos nėra.
- Phoenix 1.00d, Assembly-CSharp 8BFB8D05…A976E atitinka naudotą vietinę analizę. Unity 6000.2.7f2, HDRP 17.2.0, RTX 4090. [Savininko žurnalų ištrauka](../logs/IVR2/owner-filtered.log) patvirtina dev.2 su GRD ir 5 statymus. Vėlesnis paleidimas atitinka dev.1. Nėra laiko sekos, iš kurios būtų galima nustatyti mašinos būseną, garsumą ar ekrano skaisčius.
- IV.R2.2 pradėta. Tik privatus dev.3. Žaidimas ir Steam nepaleidžiami, diegimas neatliekamas. V–VIII etapai nepradėti.
- IV.R2.2–5. Dev.1 atitinka 21 failas, papildomai likęs oremonitor_fade. Startup priklauso naujai esybei, tikras tyrimas nepristabdomas. Registras, laikmatis, pašalintų vienetų skaitiklis ir būsenos atskirti nuo matavimo lango. Pirmo bandymo du trūkumai buvo pasenęs testo lūkestis gavus patvirtintą sustojimą ir izoliuoto NetworkManager nebuvimas. Užpildytas tuščias vietinis objektas be serverio gijos. 118/118 simuliacija, 79/79 izoliuotos žaidimo klasės, įskaitant du tikrus UpdateMining iškvietimus.
- IV.R2.6–7. WAV matavimas patvirtino +20,13 dB ACTIVE išvestinę. Garso klipai nekeisti. Pataisytas klausytojo ir šaltinio sekimas, prioritetas, atkūrimas bei garsumai. 33/33 AudioRenderer patikros. Tikras mikseris ir Rido girdimumas NOT TESTED.
- IV.R2.8. Atskiras GPU kameros taškas, tikro ekrano centras, HDRP emisijos kelias, įtraukiami patvirtinti PNG ištekliai. Vyksta rinkinio kompiliavimas.
- IV.R2.9–11. Pirmoje GPU serijoje abu GRD režimai veikė, tačiau 1,65 laipsnio kreivės didžiausias 25 cm pokytis 1,57 % viršijo ankstesnę 1,50 % ribą. Grąžinus laipsnį 1,4 kandidatas išmatavo 1,49 %. Pakeistas senas testo katalogas, kuris po perkėlimo į AssetBundle ieškojo išorinių PNG. Šaltiniai palyginti su rinkinyje esančiais baitais ir tikrais GPU kadrais. Skaitmenų perėjimai išbandyti ir 25 m atstumu.
- IV.R2.12. Kandidatas 119 simuliacijos, 79 izoliuotos integracijos ir 138 Unity patikros, 336/336. Tikro žaidimo bandymo nėra. Kontrolinis HDRP grotuvas be įskiepio pakartojo GraphicsBuffer, ComputeBuffer ir JobTempAlloc įspėjimus. [Kontrolė](../logs/IVR2/control-optics.log).
- IV.R2.13. Rengiamos dvi tapačios versijos kopijos, išskleisto ZIP tikrinimas ir lietuviški įrodymai.
