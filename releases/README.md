# Leidimai

Projekto autorius: Ridas

Paketai (ZIP) į Git neįrašomi. Įkelti paketai yra [GitHub Releases](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases) – nepakeisti, su tuo pačiu `SHA256SUMS.txt` ir `CHANGELOG.md`. Vietinė kopija – `releases/testing/v<versija>/` Rido kompiuteryje. Stabilaus leidimo nėra: `releases/stable/` tuščias.

Visi leidimai yra **prerelease**. Žyma (tag) rodo į įrašą su tiksliu to leidimo įskiepio kodu: iš jo sukompiliuotas įskiepis baitas į baitą sutampa su esančiu ZIP. 0.5.0 žyma yra `main` šakoje. Ankstesnių leidimų kodas atkurtas iš vietinių atsarginių kopijų (`backups/<etapas>/src`) ir įrašytas į atskirus įrašus be tėvų, ne į `main`.

## GitHub Releases

| Versija | Data | Būsena žaidime | ZIP SHA-256 |
| --- | --- | --- | --- |
| [v0.5.0](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.5.0) | 2026-12-29 | NOT TESTED, READY FOR OWNER LIVE TEST | `7583BA0F0E520F9DECBF1173A5432D14E419F74CACF59880370FB97D4100E548` |
| [v0.4.0-dev.5](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.4.0-dev.5) | 2026-12-28 | 11 iš 12 PASS LIVE (Rido pranešimas) | `24DCE78E7D6B7CB790CCF8A5B72193CAACC39B9E463A377F85F31AB8E1F1F0F4` |
| [v0.4.0-dev.4](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.4.0-dev.4) | 2026-12-28 | Rezultatas neužrašytas | `3351C7C21B735B4BE42E1C5315794875A6EB0F08FC88FC8430F451ECACF4410E` |
| [v0.4.0-dev.3](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.4.0-dev.3) | 2026-12-28 | PARTIAL | `DF563599294C9EACB8D257E34D38C7B48A441B8EE421653918AC21216B3B5501` |
| [v0.4.0-dev.2](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.4.0-dev.2) | 2026-12-28 | NOT TESTED | `105B8C129E525EDBA214B2EACB3B2C3D65ED6B7E149DF34233FB82CCF1E90B32` |
| [v0.4.0-dev.1](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.4.0-dev.1) | 2026-12-27 | PARTIAL | `B26E865671BB13F4106DC5CC6229835055CC174C76ECBBC24215E2AF36101FD6` |
| [v0.3.0-dev.5](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.3.0-dev.5) | 2026-12-27 | Ridas patvirtino matomumą, tekstūras, ekraną, blukimą, garsą (DEMO) | `10686D19CD18B8FAAF4B08B5A9C157EDEA5AC39F5ED80E8BC1D0919311B5C065` |
| [v0.3.0-dev.4](https://github.com/RidasLT/FortressCraft-Phoenix-Ore-Monitor/releases/tag/v0.3.0-dev.4) | 2026-12-27 | FAIL LIVE: nematomas | `CFE8483CADAB603663F0C28C3E8D36B78D04FCF27DA1B550E2AA2C492440C513` |

Kiekviename leidime: ZIP, `SHA256SUMS.txt`, `CHANGELOG.md`. `OWNER_INSTRUCTIONS_LT.md` įkeltas tik ten, kur jame nėra asmeninio kelio (0.3.0-dev.5, 0.4.0-dev.1, 0.4.0-dev.2). Kituose leidimuose jis lieka vietinis, nes jame yra vartotojo vardas; `SHA256SUMS.txt` vis tiek nepakeistas ir jį mini. 0.5.0 instrukcijų kopija be asmeninio kelio: [docs/releases/v0.5.0/OWNER_INSTRUCTIONS_LT.md](../docs/releases/v0.5.0/OWNER_INSTRUCTIONS_LT.md).

## Tik vietiniai

| Versija | Kas tai | Kodėl neįkelta |
| --- | --- | --- |
| 0.3.0-dev.2, 0.3.0-dev.3 | III etapo paketai (aplankai), abiejuose tas pats įskiepis `2ED35BFA…` | Atkurtas iš `backups/R1/src` (0.3.0-dev.3) įskiepis nesutampa su išleistu (`C23F3C61…` prieš `2ED35BFA…`). Tikslaus kodo nėra, todėl teisingos žymos padėti negalima |
| 0.3.0-dev.1 | Unity medžiagų ir tekstūrų bandymas (aplankas) | Ne žaidimo paketas, įskiepio nėra |
| 0.2.0-dev.1-InferSSD | Pirmasis įskiepis su senu ID `InferSSD.OreMonitor` (aplankas) | Jo kodo projekte nerasta, todėl teisingos žymos padėti negalima |
| 0.1.0-review.1 | I etapo modelis ir vaizdai peržiūrai, 158 MiB ZIP | Ne modas. Modelis yra `assets/models/`, atrinkti vaizdai – `docs/images/design/` |

Viršutiniai `releases/v0.1.0-review.1`, `v0.3.0-dev.4` … `v0.4.0-dev.3` aplankai yra tos pačios kopijos kaip `releases/testing/` (patikrinta SHA-256, 2026-12-29).

## Patikra

```powershell
Get-FileHash Ridas.OreMonitor-0.5.0.zip -Algorithm SHA256
```

Palyginkite su `SHA256SUMS.txt`. 2026-12-29 visų aštuonių leidimų `SHA256SUMS.txt` patikrinti su vietiniais failais: sutampa.
