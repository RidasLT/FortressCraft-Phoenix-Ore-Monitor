# Saugumas

**Projekto autorius: Ridas**

| Versija | Palaikoma |
| --- | --- |
| 0.5.0 | taip, bandoma |
| 0.4.0-dev.5 | tik grįžimui |
| senesnės | ne |

Apie problemą praneškite Ridui privačiu šios saugyklos Issue. Neįrašykite slaptažodžių, prieigos raktų ar viso `Player.log`: žurnale gali būti asmeninių kelių ir paskyros duomenų. Įklijuokite tik eilutes su `[OreMonitor]`.

## Ką daro modas

- Jį įkelia žaidimo modų įkroviklis (`FortressCraftMod`). Kitų įkroviklių nėra.
- Tinklo neturi. Savų failų nerašo, tik eilutes su `[OreMonitor]` į žaidimo `Player.log`. Skaito savo aplanko failus: rinkinius, `Face.png`, `Marks.bin`.
- Veikia tik su Unity 6000.2.7f2, HDRP ir Direct3D 12. Kitaip modelis neįkeliamas.
- Rinkinius `oremonitor_assets` ir `oremonitor_fade` įkelia tik tada, kai jų SHA-256 sutampa su kode įrašytais. Jei suma nesutampa, rinkinys neįkeliamas.
- Prietaiso duomenys (telkinys, BASE) saugomi žaidimo pasaulio įraše, kaip ir kitų blokų.
- Žaidimo failų, kitų modų ir nustatymų nekeičia.

## Saugykla

- Saugykla privati ir tokia lieka. Garsų viešo platinimo teisės nepatvirtintos.
- Į Git neįrašomi paketai, žurnalai, atsarginės kopijos, išsaugoti pasauliai, asmeniniai keliai, el. pašto adresai, prieigos raktai ir licencijų serijos numeriai. `tools/check-repository.py` tai tikrina kiekvienam įrašui ir GitHub Actions.
- 2026-12-29 prieš pirmą įrašą iš keturių ataskaitų pašalinti asmeniniai keliai ir Unity licencijos serijos numeris. Originalai lieka tik vietinėje atsarginėje kopijoje.
- `.blend` failai neįrašomi: Blender juose suspaustai saugo paskutinius naudotus aplankus su asmeniniu keliu.

## Atsisiuntimo patikra

```powershell
Get-FileHash Ridas.OreMonitor-0.5.0.zip -Algorithm SHA256
```

Palyginkite su to paties leidimo `SHA256SUMS.txt`.
